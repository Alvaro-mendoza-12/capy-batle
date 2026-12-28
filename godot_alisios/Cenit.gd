extends "res://Colosos.gd"
const Pulso=preload("res://Pulso.gd")
const ALTURAS=[17.,18.,19.,72.,16.,22.,20.]
# El terreno se evalúa en el contorno para que la marca no atraviese una ladera.
func borde(m,q,r,a,y):
 var t=q+radial(a)*r
 if m!=null:t.y=m.suelo(Vector2(t.x,t.z))
 return t+UP*y
func alcance(m,centro,id,r,u,luz,op):
 var n=88 if nivel else 40
 var a=borde(m,centro,r,0.,.11)
 var co=Color(luz,op)
 for i in range(1,n+1):
  var ang=TAU*i/n
  var b=borde(m,centro,r,ang,.11);var h=UP*(.16+.37*(.5+.5*cos(ang*12.+u*7.)))
  superficie(a,b,b+h,a+h,co,co,Color(luz,0.),Color(luz,0.))
  raya(a,b,radial(ang),.052,Color(BL,op))
  if i%4==0:
   var pico=borde(m,centro,r*.939,ang,.105)
   grad(b+radial(ang+PI*.5)*r*.021,b-radial(ang+PI*.5)*r*.021,pico,co,co,Color(BL,op))
  a=b
func monolito(q,w,h):
 var base=Color("313965");var luz=Color("65c1d3");var barniz=Color("d1a968")
 for j in 4:
  var n=radial(w+j*PI/2);var lat=n.cross(UP)
  var a=q+n*.54+lat*.54;var b=a-lat*1.08
  var c0=q+n*.39+lat*.39+UP*h;var d0=c0-lat*.78
  var sombra=base.lerp(luz,.14+.12*cos(w+j*PI/2))
  superficie(a,b,d0,c0,base,base,sombra,sombra)
  grad(c0,d0,q+UP*(h+.32),sombra,base,barniz)
  for k in [.18,.85,.91]:
   raya(a.lerp(c0,k),b.lerp(d0,k),UP,.037,barniz)
  var mid=q+n*.493+UP*h*.52
  for g in [1.,-1.]:
   var lado=mid+lat*.196*g
   raya(mid+UP*.32,lado,lat,.046,luz)
   raya(lado,mid-UP*.32,lat,.046,luz)
func romper(q,u,tin):
 var op=1.-s(.58,1.,u)
 for i in (17 if nivel else 8):
  var dir=radial(i*2.4)
  var z=q+dir*sqrt(u)*(1.+2.14*numero(i))+UP*(.8*(1.-u)+(2.+numero(9+i)*10.)*u*(1.-u))
  var eje=versor(UP,dir,u*8.+i)*(.16+.39*numero(8+i))*op
  gema(z,eje,.26*op,Color("28233f",op),Color(tin,.93*op))
  if i%2:linea(z,z+UP*.43*(.5-u)-dir*.48,.035,Color(BL,op*.56))
func contra(q,dir,u,tin):
 var op=pulso(.0,.064,.51,1.,u)
 for j in range(-3,4):
  var z=j*.38
  rueda(q+UP*(1.3+z),dir,dir.cross(UP),sqrt(2.7-z*z),.037,Color(tin,op),u+j,TAU,28)
 var eh=ejes(dir)
 orla(q+UP*1.3,eh[0],eh[1],1.76,-u*2.,op,18,tin,true)
 fulgor(q+UP*1.3,eh[0],eh[1],.79,tin,op)
