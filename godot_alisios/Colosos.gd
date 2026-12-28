extends "res://Maga.gd"
# Una segunda fase escultórica con ejes de mundo para cada uno de los siete poderes.
const AGUA=Color("0c80ff")
const ESPUMA=Color("75fffa")
const HIELO=Color("9cfbff")
const CIELO=Color("3865fa")
const SELVA=Color("009365")
const CAL=Color("baff38")
const PETALO=Color("ff5294")
const NOCHE=Color("24165e")
const LAVA=Color("ff3b0d")
const MAR=Color("106abe")
func antes(id,o,dir,u):
 super.antes(id,o,dir,u)
 var d=Vector3(dir.x,0,dir.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d)
 var k=pulso(.035,.48,.85,1.,u)
 if k<.003:return
 var tin=Color(BORDE[id]);var base=Color(TONO[id]);var luz=Color(LUZ[id])
 var r=(.42+.66*s(.0,.372,u)+.12*u)*[2.2,2.06,2.25,2.42,1.92,2.06,2.14][id]
 var m=[6,5,6,10,8,7,4][id];var rot=u*(1.62 if id%2 else -1.95)
 var pt=o+UP*.034
 rueda(pt,x,d,r,.014,Color(tin,.83*k))
 orla(pt,x,d,r*.913,rot,k,m*4,tin,id==6 or id==3)
 for n in m:
  var w=rot+n*TAU/m;var e=versor(x,d,w);var lat=e.cross(UP)
  var b=pt+e*r*.48
  for g in [-1.,1.]:
   var a=b+lat*(g*r*.23)+e*r*.12
   var tip=pt+e*r*1.16
   raya(a,tip,(lat+e*g*.27),.012,Color(tin,k))
   grad(pt,tip,a,Color(base,.06*k),Color(luz,.86*k),Color(base,.015*k))
  var f=fposmod(n*.385+u*.98,1.)
  var q=pt+e*(r*(1.-.57*f))+UP*(f*(2.41+.61*cos(n)))
  fulgor(q,eh[0],eh[1],.18*sin(f*PI),tin,k)
  if nivel and id!=3:
   var nodo=o-d*.59+UP*1.54
   var punta=nodo+versor(x,UP,w)*r*.9
   var t0=versor(x,UP,w+.44)
   filo(punta,nodo+versor(x,UP,w+.71)*r*.91,t0*.31,t0*.073,base,luz,k,8)
   gema(punta,t0*.136,.06,Color(base,k),Color(luz,k))
func pluma(raiz,fin,doblez,ancho,base,medio,punta,k,n=10):
 if k<.007:return
 var a=raiz;var b=raiz;var m=raiz
 var color=Color(base,k)
 if not nivel:n=maxi(4,n/2)
 for j in range(1,n+1):
  var t=j/float(n);var f=sin(t*PI)
  var z=raiz.lerp(fin,t)+doblez*f
  var w=ancho*f*(1.36-.76*t)
  var c1=Color(base.lerp(medio,s(.02,.76,t)).lerp(punta,s(.56,1.,t)),k)
  var sombre=Color(base.lerp(medio,t*t),k*.82)
  var luz=Color(punta,k)
  superficie(a,z+w,z,m,sombre,sombre,c1,color)
  superficie(b,z-w,z,m,Color(medio,k*.84),luz,c1,color)
  if j>1:raya(a,z+w,ancho.normalized(),.014*k,luz)
  a=z+w;b=z-w;m=z;color=c1
func espuma(cen,d,x,u,k,eh):
 var n=3 if nivel else 2
 for j in n:
  var ang=j*TAU/n+u*6.26
  var m=cen;var a0=cen
  var cant=36 if nivel else 18
  for i in range(cant+1):
   var f=i/float(cant)
   var e=versor(d,x,ang-f*3.2)
   var w=pow(f,1.65)
   var q=cen+e*(1.57+f*4.6)+UP*(.34+w*5.45+.15*sin(24.*f+7.*u))*k
   var velo=q-UP*(.36+1.23*f)*k+e*.12
   var alfa=sin(f*PI)*k
   if i:
    superficie(a0,velo,q,m,Color(CIELO,0.),Color(CIELO,.08*alfa),Color(ESPUMA,alfa),Color(AGUA,alfa))
    raya(q,m,e,.052,Color(BL,alfa))
    if i%2==1:gema(q+UP*.38*alfa,e*.084+UP*.19,.053,Color(AGUA,alfa),Color(ESPUMA,alfa))
   m=q;a0=velo
