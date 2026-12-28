from pathlib import Path
import numpy as np, json
from Catalogo import datos
extras0=["GuardiaLibre","Directo","Cruzado","Cambio"]+[x+a[0] for a in datos for x in ("Tiro","Carga")]
names=['Bruna','Rolo','Numa','Lila','Kiro','Yuna','Taro']
def read(n):
 raw=Path('modelos/'+n+'.glb').read_bytes()
 nb=int.from_bytes(raw[12:16],'little');return json.loads(raw[20:20+nb]),raw[28+nb:]
def acc(d,b,j):
 a=d['accessors'][j];v=d['bufferViews'][a['bufferView']]
 off=v.get('byteOffset',0)+a.get('byteOffset',0)
 dtype={5126:'f4',5125:'u4',5123:'u2',5122:'i2',5121:'u1'}[a['componentType']]
 cols={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
 val=np.frombuffer(b,dtype,a['count']*cols,off).reshape(a['count'],cols)
 if a.get('normalized',False):val=val.astype('f')/np.iinfo(dtype).max
 return val
def pack(n):
 from scipy.spatial.transform import Rotation
 d,b=read(n);skin=d['skins'][0];joints=skin['joints'];J=len(joints)
 bind=acc(d,b,skin['inverseBindMatrices']).reshape(-1,4,4).transpose((0,2,1))
 parent={child:i for i,no in enumerate(d['nodes']) for child in no.get('children',[])}
 clips=[];assert len(d['animations'])==63
 for label in ['Reposo','Caminar','Correr','Gesto','Agacharse','Guardia','Ataque','Salto','Agachado','Avance bajo','Especial','Giro360','Esquiva','Impacto','Caida','Victoria','PasoLateral','Disparo','Recarga','Curar','Recoger','Planear','Tajo','Estocada','Apuntar','CarreraArmada','Aterrizar']+extras0+['Tendido','Reptar']:
  anim=next(a for a in d['animations']if a['name']==label)
  vals={}
  for ch in anim['channels']:
   t=ch['target'];sample=anim['samplers'][ch['sampler']]
   times=acc(d,b,sample['input'])[:,0];val=acc(d,b,sample['output'])
   assert times[0]==0 and np.allclose(24*times,np.arange(len(times)),atol=.0001)
   if t['path']=='rotation' and np.dot(val[0],val[-1])<0:val=val.copy();val[-1]*=-1
   assert label in ('Agacharse','Caida') or np.max(abs(val[0]-val[-1]))<.0003,(label,n,t,np.max(abs(val[0]-val[-1])))
   vals[t['node'],t['path']]=val
  f=len(times)
  mats=np.tile(np.eye(4),(f,J,1,1))
  for k,j in enumerate(joints):
   m=mats[:,k];m[:,:3,3]=vals[j,'translation']
   m[:,:3,:3]=Rotation.from_quat(vals[j,'rotation']).as_matrix()*vals[j,'scale'][:,None,:]
   p=parent[j]
   if p in joints:
    assert joints.index(p)<k
    m[:]=mats[:,joints.index(p)]@m
  mats=mats@bind
  assert np.all(np.isfinite(mats))
  clips.append(mats.transpose(0,1,3,2).astype('f'))
 vertices=[];idx=[];base=0
 for me in d['meshes']:
  for p in me['primitives']:
   v={k:acc(d,b,v)for k,v in p['attributes'].items()}
   w=v['WEIGHTS_0']
   assert np.allclose(w.sum(1),1,atol=.0001) and w[:,2:].max()<.0001 and v['JOINTS_0'].max()<J
   pos=v['POSITION'];colors=v['COLOR_0'][:,:3]
   assert colors.max()<=1 and colors.min()>=0
   aa=np.c_[np.round(pos*7000),np.round(v['NORMAL']*32767),np.round(colors*32767),v['JOINTS_0'][:,0],np.full(len(pos),['Algodón y pelo','Latón','Esmalte','Destellos','Fibras','Aleación','Carcasa','Pulso','Empuñadura','Bisel'].index(d['materials'][p['material']]['name'])),v['JOINTS_0'][:,1],np.round(w[:,1]*32767)]
   assert abs(aa).max()<32768
   vertices.append(aa.astype('i2'))
   tri=acc(d,b,p['indices']).ravel().astype('i4');assert tri.max()<len(pos)
   idx.extend(tri+base);base+=len(pos)
 vv=np.vstack(vertices);assert len(vv)<65536
 desc=dict(name=n,j=J,points=len(vv),indices=len(idx),frames=[len(c)for c in clips],parts=len(d['meshes']))
 print(n,J,desc['parts'],len(vv),len(idx)//3,desc['frames'])
 inv=np.linalg.inv(bind);nodes=[d['nodes'][j]['name'] for j in joints]
 desc.update(par=[joints.index(parent[j]) if parent[j] in joints else -1 for j in joints],rest=inv[:,:3,3].round(6).tolist(),bones=nodes)
 desc['mixed']=int((vv[:,12]>0).sum());assert desc['mixed']>500
 P=np.column_stack((vv[:,:3].astype('f')/7000,np.ones(len(vv),'f')))
 w=vv[:,12:13].astype('f')/32767;head=vv[:,9];sec=vv[:,11]
 print("pesos mixtos",desc['mixed'])
 out=[];low=[];mats=np.concatenate(clips,axis=0);val=[]
 # Altura de los vértices ya deformados, incluidos los que reciben dos huesos.
 for j in range(len(vv)//2048+1):
  cut=slice(2048*j,2048*(j+1))
  if not len(vv[cut]):continue
  q=(mats[:,:,:,1][:,head[cut]]*(1-w[cut])+mats[:,:,:,1][:,sec[cut]]*w[cut])
  y=(q*P[cut]).sum(2)
  assert np.all(np.isfinite(y))
  val.append([y.min(1),y.max(1)])
 lo=np.min(np.array(val)[:,0,:],0);hi=np.max(np.array(val)[:,1,:],0)
 cursor=0
 for j,k in enumerate(clips):
  end=cursor+len(k)
  low.append([round(float(lo[cursor:end].min()),4),round(float(hi[cursor:end].max()),4)])
  cursor=end
 desc['correction']=[float(max(0,.0002-y)) if y<-.00001 else 0. for y in lo]
 print('Z',low,flush=True)
 desc['limits']=low
 data=b''.join(c.tobytes()for c in clips)+vv.tobytes()+np.array(idx,'u2').tobytes()
 Path('pruebas/'+n+'.bin').write_bytes(data)
 return desc
if __name__=='__main__':
 Path('pruebas').mkdir(exist_ok=True)
 Path('pruebas/fichas.json').write_text(json.dumps([pack(n)for n in names],indent=2))
