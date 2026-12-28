extends "res://Espectro.gd"
# Geometría 3D transitoria. El instante u=0 de la liberación es el evento de daño.
func grad(a,b,d,f,g,h):
 v.append(a);v.append(b);v.append(d);c.append(f);c.append(g);c.append(h)
func estrella(p0,r,col):
 if r<.002:return
 for eje in [Vector3.RIGHT,Vector3.BACK]:
  for sen in [-1.,1.]:
   var k=UP*sen*r
   tri(p0+k,p0+eje*r*.17,p0-eje*r*.17,col)
   tri(p0+eje*sen*r*.67,p0+UP*r*.13,p0-UP*r*.13,col)
func lumbre(a,b,g,col):
 # Halo translúcido y filamento interior.
 linea(a,b,g*2.9,Color(col,col.a*.137))
 linea(a,b,g,Color(col,col.a*.87))
 linea(a,b,g*.29,Color(col.lerp(Color.WHITE,.8),col.a))
func cinta(a,b,va,vb,col,tinte):
 var interior=Color(col,col.a*.04)
 grad(a,b,b+vb,col,col,interior);grad(a,b+vb,a+va,col,interior,interior)
 grad(a,b,b+vb*.133,tinte,tinte,col);grad(a,b+vb*.133,a+va*.133,tinte,col,col)
func flor(q,r,rotacion,n,color):
 var p0=q+UP*.036
 for j in n:
  var dir=radial(rotacion+j*TAU/n)
  var v0=dir.cross(UP)
  var punta=p0+dir*r;var raiz=p0+dir*r*.52
  var ancho=v0*r*.117
  var c0=Color(color,color.a*.23)
  grad(punta,raiz+ancho,raiz,color,c0,c0)
  grad(punta,raiz-ancho,raiz,color,c0,c0)
  linea(raiz+ancho,punta,.011,color);linea(raiz-ancho,punta,.011,color)
func halo(q,r,ancho,color):
 for k in 40:
  var d0=radial(k*TAU/40);var d1=radial((k+1)*TAU/40)
  cinta(q+d0*r,q+d1*r,-d0*ancho,-d1*ancho,color,Color(Color.WHITE,color.a))
func gema(q,eje,radio,c1,c2):
 var dir=eje.normalized()
 var b=dir.cross(Vector3.FORWARD if absf(dir.z)<.9 else Vector3.RIGHT).normalized()
 var a=dir.cross(b)
 for k in 5:
  var f=k*TAU/5
  var r=q+(b*cos(f)+a*sin(f))*radio
  var s=q+(b*cos(f+TAU/5)+a*sin(f+TAU/5))*radio
  var pico=q+eje
  var raiz=q-eje*.43
  grad(r,s,pico,c1,c2 if k%2 else c1,c2)
  grad(s,r,raiz,c2,c1,c1)
  if k%2:linea(r,pico,.009,c2)
func resplandor(pt,radio,tinte,k):
 if k<.004:return
 for a0 in [Vector3.RIGHT,Vector3.BACK,UP]:
  var a1=Vector3.RIGHT if a0==UP else (UP if a0==Vector3.BACK else Vector3.BACK)
  var x=pt+a0*radio
  for h in range(1,13):
   var an=TAU*h/12.
   var y=pt+(a0*cos(an)+a1*sin(an))*radio
   grad(pt,x,y,Color(tinte,k),Color(tinte,0.),Color(tinte,0.));x=y
func brizna(p0,eje,ancho,doblez,tinta,borde,opacidad):
 var iz=p0;var der=p0;var m=p0
 var velo=Color(tinta,.03*opacidad)
 for j in range(1,8):
  var f=j/7.;var curva=sin(f*PI)
  var centro=p0+eje*f+doblez*curva
  var x=centro+ancho*curva
  var y=centro-ancho*curva
  var a=Color(tinta.lerp(borde,f*.86),opacidad*.95)
  grad(iz,x,m,velo,velo,a);grad(centro,m,x,a,a,velo)
  grad(der,y,m,velo,velo,a);grad(centro,m,y,a,a,velo)
  if j<6:linea(m,centro,.014*opacidad,Color(borde,.79*opacidad))
  iz=x;der=y;m=centro
