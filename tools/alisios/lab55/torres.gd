extends SceneTree
# Descenso vertical y diagonal sobre cada torre, molino, menhir y plaza de la isla.
func _initialize():
 var c=preload("res://Partida.gd").new()
 c.empezar(3,4,false,false,60,4)
 var puntos=[]
 for base in c.mapa.bases:puntos.append(Vector2(base[0],-base[1]))
 for villa in c.lugares:puntos.append(Vector2(villa[0],villa[1]))
 var fallos=0;var casos=0;var sin_llegar=0;var total=0
 var pico=0.
 for centro in puntos:
  for rumbo in [Vector2.ZERO,Vector2.RIGHT,Vector2(0.6,0.8),Vector2.UP]:
   var v=preload("res://Descenso.gd").new()
   v.empezar(c,3);v.fase=v.VELA;v.volumen=1.;v.yaw=0.
   v.p=centro-rumbo*64.;v.z=maxf(c.suelo(centro)+82.,c.suelo(v.p)+74.);v.velocidad=rumbo*46.
   var mal=false;casos+=1
   for k in 1750:
    v.avanzar(c,.04,Vector2(-rumbo.x,-rumbo.y))
    if v.fase==v.SUELO:break
    if c.bloqueado(v.p,.30,false,"",v.z,true) or v.z<c.suelo(v.p)-.01:
     if not mal and fallos<5:print("Intersección ",centro," rumbo ",rumbo," distancia ",v.p.distance_to(centro)," altura ",v.altura)
     mal=true
    total+=1
   if mal:fallos+=1
   if v.fase!=v.SUELO or not v.libre(c,v.p):sin_llegar+=1
   pico=maxf(pico,v.reloj)
 print("Trayectorias ",casos," · muestras aéreas ",total," · intersecciones ",fallos," · sin aterrizaje seguro ",sin_llegar," · tiempo máximo ",snappedf(pico,.01))
 quit(1 if fallos+sin_llegar else 0)

