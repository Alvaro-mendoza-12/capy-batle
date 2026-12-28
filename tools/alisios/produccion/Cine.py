from ctypes import *
from pathlib import Path
import re,os
os.environ['EGL_PLATFORM']='surfaceless'
os.environ['LIBGL_ALWAYS_SOFTWARE']='1'
E=CDLL('libEGL.so.1')
G=CDLL('libGLESv2.so.2')
P=c_void_p;I=c_int;u=c_uint
def call(lib,n,r,t,*a):
 f=getattr(lib,n);f.restype=r;f.argtypes=t;return f(*a)
d=call(E,'eglGetDisplay',P,[P],None)
assert d and call(E,'eglInitialize',I,[P,P,P],d,None,None)
assert call(E,'eglBindAPI',I,[u],0x30A0)
import json,numpy as np
from PIL import Image
W=int(os.getenv('W','1152'));H=W*9//16
cfg=P();count=I()
arr=(I*13)(0x3033,1,0x3040,4,0x3025,24,0x3024,8,0x3023,8,0x3022,8,0x3038)
assert call(E,'eglChooseConfig',I,[P,P,P,I,P],d,arr,byref(cfg),1,byref(count)) and count.value
ctx=call(E,'eglCreateContext',P,[P,P,P,P],d,cfg,None,(I*3)(0x3098,3,0x3038))
surf=call(E,'eglCreatePbufferSurface',P,[P,P,P],d,cfg,(I*5)(0x3057,W,0x3056,H,0x3038))
assert ctx and surf and call(E,'eglMakeCurrent',I,[P,P,P,P],d,surf,surf,ctx)
print('EGL',call(G,'glGetString',c_char_p,[u],0x1f02),flush=True)
from math import atan2,cos,sin,pi,tan,sqrt
import sys,time
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation
GLB=34962;EBO=34963;DEPTH=2929;BLEND=3042
def upload(k,buf,a,dynamic=False):
 a=np.ascontiguousarray(a)
 G.glBindBuffer(k,buf)
 G.glBufferData(k,a.nbytes,P(a.ctypes.data),35040 if dynamic else 35044)
def shader(vs,fs):
 pr=G.glCreateProgram()
 for ty,src in [(35633,vs),(35632,fs)]:
  sh=G.glCreateShader(ty);txt=c_char_p(('#version 300 es\nprecision highp float;\n'+src).encode())
  G.glShaderSource(sh,1,byref(txt),None);G.glCompileShader(sh);ok=I()
  G.glGetShaderiv(sh,0x8b81,byref(ok))
  if not ok.value:
   msg=create_string_buffer(3000);G.glGetShaderInfoLog(sh,3000,None,msg);raise Exception(msg.value)
  G.glAttachShader(pr,sh)
 G.glLinkProgram(pr);ok=I();G.glGetProgramiv(pr,0x8b82,byref(ok));assert ok.value
 return pr
