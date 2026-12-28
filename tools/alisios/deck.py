"""Bake exact GLB vertex streams and 24 fps global joint poses for the Unity deck.
Rebuild with Python 3, NumPy and SciPy. No editor or imported texture required.
"""
from pathlib import Path
import struct,json
import numpy as np
from scipy.spatial.transform import Rotation
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'unity_project/Assets/_Project/Resources/Flight'
def bake(file):
    raw=file.read_bytes()
    n=struct.unpack_from('<I',raw,12)[0]
    d=json.loads(raw[20:20+n])
    def read(j):
        a=d['accessors'][j]
        view=d['bufferViews'][a['bufferView']]
        off=28+n+view.get('byteOffset',0)+a.get('byteOffset',0)
        dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        width={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
        assert 'byteStride' not in view
        result=np.frombuffer(raw,dtype,a['count']*width,off).reshape(-1,width)
        return result/np.iinfo(dtype).max if a.get('normalized') else result
    skin=d['skins'][0];joints=skin['joints']
    bind=read(skin['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1)
    parent={j:i for i,node in enumerate(d['nodes']) for j in node.get('children',[])}
    assert len(joints)<256
    vert=[];idx=[];offset=0
    for mesh in d['meshes']:
        if any(s in mesh['name'] for s in ('  42  ','  49  ')):continue
        for pr in mesh['primitives']:
            arr={k:read(j) for k,j in pr['attributes'].items()}
            p=arr['POSITION']*[-1,1,1];normal=arr['NORMAL']*[-1,1,1]
            assert arr['WEIGHTS_0'][:,2:].max()<1e-5
            geom=np.column_stack([p,normal]).astype('<f4')
            color=np.column_stack([arr['COLOR_0'][:,:3],np.ones(len(p))])
            attrs=np.c_[np.clip(np.rint(color*255),0,255),arr['JOINTS_0'][:,:2]].astype('u1')
            secondary=np.rint(arr['WEIGHTS_0'][:,1]*65535).astype('<u2')
            vert.append(np.c_[geom.view('u1'),attrs,secondary.view('u1').reshape(-1,2)])
            tri=read(pr['indices']).ravel().astype('i4')+offset
            assert tri.max()<offset+len(p)
            idx.append(tri);offset+=len(p)
    assert offset<65536
    poses=[]
    for name in ('Reposo','Gesto'):
        a=next(x for x in d['animations'] if x['name']==name)
        vals={}
        for c in a['channels']:
            target=c['target'];s=a['samplers'][c['sampler']]
            frames=read(s['input'])[:,0]
            assert np.allclose(frames*24,np.arange(len(frames)),atol=1e-4)
            vals[target['node'],target['path']]=read(s['output'])
        count=len(frames)
        transforms=np.tile(np.eye(4),(count,len(joints),1,1))
        for i,j in enumerate(joints):
            m=transforms[:,i]
            m[:,:3,3]=vals[j,'translation']
            m[:,:3,:3]=Rotation.from_quat(vals[j,'rotation']).as_matrix()*vals[j,'scale'][:,None,:]
            par=parent[j]
            if par in joints:
                assert joints.index(par)<i
                m[:]=transforms[:,joints.index(par)]@m
        flip=np.diag([-1,1,1,1])
        m=(flip@transforms@bind@flip).reshape(-1,4,4)
        sc=np.linalg.norm(m[:,:3,:3],axis=1)
        quat=Rotation.from_matrix(m[:,:3,:3]/sc[:,None,:]).as_quat()
        err=np.abs(Rotation.from_quat(quat).as_matrix()*sc[:,None,:]-m[:,:3,:3]).max()
        assert np.isfinite(err) and err<.0001,err
        poses.append(np.c_[m[:,:3,3],quat,sc].astype('<f4').reshape(count,len(joints),10))
    v=np.vstack(vert);tri=np.concatenate(idx).astype('<u2')
    with (OUT/('Deck'+file.stem+'.bytes')).open('wb') as f:
        f.write(struct.pack('<4s5i',b'ALI1',offset,len(tri),len(joints),len(poses[0]),len(poses[1])))
        for data in [v,tri,*poses]:f.write(data.tobytes())
    print(file.stem,len(v),len(tri)//3,[len(a) for a in poses])
if __name__=='__main__':
    for f in sorted((ROOT/'godot_alisios/modelos').glob('*.glb')):bake(f)
