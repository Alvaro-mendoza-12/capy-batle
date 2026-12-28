extends RefCounted
# Coordenadas de arena en metros. Todos los participantes usan el mismo reloj.
const NOMBRES=["Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro"]
const BASE=["Filo de marea","Martillazo","Embate polar","Chispa astral","Flecha del bosque","Disco de luz","Golpe de ancla"]
const PODER=["Marea celeste","Sol de obsidiana","Catedral de hielo","Corona del ocaso","Loto del alba","Fénix carmesí","Rey del abismo"]
const COLORES=["32efff","ff601f","77baff","e172ff","92fa51","ff669d","ffad37"]
const ACENTO=["0a7eff","ffdc36","d7ffff","9227ff","16d581","fff473","ff4c23"]
const FUERZA=[22,27,19,20,17,18,24]
const RANGO=[2.64,2.52,2.55,7.9,9.6,6.7,3.1]
const PODER_F=[39,43,24,32,15,21,36]
const PODER_R=[3.95,4.65,4.15,6.4,9.9,5.5,7.6]
const TIEMPOS=[.735,.92,.78,.82,.66,.685,.85]
const CARGA=[4.4,5.1,5.35,4.95,4.8,4.5,4.6]
const ESCALA=[.611,.633,.574,.54,.596,.525,.63]
const ARENAS=[5,3,2,0]
const RETOS=[[0,1],[2,3],[4,5],[6,0]]
const RADIO=4.92
var reloj:=0.
var fin:=-1.
var ganador:=-1
var luchadores=[]
var rastros=[]
var eventos=[]
var pendientes=[]
var golpes=[]
var serial:=0

func unidad(k:int,lado:float):
 return {id=k,p=Vector2(3.49*lado,.23*lado),dir=Vector2(-lado,0),imp=Vector2.ZERO,
  hp=100.0,bar=0.,btime=0.,slow=0.,res=0.,burn=0.,dot=0.,act=0,u=0.,dur=1.,cast=false,block=false,
  cd=[0.,0.,0.,0.,0.],ev=0.,ouch=0.,mask=0.,tag="",clip=5,frame=0.,life=0.,dash=Vector2.ZERO,speed=0.}
func iniciar(a:int,b:int):
 reloj=0.;fin=-1.;ganador=-1;serial=0
 luchadores=[unidad(a,-1.),unidad(b,1.)]
 rastros=[];eventos=[];pendientes=[];golpes=[]

func efecto(tipo:String,j:int,a:Vector2,b:Vector2,tiempo:float,radio=1.,valor=0):
 serial+=1
 rastros.append({fx=tipo,j=j,k=luchadores[j].id,a=a,b=b,d=tiempo,t=0.,r=radio,v=valor,s=serial})
func registrar(tipo:String,j:int,dato=0):
 eventos.append([snappedf(reloj,.0001),tipo,j,dato])
func golpe(j:int,cantidad:float,clase:String,origen:Vector2,empuje:float):
 var a=luchadores[j];var b=luchadores[1-j]
 if fin>=0. or b.hp<=0.:return
 if b.ev>0. and clase!="quemadura":
  efecto("esquiva",1-j,b.p,b.p,.37)
  registrar("evasión",1-j)
  return
 var dir=(b.p-origen).normalized()
 if dir.length()<.1:dir=a.dir
 var cubre=bool(b.block and b.dir.dot(-dir)>.12 and clase!="quemadura")
 var bruto=maxi(1,roundi(cantidad*(.31 if cubre else 1.)))
 var absorbe=minf(b.bar,bruto)
 b.bar-=absorbe
 var perdido=minf(b.hp,bruto-absorbe)
 b.hp=maxf(0.,b.hp-perdido)
 if cubre or absorbe>0.:
  efecto("bloqueo",1-j,b.p,b.p+b.dir,.38,.9)
 b.imp+=dir*empuje*(.22 if cubre else 1.)
 b.ouch=.29 if not cubre and perdido>0 else .06
 efecto("impacto",j,b.p,b.p+dir,.36,1. if perdido>0 else .45,int(perdido))
 registrar(clase,j,int(perdido))
 golpes.append([reloj,j,int(perdido),int(b.hp),int(absorbe),cubre])
 if perdido>0. and not cubre:
  if clase=="especial":
   if a.id==2:b.slow=2.15
   if a.id==3:b.burn=1.69;b.dot=.51
   if a.id==4:b.slow=.74
   if a.id==6:b.imp=-dir*10.4
   if a.id in [4,5,6]:efecto("vinculo",j,a.p,b.p,.59,.85)
 if b.hp<=0:
  ganador=j;fin=reloj
  a.act=0;b.act=0;b.ev=0.;b.bar=0.
  pendientes.clear();efecto("cierre",j,b.p,b.p,.93,1.8)
  registrar("KO",j)
