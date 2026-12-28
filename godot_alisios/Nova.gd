extends "res://Elementos.gd"
# Coordenadas del mundo. La cámara solo orienta las partículas de humo y los destellos.
# La emisión y las parábolas son analíticas. No dependen del orden ni de los FPS.
const GOLPE=[.548,.428,.579,.463,.564,.59,.51]
const TONO=["00aeff","ff5117","598cff","9636ff","1bc784","ff3367","007de8"]
const BORDE=["3ffff6","ffbb17","62faff","ff45e7","c0ff35","ffae26","01e9ff"]
const LUZ=["dafdff","fffb90","e8fdff","ffc3ff","fffea1","fff997","ffdf78"]
const FONDO=["0e45bc","700e2f","163d96","370687","006269","9b1045","0a245b"]
const RADIO=[4.25,4.64,3.89,4.32,3.99,4.27,4.29]
var nivel=2
var subpaso=0.
var semilla=0.
func numero(i):
 return .5+.5*sin(18.137*i+3.27*sin(i*4.66+semilla))
func ejes(d):
 var frente=vista.normalized() if vista.length_squared()>.01 else -d
 var lat=frente.cross(UP).normalized()
 if lat.length_squared()<.5:lat=Vector3.RIGHT
 return [lat,lat.cross(frente)]
func fulgor(q,l,h,tam,col,k):
 if k<.004 or tam<.006:return
 var tin=Color(col,k);var nu=Color("fffdfb",k)
 pupila(q,l,h,tam*.66,Color(col,k*.49),Color(col,0.),12)
 for n in 4:
  var e=[l,h,-l,-h][n]
  var f=[h,-l,-h,l][n]
  var p0=q+e*tam*(.81 if n%2 else 1.25)
  var c0=q+f*tam*.108
  var c1=q-f*tam*.108
  grad(c0,q,p0,tin,nu,nu);grad(q,c1,p0,nu,tin,nu)
  grad(q,c0,q+e*tam*.24,nu,tin,tin)
# Arcos de pincel variables. Dos caras plegadas con espina blanca.
func trazo(o,x,y,r,a,b,w,col,borde,k,subir,div=22):
 var prev=o;var izq=o;var der=o;var luz0=o
 var c0=Color(col,0.);var c1=Color(borde,0.)
 for j in range(div+1):
  var f=j/float(div);var phi=a+b*f
  var n=x*cos(phi)+y*sin(phi)
  var z=pow(maxf(0.,sin(f*PI)),.79)
  var abajo=o+n*r*(.94+.066*f)+subir*f
  var lado=(n*.85+UP*.28)*w*z*(.12+f*.97)
  var p0=abajo-lado;var p1=abajo+lado*.6;var filo0=abajo+lado*.195
  var c2=Color(col,k*z);var c3=Color(borde,k*minf(1.,z*4.))
  if j:
   superficie(izq,p0,abajo,prev,Color(c0,.14*c0.a),Color(c2,.14*c2.a),c2,c0)
   superficie(prev,abajo,p1,der,c1,c3,c2,c0)
   superficie(prev,abajo,filo0,luz0,c1,Color("fffeec",c3.a),c3,c1)
  c0=c2;c1=c3;prev=abajo;izq=p0;der=p1;luz0=filo0
