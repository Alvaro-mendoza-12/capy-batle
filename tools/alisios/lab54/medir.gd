extends SceneTree
func _initialize():call_deferred("prueba")
func prueba():
 seed(54189)
 root.size=Vector2i(1536,686)
 var t=Time.get_ticks_usec()
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l);l.set_process(false)
 var s=l.s
 await process_frame
 print("Arranque local sin render ms ",(Time.get_ticks_usec()-t)*.001)
 for carga in [0,2]:
  s.rendimiento.nivel=carga
  var tiempos=[]
  for i in 100:
   t=Time.get_ticks_usec()
   l._process(.033333)
   if i>=10:tiempos.append(Time.get_ticks_usec()-t)
  tiempos.sort();print("Puerto · nivel ",carga," · mediana us ",tiempos[45]," p95 ",tiempos[85])
 l.comando("embarcar");l.comando("salto")
 for i in 1100:
  l._process(.042)
  if l.estado==l.RONDA:break
 assert(l.estado==l.RONDA)
 s.set_physics_process(false)
 var a=s.c.jugadores[s.piloto]
 a.p=Vector2(347.,1041.)
 for rival in s.c.jugadores:
  if rival==a:continue
  rival.p=a.p+Vector2.from_angle(TAU*rival.id/60.)*85.
  rival.clip=1;rival.acto="";rival.flight=false
  s.pos_anterior[rival.id]=Vector3(rival.p.x,s.c.altura(rival),rival.p.y)
 s.pos_anterior[a.id]=Vector3(a.p.x,s.c.altura(a),a.p.y)
 for carga in [0,2]:
  s.rendimiento.nivel=carga
  var tiempos=[]
  var poses=0
  for i in 130:
   t=Time.get_ticks_usec()
   s.mostrar(.033333)
   if i>=10:
    tiempos.append(Time.get_ticks_usec()-t)
    poses+=s.poses_actualizadas
  tiempos.sort();print("Escuadra · nivel ",carga," · 120 cuadros, poses ",poses," mediana us ",tiempos[60]," p95 ",tiempos[114])
 quit()