# Bruna. Las aletas se doblan a lo largo de la envergadura y la cola responde después.
func manta(o,d,x,u,eh):
 var t=s(.115,.953,u);var k=pulso(.125,.36,.75,.971,u)
 if k<.01:return
 var f=sin(PI*t)
 espuma(o,d,x,u,k,eh)
 var phi=.68-1.43*t+.18*sin(8.*t)
 var cara=d*cos(phi)+UP*sin(phi);var arriba=UP*cos(phi)-d*sin(phi)
 var centro=o+d*(-3.64+7.84*t)+UP*(1.12+5.39*f)
 var lat=x*cos(1.26*t-.63)+arriba*sin(1.26*t-.63)
 var ala=lat.cross(cara).normalized()
 var der=Color("043581");var z=Color("0f7df8")
 var escala=.25+.75*k
 var cuantos=21 if nivel else 11
 for g in [-1.,1.]:
  var a0=centro;var a1=centro;var a2=centro;var a3=centro
  for i in range(cuantos+1):
   var w=i/float(cuantos)
   var mov=sin(12.9*t-w*2.83)*w*w*2.61
   var raiz=centro+lat*g*6.73*escala*w+ala*(mov-.61*w)*escala
   var hombro=raiz+cara*(1.94-1.34*w*w+.15*sin(3.84*w))*escala
   var cola=raiz+cara*(-2.63+3.23*pow(w,.67))*escala
   var arco=hombro.lerp(cola,.34)+ala*(.23+.37*(1.-w))*(1.-w)*escala
   var reborde=hombro.lerp(arco,.148)
   if i:
    var ca=Color(ESPUMA,k);var cb=Color(z,k);var cc=Color(der,k);var cm=Color("13b9e8",k)
    superficie(a0,hombro,reborde,a1,Color(BL,k),ca,cm,ca)
    superficie(a1,reborde,arco,a2,cm,cb,cc,cb)
    superficie(a2,arco,cola,a3,cb,cc,cm,ca)
    raya(a3,cola,arriba,.041*k,ca)
    if i%2==0:
     var q=arco.lerp(cola,.44)
     raya(arco,cola,lat,.017,Color(ESPUMA,.73*k))
     fulgor(q,eh[0],eh[1],.094+.07*(1.-w),ESPUMA,k)
     pupila(reborde.lerp(arco,.49),lat,cara,.065,ca,ca,8)
   a0=hombro;a1=reborde;a2=arco;a3=cola
  var pico=centro+cara*1.73*escala+lat*g*.75*escala
  pluma(pico,pico+cara*1.39*escala+ala*.41,lat*g*.39-ala*.25,lat*.205,der,AGUA,ESPUMA,k)
  fulgor(pico+cara*.22+ala*.036,eh[0],eh[1],.223,ORO,k)
  var q0=centro-cara*2.27*escala+lat*g*.11
  for i in range(1,23):
   var w=i/22.
   var q=centro-cara*(2.27+3.91*w)*escala+lat*(.11*g+w*sin(5.*w+12.*t)*.71)+ala*(.31*w*w-.8*w)
   linea(q0,q,.062*(1.-w*.91)*k,Color(ESPUMA if g==1 else z,k));q0=q
 pluma(centro-cara*2.52*escala,centro+cara*2.08*escala,ala*.42,lat*.52*escala,der,AGUA,ESPUMA,k,16)