func antes(id,o,dir,u):
 semilla=id*.87
 super.antes(id,o,dir,u)
 var d=Vector3(dir.x,0,dir.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP);var eh=ejes(d)
 var a=Color(TONO[id]);var b=Color(BORDE[id]);var luz=Color(LUZ[id])
 var k=pulso(.01,.34,.845,1.03,u)
 var r=.38+1.12*pow(sin(PI*minf(.994,u*.972)),.59)
 var z=o+UP*(1.12+.57*sin(u*PI))-.52*d
 var alpha=.29+id*.26+u*(2.4 if id%2 else -2.4)
 var m=[5,4,6,8,7,5,3][id]
 # Sello vertical detrás del héroe. Se contrae antes de soltar la carga.
 for h in m:
  var ang=TAU*h/m+alpha;var e=x*cos(ang)+UP*sin(ang);var f=x*sin(ang)-UP*cos(ang)
  var p0=z+e*r
  var punta=z+e*r*1.18;var base=z+e*r*.75
  var col=Color(b,.86*k)
  for j in [-1.,1.]:
   var lado=p0+f*j*r*.094
   linea(base,lado,.012*k,col);linea(lado,punta,.012*k,col)
   grad(base,lado,p0,Color(a,0.),Color(a,.24*k),col)
  aro3(z,x,UP,r*.908,.012,Color(a,.84*k),ang+.146,TAU/m-.292)
  gema(p0,e*.091*k,.042*k,Color(a,k),Color(luz,k))
 for j in 2:
  trazo(z,x,UP,r*1.05,alpha*1.74+j*PI,2.89,.073,a,luz,k,Vector3.ZERO)
  trazo(o+UP*.085,x,d,r*.84,-alpha*2.+PI*j,2.71,.22,a,b,k,UP*.022)
  var v0=o+UP*(.13+.27*u)
  trazo(v0,x,d,r*.81,alpha+j*PI+u*3.,3.54,.094,a,luz,.69*k,UP*r*.51)
 var q=o+d*(.54+.36*u)+x*(.46*sin(PI*u))+UP*(1.01+.34*sin(PI*u))
 if id==3:q+=x*.34-UP*.16
 var pico=s(.5,.987,u)
 fulgor(q,eh[0],eh[1],.1+pico*.35,b,.9*pico)
 # Energía que converge en la mano.
 for j in (26 if nivel else 12):
  var f=fposmod(j*.618+.91*u,1.)
  var an=j*2.399+u*(2.94+f)
  var n=radial(an,sin(j*4.61)*.91)
  var pt=q+n*(.18+2.21*(1.-f))
  var w=sin(PI*f)*k
  rastro(pt,-n*.72*w,eh[1] if j%2 else eh[0],.026*w,Color(luz,w),a)
  if j%4==0:fulgor(pt,eh[0],eh[1],.12*w,b,w)
# Bocanadas con borde recortado, lenguas de sombra y pequeñas volutas en rotación.
# Cada lóbulo ocupa un plano tangente en una nube que crece en tres dimensiones.
func vapor(q,x,y,r,phase,calor,cuerpo,claro,fondo,op):
 if r<.015 or op<.008:return
 var ant=Vector3.ZERO;var a1=ant;var a2=ant;var a3=ant
 var n=24 if nivel>0 else 16
 var oscuro=Color(fondo.lerp(cuerpo,calor*.46),op*.91)
 var medio=Color(cuerpo.lerp(claro,calor*.37),op*.98)
 var borde=Color(claro,op*.91)
 var roo=q-x*.14*r+y*.18*r
 var l=q-y*.14*r
 var hilite=Color(claro.lerp(Color.WHITE,.39),op*.94)
 var sombra=Color(fondo,op*.79)
 for j in range(n+1):
  var t=TAU*j/n
  var sc=sin(t*3.+phase)
  var w=1.+.133*sc+.072*sin(t*5.+phase*1.53)
  var e=(x*cos(t)+y*sin(t))*r
  var v0=q+e*w
  var v1=q+e*(w-.044-.054*(sc+1.))
  var v2=l+e*(.67+.125*sc+.102*cos(5.*t-phase*.41))
  var v3=l+e*(.48+.12*sin(3.*t-phase*.51))
  if j:
   var sup=sin(t-.47+sin(phase)*.56)
   var arg=borde if sup>-.46 else medio
   superficie(ant,v0,v1,a1,arg,arg,medio,medio)
   superficie(a1,v1,v2,a2,medio,medio,medio if sup<.25 else borde,borde)
   superficie(a2,v2,v3,a3,oscuro,oscuro,sombra,sombra)
   grad(v3,a3,l,oscuro,oscuro,medio)
   if sup>.71:grad(v0,ant,v1,hilite,hilite,medio)
  ant=v0;a1=v1;a2=v2;a3=v3
 if nivel>0:
  var p0=roo;var prev=roo
  for j in range(1,13):
   var f=j/12.;var ang=phase+f*5.93
   var eje=x*cos(ang)+y*sin(ang)
   var pt=roo+eje*r*f*.58;var p1=pt+eje*r*.11*sin(PI*f)
   superficie(p0,pt,p1,prev,oscuro,medio,borde,borde)
   p0=pt;prev=p1
