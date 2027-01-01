extends "res://Eclipse.gd"
const Origen=preload("res://Origen.gd")
var presion=0
func aro(q,r,w,tinte):
 anillo(q,r,w,tinte,0.,TAU,0.,64)
func objetos(m,j,t):
 var a=m.jugadores[j]
 if a.flight:return
 for k in m.suministros.vecinos(a.p,23.)+m.cambios:
  if a.p.distance_squared_to(k[0])>529.:continue
  if m.saqueados.has(k[1]):continue
  if nivel==0 and a.p.distance_squared_to(k[0])>196.:continue
  var q=p(k[0],m.suelo(k[0])+(.17 if k[5]==0 else .093));var id=k[4]
  var color=Color(["ffc462","96eafa","ff4565","60ffc1","56b4ff","d18fff","5ddaff","59ffb2"][id])
  if id>=5:color=Color(["ffffff","83e5fc","b580ff","ffbe48"][k[3]])
  if id==0:color=Color(m.CAT.COLOR[k[3]])
  anillo(q,.329,.022,color,t,4.9,0.,18)
  var u=q+UP*(.34+.04*sin(t*3+k[0].x))
  var v0=radial(t*.99+k[0].x);var lado=v0.cross(UP)
  linea(q,q+UP*1.13,.041,Color(color,.16))
  match id:
   0:
    linea(u-v0*.34,u+v0*.16,.101,Color("2e3547"))
    linea(u-v0*.25+UP*.043,u+v0*.12+UP*.043,.053,color)
    linea(u+v0*.1,u+v0*.43,.036,Color("efede4"))
    linea(u-v0*.1,u-v0*.18-UP*.195,.064,color)
   1:
    for i in [-1,0,1]:
     var x=u+v0*i*.096
     linea(x-UP*.13,x+UP*.08,.044,color)
     joya(x+UP*.102,.046,.053,Color("ffc657"))
   2:botiquin(u,v0,lado)
   3:
    linea(u-v0*.15,u+v0*.15,.166,color)
    for g in [1,-1]:
     var x=u+lado*.169*g
     linea(x-UP*.092,x+UP*.092,.031,Color.WHITE)
     linea(x-v0*.092,x+v0*.092,.031,Color.WHITE)
   4:joya(u,.177,.254,color);joya(u+UP*.255,.06,.053,Color.WHITE)
   5:
    linea(u-UP*.17,u+UP*.135,.192,color)
    linea(u+UP*.14,u+UP*.216,.079,Color("4c345e"))
    linea(u+lado*.18-v0*.113,u+lado*.18+v0*.113,.049,Color.WHITE)
   6:
    for tramo in 6:
     var a0=tramo*.22;var r=.17*cos(a0)
     anillo(u+UP*(.16*sin(a0)),r,.037,color if tramo==0 else Color("35445c"),0,TAU,0,12)
    linea(u+v0*.16-lado*.131,u+v0*.16+lado*.131,.046,Color("70eeff"))
    linea(u+v0*.13-lado*.147-UP*.076,u+v0*.13+lado*.147-UP*.076,.031,color)
   7:
    for g in [-1.,1.]:
     var hom=u+lado*.12*g+UP*.17
     linea(hom,u+lado*.08*g-UP*.145,.107,Color("344663"))
     linea(hom,hom+lado*.075*g,.056,color)
    for tramo in 3:linea(u-lado*.12+UP*(.055-.072*tramo)+v0*.055,u+lado*.12+UP*(.055-.072*tramo)+v0*.055,.042,color)
  if id>=5:
   for z in k[3]:joya(u+UP*.33+lado*((z-(k[3]-1)*.5)*.091),.034,.053,color)
func escudos(m,origen=Vector2.ZERO):
 for elem in m.barreras:
  if elem.vida<=0.:continue
  if presion>0 and elem.p.distance_squared_to(origen)>150.*150.:continue
  var cost=p(elem.n.orthogonal())
  var centro=p(elem.p,m.suelo(elem.p)+.04)
  var a=centro-cost*1.45;var b=centro+cost*1.45
  var alto=UP*1.91
  var col=Color("55faff" if elem.vida>25. else "ff8149")
  quad(a,b,b+alto,a+alto,Color(col,.23))
  for lado in [a,b]:
   linea(lado,lado+alto,.035,col)
   joya(lado+alto,.086,.18,Color.WHITE)
  for altura in [0.,.12,1.77,1.91]:linea(a+UP*altura,b+UP*altura,.027,col)
  for i in range(1,11):
   var v0=a.lerp(b,i/11.)
   linea(v0,v0+alto,.008,Color(col,.49))
  for i in 5:
   var h=UP*fposmod(m.reloj*.68+i*.4,1.91)
   linea(a+h,b+h,.012,Color(col,.51))
  linea(a+UP*2.07,a.lerp(b,elem.vida/72.)+UP*2.07,.035,Color.WHITE)
