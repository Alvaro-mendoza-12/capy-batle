"""Field of terrain exposure and projected shade, baked once for all devices.

Run from tools with numpy/scipy. The two output arrays are sampled as linear
R8, not sRGB. The field is laid out as (Z,X), in the game's coordinate system.
"""
import json
from pathlib import Path
import numpy as np
from scipy.ndimage import zoom, gaussian_filter

BASE=Path(__file__).resolve().parents[2]/'godot_alisios'
n=2048
scale=n/4000
height=np.fromfile(BASE/'Cota.bin',dtype='<f4').reshape(801,801)[::-1]
world=json.loads((BASE/'Villas.json').read_text())
heights=zoom(height,n/801,order=1)
dz,dx=np.gradient(heights,1/scale)
# Sun from the left, behind the plaza. Sample the surrounding ridge at multiple scales.
light=(.8+.48*dx+.36*dz)/np.sqrt(1+dx*dx+dz*dz)
shade=np.zeros((n,n),np.float32)
for step in (2,4,8,13,22,36,64):
    higher=np.roll(heights,(step,round(1.3*step)),axis=(0,1))-heights
    np.maximum(shade, np.clip(higher/(step*2.9)-.56,0,1),out=shade)
ambient=np.clip(gaussian_filter(heights,4.5)-heights,0,5)
cover=np.zeros_like(shade)

def footprint(x,z,w,h,opacity,angle=0.):
    i,j=(x+2000)*scale,(z+2000)*scale
    w,h=max(1.,w*scale),max(1.,h*scale)
    r=int(max(w,h)*1.55+2)
    row=slice(max(0,int(j)-r),min(n,int(j)+r+1))
    col=slice(max(0,int(i)-r),min(n,int(i)+r+1))
    y0,x0=np.ogrid[row,col]
    x0=x0+.5-i;y0=y0+.5-j
    c,s=np.cos(angle),np.sin(angle)
    u=(x0*c-y0*s)/w;v=(x0*s+y0*c)/h
    alpha=np.clip(1.32-(u*u+v*v),0.,1.)*opacity
    np.maximum(cover[row,col],alpha,out=cover[row,col])
for kind,items in world['bosque'].items():
    tree=int(kind[5:])<8
    for x,y,_,m in items:
        if tree:
            footprint(x+3.1*m,-y+2.3*m,5.7*m,3.6*m,.81,-.64)
            footprint(x,-y,1.9*m,1.65*m,.94)
        else:
            footprint(x+.32*m,-y+.23*m,1.17*m,.96*m,.92,-.64)
for town in world['towns']:
    for house in town['homes']:
        footprint(house['x']+2,-house['y']+1.6,house['w']+3,house['d']+3,.88,house['a'])
    footprint(town["x"]+6,-town["y"]+4.5,15.1,6.5,.78,-.64)
for x,y,r in world['bases']:
    footprint(x+r*.66,-y+r*.49,r*2.1,r*1.32,.88,-.64)
field=.58+.34*(light-.8)-.22*shade-.028*ambient-.29*gaussian_filter(cover,.49)
def bake(name, values):
    np.rint(values.clip(0,1)*255).astype('u1').tofile(BASE/name)
bake('Exposicion.bin',field)
# Two independent bands sampled at different scales, with seamless edges.
rng=np.random.default_rng(804)
noise=np.zeros((256,256))
for size,weight in [(8,.36),(16,.23),(32,.18),(64,.13),(128,.11),(256,.08)]:
    a=rng.standard_normal((size,size))
    noise+=weight*zoom(a,256/size,order=3,mode='grid-wrap',grid_mode=True)
bake('Detalle.bin',.5+noise*.38)