func cuchilla(p0,p1,lat,radio,a,b,k):
 var m=p0.lerp(p1,.29)
 var r=lat*radio
 var t=Color(a,.28*k);var br=Color(b,.97*k);var blanco=Color("fffdf4",k)
 grad(p0,m+r,p1,t,t,br);grad(p0,p1,m-r,t,br,t)
 grad(p0,m+r*.26,p1,br,blanco,blanco);grad(p0,p1,m-r*.26,br,blanco,blanco)
func relampago(z,fin,a,br,fase,op,w):
 var ant=z
 for i in range(1,13):
  var t=i/12.
  var v0=z.lerp(fin,t)+radial(i*21.+fase,sin(fase+i*3.76))*sin(t*PI)*(.21+.23*cos(5.*i))
  linea(ant,v0,w*2.98,Color(a,.28*op))
  linea(ant,v0,w*1.33,Color(a,.92*op))
  linea(ant,v0,w*.53,Color(br,op))
  if i%4==2 and nivel:
   var punta=ant+radial(i+fase,-1.11)*.71
   cuchilla(ant,punta,UP,.066,a,br,op)
  ant=v0
func estallido(id,o,d,x,u,segundo):
 var a=Color(TONO[id]);var b=Color(BORDE[id]);var claro=Color(LUZ[id]);var fondo=Color(FONDO[id])
 var e=ejes(d);var lat=e[0];var alt=e[1]
 var radio=RADIO[id]*(1.15 if segundo else .89)
 var t=clampf((u-GOLPE[id])/(1.-GOLPE[id]) if segundo else u/.308,0.,1.)
 var op=1.-s(.25,.989,t);var inicio=1.-s(.025,.436,t)
 var avance=1.-pow(1.-t,4.6)
 var z=o+UP*((1.94 if id in [3,4,5] else 1.18) if segundo else 1.07)
 var giro=([.35,1.23,-.68,.028,.77,-.41,1.39][id] if segundo else .18*id+.45*sin(id*2.)-.55)
 var lado=lat*cos(giro)+alt*sin(giro)
 var vert=alt*cos(giro)-lat*sin(giro)
 if inicio>.001:
  var r=radio*(.088+.398*avance)
  pupila(z,lat,alt,r*1.7,Color(b,inicio*.78),Color(a,0.),36)
  # Núcleo incandescente irregular y corona de astillas de contraste.
  var p0=z;var p1=z
  for j in range(65):
   var h=TAU*j/64.
   var v0=lat*cos(h)+alt*sin(h)
   var m=z+v0*r*(.71+.19*sin(5.*h+3.*avance)+.11*cos(9.*h))
   var n=z+v0*r*(.99+.17*cos(h*7.+2.*avance)+.18*sin(h*13.))
   if j:
    superficie(p0,m,n,p1,Color(b,inicio),Color(claro,inicio),Color(a,.06*inicio),Color(a,.24*inicio))
    grad(z,p0,m,Color(Color.WHITE,inicio),Color(claro,inicio),Color(claro,inicio))
   p0=m;p1=n
  var filos=[17,21,12,32,14,23,13][id] if segundo else 18
  for j in filos:
   var an=j*TAU/filos+.24*avance+.04*sin(j*4.)
   var eje=lat*cos(an)+alt*sin(an)
   var per=alt*cos(an)-lat*sin(an)
   var l=radio*(.22+.76*avance)*(.66+.61*numero(j))
   if segundo and id==2:l*=1.31 if j%2 else .45
   if segundo and id==3:l*=1.5 if j%5==0 else .72
   if segundo and id==4:l*=1.39 if j%2 else .77
   if j%3==1:cuchilla(z+eje*l*.29,z+eje*l*1.13,per,r*.102,fondo,a,inicio)
   cuchilla(z+eje*r*.24,z+eje*l,per,r*(.045+.084*numero(j+1)),a,claro,inicio)
  fulgor(z,lado*1.44,vert,radio*.52,b,inicio)
  if segundo and id==3:trazo(z,lat,alt,radio*.86*avance,-giro-1.,5.37,.576,a,claro,inicio,Vector3.ZERO)
  for g in [-1.,1.]:
   cuchilla(z,z+lado*radio*1.68*g,vert,.19*inicio,a,Color.WHITE,inicio)
 # La onda se despega del punto de origen y barre el terreno.
 for j in 3:
  var eje=(d+UP*(.2*sin(j+id) if segundo else .083)).normalized()
  trazo(o+UP*(.105+.26*avance),x,eje,radio*(.18+1.1*avance),j*TAU/3.+t,1.95,.66*op,a,claro,op,UP*.17)
 if id==1:
  for h in (13 if nivel>0 else 6):
   var n=numero(h)
   var f=clampf((t-.137*n)*1.19,0.,1.)
   var av=1.-pow(1.-f,3.)
   var w=s(.0,.21,f)*(1.-s(.48,.985,f))
   var eje=radial(2.4*h+.24*av)
   var q=o+eje*radio*(.24+.79*av)*(.93+.18*n)
   var alto=.22+.62*n
   var r=(.39+.65*n)*1.1*w
   vapor(q+UP*alto*(.36+av*.8),lat,alt*(.63+.52*n),r,2.4*h+f*4.,1.-f,a,claro,fondo,w*.92)
 if segundo:
  for m in (31 if nivel else 11):
   var n=numero(73+m);var phi=m*2.4+avance*.48
   var h=clampf((t-.018*(m%7))*1.23,0.,1.)
   var w=pow(maxf(sin(PI*h),0.),.56)
   var r=radial(phi)
   var tan0=r.cross(UP)
   var q=o+r*radio*(.47+.828*h)*(.84+.285*n)+UP*(.24+(1.27+n*4.)*4.*h*(1.-h))
   var gesto=(r*(.54+.5*n)+UP*(1.-2.*h))*(.44+n)*w
   var ala=(lat*cos(phi*2.+h*11.)+alt*sin(phi*2.+h*11.))*w
   if id in [0,6]:
    var lado0=(lat*cos(phi)+alt*sin(phi))
    pupila(q,lat,alt,(.062+.119*n)*w,Color(a,w*.13),Color(b,w*.82),10)
    grad(q,q-gesto,q+lado0*w*.116,Color(claro,w),Color(a,0.),Color(b,w))
    estrella(q,.093*w,Color(claro,w))
   if id==2:
    gema(q,gesto*.67,.121*w,Color(fondo,w),Color(claro,w))
    cuchilla(q-gesto,q,ala,.126,a,claro,w)
   if id==3:
    cuchilla(q-gesto*1.77,q,ala,.17,a,b,w)
    gema(q,gesto*.53,.094*w,Color(fondo,w),Color(b,w))
   if id in [4,5]:
    var color=Color("ff8075") if id==4 and m%2 else b
    filo(q-gesto,q,r*.16*w,ala*.17,a,color,w,5)
    if m%3==0:fulgor(q,lat,alt,.177*w,color,w)
 var total=(73 if segundo else 47) if nivel else 23
 for h in total:
  var n=numero(4+h);var an=h*2.399
  var f=clampf((t-.14*n)*1.15,0.,1.)
  var eje=radial(an)
  var av=1.-pow(1.-f,2.3)
  var w=sin(PI*f)*op
  var z0=z+eje*radio*(.11+av*(.42+n*.87))+UP*(f*(1.-f)*(4.+11.*numero(h+19))-f*.94)
  var vel=eje*(1.26-f)+UP*(1.-2.*f)*(.9+n)
  var q=z0-vel*w*(.25+.58*n)
  cuchilla(q,z0,lat if h%2 else alt,.054*w,a,claro,w)
  if h%4==0:fulgor(z0,lat,alt,(.164+.09*n)*w,b,w)
  if h%5==1:gema(z0,vel*.153*w,.067*w,Color(fondo,w),Color(b,w))
