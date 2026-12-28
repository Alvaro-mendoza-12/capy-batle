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
cortes=json.load(open("assets/juego/cortes.json"))
fotos=json.load(open("assets/juego/br.json"))[0]
# Mezcla espacial basada en el encuadre y en la separación real en cada fotograma.
cam=json.load(open('assets/juego/pistas.json'))
from Encuadre import plano
cc=np.array([[x[:4]for x in fr[0]] for fr in fotos])
def panorama(k,i):
 j=cortes[k][1];c=cam[k];xy=cc[k,j,:3]
 cen=xy+np.array([c[2],c[3],c[7]]);eye=cen+np.array(c[4:7])
 if k>=468:eye,cen=plano(k,j,eye,cen,xy,cc)
 v=cen-eye;v=v/(np.linalg.norm(v)+.001)
 delta=cc[k,i,:3]-xy
 derecha=np.array([-v[2],0.,v[0]])
 return (1./(1.+.112*np.linalg.norm(delta)),.58*np.tanh(np.dot(delta,derecha)*.22))
for k,i,ev,v,otro in eventos:
 g,pan=panorama(k,i)
 w=fotos[k][0][i][11]
 if ev=='preparar':capa('aire',k,.39*g,pan)
 elif ev=='especial':capa('p%d'%i,max(0,k-17),.72*g,pan)
 elif ev=='onda':capa('pesado',k,.36*g,pan,.8)
 elif ev in ('contrarrestar','bloqueo','campo'):capa('metal',k,.32*g,pan,.76 if ev=='campo' else 1.15)
 elif ev=='bala':capa('tiro%02d'%w,k,.54*g,pan,.98+.04*np.sin(k))
 elif ev=='recargar':capa('carga%02d'%w,k,.43*g,pan)
 elif ev in ('impacto_balas','impacto_filo'):capa('contacto' if ev=='impacto_balas' else 'golpe',k,.26*g,pan)
 elif ev in ('impulso','esquiva','arma'):capa('aire',k,.36*g,pan,.96 if ev=='impulso' else 1.24)
 elif ev in ('pisada','aterrizar'):capa('pesado',k,.46*g,pan,1.18)
 elif ev in ('botin','salud'):capa('tesoro',k,.36*g,pan)
 elif ev=='baja':capa('pesado',k,.37,pan,.7);capa('cambio',k+1,.33)
 elif ev=='victoria':capa('cierre',k+1,.53)
for k,(_,j,*rest) in enumerate(cortes):
 a=fotos[k][0][j]
 if k==0:capa('aire',0,.44,-.04,.54)
 if k==42:capa('aire',42,.29,.16,.75)
 if k>0 and j!=cortes[k-1][1]:capa('aire',k-4,.065,0.,1.62)
 if k and a[16]>1.8 and not a[12] and a[15]<.05 and a[18]%0.5<fotos[k-1][0][j][18]%0.5:
  capa('pesado',k,.087,.10 if a[18]<.5 else -.10,1.67)
pista[-19000:]*=np.linspace(1,0,19000)[:,None]
pista[:3000]*=np.linspace(0,1,3000)[:,None]
pista=np.tanh(pista*1.07)
pista*=.68/abs(pista).max()
print(n,len(pista)/hz,abs(pista).max(),np.sqrt((pista**2).mean()))
wavfile.write('film/Cerco.wav',hz,(pista*32767).astype('i2'))
