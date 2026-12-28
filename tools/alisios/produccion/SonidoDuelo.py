"""Sonidos del juego sincronizados al reloj del ensayo, a 24 Hz."""
from scipy.io import wavfile
import numpy as np
frecuencia=48000
pista=np.zeros((230*2000,2))
def sumar(nombre,t,volumen,pan=0.):
    sr,wav=wavfile.read('isla/sonido/'+nombre+'.wav')
    assert sr==frecuencia and wav.dtype==np.int16
    voz=wav.astype(float)/32768
    inicio=round(t*sr)
    n=min(len(voz),len(pista)-inicio)
    pista[inicio:inicio+n]+=voz[:n,None]*(volumen*np.array([1-pan,1+pan]))
for t in (0,2):
    sumar('aire',t,.42)
for t in (3,4,5,6):
    sumar('pulso',t,.16)
sumar('p0',120/24-.75,.70,.15)
sumar('p3',161/24-.75,.85,-.10)
sumar('metal',150/24,.38)
pista[-1800:]*=np.linspace(1,0,1800)[:,None]
pista=np.tanh(1.7*pista/abs(pista).max())*.82
wavfile.write('film/duelo.wav',frecuencia,(pista*32767).astype('i2'))
