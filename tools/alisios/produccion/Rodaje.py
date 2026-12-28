from pathlib import Path
from Pistas import ease,pulso,golpes
import Pistas
from Pantalla import overlay
import subprocess
src=Path('Cine.py').read_text()
exec(src.split('stage=shader')[0])
exec(('model=shader'+src.split('model=shader')[1].split("frames,events=")[0]).replace('joints[64]','joints[108]').replace("color.rgb*1.08","color.rgb*1.035"))
exec("def norm"+src.split("def norm")[1].split("def motion(")[0])
estela=bool(os.getenv("ESTELA"))
if estela:from PlanosEstela import posicion,Prado
prados={}
aurora=bool(os.getenv("AURORA"))
if aurora:from PlanosAurora import camara_aurora
stage=shader("""
layout(location=0) in vec3 p;layout(location=1) in vec3 c;layout(location=2) in float material;
uniform mat4 lens;uniform vec4 estado;uniform float reloj;uniform vec3 actor;
out vec3 world,color;
out float kind;
void main(){
 world=p;kind=material;
 if(material>5.5&&material<6.5)world.x+=.038*sin(p.x+p.z*2.+estado.x*.21);
 if(material>=7.0 && material<7.9){
  float h=max(0.,material-7.);
  vec2 v=world.xz-actor.xz;
  float k=1.-smoothstep(.13,.71,length(v));
  world.xz+=h*clamp(h*3.2,0.,1.)*(vec2(.85,.35)*(.34*sin(dot(p.xz,vec2(.68,.37))+reloj*2.53)+.18*sin(p.z*.95-reloj*4.8))+k*normalize(v+vec2(.0001))*.61);
  world.y-=h*k*.40;
 }
 color=c;gl_Position=lens*vec4(world,1.);
}
""","""
in vec3 world,color;
in float kind;
uniform vec4 estado;uniform vec3 eye,light,actor;
uniform vec3 pies[2];uniform vec3 personajes[7];uniform vec2 botin[7];uniform vec2 grado,centro;uniform vec4 aura;uniform vec3 focal;uniform vec4 pulsos;
out vec4 pix;
uniform float nueva;
float ru(vec2 p){vec3 q=fract(vec3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
float nube(vec2 p){vec2 i=floor(p);vec2 u=fract(p);u=u*u*(3.-2.*u);return mix(mix(ru(i),ru(i+vec2(1,0)),u.x),mix(ru(i+vec2(0,1)),ru(i+vec2(1)),u.x),u.y);}
void main(){
 vec2 xy=world.xz;
 float r=length(world-eye);
 vec3 n=normalize(cross(dFdx(world),dFdy(world)));
 if(kind>9.&&botin[int(kind-9.99)].x>0.5) discard;
 float lam=max(0.,dot(n,light));
 vec3 col=color;
 if(kind<.5){
   col*=.98+.064*sin(xy.x*5.7+xy.y*2.5)+.04*cos(xy.x*4.4-xy.y*.54);
 }
 vec3 fin=col*(vec3(.361,.476,.592)+vec3(.86,.764,.57)*smoothstep(.04,.94,lam))+.007;
 if(nueva>.5 && kind<.5){
  float zona=nube(xy*.48)+.46*nube(xy*1.76)-.73;
  float mezcla=smoothstep(.01,.14,col.g-col.r);
  fin*=1.+.24*zona+(nube(xy*11.)-.5)*.15;
  fin*=mix(vec3(1.),mix(vec3(.60,.94,.93),vec3(1.14,1.19,.74),nube(xy*.17)),mezcla);
 }
 if(kind>6.9&&kind<7.9){fin=col*(.66+.38*abs(dot(light,n)))+vec3(.007);}
 if(kind>.5&&kind<1.5){
  float ripple=.5+.5*sin(dot(xy,vec2(3.54,5.5))+.75*sin(xy.y*3.)+estado.x*.12);
  fin=mix(vec3(.016,.337,.517),vec3(.11,.72,.79),.46*ripple)+.143*pow(ripple,12.);
 }
 if(r<75.&&kind<6.6){
  float ao=0.;
  for(int i=0;i<7;i++){
   vec3 b=world-personajes[i];
   vec2 q=b.xz+vec2(.12,.055);
   ao+=exp(-dot(q,q)*3.79)*.61*(1.-smoothstep(.11,.91,abs(b.y)));
  }
  for(int a=0;a<2;a++){
   vec3 v=world-pies[a];
   ao+=exp(-dot(v.xz,v.xz)*21.)*.92*(1.-smoothstep(.025,.27,abs(v.y)));
  }
  fin*=1.-min(.916,ao);
 }
 if(kind>8.)fin+=vec3(.35,.16,.018)*(.85+.65*sin(estado.x*.21));
 vec3 c=pow(max(fin,vec3(.0001)),vec3(.45455));
 c=mix(vec3(dot(c,vec3(.22,.53,.25))),c,1.12);
 float fog=clamp(1.-exp(-max(r-3.,0.)*.00372),0.,.988);
 if (length(eye-actor)>205.)fog*=.305;
 float storm=length(xy-centro)-estado.y;
 if(storm>0.) {
   float line=pow(.5+.5*sin(1.5*storm+estado.x*2.5),5.);
   c=mix(c,vec3(.385,.192,.82)+line*vec3(.18,.19,.25),.57);
 }else c+=vec3(.18,.61,.89)*(1.-smoothstep(0.,.35,abs(storm)));
 c=mix(c,vec3(.592,.829,.946),fog);
 float foco=length(world-focal);
 float destello=exp(-.16*pow(abs(length(world-actor)-1.55),2.));
 c*=mix(vec3(1.),vec3(.81,.88,1.03),aura.w*.54);
 c*=mix(vec3(1.),vec3(.178,.217,.422),aura.w);
 float radio=length(world.xz-focal.xz);
 float pulso=.7+.3*sin(8.2*estado.x*.04+radio*3.4);
 c+=aura.w*aura.rgb*exp(-.218*foco*foco)*vec3(.08,.108,.16);
 c+=aura.w*aura.rgb*pulso*exp(-.44*(radio-2.8)*(radio-2.8))*.097;
 c+=aura.w*aura.rgb*.088*exp(-.6*length(world-actor));
 c+=aura.rgb*aura.w*.062*destello;
 vec3 luz=mix(aura.rgb,vec3(1.),.22);
 c+=luz*(.065+.25*pulsos.y)*exp(-.09*radio*radio)*aura.w;
 c+=aura.rgb*(.09+.35*pulsos.y)*exp(-.12*foco*foco)*(1.-lam*.38)*aura.w;
 c+=luz*aura.w*exp(-.146*pow(abs(foco-4.7),2.))*(.091+.16*pulsos.y);
 c*=1.-.49*pulsos.x;
 c*=1.-.28*aura.w*exp(-.035*foco*foco);
 if(aura.w>.05){
  float q=atan(world.z-focal.z,world.x-focal.x);
  float r=length(world.xz-focal.xz);
  float rays=pow(.5+.5*sin(q*31.+4.3*sin(10.*q+.042*estado.x)),5.);
  c+=aura.rgb*(.089+ .119*pulsos.y)*rays*exp(-.07*r*r)*aura.w;
  c+=vec3(.077,.17,.286)*aura.w*smoothstep(18.,124.,foco);
 }

 vec2 loc=gl_FragCoord.xy/grado-.5;
 float ang=atan(loc.y,loc.x);
 float fil=pow(.5+.5*sin(ang*157.+cos(ang*37.)*4.33+.124*estado.x),12.);
 c+=aura.w*fil*max(0.,length(loc)-.37)*.47*aura.rgb;
 c*=1.-(.21+.33*aura.w)*length(loc);
 float flame=smoothstep(33.,50.8,estado.x)*(1.-smoothstep(64.,79.3,estado.x));
 float dis=length(world-focal);
 float reflect0=(.67+.19*sin(.83*xy.x+.2*xy.y)+.11*sin(.35*xy.x+.73*xy.y)+.029*cos(9.*xy.x+xy.y));
 float glow=(.147+.396*exp(-.0042*dis*dis)+.497*exp(-.032*dis*dis))*reflect0;
 vec3 night=(aura.rgb*.197)*(.26+.57*(1.-lam));
 c+=aura.w*(.033+.026*lam)*vec3(1.,.47,.15);
 c+=aura.w*flame*(night+(aura.rgb*.49)*glow);
 c+=(aura.rgb*.58)*(1.-smoothstep(2.,11.,dis))*.23*aura.w;
 pix=vec4(c,1.);
}
""")
juego=os.getenv("PARTIDA")
root0="assets/juego/" if juego else "assets/"
F,EV,PUL,win,end=json.load(open(root0+'br.json'))
raw=np.memmap(root0+'luz.bin','u1','r')
cerco=bool(os.getenv('CERCO')) and juego
if cerco:
 zd=CDLL('libzstd.so.1').ZSTD_decompress
 zd.restype=c_size_t;zd.argtypes=[P,c_size_t,P,c_size_t]
