extends SceneTree
func _initialize():call_deferred("probar")
func probar():
 var c=preload("res://Partida.gd").new()
 c.empezar(3,0,true)
 var a=c.jugadores[0];var b=c.jugadores[3]
 a.vivo=true;a.flight=false;a.arma=0;a.sel=0;a.slots[0]=[0,10,8];a.carga=10
 var lineas=0
 for v in c.ventanas.lista:
  var p=v.p+v.n*(1.7 if v.lado else 1.19)
  if c.bloqueado(p,.31) or c.ventanas.buscar(c,p,-v.n)==null:continue
  a.p=p;b.p=v.p-v.n*1.19;b.enCasa=true;a.dir=-v.n
  b.hp=100.;b.esc=0.;a.num=0;a.carga=10
  c.tick+=5;c.ia.ver(c,a)
  assert(a.objetivo==b.id)
  c.disparo(a);assert(b.hp<100.)
  var antigua=b.p;var hp=b.hp
  b.p+=v.n.orthogonal()*(v.semi+.56)
  a.p+=v.n.orthogonal()*(v.semi+.56)
  c.tick+=5;c.ia.ver(c,a)
  assert(a.objetivo==-1 and a.ia.memoria==antigua)
  a.num=0;c.disparo(a);assert(b.hp==hp)
  c.tick+=91;c.ia.ver(c,a);assert(a.ia.memoria==c.NADA)
  lineas+=1
  if lineas==100:break
 print("OK · ",lineas," ventanas con puntería, pared, última posición y caducidad")
 var total={};var ganadores={}
 for i in 14:
  var modo=-1 if i<7 else i%7
  c.empezar(modo,i%7,false,true)
  var inicios={}
  for actor in c.jugadores:
   assert(not c.bloqueado(actor.p) and not inicios.has(actor.nombre))
   inicios[actor.nombre]=true
  var r=73.;var juntos={};var vistos={};var choques=0
  var n=0
  for j in 3000:
   var entrada=[]
   if modo>=0:
    var jug=c.jugadores[modo]
    var camino=[jug.via,jug.home,jug.uso,jug.home,jug.out,c.centro]
    var paso=camino[n]-jug.p;var q=""
    if paso.length()<.17 and jug.acto=="" and not jug.flight:
     if n==2 and jug.arma<0:q="abrir"
     elif n<5:n+=1
    if n==5 and jug.arma>=0 and j%17==0:q="disparo" if jug.carga>0 else "recargar"
    entrada=[paso.limit_length(),paso.normalized() if paso.length()>.04 else jug.dir,q,true,false]
   c.paso(entrada)
   assert(c.radio<=r+.0001);r=c.radio
   for h in c.jugadores:
    if not h.vivo or h.flight:continue
    assert(h.hp>0. and h.hp<=100. and h.esc>=0 and h.esc<=50 and h.carga>=0 and h.balas>=0)
    if h.enCasa:juntos[h.id]=true
    if h.arma>=0:vistos[h.id]=true
    if h.cruce==null and c.bloqueado(h.p,.272):choques+=1
   if c.fin>=0:break
  var cuenta={}
  for e in c.eventos:
   cuenta[e[2]]=cuenta.get(e[2],0)+1;total[e[2]]=total.get(e[2],0)+1
  print("Serie ",i," · piloto ",modo," · ",snappedf(c.fin,.01)," s · ",c.N[c.campeon]," · casas ",juntos.size()," · armados ",vistos.size()," · choques ",choques," · cruces ",cuenta.get("ventana",0))
  assert(choques==0 and juntos.size()==7 and vistos.size()==7 and cuenta.get("ventana",0)>=6)
  assert(cuenta.get("baja",0)+cuenta.get("zona",0)==6 and c.activos==1 and c.campeon>=0 and c.fin>0. and c.fin<120.)
  if modo<0:ganadores[c.campeon]=true
 assert(ganadores.size()>1)
 for nombre in ["entrada_ventana","salida_ventana","cobertura","rastreo","campo","bloqueo","curar","recargar","especial","arma","bala"]:
  assert(total.get(nombre,0)>0)
 print(total)
 print("OK · 7 rondas automáticas y 7 con órdenes de jugador")
 quit()