# Coreografías de remate. Las cimas están desfasadas y el segundo golpe no aplica daño.
func remate(id,o,x,d,u):
 var a=Color(TONO[id]);var b=Color(BORDE[id]);var c0=Color(LUZ[id]);var sombra=Color(FONDO[id])
 var t=GOLPE[id];var h=clampf((u-t)/(1.-t),0.,1.)
 var golpe=pulso(t-.034,t+.07,t+.132,.962,u)
 var carga=pulso(t-.19,t-.024,t,t+.04,u)
 var k=pulso(.019,.173,t+.17,.99,u)
 var z=o+UP*1.82
 var eje=ejes(d);var lat=eje[0];var alt=eje[1]
 var avance=1.-pow(1.-h,3.)
 if carga>.01:
  # Las chispas invierten la marcha antes del colapso.
  for j in (38 if nivel else 14):
   var ang=j*2.4+u*3.
   var e=radial(ang,sin(4.31*j)*.88)
   var q=z+e*(.19+(1.-carga)*(2.71+1.26*numero(j)))
   cuchilla(q+e*1.27*carga,q,lat if j%2 else alt,.046*carga,b,c0,carga)
  fulgor(z,lat,alt,carga*.85,b,carga)
 match id:
  0:
   # Olas rompientes, con remolinos de espuma en las crestas.
   for j in 4:
    var ang=j*PI*.5+u*6.64
    var prev=o
    for i in range(23):
     var f=i/22.;var n=radial(ang-f*1.92)
     var r=2.61+avance*1.11+.73*sin(PI*f)
     var w=k*pow(f,.764)
     var punto=o+n*r+UP*(.13+w*(.97+.78*golpe+.29*cos(11.*f+u*14.)))
     var tiron=(n*.26-UP)*(1.54*w+.03)
     if i:
      cinta(prev,punto,tiron,tiron,Color(a,w*.94),Color(c0,w))
      if i>7 and i%2==0:
       var v0=punto+UP*.09*w
       fulgor(v0,lat,alt,.096*w,b,w)
     prev=punto
    if h>.01:
     var n=radial(ang)
     trazo(o+n*2.45+UP*1.43,n,UP,1.33+.59*avance,-1.32,4.04,.57,a,c0,golpe,n.cross(UP)*.64)
  1:
   # Tres chimeneas piroclásticas que se expanden, se enfrían y se rompen.
   for j in (17 if nivel else 8):
    var n=numero(j)
    var t0=clampf((u-.02-.013*(j%4))/.917,0.,1.)
    var y=1.-pow(1.-t0,2.)
    var w=pulso(.02,.14,.56+.13*n,.995,t0)
    var r=(.41+.83*n)*w*(1.+golpe*.22)
    var p0=o+radial(j*2.399+u*.96)*(.18+y*(.42+((j*5)%6)*.38))
    p0+=UP*(.59+(1.95+numero(j+7)*2.42)*y)
    vapor(p0,lat,alt,r,j*2.4-6.4*u,clampf(1.2-y+.42*golpe,0.,1.),a,c0,sombra,.98*w)
   for j in 9:
    var n=radial(2.4*j+u)
    var base=o+n*.48
    var q=base+UP*(1.17+2.9*numero(j)+golpe*1.46)*k+n*(.91+avance*1.34)
    filo(base,q,-n*.72+UP*.29,n.cross(UP)*.467*k,a,c0,k,8)
    if j%2:trazo(z,x,d+UP*.47,2.8+golpe*.82,8.*u+j*1.57,2.58,.53,a,c0,k,UP*.81)
  2:
   # Copo con refracciones en seis puntas. Las agujas salen despedidas en el último compás.
   for j in 6:
    var ang=j*TAU/6.+1.45*u
    var n=x*cos(ang)+UP*sin(ang);var w=UP*cos(ang)-x*sin(ang)
    var centro=o+UP*3.44
    var punta=centro+n*(1.61+avance*2.32)
    var en=pulso(.12,.29,t+.15,.93,u)
    var cost=w*en*.228
    grad(punta-n*.75,punta+cost,punta+n*.53,Color(a,en),Color(b,en),Color(c0,en))
    grad(punta-n*.75,punta-cost,punta+n*.53,Color(b,en),Color(sombra,en),Color(c0,en))
    if h>.01:
     var r=radial(j*TAU/6.+.62)
     var ini=o+r*2.07
     var fin=ini+(UP*(2.33+numero(j)*2.89)+r*2.27)*golpe
     gema(ini+(fin-ini)*.43,(fin-ini)*.71,.41*golpe,Color(a,golpe),Color(c0,golpe))
     for y in 5:
      var q=fin+radial(j+y*2.4)*avance*.92
      gema(q,r*.29*golpe+UP*.22*golpe,.108*golpe,Color(a,golpe),Color(b,golpe))
  3:
   # Una fisura atraviesa el ojo y los rayos se bifurcan al tocar el suelo.
   var centro=o+UP*(1.6+.72*sin(PI*u))
   for j in 3:
    var r=radial(j*TAU/3.+u*.54)
    var w=pulso(.1+j*.031,.19+j*.046,t+.047,.931,u)
    relampago(centro+r*(.94+1.93*avance)+UP*(4.14+2.35*avance),centro+r*.69,a,c0,4.3*j+floor(32.*u)*.76,w,.057+.049*golpe)
   for j in 2:
    var lado=lat*cos(.35-j*.74)+alt*sin(.35-j*.74)
    var altura=lat*sin(.35-j*.74)-alt*cos(.35-j*.74)
    var beta=pulso(t-.075+j*.048,t-.015+j*.045,t+.051,t+.267,u)
    var radio=5.27*beta
    var q=centro+lado*radio
    var p1=centro-lado*radio
    filo(p1,q,altura*.067,altura*.38*beta,sombra,b,beta,10)
    lumbre(p1,q,.078*beta,Color(b,beta))
    fulgor(q,lado,altura,.46*beta,b,beta)
   if golpe>.01:
    for j in 8:
     var n=radial(j*PI/4.+.56)
     relampago(centro,o+n*(2.32+2.16*avance),b,c0,8.*j+floor(u*43.),golpe,.05)
  4:
   # Segunda flor de hojas lanceoladas, nervaduras y polen en hélice.
   for j in 13:
    var n=radial(j*TAU/13.+u*1.3)
    var ancho=n.cross(UP)
    var f=pulso(t-.084+j*.006,t+.115,t+.201,.991,u)
    var base=o+n*.34+UP*.16
    var fin=base+n*(1.52+f*2.28)+UP*f*(1.76+2.04*numero(j))
    filo(base,fin,-n*.34-UP*1.05,ancho*(.47+.38*numero(j))*f,sombra,b,f)
    trazo(o+n*1.89+UP*1.22,n,UP,1.55,-1.79,3.35,.136,a,c0,f,ancho*.45,14)
   for j in (57 if nivel else 26):
    var n=radial(j*2.399+u*(1.76+numero(j)))
    var p0=o+n*(.6+numero(j+4)*3.32+avance*1.31)+UP*(.34+numero(j)*4.01+golpe*.86)
    var color=Color("ff5691") if j%3==0 else b
    var an=(lat*cos(13.*u+j)+alt*sin(13.*u+j))*.12*k
    var tip=n*.21*k+UP*.168*k
    grad(p0,p0+tip,p0+an,Color(color,k),Color(c0,k),Color(color,k))
    grad(p0,p0-tip,p0+an,Color(color,k),Color(sombra,k),Color(color,k))
  5:
   # Los dos cometas se cruzan por encima del pecho y se precipitan en diagonal.
   for sig in [-1.,1.]:
    var p0=z
    for j in 21:
     var f=j/20.;var w=clampf((u-t+.26+.19*f)/.32,0.,1.)
     var q=o+x*sig*(4.52-w*5.37)+UP*(5.44-w*w*5.21)+d*sin(w*PI)*.83
     var cola=UP*f*.39
     var pot=pulso(t-.32,t-.13,t+.028,t+.121,u)
     if j:cinta(p0,q,cola,cola,Color(a,pot),Color(c0,pot))
     if j==20:fulgor(q,lat,alt,pot*.74,b,pot)
     p0=q
    if h>.0:
     for j in 12:
      var an=j/11.
      var ori=o+x*sig*(.92+an*1.74)+UP*.23
      var fin=ori+(x*sig*(.64+2.24*an)+UP*(4.34-an*2.5+.45*cos(j*2.)))*golpe
      filo(ori,fin,-x*sig*.51+UP*1.14,x*.27*golpe,a if j%2 else b,c0,golpe)
     trazo(z,x*sig,UP,2.52+avance*1.54,-1.44+2.*avance,2.77,.49,a,c0,golpe,d*1.4)
  6:
   # Chorros opuestos envuelven el ancla. La espiral se abre al romper la cadena.
   for j in 4:
    var ant=o
    for i in range(28):
     var f=i/27.;var n=radial(j*PI*.5+u*9.-f*4.1)
     var q=o+UP*f*(2.76+golpe*2.26)*k+n*(2.54-f*1.79+avance*1.83)
     var ancho=-UP*k*(.68-.48*f)+n*.118
     if i:
      cinta(ant,q,ancho,ancho,Color(b if j%2 else a,k*.87),Color(c0,k))
      if i%3==1:estrella(q,.101*k,Color(c0,k))
     ant=q
   if h>0.:
    for j in 16:
     var n=radial(j*2.4+u*1.36)
     var p0=z+n*(.48+avance*3.86)+UP*golpe*2.12*sin(j*4.3)
     var l=lat*cos(11.*u+j)+alt*sin(11.*u+j)
     var r=lat*sin(11.*u+j)-alt*cos(11.*u+j)
     aro3(p0,l*1.38,r,.186*golpe,.055*golpe,Color(c0,golpe))
     rastro(p0,n*golpe*.89,UP,.056*golpe,Color(b,golpe),a)
