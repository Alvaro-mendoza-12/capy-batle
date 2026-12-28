from Optica import font,pal
from PIL import Image,ImageDraw
from functools import lru_cache
from Pistas import golpes
@lru_cache(None)
def tipo(z,pt):
 return font('montserrat/Montserrat_700Bold.ttf',z*pt,'DejaVuSans-Bold.ttf')
def panel(img,j,tick,k):
 h,w=img.shape[:2];z=w/1280
 t=min(tick/24.,10.);f=t/10
 etiqueta=('CARGA' if j==3 else 'CARGA  ×7,5') if f<1 else ('IMPACTO' if tick>=240+54*golpes[j] else 'CÉNIT')
 ac='#'+pal[j]
 im=Image.new('RGBA',(round(407*z),round(97*z)))
 d=ImageDraw.Draw(im)
 def rect(x,y,xx,yy,c):d.rectangle((round(x*z),round(y*z),round(xx*z),round(yy*z)),fill=c)
 def texto(x,y,txt,n,col,align='lm'):d.text((round(x*z),round(y*z)),txt,font=tipo(z,n),anchor=align,fill=col)
 d.rounded_rectangle((0,0,im.width-1,im.height-1),radius=round(12*z),fill='#050c1bce',outline='#c5d6f334',width=1)
 texto(20,25,etiqueta,15,ac)
 texto(385,25,("%.1f s"%t).replace('.',','),19,'#ffffff','rm')
 for i in range(10):
  x=20+i*37
  rect(x,44,x+33,50,'#34455b')
  if t>i:rect(x,44,x+33*min(t-i,1),50,ac)
 texto(20,73,('%d m²'%round(max(20.,t*50))),21,'#fff9eb')
 texto(385,73,('RADIO  %.2f m'%((max(20.,t*50)/3.14159265)**.5)).replace('.',','),15,'#d2dff7','rm')
 x=w-im.width-round(32*z);y=h-im.height-round(28*z)
 roi=img[y:y+im.height,x:x+im.width]
 import numpy as np
 roi[:]=np.array(Image.alpha_composite(Image.fromarray(roi),im))