def descomprimir(pos,n):
 num=int.from_bytes(raw[pos:pos+4],'little')
 data=np.empty(n*7,np.float32)
 assert pos+num+4<=len(raw) and zd(data.ctypes.data,n*28,raw.ctypes.data+pos+4,num)==n*28
 return data[:n*3].reshape(n,3),data[n*3:].reshape(n,4)
scales=[.611,.633,.574,.54,.596,.525,.63]
cuts=json.load(open(root0+'cortes.json'));hud=Path(root0+'rotulos.txt').read_text().splitlines()
tdata=np.memmap('assets/terreno.bin','u1','r')
tiles=np.array(json.load(open('assets/terreno.json')))
guion=np.array(json.load(open(root0+'pistas.json')))
cache={}
def block(j):
 if j not in cache:
  x,y,l,off,n,m=tiles[j]
  pts=np.frombuffer(tdata,'f',n*7,off);idx=np.frombuffer(tdata,'u4',m,off+n*28)
  if cerco and l==1 and not estela:
   pts=pts.copy()
   xyz=pts.reshape(-1,7)
   for actor in range(7):
    loc=np.array(F[180][0][actor][:3])[[0,2]]
    ids=np.where((xyz[:,6]==4)&(np.hypot(xyz[:,0]-loc[0],xyz[:,2]-loc[1])<3.))[0]
    xyz[ids,6]=10+actor
  cache[j]=Shape(pts,idx,[3,3,1])
 return cache[j]