# Prisma. Los efectos viven en coordenadas del mundo. Los ejes acompañan el lanzamiento.
var vista=Vector3.ZERO
const TINTA=["0079ec","ff471c","5c85f4","8623ea","00ab73","fb3169","186aa8"]
const RIBETE=["50ffed","ffbe29","9cfaff","ff6ac7","cbff48","ffde62","ff922e"]
const SOMBRA=["05218a","3c1232","102678","170938","053d42","761950","082550"]
func s(a,b,t):return smoothstep(a,b,t)
func pulso(a,b,c0,d,t):return s(a,b,t)*(1.-s(c0,d,t))
func superficie(a,b,x,y,c1,c2,c3,c4):
 grad(a,b,x,c1,c2,c3);grad(x,y,a,c3,c4,c1)
func pupila(pt,n1,n2,r,c1,c2,pasos=24):
 var z=pt+n1*r
 for k in range(1,pasos+1):
  var a=k*TAU/pasos
  var q=pt+(n1*cos(a)+n2*sin(a))*r
  grad(pt,z,q,c1,c2,c2);z=q
func aro3(pt,x,y,radio,g,tinta,desde=0.,largo=TAU):
 var antes0=x*cos(desde)+y*sin(desde)
 for k in range(1,49):
  var t=desde+largo*k/48.
  var e=x*cos(t)+y*sin(t)
  quad(pt+antes0*radio,pt+e*radio,pt+e*(radio+g),pt+antes0*(radio+g),tinta)
  antes0=e
func filo(p0,p1,curva,ancho,base,punta,op,partes=10):
 var a=p0;var b=p0;var m=p0;var c0=Color(base,0.)
 for h in range(1,partes+1):
  var f=h/float(partes);var w=sin(f*PI)
  var q=p0.lerp(p1,f)+curva*w
  var l=q+ancho*w;var r=q-ancho*w
  var c1=Color(base.lerp(punta,f*f),op)
  var rev=Color(base.darkened(.35),.44*op)
  superficie(a,l,q,m,rev,rev,c1,c0);superficie(m,q,r,b,c0,c1,Color(punta,.83*op),rev)
  if h>1:linea(a,l,.011*op,Color(punta,.88*op))
  a=l;b=r;m=q;c0=c1
func rastro(q,d,x,k,a,b):
 var h=x*k
 grad(q-h,q+h,q-d,a,a,Color(b,0.))