func crear_br(m,piloto=0):
 v.clear();c.clear()
 var t=m.reloj
 objetos(m,piloto,t);escudos(m,m.jugadores[piloto].p)
 for her in m.jugadores:
  if not her.vivo or her.air<=.012:continue
  if nivel==0 and her.p.distance_squared_to(m.jugadores[piloto].p)>81.*81.:continue
  var base=p(her.p,m.suelo(her.p)+.031)
  var fuerza=her.air/m.ALTURA_SALTO
  var r=.31-.085*fuerza
  for step in 20:
   tri(base,base+radial((step+1)*TAU/20)*r,base+radial(step*TAU/20)*r,Color("152239",.32-.14*fuerza))
  for costado in [-1.,1.]:
   var d=Vector3(her.dir_salto.x,0,her.dir_salto.y)
   var b0=base+UP*(her.air+.32)+d.cross(UP)*.23*costado
   var anterior=b0
   for j in range(1,6):
    var fase=clampf((her.paso_salto-m.CARGA_SALTO-j*.79)/m.AIRE,0,1)
    var u0=b0-d*maxf(.049,her.impulso_salto*.79/24.)*j+UP*(m.ALTURA_SALTO*4*fase*(1.-fase)-her.air-.014*j)
    linea(anterior,u0,(.024-.003*j)*fuerza,Color(m.COLORES[her.tipo],(.9-.15*j)*fuerza))
    anterior=u0
 var yo=m.jugadores[piloto].p
 for roca in m.piedras:
  if roca.vida>0 and roca.p.distance_squared_to(yo)<11900.:monolito(p(roca.p,m.suelo(roca.p)-.12),roca.angulo,roca.alto)
 for a in m.jugadores:
  if a.canal<=0 or not a.vivo or a.p.distance_squared_to(yo)>12100.:continue
  var q=Pulso.punto(m,a)
  var nivel0=nivel
  if a.id!=piloto:nivel=0 if a.p.distance_squared_to(yo)>1600 else mini(1,nivel)
  var breve=a.id!=piloto and (v.size()>54000 or nivel0==0 or (nivel0==1 and a.p.distance_squared_to(yo)>225.) or a.p.distance_squared_to(yo)>2450.)
  if breve:presagio(m,a.tipo,p(q,m.suelo(q)+.093),p(a.p,m.suelo(a.p)+.092),p(a.dir),a.canal+subpaso,t+subpaso/24.)
  else:preparando(m,a.tipo,p(q,m.suelo(q)+.093),p(a.p,m.suelo(a.p)+.092),p(a.dir),a.canal+subpaso,t+subpaso/24.)
  nivel=nivel0
 if not m.practica and absf(yo.distance_to(m.centro)-m.radio)<53 and m.radio>1:
  var angulo=(yo-m.centro).angle()
  var tramo=minf(PI,51./m.radio)
  for i in 36:
   var z=angulo+tramo*(i/18.-1.)
   var x=m.centro+Vector2.RIGHT.rotated(z)*m.radio
   var fin=m.centro+Vector2.RIGHT.rotated(z+tramo/18.)*m.radio
   var bajo=p(x,m.suelo(x)+.1);var alto=p(fin,m.suelo(fin)+.1)
   linea(bajo,alto,.1,Color("90faff"))
   if i%4==0:
    for b0 in 9:
     var ini=bajo+UP*b0*1.17+radial(z+1.57)*sin(t*5+i+b0*22.)*.53
     var fin0=bajo+UP*(b0+1)*1.17+radial(z+1.57)*sin(t*5+i+(b0+1)*22.)*.53
     linea(ini,fin0,.034,Color("6cebff",.65))
 for a in m.jugadores:
  if not a.vivo:continue
  var d2=a.p.distance_squared_to(yo)
  if d2>22500.:continue
  var omitir_ondas=presion>0 and d2>(45.*45. if presion==2 else 68.*68.)
  if omitir_ondas and not a.flight and a.imm<=0 and a.burn<=0 and a.lento<=0 and not (a.tipo==2 and a.esc>0 and t-a.ult<2.6) and m.fin<0:continue
  var o=p(a.p,m.altura(a)+.026)
  var col=Color(m.COLORES[a.tipo])
  if a.flight:
   var cola=p(-a.dir)
   for g in [-1.,1.]:
    var base=o+UP*1.067+g*cola.cross(UP)*.85
    for i in 9:
     var d=cola*.56-UP*.08;var despl=UP*(.076*sin(3.6*t+i*.5))
     linea(base+d*i+despl,base+d*(i+1)+despl,.05-i*.005,Color(col,.9-i*.093))
   continue
  var xz=Vector2(a.p.x,-a.p.y)
  if not omitir_ondas and m.plano(xz,m.agua,401,10.)>m.plano(xz,m.hts,801,5.)+.025:
   for idx in 3:
    var f=fposmod(t*1.12+idx*.333,1.)
    anillo(o,.3+f*.9,.043*(1.-f),Color("ccfbff",.94*(1.-f)),idx*1.77+t*.35,5.37,0.,25)
   for idx in 8:
    var f=fposmod(t*2.14+idx*.216,1.)
    var z=radial(idx*2.39)*(.34+f*.46)
    joya(o+z+UP*sin(f*PI)*(.059+.032*a.vel),.024,.047,Color("cbf9ff",1.-f))
  if a.imm>0:
   for k in 7:linea(o+UP*(.16+.19*k),o-p(a.dir)*1.55+UP*(.16+.18*k),.016,Color(col,.65))
  if a.burn>0:
   for k in 7:
    var f=fposmod(2*t+k*.17,1.)
    joya(o+UP*(.19+f)+radial(k*2.45)*.46,.042,.093,Color("fa83ff",1.-f))
  if a.lento>0:
   for k in 8:joya(o+radial(t+k*TAU/8)*.45,.069,.26,Color("aaffff"))
  if a.tipo==2 and a.esc>0 and t-a.ult<2.6:
   aura(o+UP*.91,t*.91,1.17,Color("99fcff",.54))
  if m.fin>=0:aro(o,1.+sin(t*3)*.14,.044,Color("fedd70"))
 for k in range(m.pulsos.size()-1,-1,-1):
  var e=m.pulsos[k];var edad=(m.tick-e[0]+subpaso)/24.
  if edad>2.26:break
  var u=edad/e[7]
  if u>=1:continue
  var id=e[1]%7;var a=m.jugadores[e[1]];var tipo=e[2]
  var c1=Color(m.COLORES[id]);var c2=Color(m.ACENTO[id])
  var alfa=1.-smoothstep(.44,.998,u)
  var col=Color(c1,alfa);var luz=Color(c1.lerp(Color.WHITE,.86),alfa)
  var o2=Vector2(e[3],e[4]);var b2=Vector2(e[5],e[6])
  if minf(yo.distance_squared_to(o2),yo.distance_squared_to(b2))>12100.:continue
  if presion>0 and tipo=="pisada" and yo.distance_squared_to(o2)>26.*26.:continue
  var o=p(o2,m.suelo(o2)+.092);var b=p(b2,m.suelo(b2)+.107)
  var d=(b-o).normalized();var cost=d.cross(UP)
  if tipo in ["impulso","pisada"]:
   var agua=m.plano(Vector2(o.x,-o.z),m.agua,401,10.)>m.plano(Vector2(o.x,-o.z),m.hts,801,5.)+.02
   var color=Color("a2fcff" if agua else ("fff2c7" if tipo=="pisada" else "c7f9ff"),alfa*.82)
   var huella=.88 if tipo=="pisada" else .61
   var centro=o-UP*.052
   aro(centro,.13+huella*sqrt(u),.049*alfa,color)
   for q in 14:
    var dir=radial(2.399*q)
    var r=.2+(.54+.032*q)*huella*u
    var pt=centro+dir*r+UP*(sin(PI*u)*(.06+.035*(q%5))+.018)
    joya(pt,.024*alfa,.054*alfa,color)
    if q%2==0:linea(pt,pt-dir*.114*alfa+UP*(.1+.04*(q%3))*alfa,.014*alfa,Color(c1,alfa))
  elif tipo in ["hit","ko","aterrizaje"]:
   var z=1.75 if tipo=="ko" else 1.
   var src=o+UP*(.89 if tipo=="hit" else .061)
   if tipo=="ko":aro(o,2.5*u,.09*alfa,Color("ffd36b",alfa))
   if tipo=="ko":
    for j in 35:
     var fase=clampf((u-.32-numero(j)*.21)*2.,0.,1.)
     var ala=sin(PI*fase)
     var pt=o+radial(j*2.4+u*3.)*(.3+numero(j)*.74)+UP*(.12+fase*3.21)
     joya(pt,.075*ala,.127*ala,Color(BL if j%2 else c1,ala))
     linea(pt,pt-UP*.5*ala,.026,Color(c1,ala))
   for j in (12 if tipo=="hit" else 24):
    var dir=radial(j*2.4+e[9],sin(j*17.)*.96 if tipo=="hit" else absf(sin(j*447.))*1.7).normalized()
    var fin=src+dir*(.16+sqrt(u)*z)-UP*(.44*u*u)
    linea(fin,fin-dir*(1.-u)*.31,.028*alfa,luz if j%2 else col)
   if u<.34:joya(src,.19*(1-u),.39*(1.-u),Color("fff27c"))
  elif tipo=="bloqueo":
   for j in 12:
    var q=b+UP*.91+radial(TAU*j/12.,sin(j*13.))*.46*sqrt(u)
    joya(q,.044*alfa,.088*alfa,Color("94faff"))
  elif tipo in ["tiro","rayo"]:
   var x=o+UP*.89+d*1.02+cost*.12
   if tipo=="tiro":
    var pos0=Origen.BOCA[id][int(e[8])]
    var frente0=Vector3(b.x-o.x,0.,b.z-o.z).normalized()
    var derecha0=UP.cross(frente0)
    var boca0=(derecha0*pos0[0]+UP*pos0[1]+frente0*pos0[2])*m.Arsenal.ESCALA[id]
    if a.postura>0:boca0+=(frente0*[0.,.02,.181][a.postura]-UP*[0.,.36,.935][a.postura])*m.Arsenal.ESCALA[id]
    x=o+UP*(a.air+(.018 if a.enCasa else -.042))+boca0
   var dst=b+UP*.816
   if e.size()>10 and e[10]!=null:dst.y=e[10]
   var vel=1.-u
   var marca=Color(m.CAT.COLOR[int(e[8])%15],vel)
   if e[8]!=14:linea(x,dst,.038*vel,marca)
   if e[8]==10:
    for i in 2:
     var ultimo=x
     for h in 16:
      var sig=x.lerp(dst,(h+1)/16.)+(UP*sin(5.*u+h*.8+i*PI)+cost*cos(5.*u+h*.8+i*PI))*.095
      linea(ultimo,sig,.017*vel,marca);ultimo=sig
   elif e[8]==14:
    var lengua=x.lerp(dst,minf(1.,4.5/x.distance_to(dst)))
    for h in 46:
     var s0=fposmod(u*.92+h*.237,1.);var pt=x.lerp(lengua,s0)+UP*(absf(sin(h*2.61))*s0*.54-.09)+cost*sin(h*1.96)*s0*.42
     var tam=.078+.2*sqrt(s0)
     joya(pt,tam,tam*1.47,Color(["ff5620","ff9922","ffe856"][h%3],vel*(1.-s0*.82)))
    for h in 12:
     var s0=fposmod(u+h*.083,1.);var ascua=x.lerp(dst,s0)+UP*s0*.4
     linea(ascua,ascua+d*.17,.021,Color("ff8420",vel))
   elif e[8]==9:linea(x.lerp(dst,u),x.lerp(dst,u)+d*.57,.049,Color("afff70",vel))
   elif e[8]==13:joya(x.lerp(dst,u)+UP*sin(PI*u)*.72,.23,.25,marca)
   if e[8]==1:
    for g in 6:linea(x,dst+(cost*cos(g*1.047)+UP*sin(g*1.047))*minf(.86,x.distance_to(dst)*.07),.013*vel,marca)
   if e[8]==6:joya(x.lerp(dst,u),.163,.24,marca)
   if e[8]!=14:linea(x,x.lerp(dst,minf(1.,u*4.5)),.012,Color("ffffff",vel))
   for j in 7:
    var pos=x+cost*(cos(.898*j)*.153)+UP*(sin(.898*j)*.153)
    tri(x,pos,x+d*vel*(.36+.33*absf(cos(j*3.6))),Color("ffcf61",vel))
   joya(x,.163*vel,.23*vel,Color("fffdd0"))
   if tipo=="rayo":joya(x.lerp(dst,u),.19,.31,col)
  elif tipo=="onda":
   o=b
   aro(o,.42+u*3.2,.082*alfa,Color("d774ff",alfa))
   for j in 18:
    var r=radial(j*2.399)
    linea(o+r*u*2.,o+r*u*2.5+UP*alfa,.042*alfa,Color("fedfff",alfa))
  elif tipo=="guante":
   var lado=cost*(1. if e[8] else -1.)
   for i in 5:
    var inicio=o+UP*(.9+i*.042)+lado*(.3+.05*i)
    linea(inicio.lerp(b+UP, u),inicio.lerp(b+UP,minf(1.,u+.47)),.018*alfa,Color("fff4b6",alfa))
  elif tipo in ["loot","cura"]:
   var cc=Color("5ffab9" if tipo=="cura" else "ffe787",alfa)
   aro(o,.38+u*.58,.041,cc)
   for j in 12:
    var ptr=o+radial(j*2.4+t*.41)*.56+UP*(.11+1.43*fposmod(u+j*.377,1.))
    linea(ptr-UP*.071,ptr+UP*.071,.019,cc)
    var v0=radial(j*2.4+1.57+t*.41)*.064;linea(ptr-v0,ptr+v0,.017,cc)
  elif tipo=="corte":
   var ang=atan2(d.z,d.x)
   var ini=o+UP*1.04
   for k0 in 28:
    var z=k0/28.;var ya=ang+(z-.5)*2.91+(u-.31)*2.1
    var dir=radial(ya);var q=ini+dir*(1.34+.66*u)+UP*(.57-z)
    var r=ini+radial(ya+.109)*(1.34+.66*u)+UP*(.534-z)
    quad(q,r,r-dir*.41*sin(PI*z),q-dir*.41*sin(PI*z),Color(c1,.72*alfa))
    linea(q,r,.034*sin(PI*z),luz)
  elif tipo=="carga":antes(id,p(a.p,m.suelo(a.p)+.092),p(a.dir),u)
  elif tipo=="magia":
   var nivel0=nivel
   if e[1]!=piloto:nivel=0 if minf(yo.distance_squared_to(o2),yo.distance_squared_to(b2))>1600 or v.size()>92000 else mini(nivel,1)
   var dist2=minf(yo.distance_squared_to(o2),yo.distance_squared_to(b2))
   if e[1]!=piloto and (v.size()>68000 or nivel0==0 or (nivel0==1 and (dist2>225. or v.size()>40000)) or dist2>2450.):impacto_breve(m,id,o,b,u,e[8])
   else:
    if id==4 and nivel==0:loto_ligero(m,o,b,u,e[8])
    else:liberar_amplio(id,o,b,u,e[8],m)
    if id==4 and dist2<625.:brote(m,b,u,e[8])
   nivel=nivel0
  elif tipo=="fractura":romper(o,u,Color(BORDE[id]))
  elif tipo=="respuesta":contra(o,p(a.dir),u,Color(BORDE[id]))
  elif tipo=="rescate":
   anillo(o+UP*u*1.83,.74,.048,Color("62ffb4",alfa),t,TAU,0.,32)
   for j in 9:
    var pt=o+radial(TAU*j/9.+t)*.74+UP*(.07+u*1.92)
    joya(pt,.043*alfa,.151*alfa,Color("91ffdc",alfa))
 residuo(m,piloto)

