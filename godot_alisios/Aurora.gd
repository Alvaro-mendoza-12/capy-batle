extends "res://Fulgor.gd"
# El anillo alto es un eco atmosférico. El suelo dibuja el área jugable de Pulso.
func ecos(z,q,edad,op,br):
 var f=z.f
 if f<.35:return
 var pasos=100 if nivel else 48
 var u=smoothstep(.0,2.12,edad)
 for j in (2 if nivel else 1):
  var r=lerpf(z.r,720.*f,u)*(1.-j*.115)
  var h=(19.+23.*j+112.*u)*f
  var ant=q+UP*h+radial(0.)*r
  for i in range(1,pasos+1):
   var a=TAU*i/pasos
   var pt=q+UP*(h+sin(a*6.+edad*4.)*u*2.7)+radial(a)*r
   var k=(1.-smoothstep(1.65,3.1,edad))*minf(op,1.)*f
   if z.tipo==3 and nivel and u>.04:
    var filo=UP*(1.+4.*u)
    var punta=(ant+pt)*.5+radial(a)*(-r*.19)+filo*(2.+2.*(i%2))
    grad(ant,pt,punta,Color(RUBI,.54*k),Color(ASC,.47*k),Color(ORO,0.))
    raya(ant,pt,UP,filo.y,Color(ASC,.77*k))
    raya(ant,pt,UP,filo.y*.41,Color(ORO,k))
    if i%5==0:
     var direccion=radial(a+edad*.41)
     var origen=q+UP*h+direccion*r*.69
     var fin0=origen+UP*(21.*u)
     linea(origen,fin0,1.25*u,Color(ORO,.81*k));joya(fin0,u*2.,u*5.,Color(BL,k))
   raya(ant,pt,UP,(1.+u*3.6),Color(br,.66*k))
   var col=Color(br,.23*k);var fin=Color(br,0.)
   superficie(ant,pt,pt-UP*6.,ant-UP*6.,col,col,fin,fin)
   if i%5==0:joya(pt,.31+u*.45,.84+u*2.,Color(BL,k))
   ant=pt
func punta_hielo(base,fin,r,op):
 var azul=Color("2453cf",op*.84);var claro=Color("92fdff",op*.84)
 var eje=fin-base
 for j in 6:
  var a=radial(TAU*j/6.);var b=radial(TAU*(j+1)/6.)
  var lado=base+eje*.64+a*r*.84;var otro=base+eje*.64+b*r*.84
  var tin=claro if j%2==0 else Color("3ad0ff",op*.78)
  superficie(base+a*r*.56,base+b*r*.56,otro,lado,azul,tin,tin,Color("e7ffff",op*.91))
  grad(lado,otro,fin,tin,azul if j%2 else claro,Color(BL,op))
  if j%2==0:raya(lado,fin,b,.029*r,Color(BL,op))
func cristalizar(m,z,q,t,op,caro):
 var r=z.r;var n=60 if caro else 30
 var crece=1.-pow(1.-minf(1.,t/.79),3.)
 var radio=r*crece;var j0=q+UP*.09
 for i in n:
  var a=TAU*i/n;var b=TAU*(i+1)/n
  var o=j0;var x=j0
  for j in range(1,6 if caro else 4):
   var u=j/(5. if caro else 3.)
   var p0=borde(m,q,radio*u,a,.089)
   var p1=borde(m,q,radio*u,b,.089)
   var col=Color("9bfaff",.58*op).lerp(Color("3761df",op*.74),.5+.48*cos(31.*a-j*2.))
   var tin=Color("57bfff",op*.6)
   superficie(o,x,p1,p0,tin,col,Color("d7ffff",op*.81) if j==5 else tin,col)
   if i%5==0:
    raya(o,p0,radial(a+1.57),.056,Color(BL,op))
    for sign0 in [-1,1]:
     var rama=borde(m,q,radio*u*.83,a+sign0*.146,.128)
     raya(o,rama,radial(a+1.57),.036,Color(HIELO,op))
   o=p0;x=p1
  if i%2==0:
   var subida=smoothstep(.34,.75,t-.17*numero(i+57))*op
   var esc=(.063+.31*numero(i*4))*r*subida
   var base=borde(m,q,r*(.76+.24*numero(i+12)),a,-.19)
   if esc>.04:punta_hielo(base,base+(UP+radial(a)*.37)*esc,esc*.165,op)
  if caro:
   for h in 2:
    var u=fposmod(i*.623+h*.34-t*(.19+.15*numero(i+8)),1.)
    var nube=q+UP*(u*r*.77)+radial(a+t*.31+h)*r*(.18+.84*numero(i+h*41))
    var w=(.041+.081*numero(i+3))*op
    joya(nube,w,w*1.28,Color(BL,.91*op))
    if i%4==0:linea(nube-Vector3.RIGHT*w*2.,nube+Vector3.RIGHT*w*2.,w*.15,Color(BL,op))
