from Revisar import acc
from pathlib import Path
from scipy.spatial.transform import Rotation
import numpy as np,json,sys
raw=Path('isla/Villas.bin').read_bytes();n=int.from_bytes(raw[12:16],'little');d=json.loads(raw[20:20+n]);b=raw[28+n:]
island=json.load(open('isla/Villas.json'))
stages=[5,3,2,0]
def extract(ki):
 t=island['towns'][ki]
 origin=np.array([t['x'],t['y']-15,t['z']],dtype='f')
 vs=[];fs=[];count=0;levels=[]
 for node in d['nodes']:
  if 'mesh' not in node:continue
  name=node['name'];m=d['meshes'][node['mesh']]
  if name.startswith(('Silva','Boveda','Arcón','Agua')):continue
  move=np.array(node.get('translation',[0,0,0]),'f')-origin
  ground=name.startswith('Relieve')
  if not ground and np.linalg.norm(move[:2])>76:continue
  p=m['primitives'][0]
  a=acc(d,b,p['attributes']['POSITION'])
  col=acc(d,b,p['attributes']['COLOR_0'])
  tri=acc(d,b,p['indices']).reshape(-1,3)
  R=Rotation.from_quat(node.get('rotation',[0,0,0,1])).as_matrix().astype('f')
  a=(a*node.get('scale',[1.,1.,1.]))@R.T+move
  axis=a[tri].mean(axis=1)
  if ground:
   mask=np.linalg.norm(axis[:,:2],axis=1)<360
  else:
   mask=(np.linalg.norm(axis[:,:2],axis=1)<75)&(axis[:,2]>-.29)
   if name.startswith('Casa'):mask&=~((axis[:,2]<1.9)&(axis[:,2]>.38))
  tri=tri[mask]
  if not len(tri):continue
  if name.startswith('Plaza_'):
   ps=a[tri];z=ps[:,:,2]
   for v in [0,2,4,5]:
    print(ki,v,np.unique(np.round(z[(np.abs(ps[:,:,0]-v)<.75)&(abs(ps[:,:,1])<3.0)],3))[:16])
  valid,inds=np.unique(tri.ravel(),return_inverse=True)
  pts=a[valid];vs.append(np.column_stack((pts[:,0],pts[:,2],-pts[:,1],col[valid,:3])).astype('f'));fs.append(inds.astype('i4')+count);count+=len(valid)
 v=np.concatenate(vs);f=np.concatenate(fs)
 print(t['name'],len(v),len(f)//3)
 np.savez('assets/arena%d.npz'%ki,v=v,f=f)
if __name__=='__main__':
 for i in stages:extract(i)
