extends RefCounted
# El ave existe fuera de la lista de combatientes. No da bajas ni cuenta para la victoria.
enum {DORMIDA, PATRULLA, ACECHO, ATAQUE, RETIRADA}
const VIDA=180.
const UMBRAL=27.
const MINIMO=20.
const RADIO=3.65
const DURACION=84
const IMPACTO=44
const ID_AVE=-2
var estado=DORMIDA
var ruta=[]
var tramo=0
var objetivo=-1
var hp=VIDA
var p=Vector2.ZERO
var y=0.
var rumbo=Vector2.RIGHT
var ancla=Vector2.ZERO
var marca=Vector2.ZERO
var turno=0
var edad=0
var luz=0.
var receso={}
var ensayo=false
var ultimo=-1
var origen=Vector2.ZERO
var ataques=0
var retiradas=0

func estado_nuevo(e):
 estado=e;edad=0;turno=0

func iniciar(c):
 if c.practica or c.cerco:return
 # Ocho pueblos y dos cruces del interior. El punto de partida cambia con la semilla.
 for i in c.mapa.towns.size():
  var v=c.mapa.towns[(i+c.semilla)%c.mapa.towns.size()]
  ruta.append(Vector2(v.x,-v.y))
  if i in [2,6]:ruta.append(Vector2(185,-140) if i==2 else Vector2(-194,224))
 p=ruta[-1];y=c.suelo(p)+39.;rumbo=p.direction_to(ruta[0])
 estado_nuevo(PATRULLA)

func probar(c,a):
 ensayo=true
 # El jugador tiene una zona despejada delante y el tiempo de vuelo para apuntar.
 ruta=[a.p+Vector2(380,-120),a.p+Vector2(-450,80)]
 p=a.p+a.dir*50.;y=c.suelo(a.p)+14.;rumbo=-a.dir
 estado_nuevo(PATRULLA)

func habil(a):
 return a.vivo and not a.caido and not a.flight and not a.enCasa and not a.fuera and a.hp>MINIMO and a.salvando<0

func viajar(c,q,altura,vel):
 var dir=p.direction_to(q)
 if dir!=Vector2.ZERO:rumbo=rumbo.rotated(clampf(rumbo.angle_to(dir),-.12,.12))
 p=p.move_toward(q,vel*c.DT)
 y=maxf(c.suelo(p)+4.2,move_toward(y,altura,34.*c.DT))

func retirarse(c):
 if estado not in [ACECHO,ATAQUE]:return
 var a=c.jugadores[objetivo]
 receso[objetivo]=c.tick+24*48
 c.registrar(a,"retirada_ave",-1,hp)
 if a.vivo and not a.caido:c.cartel(a,"Ala Azul se retira",1.8)
 ultimo=objetivo;objetivo=-1;retiradas+=1
 origen=p;estado_nuevo(RETIRADA)

func herir(c,a,cantidad):
 if estado not in [PATRULLA,ACECHO,ATAQUE] or cantidad<=0. or c.fin>=0.:return
 var antes=hp
 hp=maxf(UMBRAL,hp-cantidad)
 luz=.17;a.acierto=c.tick;a.marcador=antes-hp;a.critico=false
 c.registrar(a,"herida_ave",-1,antes-hp)
 if hp<=UMBRAL:
  if estado==PATRULLA:objetivo=a.id;estado_nuevo(ACECHO)
  retirarse(c)

func apuntar(c,a,cam,normal,res):
 if estado not in [PATRULLA,ACECHO,ATAQUE]:return
 var delta=Vector3(p.x,y,p.y)-cam
 var t=delta.dot(normal)
 if t<=0. or t>a.p.distance_to(Vector2(cam.x,cam.z))+res.dist+2.:return
 var dif=delta-normal*t
 var eje=Vector2(dif.x,dif.z)
 # El pecho y la raíz de las alas forman la superficie vulnerable.
 if pow(eje.dot(rumbo.orthogonal())/3.85,2)+pow(eje.dot(rumbo)/1.8,2)+pow(dif.y/2.65,2)>1.:return
 var d=p.distance_to(a.p)
 if d>=res.dist or not c.linea_tiro(a,p,y):return
 res.dist=d;res.dir=a.p.direction_to(p);res.altura=y;res.id=ID_AVE;res.cabeza=false