# Rolo. La costra de roca se separa en el instante de la caída.
func roca_solar(o,d,x,u,eh):
 var f=s(.045,.428,u);var h=s(.428,.941,u)
 var k=pulso(.018,.19,.674,.978,u)
 if k<.004:return
 var l=eh[0];var y=eh[1]
 var centro=o+(UP*10.7-d*4.4-x*2.7)*(1.-f*f)+UP*(1.48+2.49*h)
 var r=k*(2.54+.42*f)
 var hot=Color("ffe765");var carbon=Color("330f2e")
 if u<.49:
  var v0=1.-s(.42,.494,u)
  for j in 11:
   var n=radial(j*TAU/11.+u*3.72)
   var base=centro+n*r*.88
   var fin=base+(UP*6.51-d*2.73-x*1.55)*(.41+.67*numero(j))*k
   pluma(base,fin,n*.43,n.cross(UP)*.42,hot,LAVA,ORO,k*v0)
  astro(centro,l,y,r,.34*f,k*v0)
  for j in 3:trazo(centro,l,y,r*1.12,u*9.+j*2.094,1.92,.23,LAVA,ORO,k*v0,UP*.45)
 var nor=y.cross(l)
 var n=16 if nivel else 11
 var m=8 if nivel else 5
 for j in m:
  for i in n:
   var a0=i*TAU/n+.42*j+u*2.39+.27*sin(j*12.48+i)
   var t0=(j+.5+.41*sin(i*14.22+j*5.9))*PI/m
   var e=versor(l,y,a0);var dir=(e*sin(t0)+nor*cos(t0)).rotated(l,.55+u*4.71)
   if dir.dot(nor)<-.24 and u<.42:continue
   var lat=versor(y,-l,a0);var alto=dir.cross(lat)
   var fase=numero(31*j+i)
   var pos=centro+dir*(r*(1.02+.12*fase)+h*(2.12+3.76*fase))+UP*h*(1.-h)*13.
   var w=r*(1.-.42*h)*(.18+.132*fase)
   var a=lat*w*maxf(.26,sin(t0));var b=alto*w*.857
   var co=Color(carbon.lerp(LAVA,.25*fase+.32*(1.-h)),k)
   var luz=Color(ORO,k);var fundido=Color(LAVA,k)
   var ant=pos+a;var q0=pos+a*.83
   for p0 in range(1,7):
    var z=versor(a,b,p0*PI/3.)*(1.+.114*sin(23.*p0+i))
    var pt=pos+z;var q=pos+z*.83
    superficie(ant,pt,q,q0,luz,fundido,co,fundido)
    grad(q0,q,pos+dir*.25,co,co,Color(carbon,k))
    ant=pt;q0=q
 if h>0:
  var r0=1.-pow(1.-h,3.)
  for i in 14:
   var e=radial(i*TAU/14.+.31)
   var pt=o+e*(.43+5.66*r0)
   var z=pt+(e*1.81+UP*(2.22+4.15*numero(i)))*k
   pluma(pt,z,-e*.91,e.cross(UP)*.62*k,carbon,LAVA,hot,k)
   if nivel:nube_fuego(pt+UP*.36,l,y,(.51+.57*numero(i))*r0,i+3.*h,s(.1,.82,h),k)
  if h>.006:
   astro(o+UP*(1.47+h),l,y,3.84*k*pow(h,.34),h,k)
   for j in 12:
    var pt=o+radial(j*2.41)*3.39*k+UP*(1.34+h*1.85+sin(j*8.35))
    nube_fuego(pt,l,y,(.86+.51*numero(j+12))*k,j+h*6.,s(.13,.77,h),k)
   foco_fuego(o+UP*(2.+h),l,y,1.48*k,k*(1.-h),u,true)