# Reutiliza la malla de efectos del combate. El instante del impacto es el
# de Pulso.guardar, tanto con toque corto como con poder cargado.
func brote(m,b,u,pasos):
 var impacto=GOLPE[4] if pasos>=18 else 0.
 var t=(u-impacto)*2.25
 if t<0. or t>1.38 or u>=1.:return
 var radio=minf(4.4,Pulso.radio(pasos))
 var luz=1.-smoothstep(.38,.97,t)
 var fase=1.-pow(1.-clampf(t*2.,0.,1.),3.)
 var e=ejes(Vector3.FORWARD)
 if luz>.001:
  for i in (6 if nivel==0 else 9):
   var a=i*2.39996
   var anterior=b
   for j in range(1,6):
    var z=j*.2
    var q=b+radial(a+.27*sin(i+4.2*z))*radio*z*fase
    q.y=m.suelo(Vector2(q.x,q.z))+.043
    var w=(1.-.78*z)*(.022+.061*luz)
    linea(anterior,q,w*2.,Color("6efc76",.32*luz))
    linea(anterior,q,w,Color("fffba2",luz))
    anterior=q
 for i in (19 if nivel==0 else 34):
  var azar=numero(i+17)
  var f=(t-.115*numero(i+30))/(.79+.47*azar)
  if f<=0. or f>=1.:continue
  var d=radial(i*2.39996)
  var lado=d.cross(UP)
  var alto=1.2+2.28*azar
  var q=b+d*radio*(.095+f*(.48+.33*numero(i+47)))+lado*.21*sin(7.*f+i)
  var forma=4.*f*(1.-f)
  q.y=m.suelo(Vector2(q.x,q.z))+.115+alto*forma
  var k=smoothstep(0.,.09,f)*(1.-smoothstep(.59,1.,f))*(1.-smoothstep(.91,1.,u))
  var tin=Color("dafa59" if i%3 else "66ed99",k)
  if i%3==1:
   fulgor(q,e[0],e[1],.087+.132*absf(sin(f*8.+i)),Color("ffdc60"),k)
  else:
   var tallo=(e[0]*cos(5.*f+i)+e[1]*sin(5.*f+i))*.149*k
   var hoja=tallo.cross(vista.normalized())*.42
   var centro=q+vista*.028
   tri(q-tallo,q+hoja,centro,tin)
   tri(centro,q+hoja,q+tallo,tin)
   tri(q-tallo,q-hoja,q+tallo,Color("fffca6",k))
   if i%2==0:
    var cola=q-d*.24-UP*(.51*(1.-2.*f))
    linea(q,cola,.016*k,Color("fffca6",.81*k))

