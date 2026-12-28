from pathlib import Path
from math import *
import os,json
from scipy.interpolate import PchipInterpolator
fps=24
N=112
golpes=[.548,.428,.579,.463,.564,.59,.51]
orden=[3,0,1,2,4,6,5]
duraciones=[320]+[N]*6
def ease(t):
 t=min(1.,max(0.,t))
 return t*t*(3.-2*t)
def pulso(t,x,w):return exp(-((t-x)/w)**2)
def punto(j,k):
 n=240 if j==3 else 32
 f=k/n; u=(k-n)/79
 sig=[1,-1,1,1,-1,1,-1][j];x=.06;z=0;tag=100
 h=26.+54.*golpes[j]
 if f<1:
  T=8.+18.*f;tick=240.*f
  tag=36*min(1,k/(53 if j==3 else 32))
  if j==3:
   if f<.21:
    s=ease(f/.21);y=1.39+.46*s;ang=.52-1.28*s;r=2.18+3.42*s;alt=.26+.57*sin(f*12)-.52*s;roll=.06*sin(f*15.);fov=56.+10.*s
   elif f<.48:
    s=(f-.21)/.27;x=5.9;y=7.13+10.2*s;r=19.6+16.1*s;alt=3.2-4.7*s;ang=-1.34+1.22*s;roll=.14-.22*s;fov=90.
   elif f<.74:
    s=(f-.48)/.26;x=6.;y=72.*(.19+.81*ease((f-.185)/.815))-1.37;r=14.5+8.*s;alt=14.7+6.6*s;ang=2.54-1.26*s;roll=.05;fov=75.
   else:
    s=(f-.74)/.26;x=6.;y=33.+3.*s;r=76.2+9.*s;alt=22.4-30.*s;ang=-1.77+.75*s;roll=.092-.18*s;fov=91.
  else:
   y=1.47+1.62*f*f;ang=[-1.12,.64,.29,.68,.167,-1.21,.31][j]+sig*1.32*f;r=3.49+9.61*f*f;alt=.31+2.1*f*f;roll=-sig*.083*sin(pi*f);fov=59+17*f
 else:
  T=float(PchipInterpolator([0,.20,.45,.64,.84,1.],[26.,33.65,h-.86,h+5.2,h+12.1,82.4])(u))
  tick=240+T-26
  g=ease(u/.51);p=ease((u-.48)/.35);v=ease((u-.79)/.21);shake=pulso(T,h+1.45,2.34)
  x=0 if j<3 else 6.
  if j==3:
   if u<.265:
    t=u/.265;r=85.2-14.*t;alt=-7.6-14.*t;ang=-1.02+.24*t;y=34.;roll=-.09+.09*t;fov=91.
   elif u<.475:
    t=(u-.265)/.21;r=20.+6.*t;alt=96.-44.*t;ang=1.37-t*.7;y=6.;roll=.08-.29*t;fov=69.-5*t
   else:
    t=(u-.475)/.525;s=ease(t/.6);y=9.6-1.21*s;r=30.2+11.*s-4.*v;alt=6.+22.*s+8.*v;ang=.71-1.43*t;roll=-.14+.22*s;fov=73.
  else:
   y=[7.41,11.81,9.91,0,7.21,11.9,11.47][j]+[2.,-4.22,.42,0,-.57,1.13,.17][j]*g-1.51*p-2.*v
   ang=[-.87,.70,-.51,0,.91,-.53,-.79][j]+sig*[1.82,1.264,1.46,0,1.97,1.28,1.59][j]*u
   r=[24.4,34.,26.4,0,25.,27.4,30.][j]+[5.1,-5.1,1.6,0,1.51,4.41,1.3][j]*g+3.18*p-5.74*v
   alt=[17.5,8.,7.2,0,7.52,2.54,7.1][j]+[14.85,6.6,-3.41,0,6.93,3.2,-5.38][j]*g+2.3*p+6.*v
   roll=sig*(.11-.141*g+.061*p-.04*v);fov=77.
  fov+=2.6*shake;y+=.226*shake*cos(1.96*T);ang+=.011*shake*sin(T*2.14)
 return [j,T,x,y,r*cos(ang),alt,r*sin(ang),z,roll,fov,tag,tick,k]
def plan():
 arr=[]
 for j,d in zip(orden,duraciones):
  frames=range(d)
  if os.getenv('FINAL'):
   if j not in (0,3):continue
   frames=[61,84,106,177,191,205,219,233,243,251,260,264,275,288,307] if j==3 else [4,11,17,24,32,43,52,64,72,78,82,88,94,100,109]
  elif os.getenv('PASE'):
   frames=([12,76,111,189,211,239,256,277,292] if j==3 else [3,11,17,23,49,66,74,87,101])
  elif os.getenv('MUESTRA'):
   frames=([15,61,98,132,168,188,226,245,265,276,289,300] if j==3 else [5,16,29,36,42,51,60,69,78,90,99,109])
  arr.extend(punto(j,k) for k in frames)
 return arr
if __name__=='__main__':Path('assets/pistas.json').write_text(json.dumps(plan()))
