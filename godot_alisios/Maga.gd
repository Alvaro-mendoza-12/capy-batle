extends "res://Nova.gd"
# Corona del ocaso. Los ejes de los sellos están en espacio de mundo.
var ancla_en_vivo=[]
const LIBRO=preload("res://Palma.gd")
const ORO=Color("ffb821")
const ASC=Color("ff4512")
const BL=Color("fffadc")
const FU=Color("ff2076")
const MAL=Color("9324ff")
const FR=Color("67ffff")
const RUBI=Color("fe124d")

func versor(x,y,a):
 return x*cos(a)+y*sin(a)
func raya(a,b,lat,w,col):
 var z=lat*w
 quad(a+z,a-z,b-z,b+z,col)
func rueda(q,x,y,r,w,co,a=0.,ext=TAU,n=56):
 var u=versor(x,y,a);var m=n if nivel else maxi(8,n/2)
 for i in range(1,m+1):
  var z=versor(x,y,a+i*ext/m)
  quad(q+u*(r-w),q+z*(r-w),q+z*(r+w),q+u*(r+w),co)
  u=z
func orla(q,x,y,r,phi,k,n,tin,eslabon):
 var w=.0042*r
 for i in n:
  var a=phi+i*TAU/n
  var e=versor(x,y,a)*r;var b=versor(y,-x,a)*r
  var l=TAU*.54/n;var vano=.043 if eslabon else .085
  var iz=q+e-b*l;var de=q+e+b*l
  var d1=q+e*(1.+vano);var d2=q+e*(1.-vano)
  var c0=Color(tin,k)
  raya(iz,d1,(e-b*.4)/r,w,c0);raya(d1,de,(e+b*.4)/r,w,c0)
  raya(iz,d2,(e+b*.4)/r,w,c0);raya(d2,de,(e-b*.4)/r,w,c0)
  if i%2==0:
   var p0=q+e
   grad(iz,d1,p0,Color(tin,.05*k),c0,Color(BL,k))
   grad(de,d2,p0,Color(tin,.05*k),c0,Color(BL,k))
   if not eslabon:raya(p0-b*.085,p0+b*.085,e/r,w,Color(BL,k))
func sol(q,x,y,r,phi,k,detalle):
 if k<.01 or r<.02:return
 var l=Color(ORO,k);var nu=Color(BL,k);var piel=Color(ASC,k)
 var x0=x*r;var y0=y*r
 pupila(q,x,y,r,Color(FU,0.),Color(ASC,.14*k),40)
 rueda(q,x0,y0,.933,.037,Color(ASC,.33*k))
 rueda(q,x0,y0,.949,.008,piel)
 rueda(q,x0,y0,.933,.0048,nu)
 rueda(q,x0,y0,.303,.016,l)
 rueda(q,x0,y0,.295,.006,nu)
 rueda(q,x0,y0,.246,.004,nu,0.,TAU,32)
 # Diez lóbulos curvos de una roseta. Cada costilla se afina hacia la punta.
 var pasos=16 if nivel else 7
 for j in 10:
  var a=j*TAU/10.+phi
  var base=versor(x0,y0,a)*.298;var a0=q+base;var a1=a0;var a2=a0
  for h in range(1,pasos+1):
   var b=h/float(pasos)
   var arg=a+1.095*b
   var e=versor(x0,y0,arg)
   var pt=q+e*(.298+.635*sin(b*PI*.5))
   var pd=pt-e*(.006+.016*b)
   var borde=pt-e*(.009+.18*sin(PI*b))
   superficie(a0,pt,pd,a1,nu,l,piel,l)
   superficie(a1,pd,borde,a2,piel,piel,Color(ASC,0.),Color(FU,0.))
   a0=pt;a1=pd;a2=borde
  var c0=versor(x0,y0,a);var u0=versor(y0,-x0,a)
  grad(q+c0*.38,q+c0*.67-u0*.03,q+c0*.82,Color(ORO,0.),l,Color(ORO,0.))
  if detalle:
   rueda(q,x0,y0,.867,.004,l,a,.43,7)
   rueda(q,x0,y0,.399,.005,l,a+.19,.36,6)
   var z=q+c0*.985
   for g in [-1,1]:
    var w=z+u0*g*.045
    grad(z+c0*.162,w,z,nu,l,Color(ASC,.33*k))
    grad(z-c0*.095,w,z,l,piel,nu)
 if detalle:
  orla(q,x,y,r*.998,-phi*.67,k,36,Color("ffcb4d"),true)
  if nivel>0:
   for i in 60:
    var p0=i*TAU/60.+phi*.43;var d0=versor(x0,y0,p0);var t=versor(y,-x,p0)
    raya(q+d0*.792,q+d0*(.823 if i%3 else .86),t,.0036*r,nu)
   rueda(q,x0,y0,1.085,.0028,l)
