"""Extract the fifteen gallery weapons, in Catalogo order, without another game runtime."""
import json
import re
import struct
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'godot_alisios'
OUTPUT = ROOT / 'unity_project/Assets/_Project/Resources/Flight/Arsenal.bytes'

def extract(path):
    buf = path.read_bytes()
    size = struct.unpack_from('<I',buf,12)[0]
    glb = json.loads(buf[20:20+size])
    def read(index):
        a = glb['accessors'][index]
        v = glb['bufferViews'][a['bufferView']]
        start = 28+size+v.get('byteOffset',0)+a.get('byteOffset',0)
        width = {'SCALAR':1,'VEC3':3,'VEC4':4}[a['type']]
        fmt = {5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        assert 'byteStride' not in v
        data = np.frombuffer(buf,fmt,a['count']*width,start).reshape(-1,width)
        return data / np.iinfo(fmt).max if a.get('normalized') else data
    for m in glb['meshes']:
        if not re.search(r'  (42|49)  ', m['name']): continue
        pos,normal,color,index=[],[],[],[]
        count=0
        for part in m['primitives']:
            at=part['attributes']
            xyz=read(at['POSITION'])
            pos.append(xyz)
            normal.append(read(at['NORMAL']))
            color.append(read(at['COLOR_0'])[:,:3])
            index.append(read(part['indices']).ravel().astype('i4')+count)
            count += len(xyz)
        xyz=np.concatenate(pos)
        xyz=(xyz-(xyz.min(0)+xyz.max(0))*.5)*[-1,1,1]
        normals=np.concatenate(normal)*[-1,1,1]
        rgb=np.concatenate(color)
        verts=np.column_stack((xyz,normals)).astype('<f4')
        rgba=np.rint(np.c_[rgb,np.ones(count)]*255).clip(0,255).astype('u1')
        triangles=np.concatenate(index)
        assert 0<triangles.max()<count<65536 and np.isfinite(verts).all()
        packed=np.c_[verts.view('u1'),rgba]
        yield m['name'].split('  ')[-1],struct.pack('<ii',count,len(triangles))+packed.tobytes()+triangles.astype('<u2').tobytes()

def main():
    models=dict(pair for file in sorted((SOURCE/'modelos').glob('*.glb')) for pair in extract(file))
    data=(SOURCE/'Catalogo.gd').read_text(encoding='utf-8')
    def catalog(key):
        return json.loads(re.search('^const '+key+'=(.*)$',data,re.M)[1])
    names=catalog('NOM')
    assert len(names)==len(models)==15 and set(names)==set(models)
    payload=bytearray()
    directory=bytearray(b'ARM1')
    for name,kind,dmg,range_m,mag in zip(names,catalog('TIPOS'),catalog('DMG'),catalog('ALC'),catalog('MAG'),strict=True):
        title=name.encode()
        stats=f'{kind}   ·   Daño {dmg}   ·   {range_m} m   ·   {mag} mun.'.encode()
        assert len(title)<128 and len(stats)<128
        directory.extend(struct.pack('<iB',len(payload),len(title))+title+bytes([len(stats)])+stats)
        payload.extend(models[name])
    OUTPUT.write_bytes(directory+payload)
    print('Armas 3D:',len(names),len(payload),'bytes')
if __name__=='__main__':main()