func nevado(o,d,x,u,eh):
 var f=s(.02,.54,u);var h=s(.579,.92,u);var k=pulso(.026,.28,.769,.981,u)
 if k<.002:return
 var centro=o+UP*(3.43+3.12*f)-d*1.72
 var r=(.19+4.16*f)*(1.-.19*h);var al=UP*cos(.27)+d*sin(.27)
 var op=k*(1.-s(.62,.93,u))
 var azul=Color(CIELO,op);var blanco=Color(BL,op)
 var violeta=Color("9d66ff")
 if op>.002:
  orla(centro,x,al,r*.89,.92*u+.37*h,op,36,HIELO,false)
  rueda(centro,x,al,r,.032,Color(HIELO,op))
  rueda(centro,x,al,r*.587,.016,Color(violeta,op))
  for j in 6:
   var ang=j*TAU/6+.92*u+.37*h
   var e=versor(x,al,ang);var lat=versor(al,-x,ang)
   var q=centro+e*r*(1.+.58*h)
   gema(centro.lerp(q,.3),.70*(q-centro),r*.063,azul,blanco)
   for percent in [.42,.64]:
    var inicio=centro.lerp(q,percent)
    for g in [-1.,1.]:
     var punta=inicio+(e*.217+lat*g*.211)*r
     gema(inicio.lerp(punta,.3),.70*(punta-inicio),r*.035,Color(HIELO,op),blanco)
     if nivel:linea(inicio,punta,.023,blanco)
   fulgor(q,eh[0],eh[1],.33,HIELO,op)
  fulgor(centro,eh[0],eh[1],1.33,HIELO,op)
 for i in (14 if nivel else 8):
  var e=radial(i*2.4)
  var pt=o+e*(1.91+3.04*s(.35,.7,u))
  var t=s(.29+.16*numero(i+47),.66,u)*k
  if t<.005:continue
  var pico=(e*(1.07+h*1.64)+UP*(3.+4.2*numero(i+41)))*t
  gema(pt+pico*.24,pico*.76,.65*t,Color(CIELO,k*.93),Color(HIELO,k))
  fulgor(pt+pico,eh[0],eh[1],.34,HIELO,t)
  if nivel:pluma(pt,pt+pico*.91,e*.31,e.cross(UP)*.134*t,violeta,HIELO,BL,t)
 for g in [-1.,1.]:
  var a=Vector3.ZERO;var b=a
  for i in 49:
   var v0=i/48.;var dir=radial(v0*TAU*1.2+g*PI*.5+u*3.6)
   var q=o+dir*(r+1.18)+UP*(.23+v0*(6.+1.8*sin(u*8.+v0*6.)))
   var p1=q+UP*(.47+.63*(1.+sin(v0*46.)))
   var alpha=sin(v0*PI)*k
   if i:
    superficie(a,b,p1,q,Color(ESPUMA,.63*alpha),Color(violeta,0.),Color(CIELO,.02),Color(HIELO,.63*alpha))
    raya(a,q,UP,.026,Color(BL,alpha))
   a=q;b=p1

func loto(o,d,x,u,eh):
 var k=pulso(.019,.254,.757,.991,u)
 if k<.003:return
 var centro=o+UP*(.26+1.66*s(.032,.536,u)+.86*s(.524,.89,u))
 for j in 3:
  var n=[13,10,7][j] if nivel else [9,7,5][j]
  for i in n:
   var a=i*TAU/n+j*2.1+(.91 if j!=1 else -.58)*u
   var e=versor(d,x,a);var lat=e.cross(UP)
   var f=s(.142+j*.094+.065*numero(i+12*j),.57+.072*j,u)
   var abertura=(1.69-.42*j)*f+.05*sin(8.*u+i)
   var longitud=(5.54-.52*j)*k
   var base=centro+UP*(j*.28)+e*(.4+.295*f)
   var tip=base+(UP*cos(abertura)+e*sin(abertura))*longitud+UP*.35
   var dob=(e*(.92-f*1.16)-UP*.93*f)*longitud/4.5
   pluma(base,tip,dob,lat*1.43*k,[SELVA,RUBI,PETALO][j],[CAL,PETALO,ORO][j],BL,k,13 if nivel else 7)
   fulgor(tip,eh[0],eh[1],.28,ORO,k)
 for i in 15:
  var e=radial(i*TAU/15+u*2.6)
  var fin=centro+UP*(4.36+.71*sin(i*2.1+u*6.))*k+e*1.14
  filo(centro,fin,-e*.36,e*.042,SELVA,BL,k,8)
  gema(fin,UP*.27,.116,Color(ORO,k),Color(BL,k))
  fulgor(fin,eh[0],eh[1],.29,ORO,k)
 for i in (68 if nivel else 24):
  var v0=fposmod(numero(i+17)+u*1.13,1.);var e=radial(i*2.44+u*4.)
  var q=o+UP*(.41+8.25*v0)*k+e*(1.4+4.9*sqrt(v0))
  var lat=e.cross(UP);var m=sin(v0*PI)*k
  pluma(q,q+lat*.69+UP*.37,e*.146,(UP*.19+e*.086)*m,SELVA if i%3 else PETALO,CAL if i%3 else ORO,BL,m,5)

