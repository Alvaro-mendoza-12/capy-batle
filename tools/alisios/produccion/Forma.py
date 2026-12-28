# Taller de personajes de Alisios. Coordenadas de diseño en metros, Z arriba, frente -Y.
import bpy, math, os, sys, time, random, json, colorsys
import numpy as np
from pathlib import Path
from mathutils import Vector as V, Matrix as M, Euler, Quaternion
from math import sin,cos,atan2,sqrt,pi,exp
from functools import lru_cache
tau=2*pi
def rad(a):return a*pi/180
def rot(x=0,y=0,z=0):return Euler((rad(x),rad(y),rad(z)),'XYZ').to_matrix()
def powr(x,n):return math.copysign(abs(x)**n,x)
def smooth(t):t=min(1,max(0,t));return t*t*(3-2*t)
@lru_cache(None)
def rgb(c):
 if type(c)!=str:return c
 return tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))
def tint(c,k):return tuple(min(1,x*k)for x in rgb(c))
def mix(c,d,p):return tuple(x*(1-p)+p*y for x,y in zip(rgb(c),rgb(d)))
def begin():
 global parts,bones,part,joint,kind,cache
 parts={};bones={};part='Traje';joint='Pecho';kind=0;cache={}
def bone(n,p,parent=None,end=None):
 bones[n]=(V(p),parent,V(end) if end else V(p)+V((0,0,.118)))
def group(n,b=None,mat=0):
 global part,joint,kind
 part=n
 if b!=None:joint=b
 kind=mat
def mesh(points,faces,c,mat=None,reverse=False):
 if mat is None:mat=kind
 if not part in parts:parts[part]=[[],[],[],[],[]]
 verts,polys,colors,joints,slots=parts[part]
 k=len(verts)
 verts.extend(points)
 polys.extend([tuple(k+i for i in (reversed(f) if reverse else f))for f in faces])
 colors.extend([rgb(c)]*len(points) if not callable(c) else [rgb(c(p))for p in points])
 joints.extend([joint]*len(points));slots.extend([mat]*len(faces))
def loft(rings,c,mat=None,closed=False):
 n=len(rings[0]);vs=[p for row in rings for p in row];fs=[]
 for j in range(len(rings) if closed else len(rings)-1):
  k=j*n;l=(j+1)*n%len(vs)
  for i in range(n):fs.append((k+i,k+(i+1)%n,l+(i+1)%n,l+i))
 if not closed:
  fs.append(tuple(range(n-1,-1,-1)));fs.append(tuple(range(len(vs)-n,len(vs))))
 mesh(vs,fs,c,mat)
def profile(rows,c,n=24,p=1,mat=None):
 # Cada anillo define z, radios en planta y centro x,y
 r=[]
 for row in rows:
  h,a,b=row[:3];x,y=row[3:] if len(row)>3 else (0,0)
  r.append([(x+a*powr(cos(tau*i/n),p),y+b*powr(sin(tau*i/n),p),h)for i in range(n)])
 loft(r,c,mat)
def orb(pos,r,c,n=14,l=8,p=1,q=None,R=None,mat=None):
 if type(r) in (float,int):r=(r,r,r)
 if q is None:q=p
 vs=[];fs=[];pos=V(pos)
 def pt(x,y,z):
  u=V((x*r[0],y*r[1],z*r[2]))
  return tuple(pos+(R@u if R else u))
 vs.append(pt(0,0,-1))
 for j in range(1,l):
  t=pi*(j/l-.5);a=powr(cos(t),q);b=powr(sin(t),q)
  for i in range(n):
   f=tau*i/n
   vs.append(pt(a*powr(cos(f),p),a*powr(sin(f),p),b))
 vs.append(pt(0,0,1))
 for i in range(n):
  h=(i+1)%n;fs.append((0,1+h,1+i));k=len(vs)-n-1;fs.append((k+i,k+h,len(vs)-1))
  for j in range(l-2):
   a=1+j*n;fs.append((a+i,a+h,a+n+h,a+n+i))
 mesh(vs,fs,c,mat)