func cielo(q,id,f,t,d,x,eh,k):
 if k<.003:return
 var z=ALTURAS[id]*f
 var r=(.39+f*.61)*(11.52 if id==3 else 5.5)
 var centro=q+UP*z
 var tin=Color(BORDE[id]);var br=Color(LUZ[id])
 if id==3:
  var inc=.11+.146*sin(t*1.14)
  var h=versor(d,UP,inc)
  sol(centro,x,h,r,t*.74,k,nivel>0)
  rueda(centro,x,h,r*1.19,.105,Color(ORO,k))
  orla(centro,x,h,r*1.23,-t*.62,k,40,FU,true)
  for i in 10:
   var ang=i*TAU/10-t*.62
   var e=versor(x,h,ang);var lat=versor(h,-x,ang)
   var base=centro+e*r
   pluma(base,base+e*r*(.74 if i%2 else .49),UP*(.66+sin(t*2.+i)),lat*r*.112,FU,ORO,BL,k,7)
   if i%2==0:
    gema(base,UP*3.1,.53,Color(FU,k),Color(BL,k))
    fulgor(base,eh[0],eh[1],1.85,ORO,k)
  astro(centro+UP*2.04,eh[0],eh[1],r*.336,t*.34,k)
  for i in 3:
   var alt=q+UP*z*(.38+i*.213)
   var a=t*1.3+i*1.6
   var lat=versor(x,d,a)
   var y=versor(versor(d,-x,a),UP,.34)
   rueda(alt,lat,y,r*(.54+.15*i),.087,Color(ORO,k*.88))
   orla(alt,lat,y,r*(.54+.15*i),-t*.94,k*.68,24,FU,false)
 else:
  rueda(centro,x,d,r,.042,Color(tin,k*.82))
  orla(centro,x,d,r*.87,t*.76,k,24,br,id==6)
 var n=(7 if nivel else 3) if id==3 else (4 if nivel else 2)
 for i in n:
  var ant=q
  var count=32 if nivel else 13
  for j in range(1,count+1):
   var w=j/float(count);var ang=w*6.9+t*(1.41 if i%2 else -.97)+TAU*i/n
   var e=versor(x,d,ang)
   var pt=q+e*r*(.91-.74*sin(PI*w))*(.81+.19*cos(ang*2.))+UP*z*w
   var alpha=sin(PI*w)*k
   var lat=e.cross(UP)
   if j>1:
    raya(ant,pt,lat,.061+f*.093,Color(br,alpha*.91))
    superficie(ant,pt,pt+lat*.94,ant+lat*.94,Color(tin,alpha*.48),Color(tin,alpha*.48),Color(tin,0.),Color(tin,0.))
   if j%7==0:fulgor(pt,eh[0],eh[1],.31+.36*f,tin,alpha)
   ant=pt
func preparando(m,id,q,o,d,pasos,t):
 var f=clampf(pasos/240.,0.,1.);var r=Pulso.radio(pasos)
 var x=d.cross(UP);var eh=ejes(d)
 var tin=Color(BORDE[id]);var br=Color(LUZ[id])
 var k=s(0.,.20,f)
 alcance(m,q,id,r,t,tin,.94)
 var carga=s(0.,.078,f)*.77+.058*sin(t*3.)
 if id==3:super.antes(id,o,d,clampf(carga,0.,.89))
 else:
  var a0=o+UP*1.37
  var an=1.16+.67*f
  var det=s(.0,.22,f)
  rueda(a0-d*.81,x,UP,an,.022,Color(br,det))
  orla(a0-d*.81,x,UP,an*.87,t*1.7,det,18,tin,true)
  for g in [-1.,1.]:
   var pt=o+UP*(1.38+.08*cos(t*5.))+x*g*.42+d*.52
   fulgor(pt,eh[0],eh[1],.18+f*.33,tin,det)
 var y=q+UP*.14
 rueda(y,x,d,r*.875,.021,Color(br,.9))
 orla(y,x,d,r*.81,t*.44,k,28,tin,true)
 for i in (10 if nivel else 5):
  var a=i*TAU/(10 if nivel else 5)+t*.36
  var dir=versor(x,d,a);var lat=dir.cross(UP)
  var a0=y+dir*r*.96
  var al=UP*(.75+f*2.6+.31*sin(t*4.+i))
  gema(a0+al*.56,al*.42,.13*k,Color(tin,k),Color(BL,k))
  fulgor(a0+al,eh[0],eh[1],.25+f*.35,br,k)
  if nivel:
   for n in 4:
    var v0=fposmod(.521*i+n*.25+t*.43,1.)
    var z=a0.lerp(o+UP*1.22,v0)+lat*sin(PI*v0)*r*.41+UP*sin(v0*PI)*(1.52+.81*numero(i))
    gema(z,UP*.19,.07,Color(tin,k),Color(BL,k))
 if id==3:
  var sub=s(.185,1.,f)
  cielo(q,id,.19+.81*sub,t,d,x,eh,s(.15,.35,f))
  if sub>.01:linea(q,q+UP*72.*(.19+.81*sub),.056+.083*f,Color(ORO,.76*sub))
 else:cielo(q,id,.28+.72*f,t,d,x,eh,.64*s(.36,.83,f))
