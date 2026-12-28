import subprocess
CR=CDLL("libcairo.so.2")
def cf(name,tp,*args):
 fn=getattr(CR,'cairo_'+name);fn.restype=tp;fn.argtypes=list(args);return fn
DD=c_double;ST=c_char_p
csurf=cf("image_surface_create_for_data",P,P,I,I,I,I)
ccreate=cf("create",P,P);cdestroy=cf("destroy",None,P);cfree=cf("surface_destroy",None,P)
cscale=cf("scale",None,P,DD,DD);cmove=cf("move_to",None,P,DD,DD);cline=cf("line_to",None,P,DD,DD);cclose=cf("close_path",None,P)
cfill=cf("fill",None,P);cset=cf("set_source_rgba",None,P,DD,DD,DD,DD);cfont=cf("select_font_face",None,P,ST,I,I);csize=cf("set_font_size",None,P,DD);cext=cf("text_extents",None,P,ST,P)
ccurve=cf("text_path",None,P,ST);cwidth=cf("set_line_width",None,P,DD);cstroke=cf("stroke_preserve",None,P);cjoin=cf("set_line_join",None,P,I)
proc=None
names=['BRUNA','ROLO','NUMA','LILA','KIRO','YUNA','TARO']
tints=['42efff','ff8a31','8edfff','ef92ff','b1ff6a','ff84b2','ffbe4a']
locs=['LOS MOLINOS','BASTIÓN BOREAL','BOSQUE DE ÁMBAR','PUERTO BRISA']
def export(idx,pixels,M):
 global proc
 m,duo,ofs,num,win,end=frames[idx]
 t=(idx%240)/24+1/48
 rgba=np.ascontiguousarray(pixels)
 surf0=csurf(P(rgba.ctypes.data),0,W,H,4*W)
 cr=ccreate(surf0);cscale(cr,W/1280,W/1280);cjoin(cr,1)
 def color(h,a=1.):
  r,g,b=bytes.fromhex(h);cset(cr,b/255,g/255,r/255,min(1,max(0,a)))
 def slab(x,y,w,h,shade,a=1.,sk=0):
  color(shade,a);cmove(cr,x+sk,y);cline(cr,x+w+sk,y);cline(cr,x+w,y+h);cline(cr,x,y+h);cclose(cr);cfill(cr)
 def label(s,x,y,sz,col='ffffff',an=.5,ol=0,a=1.,f=b'Barlow Condensed'):
  cfont(cr,f,0,1);csize(cr,sz);arr=(DD*6)();v=s.encode('utf8');cext(cr,v,byref(arr))
  cmove(cr,x-an*arr[4],y);ccurve(cr,v)
  if ol:
   color('0a1730',a*.92);cwidth(cr,ol);cstroke(cr)
  color(col,a);cfill(cr);return arr[4]
 # Plano superior
 slab(497,17,286,54,'091b31',.94)
 label('ALISIOS    /    0%d'%(m+1),640,35,13,'ffce70',f=b'Jost')
 label(locs[m],640,61,26)
 for j,q in enumerate(duo):
  k=q[0];hue=tints[k];hp=q[6];shield=q[7];t0=1-j*2
  def panel(x,y,w,h,col,alpha=1,sk=0):slab(x if j==0 else 1280-x-w,y,w,h,col,alpha,-sk*t0)
  panel(26,17,462,54,'08172b',.93,-15);panel(26,17,6,54,hue,1,-15)
  panel(45,54,423,10,'52677b',.68,3)
  retro=frames[max(240*m,idx-8)][1][j][6]
  panel(45,54,423*retro/100,10,'fff1e1',1,3)
  panel(45,54,423*hp/100,10,hue if hp>23 else 'ff4e5f',1,3)
  panel(45,54,423*hp/100,2,'ffffff',.46,3)
  for step in range(1,10):panel(45+step*42.3,54,2,10,'071e32',.52,2)
  if shield>0:
   panel(45,67,423*shield/100,5,'6cd5ff',1,1)
   label('+'+str(int(shield)),393 if not j else 887,46,23,'96e6ff')
  label(names[k],51 if not j else 1229,47,30,'ffffff',j,f=b'Jost')
  label(str(int(hp)),465 if not j else 815,47,29,hue if hp>23 else 'ff6864',1-j)
  if q[9] and win==-1:
   s=q[9].upper();sw=max(146,len(s)*13+36)
   panel(36,627,sw,47,'06162e',.91,-12);panel(36,627,6,47,hue,1,-12)
   label(s,60 if not j else 1220,660,28,hue,j)
 # Números anclados al rival
 for j in range(2):
  recent=[a for a in events[m][1] if a[1]==1-j and -.000001<=t-a[0]<.56]
  for h,(ts,src,amt,hp0,absorb,guard) in enumerate(reversed(recent)):
   q=duo[j];u0=(t-ts)/.56
   point=M@np.array([q[1],1.58,q[2],1])
   x=max(87,min(1193,640+640*point[0]/point[3]+(-1 if j==0 else 1)*(126+u0*44+25*h)))
   y=max(132,360-360*point[1]/point[3]-43*u0)+h*42
   alpha=min(1.,(1-u0)*4.1)
   label('−%d'%amt,x,y,42+11*(amt>25)+10*(1-u0)**4,'ffdf77' if amt>=25 else 'ffffff',.5,6,alpha)
   note=('ESCUDO −%d'%absorb if absorb else 'BLOQUEO' if guard else '')
   if note:label(note,x,y+21,21,'b1f8ff',.5,4,alpha)
 if win>=0 and t-end>.09:
  k=duo[win][0];a1=min(1,(t-end-.09)*8)
  slab(425,588,430,92,'04132a',.94*a1,22);slab(425,676,430,4,tints[k],a1,1)
  label('K.O.    /    VICTORIA',640,618,19,tints[k],.5,0,a1,b'Jost')
  label(names[k],640,661,47,'ffffff',.5,0,a1,b'Jost')
 cdestroy(cr);cfree(surf0)
 if os.getenv('MUESTRA'):
  Image.fromarray(rgba[:,:,:3]).save('prev/h%03d.jpg'%idx,quality=94)
  return
 if proc is None:
  proc=subprocess.Popen(['ffmpeg','-nostdin','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',str(W)+'x'+str(H),'-r','24','-i','-','-vf','scale=1920:1080:flags=lanczos','-pix_fmt','yuv420p','-c:v','libx264','-threads','3','-crf','14','-preset','veryfast','film/r%d.mp4'%m],stdin=subprocess.PIPE)
 proc.stdin.write(rgba)
def finish():
 global proc
 proc.stdin.close();assert proc.wait()==0;proc=None