func lanzar(j:int,modo:int):
 var a=luchadores[j];var b=luchadores[1-j]
 var k=a.id;var dist=a.p.distance_to(b.p);var ataque=a.dir
 var ex=modo==2
 var radio=float(PODER_R[k] if ex else RANGO[k])
 var valor=float(PODER_F[k] if ex else FUERZA[k])
 var clase="especial" if ex else "básico"
 if modo==3:
  efecto("giro",j,a.p,a.p+ataque,.57,2.87)
  if dist<=2.87:golpe(j,19,"giro",a.p,5.)
  return
 if ex and k==2:
  a.btime=2.75;a.bar=28.;efecto("escudo",j,a.p,a.p,2.75,1.18)
 if (not ex and k in [3,4,5]) or (ex and k in [4,5,6]):
  var total=[1,1,1,1,3,2,1][k] if ex else 1
  for q in total:
   pendientes.append({j=j,espera=.133*q,o=a.p,d=ataque.rotated((q-(total-1)*.5)*.078),radio=radio,clase=clase,valor=valor,vel=13.5 if k==4 else 11.8,volado=0.,prev=a.p})
  return
 var zona=ex and k in [0,1,2,3]
 var objetivo=b.p if ex and k==3 and dist<=radio else a.p+ataque*minf(dist,radio)
 efecto(("poder" if ex else "corte"),j,a.p,objetivo,.81 if ex else .38,radio)
 if dist<=radio and (zona or (b.p-a.p).normalized().dot(ataque)>.08):
  golpe(j,valor,clase,a.p,5.94 if ex else 2.32)
func misil(dt:float):
 for p in pendientes.duplicate():
  if fin>=0 or not pendientes.has(p):continue
  p.espera-=dt
  if p.espera>0:continue
  var inc=minf(dt*p.vel,p.radio-p.volado)
  var siguiente=p.prev+p.d*inc
  var rival=luchadores[1-p.j]
  var cerca=Geometry2D.get_closest_point_to_segment(rival.p,p.prev,siguiente)
  var ok=cerca.distance_to(rival.p)<.667
  p.volado+=inc
  if ok or p.volado>=p.radio-.0001:
   pendientes.erase(p)
   if ok:golpe(p.j,p.valor,p.clase,p.o,2.75)
   elif p.radio>0:efecto("fallo",p.j,siguiente,siguiente,.21,.35)
  p.prev=siguiente
func preparar(j:int,cmd:int,m:Vector2):
 var a=luchadores[j]
 if a.act or cmd<=0 or cmd>4 or a.cd[cmd]>.0001:return
 var k=a.id
 a.act=cmd;a.u=0.;a.cast=false;a.block=false
 a.dur=[1.,TIEMPOS[k],1.18,.858,.534][cmd]
 a.cd[cmd]=[0.,a.dur+.06,CARGA[k],2.2,1.45][cmd]
 a.tag=["",BASE[k],PODER[k],"Giro 360°","Esquiva"][cmd];a.mask=a.dur+.21
 registrar(a.tag,j)
 if cmd==4:
  a.ev=.383
  a.dash=(m.normalized() if m.length()>.1 else Vector2(-a.dir.y,a.dir.x))
  efecto("estela",j,a.p,a.p+a.dash*1.84,.43,.52)
 if cmd==2:efecto("carga",j,a.p,a.p+a.dir,.52,1.)
func mover(j:int,dt:float,entrada:Array):
 var a=luchadores[j];var b=luchadores[1-j]
 var m:Vector2=entrada[0].limit_length(1.)
 var mirar=(b.p-a.p).normalized()
 if a.act==0 or (a.act!=4 and a.u<.303):
  a.dir=mirar if mirar.length()>.3 else a.dir
 for estado in ["slow","btime","ev","ouch","mask"]:
  a[estado]=maxf(0,a[estado]-dt)
 if a.btime<=0:a.bar=0.
 for l in range(1,5):a.cd[l]=maxf(0.,a.cd[l]-dt)
 if a.act and a.u>=1.:a.act=0
 a.block=entrada[2] and a.act==0
 preparar(j,entrada[1],m)
 var v=3.91 if not a.block else 1.63
 if a.slow>0:v*=.46
 if a.act:v*=.23 if a.act!=4 else 0.
 var vel=m*v
 if a.act:
  a.u+=dt/a.dur
  if a.act==4:vel+=a.dash*5.94*sin(PI*minf(1.,a.u))
  if a.act in [1,2] and a.u>.182 and a.u<.418 and a.id in [0,1,2,5,6]:
   vel+=a.dir*(3.35 if a.act==2 else 1.66)
 a.speed=vel.length()
 a.p+=(vel+a.imp)*dt
 a.imp*=exp(-5.7*dt)
