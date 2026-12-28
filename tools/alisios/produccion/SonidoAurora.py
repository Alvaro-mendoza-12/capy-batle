from pathlib import Path
from scipy.io import wavfile
import numpy as np,json
eventos=json.load(open("assets/juego/notas.json"))
n=len(json.load(open("assets/juego/cortes.json")))
hz=48000
def capa(nombre,k,g,pan=0.,pitch=1.):
 sr,raw=wavfile.read('isla/sonido/'+nombre+'.wav')
 assert raw.dtype==np.int16
 samples=raw.astype(float)/32768.
 if samples.ndim==2:samples=samples.mean(1)
 x=np.arange(0,len(samples),pitch*sr/hz)
 mono=np.interp(x,np.arange(len(samples)),samples)
 a=round(2000*k)
 b=min(a+len(mono),len(pista))
 if b<=a:return
 pista[a:b]+=mono[:b-a,None]*(g*np.array([1.-pan,1.+pan]))
pista=np.zeros((n*2000,2))
from scipy.signal import sosfilt,butter
fotos=json.load(open('assets/juego/br.json'))[0]
cortes=json.load(open('assets/juego/cortes.json'))
# Viento entre las hojas, sin música. En el interior se atenúa el aire exterior.
rng=np.random.default_rng(211)
x=np.arange(len(pista))/hz
nivel=(1.-.63*np.exp(-((x-15.7)/.75)**4))*(1.+.23*np.sin(x*2.17)+.21*np.sin(x*.76))
for b,(low,high,v) in enumerate([(84.,395.,.013),(395.,1288.,.0038),(2100.,7600.,.0026)]):
 s=butter(2,[low,high],fs=hz,btype='bandpass',output="sos")
 for ch in range(2):
  rr=sosfilt(s,rng.standard_normal(len(pista)))
  pista[:,ch]+=rr*(v/rr.std())*nivel
capa("cambio",1,.41)
for k,i,ev,v,w in eventos:
 if ev=='gesto':capa('aire',k,.51,-.16,1.18)
 elif ev=='tirado':capa('cambio',k,.57,-.31,.86)
 elif ev=='suelo':capa('tesoro',k,.7,.33)
 elif ev=='auxilio':capa("pulso",k,.32,-.25,.82)
 elif ev=='rescate':capa('tesoro',k,.68,.18,.87)
 elif ev in ('baja','derribo'):
  capa('golpe',k,.67,.11,.86)
  capa('pesado',k+18,.55,.05,.64)
  if ev=='baja':capa('vuelta',k+8,.54,-.14,.63)
 elif ev=='especial':
  capa('p%d'%i,k-18,.86,-.05)
  capa('aire',k-2,.48,.23,.81)
  capa('pulso',k-22,.33,.09,1.03)
 elif ev=='onda':
  capa('pesado',k,.81,.04,.61 if i==3 else .82)
  capa('golpe',k,.46)
  for j in range(3):
   capa('aire',k+2+j*9,.26+j*.05,(-1)**j*.5,.76-j*.095)
   if i==2:capa('metal',k+8+j*10,.46,.44*(-1)**j,1.2-j*.145)
   if i in (1,3):capa('pesado',k+5+j*10,.5-.09*j,.41*(-1)**j,.57-j*.092)
for k in (348,1248):
 capa('cierre',k,.72)
 capa('aire',k+9,.42,.11)
 capa('tesoro',k+26,.31,-.15,1.07)
pista[:5800]*=np.linspace(0,1,5800)[:,None]
pista[-7500:]*=np.linspace(1,0,7500)[:,None]
pista=np.tanh(pista*1.24)*.79
pista=pista*.69/abs(pista).max()
print(n,len(pista)/hz,abs(pista).max(),np.sqrt((pista**2).mean()))
wavfile.write('film/Aurora.wav',hz,(pista*32767).astype('i2'))
