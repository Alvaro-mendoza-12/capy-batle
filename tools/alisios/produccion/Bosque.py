from Terreno import *
from collections import defaultdict
import math
from functools import lru_cache
@lru_cache(None)
def geo(m):
 p=d['meshes'][m]['primitives'][0]
 v=acc(d,b,p['attributes']['POSITION'])
 colors=acc(d,b,p['attributes']['COLOR_0'])[:,:3]
 f=acc(d,b,p['indices']).reshape(-1,3)
 return v,colors,f
base=defaultdict(list)
def put(tag,v,c,f,k):
 if not len(f):return
 base[tag].append((np.c_[v[:,0],v[:,2],-v[:,1],c,np.full(len(v),k)].astype('f'),f.astype('i')))
plant={}
for n in d['nodes']:
 if 'mesh' not in n:continue
 name=n['name'];mesh=n['mesh']
 if name.startswith('Silva'):plant[name]=mesh;continue
 if 'Boveda' in name or 'Margaritas' in name:continue
 v,c,f=geo(mesh)
 if name.startswith(('Relieve','Agua')):
  wet=name.startswith('Agua')
  center=v[f[:,0]];u=(center[:,0]//200+10).clip(0,19);w=(-center[:,1]//200+10).clip(0,19)
  num=(u+w*20).astype('i')
  for j in np.unique(num):
   ids,inv=np.unique(f[num==j].ravel(),return_inverse=True)
   put((int(j%20),int(j//20),0),v[ids],c[ids],inv.reshape(-1,3),1 if wet else 0)
  continue
 move=np.array(n.get('translation',[0,0,0]),'f');R=Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix().astype('f')
 ps=(v*n.get('scale',[1,1,1]))@R.T+move
 if np.max(np.ptp(ps[:,:2],axis=0))>245:
  # Separar caminos y puentes extensos para recortar por distancia.
  ctr=ps[f[:,0]]
  ids0=((ctr[:,0]//200+10)+(-ctr[:,1]//200+10)*20).astype('i')
  for j in np.unique(ids0):
   ids,inv=np.unique(f[ids0==j].ravel(),return_inverse=True)
   put((int(j%20),int(j//20),0),ps[ids],c[ids],inv.reshape(-1,3),2)
 else:
  x,y,_=ps.mean(0);layer=2 if name.startswith("Arbol") or 'Farol' in name else 1
  code=3 if "Casa_" in name else 4 if 'Arcón' in name else 2
  if code==4:
   for i,r in enumerate(json.load(open('isla/Salidas.json'))):
    if name.startswith(r[1]):code=10+i
  put((int(x//80+25),int(-y//80+25),layer),ps,c,f,code)
for kind,group in island['bosque'].items():
 v,c,f=geo(plant[kind])
 for x,y,z,s in group:
  tag=(int(x//100+20),int(-y//100+20),3)
  R=Rotation.from_euler('z',s*2).as_matrix()
  put(tag,v@R.T*s+[x,y,z],c,f,5)
# Pequeñas hojas y matas con tallos inclinados.
h=np.fromfile('isla/Cota.bin','f').reshape(801,801)
rng=np.random.default_rng(40)
for x,z in [(-285,415),(-710,-380),(540,165)]:
 q=rng.uniform(-42,42,(16030,2))+[x,z];x1=q[:,0];z1=q[:,1]
 xx=(2000+x1)/5;yy=(2000-z1)/5;u=xx%1;w=yy%1;i=xx.astype(int);j=yy.astype(int)
 y=h[j,i]*(1-np.maximum(u,w))+h[j+1,i+1]*np.minimum(u,w)+h[j,i+1]*np.maximum(0,u-w)+h[j+1,i]*np.maximum(0,w-u)
 P=np.c_[x1,-z1,y-.012];v0=np.repeat(P,3,axis=0)
 v0[1::3,:2]+=rng.uniform(-.096,.096,(len(q),2))
 v0[2::3,2]+=rng.uniform(.063,.237,len(q));v0[2::3,0]+=.054
 c0=rng.uniform(.67,1.11,(len(v0),1))*[.21,.425,.046];c0[2::3]*=1.55
 c0[2::63]=[1.,.8,.12]
 put((int(x//100+20),int(z//100+20),4),v0,c0,np.arange(len(v0)).reshape(-1,3),6)
index=[]
with open('assets/terreno.bin','wb') as out:
 for tag,block in sorted(base.items()):
  x,y,l=tag;sz=[200,80,80,100,100][l];p=0;vv=[];ff=[]
  for v,f in block:vv.append(v);ff.append(f+p);p+=len(v)
  a=np.concatenate(vv).astype('f');tri=np.concatenate(ff).astype('u4')
  index.append([int((x+.5)*sz-2000),int((y+.5)*sz-2000),int(l),out.tell(),len(a),tri.size])
  a.tofile(out);tri.tofile(out)
json.dump(index,open('assets/terreno.json','w'));print(len(index),sum(x[-1]for x in index)//3)
