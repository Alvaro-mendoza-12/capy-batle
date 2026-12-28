from pathlib import Path
import json,numpy as np
from ctypes import *
P=c_void_p;I=c_int
uif=Path("Edicion.py").read_text()
exec(uif.split("proc=None")[0])
cArc=cf("arc",None,P,DD,DD,DD,DD,DD);cDraw=cf("stroke",None,P)
cImage=cf("image_surface_create_from_png",P,ST);cTile=cf("set_source_surface",None,P,P,DD,DD)
cSave=cf("save",None,P);cLoad=cf("restore",None,P);cMove=cf("translate",None,P,DD,DD);cPaint=cf("paint",None,P)
from PIL import Image
# El framebuffer usa orden RGBA. Las miniaturas se componen con alfa premultiplicado.
mini=[np.asarray(Image.open(Path("isla","fichas",f"{j:02d}.png")).convert("RGBa")).copy() for j in range(45)]
fichas=[csurf(P(m.ctypes.data),0,768,320,768*4)for m in mini]
mapaArr=np.asarray(Image.open('isla/Carta.bin').convert("RGBA")).copy()
mapaImg=csurf(P(mapaArr.ctypes.data),0,1024,1024,4096)
fns=uif[uif.index(' def color'):uif.index(" # Plano superior")].replace('r,g,b=bytes.fromhex(h)','r,g,b=bytes.fromhex(h[:6]);a*=int(h[6:],16)/255 if len(h)>6 else 1').replace('cset(cr,b/255,g/255,r/255','cset(cr,b/255,g/255,r/255')
fns=fns.replace("color('0a1730',a*.92)","color('0a1730',a*.92*(int(col[6:],16)/255. if len(col)>6 else 1.))")
exec("""def overlay(rgba,commands):
 H,W=rgba.shape[:2]
 surf0=csurf(P(rgba.ctypes.data),0,W,H,4*W)
 cr=ccreate(surf0);cscale(cr,W/1280,W/1280);cjoin(cr,1)
"""+fns+"""
 for q in commands:
  code,x,y,*v=q
  if code==0:slab(x,y,*v)
  elif code==1:
   msg,sz,col,an=v
   label(msg,x,y,sz,col,an,3.3,1.,b'Jost')
  elif code==2:
   rad,col,sw=v;color(col);cArc(cr,x,y,rad,0.,6.2832)
   if sw<0:cfill(cr)
   else:cwidth(cr,sw);cDraw(cr)
  elif code==3:
   x2,y2,col,sw=v;color(col);cwidth(cr,sw);cmove(cr,x,y);cline(cr,x2,y2);cDraw(cr)
  elif code==6:
   w,id0=v;cSave(cr);cMove(cr,x,y);cscale(cr,w/768,w/768);cTile(cr,fichas[int(id0)],0,0);cPaint(cr);cLoad(cr)
  elif code==5:
   w,h,c,rr=v;rr=min(rr,w/2,h/2);color(c)
   for u,t,q0 in [(x+w-rr,y+rr,-1),(x+w-rr,y+h-rr,0),(x+rr,y+h-rr,1),(x+rr,y+rr,2)]:cArc(cr,u,t,rr,q0*1.5707963,(q0+1)*1.5707963)
   cfill(cr)
  elif code==4:
   cSave(cr);cMove(cr,x,y);cscale(cr,v[0]/1024,v[0]/1024);cTile(cr,mapaImg,0,0);cPaint(cr);cLoad(cr)
 cdestroy(cr);cfree(surf0)
 return rgba
""")
if __name__=="__main__":
 for j,cmd in enumerate(json.load(open("assets/ui.json"))):
  a=np.full((720,1280,4),[44,98,119,255],dtype='u1')
  Image.fromarray(overlay(a,cmd)[:,:,:3]).save('prev/ui%d.jpg'%j,quality=93)
