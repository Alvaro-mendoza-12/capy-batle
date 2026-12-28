import numpy as np, json, os
from functools import lru_cache
from math import sin,cos,pi
def posicion(k,id,sec,t,cc,eye,cen,air=0.):
 s=sec-150
 pos=cc[k,id,:3]
 z=0.;x=.0
 if s==0:
  r=5.3-2.2*t;y=1.5-1.24*t;ang=1.12+1.54*t;f=70.;h=.94
 elif s==1:
  r=3.54-.44*np.sin(pi*t);y=.32+.21*t;ang=3.08-.66*t;f=68;h=1.01;x=.29
 elif s==2:
  r=4.55+.84*t;y=.49+.27*t;ang=3.49+.43*t;f=73;h=1.09-.56*air;x=.27
 elif s==3:
  r=3.47;y=.47+.23*t;ang=.58-.83*t;f=68.;h=1.07;x=.36
 elif s==4:
  n=np.array([.925,0.,.38]);lat=np.array([-.38,0.,.925])
  a=np.array([1271.81,47.18,-23.74])
  if t<.43 or t>.72:
   return a+n*5.43+lat*(1.33-2.2*t)+[0,.45,0],a+[0,.02,0],75.
  return a-n*3.98-lat*1.33+[0,.33,0],a+[0,-.15,0],80.
 elif s==5:
  r=4.38;y=.27+.71*t;ang=2.48+1.05*t;f=74.;h=.99;x=.47
 else:
  if t<.414:
   r=3.83+.69*t;y=-.04+.72*t;ang=1.16+2.05*t;h=1.11;f=73.;x=.15
  else:
   d=np.clip((t-.414)/.31,0.,1.);d=d*d*(3.-2.*d)
   r=7.+d*15.8;y=1.36+7.4*d;ang=3.74+.94*t;f=81.;h=1.69+3.3*d;x=3.1+1.34*d
 center=pos+[x,h,z]
 return center+[r*sin(ang),y,r*cos(ang)],center,f
@lru_cache(None)
def cargar():
 plantas=json.load(open('assets/juego/plantas.json'))
 s=[]
 with open('assets/juego/pradera.bin','rb') as f:
  for _ in range(13 if os.getenv("AURORA") else 7):
   n=int.from_bytes(f.read(4),'little')
   s.append(np.fromfile(f,'f',n).reshape(-1,16))
 return plantas,s
class Prado:
 def __init__(self,sec,Shape):
  plant,vs=cargar();arr=vs[sec-150]
  xx=arr[:,9];zz=arr[:,11]
  grid=(xx//6)*10000+zz//6
  self.tiles=[]
  for tile in np.unique(grid):
   p=arr[grid==tile]
   v=[]
   for i in range(4):
    q=p[p[:,15]==i]
    if not len(q):continue
    x,c=map(lambda f:np.array(f,'f'),plant[i])
    a=x@q[:,:9].reshape(-1,3,3)+q[:,None,9:12]
    co=c[None,:,:]*q[:,None,12:15]
    co=np.clip(co,0.,1.)**2.12
    shade=np.broadcast_to(7.+np.clip(x[:,1],0.,.7)[None,:,None],a.shape[:2]+(1,))
    v.append(np.concatenate([a,co,shade],axis=2).reshape(-1,7))
   if v:
    pts=np.vstack(v).astype('f')
    self.tiles.append((p[:,9:12].mean(0),Shape(pts,np.arange(len(pts),dtype='u4'),[3,3,1])))
 def draw(self,eye,dir):
  for m,geom in self.tiles:
   d=m-eye;r=np.linalg.norm(d)
   if r<30 and d@dir+5.5>.51*r:geom.draw()
