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
last=-1;fase=0
for k,j,_,_,sec,u in cortes:
 a=fotos[k][0][j];p=a[18]%.5
 if last==j and p<fase-.18 and a[16]>.65 and a[15]<.009 and a[4]!=7:
  capa('pesado',k,.14 if a[16]>4 else .089,.11 if a[18]>.5 else -.11,1.6+.28*rng.random())
 last=j;fase=p
for k,i,ev,v,w in eventos:
 if ev=='bala':capa('tiro%02d'%w,k,.95 if w==1 else .72,-.11 if w==1 else .11)
 elif ev=='recargar':capa('carga%02d'%w,k,.69)
 elif ev=='cargador':capa('cambio',k-1,.33)
 elif ev=='especial':capa('p%d'%i,k-18,.98,-.05)
 elif ev=='onda':capa('pesado',k,.75,.04,.71);capa('golpe',k,.49)
 elif ev in ('impulso','pisada'):capa('aire' if ev=='impulso' else 'pesado',k,.49 if ev=='impulso' else .45)
 elif ev=='ventana':capa('cambio',k+10,.19,-.19,1.34)
 elif ev=='arma':
  capa('aire',k+5,.64,-.12,1.28);capa('metal',k+10,.48,.21,1.09)
 elif ev=='esquiva':capa('aire',k,.57,.16,.85)
for j in range(3):capa("pulso",489+24*j,.21+j*.062,.07*(-1)**j,1.2+.058*j)
pista[:5800]*=np.linspace(0,1,5800)[:,None]
pista[-7500:]*=np.linspace(1,0,7500)[:,None]
pista=np.tanh(pista*1.24)*.79
pista=pista*.69/abs(pista).max()
print(n,len(pista)/hz,abs(pista).max(),np.sqrt((pista**2).mean()))
wavfile.write('film/Estela.wav',hz,(pista*32767).astype('i2'))
