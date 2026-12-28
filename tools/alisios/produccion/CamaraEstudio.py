from math import sin,cos
def curva(t):
 t=min(1.,max(0.,t));return t*t*(3.-2*t)
def toma(IDX,k):
 if k<18:
  ang=-.76+.072*k;cy=-.09;cz=1.1+.24*curva(k/14);dist=3.33+1.67*curva(k/11);alt=.27-.016*k
 elif k<25:
  dist=8.5+.44*(k-18);cy=-2.58 if IDX>=3 else 0.;cz=1.9+.2*(k-18);alt=.32;ang=1.94-.06*(k-18)
 else:
  f=curva((k-25)/20);g=curva((k-48)/25);ang=[-.79,.74,-.52,.62,.71,-.43,-.55][IDX]*(1.-1.73*(k-25)/53.);alt=[.54,.19,.23,.84,.47,.26,.43][IDX]*(1.-.37*f)+.22*g
  dist=[17.81,20.4,17.89,22.51,16.9,19.76,18.28][IDX]-1.66*g;cz=[3.86,6.24,4.93,4.53,3.45,5.29,5.14][IDX]-1.18*g-(2.64*f if IDX==1 else 0.);cy=-6. if IDX>=3 else 0.
 if k>=10:
  cy=-6. if IDX>=3 else 0.
  if IDX==3 and k<42:
   a=curva((k-10)/8);cz=18.+a*17.;dist=69.+a*34.;alt=.25 if k<36 else .86
  else:
   u=curva((k-14)/29)
   dist=[35.,38.,35.,44.,36.,38.,36.][IDX]+2.45*u
   cz=[9.,11.,10.,10.,8.,11.,10.][IDX]-1.4*curva((k-58)/15)
   alt=.35-.15*u+.21*curva((k-56)/14)
 return ang,cy,cz,dist,alt
if __name__=='__main__' and 'bpy' not in globals():
 import json
 from pathlib import Path
 Path("assets/camaras.json").write_text(json.dumps([[toma(i,k) for k in range(78)]for i in range(7)]))
