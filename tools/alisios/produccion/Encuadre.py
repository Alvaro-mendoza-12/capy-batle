# Calcula un brazo de cámara libre a partir de las fachadas de la partida.
import numpy as np,json
from pathlib import Path
from scipy.ndimage import minimum_filter1d,gaussian_filter1d
def candidatos():
 cajas=[]
 for d in json.load(open('isla/Villas.json'))['cajas']:
  if d['pueblo']!='Puerto Brisa' or d['modelo']=='Arcón':continue
  x,z,g,h,a,b,r=map(float,[d[k] for k in ['x','y','suelo','altura','semiancho','semifondo','angulo_rad']])
  if g+h<48.66 or g>50.8:continue
  cajas.append([x,-z,a,b,r])
 return np.array(cajas)
def radios(linea,angles,cajas):
 D=np.column_stack([np.sin(angles),np.cos(angles)])
 inicio=linea[:,None,:]-cajas[None,:,:2]
 mask=(np.linalg.norm(inicio,axis=-1).min(0)<10)
 a=cajas[mask]
 sa,ca=np.sin(a[:,4]),np.cos(a[:,4])
 R=np.stack([np.stack([ca,-sa],1),np.stack([sa,ca],1)],axis=1)
 Q=np.einsum("bxy,nby->nbx",R,inicio[:,mask,:])
 V=np.einsum('bxy,ay->abyx',R,D).sum(2)
 V[np.abs(V)<1e-7]=1e-7
 y1=((a[:,2:4]-.0)+.14-Q[:,None])/V
 y2=(-(a[:,2:4]+.14)-Q[:,None])/V
 hi=np.maximum(y1,y2).min(-1)
 lo=np.minimum(y1,y2).max(-1)
 return np.where((lo<hi)&(hi>.005),lo,11.).min(2).clip(.0,11.)
if __name__=='__main__':
 cajas=candidatos()
 F=json.load(open('assets/juego/br.json'))[0];cuts=json.load(open("assets/juego/cortes.json"))
 for a,b in [(468,540),(540,599),(599,630),(630,659),(659,722),(722,829),(829,913),(913,972),(972,1042),(1042,1101),(1101,1134),(1134,1157),(1157,1223),(1223,1295)]:
  j=cuts[a][1]
  L=np.array([x[0][j][:4] for x in F[a:b]])
  ang=np.arange(-180,180,15)*np.pi/180
  rad=radios(L[:,[0,2]],ang,cajas)
  yaw=(np.mean(np.unwrap(L[:,3]))+np.pi)%(2*np.pi)-np.pi
  print(a,j,'orient',round(yaw*180/np.pi),'libres (deg)',[round(x*180/np.pi) for x,r in zip(ang,rad.min(0)) if r>2.65],'mejor',round(rad.min(0).max(),1))
# Planos seleccionados en el volumen libre. Posiciones relativas al esqueleto.
def plano(k,j,eye,cen,centro,cc):
 h=centro
 for a,b,g0,g1,r0,r1,t0,t1,subir,avance in [
 (468,540,-154,-156,4.55,3.4,1.85,1.35,1.01,.85),
 (540,599,139,156,5.6,4.8,2.7,1.42,.97,1.2),
 (599,659,89,72,3.22,2.97,.74,.42,1.12,.0),
 (659,722,65,56,4.35,4.8,1.27,1.55,.99,.72),
 (722,781,164,148,4.65,6.3,1.52,2.84,1.2,1.13),
 (781,829,-89,-68,4.75,3.11,1.01,.33,1.04,.12),
 (829,913,134,120,5.3,5.9,1.62,2.08,1.02,.94),
 (913,972,-155,-169,3.65,4.37,1.22,1.44,1.18,.89),
 (972,1042,153,166,5.4,4.06,1.94,.98,1.21,1.07),
 (1042,1101,-119,-113,5.72,5.17,2.43,1.73,1.10,1.5),
 (1101,1128,17,24,3.28,3.41,1.19,.75,1.18,0.),
 (1128,1157,169,165,4.55,4.8,1.12,.93,1.06,0.),
 (1157,1223,108,117,5.08,4.42,1.44,1.28,1.01,1.22),
 (1223,1295,-165,-182,3.36,2.88,.23,.02,.84,.02)]:
  if a<=k<b:
   u=(k-a)/(b-a);ang=(g0+(g1-g0)*u)*np.pi/180;r=r0+(r1-r0)*u
   if 1128<=k<1157:h=cc[1155,j,:3]
   focal=h+[0,subir,0];p=focal+[np.sin(ang)*r,t0+(t1-t0)*u,np.cos(ang)*r]
   yaw=cc[k,j,3]
   if avance>0 and k<1223:
    ids=np.arange(max(a,k-7),min(b,k+8))
    vx=np.sin(cc[ids,j,3]).mean();vz=np.cos(cc[ids,j,3]).mean()
    focal+=np.array([vx,0,vz])*avance
   return p,focal
 return eye,cen
