"""Reajusta al montaje los siete sonidos del juego y sintetiza los impactos en estéreo."""
import numpy as np
from pathlib import Path
from scipy.io import wavfile
from scipy.signal import butter,sosfilt
from Pistas import plan,N,fps,orden,golpes,duraciones
fs=48000
seq=np.split(np.array(plan()),np.cumsum(duraciones)[:-1])
t=np.arange(fs*N//fps)/fs
rng=np.random.default_rng(704)
def ruido(lo,hi):
 x=sosfilt(butter(3,(lo,hi),btype='bandpass',fs=fs,output='sos'),rng.normal(size=len(t)))
 return x/np.std(x)
def velo(x,sube,baja):
 return np.exp(-np.where(x<0,(x/sube)**2,x/baja))
def seno(p):return np.sin(2*np.pi*p)
def ambiente(y,st):
 out=y.copy()
 for delay,v in [(.127,.14),(.227,.093),(.356,.072),(.46,.068),(.56,.045)]:
  d=int((delay+.018*st*rng.random())*fs)
  out[d:]+=y[:-d]*v
 return out
def compas(j,jj):
 global t
 t=np.arange(fs*duraciones[jj]//fps)/fs
 etapas=seq[jj][:,1];pares=np.arange(duraciones[jj])/fps
 a=np.interp(t,pares,etapas)
 inicio=np.interp(26,etapas,pares)
 h=np.interp(26+54*golpes[j],etapas,pares)
 sr,raw=wavfile.read('isla/sonido/p%d.wav'%j)
 fuente=np.interp((a-8.)*sr/24,np.arange(len(raw)),raw/32768.,left=0,right=0)
 d=t-h
 x=np.maximum(0,d)
 sub=[48,42,61,41,67,53,41][j]
 centro=fuente*(.59 if j==3 else .72)
 if j==3:
  # La elevación del sello se escucha como presión de aire que sube. El pulso acompaña al medidor.
  w=np.clip(t/inicio,0.,1.)
  centro*=.57+.43*np.clip((t-inicio+.15)/.2,0.,1.)
  envol=w**.7*np.exp(-np.maximum(0.,t-inicio)*5.)
  centro+=envol*(.086*ruido(96,315)+.051*ruido(1001,2950)+.113*seno(42.*t+t**2*3.37))
  for paso in range(1,11):
   d1=t-paso
   centro+=.092*velo(d1,.004,.17)*seno(343.*d1+185.*d1**2)
   centro+=.10*velo(d1,.007,.106)*ruido(215,1046)
 centro+=.39*velo(d,.018,.394)*seno(sub*d+5.72*(1.-np.exp(-x*16.)))
 centro+=.138*velo(d,.056,.19)*ruido(70,246)
 centro+=.095*velo(t-inicio,.19,.104)*ruido(235,2210)
 canales=[]
 for lado in [-1,1]:
  z=.039*ruido(180,910)*velo(d,.149,.577)
  z+=.035*ruido(550,3640)*velo(t-inicio+.056*lado,.228,.283)
  z+=.064*ruido(66,214)*velo(d,.6,.52)
  z+=.026*ruido(870,3100)*velo(d,.41,.092)
  if j==0:
   z+=.067*ruido(275,1770)*velo(d-.27*lado,.49,.63)
   for r in range(26):
    dt=d-rng.uniform(-1.,1.14);z+=.033*velo(dt,.002,.033)*seno(rng.uniform(411,1120)*dt+2600*dt**2)
  if j in [1,3]:
   for r in range(28):
    dt=d-rng.uniform(.021,1.47)
    z+=.089*velo(dt,.002,.036)*ruido(130 if r%2 else 1626,4610)
   z+=.093*ruido(85,321)*velo(d-.23,.26,.44)
  if j==2:
   for r in range(19):
    dt=d-rng.uniform(-.48,.85)
    z+=.032*velo(dt,.002,.148)*seno(rng.uniform(1712,5144)*dt)
    z+=.109*velo(dt,.002,.024)*ruido(822,3200)
  if j==4:
   for r in range(15):
    dt=d-rng.uniform(-1.15,.76);z+=.055*ruido(620,2604)*velo(dt,.062,.085)
   z+=.045*velo(d-.21,.47,.58)*ruido(2360,6581)
  if j==5:
   for v in [-.67,.04,.68]:
    z+=.079*ruido(118,831)*velo(d-v+.036*lado,.21,.13)
   z+=.057*velo(d,.47,.31)*seno(1170*d-527*d*d+3*seno(3.1*d))
  if j==6:
   z+=.128*velo(d,.22,.77)*seno(114*d-41*d*d+1.22*seno(2.3*d))
   z+=.073*ruido(104,621)*velo(d-.43,.26,.68)
  canales.append(ambiente(centro+z,lado))
 out=np.column_stack(canales)
 out*=np.minimum(np.clip(t/.11,0,1),np.clip((t[-1]-t)/.24,0,1))[:,None]
 y=.79*np.tanh(out*(.166/np.sqrt(np.mean(out**2))))
 print(j,round(inicio,3),round(h,3),round(float(np.max(abs(y))),3),flush=True)
 return y
stereo=np.vstack([compas(j,jj) for jj,j in enumerate(orden)])
wavfile.write('film/Cenit.wav',fs,(stereo*32767).astype('int16'))