func foco_fuego(q,xx,yy,r,k,t,calido):
 var hot=FR if not calido else ORO
 var c0=FU if calido else Color("7130ff")
 pupila(q,xx,yy,2.31*r,Color(c0,.88*k),Color(c0,0.))
 pupila(q,xx,yy,r,Color(BL,k),Color(c0,k))
 rueda(q,xx,yy,r*.89,r*.054,Color(hot,k),t,4.7,28)
 pupila(q,xx,yy,r*.66,Color(Color.WHITE,k),Color(hot,k))
 fulgor(q,xx,yy,r*1.81,hot,k)
 cuchilla(q-xx*3.3*r,q+xx*5.45*r,yy,.074*r,hot,BL,k)
func mano(o,d,x,t):
 if not ancla_en_vivo.is_empty():return ancla_en_vivo[0]
 var a=clampf(t*.8,0.,31.9999);var h=LIBRO.CURVA[int(a)].lerp(LIBRO.CURVA[int(a)+1],fmod(a,1.))
 return o-x*h.x+UP*(h.y-.042)+d*h.z
func baculo(o,d,x,t,eh):
 var k=pulso(.0,3.9,21.,25.,t);var a=s(2.,12.,t);var b=s(13.,18.2,t)
 var q=mano(o,d,x,t)
 var eje=(UP*(.97-.80*b)+d*(.27-.31*a+1.02*b)-x*(.29+.15*a-.29*b)).normalized()
 var lat=(x-eje.dot(x)*eje).normalized();var f=lat.cross(eje)
 var cabeza=q+eje*(.916+.026*a)
 if k<.002:return cabeza
 var l=eh[0];var h=eh[1]
 var punta=q-eje*(.599-.38*b)
 linea(punta,cabeza-eje*.207,.033,Color("36143a",k))
 linea(punta,cabeza-eje*.207,.019,Color("9b4a46",k))
 for v0 in [punta,q+eje*.12,q-eje*.116,cabeza-eje*.28]:
  linea(v0-eje*.036,v0+eje*.036,.045,Color(ORO,k))
  linea(v0-eje*.009,v0+eje*.009,.05,Color(BL,k))
 gema(punta-eje*.03,-eje*.154,.047,Color(RUBI,k),Color(ORO,k))
 # Media luna de latón que encierra al rubí.
 var ax=lat*cos(.39+.65*b)+f*sin(.39+.65*b)
 for g in [1.,-1.]:
  var e0=cabeza-eje*.32
  for i in range(1,18):
   var z=i/17.;var ang=2.64*z
   var p0=cabeza-eje*(.234*cos(ang)+.086*(1.-z))+(ax*g+f*z*.37)*(.212*sin(ang))
   linea(e0,p0,.046*(1.-z*.88),Color("ac4b22",k))
   linea(e0,p0,.023*(1.-z*.83),Color("ffe68a",k));e0=p0
  gema(e0,eje*.092,.026,Color(FU,k),Color(BL,k))
 var r=.097+.047*a+.034*b
 pupila(cabeza,l,h,r,Color("ff6980",k),Color("b0004c",k),32)
 rueda(cabeza,l,h,r,.005,Color(ORO,k))
 fulgor(cabeza-.026*l+.033*h,l,h,.047+.03*a,BL,k)
 var m=pulso(4.,10.,18.,22.,t)
 pupila(cabeza,l,h,r*3.,Color(FU,.55*m),Color(FU,0.))
 if m>.01:
  for j in (6 if nivel else 3):
   var dir=versor(l,h,j*TAU/6.+t*.12)
   var z=versor(h,-l,j*TAU/6.+t*.12)
   var fin=cabeza+dir*(.47+.34*sin(2.*j+.34*t))+.26*z
   var origen=cabeza
   for i in range(1,12):
    var a0=i/11.;var pt=cabeza.lerp(fin,a0)+z*sin(a0*PI)*(.135+.07*sin(i*11.+j+.95*t))
    var w=.015*(1.-a0*.79)
    raya(origen,pt,z,w*3.,Color(MAL,.4*m));raya(origen,pt,z,w,Color("fa80ff",m));raya(origen,pt,z,w*.37,Color(BL,m));origen=pt
  foco_fuego(cabeza,l,h,r*(.47+.49*b),m,t,false)
 return cabeza
