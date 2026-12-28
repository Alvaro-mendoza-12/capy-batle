extends RefCounted
# Cada actor recuerda sólo la última posición observada durante 3.75 s.
# La cuadrícula local se limita a Puerto Brisa. Los cruces se prueban contra
# la geometría y las reservas de espacio de los personajes en cada salto.
const PLAZA=Vector2(375,1039)
const CASAS=[2,5,10,0,7,1,3]
const LADO=.62
var red
func preparar(c):
 for h in c.jugadores:
  h.ia={memoria=c.NADA,hasta=-1,ultima=-1,retiro=null,pausa=0,limite=0,nuevo=0,ruta=PackedVector2Array(),dest=c.NADA,umbral=null,reintento=0,mirada=0}
 if not c.cerco:return
 red=AStarGrid2D.new()
 red.region=Rect2i(-125,-125,251,251)
 red.cell_size=Vector2.ONE*LADO;red.offset=PLAZA
 red.diagonal_mode=AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
 red.default_compute_heuristic=AStarGrid2D.HEURISTIC_OCTILE
 red.default_estimate_heuristic=AStarGrid2D.HEURISTIC_OCTILE
 red.update()
 for x in range(-125,126):
  for y in range(-125,126):
   var id=Vector2i(x,y)
   if c.bloqueado(red.get_point_position(id),.397):red.set_point_solid(id)
func desplegar(c,a):
 var h=c.mapa.towns[0].homes[CASAS[(a.id+c.semilla)%7]]
 a.home=Vector2(h.x,-h.y);a.uso=Vector2(h.use[0],-h.use[1])
 var frente=Vector2.DOWN.rotated(-h.a)
 if frente.dot(a.home-PLAZA)<0:frente=-frente
 a.via=a.home+frente*(h.d+1.4);a.p=a.via+frente*3.6;a.out=a.p
 a.nombre=h.id;a.villa=0;a.base=c.mapa.towns[0].z;a.dir=-frente
func zona(c):
 var tiempos=[0.,34.,61.,81.,97.,108.]
 var esperas=[14.,42.,66.,84.,99.]
 var radios=[72.,46.,29.,17.,8.,0.]
 var k=0
 while k<4 and c.reloj>=tiempos[k+1]:k+=1
 c.cerrando=c.reloj>=esperas[k]
 var fin=tiempos[k+1] if c.cerrando else esperas[k]
 var ini=esperas[k] if c.cerrando else tiempos[k]
 c.avance_z=clampf((c.reloj-ini)/(fin-ini),0.,1.)
 c.fase=k+1;c.restante=maxf(0.,fin-c.reloj)
 c.siguiente=radios[k+1];c.radio=lerpf(radios[k],c.siguiente,c.avance_z if c.cerrando else 0.)
 c.centro=PLAZA;c.proximo=PLAZA
func ojo(c,a,b):
 return c.linea_tiro(a,b.p,c.altura(b)+[1.12,.84,.38][b.postura])
func ver(c,a):
 var t=a.ia
 var previo=a.objetivo
 if c.tick<t.mirada:return
 t.mirada=c.tick+(10 if c.liga.total>7 else 5)
 var mejor=65.;var contacto=-1
 for b in c.jugadores:
  if a.grupo==b.grupo or not b.vivo or b.flight:continue
  var r=b.p-a.p;var d=r.length()
  if d>65. or (d>14. and a.dir.dot(r.normalized())<-.3 and c.reloj-a.ultimo>1.5):continue
  var costo=d-(4. if b.id==previo else 0.)
  if costo>=mejor or not ojo(c,a,b):continue
  mejor=costo;contacto=b.id
 a.objetivo=contacto
 if contacto>=0:
  t.memoria=c.jugadores[contacto].p;t.ultima=contacto;t.hasta=c.tick+90
 elif previo>=0 and c.jugadores[previo].vivo:c.registrar(a,"rastreo",previo)
 if c.tick>t.hasta or (t.ultima>=0 and not c.jugadores[t.ultima].vivo):t.memoria=c.NADA
func despejado(c,p,q):
 var n=ceili(p.distance_to(q)/.29)
 for i in range(1,n+1):
  if c.bloqueado(p.lerp(q,i/float(n)),.313):return false
 return true
func celda(p):
 var base=Vector2i(((p-PLAZA)/LADO).round()).clamp(Vector2i(-124,-124),Vector2i(124,124))
 if not red.is_point_solid(base):return base
 for d in [1,2,3,4,5]:
  for n in [Vector2i.UP,Vector2i.DOWN,Vector2i.LEFT,Vector2i.RIGHT,Vector2i(1,1),Vector2i(-1,-1),Vector2i(1,-1),Vector2i(-1,1)]:
   var id=base+n*d
   if red.is_in_boundsv(id) and not red.is_point_solid(id):return id
 return base
func atajo(c,a,meta,propia=false):
 var elegido=null;var mejor=INF
 for v in c.ventanas.proximas(a.p):
  if v.escalera or (propia and v.casa!=a.nombre):continue
  var sentido=v.n if (a.p-v.p).dot(v.n)<0 else -v.n
  if not propia and (meta-v.p).dot(sentido)<.6:continue
  var pos=v.p-sentido*(1.65 if v.lado and sentido!=v.n else 1.21)
  var d=a.p.distance_to(pos)
  var coste=d+meta.distance_to(v.p+sentido*1.32)
  if coste>=mejor or d>6.9 or not despejado(c,a.p,pos):continue
  var salto=c.ventanas.buscar(c,pos,sentido)
  if salto==null or salto.v.clave!=v.clave:continue
  mejor=coste;elegido={p=pos,n=sentido,hasta=c.tick+65,clave=v.clave}
 return elegido
