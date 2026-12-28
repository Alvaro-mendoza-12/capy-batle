extends RefCounted
const NOMBRES=["Saludo","Aplausos","Ritmo","Reverencia","Avistar","Corazón","Héroe","A volar"]
const RUTA="user://gestos_aurora.cfg"
var activa=false
var editar=false
var selector=-1
var ruedas=[]
var colas={}
func _init():
 var f=ConfigFile.new();f.load(RUTA)
 for i in 7:
  var base=[0,-1,-1,-1,-1,-1,-1,-1]
  var r=f.get_value("ruedas",str(i),base)
  if not r is Array or r.size()!=8 or not r.all(func(z):return z is int and z>=-1 and z<8) or 0 not in r:r=base
  ruedas.append(r)
func salvar():
 var f=ConfigFile.new()
 for i in 7:f.set_value("ruedas",str(i),ruedas[i])
 f.save(RUTA)
func abrir():
 activa=true;editar=false;selector=-1
func elegir(s,j):
 var a=s.c.jugadores[s.piloto];var r=ruedas[a.tipo]
 if j<0:activa=false;return
 if j==8:editar=not editar;selector=-1;return
 if j==9:
  if selector>=0 and r[selector]!=0:r[selector]=-1
  selector=-1
 elif selector!=-1:
  var antes=r.find(j)
  if antes>=0:r[antes]=r[selector]
  elif r[selector]==0:return
  r[selector]=j;selector=-1;editar=false
 elif r[j]==-1 or editar:selector=j;return
 else:
  activa=false;a.emote=r[j];s.activar("gesto");return
 if not s.pruebas_ui:salvar()
func opcion(p):
 if Rect2(548,308,184,97).has_point(p):return -1
 if Rect2(531,614,218,53).has_point(p):return 9 if selector>=0 else 8
 var v=p-Vector2(640,346)
 if v.length()<94. or v.length()>256.:return -1
 return posmod(roundi((v.angle()+PI/2.)*8./TAU),8)
func pintar(ui,a):
 ui.cmd.clear();ui.partes.clear()
 ui.rect(0,0,1280,720,"0314268a")
 ui.placa(436,30,408,46,"0d2337e8")
 ui.txt(640,60,("ELIGE UN GESTO" if selector>=0 else "ELIGE UNA CASILLA" if editar else "GESTOS"),21,ui.oro)
 ui.cir(640,346,252,"05172be9");ui.cir(640,346,250,"87dddf",2.)
 ui.cir(640,346,96,"18354d");ui.cir(640,346,96,"ffd785",2.)
 ui.txt(640,350,"Cerrar",22,ui.blanco)
 ui.txt(640,378,"J   /   Esc",14,ui.agua)
 var r=ruedas[a.tipo]
 for i in 8:
  var v=Vector2.UP.rotated((i+.5)*TAU/8.)
  ui.li(640+97*v.x,346+97*v.y,640+249*v.x,346+249*v.y,"456581",1.6)
  var u=Vector2.UP.rotated(i*TAU/8.)
  var x=640+u.x*172;var y=346+u.y*172
  var k=i if selector>=0 else r[i];var co=ui.oro if k>=0 else "8aa7ba"
  if k>=0:
   ui.cir(x,y-26,8,co);ui.li(x,y-15,x,y+7,co,4.)
   for sig in [-1,1]:
    var w=[-25,-9,8,0,-26,-18,3,-14][k]
    var dx=([24,5,22,15,8,7,18,32][k] if sig==1 or k!=0 else 16)
    ui.li(x,y-12,x+sig*dx,y+(w if sig==1 or k!=0 else 3),co,4.)
    ui.li(x,y+7,x+sig*12,y+18,co,4.)
  else:ui.txt(x,y,"+",31,co)
  ui.txt(x,y+39,NOMBRES[k] if k>=0 else "Añadir",16,ui.blanco if k>=0 else co)
 ui.placa(531,614,218,53,"0c2137ef")
 ui.txt(640,648,("Vaciar" if r[selector]!=0 else "Conservar saludo") if selector>=0 else "Listo" if editar else "Organizar",18,ui.agua)
func girar(b,n,x,y,z):
 b.apoyo.girar(b.sk,n,Vector3(x,y,z))