# En móvil básico, la flor se abre sobre el lugar real de impacto. El límite
# del poder conserva el radio físico, incluso al cargar al máximo.
func loto_ligero(m,o,b,u,pasos):
 var golpe=GOLPE[4] if pasos>=18 else 0.
 var t=(u-golpe)/(1.-golpe)
 var r=Pulso.radio(pasos)
 var k=1.-smoothstep(.57,1.,t)
 alcance(m,b,4,r,u,Color("98ed76"),k)
 var e=ejes(Vector3.FORWARD)
 if t<0.:
  var f=u/golpe
  var q=o.lerp(b,f)+UP*(1.24*(1.-f)+2.6*sin(f*PI))
  fulgor(q,e[0],e[1],.62,Color("ffea57"),1.)
  for i in 5:
   var v=maxf(0.,f-.031*(i+1))
   var p0=o.lerp(b,v)+UP*(1.24*(1.-v)+2.6*sin(v*PI))
   linea(p0,q,.038,Color("9aff99",.8-i*.12));q=p0
  return
 var dif=minf(1.5,r*.49)
 var abre=smoothstep(0.,.32,t)
 var centro=b+UP*.12
 for j in 12:
  var dir=radial(j*2.39996+.58*t)
  var cost=dir.cross(UP)
  var a=(.46 if j%2 else .83)
  var punta=centro+(dir*dif*(.34+abre*1.09)+UP*(2.43-1.18*abre))*a*k
  var medio=centro.lerp(punta,.57)-UP*.17*abre
  var d=cost*dif*.24*k
  var base=Color("2fd996",.83*k);var borde=Color("bbf943",.47*k)
  var flor=Color("fffaab",k)
  grad(centro,medio-d,medio,base,borde,flor)
  grad(medio-d,punta,medio,borde,flor,flor)
  grad(centro,medio,medio+d,base,flor,borde)
  grad(medio,punta,medio+d,flor,flor,borde)
  linea(medio+d,punta,.014*k,flor)
  if j%3==0:fulgor(punta,e[0],e[1],.12+.17*abre,Color("f7f678"),k)
 fulgor(centro+UP*.72,e[0],e[1],1.16*(1.-abre)+.26,Color("ffe773"),k)