func fenix(o,d,x,u,eh):
 var k=pulso(.056,.312,.753,.962,u);var f=s(.056,.557,u);var t=s(.48,.963,u);var z=.45+.56*k
 if k<.002:return
 var centro=o+UP*(2.14+3.97*f+1.69*t)+d*(t*4.68-1.)
 var ala=1.16*sin(10.12*u-.36)
 var cabeza=centro+(d*1.77+UP*1.29)*z
 for g in [-1.,1.]:
  var e=x*g;var hombro=centro+e*.55*z
  var codo=hombro+e*2.09*z+UP*z*(1.34+ala*.69)-d*.35
  var punta=codo+e*3.76*z+UP*z*(1.34+ala*1.95)-d*1.16
  for j in 3:
   var num=[12,9,7][j] if nivel else [8,6,4][j]
   for i in range(num-1,-1,-1):
    var v0=i/float(num-1);var a0=pow(v0,1.3)
    var p0=hombro.lerp(codo,v0*.86)+UP*(.57-.32*j)*v0*z
    var fin=codo.lerp(punta,a0)+UP*(.21*j-2.17*(1.-a0)+.86*sin(v0*4.31+u*7.8))*z
    fin+=e*z*((1-j*.24)*1.75*v0-.71*(1.-v0))-d*(.4+.67*v0)
    fin=fin.lerp(p0,j*.203)
    var doblez=UP*z*(.42+.64*v0)+e*.06
    var ancho=(UP*(.37+.51*v0)-e*(.57-.45*v0))*(.66-.11*j)*z
    pluma(p0,fin,doblez,ancho,[Color("b20a51"),RUBI,ORO][j],[RUBI,ORO,BL][j],BL,k,11 if nivel else 6)
    if not j:fulgor(fin,eh[0],eh[1],.237,ASC,k)
  pluma(centro,codo,UP*.7,UP*.57*z,ASC,ORO,BL,k)
  pluma(cabeza,cabeza+(e*.42+UP*1.02-d*1.26)*z,UP*.22,e*.174,ORO,ASC,RUBI,k)
  fulgor(cabeza+e*.267*z,eh[0],eh[1],.22,BL,k)
  for j in 2:
   var ant=centro;var lat0=e*.24
   for m in range(1,27):
    var w=m/26.;var fase=u*7.-w*6.+j*1.38
    var pt=centro+(e*(1.28+j*1.09+sin(fase)*1.13)-d*5.78-UP*(4.51+cos(fase)*1.72))*w*z
    var lat=(e*.57+UP*.33)*sin(PI*w)
    superficie(ant+lat0,pt+lat,pt-lat,ant-lat0,Color(ASC,k),Color(RUBI,k),Color(ORO,k),Color(BL,k))
    ant=pt;lat0=lat
 pluma(centro-d*1.83*z,cabeza,UP*.16,x*.765*z,RUBI,ASC,ORO,k)
 pluma(centro-d*.49,cabeza,d*.39,UP*.56*z,ASC,ORO,BL,k)
 gema(cabeza,d*.72*z,.32*z,Color(ASC,k),Color(BL,k))
 fulgor(centro,eh[0],eh[1],1.05,ORO,k)