def shaders(pr,key,a,sz):
 a=np.ascontiguousarray(a,dtype='f')
 getattr(G,'glUniform%dfv'%sz)(G.glGetUniformLocation(pr,key.encode()),len(a),P(a.ctypes.data))
def FX(a):
 G.glUseProgram(flash);mat(flash,'lens',VP.T);G.glBindVertexArray(strip.vao)
 upload(GLB,strip.vbo,a,True);G.glEnable(BLEND);G.glBlendFunc(770,771);G.glDepthMask(0);G.glDrawArrays(4,0,len(a))
def wall(radius,t,centro):
 ang=np.linspace(0,2*pi,150);ran=np.array([np.cos(ang),np.sin(ang)]).T
 a=[]
 for y0,y1,alpha,beta in [(-2,96,.22,.148),(96,180,.148,.0)]:
  for j,w in enumerate(ran[:-1]):
   pts=[]
   for pt in [w,ran[j+1]]:
    x,z=pt*radius+centro;idx=len(pts)
    for y,q in [(y0,alpha),(y1,beta)]:pts.append([x,y,z,.472,.284,.99,q])
   for j0 in [0,1,2,2,1,3]:a.append(pts[j0])
   if j%3==0 and y1<110:
    x,z=w*radius+centro;vec1=ran[j+1]-w
    for j0 in [0,1,2]:
     px,pz=vec1*(min(11.,radius)*.74 if j0==1 else 0.)
     a.append([x+px,130.+25*sin(t+j) if j0==2 else 4.,z+pz,.23,.67,1.,.37 if j0!=2 else .01])
 return np.asarray(a,'f')
def calc_poses(j):
 A=fighters[j][1];out=[];last=-1;blink=0
 for f in F:
  x=f[0][j];k=x[4];u=x[5];ar=A[k];q=u*(len(ar)-1);s0=int(q)
  m=ar[s0]*(1-q%1)+ar[min(s0+1,len(ar)-1)]*(q%1)
  if x[11]>=0 and k in [1,7,8,9,16,24,25,61,62]:
   rig=js[j]['bones'];ref=A[31+int(x[11])*2][0]
   pivot=rig.index("Pecho");armas=[h for h,name in enumerate(rig) if name.startswith(("Clavicula","Brazo.","Mano.","Antebrazo.","Falange","Pulgar","Culata","Cargador","Cerrojo","Boca","Puño","GiroCodo","Dedos"))]
   mat0=np.linalg.inv(ref[pivot])@m[pivot]
   m[armas]=ref[armas]@mat0
  if len(x)>18 and x[16]>.2 and 31<=k<=60 and not x[19]:
   rig=js[j]['bones']
   piernas=[h for h,name in enumerate(rig) if name.startswith(("Pierna.","Rodilla.","Bota.","Punta.","Tobillo.","Apoyo"))]
   pr=A[16 if x[17] else (25 if x[16]>3.9 else 1)]
   t=x[18]*(len(pr)-1);z=int(t)
   parte=pr[z]*(1.-t%1.)+pr[z+1]*(t%1.)
   # Aplicar el desplazamiento de la pelvis a la parte superior para conservar la continuidad de la columna.
   dm=parte[rig.index('Cadera'),3,:3]-m[rig.index('Cadera'),3,:3]
   m[:,3,:3]+=dm
   m[piernas]=parte[piernas]
  if 31<=k<=60 and x[19] and x[11]>=0:
   rig=js[j]["bones"];pivot=rig.index("Pecho")
   ref=A[(8 if x[19]==1 else 61)+int(x[16]>.12)];z=ref[round(x[18]*(len(ref)-1))].copy()
   brazos=[h for h,n in enumerate(rig) if n.startswith(("Clavicula","Brazo.","Mano.","Antebrazo.","Falange","Pulgar","Culata","Cargador","Cerrojo","Boca","Puño","GiroCodo","Dedos"))]
   z[brazos]=m[brazos]@np.linalg.inv(m[pivot])@z[pivot];m=z
  if out and last!=k and cuts[len(out)-1][4]==cuts[len(out)][4]:
   prev=out[-1];blink=2 if k in [17,18,19,22,23]else 3
  if not out or cuts[len(out)-1][4]!=cuts[len(out)][4]:blink=0
  if blink:
   w=blink/4.;m=m*(1-w)+prev*w;blink-=1
  last=k;out.append(m)
 return out
