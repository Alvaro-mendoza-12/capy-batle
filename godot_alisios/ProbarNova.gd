extends SceneTree
func _initialize():call_deferred("probar")
func probar():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true;s.ui.resetear()
 var fotos=0
 for j in 7:
  s.opcion("id"+str(j));s.opcion("practica")
  var a=s.c.jugadores[j]
  var punto=Vector2(780,145)
  print("Controles ",j," ",s.ui.tocar(punto)," ",s.ui.tocar(Vector2(290,103))," ",s.ui.tocar(Vector2(901,146)))
  assert(s.ui.tocar(Vector2(290,103))=="campo")
  assert(s.ui.tocar(punto)=="ver_poder")
  assert(s.ui.tocar(Vector2(901,146))=="slot0")
  s.tocar(4,punto,true);s.tocar(4,punto,false)
  assert(s.toma_nova)
  var ini=s.c.tick;var maximo=0;var cam=false
  for i in 156:
   s.simular()
   if i%3==0 or i==17 or i==19:
    s.acum=.012
    s.mostrar(.016)
    assert(s.ojo.global_transform.is_finite())
    if i in [15,21,33,60]:
     assert(s.optica.visible)
     assert(s.toma_nova)
    if i in [81,96,111,126]:
     assert(s.toma_nova and not s.optica.visible)
     assert(s.ojo.global_position.distance_to(s.foco_nova)>4.)
    if i==153:assert(not s.toma_nova and not s.optica.visible)
    if i>19 and s.ojo.fov<53:cam=true
    maximo=maxi(maximo,s.fx.v.size());fotos+=1
  print("Óptica ",j," ",s.margen_nova," ",s.foco_nova," ",s.c.bloqueado(Vector2(s.foco_nova.x,s.foco_nova.z)))
  assert(cam)
  var impactos=s.c.pulsos.filter(func(x):return x[2]=="magia" and x[1]==j)
  assert(impactos.size()==1 and impactos[0][0]==ini+19)
  s.tecla(KEY_V);assert(not s.toma_nova)
  print(s.c.N[j]," · una descarga, ",maximo/3," caras máx. y regreso al control")
  s.opcion("restaurar")
  s.tecla(KEY_V);s.simular();s.mostrar(.017);assert(s.toma_nova)
  s.tocar(5,Vector2(220,360),true);assert(not s.toma_nova)
  s.opcion("restaurar");s.ui.calidad=0;s.tecla(KEY_Q)
  for t in 20:s.simular()
  s.mostrar(.017)
  assert(not s.toma_nova and not s.optica.visible and s.fx.nivel==0)
  s.ui.calidad=2
 s.opcion("jugar");s.tecla(KEY_V);assert(not s.c.practica and not s.toma_nova)
 print("OK · ",fotos," vistas de siete poderes, cancelación, calidad baja, combate normal")
 s.queue_free();await process_frame;quit()