func ritual(o,d,x,t,eh):
 var l=eh[0];var h=eh[1]
 var k=pulso(0.,6.2,18.,26.,t)
 if k<.002:return
 var r=2.13*(.26+.74*(1.-pow(1.-s(0.,14.,t),2.)))
 sol(o,d,x,r,-.138*t,k,true)
 rueda(o,d,x,r*1.204,.006,Color(FU,k))
 # Vientos concéntricos, descendentes alrededor de la figura.
 for j in (7 if nivel else 4):
  var f=fposmod(t*.033+j*.143,1.)
  var centro=o+UP*(1.-f)*2.74
  var a0=t*.48+j*2.21
  var rad=(1.65-.5*f+.18*sin(j*5.))*minf(1.,r)
  trazo(centro,x,d,rad,a0,4.6,.081,FU,ORO,k*pow(sin(f*PI),.65),UP*.026,18)
  rueda(centro+UP*.061,x,d,rad*1.059,.005,Color(FU,k*.77*sin(f*PI)),a0+1.,4.,28)
 for i in (76 if nivel==2 else 29):
  var p0=numero(i+56);var f=fposmod(numero(i+22)+t*.048,1.)
  var q=o+radial(i*2.4+.115*t)*(.61+1.59*p0)+UP*(2.76*f)
  var a=sin(PI*f)*k
  var col=[FU,ORO,Color("47fceb"),BL,MAL][i%5]
  if i%3==0:fulgor(q,l,h,(.03+.086*p0)*a,col,a)
  else:cuchilla(q,q+(UP*1.56+radial(i*2.4+.115*t+1.57))*(.024+.13*p0),l,.012,col,BL,a)
func disparar(o,d,x,t,eh):
 var punta=baculo(o,d,x,t,eh)
 var k=pulso(14.52,18.11,22.45,25.64,t)
 if k<.001:return punta
 var radio=1.63*pow(s(14.95,20.8,t),.63)
 var p0=punta+d*.162
 sol(p0,x,UP,radio,.27*t,k,true)
 var a0=pulso(17.,20.,21.,24.5,t)
 if a0>.02:orla(p0+d*.092,x,UP,radio*1.2,-t*.17,a0,42,Color("ff79f6"),true)
 foco_fuego(p0+d*.026,eh[0],eh[1],(.13+.19*a0),k,t,false)
 return p0
func antes(id,o,dir,u):
 if id!=3:
  super.antes(id,o,dir,u)
  return
 var d=Vector3(dir.x,0,dir.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d);var t=u*18.
 semilla=2.61
 # Destello sobre las pupilas anclado a los dos huesos de la cara.
 var be=pulso(1.24,4.5,6.9,10.9,t)
 if be>.005:
  for curva in [LIBRO.DER,LIBRO.IZQ]:
   var a=t*.8;var v0=curva[int(a)].lerp(curva[int(a)+1],fmod(a,1.))
   var p0=o-x*v0.x+UP*(v0.y-.042)+d*v0.z
   if not ancla_en_vivo.is_empty():p0=ancla_en_vivo[1 if v0.x<0 else 2]
   var l=eh[0];var h=eh[1]
   pupila(p0,l,h,.079,Color(RUBI,be*.97),Color(RUBI,0.))
   rueda(p0,l,h,.023,.004,Color(ASC,be),0.,TAU,18)
   fulgor(p0,l,h,.027,Color("ff7135"),be)
   if v0.x<0.:cuchilla(p0-l*.145,p0+l*.31,h,.0042,FU,BL,be)
 ritual(o,d,x,t,eh)
 disparar(o,d,x,t,eh)