PO=[calc_poses(j) for j in range(7)]
umbral=os.getenv("UMBRAL") and juego
if umbral:
 # Matrices de huesos de la simulación, con la mezcla de manos y rodillas de Godot.
 with open(root0+'postura.bin','rb') as sk:
  for k,j,*_ in cuts:
   m=np.fromfile(sk,'f',16*js[j]['j']).reshape(-1,4,4)
   assert np.isfinite(m).all()
   PO[j][k]=m
  assert not sk.read(1)
if aurora:
 with open(root0+'extras.bin','rb') as sk:
  for k,j,*_ in cuts:
   for g in range(7):
    if g!=j and F[k][0][g][20]:
     PO[g][k]=np.fromfile(sk,'f',16*js[g]['j']).reshape(-1,4,4)
     assert len(PO[g][k])==js[g]['j']
  assert not sk.read(1)
cc=np.array([[h[:4] for h in fr[0]]for fr in F])
pos=cc[:,:,:3].copy()
angles=cc[:,:,3].copy()
for sec in sorted(set(cut[4]for cut in cuts)):
 group=[cut[0]for cut in cuts if cut[4]==sec]
 pos[group]=gaussian_filter1d(pos[group],1.68,axis=0)
 angles[group]=gaussian_filter1d(np.unwrap(angles[group],axis=0),3.65,axis=0)
if umbral:pos=cc[:,:,:3].copy()
home=json.load(open('isla/Salidas.json'))
def dirA(a):return np.array([sin(a),0.,cos(a)])
ground=np.fromfile("isla/Cota.bin","f").reshape(801,801)
up=np.array([0.,1.,0.])
def camera(k,j,ty,sec,u):
 q=pos[k,j];yaw=angles[k,j];v=dirA(yaw);cen=q+up*1.035
 if ty=='marcha':
  salto=F[k][0][j][15]
  if sec==1:ang=1.01+.81*u;w=3.46-.44*u;h=.194
  elif sec==2:ang=-1.66+.61*u;w=3.87;h=.42
  else:ang=.96+.31*np.sin(u*3.8);w=3.38;h=.44
  cen=q+v*.28+up*(.91-.64*salto)
  eye=cen+dirA(yaw+ang)*w+up*h
 elif ty=='postura':
  bajo=np.clip((k-secs[sec][0]-45)/10.,0.,1.)
  cen=q+v*.17+up*(.92-.34*bajo)
  eye=cen+dirA(yaw+(2.67 if sec==40 else 1.16+.54*u))*(4.7 if sec==40 else 3.15)+up*(1.01 if sec==40 else .26)
 elif ty=='orbita':
  cen=q+up*.91
  eye=cen+dirA(yaw-.7+2*pi*u)*4.18+up*(.61+.44*sin(2*pi*u))
 elif ty=='suelo':
  cen=q+v*.52+up*.69
  eye=cen+dirA(yaw+1.29-.54*u)*3.86+up*1.37
 elif ty=='bolsa':
  eye=cen-v*3.5+up*.64
 elif ty=='portada':
  cen+=up*.014+v*.28
  eye=cen+dirA(yaw-.68)*4.25+up*.83
 elif ty=='seguir':
  cen+=dirA(yaw-1.57)*.57+up*(.36-.69*F[k][0][j][15])
  eye=cen-v*4.36+up*.84
 elif ty=='prueba':
  cen[0]=F[k][4]['inicio_x']+.61;cen[1]+=.235-F[k][0][j][15]
  eye=cen+dirA(.48-.29*u)*4.52+up*.69
 elif ty=='detalle':eye=cen+dirA(yaw+.36+.92*u)*3.95+up*.85
 elif ty=='perfil':
  cen+=v*.37-up*.013
  signo=-1 if j in (0,3,5,6) else 1
  eye=cen+dirA(yaw+signo*(.53+.808*u))*(2.58-.35*np.sin(np.pi*u))+up*(.254+.17*u)
 elif ty=='ring':cen+=np.array([1.12,0.,0.]);eye=cen+dirA(.36-.64*u)*5.48+up*.96
 elif ty=='magia':
  x,h,dx,dy,dz,zcen,roll,fov=guion[k,2:10]
  cen=q+np.array([x,h,zcen])
  eye=cen+np.array([dx,dy,dz])
 elif ty=='combate':
  objetivo=F[k][4]['objetivo']
  focus=pos[k,objetivo]+up*.88
  eye=q+up*1.35-v*2.75+dirA(yaw-1.57)*.85
  cen=focus
 elif ty=='campo':
  cen=q+v*1.92+up*.94
  eye=cen+dirA(yaw-2.36+.81*u)*5.16+up*1.35
 elif ty=='casa':
  cen=q+v*.48+up*.77
  eye=cen+dirA(yaw-1.88+u*.63)*3.65+up*.75
 elif ty=='pasos':
  cen=q+v*.46+up*.89
  eye=cen+dirA(yaw-1.01-u*1.12)*3.38+up*.51
 return eye,cen
