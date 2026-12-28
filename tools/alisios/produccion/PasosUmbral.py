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
capa('cambio',27,.31);capa('cambio',410,.3);capa('cambio',606,.3)
for k,i,ev,v in eventos:
 if ev=='preparar':
  capa('aire',k,.43)
  if i!=0:
   for j in range(1,11 if i==3 else 4):
    capa("pulso",k+j*24-1,.10+j*.005,.07*(-1)**j,.77+.0552*j)
 elif ev=='especial':capa('p%d'%i,k-18,.61 if i==0 else .88,.14 if i==0 else -.085)
 elif ev=='contrarrestar':capa('metal',k,.51)
 elif ev=='bala':capa('tiro05',k,.82)
 elif ev=='impacto_balas':capa('contacto',k+1,.36,.15)
 elif ev in ('impulso','pisada'):capa('aire' if ev=='impulso' else 'pesado',k,.46 if ev=='impulso' else .36)
for frame in [464,471,529,537,578,585,592]:
 capa('pesado',frame,.085,.125 if frame%2 else -.125,1.75)
pista[-7500:]*=np.linspace(1,0,7500)[:,None]
pista=np.tanh(pista*1.24)*.79
pista=pista*.69/abs(pista).max()
print(n,len(pista)/hz,abs(pista).max(),np.sqrt((pista**2).mean()))
wavfile.write('film/Umbral.wav',hz,(pista*32767).astype('i2'))
