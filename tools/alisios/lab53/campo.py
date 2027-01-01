"""Precalcular la senda y el sombreado de Ámbar. Python 3, numpy y scipy."""
from pathlib import Path
import json
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree

root = Path(__file__).resolve().parents[3] / 'godot_alisios'
rng = np.random.default_rng(91823)
n = 384
z, x = (np.indices((n, n)) + .5) / n
X, Z = (x-.5)*112+786, (z-.5)*112-504

def ruido(celdas):
    v = rng.normal(size=(celdas, celdas))
    return map_coordinates(v, (z*celdas, x*celdas), order=3, mode='grid-wrap')

def suave(a,b,v):
    t = np.clip((v-a)/(b-a), 0., 1.)
    return t*t*(3.-2.*t)

# Rojo = distancia con signo al borde del sendero, modulada en dos escalas.
eje = Z+504 + 2.1*np.sin((X-786)*.18)
d = abs(eje + .32*ruido(11) + .115*ruido(49))
ancho = 1.85 + .41*ruido(9) + .58*np.cos(.34*X)
camino = .5 + (ancho-d)*.23
# Verde = luz precalculada del dosel y oclusión en bases, a partir de los mismos anclajes.
luz = np.ones_like(x)
mancha = ruido(53)*.12 + ruido(161)*.085
for k, grupo in json.loads((root/'Villas.json').read_text())['bosque'].items():
    for a,b,h,s in grupo:
        if abs(a-786)>70 or abs(b-504)>70: continue
        dx,dz = (X-a)/s,(Z+b)/s
        planta = int(k[5:])<8
        radio = .54 if planta else .99
        pie = suave(radio+1.08,radio*.69,np.hypot(dx,dz))
        if planta:
            # Sol incidente (-.48, .8, -.36), copa de 5.9 m.
            r = np.hypot((dx-3.43)*.85,dz-2.54)
            sombra = suave(3.96,2.16,r+mancha*3.)
            tronco = suave(.59,.15,abs(.8*dz-.6*dx))*suave(3.3,1.6,r)
            sombra = np.maximum(sombra,tronco*(dx>0))
        else:
            sombra = suave(1.25,.81,np.hypot(dx-.42,dz-.36))
        luz = np.minimum(luz,1.-np.maximum(.82*pie,.68*sombra))
# Azul = pinceladas teselables de hojas, grava y briznas.
manchas = .48+.09*ruido(10)+.072*ruido(29)+.05*ruido(70)
for _ in range(6800):
    i,j=rng.integers(n,size=2)
    a=rng.random()*np.pi
    u,v=np.mgrid[-6:7,-6:7]
    r=(u*np.sin(a)+v*np.cos(a))**2/1.37+(u*np.cos(a)-v*np.sin(a))**2/10.8
    zona=np.ix_((i+np.arange(-6,7))%n,(j+np.arange(-6,7))%n)
    manchas[zona]+=suave(1.5,.3,r)*rng.uniform(-.21,.23)
# Alfa = pequeñas lajas. Distancia a bordes de celdas que se repiten en ambos ejes.
def lajas(cantidad):
    puntos=rng.uniform(size=(cantidad,2))
    uv=np.stack((x+.005*ruido(23),z+.007*ruido(21)),-1)%1
    dist,tag=cKDTree(puntos,boxsize=1.).query(uv,k=2)
    borde=(dist[:,:,1]-dist[:,:,0])*np.sqrt(cantidad)
    v=rng.normal(size=cantidad)[tag[:,:,0]]
    return .5+.075*v-.31*suave(.068,0.,borde)+.11*suave(.16,.064,borde)
roca= .72*lajas(104)+.28*lajas(440)+.045*ruido(82)
datos=np.stack((camino,gaussian_filter(luz,.55),manchas,roca),-1)
(root/'Ambar.bin').write_bytes(np.rint(np.clip(datos,0.,1.)*255).astype('uint8').tobytes())