func supernova(m,z,q,t,op,caro):
 var r=z.r;var f=z.f;var a0=clampf(t/3.41,0.,1.)
 var ful=smoothstep(.01,.25,t)*op
 var altura=(.78+.84*sin(PI*a0))*r
 var eje=q+UP*altura
 var n=18 if caro else 9
 var eh=ejes(Vector3.FORWARD)
 for j in 3:
  var h=altura*(.63+.34*j)
  var ang=t*(1.3+j*.34)*(-1. if j%2 else 1.)
  var w=r*(.45+.14*j+.39*sin(PI*a0))
  var c0=q+UP*h
  rueda(c0,Vector3.RIGHT,Vector3.BACK,w,.087*ful,Color(ORO,ful),ang,TAU,54)
  rueda(c0,Vector3.RIGHT,Vector3.BACK,w+.39,.057*ful,Color(BL,ful),ang+1.,4.99,44)
  for i in n:
   var a=ang+TAU*i/n
   var d=radial(a);var p0=c0+d*w
   var x=d.cross(UP)*w*.078
   grad(p0+x,p0-x,p0+d*w*.31,Color(FU,0.),Color(FU,.47*ful),Color(ORO,ful))
   if i%2==0:joya(p0,.18*ful,.51*ful,Color(BL,ful))
 for i in n:
  var ang=i*TAU/n
  var dir=radial(ang);var x=dir.cross(UP)
  var base=borde(m,q,r*(.22+.56*numero(3+i)),ang,.1)
  var altura0=r*(.17+1.17*numero(3+i))
  var impacto=smoothstep(.01,.21,t-.18*numero(i))
  var k=ful*impacto*(1.-smoothstep(1.81,3.08,t))
  var p0=base+dir*r*.43*impacto+UP*altura0*k
  if i%2==1 and caro and k>.1:relampago(base,p0,ASC,ORO,t*3.+i,k,.093)
  var cost=x*(.43+.42*numero(i))
  grad(base-cost,base+cost,p0,Color(FU,.49*k),Color(ORO,k),Color(RUBI,0.))
  var a=base
  for j in 6:
   var b=borde(m,q,r*(.18+.14*j),ang+.09*sin(i+j*2.5),.145)
   raya(a,b,x,.12*ful,Color(ASC,ful));raya(a,b,x,.041*ful,Color(ORO,ful))
   a=b
  var p1=eje+dir*r*.43
  for j in (5 if caro else 2):
   var u=fposmod((i*13+j)*.835+t*.56,1.)
   var loc=q+radial(ang+t*.6+j)*r*(.67+u*.56)+UP*(r*.09+altura0*u)
   var t0=sin(PI*u)*ful
   gema(loc,UP*t0*.56,.16*t0,Color(ASC,t0),Color(ORO,t0))
   linea(loc,loc-UP*t0*.93,.054,Color(ORO,.9*t0))
 if caro:
  var pulso=ful*smoothstep(.19,.74,t)
  for i in 10:
   var aa=TAU*i/10.+t*1.5
   var bajo=q+radial(aa)*r*.67
   var alto=q+UP*(r*(6.9+1.21*sin(3.*aa))*pulso)+radial(aa+1.59)*r*.11
   var lado=radial(aa+1.57)*(.13+1.6*pulso)
   grad(bajo+lado,bajo-lado,alto,Color(FU,.18*pulso),Color(ORO,.43*pulso),Color(BL,0.))
  for i in 6:
   var a=TAU*i/6.+t*1.8
   var pt=q+radial(a)*r*.31
   for j in range(1,19):
    var u=j/18.;var d=radial(a-u*2.73)
    var next=q+UP*(altura*1.41*u)+d*r*(.31+.4*sin(u*PI))
    cinta(pt,next,UP*r*.09,UP*r*.11,Color(FU,.29*ful),Color(ORO,.86*ful))
    pt=next
