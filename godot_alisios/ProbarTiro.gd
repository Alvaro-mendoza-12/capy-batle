extends SceneTree
func _initialize():call_deferred("run")
func run():
 var c=preload("res://Partida.gd").new()
 c.empezar(3,0,true)
 var a=c.jugadores[3];var b=c.jugadores[1]
 var cruces=0;var pruebas=0
 for v in c.ventanas.lista:
  a.p=v.p+v.n*(1.7 if v.lado else 1.19)
  if c.bloqueado(a.p,.31) or c.ventanas.buscar(c,a.p,-v.n)==null:continue
  var objetivo=v.p-v.n*1.19;a.dir=-v.n;a.postura=0
  assert(c.linea_tiro(a,objetivo,v.z+1.3),v.clave)
  a.postura=2
  assert(not c.linea_tiro(a,objetivo,v.z+.56))
  a.postura=0
  var desplazamiento=v.n.orthogonal()*(v.semi+.41)
  var inicio=a.p
  a.p+=desplazamiento
  assert(not c.linea_tiro(a,objetivo+desplazamiento,v.z+1.35))
  a.p=inicio
  assert(not c.linea_tiro(a,objetivo,v.z+6.2))
  cruces+=1
  if cruces%50:continue
  b.vivo=true;b.flight=false;b.p=objetivo;b.enCasa=true;b.hp=100.;b.esc=0.
  a.arma=0;a.carga=8;a.cam=Vector3(a.p.x,c.altura(a)+1.3,a.p.y)
  a.ray=Vector3(-v.n.x,0.,-v.n.y);a.mirando=true
  assert(c.puntero(a,a.cam,a.ray,true).id==1)
  c.disparo(a)
  assert(b.hp<100. and a.carga==7)
  var vida=b.hp
  b.p+=desplazamiento;a.p+=desplazamiento;a.cam+=Vector3(desplazamiento.x,0.,desplazamiento.y)
  c.disparo(a)
  assert(b.hp==vida and a.carga==6)
  b.vivo=false;pruebas+=2
 print("OK · ",cruces," trayectorias por ventanas, dinteles, alféizares y marcos · ",pruebas," disparos de control")
 quit()