cielo=shader("""
out vec2 uv;
void main(){
 uv=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));
 gl_Position=vec4(uv*2.-1.,0.,1.);
}""","""
in vec2 uv;
uniform vec3 color;
uniform vec4 estado;
uniform vec2 orient;uniform vec4 vista;uniform vec3 derecha;
"""+Path("isla/Alisios.gdshader").read_text().split('shader_type sky;')[1].split("void sky()")[0]+"""
out vec4 pix;
float noise(vec2 p){return fract(52.982*fract(dot(p,vec2(.06711056,.00583715))));}
void main(){
 vec2 q=(uv-.5)*vec2(1.7777,1.);
 float h=clamp(.59+q.y-q.x*orient.y-.041*orient.x,0.,1.);
 vec3 day=mix(vec3(.984,.975,.896),vec3(.145,.603,1.),h);
 if(vista.w>.001){
  vec3 r=normalize(vista.xyz+(derecha*q.x+cross(derecha,vista.xyz)*q.y)*vista.w);
  day=horizonte(r,mix(vec3(.751,.91,1.),vec3(.089,.475,.973),smoothstep(-.08,.47,r.y)));
 }
 vec3 night=mix(vec3(.105,.263,.474),vec3(.022,.021,.116),h);
 night+=color*(.26+estado.y*.24)*pow(1.-h,2.);
 vec2 p=(q+vec2(.003*estado.z,0.))*98.;
 float id=noise(floor(p));
 night+=step(.927,id)*smoothstep(.97,1.,id)*(.63+.29*sin(id*1243.+estado.z*4.))*(1.-smoothstep(.02,.132,length(fract(p)-.5)))*vec3(.78,.99,1.);
 float heat=smoothstep(1.23,2.14,estado.z)*(1.-smoothstep(2.66,3.28,estado.z));
 night+=heat*color*.34*(.45+.66*(1.-h));
 vec3 c=mix(day,night,estado.x);
 c+=.055*estado.x*color*pow(.5+.5*sin(q.x*23.+sin(q.y*8.)+estado.z*1.2),2.)*(1.-h);
 pix=vec4(c,1.);
}""")
secs={s:[r[0]for r in cuts if r[4]==s]for s in set(r[4]for r in cuts)}
def label(i,M):
 k,j,ty,title,s,u=cuts[i];cmd=json.loads(hud[i])
 if ty in ["postura","marcha","bolsa","orbita","suelo","perfil","portada","prueba","magia","casa","campo","pasos","combate"]:return cmd
 for b,a in enumerate(F[k][0]):
  if a[6]<=0 or a[12] or b==j:continue
  pos0=M@np.array([a[0],a[1]+2.02,a[2],1.])
  if not 1.6<pos0[3]<31.:continue
  x=640+640*pos0[0]/pos0[3];y=360-360*pos0[1]/pos0[3]
  if 123<x<1160 and 108<y<534:
   cmd.extend([[1,x,y,js[b]['name'],17,'ffffff',.5],[0,x-37,y+6,74,5,'061729'],[0,x-37,y+6,a[6]*.74,5,'fd6855']])
 for g in EV:
  if g[0]>(k+1) or g[0]<k-11 or not g[2].startswith('impacto') or g[1]!=j:continue
  b=g[3];a=F[k][0][b];pt=M@np.array([a[0],a[1]+1.59,a[2],1.])
  if pt[3]>.2:
   x=640+640*pt[0]/pt[3];y=360-360*pt[1]/pt[3]
   cmd.append([1,x+48,y+7-(k+1-g[0])*3,'−'+str(round(g[4])),32,'ffd469',.5])
 return cmd
rgb=np.zeros((H,W,4),'u1');light=norm(np.array([-.47,.799,.522]))
# Las quince armas comparten espacio de reposo y se retargetean por nombre de hueso.
from Revisar import read
from Catalogo import datos as tabla
from functools import lru_cache
@lru_cache(None)
def piezas(n,arma):
 info=js[n];src=Path("pruebas/"+info['name']+".bin").read_bytes()
 off=sum(info['frames'])*info['j']*64
 vs=np.frombuffer(src,'i2',info['points']*13,off).reshape(-1,13)
 fs=np.frombuffer(src,'u2',info['indices'],off+info['points']*26).reshape(-1,3)
 d,b=read(info["name"])
 tags=[]
 for me in d["meshes"]:
  cantidad=sum(d["accessors"][p["attributes"]["POSITION"]]["count"] for p in me["primitives"])
  name=me["name"]
  es="  42  " in name or "  49  " in name
  valid=(not es and (estela or "  30  " not in name)) if arma<0 else es and name.endswith("  "+tabla[arma][0])
  tags.extend([valid]*cantidad)
 assert len(tags)==len(vs)
 sel=np.asarray(tags)[fs]
 ids,inv=np.unique(fs[sel.all(1)].ravel(),return_inverse=True)
 assert len(ids)
 return vs[ids],inv