func portales(b,d,x,u,eh):
 # Los tres sellos se ensamblan a distintas alturas sobre el mismo eje.
 var cal=Color("ff96eb")
 var montaje=pulso(.184,.345,.419,.534,u)
 if montaje>.001:
  for j in 5:
   var cen=b+UP*(1.11+j*1.48)
   var radio=[1.57,2.34,1.31,1.73,1.08][j]*(.52+.48*montaje)
   rueda(cen,d,x,radio,.024,Color(ORO,montaje))
   rueda(cen,d,x,radio+.072,.008,Color(BL,montaje*.91))
   for i in 3:
    trazo(cen,d,x,radio*.882,i*2.09+u*11.*(1.-2.*(j%2)),1.84,.18,ASC,ORO,montaje,UP*.17,10)
  if nivel:
   for i in 120:
    var a0=numero(i+81)*4.*PI+u*6.9
    var v0=fposmod(.621*i+u*1.1,1.)
    var p0=b+UP*8.91*v0+radial(a0)*(.21+.72*numero(i+7))
    var l=eh[0];var h=eh[1];var op=pulso(.0,.13,.88,1.,v0)*montaje
    if i%6==0:fulgor(p0,l,h,.089,BL,op)
    else:cuchilla(p0,p0+UP*.164,l,.018,ORO,BL,op)
 for j in [2,1,0]:
  var a=.006+[.086,0.,.049][j]
  var k=pulso(a,a+.112,.413+.018*j,.552+.009*j,u)
  if k<.001:continue
  var r=[3.82,3.19,5.16][j]*(.12+.88*pow(s(a,a+.125,u),.35))*(1.-.28*s(.387,.52,u))
  var phi=u*[5.1,-6.4,6.82][j]+j
  var q=b+UP*([.136,4.27,8.41][j]+(.39+.16*j)*(1.-s(a,.35,u))+.103*sin(20.*u+j))
  sol(q,d,x,r,phi,k,j!=1 and (j==2 or nivel>0))
  var f=s(a+.067,a+.207,u)*k
  if f>.005:
   orla(q,d,x,r*1.164,-phi,f,44 if nivel else 20,cal,true)
   rueda(q,d,x,r*1.238,.012,Color(FU,f))
   for i in 6:
    var e=versor(d,x,i*TAU/6.-phi);var lat=e.cross(UP);var pt=q+e*r*1.159
    for g in [1.,-1.]:
     var p1=pt+lat*r*.096*g
     raya(pt+e*r*.21,p1,(lat+g*.5*e).normalized(),r*.007,Color(ORO,f))
     raya(pt-e*r*.21,p1,(lat-g*.5*e).normalized(),r*.007,Color(ORO,f))
    fulgor(pt,eh[0],eh[1],.185,cal,f)
  if j>0 and nivel:
   for i in 3:
    var a0=TAU*i/3.+u*4.2
    trazo(q,d,x,r*.756,a0,1.77,.062,FU,ORO,k,UP*.42,11)
  foco_fuego(q,eh[0],eh[1],.15+.13*j,k,phi,true)
 var k0=pulso(.008,.144,.39,.52,u)
 for i in (79 if nivel else 24):
  var z=fposmod(.8321*i+u*1.94,1.)
  var q=b+UP*z*9.+radial(i*2.4+u*3.9)*(3.-2.66*sin(PI*z)*s(.1,.42,u))*(.36+.72*numero(i+9))
  var tint=ORO if i%3 else FU
  var br=k0*sin(PI*z)
  if i%5==1:fulgor(q,eh[0],eh[1],.11,tint,br)
  else:cuchilla(q,q+UP*(.08+.32*numero(i+19)),eh[0],.017,tint,BL,br)