def path(points,rr,c,n=9,mat=None,flat=1,axis=None,close=False):
 pts=[V(p)for p in points];rings=[]
 if type(rr) not in (tuple,list,np.ndarray):rr=[rr]*len(pts)
 for j,o in enumerate(pts):
  tangent=(pts[(j+1)%len(pts) if close else min(j+1,len(pts)-1)]-pts[(j-1)%len(pts) if close else max(0,j-1)]).normalized()
  if j==0:
   v=V(axis) if axis else (V((0,1,0)) if abs(tangent.y)<.89 else V((1,0,0)))
  v=(v-tangent*v.dot(tangent)).normalized();w=tangent.cross(v)
  rings.append([tuple(o+rr[j]*(cos(a*tau/n)*v+sin(a*tau/n)*w*flat))for a in range(n)])
 loft(rings,c,mat,close)
def line(a,b,r,c,n=10,mat=None):
 a,b=V(a),V(b);u=(b-a).normalized()
 path([a-u*r*.84,a-u*r*.59,a,b,b+u*r*.59,b+u*r*.84],[r*.31,r*.83,r,r,r*.83,.31*r],c,n,mat)
def curve(ps,r,c,n=8,steps=10,mat=None,flat=1,axis=None):
 a=[V(x)for x in ps]
 def bez(p,t):
  while len(p)>1:p=[v.lerp(w,t)for v,w in zip(p,p[1:])]
  return p[0]
 pts=[bez(a,i/steps)for i in range(steps+1)]
 if isinstance(r,(tuple,list)):
  rr=[float(np.interp(i/steps,np.linspace(0,1,len(r)),r))for i in range(steps+1)]
 else:rr=r
 path(pts,rr,c,n,mat,flat,axis)
def ring(o,a,b,r,c,n=26,R=None,mat=None,p=1):
 o=V(o);R=R or M.Identity(3)
 def pt(t):return tuple(o+R@V((a*powr(cos(t),p),b*powr(sin(t),p),0)))
 path([pt(tau*i/n) for i in range(n)],r,c,7,mat,axis=R@V((0,0,1)),close=True)
def coin(o,r,d,c,mat=0,R=None,n=20):
 R=R or rot(90);p=V(o)
 aa=[(-d/2,.89),(-d*.32,1),(d*.32,1),(d/2,.89)]
 loft([[tuple(p+R@V((r*u*cos(tau*i/n),r*u*sin(tau*i/n),h)))for i in range(n)]for h,u in aa],c,mat)
def star(o,r,c,mat=1,angle=0,points=4,inner=.44,R=None):
 R=R or rot(90);o=V(o);a=[o+R@V((r*(inner if j%2 else 1)*cos(j*pi/points+angle),r*(inner if j%2 else 1)*sin(j*pi/points+angle),0))for j in range(points*2)]
 loft([[tuple(o.lerp(i,k)+R@V((0,0,r*h)))for i in a]for k,h in [(.86,-.12),(1,0),(.89,.116),(.1,.24)]],c,mat)
gold='ffc24e';honey='bb6727';laton='ce8740';cream='fff1ce';white='fffaf2';ink='301c26';black='1f121e';sole='30232b';wood='703c2c';cuero='9d4d30'
red='e84236';teal='168b91';pine='144553';sea='42ded5';navy='23354d';grape='533767';brass='f7b349'
def leaf(a,b,c,w=.05,curv=0,mat=None):
 a=V(a);b=V(b);v=b-a;m=(a+b)*.5+V((curv,0,.2*v.length))
 curve([a,m,b],[w*.14,w*.86,w,w*.74,w*.04],c,8,7,mat,.38,(v.z,0,-v.x))
def emblem(x,y,z,r=1,base=pine):
 coin((x,y,z),.085*r,.042*r,honey,1)
 coin((x,y-.018*r,z),.08*r,.031*r,gold,1)
 coin((x,y-.037*r,z),.065*r,.015*r,base)
 star((x,y-.047*r,z),.052*r,cream,1)
 orb((x,y-.062*r,z),.014*r,'ef8d28',8,5,mat=1)
def blossom(x,y,z,r=1,c=cream,bud='ff9f22'):
 for j in range(5):
  t=j*tau/5
  orb((x+.053*r*sin(t),y,z+.053*r*cos(t)),(.042*r,.023*r,.06*r),c,10,6,R=rot(0,t*180/pi,0))
 orb((x,y-.025*r,z),(.04*r,.03*r,.04*r),bud,12,6)
def packsign(x,y,z,w,h,c):
 orb((x,y,z),(w,.056,h),c,16,8,.31)