@lru_cache(None)
def armado(g,w):
 v,t=piezas(g,-1)
 if w<0:return Shape(v,t.astype('u2'),[3,3,3,4],5122)
 n=w%7;p,f=piezas(n,w);p=p.copy()
 for j in [9,11]:
  copia=p[:,j].copy()
  for k in np.unique(copia):
   name=js[n]['bones'][k];index=js[g]['bones'].index(name)
   p[copia==k,j]=index
   if j==9:assert np.allclose(js[n]['rest'][k],js[g]['rest'][index])
 assert len(v)+len(p)<65536
 return Shape(np.vstack([v,p]),np.r_[t,f+len(v)].astype("u2"),[3,3,3,4],5122)
fondo=shader("""
out vec2 tc;
void main(){
 vec2 t=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));
 tc=t;gl_Position=vec4(t*2.-1.,.1,1.);
}
""","""
in vec2 tc;
uniform vec3 accent;
out vec4 pix;
void main(){
 vec2 uv=(tc-.5)*vec2(1.77777,1.);
 float r=length(uv*vec2(.81,1.1));
 float grad=exp(-r*r*4.);
 vec3 c=vec3(.035,.075,.14)+vec3(.13,.18,.245)*grad+.116*accent*grad;
 float q=length(uv*vec2(.855,1.));
 c+=.068*(1.-smoothstep(.0003,.0019,abs(q-.376)));
 c+=.029*(1.-smoothstep(.0003,.0017,abs(q-.395)));
 c+=.115*accent*(1.-smoothstep(.0004,.0019,abs(q-.488)))*(1.-smoothstep(.05,.22,abs(uv.y)));
 vec2 v=abs(fract(uv*vec2(12.))-0.5);
 c+=.028*max(0.,1.-min(v.x,v.y)*128.)*(1.-grad);
 c*=1.-.64*exp(-45.*uv.x*uv.x-1850.*(uv.y+.29)*(uv.y+.29));
 pix=vec4(c,1.);
}""")
@lru_cache(None)
def solo(w):
 p,t=piezas(w%7,w);p=p.copy()
 z=p[:,:3].astype(float)/7000.
 center=(z.min(0)+z.max(0))*.5
 p[:,9]=0;p[:,11]=0
 return Shape(p,t.astype("u2"),[3,3,3,4],5122),z,center
def estudio(i,s,u,skin):
 w=s-20 if s<40 else 0
 sh,z,center=solo(w)
 ac=np.array(list(bytes.fromhex(tabla[w][2] if s<40 else ['ffcf68','73ebff','ff856c'][skin])))/255.
 G.glDisable(BLEND);G.glDisable(DEPTH);G.glDepthMask(1);G.glClear(16640)
 G.glUseProgram(fondo);vec(fondo,'accent',ac);G.glBindVertexArray(strip.vao);G.glDrawArrays(4,0,3)
 G.glEnable(DEPTH);G.glUseProgram(model)
 theta=-1.19-.55*(u-.25) if s<40 else -1.53+.46*cos((s-40+u)*2.094)
 v=dirA(theta)+up*(.27+(.48 if w==9 else 0.)+.09*sin(u*2.7))
 eye=norm(v)*4.
 dt=project(eye,np.zeros(3),31.)
 lat=dt@np.c_[z-center,np.ones(len(z))].T
 uv=lat[:2]/lat[3]
 lo=uv.min(1);hi=uv.max(1)
 ajuste=min(1.61/(hi[0]-lo[0]),1.135/(hi[1]-lo[1]))
 dt[:2]*=ajuste;dt[:2]-=np.outer(ajuste*(lo+hi)*.5-[0.,.012],dt[3])
 body=np.eye(4);body[:3,3]=-center
 mat(model,'lens',dt.T);vec(model,'eye',eye);vec(model,'light',norm(np.array([-.38,.81,.62])))
 mat(model,'body',body.T);mat(model,'joints[0]',np.eye(4))
 vec(model,'moment',[0.,0.]);vec(model,'pintado',[skin,.1+.09*sin(u*pi),1.])
 sh.draw()
 G.glReadPixels(0,0,W,H,6408,5121,P(rgb.ctypes.data))
 err=G.glGetError()
 assert not err,err
 return overlay(np.ascontiguousarray(rgb[::-1]),json.loads(hud[i]))