func secuelas(m,z,q,t,op,caro):
 var r=z.r;var tipo=z.tipo;var col=Color(TONO[tipo]);var br=Color(BORDE[tipo])
 var n=[8,17,0,0,12,11,8][tipo]
 var k=op*smoothstep(.0,.27,t);var u=clampf(t/3.5,0.,1.);var etapa=sin(u*PI)
 for i in n:
  var ang=i*TAU/n;var d=radial(ang);var x=d.cross(UP)
  var b=borde(m,q,r*(.29+numero(i)*.52),ang,.12)
  match tipo:
   0,6:
    var raiz=q;var sig=1. if tipo==0 else -1.
    var a0=ang+sig*t*1.95
    for j in range(1,20 if caro else 11):
     var f=j/(19. if caro else 10.)
     var a=a0+sig*f*2.18
     var radio=(.08+.93*f) if tipo==0 else (1.09-.94*f)
     var fin=q+radial(a)*r*radio+UP*(.15+(.12+.45*f)*r*etapa*(1.+sin(f*5.+t*2.+i)*.42))
     var altura=UP*r*.153*sin(PI*f)*k
     cinta(raiz,fin,altura,altura,Color(col,.66*k),Color(br,k))
     if j%3==0:joya(fin+altura*.7,.097*k,.25*k,Color(BL,k))
     raiz=fin
   1:
    var f=fposmod(t*.7+numero(i),1.)
    var alto=sin(f*PI)*r*(.26+.8*numero(i+16))
    var pt=b+d*r*.3*f+UP*alto
    gema(pt,(UP+d*.3)*(.23+.65*numero(4+i))*k,.48*k,Color("370d24",k),Color(ASC,k))
    lumbre(pt,pt-UP*1.9*k,.081,Color(ORO,k*.91))
    if i%2:punta_solar(b,x,d,k,r*(.16+.35*numero(i))*etapa)
   4:
    var p0=q+UP*.24
    for j in range(1,13):
     var f=j/12.;var p1=q+d*r*f+UP*(.3+sin(f*PI*.57)*r*etapa*(.23+.44*float(i%2)))
     var lado=x*r*.168*sin(PI*f)
     superficie(p0-lado,p0+lado,p1+lado,p1-lado,Color(SELVA,.08),Color(CAL,.46*k),Color(br,.6*k),Color(SELVA,.11*k))
     linea(p0,p1,.037,Color(BL,k));p0=p1
    joya(p0,.14*k,.44*k,Color(CAL,k))
   5:
    for lado in [-1.,1.]:
     var f=i/float(n);var a=Vector3(lado,.46+f*.16,.21*sin(t))
     var p0=q+UP*r*(.51+.23*etapa)
     var p1=p0+a*r*(.38+.93*f)-UP*r*(.84-.69*f+.19*cos(t*4.2+f*2.))
     pluma(p0,p1,UP*r*.21,(UP-Vector3(lado,0.,0.)*.4)*r*.116,ASC,PETALO,ORO,k,8)
  for j in (4 if caro else 1):
   var phase=fposmod(numero(i+j*18)+t*.45,1.)
   var pt=q+radial(ang+phase*1.8)*r*numero(i+2*j+1)+UP*(phase*r*.64)
   joya(pt,.07*k,.19*k,Color(br,k))
func punta_solar(b,x,d,k,h):
 grad(b-x,b+x,b+d*h*.16+UP*h,Color("331121",k),Color(ASC,k),Color(ORO,k))
var prioridad={}
func recortar(m,piloto,yo):
 prioridad.clear()
 var maximos=[1,2,4][clampi(nivel,0,2)]
 if m.zonas.size()<=maximos+1:return
 var orden=[]
 for z in m.zonas:
  if z.id!=piloto:orden.append(z)
 orden.sort_custom(func(a,b):return yo.distance_squared_to(a.origen)<yo.distance_squared_to(b.origen))
 prioridad[piloto]=true
 for i in mini(maximos,orden.size()):prioridad[orden[i].id]=true
func contorno_eco(m,z,q,op):
 var co=Color(BORDE[z.tipo],op*.94)
 var ant=borde(m,q,z.r,0.,.13)
 for i in range(1,17):
  var ang=i*TAU/16.
  var sig=borde(m,q,z.r,ang,.13)
  raya(ant,sig,radial(ang),.096,co);ant=sig
 if z.tipo==2:punta_hielo(q,q+UP*1.52,.37,op)
func residuo(m,piloto):
 var yo=m.jugadores[piloto].p
 recortar(m,piloto,yo)
 for z in m.zonas:
  var r=yo.distance_to(z.origen)
  if r>820.:continue
  var op=1.-smoothstep(z.fin-26.,float(z.fin),m.tick+subpaso)
  var t=(m.tick-z.inicio+subpaso)/24.
  var q=p(z.origen,m.suelo(z.origen)+.09)
  if not prioridad.is_empty() and not prioridad.has(z.id):
   if r<95.:contorno_eco(m,z,q,op)
   continue
  var caro=z.id==piloto or (nivel>=1 and r<45. and v.size()<80000)
  if t<3.1:ecos(z,q,t,op,Color(BORDE[z.tipo]))
  if r>95.:continue
  if z.tipo==2:cristalizar(m,z,q,t,op,caro)
  elif z.tipo==3:supernova(m,z,q,t,op,caro)
  elif t<.84 or z.f<.15 or not caro:secuelas(m,z,q,t,op,caro)
 for a in m.jugadores:
  if a.p.distance_squared_to(yo)>3600.:continue
  if not a.vivo:
   var lapso=m.reloj-a.muerte
   if lapso>.72 and lapso<2.36:partida(p(a.p,m.altura(a)),lapso,a.tipo)
   continue
  var loc=p(a.p,m.altura(a))
  if a.hielo>0.:
   for j in 7:
    var d=radial(j*TAU/7.)
    punta_hielo(loc+d*.4,loc+UP*(1.54+.44*numero(j))+d*.55,.27,minf(1.,a.hielo*4.)*.81)
  if a.caido or a.salvando>=0:
   var co=Color("ff6a72" if a.caido else "81ffdf")
   var arriba=loc+UP*(1.22+.064*sin(m.reloj*4.))
   linea(arriba-UP*.16,arriba+UP*.16,.045,co);linea(arriba-Vector3.RIGHT*.16,arriba+Vector3.RIGHT*.16,.045,co)
   anillo(loc,.72,.053,co,m.reloj,TAU if a.caido else TAU*a.auxilio/3.,0.,30)