func columna(b,eh,u):
 var k=pulso(.272,.386,.534,.783,u)
 if k<.003:return
 var q=b+UP*11.83*(1.-s(.346,.463,u))
 var w=(.064+.424*s(.345,.465,u)+.053*sin(u*48.)*s(.31,.44,u))*(1.-s(.499,.77,u))
 var l=eh[0];var h=eh[1]
 var cielo=b+UP*49.
 for j in 5:
  var ancho=w*[6.4,2.45,1.32,.98,.57][j]
  var color=[RUBI,ASC,ORO,BL,Color.WHITE][j]
  var co=Color(color,k*[.17,.46,.93,1.,1.][j])
  var fin=Color(color,0.) if j<3 else co
  for g in [-1.,1.]:
   var ac=l*g*ancho
   superficie(q,cielo,cielo+ac,q+ac,co,co,fin,fin)
 for j in 17:
  var e=radial(j*2.4-u*14.)
  var r=w*(1.27+1.72*numero(j+4))
  var pt=q+e*r+UP*12.*fposmod(j*.55-4.*u,1.)
  cuchilla(pt,pt+UP*4.7,l,.02+.036*numero(j+3),ASC,BL,k)
 for i in 3:
  var f=fposmod(u*5.2+i*.34,1.)
  trazo(q+UP*f*6.,l,l.cross(UP),w*(2.+f),u*35.+i*3.,4.7,.084,ASC,BL,k,UP*1.34,20)
 foco_fuego(q,l,h,.21+w*.91,k,u*21.,true)
 var onda=pulso(.414,.449,.462,.5,u)
 if onda>.001:
  var z=q+UP*.54
  var t0=1.94*(1.-s(.422,.488,u))+.03
  rueda(z,l,h,t0,.026,Color(ORO,onda))
  for i in 8:
   var e=versor(l,h,i*TAU/8.)
   var lat=versor(h,-l,i*TAU/8.)
   cuchilla(z,z+e*t0*(1.21 if i%2 else 2.5),lat,.115,ORO,BL,onda)
  fulgor(z,l,h,1.26,ORO,onda)
func astro(q,l,h,r,t,k):
 # Hemisferio visible. Células del frente de fuego, bandas de convección y corona.
 var frente=h.cross(l).normalized()
 var tejido=15 if nivel else 9
 var lados=104 if nivel else 54
 var ant=[];var pal=[]
 var enfriar=s(.515,.91,t)
 for j in range(tejido+1):
  var g=j*PI*.5/tejido
  var ancho=sin(g);var z=cos(g)
  var aro=[];var al=[]
  for i in range(lados+1):
   var a=TAU*i/lados
   var y=sin(a)*ancho;var x=cos(a)*ancho
   var u=3.2*y-2.8*t;var v0=3.2*x-.55*sin(1.7*t+4.*y)
   var temp=sin(u*5.2+1.8*cos(v0*2.6+2.*t))+sin(v0*5.4+1.4*sin(3.*u))+sin(3.7*(v0+u)+t*6.5)+.7*cos(7.*u-5.*v0+t*5.8)
   var ext=.016*temp+.013*sin(15.*a-6.*t)*ancho
   var pt=q+(l*x+h*y+frente*z)*r*(1.+ext)
   var br=1.20-.28*ancho-.33*pow(ancho,8.)+.18*y+.085*temp-.55*enfriar
   var cal=Color("fffde4")
   if br<.94:cal=Color("fff57b")
   if br<.81:cal=Color("ffc22a")
   if br<.68:cal=Color("ff7113")
   if br<.58:cal=Color("ff3b0e")
   if br<.42:cal=Color("bd1627")
   if br<.21:cal=Color("531340")
   if j==tejido:cal=ORO.lerp(RUBI,enfriar)
   if j and i:
    superficie(aro[i-1],pt,ant[i],ant[i-1],al[i-1],Color(cal,k),pal[i],pal[i-1])
   aro.append(pt);al.append(Color(cal,k))
  ant=aro;pal=al