func animar(j:int,dt:float):
 var a=luchadores[j]
 var anterior=a.clip;var avance=-1.
 if fin>=0:
  var lapse=reloj-fin
  a.clip=15 if ganador==j else 14
  avance=minf(1.,lapse/(1.67 if ganador==j else .935))
 elif a.act:
  a.clip=[0,6,10,11,12][a.act];avance=minf(1.,a.u)
 elif a.ouch>.09:
  a.clip=13;avance=clampf((.29-a.ouch)/.235,0.,1.)
 elif a.block:a.clip=5
 elif a.speed>1.8:a.clip=2
 elif a.speed>.23:a.clip=1
 else:a.clip=5
 if avance>=0:a.frame=avance
 else:a.frame=fposmod((a.frame if anterior==a.clip else 0.)+dt*(1.84 if a.clip==2 else (1.12 if a.clip==1 else .5)),1.)
func avanzar(dt:float,a:Array,b:Array):
 reloj+=dt
 for x in rastros:x.t+=dt
 rastros=rastros.filter(func(x):return x.t<x.d)
 if fin<0:
  mover(0,dt,a);mover(1,dt,b)
  var iz=luchadores[0];var de=luchadores[1];var sep=de.p-iz.p
  if sep.length()<1.33:
   var n=sep.normalized() if sep.length()>.001 else Vector2.RIGHT
   var corr=n*(1.33-sep.length())*.5
   iz.p-=corr;de.p+=corr
  for h in luchadores:h.p=h.p.limit_length(RADIO)
  for j in 2:
   var h=luchadores[j]
   if h.act and h.act!=4 and h.u>=.381 and not h.cast and fin<0:
    h.cast=true;lanzar(j,h.act)
   if h.burn>0:
    h.burn-=dt;h.dot-=dt
    if h.dot<=0:
     h.dot+=.51;golpe(1-j,4,"quemadura",luchadores[1-j].p,0.)
  misil(dt)
 else:
  for h in luchadores:
   h.p=(h.p+h.imp*dt).limit_length(RADIO)
   h.imp*=exp(-7*dt);h.mask=0.;h.block=false
   h.ouch=maxf(0.,h.ouch-dt);h.slow=0.;h.burn=0.;h.ev=0.
 # Proyección alterna si el borde impide separar los dos cuerpos al primer intento.
 for x in 14:
  var l=luchadores[0];var r=luchadores[1]
  var delta=r.p-l.p;var d=delta.length()
  if d>=1.32999:break
  var ajuste=(delta.normalized() if d>.0001 else Vector2.RIGHT)*((1.33-d)*.5)
  l.p=(l.p-ajuste).limit_length(RADIO);r.p=(r.p+ajuste).limit_length(RADIO)
 for j in 2:animar(j,dt)
func bot(j:int,dificultad:float=1.) ->Array:
 var a=luchadores[j];var b=luchadores[1-j]
 var delta=b.p-a.p;var vec=delta.normalized();var lejos=delta.length()
 var espera=2.02 if a.id in [0,1,2,6] else 3.57
 var x=clampf((lejos-espera)*1.4,-1.,1.)
 var m=vec*x+Vector2(vec.y,-vec.x)*sin(2.51*reloj)*.45
 var orden=0;var bloqueo=false
 if reloj>.53 and a.act==0:
  if b.act>0 and b.u<.37 and sin(reloj*11+j)>.61:
   bloqueo=true
   if a.cd[4]==0 and b.act==2:orden=4
  elif a.cd[2]==0 and lejos<PODER_R[a.id]-.3 and reloj>1.7:orden=2
  elif a.cd[3]==0 and lejos<2.28 and reloj>3.2:orden=3
  elif a.cd[1]==0 and lejos<RANGO[a.id]-.17 and fposmod(reloj,1.52)<.53*dificultad:orden=1
 return [m,orden,bloqueo]
