import numpy as np
from math import sin,cos,pi
L=[101,64,112,71,72,107,107,107,107,107,146,147,111]
def suave(t):
 z=max(0.,min(1.,t));return z*z*(3.-2.*z)
def orbita(c,r,ang,h,f=72.):
 return c+np.array([sin(ang)*r,h,cos(ang)*r]),c,f
def camara_aurora(k,j,sec,u,cc,eye,cen,fov):
 i=sec-150;fr=k-sum(L[:i]);p=cc[k,j,:3]
 if i==0:return orbita(p+[0,1.,0],3.69+.49*u,1.8-1.35*u,.28+.27*u,69.)
 if i in (1,2):
  return orbita(p+[.94,.84,0],4.1+.46*u,-.53+.97*u,.67+.38*sin(u*pi),68.)
 if i==3 and fr<15:return orbita(p+[0,.95,0],4.1,.67+.81*u,.68)
 if i in (3,4,12):return eye,cen,fov
 if fr<22:
  return orbita(p+[.19,1.19,0.],3.92+.61*fr/22.,1.48-1.18*fr/22.,.125+.64*fr/22.,74.)
 z=suave((fr-22)/30.);y=suave((fr-56)/36.)
 if j==2 and fr>69:
  return orbita(p+[4.7,1.20,0],5.16+.83*u,.84-1.44*u,1.15,68.)
 if j==3 and fr>86 and fr<122:
  return orbita(p+[6.,35.,0.],503.+69.*suave((fr-87)/34.),-.75+.38*u,433.,91.)
 if j==3 and fr>=122:
  cen=p+[6.,9.,0.]
  return orbita(cen,44.+24.*suave((fr-110)/37.),-1.1+.45*y,17.+8.*y,81.)
 cen=p+[(6. if j>=3 else 0.)*(.47+.53*z),1.87+z*(3.4 if j!=3 else 6.3)-2.4*y,0.]
 r=8.6+(19. if j!=3 else 24.)*z+2.*y
 altura=1.04+(7.8 if j!=3 else 4.87)*z+6.*y
 if j==2:altura+=6.61*z
 if j==5:altura-=1.3*z;r+=4.*z;cen[1]+=2.5*z
 if j==3:cen[1]+=3.45*z;r+=3.35*z
 ang=-.9+.75*u if j!=5 else .49-.88*u
 return orbita(cen,r,ang,altura,84.)