func nube_fuego(q,l,h,r,f,g,op):
 if op<.01:return
 var a=Color("ffc327").lerp(Color("99304d"),g)
 var b=Color("ff6c10").lerp(Color("371641"),g)
 var z=Color("ca1941").lerp(Color("231334"),g)
 var lum=Color("fff9a9").lerp(Color("ff6324"),g)
 var p0=q;var p1=q;var p2=q;var p3=q
 var n=28 if nivel else 15
 for i in range(n+1):
  var u=TAU*i/n
  var v0=l*cos(u)+h*sin(u)
  var t0=1.+.091*sin(4.*u+f)+.062*sin(7.*u-f*.7)
  var pt=q+v0*r*t0
  var x=q+v0*r*(t0-.079)-h*r*.039
  var y=q+v0*r*(.72+.107*sin(4.*u+f))-h*r*.17
  var m=q+v0*r*(.44+.089*sin(u*5.-f))-h*.28*r
  if i:
   var light=sin(u+.46*cos(f))
   var c0=Color(lum if light>.06 else b,op);var c1=Color(a if light>.01 else z,op)
   var c2=Color(b,op);var c3=Color(z,op)
   superficie(p0,pt,x,p1,c0,c0,c1,c1)
   superficie(p1,x,y,p2,c1,c1,c2,c2)
   superficie(p2,y,m,p3,c2,c2,c3,c3)
   tri(p3,m,q-h*.21*r,c3)
  p0=pt;p1=x;p2=y;p3=m
func detonacion(b,d,x,eh,t):
 var l=eh[0];var h=eh[1]
 var k=1.-s(.57,.997,t)
 var ext=1.-pow(1.-t,5.48)
 var r=.31+6.25*ext
 var q=b+UP*(.19+3.42*ext+2.23*t*t)
 var op=1.-s(.592,.867,t)
 var a=1.-s(.032,.296,t)
 var g=s(.25,.87,t)
 # Frente de presión, torbellinos y surcos de brasas.
 for j in 3:
  var avance=clampf(t*1.67-j*.102,0.,1.)
  if avance>0. and avance<1.:
   var R=14.2*(1.-pow(1.-avance,2.5))+.16
   var p0=b+UP*(.054+j*.17+.3*avance)
   var tint=Color(ORO if j!=1 else BL,(1.-avance)*.92)
   rueda(p0,d,x,R,.091*(1.-avance),tint,0.,TAU,84)
   rueda(p0,d,x,R-.145,.021,Color(ASC,tint.a))
   for i in 4:trazo(p0,d,x,R*.92,t*3.+i*PI*.5,1.28,.62,ASC,BL,tint.a,UP*.32,11)
 if t>.15:
  for i in 19:
   var p0=b+UP*.006;var ang=i*2.4
   for j in 6:
    var p1=p0+radial(ang+.71*sin(i*3.61+j*4.69))*(.36+.59*numero(i*15+j))
    var w=.076*(1.-j*.14)
    var lat=radial(ang+PI*.5)
    raya(p0,p1,lat,w*2.1,Color("501327",k*.56));raya(p0,p1,lat,w,Color(ASC,k));raya(p0,p1,lat,w*.28,Color(ORO,k))
    p0=p1
 # La envolvente exterior se separa del núcleo como una segunda onda caliente.
 if op>.01:
  var halo0=1.-s(.37,.83,t)
  var rd=r*(1.24+.67*t)
  var dome=q-UP*(.31+.57*t)
  pupila(dome,l,h,rd,Color(ASC,0.),Color(ASC,.38*halo0),78)
  rueda(dome,l,h,rd,.017,Color(ORO,.77*halo0),0.,TAU,100)
  for j in 5:
   trazo(dome,l,h,rd*(1.-j*.052),j*1.26+t*1.35,1.96,.16,ASC,ORO,halo0*.46,UP*.14)
  pupila(q,l,h,r*1.98,Color(ASC,.91*op),Color(ASC,0.),52)
  for i in (36 if nivel else 19):
   var e=versor(l,h,i*2.4);var lat=versor(h,-l,i*2.4)
   var z=numero(i+12)
   cuchilla(q,q+e*r*(1.25+1.42*z),lat,(.063+.21*z)*r,ASC,BL,(1.-s(.06,.46,t))*.94)
  astro(q,l,h,r,t,op)
  for i in 9:
   var phi=i*TAU/9.+t*1.18
   var e=versor(l,h,phi)
   var p0=q+e*r*(.82+.09*sin(i*37.+t*15.))
   nube_fuego(p0,l,h,r*(.099+.104*numero(i+32)),i-t*5.,g,op*.93)
  if a>.004:
   foco_fuego(q,l,h,r*.96,a,t,true)
   cuchilla(q-l*13.,q+l*24.,h,.274,ORO,BL,a)
 # El humo se abre en dos cotas. Oculta el núcleo al final, deja pasar la luz por la base.
 for j in [1,0]:
  var n=(15 if nivel else 8) if j else (19 if nivel else 11)
  for i in n:
   var v0=numero(i+j*87);var ang=TAU*i/n+j*1.3
   var u=clampf((t-.12*j-.096*v0)/(1.-.12*j-.096*v0),0.,1.)
   var tr=1.-pow(1.-u,3.7)
   var pt=b+radial(ang+.11*u)*((5.93+v0*1.15)*tr+.55*u)
   var h0=.08+(.41+.86*v0)*u
   if j:pt=q+versor(l,h,ang)*r*(.72+.21*v0)*tr+UP*(t*.85-.17)
   else:pt+=UP*h0
   var ra=(.73+1.03*numero(i+22))*pow(tr,.74)*(.49+.69*u+(.65 if j==0 else .11))
   var co=s(.04,.37,u)*(1.-s(.62+v0*.18,.998,u))
   if j:co*=s(.44,.73,t)
   nube_fuego(pt,l,h,ra,1.551*i+4.2*u,s(.277,.89,u),co)
 for i in (133 if nivel==2 else 54):
  var u=clampf((t-.183*numero(2*i))/(1.-.183*numero(2*i)),0.,1.)
  var e=radial(2.4*i);var y0=numero(i+711)
  var v0=e*(6.7+numero(i+4)*6.21);var sal=2.-2.*u
  var pt=b+v0*(1.-pow(1.-u,2.))+UP*(.1+u*(1.-u)*(4.+y0*36.))
  var vel=(sal*v0+UP*((1.-2.*u)*(3.+22.*y0))).normalized()
  var co=pulso(.01,.1,.71,.999,u)
  var tam=(.021+.053*y0)*co
  if i%4==0:
   gema(pt,vel*tam*2.67,tam,Color("3a1132",co),Color(ASC,co))
  else:
   cuchilla(pt-vel*tam*(2.+7.*(1.-t)),pt,l,tam*.39,ASC,BL,co)
   if i%4==2:fulgor(pt,l,h,tam*1.8,ORO,co)