def frame(i):
 global VP
 k,j,ty,title,sec,u=cuts[i]
 S,rad,off,n,hud0=F[k]
 if ty=="forja":return estudio(i,sec,u,hud0["skin"])
 eye,cen=camera(k,j,ty,sec,u)
 if cerco and k>=468 and not estela:
  from Encuadre import plano
  eye,cen=plano(k,j,eye,cen,cc[k,j,:3],cc)
 T=guion[k,1];roll,fov=guion[k,8:10];h0=26.+54.*golpes[j]
 if aurora:eye,cen,fov=camara_aurora(k,j,sec,u,cc,eye,cen,fov)
 elif estela:eye,cen,fov=posicion(k,j,sec,u,cc,eye,cen,S[j][15])
 VP=project(eye,cen,fov)
 aereo=aurora and np.linalg.norm(eye-cen)>205.
 if aereo:VP[2]=VP[3]*1.00014;VP[2,3]-=.21
 VP[:2]=np.array([[cos(roll),-sin(roll)*H/W],[sin(roll)*W/H,cos(roll)]])@VP[:2]
 a0=cc[k,j,:3];near=12. if ty=='magia' else 5.25 if ty=='campo' else 4.25 if ty=='casa' else 3.6
 G.glDisable(BLEND);G.glEnable(DEPTH);G.glDepthMask(1)
 act=ease((T-6.)/9.4)*(1.-ease((T-71.)/12.))
 tint=np.array([[.015,.795,1],[1,.24,.026],[.26,.71,1],[1.,.158,.26],[.29,.98,.086],[1.,.19,.289],[.028,.694,1.]])[j]
 if j==3:tint=np.array([1.,.11,.385])*(1-ease((T-19.)/11.))+np.array([1.,.386,.031])*ease((T-19.)/11.)
 boom=.37*pulso(T,27.28,1.67)+.84*pulso(T,h0+1.66,2.44)+.37*pulso(T,60.,6.33)
 shock=max(.43*pulso(T,26.71,1.31),pulso(T,h0+1.30,1.55))
 charge=.48*pulso(T,23.79,1.73)+pulso(T,h0-1.45,1.13)
 if juego:act=.28+.37*ease((k-32)/71)*(1.-ease((k-196)/32.))
 elif T<26.:act=.16+.84*ease((T-8.)/9.3)
 if umbral:
  act=.08 if sec in (100,102) else .17+.42*ease((T+185.)/180.)*(1.-ease((T-57.)/27.)) if sec==101 else .14+.39*ease((T+50)/71)*(1.-ease((T-55)/31.))
 if cerco:act=.075+.37*ease((T+15.)/43.)*(1.-ease((T-57.)/23.))
 vfx=a0+up*(1.09 if T<26 else 1.52)+dirA(angles[k,j])*((8 if juego else 6) if j>=3 and T>=26. else 0.)
 G.glClearColor(*(c_float(x)for x in [.59-.46*act,.824-.61*act,.951-.51*act,1.]));G.glClear(16640)
 G.glUseProgram(cielo);G.glBindVertexArray(strip.vao)
 if estela and not os.getenv("ANTES"):
  forward=norm(cen-eye);side=norm(np.cross(forward,[0.,1.,0.]))
  vec(cielo,'vista',np.r_[forward,2.*tan(fov*pi/360)*H/W]);vec(cielo,'derecha',side)
 else:vec(cielo,'vista',[0.,0.,0.,0.])
 vec(cielo,'color',tint);vec(cielo,'estado',[act,boom,T/24,charge]);vec(cielo,'orient',[eye[1]-cen[1],roll])
 G.glDisable(DEPTH);G.glDrawArrays(4,0,3);G.glEnable(DEPTH)
 G.glUseProgram(stage);mat(stage,'lens',VP.T);vec(stage,'eye',eye);vec(stage,'light',light)
 G.glUniform1f(G.glGetUniformLocation(stage,b'reloj'),c_float(k/24.))
 G.glUniform1f(G.glGetUniformLocation(stage,b'nueva'),c_float(1. if estela and not os.getenv('ANTES') else 0.))
 vec(stage,'aura',np.r_[tint,act]);vec(stage,'focal',vfx);vec(stage,'pulsos',[charge,boom,shock,float(max(T-h0,0.))])
 centro=np.array([hud0['mx'],hud0['my']]);vec(stage,'centro',centro)
 vec(stage,'actor',a0);vec(stage,'estado',[T,(450 if ty=="fin" else rad),near,float(S[j][10])]);vec(stage,'grado',[W,H])
 pies=[]
 for sf in ['.I','.D']:
  support=np.array([.21 if sf=='.I' else -.21,.003,.067,1.])
  p0=(support@PO[j][k][js[j]['bones'].index('Bota'+sf)])[:3]
  pies.append(a0+RY(angles[k,j])@p0*scales[j])
 shaders(stage,'pies[0]',pies,3)
 shaders(stage,'personajes[0]',cc[k,:,:3],3);shaders(stage,'botin[0]',[[float(x[11]>=0),0.] for x in S],2)
 direc=norm(cen-eye);diff=tiles[:,:2]-eye[[0,2]];dist=np.linalg.norm(diff,axis=1)
 layer=tiles[:,2]
 radius=np.choose(layer,[675.,185.,128.,210.,109.])

 if ty=='inicio':radius[1:][layer[1:]==1]=233.
 facing=diff@direc[[0,2]]
 margin=np.choose(layer,[167.,67.,65.,82.,79.])
 show=(dist<radius+margin)&(facing+margin>dist*.54-abs(direc[1])*179.)
 # El conjunto completo de edificios se fija para todo el plano, incluso detrás de la cámara.
 centro_plano=cc[secs[sec][0],j,[0,2]]
 show[layer==1]=np.linalg.norm(tiles[layer==1,:2]-centro_plano,axis=1)<273.
 if cerco:show &= (facing+margin>dist*.49-abs(direc[1])*163.)
 if estela:
  show[layer==4]=False
  show&=(facing+margin>dist*.57-abs(direc[1])*86.)
 if aereo:show=(layer==0)|((layer!=4)&(np.linalg.norm(tiles[:,:2]-centro_plano,axis=1)<481.))
 for l in np.flatnonzero(show):block(l).draw()
 if estela and not os.getenv('ANTES'):
  if sec not in prados:prados[sec]=Prado(sec,Shape)
  prados[sec].draw(eye,direc)
 G.glUseProgram(model);mat(model,'lens',VP.T);vec(model,'eye',eye);vec(model,'light',light)
 for g,a in enumerate(S):

  if aurora and not a[20]:continue
  if umbral and not a[20] and not (cerco and k>=468):continue
  if not aurora and a[6]<=0 and hud0["seg"]-a[13]>2.05:continue
  if np.linalg.norm(cc[k,g,:3]-eye)>98:continue
  if cerco and g!=j:
   v=cc[k,g,:3]+up-eye
   if v@direc+2.<np.linalg.norm(v)*.43:continue
  body=np.eye(4);body[:3,:3]=RY(a[3])*scales[g];body[:3,3]=a[:3]
  mat(model,'body',body.T);mat(model,'joints[0]',PO[g][k])
  vec(model,'pintado',[hud0['skin'],max(0.,1.-a[5]*2.) if a[4]>=31 and a[4]%2 else 0.,0.])
  vec(model,'moment',[max(0,a[8]-.069)*5.1,.06*float(a[7]>0)]);vec(model,'auraH',np.r_[tint,act])
  armado(g,int(a[11]) if a[4] in [1,7,8,9,16,17,18,24,25,30] or a[4]>=31 else -1).draw()
 if ty!="fin" and (rad<200 or abs(np.linalg.norm(a0[[0,2]]-centro)-rad)<180):FX(wall(rad,k/24,centro))
 if n:
  if cerco:v0,c0=descomprimir(off,n)
  else:v0=np.frombuffer(raw,'f',n*3,off).reshape(n,3);c0=np.frombuffer(raw,'f',n*4,off+n*12).reshape(n,4)
  if ty=='magia' and j in [0,1,2,4]:
   c0=c0.copy()
   c0[:,:3]*=.96 if j==2 else 1.
  if umbral:
   # Atenuación de partículas sobre el centro de la mira, como en pantalla.
   p0=v0@VP[:2,:3].T+VP[:2,3]
   z0=v0@VP[3,:3]+VP[3,3]
   diam=np.linalg.norm(p0*[.889,.5],axis=1)/np.maximum(.00001,z0)
   t0=np.clip((diam-.038)/.15,0.,1.)
   c0=c0.copy();c0[:,3]*=.34+.66*t0*t0*(3.-2.*t0)
   if cerco and k>=468:
    falloff=np.clip((z0-.35)/1.65,.0,1.)
    c0[:,3]*=.045+.955*falloff*falloff*(3.-2.*falloff)
  FX(np.column_stack([v0,c0]))
 G.glReadPixels(0,0,W,H,6408,5121,P(rgb.ctypes.data))
 err=G.glGetError()
 assert not err,err
 img=np.ascontiguousarray(rgb[::-1])
 from Optica import terminar
 f=VP@np.r_[vfx,1.];xy=f[:2]/max(.1,f[3])*[.5,-.5]+.5
 salida=terminar(img,j,T,100 if juego else int(guion[k,10]),title,act,tint,boom,shock,charge,xy)
 if estela and os.getenv('LIMPIO'):return salida
 if not juego:
  from Medidor import panel
  panel(salida,j,guion[k,11],guion[k,12])
 return overlay(salida,json.loads(hud[i])) if juego else salida
