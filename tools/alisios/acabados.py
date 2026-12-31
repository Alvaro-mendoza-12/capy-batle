"""Tabla periódica RGB8 de materiales para Volumen.gdshader (4 metros por lado)."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter

def generar():
    rng=np.random.default_rng(1051)
    y,x=(np.indices((256,256))+.5)/256
    def ruido(s):
        base=gaussian_filter(rng.normal(size=x.shape),s,mode='wrap')
        return base/base.std()
    def bloques(ancho,alto,junta):
        fila=np.floor(y*alto).astype(int)
        eje=x*ancho+(fila%2)*.5
        azar=rng.normal(size=(alto,ancho))[fila,np.floor(eje).astype(int)%ancho]
        dx=(.5-np.abs((eje%1)-.5))/ancho
        dy=(.5-np.abs(((y*alto)%1)-.5))/alto
        d=np.minimum(dx,dy)*256+ruido(2)*.22
        fondo=np.clip((d-junta)/.75,0,1)
        bisel=np.exp(-((d-junta-1.4)**2))*(np.sign(.5-(y*alto)%1))
        return fondo*.30-.30+.059*azar+.14*bisel
    grano=ruido(.55)*.024+ruido(6)*.036
    adoquin=.56+bloques(5,9,.65)+grano
    madera=.55+bloques(2,12,.43)+ruido((.7,9))*.059+grano
    diversas=np.cos(2*np.pi*x*10)
    teja=.55+bloques(10,12,.37)+grano+.09*diversas
    tabla=np.stack((adoquin,madera,teja),axis=2)
    return np.clip(np.rint(tabla*255),0,255).astype('uint8')

if __name__=='__main__':
    generar().tofile(Path(__file__).resolve().parents[2]/'godot_alisios'/'Acabados.bin')