func liberar(id,o,b,u):
 if id!=3:
  super.liberar(id,o,b,u)
  return
 semilla=2.61
 var d=(b-o);d.y=0.;d=d.normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d)
 var t=18.+u*54.
 if u<.16:
  ritual(o,d,x,t,eh)
  var q=disparar(o,d,x,t,eh)
  var k=1.-s(.07,.16,u)
  var z=b+UP*1.12
  var l=eh[0];var h=eh[1]
  var eje=d.cross(vista).normalized()
  if eje.length_squared()<.1:eje=UP
  cuchilla(q,z,eje,.27,FR,BL,k)
  cuchilla(q,z,eje,.096,ORO,BL,k)
  var sf=s(.016,.094,u)
  var bola=q.lerp(z,sf)
  foco_fuego(z,l,h,.49*k,k,t,true)
  if u>.016:
   var ra=(.073+sf*.624)*k
   pupila(bola,l,h,ra*2.9,Color(ASC,k),Color(ASC,0.))
   astro(bola,l,h,ra,.25*sf,k)
   for j in 5:
    trazo(bola,l,h,ra*1.1,j*1.24+u*31.,1.55,.082,ASC,ORO,k,UP*.12,11)
  rueda(b,d,x,3.3*pow(s(-.015,.145,u),.33),.055,Color(ORO,k))
 if u<.58:portales(b,d,x,u,eh)
 if u<.785:columna(b,eh,u)
 var g=GOLPE[3]
 if u>=g:detonacion(b,d,x,eh,(u-g)/(1.-g))