def mat(pr,key,a):
 a=np.ascontiguousarray(a,dtype='f')
 G.glUniformMatrix4fv(G.glGetUniformLocation(pr,key.encode()),a.size//16,False,P(a.ctypes.data))
def vec(pr,key,arr):
 a=np.array(arr,'f')
 getattr(G,'glUniform%dfv'%len(a))(G.glGetUniformLocation(pr,key.encode()),1,P(a.ctypes.data))
def gen(f):
 x=I();getattr(G,'glGen'+f)(1,byref(x));return x.value
class Shape:
 def __init__(self,v,idx,layout,ty=5126):
  self.vao=gen('VertexArrays');G.glBindVertexArray(self.vao)
  self.vbo=gen('Buffers');upload(GLB,self.vbo,v)
  size=2 if ty==5122 else 4
  pos=0
  for j,n in enumerate(layout):
   G.glEnableVertexAttribArray(j);G.glVertexAttribPointer(j,n,ty,False,sum(layout)*size,P(pos*size));pos+=n
  self.ib=gen('Buffers');upload(EBO,self.ib,idx)
  self.num=idx.size;self.tp=5123 if idx.dtype.itemsize==2 else 5125
 def draw(self):
  G.glBindVertexArray(self.vao);G.glDrawElements(4,self.num,self.tp,P(0))
stage=shader("""
layout(location=0) in vec3 p;layout(location=1) in vec3 c;
uniform mat4 lens;
out vec3 world,color;
void main(){world=p;color=c;gl_Position=lens*vec4(p,1.);}
""","""
in vec3 world,color;
uniform vec3 eye,light;uniform vec4 pos;uniform vec2 anim;
out vec4 pix;
float line(float d,float w){return 1.-smoothstep(w,w+fwidth(d),abs(d));}
float shadow(vec2 p){
 vec2 c=vec2(p.x+.18,p.y+.15);vec2 q=p+.65*vec2(.65,.38);
 return .58*exp(-dot(c,c)*3.2)+.53*exp(-dot(q,q)*1.26);
}
void main(){
 vec3 n=normalize(cross(dFdx(world),dFdy(world)));
 float l=dot(n,light);
 if(eye.y<9.&&world.y>.127 && length(world.xz)<13.3 && dot(world.xz,eye.xz)>0.)discard;
 float day=max(0.,l);
 vec3 b=color*(vec3(.37,.46,.59)+vec3(.89,.79,.67)*smoothstep(-.12,.91,day))+.012;
 vec2 p=world.xz;float r=length(p);float ang=atan(p.y,p.x);
 if(world.y>-.12&&world.y<.11&&r<6.0){
  float sector=abs(fract(ang*1.90986+.5)-.5);
  float ring=abs(fract(r*.645+.5)-.5);
  float ink=line(sector,.003)+line(ring,.0035);
  vec3 ground=mix(vec3(.15,.24,.32),vec3(.12,.17,.255),smoothstep(1.,5.,r));
  ground+=.016*sin(ang*12.)+.011*cos(ang*24.)+.032*cos(r*1.6);
  ground*=1.-ink*.22;
  float edge=line(r-4.99,.028)+line(r-5.33,.018)+line(r-1.34,.017)+line(r-1.485,.006);
  float deco=line(sector,.055)*line(r-5.165,.091)+line(r-5.62,.008);
  float sigil=line(r-(.77+.425*pow(abs(cos(ang*2.)),14.)),.015)+line(r-.41,.021);
  vec3 plate=ground+vec3(.997,.62,.14)*min(edge+sigil*.65,1.)+vec3(.16,.71,.87)*deco;
  b=mix(plate,b,smoothstep(5.59,5.98,r));
  b*=1.-min(.886,shadow(p-pos.xy)+shadow(p-pos.zw));
 }
 vec3 c=pow(max(b,vec3(.001)),vec3(.4545));
 c=mix(vec3(dot(c,vec3(.33,.51,.16))),c,1.08);
 float d=length(world-eye);float fog=clamp(.061+.47*(1.-exp(-.019*d))+.32*smoothstep(58.,192.,d),.0,.9);
 if(r<6.1)fog*=.12;fog*=1.-.54*smoothstep(11.,29.,eye.y);
 vec3 mist=mix(vec3(.5,.75,.86),vec3(.91,.88,.78),.34+anim.x*.19);
 c=mix(c,mist,fog);c*=1.-.15*length(gl_FragCoord.xy/vec2(2560.,1440.)-.5);
 pix=vec4(c,1.);
}
""")
model=shader("""
layout(location=0) in vec3 p;layout(location=1) in vec3 n;layout(location=2) in vec3 c;layout(location=3) in vec4 w;
uniform mat4 joints[64],lens,body;
out vec3 tint,normal,point;
out float kind;
void main(){
 float k=w.w/32767.;mat4 J=joints[int(w.x+.5)]*(1.-k)+joints[int(w.z+.5)]*k;
 vec4 q=body*J*vec4(p/7000.,1.);
 point=q.xyz;gl_Position=lens*q;
 normal=mat3(body*J)*n;tint=c/32767.;kind=w.y;
}
""","""
in vec3 tint,normal,point;in float kind;
uniform vec3 eye,light;uniform vec2 moment;uniform vec3 pintado;uniform vec4 auraH;
out vec4 pix;
void main(){
 vec3 N=normalize(normal),V=normalize(eye-point);
 vec3 L=normalize(light+V*.54);
 float lam=max(0.,dot(N,L));float h=max(0.,dot(N,normalize(L+V)));
 vec3 base=tint*(vec3(.49,.56,.71)+vec3(.89,.83,.69)*lam+.13*N.y);
 vec3 c=base+.043*pow(h,13.);
 if(kind>.5&&kind<3.5)c+=vec3(.97,.88,.68)*(.63*pow(h,53.)+.12*pow(h,8.));
 if(kind>2.5&&kind<3.5)c+=tint*1.43;
 if(kind>3.5)c=mix(c,tint,.52);
 c+=vec3(1.,.74,.39)*pow(max(0.,dot(N,normalize(vec3(.3,.9,-.3)-V))),3.)*.61;
 c+=vec3(.12,.29,.4)*pow(max(0.,1.-abs(dot(N,V))),4.);
 if(kind>4.5){
  vec3 paint=tint;
  float satin=0.3;
  if(kind>5.5&&kind<6.5){
    if(pintado.x>.5) paint=pintado.x<1.5?vec3(.024,.245,1.):vec3(.94,.048,.081);
    satin=.51;
  }
  if(kind>8.5&&pintado.x>.5)paint=pintado.x<1.5?vec3(.78,.9,1.):vec3(.96,.29,.043);
  vec3 matcap=reflect(-V,N);float spec=pow(h,58.);
  float strip=pow(clamp(1.-abs(matcap.y-.445),0.,1.),17.);
  float rim=pow(clamp(1.-dot(N,V),0.,1.),3.);
  c=paint*(vec3(.31,.394,.58)+vec3(1.05,1.,.82)*lam+max(.0,N.y)*.34);
  c+=vec3(.69,.88,1.12)*(strip*.46+spec*.57+rim*.39)*satin;
  c+=vec3(.68,.451,.3)*max(.0,-N.y)*.066;
  if(kind>6.5 && kind<7.5){
   if(pintado.x>.5) paint=pintado.x<1.5?vec3(.3,.96,1.):vec3(1.,.582,.086);
   c=paint*(1.52+3.*pintado.y)+.04;
  }
  if(kind>7.5&&kind<8.5)c=paint*(.51+lam)+.023*pow(h,5.)+.04*rim;
 }
 if(pintado.z<.5)c*=.69+.31*smoothstep(0.,.28,point.y);
 c=pow(max(c,vec3(.00034)),vec3(.4545));
 c=mix(vec3(dot(c,vec3(.31,.58,.11))),c,1.13);
 c=mix(c,vec3(1.,.8,.68),moment.x*.38);
 c+=moment.y*vec3(.08,.15,.25);
 float perfil=pow(max(.0,1.-abs(dot(N,V))),2.1);
 c*=mix(vec3(1.),vec3(.66,.68,.83),auraH.w);
 c+=auraH.rgb*auraH.w*(perfil*.91+.16*max(.0,1.-N.y));
 pix=vec4(c,1.);
}
""")
flash=shader("""
layout(location=0) in vec3 p;layout(location=1) in vec4 c;
uniform mat4 lens;out vec4 color;
void main(){color=c;gl_Position=lens*vec4(p,1.);}
""","""
in vec4 color;out vec4 pix;
void main(){pix=vec4(color.rgb*1.08,color.a);}
""")
strip=Shape(np.zeros((3,7),'f'),np.arange(3,dtype='u2'),[3,4])
js=json.load(open('pruebas/fichas.json'))
frames,events=json.load(open('assets/tomas.json'))
raw=Path('assets/ondas.bin').read_bytes()
scales=[.611,.633,.574,.54,.596,.525,.63]
stages=[5,3,2,0]
def norm(v):return v/np.linalg.norm(v)
def RY(q):return np.array([[cos(q),0,sin(q)],[0,1,0],[-sin(q),0,cos(q)]])
def project(eye,target,lens):
 Z=norm(eye-target);X=norm(np.cross([0,1,0],Z));Y=np.cross(Z,X)
 T=np.eye(4);T[:3,:3]=np.stack([X,Y,Z]);T[:3,3]=-T[:3,:3]@eye
 D=np.zeros((4,4));D[0,0]=1/tan(lens*pi/360);D[1,1]=D[0,0]*W/H
 D[2,2]=-1.0005;D[2,3]=-.12;D[3,2]=-1
 return D@T
def data(desc):
 a=Path('pruebas/'+desc['name']+'.bin').read_bytes()
 f=sum(desc['frames']);j=desc['j'];n=desc['points'];off=f*j*64
 joints=np.frombuffer(a,'f',f*j*16,0).reshape(f,j,4,4)
 vertices=np.frombuffer(a,'i2',n*13,off)
 indices=np.frombuffer(a,'u2',desc['indices'],off+n*26)
 return Shape(vertices,indices,[3,3,3,4],5122),np.split(joints,np.cumsum(desc['frames'])[:-1])
fighters=[data(a)for a in js]
def motion(round):
 S=frames[round*240:round*240+240];out=[]
 for p in range(2):
  actions=fighters[S[0][1][p][0]][1];poses=[];last=-1;blend=0
  for t,fr in enumerate(S):
   val=fr[1][p];a=val[4]
   q=actions[a];f=min(len(q)-1,val[5]*(len(q)-1));idx=int(f);w=f%1
   J=q[idx]*(1.-w)+q[min(idx+1,len(q)-1)]*w
   if a!=last and poses:
    prev=poses[-1];blend=3;last=a
   if blend:
    J=prev*(blend/4)+J*(1.-blend/4);blend-=1
   last=a;poses.append(J)
  out.append(poses)
 coords=np.array([[p[1:3]for p in f[1]]for f in S])
 center=gaussian_filter1d(coords.mean(1),3,axis=0)
 vec=coords[:,1,:]-coords[:,0,:]
 dir=gaussian_filter1d(np.unwrap(np.arctan2(vec[:,1],vec[:,0])),3.1)
 dist=gaussian_filter1d(np.linalg.norm(vec,axis=1),3)
 return S,out,center,dir,dist
def camera(m,k,C,phi,D,S):
 s=k/24;f=k/240
 ang=phi+.34*sin(.83*s+1.2*m)+.066
 distance=max(4.39,D+2.02)
 height=1.45+.48*cos(s*1.01)+.75*max(D-3.,0)
 if 46<=k<100:
  ang=phi-.56+.59*(k-46)/54
  height=1.37+.93*(k-46)/54
 if 100<=k<150:
  height=3.25+1.06*cos((k-100)*.054)
  ang=phi+.51-.86*(k-100)/50
 if 150<=k<198:ang=phi+.34+.23*sin(s*2.)
 if k>=201:
  ang=phi-.34-.32*(k-201)/39
  height=1.17+.65*(240-k)/39;distance-=.35
 if k<22:distance+=.9*(1-k/22)
 a=max([0]+[.084*(1.-(s-q[0])/.164)for q in events[m][1]if 0<=s-q[0]<.164 and q[2]>=16])
 height=max(1.64,height);distance*=1.145
 at=np.array([C[0],1.016+a*cos(k*4),C[1]])
 eye=at+np.array([-sin(ang)*distance+a*sin(k*11),height-.94,cos(ang)*distance])
 return eye,project(eye,at,54.7)
def render(m,selected):
 data=np.load('assets/arena%d.npz'%stages[m]);verts=data['v'];verts[:,0]*=-1;verts[:,2]*=-1;world=Shape(verts,data['f'],[3,3])
 S,poses,center,dir,dist=motion(m)
 light=norm(np.array([-.41,.754,.54]));rgb=np.zeros((H,W,4),'u1');t0=time.time()
 for k in selected:
  idx=m*240+k
  fr=S[k];duo=fr[1]
  eye,M=camera(m,k,center[k],dir[k],dist[k],S)
  G.glEnable(DEPTH);G.glDisable(BLEND);G.glDepthMask(1)
  G.glClearColor(*(c_float(x)for x in [.4,.746,.967,1.]))
  G.glClear(16640)
  G.glUseProgram(stage);mat(stage,'lens',M.T);vec(stage,'eye',eye);vec(stage,'light',light)
  vec(stage,'pos',duo[0][1:3]+duo[1][1:3]);vec(stage,'anim',[m/4,k/24])
  world.draw()
  G.glUseProgram(model);mat(model,'lens',M.T);vec(model,'eye',eye);vec(model,'light',light)
  for j,q in enumerate(duo):
   ident,x,z,yaw=q[:4]
   body=np.eye(4);body[:3,:3]=RY(yaw)*scales[ident];body[:3,3]=[x,.047,z]
   mat(model,'body',body.T);mat(model,'joints[0]',poses[j][k]);vec(model,'moment',[max(0,q[8]-.133)*6,float(q[7]>0)])
   fighters[ident][0].draw()
  n=fr[3];ofs=fr[2]
  if n:
   pos=np.frombuffer(raw,'f',n*3,ofs).reshape(n,3);col=np.frombuffer(raw,'f',n*4,ofs+n*12).reshape(n,4)
   G.glUseProgram(flash);mat(flash,'lens',M.T)
   G.glBindVertexArray(strip.vao);upload(GLB,strip.vbo,np.column_stack((pos,col)),True)
   G.glEnable(BLEND);G.glBlendFunc(770,771);G.glDepthMask(0)
   G.glDrawArrays(4,0,n)
  G.glReadPixels(0,0,W,H,6408,5121,P(rgb.ctypes.data))
  assert not G.glGetError()
  if os.getenv('CHECK') and not os.getenv("MUESTRA"):
   Image.fromarray(rgb[::-1,:,:3]).save('prev/p%03d.jpg'%idx,quality=95)
  else:export(idx,rgb[::-1],M)
  if k%24==0:print('F',idx,round(time.time()-t0,2),flush=True)
 print('total',m,round(time.time()-t0,2),flush=True)
if not os.getenv('CHECK') or os.getenv("MUESTRA"):exec(Path('Edicion.py').read_text())
for m in [int(j)for j in os.getenv('M','0,1,2,3').split(',')]:
 render(m,range(240) if not os.getenv('CHECK')else [int(j)for j in os.getenv('CHECK').split(',')])
 if not os.getenv('CHECK'):finish()