func victoria(q,n,t):
 var k=smoothstep(0.,.26,t)
 var r=1.4+.65*n
 for j in 3:anillo(q+UP*.11,r+.22*j,.039,Color(ORO,k*.95),t+j*TAU/3.,1.81,0.,28)
 for i in 82:
  var f=fposmod(numero(i+8)+t*(.25+.19*numero(i)),1.)
  var pt=q+radial(i*2.399+t*.31)*r*(.75+.45*numero(i))+UP*(4.7-4.65*f)
  var ancho=radial(t*9.+i)*.055
  var alto=UP*.089*cos(5.*t+i)+radial(i+1.57)*.049
  var co=Color([ORO,FR,PETALO,BL][i%4],k*sin(PI*f))
  quad(pt,pt+ancho,pt+alto+ancho,pt+alto,co)
 var centro=q+UP*(2.45+.08*sin(t*3.))
 for i in 12:
  var a=TAU*i/12.+t*.96;var b=a+TAU/12.
  var u=centro+radial(a)*.43;var w=centro+radial(b)*.43
  var h=UP*(.36 if i%2 else .11)
  superficie(u,w,w+UP*(.11 if i%2 else .36),u+h,ORO,ASC,BL,ORO)
  if i%2:joya(u+h,.056,.1,BL)
func botiquin(q,d,lado):
 var arriba=UP*.16;var x=d*.238;var y=lado*.113
 for s0 in [1.,-1.]:
  var f=q+y*s0;var ext=q+x*s0
  quad(f-x-arriba,f+x-arriba,f+x+arriba,f-x+arriba,Color("db2047"))
  quad(ext-y-arriba,ext+y-arriba,ext+y+arriba,ext-y+arriba,Color("771736"))
  var centro=f+lado*s0*.013
  quad(centro-d*.029-UP*.104,centro+d*.029-UP*.104,centro+d*.029+UP*.104,centro-d*.029+UP*.104,BL)
  quad(centro-d*.104-UP*.029,centro+d*.104-UP*.029,centro+d*.104+UP*.029,centro-d*.104+UP*.029,BL)
  for k in [-1.,1.]:
   var borde0=f+x*k
   linea(borde0-arriba,borde0+arriba,.014,Color("ffa897"))
  linea(q+x*s0*.39+arriba,q+x*s0*.39+UP*.231,.018,BL)
 linea(q-x*.39+UP*.231,q+x*.39+UP*.231,.02,BL)
 quad(q-x-y+arriba,q-x+y+arriba,q+x+y+arriba,q+x-y+arriba,Color("fa644e"))

func partida(q,t,tipo):
 var tono=Color(BORDE[tipo])
 var fase=clampf((t-.73)/1.59,.0,1.)
 var k=sin(fase*PI)
 var u=smoothstep(.0,.72,fase)
 for j in 2:
  var eje=q+UP*(.14+1.37*u*u+j*.14)
  var r=1.02-.89*u
  anillo(eje,r,.042,Color(tono,k),t*(3. if j else -3.),5.47,0.,38)
  anillo(eje,r-.06,.023,Color(BL,k),t*(3. if j else -3.),3.6,0.,26)
 for i in (32 if nivel else 16):
  var d=radial(i*2.4+t*1.6)
  var a=numero(i+3)
  var o=q+d*(.19+a*.85)*(1.-u*.68)+UP*(.073+u*(.26+2.55*numero(i*3)))
  var b=o+UP*(.2+.23*a)*u
  var s0=(.035+.064*numero(i))*k
  joya(o,s0,1.67*s0,Color(BL if i%3==0 else tono,k))
  linea(o,b,.016*k,Color(tono,.72*k))
 var centro=q+UP*(.44+1.16*u)
 gema(centro,UP*.59*k,.26*k,Color(tono,k),Color(BL,k))