func antes(id,o,dir,u):
 var d=Vector3(dir.x,0,dir.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var r=s(.0,.41,u);var flash=s(.74,.98,u)
 var a=Color(TINTA[id]);var b=Color(RIBETE[id]);var br=Color("fffeea",r)
 var t=TAU*u
 var pt=o+d*(.54+.36*u)+x*(.46*sin(PI*u))+UP*(1.01+.34*sin(PI*u))
 if id==3:pt+=x*.34-UP*.16
 var radio=(.25+.148*sin(PI*u))*(1.-flash*.69)
 resplandor(pt,radio*1.66,a,r*.27)
 for j in 26:
  var h=fposmod(j*.618+u*.92,1.)
  var e=radial(j*2.4+u*1.46)
  var p0=pt+e*(2.2-2.14*h)+UP*(1.-h)*sin(4.39*j)*1.14
  var fac=r*sin(h*PI)
  rastro(p0,(pt-p0)*.27,e.cross(UP),.022*fac,Color(b,fac),a)
  if j%3==0:estrella(p0,.06*fac,br)
 # Emblemas previos al lanzamiento.
 match id:
  0:
   for j in 2:
    var prev=pt
    for k in 23:
     var f=k/22.;var e=radial(t*1.4+PI*j-3.*f)
     var q=pt+e*(radio+f*.84)+UP*(.87-f*1.98)
     if k:cinta(prev,q,UP*.24*sin(f*PI),UP*.24*sin(f*PI),Color(a,.88*r),br)
     prev=q
  1:
   var cometa=o+d*.9+UP*(2.+3.1*sin(PI*u))
   for j in 6:
    var q=cometa+radial(j*1.047+t)*radio
    gema(q,UP*.51,.19*r,Color("6c1839",r),Color(b,r))
    rastro(q,-UP*1.1,x,.148*r,Color(b,r),a)
   resplandor(cometa,.95,a,.39*r)
  2:
   for j in 8:
    var e=radial(j*.7854+u*2.6)
    var cobertura=1.-.93*s(.64,.91,e.dot(vista))
    gema(o+e*(1.56-u*.68)+UP*(.21+.82*u),UP*(.67+.21*sin(j+t)),.12*r,Color(a,r*cobertura),Color(br,r*cobertura))
  3:
   for j in 2:aro3(pt,x,UP,radio*(1.15+.29*j),.021,Color(b,r),t*(1-2*j),5.2)
   pupila(pt,x,UP,radio,Color("090526",.77*r),Color("923bcc",.8*r))
  4:
   for j in 7:
    var e=radial(j*TAU/7-u*3.2)
    filo(o+e*.26,o+e*1.73+UP*(.52+r*.93),-e*.65,e.cross(UP)*.17,a,b,r*(1.-.82*s(.74,.93,e.dot(vista))))
  5:
   for side in [-1.,1.]:
    for j in 6:
     filo(o+UP*.94-d*.2,o+x*side*(.68+.18*j)+UP*(2.42-.247*j+.39*sin(t)),UP*.28,UP*.086,a,b,r)
  6:
   for j in 8:
    var e=radial(t+j*PI*.25)
    var q=o+e*(.7+u*.59)+UP*(.55+.5*sin(j+t))
    aro3(q,e.cross(UP),UP,.16,.04,Color(b,r))
 if id!=3:estrella(pt,.142*r,br)
 if flash:
  resplandor(pt,.42+flash*.94,b,flash*.44)
  estrella(pt,.31*flash,br)
  for lado in [-1,1]:rastro(pt,x*lado*1.78,UP,.052*flash,br,b)
func liberar(id,o,b,u):
 var d=Vector3(b.x-o.x,0,b.z-o.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var foco=b if id>=3 else o
 var col=Color(TINTA[id]);var br=Color(RIBETE[id]);var op=1.-s(.69,.999,u)
 var luz=Color(br.lerp(Color.WHITE,.89),op)
 var radio=[4.1,4.4,3.64,3.28,2.91,3.41,3.2][id]
 var ola=1.-pow(1.-u,5.)
 var k=op*s(.0,.18,u)
 if id>=3 and u<.33:
  var orig=o+UP*1.18+d*.45
  for lado in [-1,1]:
   var dst=b+UP*.84
   filo(orig,dst,x*lado*(.27+.24*sin(24.*u))+UP*.43,UP*.097,col,br,1.-s(.04,.29,u))
 # Recursos de cada familia al llegar a su máxima amplitud.
 huella(id,foco,d,x,u,radio,col,br,k)
 # Impacto en el suelo y polvo viajero. Evitar la repetición de un círculo uniforme.
 var base=foco+UP*.018
 pupila(base,Vector3.RIGHT,Vector3.BACK,radio*ola*1.34,Color(col,.22*op),Color(col,0.),36)
 if u<.45:
  var f=1.-s(.095,.45,u)
  for j in 4:
   var p0=base+UP*.032
   var w=.28*(1.-u*1.5);var dis=radio*(.23+ola*1.18)
   for h in 13:
    var t=j*PI*.5+h*.104+u*(.7 if id%2 else -1.13)
    var v1=radial(t);var v2=radial(t+.104)
    cinta(p0+v1*dis,p0+v2*dis,-v1*w,-v2*w,Color(br,f*.82),Color(luz,f))
  resplandor(foco+UP*.81,1.53,col,.44*f)
 match id:
  0:marea(o,d,x,u,k)
  1:volcan(o,d,x,u,k)
  2:glaciar(o,d,x,u,k)
  3:eclipse(b,d,x,u,k)
  4:arboleda(b,d,x,u,k)
  5:ave(b,d,x,u,k)
  6:abismo(o,b,d,x,u,k)
 # Partículas exteriores con tiempo de vida propio y colas orientadas por velocidad.
 for j in 83:
  var n=fposmod(.618034*j,1.)
  var h=clampf((u-.37*n)/(.58+.24*n),0.,1.)
  if h<=0. or h>=1.:continue
  var e=radial(j*2.397+.16*h)
  var alto=.77+2.93*absf(cos(j*1.77))
  var pt=foco+e*(.27+radio*(.45+n)*h)+UP*(.19+4.*alto*h*(1.-h))
  var tang=e*(.45+n)*radio+UP*(4.-8.*h)*alto
  var fac=sin(h*PI)*op
  rastro(pt,tang*(.025+.048*n),e.cross(UP),.028*fac,Color(luz,fac),col)
  if j%4==0:estrella(pt,.116*fac,luz)
  elif j%2==1:joya(pt,.049*fac,.069*fac,Color(br,fac))
# Dos peces de corriente. Cada sección sigue a la anterior y la cola bate de lado a lado.
func rio(o,t,lado,u):
 var giro=t*5.42+lado*PI
 var rad=1.38+1.27*s(.0,.25,u)+.23*sin(t*12.5)
 return o+radial(giro)*rad+UP*(1.36+.82*sin(t*8.2+lado*2.1)+.52*sin(u*PI))
func marea(o,d,x,u,k):
 var azul=Color("062d8e",k);var turquesa=Color("05a7ef",k);var marfil=Color("a3fff6",k)
 for j in 2:
  var a=u*1.38+.25
  var prev=[];var q0=Vector3.ZERO
  for i in 24:
   var t=i/23.;var t0=a-.219*t
   var q=rio(o,t0,j,u)
   var dir=(rio(o,t0+.006,j,u)-q).normalized()
   var lat=dir.cross(UP).normalized();var ver=lat.cross(dir)
   q+=lat*(sin(13.*t-27.*u)*.27*t*t)
   var r=(.066+.39*pow(sin(PI*pow(t,.61)),.78))*k
   var pts=[]
   for h in 10:
    var cos0=cos(TAU*h/10.);var sin0=sin(TAU*h/10.)
    pts.append(q+r*(ver*cos0+lat*.71*sin0))
   if i:
    for h in 10:
     var v0=(h+1)%10
     var c0=azul if h in [0,9] else (turquesa if h in [1,8,2,7] else marfil)
     if i in [7,12,16] and h in [1,8,2,7]:c0=Color("ffd27b",k)
     if h in [2,7] and i in [4,5,9,14,17]:c0=azul
     superficie(prev[h],pts[h],pts[v0],prev[v0],c0,c0,c0.lerp(marfil,.33),c0)
    if i>3:linea(prev[0],pts[0],.018*k,marfil)
   for side in [-1.,1.]:
    if i==3:
     var e=q+lat*side*r*.71+ver*.12
     joya(e,.113*k,.123*k,Color("060f48",k));estrella(e+lat*side*.089,.067*k,marfil)
    if i in [8,16,23]:
     var fin=q-dir*(.48+.25*t)+((lat*side if i!=23 else ver*side)*.63+ver*.13)*k
     filo(q,fin,lat*side*.26*k,ver*.18*k if i!=23 else lat*.23*k,turquesa,marfil,k)
   prev=pts;q0=q
  var p0=q0
  for h in 27:
   var t=(h+1)/27.;var q=rio(o,a-.219-.37*t,j,u)
   var g=(UP*.62+radial(t*3.))*(1.-t)*k
   cinta(p0,q,g,g,Color(turquesa,.59*k),marfil)
   p0=q
 for j in 5:
  var prev=o
  for h in 25:
   var f=h/24.;var ang=TAU*j/5+u*7.-f*2.39
   var e=radial(ang)
   var q=o+e*(2.76+.6*sin(PI*f)) + UP*(.04+k*pow(f,2)*(.95+.39*sin(f*16.+u*19.+j)))
   if h:
    var w=(-UP+e*.26)*k*(.31+.43*f)
    cinta(prev,q,w,w,Color("178cff",.9*k),marfil)
    if h%4==0:joya(q+UP*.096,.044*k,.104*k,marfil)
   prev=q
func volcan(o,d,x,u,k):
 var roja=Color("ff310d",k);var oro=Color("ffe15d",k);var roca=Color("331330",k)
 for j in 11:
  var e=radial(j*TAU/11.);var q=o+e*.45
  var f=clampf((u-.011*(j%6))*1.32,0.,1.)
  var a=sin(f*PI);var asc=s(.0,.25,f)
  for h in 5:
   var r=o+radial(j*TAU/11.+.093*sin(h*27.+j))*(.61+.726*h*asc)
   lumbre(q,r,.046*k,roja);q=r
  var al=(1.05+1.85*absf(sin(j*18.26)))*pow(a,.67)
  if al<.05:continue
  var vx=e.cross(UP)
  var eje=e*.47+UP*al
  # Roca partida con cara en sombra y juntas incandescentes.
  for h in 5:
   var ang=TAU*h/5.
   var m=(vx*cos(ang)+e*sin(ang))*.49*k
   var m2=(vx*cos(ang+TAU/5.)+e*sin(ang+TAU/5.))*.49*k
   superficie(q+m,q+m2,q+m2*.72+eje*.83,q+m*.72+eje,roca,roca,roja if h%2 else roca,Color("91232d",k))
   grad(q+m*.72+eje,q+m2*.72+eje*.83,q+eje*1.04,roja,oro,roca)
   if h%2:linea(q+m,q+m*.72+eje,.022*k,oro)
  for side in [-1,1]:
   var b0=q+vx*side*.33
   var b1=b0+e*.95+UP*(al*1.4+.17*sin(24.*u+j))
   filo(b0,b1,-e*.51+vx*.23*sin(20.*u+j),vx*.4*k,roja,oro,k)
   resplandor(b1-UP*.59,.7,roja,.21*k)
 for j in 27:
  var f=clampf((u-.08*(j%4))/.68,0.,1.)
  if f<=0. or f>=1.:continue
  var e=radial(j*2.4)
  var z=(1.26+3.05*absf(sin(5.93*j)))*4.*f*(1.-f)
  var q=o+e*(.84+4.11*f)+UP*z
  var vel=e*.38+UP*(1.-2.*f)*1.45
  var l=.06+.128*absf(sin(j*18.31))
  rastro(q,vel,e.cross(UP),l,oro,roja)
  gema(q,(e+UP*sin(18.*u))*l,l*.92,roca,roja)
  if j%3==0:estrella(q+UP*.18,.12*k,oro)
func glaciar(o,d,x,u,k):
 var claro=Color("edffff",k);var medio=Color("72dfff",k)
 var alto=Color("3f54c8",k)
 var centro=o+UP*(1.47+1.33*s(.0,.3,u))
 for j in 12:
  var e=radial(j*PI/6.);var lat=e.cross(UP)
  var f=pulso(.011*j,.17+.012*j,.61+j*.012,.94+.004*j,u)
  var q=o+e*1.35
  var eje=UP*(2.99 if j%2==0 else 1.47)*f+e*f*(1.39 if j%2 else .68)
  var r=.46*f
  var p0=q+eje*.53
  for i in 6:
   var a=TAU*i/6+u
   var punto=p0+(e*cos(a)+lat*sin(a))*r
   var punto2=p0+(e*cos(a+PI/3.)+lat*sin(a+PI/3.))*r
   grad(q,punto,punto2,alto,medio if i%2 else alto,Color("88d9ff",.35*k))
   grad(punto,punto2,q+eje,medio,alto if i%2 else medio,claro)
   if i%2==0:linea(punto,q+eje,.016*f,claro)
  if j%2==0:
   for t in [-1,1]:
    var w=centro+e*.35
    filo(q,w,(e*1.33+UP*.63)*f,t*lat*.14*f,medio,claro,.58*k)
  for v0 in 3:
   var a=TAU*j/12.+v0*.171
   var g=fposmod(.12*j+.37*v0+u*.91,1.)
   var pp=o+radial(a+u*.74)*(1.06+.53*v0)+UP*(4.68*(1.-g))
   estrella(pp,.089*k,claro)
 for j in 6:
  var t=j*PI/3.+u*1.45
  var e=x*cos(t)+UP*sin(t);var per=x*sin(t)-UP*cos(t)
  var z0=centro+UP*.64
  lumbre(z0,z0+e*1.21*k,.036*k,medio)
  for g in [-1.,1.]:
   lumbre(z0+e*.43*k,z0+(e*.74+per*g*.29)*k,.019*k,claro)
   filo(z0+e*.29*k,z0+e*1.4*k,per*g*.19*k,per*.056*k,alto,claro,k)
  estrella(z0+e*1.34*k,.125*k,claro)
func eclipse(o,d,x,u,k):
 var cen=o+UP*(1.6+.72*sin(PI*u))
 var op=1.-s(.77,.94,u)
 var borde=Color("ff85e2",op);var tinte=Color("852cfd",op)
 # Horizonte de sucesos. Dos inclinaciones de los anillos, rayos de luz y un hueco oscuro.
 var a=x.rotated(UP,.55*sin(PI*u))
 var normal=a.cross(UP)
 var r=(1.01+.53*sin(u*PI)+.32*sin(8.*u))*k
 var punto=cen+normal*.06
 pupila(punto,a,UP,r,Color("08051c",k),Color("310867",k),56)
 aro3(cen,a,UP,r,.07*k,borde)
 aro3(cen,a,UP,r+.11*k,.013*k,Color.WHITE*op)
 for i in 3:
  var inj=.38+i*.73
  var e=UP*cos(inj)+a*sin(inj)
  var f=UP*sin(inj)-a*cos(inj)
  var x0=cen
  for j in 47:
   var t=j/46.;var ang=u*11.+t*4.61+2.09*i
   var p0=cen+(f*cos(ang)+(.24*e+normal*.87)*sin(ang))*r*(1.77+i*.17)
   var tr=e*.21*k*sin(t*PI)
   if j:cinta(x0,p0,tr,tr,Color(tinte,.85*op),borde)
   if j%7==0:estrella(p0,.094*k,Color("ffc8fd",op))
   x0=p0
 for j in 18:
  var e=radial(j*2.4+u*3.6)
  var f=fposmod(j*.618+1.7*u,1.)
  var pt=cen+e*(1.+2.4*(1.-f))+UP*sin(4.*j+3.*u)*1.27
  gema(pt,UP*.16*k,.093*k,Color("241460",k),borde)
  if j%4==0 and u<.76:
   var l=j*.273+u
   var z0=cen+(a*cos(l)+UP*sin(l))*r
   var fin=o+radial(j*2.4)*2.82
   var prev=z0
   for h in range(1,9):
    var t=h*.125
    var q=z0.lerp(fin,t)+radial(h*44.+floor(u*27.)+j)*.26*sin(t*PI)
    lumbre(prev,q,.023*k,tinte);prev=q
 for lado in [-1.,1.]:
  var p0=cen
  for j in range(1,21):
   var h=j/20.;var ang=PI*h
   var q=cen+a*(h-.5)*r*1.75+UP*lado*sin(ang)*.34*r
   if j>1:lumbre(p0,q,.013*k,borde)
   p0=q
 pupila(cen,a,UP,.23*r,Color("fffceb",k),Color("ed50ff",k))
 estrella(cen,.45*k,Color("fffaf9",k))
 var boom=pulso(.72,.81,.825,.99,u)
 if boom>0:
  for sg in [-1,1]:rastro(cen,sg*(a+UP*.23)*4.63,UP,.16*boom,Color("fff3fd",boom),tinte)
  resplandor(cen,1.83,Color("ee82ff"),.79*boom)
func arboleda(o,d,x,u,k):
 var l=Color("c7ff58",k);var v0=Color("00b373",k);var z=Color("113346",k)
 var centro=o+UP*(.39+1.76*s(.0,.32,u))
 for h in 9:
  var a=h*TAU/9.;var lado=radial(a)
  var previo=o+lado*3.04
  for j in range(1,18):
   var f=j/17.
   var e=radial(a+1.29*f+.17*sin(11.*u+f*4.))
   var pos=o+e*(2.82-f*1.77)+UP*k*(f*2.46+.63*sin(f*TAU))
   var radio=.11*(1.-f*.84)*k
   linea(previo,pos,radio,z);linea(previo+e*.078,pos+e*.078,radio*.48,v0)
   if j%4==2:
    var m=pos+e*.65+UP*.91
    filo(pos,m,-e*.23,e.cross(UP)*.21*k,v0,l,k,6)
   previo=pos
 # Capullo que se abre en tres tiempos, cada pétalo tiene pliegue y nervadura.
 for j in 3:
  var t=s(.07+j*.08,.38+j*.066,u)
  for h in 9:
   var a=TAU*h/9.+j*.34+u*(.47+j*.35)
   var e=radial(a)
   var ancho=e.cross(UP)
   var raiz=centro+e*.19
   var q=raiz+(e*(.27+(2.55-.5*j)*t)+UP*(1.76-(2.18-.59*j)*t+.11*sin(15.*u+h)))*k
   var ca=Color("04826e" if j==0 else "85c631" if j==1 else "ff6539")
   filo(raiz,q,(UP*.54-e*.54)*k,ancho*(.59-j*.092)*k,ca,Color("fffee0"),k)
   estrella(q,.079*k,l)
 for j in 28:
  var t=clampf((u-j%4*.057)/.71,0.,1.)
  var e=radial(j*2.4+u)
  var q=o+e*(.56+t*3.21)+UP*(.13+4.43*(1.-t*t))
  var w=sin(t*PI)*k
  if w>.02:
   rastro(q,(e*.54-UP*.97)*w,e.cross(UP),.046*w,l,v0)
   gema(q,(e*.21-UP*.56)*w,.085*w,v0,l)
 resplandor(centro+UP*.46,1.32,l,.47*k)
func ave(o,d,x,u,k):
 var rosa=Color("ef2769");var oro=Color("ffbb43");var blanco=Color("fff6cf",k)
 var cen=o+UP*(1.02+1.12*sin(PI*u)+.23*sin(11.1*u))
 var despliegue=s(0.,.29,u)
 var lat=x.rotated(UP,-.3+u*.49)
 var frente=lat.cross(UP)
 var ax=frente*.35+UP*.91
 var ojo=cen+ax*.69
 gema(cen,ax*.85,.29*k,Color(rosa,k),blanco)
 gema(ojo,frente*.34,.129*k,blanco,Color(oro,k))
 for g in [-1.,1.]:
  var s0=g*lat
  var codo=cen+s0*(.76+despliegue*.3)+UP*(.44+cos(14.*u)*.39)
  var muneca=codo+s0*(.34+1.0*despliegue)+UP*(.42+.88*cos(14.*u-.49))
  filo(cen,codo,UP*.21,UP*.23*k,rosa,blanco,k)
  filo(codo,muneca,UP*.27,UP*.18*k,oro,blanco,k)
  for j in 17:
   var t=j/16.
   var raiz=cen.lerp(codo,2.*t) if t<.5 else codo.lerp(muneca,t*2.-1.)
   var ala=raiz+s0*(.136+1.38*t)+UP*(-1.21+(1.56+.37*sin(u*15.-t*5.))*t*t)+frente*(.13-.39*t)
   var c1=rosa if j%3 else oro
   filo(raiz,ala,UP*.37-s0*.14,UP*.17*k,c1,blanco,k,8)
   if j%3==1:estrella(ala,.104*k,blanco)
  for j in 4:
   var q=cen+s0*(.39+j*.47)*k-UP*(.79+j*.26)+frente*.29
   filo(cen,q,lat*g*.42+frente*.42,lat*.185*k,rosa,oro,k)
   estrella(q,.09*k,blanco)
  var punto=cen
  for j in 33:
   var t=j/32.
   var ang=t*3.91-7.4*u
   var que=cen+lat*g*(3.31*cos(ang))+UP*(1.91*sin(ang)) +frente*sin(ang*2.)*.67
   if j:
    var ancho=(lat*g*cos(ang)+UP*sin(ang))*.19*k*t
    cinta(punto,que,ancho,ancho,Color(rosa,k*t),Color(oro,k*t))
   punto=que
  estrella(punto,.41*k,blanco);resplandor(punto,.64,oro,.52*k)
func abismo(o,b,d,x,u,k):
 var cen=b+UP*(.81+1.07*sin(u*PI))
 var cel=Color("00dcfe",k);var aqua=Color("123d8c",k);var dor=Color("ffa237",k)
 # Seis brazos articulados, con ventosas que acompañan la trayectoria de las puntas.
 for j in 6:
  var a=j*PI/3.+1.73*u
  var e=radial(a);var lat=e.cross(UP)
  var prev=[];var ultima=b
  for h in 20:
   var t=h/19.
   var fase=t*4.36+6.27*u+j*1.55
   var q=b+e*(2.34+.81*sin(fase)*t+.31*t)+UP*(t*(2.94+.76*cos(j*4.))*k+.07)+lat*sin(fase)*.75
   var ancho=(.39-.37*t)*k
   var arr=[]
   for i in 6:
    var f=i*TAU/6.
    arr.append(q+(e*cos(f)+lat*sin(f))*ancho)
   if h:
    for i in 6:
     var c0=[aqua,cel,dor,cel,aqua,Color("061547",k)][i]
     var z=(i+1)%6
     superficie(prev[i],prev[z],arr[z],arr[i],c0,aqua,aqua,c0)
    if h%3==1:
     aro3(q-e*ancho,lat,UP,ancho*.33,.025*k,dor,0.,TAU)
   prev=arr;ultima=q
  estrella(ultima,.14*k,cel)
 var eje=x*cos(3.47*u)+UP*sin(3.47*u)
 var frente=x*sin(3.47*u)-UP*cos(3.47*u)
 var largo=1.-s(.58,.84,u)
 var mango=o+UP*.92
 var p0=mango.lerp(cen,largo)
 for h in 16:
  var w=h/16.
  var q=mango.lerp(p0,w)+UP*(-.29*sin(w*PI))
  aro3(q,d*1.37,eje if h%2 else frente,.154*k,.042*k,dor)
 var ancho=x*cos(u*2.)+UP*sin(u*2.)
 var normal=UP*cos(u*2.)-x*sin(u*2.)
 var raiz=p0+normal*.91
 lumbre(raiz,p0-normal*.84,.088*k,dor)
 aro3(raiz,ancho,normal,.21*k,.071*k,dor)
 for signo in [-1.,1.]:
  var punta=p0+ancho*signo*1.15
  filo(p0-normal*.85,punta,-normal*.29,normal*.136,Color("bb451c"),dor,k)
  gema(punta,normal*.37-ancho*.16*signo,.18*k,dor,Color("fffac7",k))
  lumbre(p0-normal*.38,p0-normal*.38+ancho*signo*.53,.05*k,dor)
func huella(id,o,d,x,u,radio,col,br,k):
 var p0=o+UP*.032
 if id==1:
  for h in 8:
   var e=radial(h*PI/4.+u*.68)
   var f=clampf((u-.047*(h%4))/.69,.0,1.)
   var a1=sin(PI*f)
   var q=o+e*.95
   var alto=2.13*a1*(1.3+.7*sin(h*2.13))
   var b0=q+UP*alto+e*(.66+.39*sin(29.*u+h))
   filo(q,b0,e*(-.41)+UP*.49,e.cross(UP)*.27*a1,Color("f41f0a"),Color("ffdd64"),a1*k,8)
   estrella(b0,.13*a1,Color("ffd051",a1*k))
 if id in [0,6]:
  for h in 32:
   var f=fposmod(u*1.84+h*.618,1.)
   var e=radial(h*2.4+u*2.)
   var pt=o+e*(.8+1.7*absf(sin(h*4.67)))+UP*(.15+2.2*f)
   var w=.086*k*sin(f*PI)
   if w<.012:continue
   pupila(pt,x,UP,w,Color("0a72e1",.07*k),Color("14e9ff",.54*k),9)
   estrella(pt+x*w*.45+UP*.45*w,w*.6,Color("e3ffff",k))
 if id==4 or id==5:
  for h in 26:
   var t=fposmod(h*.618+u*1.17,1.)
   var e=radial(2.4*h+u*3.1)
   var q=o+e*(2.+1.73*t)+UP*(3.66*(1.-t))
   var p1=(e*.27+UP*.14)*sin(t*PI)
   var w=(e.cross(UP)*cos(t*7.)+UP*sin(t*7.))*.09
   grad(q,q+p1,q+w,Color(br,k),Color(col,k),Color(col,k))
   grad(q,q+p1,q-w,Color(col,k),Color(br,k),Color(br,k))
 if id==2 or id==3 or id==5:
  var n=6 if id==2 else (9 if id==3 else 5)
  var r=(.29+.72*s(.0,.27,u))*radio
  var c1=Color(br,.77*k)
  for j in n:
   var e=radial(j*TAU/n+u*.52);var lat=e.cross(UP)
   var a=p0+e*r
   for sig in [-1.,1.]:
    var punto=p0+e*r*.57+sig*lat*.18*r
    linea(a,punto,.016*k,c1);linea(punto,p0+e*r*.33,.011*k,c1)
   joya(a+UP*.08,.073*k,.132*k,c1)
   aro3(p0,Vector3.RIGHT,Vector3.BACK,r,.014,c1,j*TAU/n+u*.52,TAU*.69/n)