func atacar(c,a):
 if not habil(a) or a.imm>0. or a.p.distance_to(marca)>RADIO:return
 if c.en_linea(a.p,p)[0]!=null or not c.linea_tiro(a,p,y):return
 # Se descuenta primero el escudo. Este daño nunca pasa por el flujo de derribo.
 var golpe=28.
 var defensa=minf(golpe,a.esc)
 var real=minf(golpe-defensa,maxf(0.,a.hp-MINIMO))
 a.esc-=defensa;a.hp-=real
 a.rx=.21;a.ultimo=c.reloj
 c.registrar(a,"escarcha_ave",-1,real+defensa)
 c.cartel(a,"Escarcha   −%d"%roundi(real+defensa),.86)

func paso(c):
 if estado==DORMIDA:return
 if c.fin>=0.:estado_nuevo(DORMIDA);objetivo=-1;return
 edad+=1;luz=maxf(0.,luz-c.DT)
 if estado==RETIRADA:
  hp=minf(VIDA,hp+VIDA*c.DT/7.)
  var destino=ruta[tramo]
  if destino.distance_to(p)<36.:tramo=(tramo+1)%ruta.size();destino=ruta[tramo]
  viajar(c,destino,c.suelo(p)+47.,39.)
  if edad>=24*8 and hp>=VIDA:
   hp=VIDA
   if ensayo:
    estado_nuevo(DORMIDA)
    c.cartel(c.jugadores[ultimo],"Ala Azul recuperada   ·   Vuelve al puerto para repetir",4.)
   else:estado_nuevo(PATRULLA)
  return
 if estado==PATRULLA:
  if p.distance_to(ruta[tramo])<7.:tramo=(tramo+1)%ruta.size()
  viajar(c,ruta[tramo],c.suelo(p)+36.+4.*sin(c.reloj*.8),32.)
  if c.tick%6!=0 or (not ensayo and c.tick<24*9):return
  var cerca=135.*135.
  for h in c.jugadores:
   if not habil(h) or c.tick<receso.get(h.id,0) or c.reloj-h.revivido<5.:continue
   var d=p.distance_squared_to(h.p)
   if d<cerca:cerca=d;objetivo=h.id
  if objetivo<0:return
  var b=c.jugadores[objetivo]
  ancla=b.p.direction_to(p)
  if ancla==Vector2.ZERO:ancla=b.dir
  estado_nuevo(ACECHO);c.registrar(b,"avistamiento_ave")
  c.cartel(b,"Ala Azul te sigue   ·   Busca cobertura",1.6)
  return
 var a=c.jugadores[objetivo]
 if not habil(a) or a.p.distance_to(p)>165.:
  retirarse(c);return
 var rumbo_ataque=ancla.rotated(sin(edad*.021)*.29 if estado==ATAQUE else 0.)
 var pos=a.p+rumbo_ataque*17.
 var alt=maxf(c.suelo(a.p)+5.35,c.suelo(pos)+4.35)
 if estado==ACECHO:
  viajar(c,pos,alt,28.)
  if edad>24*7:retirarse(c);return
  if p.distance_to(pos)<1. and absf(y-alt)<1.:
   estado_nuevo(ATAQUE);ataques+=1;rumbo=p.direction_to(a.p)
   marca=a.p
  return
 viajar(c,pos,alt,12.)
 rumbo=p.direction_to(a.p)
 turno=(edad-1)%DURACION
 if turno<=12:marca=a.p
 if turno==IMPACTO:
  atacar(c,a)
  if a.hp<=MINIMO:retirarse(c);return
 if edad>=3*DURACION or p.distance_to(a.p)>50.:retirarse(c)