func liberar(id,o,b,u):
 var d=Vector3(b.x-o.x,0,b.z-o.z).normalized()
 if d.length_squared()<.5:d=Vector3.FORWARD
 var x=d.cross(UP)
 var foco=b if id>=3 else o
 semilla=id*.87
 super.liberar(id,o,b,u)
 if u<.31:estallido(id,foco,d,x,u,false)
 remate(id,foco,x,d,u)
 if u>=GOLPE[id]:estallido(id,foco,d,x,u,true)
 if u>.58 and nivel>0:
  var e=ejes(d)
  var t=(u-.58)/.42
  var aire=Color(BORDE[id])
  var luz=Color(LUZ[id])
  for j in (65 if nivel==2 else 31):
   var h=clampf((t-.23*numero(j))/.78,0.,1.)
   var n=numero(16+j)
   var k=sin(h*PI)
   var ang=j*2.4+h*(.29+n*.43)
   var r=radial(ang)
   var y=.19+(1.-h*h)*(1.47+3.87*n)+.23*sin(4.*h+j)
   if id in [1,5]:y=.26+h*(1.67+n*4.)
   var q=foco+UP*y+r*(.73+numero(j+91)*3.19+1.24*h)
   var vel=(r*.17+UP*(.23+.28*n)*(1. if id in [1,5] else -1.))*k
   if j%4==1:fulgor(q,e[0],e[1],.096*k,aire,k)
   elif id==4 or id==5:
    var ala=(e[0]*cos(9.*h+j)+e[1]*sin(9.*h+j))*.084*k
    grad(q,q-vel,q+ala,Color(luz,k),Color(TONO[id],k),Color(aire,k))
    grad(q,q-vel,q-ala,Color(aire,k),Color(TONO[id],k),Color(luz,k))
   else:cuchilla(q-vel,q,e[0],.036*k,aire,luz,k)