func pose(c,a,b,t):
 var k=a.emote;var f=a.f;var q=sin(f*TAU*3.);var u=sin(f*PI);var v=sin(TAU*f)
 var w=smoothstep(.0,.146,f)*(1.-smoothstep(.78,1.,f))
 if a.acto=="gesto":
  for lado in [".D",".I"]:
   var sig=1 if lado==".I" else -1
   var ax=0.;var az=0.;var ay=0.;var codo=0.
   match k:
    1:ax=.92;az=.15*sig;ay=-(.24+.22*q)*sig;codo=.66
    2:ax=.46+.38*q*sig;az=(.45+.33*q)*sig;codo=.32
    3:ax=.22;az=.09*sig;codo=.18
    4:ax=1.28 if sig>0 else .27;az=.18*sig;codo=1.16 if sig>0 else .23
    5:ax=1.06;az=.44*sig;ay=-sig*.2;codo=1.07
    6:ax=1.62 if sig<0 else .08;az=.52*sig;codo=.49
    7:ax=.4;az=(1.15+.4*q)*sig;codo=.19
   if k>0:
    girar(b,"Brazo"+lado,ax*w,ay*w,az*w)
    girar(b,"Antebrazo"+lado,codo*w,0.,0.)
  if k==2:girar(b,"Lumbar",.12*u,.4*q*w,.22*q*w)
  if k==3:girar(b,"Lumbar",.79*w,0.,0.)
  if k==4:girar(b,"Pecho",.17*w,.52*v,0.)
  if k in [5,7]:girar(b,"Cabeza",-.18*w,0.,.19*v)
  if k in [2,6,7]:b.n.position.y+=absf(q)*.123*w
 if a.tipo in [4,6] and a.vivo:
  var id=b.sk.get_instance_id()
  if not colas.has(id) or t<colas[id].prev or t-colas[id].prev>.31:
   colas[id]={prev=t,ang=b.n.rotation.y,vel=0.,fase=t*3.7,rebote=0.,der=0.,alegre=0.}
  var cola=colas[id];var dt=clampf(t-cola.prev,0.,.085)
  var giro=wrapf(b.n.rotation.y-cola.ang,-PI,PI)
  cola.ang=b.n.rotation.y;cola.prev=t
  cola.vel=lerpf(cola.vel,clampf(a.vel/5.,0.,1.),1.-exp(-5.*dt))
  cola.alegre=lerpf(cola.alegre,1. if a.acto=="gesto" or c.fin>=0. else 0.,1.-exp(-9.*dt))
  cola.fase+=dt*(3.35+3.62*cola.vel+2.34*cola.alegre)
  cola.der=clampf(cola.der-giro*2.6,-3.,3.)
  for j in 4:
   cola.der-=dt*.25*(cola.rebote*71.+cola.der*9.)
   cola.rebote=clampf(cola.rebote+cola.der*dt*.25,-.27,.27)
  for i in 4:
   var n="Cola" if i==0 else "Cola"+str(i+1)
   if not b.apoyo.huesos.has(n):continue
   var ang=cola.fase-i*.57
   var intensidad=(.096+.042*cola.vel+.117*cola.alegre)*(.69+.123*i)
   if a.caido:intensidad*=.21
   girar(b,n,.067*cos(ang*1.24)-a.air*.09-.09*cola.alegre,intensidad*sin(ang)+cola.rebote*(.34+i*.18)+b.apoyo.balance*.27,.056*sin(ang*.72))
 if a.vivo and not a.caido and c.fin<0.:
  var tensar=clampf(a.canal/240.,0.,1.)
  var soltar=smoothstep(.4,.5,f)*(1.-smoothstep(.59,.94,f)) if a.acto=="especial" else 0.
  var sesgo=[-.17,.29,-.2,.21,-.34,.32,.27][a.tipo]
  if tensar+soltar>0.:
   girar(b,"Lumbar",.08*tensar-.1*soltar,sesgo*(tensar-soltar),.038*tensar)
   girar(b,"Pecho",-.13*tensar+.17*soltar,-sesgo*.45*tensar,.035*sin(t*6.)*tensar)
   girar(b,"Cabeza",.084*tensar-.14*soltar,-sesgo*.52*tensar,.067*soltar)
  if a.acto=="gesto":
   girar(b,"Cuello",-.07*u+.061*q*w,.19*v*w,.08*q*w)
   if not k:
    girar(b,"Pecho",-.06*u,.16*v,.084*q*w)
    girar(b,"Antebrazo.I",.23*q*w,0.,-.23*v*w)
 var raiz=b.sk.find_bone("Raiz")
 b.sk.set_bone_pose_scale(raiz,Vector3.ONE)
 if not a.vivo and a.id not in c.liga.ganadores:
  var d=t-a.muerte
  var sacudida=sin(PI*clampf(d/.42,0.,1.))
  var rinde=smoothstep(.23,.82,d)
  girar(b,"Lumbar",-.25*sacudida+.14*rinde,-.38*sacudida,.09*rinde)
  girar(b,"Brazo.I",.41*sacudida-.09*rinde,.1*rinde,.29*sacudida)
  girar(b,"Brazo.D",-.21*sacudida,0.,-.25*sacudida)
  var escala=1.-.9997*smoothstep(1.15,1.94,d)
  b.sk.set_bone_pose_scale(raiz,Vector3.ONE*escala)
  girar(b,"Cuello",.19*smoothstep(.16,.64,d),.16*sin(minf(d,1.6)*1.9),.1)
  girar(b,"Pecho",.12*exp(-d*2.4)*sin(12.*d),0.,.18*sin(PI*clampf(d,0,1)))
 elif a.caido:
  var apoyo=sin(PI*clampf((t-a.caida)/.79,0.,1.))
  girar(b,"Lumbar",.34*apoyo,-.23*apoyo,.12*apoyo)
  girar(b,"Brazo.I",.14+.57*apoyo,.18,.04)
  girar(b,"Antebrazo.I",-.28*apoyo,0.,0.)
  girar(b,"Pecho",.057*sin(t*6.),0.,.059)
  girar(b,"Cabeza",.13+.089*sin(t*5.),0.,0.)
 elif a.salvando>=0:girar(b,"Lumbar",.42,0.,0.)
