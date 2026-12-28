from PIL import Image,ImageFilter,ImageFont,ImageDraw
from ctypes import *
from pathlib import Path
from functools import lru_cache
import numpy as np
from Pistas import golpes,ease
glow=CDLL('./Luz.so').brillo
glow.argtypes=[c_int,c_int]+[c_void_p]*6
glow.restype=None
pal=['60faff','ffaf37','83e6ff','f991ff','b8ff76','ffc073','6cf3ff']
names=['Bruna','Rolo','Numa','Lila','Kiro','Yuna','Taro']
def font(n,size,fallback):
 path=Path('/usr/share/fonts/truetype/artifacts')/n
 return ImageFont.truetype(str(path) if path.exists() else fallback,round(size))
@lru_cache(None)
def titulo(w,j,txt):
 z=w/1920
 img=Image.new('RGBA',(int(892*z),int(182*z)))
 d=ImageDraw.Draw(img);ac='#'+pal[j]
 def letra(x,y,msg,tip,col):
  d.text((round(x*z),round(y*z)),msg,font=tip,anchor='lm',fill=col,stroke_width=max(1,round(z*1.7)),stroke_fill=(4,10,28,140))
 j0=font('montserrat/Montserrat_700Bold.ttf',z*26,'DejaVuSans-Bold.ttf')
 j1=font('lora/Lora_700Bold_Italic.ttf',z*59,'DejaVuSerif-Bold.ttf')
 for n in [7,15]:
  d.polygon([((32+dx*n)*z,(42+dy*n*(1.75 if n>8 else 1.63))*z)for dx,dy in [(0,-1),(1,0),(0,1),(-1,0)]],fill='#fff9e8' if n==7 else ac)
 letra(66,42,'  '.join(names[j].upper()),j0,ac)
 d.line((z*36,z*80,z*452,z*80),fill=ac,width=max(1,int(2*z)))
 letra(28,129,txt,j1,'#fffdf0')
 return img
@lru_cache(None)
def fondo(w,h):
 y,x=np.ogrid[:h,:w]
 a=np.maximum(0.,1.-x/(.45*w))**.87
 b=np.minimum(1.,(y/(.38*h))**.9)
 d=np.zeros((h,w,4),'u1')
 d[:]=[4,8,23,0];d[:,:,3]=np.uint8(a*b*187)
 return Image.fromarray(d)
def terminar(img,j,T,k,title,act,tint,boom,shock,charge,xy):
 h,w=img.shape[:2]
 a=Image.fromarray(img).convert('RGB').resize((w//4,h//4),Image.Resampling.BILINEAR)
 a=np.array(a,dtype=np.float32)
 y=np.maximum(0,(a.max(2)-156.)/99.)**1.4
 b=Image.fromarray((a*y[:,:,None]).astype('uint8'))
 halo=np.asarray(b.filter(ImageFilter.GaussianBlur(w/630)))
 nube=np.asarray(b.resize((w//16,h//16)).filter(ImageFilter.GaussianBlur(w/619)).resize(b.size,Image.Resampling.BILINEAR))
 rayo=np.asarray(b.resize((w//48,h//4)).filter(ImageFilter.GaussianBlur(w/621)).resize(b.size,Image.Resampling.BILINEAR))
 out=np.empty_like(img); t=T-(26 if T<26+54*golpes[j] else 26+54*golpes[j])
 wave=1.-(1.-max(0,min(t/12,1)))**2
 p=np.float32([charge,act,boom,shock,*xy,.07+.82*wave,float(t>0)*(1.-ease(t/14)),*tint])
 glow(w,h,*(v.ctypes.data for v in (img,out,halo,nube,rayo,p)))
 if k<36:
  a=ease((k+3)/10)*(1.-ease((k-25)/11))
  im=Image.fromarray(out)
  im.alpha_composite(fondo(w,int(h*.259)),(0,int(h*.742)))
  obj=titulo(w,j,title)
  im.alpha_composite(obj,(int((.035-(1.-a)*.04)*w),int(h*.753)))
  y0=int(h*.742)
  out[y0:]=np.array(Image.blend(Image.fromarray(out[y0:]),im.crop((0,y0,w,h)),a))
 return out
