extends RefCounted
# Coordenadas del motor original. El plano XZ usa positivo hacia el sur.
enum {GLOBO, LIBRE, VELA, SUELO}
var fase=GLOBO
var tiempo=0.
var aire=0.
var p=Vector2.ZERO
var z=900.
var yaw=PI
var pitch=.49
var zoom=1.
var volumen=0.
var velocidad=Vector2.ZERO
var trayectoria=Vector2.RIGHT
var origen=Vector2.ZERO
var respaldo=Vector2.ZERO
var meta=Vector2.ZERO
var fijada=false
var altura=0.
var reloj=0.
var cerca=""
const DURACION=15.
const ALTURA_VELA=138.
func empezar(c,j):
 respaldo=c.jugadores[j].p
 trayectoria=Vector2.RIGHT.rotated(.39+float(c.semilla%4)*PI*.25)
 origen=trayectoria*(-1260.)
 p=origen;yaw=atan2(trayectoria.x,trayectoria.y)
 altura=z-c.suelo(p)
func saltar():
 if fase==GLOBO:
  fase=LIBRE;velocidad=trayectoria*43.
 elif fase==LIBRE and aire>.38:fase=VELA
func libre(c,q):
 if absf(q.x)>1710.:return false
 if absf(q.y)>1710.:return false
 var h=c.plano(Vector2(q.x,-q.y),c.hts,801,5.)
 if h<1.2 or h<c.plano(Vector2(q.x,-q.y),c.agua,401,10.)+.3 or c.bloqueado(q,.69):return false
 for v in [Vector2.RIGHT,Vector2.LEFT,Vector2.UP,Vector2.DOWN]:
  if absf(c.suelo(q+v*1.6)-h)>.91:return false
 for t in c.mapa.towns:
  if absf(q.x-t.x)>155. or absf(q.y+t.y)>155.:continue
  for b in t.homes:
   var d=(q-Vector2(b.x,-b.y)).rotated(b.a).abs()
   if d.x<b.w+1.1 and d.y<b.d+1.1:return false
 for b in c.jugadores:
  if q.distance_squared_to(b.p)<6.:return false
 return true
# Barrido de pies y torso entre cuadros. El solape cubre también los muros finos.
func despejado(c,desde,hasta,pies):
 var pasos=maxi(1,ceili(desde.distance_to(hasta)/.5))
 for i in range(1,pasos+1):
  var q=desde.lerp(hasta,float(i)/pasos)
  if c.bloqueado(q,.60,false,"",pies,true) or c.bloqueado(q,.60,false,"",pies+1.10,true):return false
  if c.suelo(q)>pies+.20:return false
 return true
func seguro(c,q,pies=INF):
 if libre(c,q):return q
 for i in range(1,900):
  var v=q+Vector2.from_angle(2.39996323*i)*(.48*i)
  if libre(c,v) and (pies==INF or despejado(c,q,v,pies)):return v
 for sitio in c.lugares:
  var b=Vector2(sitio[0],sitio[1])
  for j in 96:
   var t=b+Vector2.from_angle(2.4*j)*j
   if libre(c,t) and (pies==INF or despejado(c,q,t,pies)):return t
 return respaldo
func avanzar(c,dt,d):
 reloj+=dt
 if fase==GLOBO:
  tiempo=minf(tiempo+dt,DURACION)
  if DURACION-tiempo<.000001:tiempo=DURACION
  p=origen+trayectoria*(2520.*tiempo/DURACION)
  if tiempo>=DURACION:saltar()
 elif fase<SUELO:
  aire+=dt
  var f=Vector2(sin(yaw),cos(yaw))
  var lado=Vector2(-f.y,f.x)
  var mando=(lado*d.x-f*d.y).limit_length()
  var target=mando*(84. if fase==LIBRE else 46.)
  velocidad=velocidad.lerp(target,1.-exp(-dt*3.2))
  var anterior=p
  if not fijada:p=(p+velocidad*dt).limit_length(1570.)
  if fase==LIBRE and z-c.suelo(p)<ALTURA_VELA:saltar()
  volumen=move_toward(volumen,1. if fase==VELA else 0.,dt*1.52)
  var rapidez=lerpf(minf(79.,21.+aire*27.),14.,smoothstep(0.,1.,volumen))
  var siguiente=z-rapidez*dt
  # El faro supera los 47 m. Frenar antes de cruzar su huella y conservar
  # el control de la vela si hay terreno libre en la posición anterior.
  if not fijada and z-c.suelo(p)<100.:
   if not despejado(c,anterior,p,maxf(c.suelo(p)+.08,siguiente)):
    p=anterior
    velocidad=Vector2.ZERO
    if not libre(c,p):
     meta=seguro(c,p,z);fijada=true
   elif z-c.suelo(p)<47. and not libre(c,p):
    meta=seguro(c,p,z);fijada=true
  if fijada:
   var objetivo=p.move_toward(meta,dt*46.)
   # Deslizarse sobre el obstáculo sin hundirse ni elevarse de golpe.
   if p!=meta and (z-c.suelo(objetivo)<16. or not despejado(c,p,objetivo,siguiente)):
    siguiente=z
   p=objetivo
  z=siguiente
  if z<=c.suelo(p)+.2:
   if not fijada and not libre(c,p):
    fijada=true;meta=seguro(c,p,z);z=maxf(z,c.suelo(p)+.25)
   elif not fijada or p==meta:
    fase=SUELO;z=c.suelo(p)+.08
 altura=maxf(0.,z-c.suelo(p))
 var menor=INF
 for villa in c.lugares:
  var dist=p.distance_to(Vector2(villa[0],villa[1]))
  if dist<menor:menor=dist;cerca=villa[2]+"   "+str(roundi(dist))+" m"
