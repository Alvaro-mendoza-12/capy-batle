"""Foley sintético de la invocación. Los tiempos del montaje proceden del reloj de simulación."""
import numpy as np
from scipy.io.wavfile import write
from scipy.signal import sosfilt,butter
from Pistas import plan
from pathlib import Path
from math import pi
S=48000
def pista(cine):
 d=16 if cine else 3
 n=S*d;rng=np.random.default_rng(8341)
 y=np.zeros((n,2))
 guion=np.array(plan())[:,1]
 def at(t):
  return np.interp(t,guion,np.arange(480)/30) if cine else (t-8)/24
 def put(t,l,fun,vol=1,pan=0):
  k=int(S*t);l=min(int(l*S),n-k)
  if l<=0:return
  a=np.arange(l)/S
  def noise(low,high):
   w=sosfilt(butter(2,[low,high],fs=S,btype='bandpass',output='sos'),rng.normal(size=l))
   return w/max(.0001,np.std(w))
  def env(r,f):return (1.-np.exp(-a/r))*np.exp(-a/f)
  sig=fun(a,noise,env)*vol
  sig*=np.minimum(1.,(l/S-a)/.009)
  if k<0:sig=sig[-k:];k=0
  y[k:k+len(sig)]+=sig[:,None]*np.sqrt([1-pan,1+pan])
 def whip(t,wide,vol,p):
  put(t-wide*.7,wide,lambda a,N,E:np.sin(a*pi/wide)**2*(.49*N(72,268)+.11*N(600,3600)+.29*np.sin(2*pi*(423*a-190*a*a/wide))),vol,p)
 def punch(t,vol,p,f):
  put(t,2.8,lambda a,N,E: E(.0005,.021)*(.52*N(510,6750)+.36*N(196,800))+E(.002,.222)*(.68*np.sin(2*pi*(f*a+3.11*(1.-np.exp(-29*a))))+.42*N(38,154))+.28*E(.03,.71)*N(47,298)+.23*E(.014,.332)*N(143,1970),vol,p)
 def zap(t,vol,p):
  fr=rng.uniform(960,2220)
  put(t,.81,lambda a,N,E:E(.0003,.022)*.6*N(720,6826)+E(.001,.12)*np.sin(2*pi*fr*(a-.006*np.exp(-54*a)))*.51+E(.009,.21)*np.sin(2*pi*(fr*1.76*a-.26*np.sin(96*a)))*.23,vol,p)
 def whir(t,l,v,p):
  put(t,l,lambda a,N,E:np.sin(pi*a/l)**.72*(N(41,128)*.35+N(114,365)*.33+N(860,3260)*.063+.29*np.sin(2*pi*(66*a+119*a*a/l+.29*np.sin(a*27)))*(1+.48*np.sin(21*a))),v,p)
 hit=at(51.009);cast=at(26.0);ready=at(19.81)
 for p in [-.69,.69]:
  put(0,d,lambda a,N,E:.024*N(102,594)+.004*N(1932,3968),.58,p)
  whir(at(8),cast-at(8),.127,p)
  whir(cast,hit-cast,.168,p)
  put(hit,min(d-hit,4.),lambda a,N,E:E(.033,.77)*N(41,117)+.31*E(.08,1.34)*N(221,1065)+.071*E(.11,1.31)*N(1734,5823),.222,p)
 for q,w,m,p in [(9.4,.58,.142,-.38),(14.4,.79,.218,.18),(19.81,.62,.167,-.33),(24.4,.55,.283,-.24),(26.2,.4,.35,.17),(29.4,.61,.23,-.64),(33.1,.77,.266,.47),(42.71,.78,.36,-.31),(46.92,.66,.51,.1),(51.11,.396,.47,0)]:
  whip(at(q),w if cine else w*.26,m,p)
 for q in [11.9,15.21,17.2,19.87,21.13,22.04,25.1,29.2,32.8,35.88,38.21,42.72,47.06]:
  zap(at(q),.16 if q in [11.9,19.87,32.8] else .094,rng.uniform(-.7,.7))
 for i in range(42 if cine else 13):
  zap(at(rng.uniform(10.8,48.1)),rng.uniform(.012,.056),rng.uniform(-.77,.77))
 for q,v in [(12.,.103),(19.81,.116),(26.,.667),(33.1,.279),(42.77,.315),(46.06,.615)]:
  punch(at(q),v,.02,64 if q<28 else 52)
 y*=1.-.79*np.exp(-((np.arange(n)/S-hit+.074)/.055)**2)[:,None]
 punch(hit,1.24,0,43)
 for i in range(10):
  punch(hit+.066+i**1.29*(.092 if cine else .022),.397*np.exp(-i*.147),rng.uniform(-.71,.71),rng.uniform(41.,84.))
 for i in range(69 if cine else 22):
  t=hit+rng.uniform(.011,3.76 if cine else 1.04)
  put(t,.31,lambda a,N,E:E(.0005,.023)*(.45*N(650,7802)+N(140,1681)),rng.uniform(.018,.124),rng.uniform(-.9,.9))
 for k1,n0 in enumerate([.046,.087,.135,.224]):
  k=int(S*n0)
  y[k:]+=y[:-k,::-1]*.139*(.812**k1)
 y[:2400]*=np.linspace(0,1,2400)[:,None]
 y[-int(S*.29):]*=np.linspace(1.,0,int(S*.29))[:,None]
 y=.86*np.tanh(1.04*y)
 print('Montaje' if cine else 'Juego',cast,hit,len(y)/S,'pico',abs(y).max(),'RMS',round(np.std(y),3))
 return y
if __name__=='__main__':
 z=pista(False);write('isla/sonido/p3.wav',S,np.int16(z.mean(1)*32767))
 h=np.zeros((int(S*4.4),2));a=round(S*14/24)
 h[a:a+len(z)]=z
 out=np.vstack([pista(True),h])
 write('film/ocaso.wav',S,np.int16(out*32767))