func liberar_amplio(id,o,b,u,pasos,m=null):
 var f=clampf(pasos/240.,0.,1.)
 var centro=b if id>=3 else o
 var d=b-o;d.y=0.;d=d.normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d)
 var r=Pulso.radio(pasos)
 var tin=Color(BORDE[id]);var br=Color(LUZ[id])
 var golpe=GOLPE[id];var t=(u-golpe)/(1.-golpe)
 var k=1.-s(.79,1.,u)
 var esc=r*.68/[6.58,6.24,6.41,6.52,6.5,7.46,6.49][id]
 var base=Basis.from_scale(Vector3(esc,maxf(.62,esc*(1.29 if id==3 else 1.16)),esc))
 var vprev=v;v=PackedVector3Array()
 var a=centro+base.inverse()*(o-centro)
 var z=centro+base.inverse()*(b-centro)
 super.liberar(id,a,z,u)
 var bloque=Transform3D(base,centro-base*centro)*v
 v=vprev;v.append_array(bloque)
 alcance(m,centro,id,r,u,tin,k)
 if f<.06:return
 var grande=s(.1,.88,f)
 var cielo0=grande*(1.-s(golpe-.08,golpe+.21,u))
 var tt=f*10.+u*2.25
 if id==3:
  cielo(centro,id,.19+.81*s(.185,1.,f),tt,d,x,eh,cielo0)
  var tope=centro+UP*(72.*(.19+.81*s(.185,1.,f)))
  var punta=tope.lerp(centro,s(.23,golpe,u))
  if u>.23 and u<.74:
   var fuerza=pulso(.23,.37,.576,.74,u)*grande
   for dim in [1.74,1.15,.56]:
    var color=FU if dim>1.6 else (ORO if dim>.6 else BL)
    var anchura=dim*fuerza
    raya(tope,punta,eh[0],anchura,Color(color,fuerza*(.48 if dim>1.6 else .95)))
   fulgor(punta,eh[0],eh[1],5.32,ORO,fuerza)
   if nivel:
    for j in 6:
     var e=radial(j*TAU/6+u*6.)
     relampago(tope+e*5.,punta+e*1.5,FU,ORO,u*8.+j,.87*fuerza,.124)
 else:
  cielo(centro,id,.28+.72*f,tt,d,x,eh,cielo0*.44)
 if t<0. or k<=.001:return
 var op=k*s(0.,.14,t)*f
 var mov=1.-pow(1.-t,4.)
 for j in (14 if nivel else 8):
  var a0=j*2.39996
  var ant=centro
  for i in range(1,8):
   var l=i/7.
   var pt=borde(m,centro,r*mov*l*(.72+numero(j+3)*.28),a0+.093*sin(12.*l+j),.114)
   var lat=(pt-ant).cross(UP).normalized()
   raya(ant,pt,lat,(1.-.8*l)*.31*f,Color(NOCHE,op))
   raya(ant+UP*.02,pt+UP*.02,lat,(1.-.8*l)*.122*f,Color(br,op))
   ant=pt
  var e=radial(a0)
  var pico=ant+UP*(2.+numero(7+j)*4.1)*sin(t*PI)*f
  pluma(ant,pico,e*.54,e.cross(UP)*.56,NOCHE,tin,br,op,6)
 if nivel:
  for i in (74 if nivel==2 else 32):
   var h=clampf((t-.17*numero(i))/.83,0.,1.)
   var e=radial(2.399*i)
   var pos=centro+e*r*(.39+.59*numero(i+64))*sqrt(h)+UP*(.12+sin(PI*h)*f*(2.6+7.6*numero(i)))
   var eje=versor(UP,e,i+8.*h)*(.22+numero(i+9)*.49)*sin(PI*h)
   gema(pos,eje,.18*op,Color(NOCHE,op),Color(br,op))
   if i%3==1:fulgor(pos,eh[0],eh[1],.39,tin,op)