if __name__=='__main__':
 t=time.time()
 if os.getenv("MUESTRA"):
  for i,tag in enumerate(guion):Image.fromarray(frame(i)[:,:,:3]).save("prev/a%d_%03d.jpg"%(tag[0],tag[12]),quality=95)
 elif os.getenv('PROBAR'):
  for s,l in secs.items():
   if str(s-90) not in os.getenv("IDS","0123456"):continue
   ind=[i for i,r in enumerate(cuts)if r[4]==s]
   for rr in os.getenv('U','.53').split(','):
    u=float(rr);i=ind[int(u*(len(ind)-1))];a=frame(i)
    Image.fromarray(a[:,:,:3]).save('prev/t%02d_%02d.jpg'%(s,int(u*100)),quality=93)
  print(time.time()-t)
 else:
  ff=subprocess.Popen(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',str(W)+'x'+str(H),'-r',str(Pistas.fps),'-i','-','-vf','scale=%d:%d:flags=lanczos'%(min(W,1920),min(H,1080)),'-c:v','libx264','-crf','17','-preset','veryfast','-threads','3','-pix_fmt','yuv420p',os.getenv('FILM','film/demo.mp4')],stdin=subprocess.PIPE)
  for i in range(int(os.getenv('IN','0')),int(os.getenv('OUT',str(len(cuts))))):
   out=frame(i);ff.stdin.write(out)
   if i%24==0:print(i,round(time.time()-t,2),flush=True)
  ff.stdin.close();assert ff.wait()==0