func leviatan(o,d,x,u,eh):
 var k=pulso(.035,.302,.779,.985,u);var f=s(.035,.529,u);var h=s(.47,.885,u)
 if k<.003:return
 var op=Color(NOCHE,k);var orilla=Color(ESPUMA,k);var marino=Color(MAR,k)
 for i in 8:
  var a0=i*TAU/8+u*.92;var raiz=o+radial(a0)*2.1
  var ant=raiz;var lado=Vector3.ZERO;var lomo=Vector3.ZERO
  var count=24 if nivel else 14
  for m in count+1:
   var v0=m/float(count);var theta=a0-.85*v0+.22*sin(5.*u+3.89*v0+i)
   var e=radial(theta);var lat=e.cross(UP)
   var ang=v0*(2.04+.271*cos(i*3.+u*4.)+1.36*h)
   var z=sin(ang)*(.911+.28*numero(14+i))
   var q=raiz+e*(sin(v0*PI*1.55)*2.37+v0*1.84+h*v0*2.27)+UP*f*(z*6.1+2.35*h*v0+v0*2.)*k+lat*2.11*v0*v0
   var w=(.077+.693*pow(1.-v0,1.14))*k*f
   var a=lat*w;var b=(q-ant).normalized().cross(lat)*w if m else e*w
   if m:
    for g in [-1.,1.]:
     superficie(ant+lado*g,q+a*g,q+b,ant+lomo,marino,orilla,op,op)
     superficie(ant+lado*g,q+a*g,q-b,ant-lomo,orilla,marino,Color(AGUA,k),marino)
     raya(ant+lado*g,q+a*g,e,.022,orilla)
    if nivel and m%2==1:
     rueda(q-b,lat,(q-ant).normalized(),w*.39,w*.103,orilla,0.,TAU,10)
    if m==count:fulgor(q,eh[0],eh[1],.35,ESPUMA,k)
   lado=a;lomo=b;ant=q
  if i%2 and nivel:relampago(raiz,ant,ESPUMA,BL,u*6.+i,.63*k,.043)
 var q0=o+UP*(8.14-3.73*h)
 var lat=eh[0]
 var punta=Color(ORO,k)
 linea(q0-UP*6.7,q0,.16,punta)
 raya(q0-UP*6.7,q0,lat,.057,Color(BL,k))
 for g in [-1.,0.,1.]:
  var pt=q0+lat*g*1.49
  filo(q0-UP*1.21,pt,-UP*.54+lat*g*.57,lat*.174,ASC,ORO,k,9)
  var alto=UP*(2.56-abs(g))
  gema(pt,alto,.31,punta,Color(BL,k));fulgor(pt+alto,eh[0],eh[1],.47,ORO,k)
 rueda(q0,lat,UP,2.27,.033,punta)
 orla(q0,lat,UP,2.03,u*3.,k,24,ORO,false)

func soles_gemelos(o,d,x,u,eh):
 var k=pulso(.061,.312,.464,.674,u)
 if k>.003:
  for g in [-1.,1.]:
   var sat=o+versor(x,d,u*2.27-.63)*g*5.81+UP*5.26
   sol(sat,eh[0],eh[1],k*1.94,u*g*5.,k,nivel==2)
   filo(sat,o+UP*8.41,UP*2.46,eh[0]*.073,FR,ORO,k,15)
 var g0=s(.463,.81,u)
 var op=pulso(.463,.54,.748,.995,u)
 if op>.002:
  for j in 9:
   var e=versor(x,d,j*TAU/9+g0*.83)
   var a=o+e*1.67+UP*.316
   var b=o+e*8.91*g0+UP*(1.96+4.16*numero(j+8))*g0
   pluma(a,b,e.cross(UP)*1.55-UP*1.16,e.cross(UP)*.57*op,RUBI,ASC,BL,op)
   fulgor(b,eh[0],eh[1],.51,ORO,op)

func liberar(id,o,b,u):
 var d=b-o;d.y=0.;d=d.normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d);var foco=b if id>=3 else o
 semilla=id*.87
 var r=5.9*(.3+.7*(1.-pow(1.-u,8.)))
 var k=pulso(.0,.16,.65,.939,u)*.83
 if k>.002:
  orla(foco,x,d,r,u*1.4,k,36,Color(BORDE[id]),id==6)
  rueda(foco,x,d,r+.19,.03,Color(Color(LUZ[id]),k))
 super.liberar(id,o,b,u)
 match id:
  0:manta(foco,d,x,u,eh)
  1:roca_solar(foco,d,x,u,eh)
  2:nevado(foco,d,x,u,eh)
  3:soles_gemelos(foco,d,x,u,eh)
  4:loto(foco,d,x,u,eh)
  5:fenix(foco,d,x,u,eh)
  6:leviatan(foco,d,x,u,eh)