func cruzar(c,a,dt):
 var t=a.ia;var u=t.umbral
 if u==null:return false
 var dif=u.p-a.p
 if c.tick>u.hasta or a.acto!="":
  t.umbral=null;return false
 a.canal=0;a.lateral=false;a.inverso=false;a.sprint=true
 if dif.length()>.17:
  a.dir=dif.normalized();c.avance(a,dif.limit_length(5.6*dt)/(5.6*dt),dt);return true
 t.umbral=null;t.ruta.clear();t.reintento=c.tick+57
 var salto=c.ventanas.buscar(c,a.p,u.n)
 if salto==null or salto.v.clave!=u.clave:return false
 c.iniciar(a,"salto",u.n)
 return true
func guiar(c,a,meta,dt):
 var t=a.ia;var dif=meta-a.p
 if c.tick>=t.nuevo or meta.distance_to(t.dest)>3.:
  t.nuevo=c.tick+16;t.dest=meta;t.ruta.clear()
  if not despejado(c,a.p,a.p+dif.limit_length(9.)):
   if t.reintento<=c.tick and a.acto=="" and (a.enCasa or (t.memoria!=c.NADA and not a.fuera)):
    t.umbral=atajo(c,a,meta)
    if t.umbral!=null and cruzar(c,a,dt):return
   if c.cerco:
    var origen=celda(a.p);var final=celda(meta)
    if not red.is_point_solid(origen) and not red.is_point_solid(final):
     t.ruta=red.get_point_path(origen,final,true)
     for i in range(mini(t.ruta.size(),12)-1,0,-1):
      if despejado(c,a.p,t.ruta[i]):
       t.ruta=t.ruta.slice(i);break
 while not t.ruta.is_empty() and a.p.distance_to(t.ruta[0])<.26:t.ruta.remove_at(0)
 if not t.ruta.is_empty():dif=t.ruta[0]-a.p
 elif dif.length()>.15 and c.bloqueado(a.p+dif.limit_length(.51),.311):
  for i in [1,-1,2,-2,3,-3,4,-4]:
   var v=dif.normalized().rotated(i*.45)
   if despejado(c,a.p,a.p+v*.79):dif=v;break
 if dif.length()>.07:a.dir=dif.normalized()
 a.sprint=true;a.lateral=false;a.inverso=false
 c.avance(a,dif.limit_length(5.6*dt)/(5.6*dt),dt)
func cubrir(c,a,b,dt):
 var t=a.ia
 if a.fuera or c.radio<5.:
  t.retiro=null;return false
 if t.retiro==null and b!=null and c.tick>=t.pausa and a.acto=="" and a.canal==0 and ((a.hp<76 and a.kits>0) or (a.arma>=0 and a.carga==0 and a.balas>0)) and a.p.distance_to(b.p)>4.:
  t.pausa=c.tick+94
  var linea=(b.p-a.p).normalized()
  for r in [1.6,2.8,4.2,5.6]:
   for i in [1,-1,2,-2,3,-3,4,-4,5,-5,6]:
    var p=a.p+linea.rotated(i*.5236)*r
    if p.distance_to(c.centro)>c.radio-1. or c.bloqueado(p,.39) or not despejado(c,a.p,p):continue
    if not c.linea_tiro(b,p,c.suelo(p)+1.17):
     t.retiro=p;c.registrar(a,"cobertura",b.id);break
   if t.retiro!=null:break
  if t.retiro==null and a.campo>0:
   a.dir=linea
   if c.poner_barrera(a):t.retiro=a.p
  t.limite=c.tick+82
 if t.retiro==null:return false
 if c.tick>=t.limite or (a.acto=="" and a.hp>=76 and a.carga>0):
  t.retiro=null;return false
 if a.p.distance_to(t.retiro)>.22 and a.acto=="":
  guiar(c,a,t.retiro,dt);return true
 if a.acto=="":
  if a.hp<76 and a.kits>0:c.iniciar(a,"curar",a.dir)
  elif a.carga==0 and a.balas>0:c.iniciar(a,"recargar",a.dir)
  else:t.retiro=null;return false
 a.vel=0.;return true
func patrullar(c,a,dt):
 var t=a.ia;var sitio=t.memoria
 if a.fuera:sitio=c.centro
 elif sitio==c.NADA:
  var ang=a.id*2.4+floor(c.reloj/5.)*1.73+c.semilla*.42
  sitio=c.centro+Vector2.from_angle(ang)*minf(c.radio*.47,maxf(2.,21.-c.reloj*.35))
 elif a.p.distance_to(sitio)<.69:t.memoria=c.NADA
 if a.acto=="" and not a.fuera:
  if a.hp<74 and a.kits>0:c.iniciar(a,"curar",a.dir)
  elif a.arma>=0 and a.carga<c.MAG[a.arma]*.55 and a.balas>0:c.iniciar(a,"recargar",a.dir)
 guiar(c,a,sitio,dt)
