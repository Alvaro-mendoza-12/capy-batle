extends SceneTree
# Recorre el contrato de la Activity Android desde el mismo paquete de juego.
# -- --movil --partida --heroe=3 --modo=1  (o --practica-ave)
func _initialize():call_deferred("verificar")
func verificar():
 var lobby=preload("res://Puerto.tscn").instantiate()
 root.add_child(lobby)
 lobby.set_process(false)
 var s=lobby.s
 var c=s.c
 var args=OS.get_cmdline_user_args()
 assert(lobby.desde_cubierta and not s.ui.inicio)
 var elegido=-1
 for arg in args:
  if arg.begins_with("--heroe="):elegido=int(arg.trim_prefix("--heroe="))
 assert(elegido>=0 and elegido<7)
 assert(c.manual==elegido and s.jugador==elegido and s.piloto==elegido and lobby.tripulante==elegido)
 assert(not FileAccess.file_exists(lobby.destino+".hero"))
 if "--practica-ave" in args:
  assert(lobby.estado==lobby.RONDA and c.practica and not lobby.ui.visible)
  print("OK · Héroe ",elegido," entra directamente al desafío con Ala Azul")
 else:
  var modo=2 if "--modo=2" in args else (1 if "--modo=1" in args else 0)
  assert(lobby.estado==lobby.ESPERA and not s.is_physics_processing())
  if s.ui.movil:
   assert(s.nivel.detalle_movil.construcciones.size()>380)
   for comp in lobby.isla_espera.extras:
    assert(comp.cuerpo.mesh!=comp.completo)
    assert(comp.cuerpo.mesh.surface_get_array_len(0)<comp.completo.surface_get_array_len(0))
   var principal=s.actores[elegido]
   assert(principal.cuerpo.mesh==principal.completo and principal.completo.get_surface_count()<=5)
   assert(principal.pl.get_animation_list().size()==63)
  var origen=lobby.isla_espera.posicion
  assert(not c.bloqueado(origen,.39))
  assert(lobby.isla_espera.extras.size()==5)
  var vecino=lobby.isla_espera.extras[1].n.position
  var tick_inicial=c.tick
  lobby.dedo(4,s.ui.puesto(0)+Vector2.UP*48,true)
  lobby.comando("salto")
  for i in 6:lobby._process(.04)
  assert(lobby.isla_espera.posicion!=origen and lobby.isla_espera.salto>0.)
  assert(c.libre_camara(s.ojo.position))
  assert(lobby.isla_espera.extras[1].n.position.distance_to(vecino)>.05)
  lobby.dedo(4,Vector2.ZERO,false)
  lobby.comando("pausa")
  var tiempo=lobby.isla_espera.restante
  lobby._process(.05)
  assert(lobby.isla_espera.restante==tiempo)
  lobby.comando("pausa")
  if elegido%2==0:lobby.comando("embarcar")
  else:
   for i in ceili(lobby.isla_espera.DURACION/.04)+2:
    if lobby.estado!=lobby.ESPERA:break
    lobby._process(.04)
  assert(lobby.estado==lobby.VUELO and lobby.viaje.fase==lobby.viaje.GLOBO)
  assert(lobby.isla_espera==null and c.tick==tick_inicial and lobby.mando.is_zero_approx())
  assert(not s.is_physics_processing() and lobby.ui.visible and not s.ui.visible)
  assert(c.liga.total==[50,60,60][modo] and c.liga.tam==[1,2,4][modo])
  var v=lobby.viaje
  for i in 120:lobby.actualizar_vuelo(1./30.)
  lobby.comando("salto")
  var vela=false
  for i in 2500:
   lobby.actualizar_vuelo(1./30.)
   if v.fase==v.VELA:vela=true
   if lobby.estado==lobby.RONDA:break
  assert(vela and lobby.estado==lobby.RONDA and c.jugadores[elegido].p==v.p and not c.bloqueado(v.p,.69))
  assert(s.ui.visible and s.is_physics_processing() and not lobby.ui.visible)
  var remotos=0
  for actor in s.actores:
   if not actor.has("sk"):remotos+=1
  if s.ui.movil:assert(remotos>0)
  var a=c.jugadores[elegido]
  var b=c.jugadores.back()
  s.simular()
  b.p=a.p+Vector2.RIGHT*4.
  s.mostrar(1./30.)
  assert(s.actores[b.id].has("sk"))
  assert(c.tablero(elegido).heroes[elegido]==c.tablero().heroes[elegido])
  if modo==2:
   s.set_physics_process(false)
   for rival in c.jugadores:
    if rival.id==elegido:continue
    rival.p=a.p+Vector2.from_angle(TAU*rival.id/60.)*85.
    rival.clip=1;rival.acto="";rival.flight=false
   s.mostrar(.033)
   var vivos=c.jugadores.size()
   var tick=c.tick
   for k in 6:
    b.p+=Vector2(.1,0)
    s.pos_anterior[b.id]=Vector3(b.p.x,c.altura(b),b.p.y)
    s.mostrar(.033)
    assert(s.poses_actualizadas>0 and s.poses_actualizadas<45)
    assert(s.actores[b.id].n.position.is_equal_approx(s.pos_anterior[b.id]))
   assert(c.tick==tick and c.jugadores.size()==vivos)
   b.clip=10;s.mostrar(.033)
   assert(s.actores[b.id].clip==10)
   s.ui.calidad=2;s.mostrar(.033)
   assert(s.poses_actualizadas==60)
   s.ui.calidad=0
   var r=s.rendimiento
   r.reset()
   for k in 4:r.ventana(.25,30)
   assert(r.nivel==2)
   r.reset()
   for k in 40:r.ventana(.1,30)
   assert(r.nivel==1)
   for k in 40:r.ventana(.1,30)
   assert(r.nivel==2)
   for k in 500:r.ventana(1./30.,30)
   assert(r.nivel==0)
   for k in 120:r.ventana(1.,30)
   assert(r.nivel==0)
   print("OK · 60 jugadores, sincronización de poses, cambios de calidad y recuperación del detalle")
  print("OK · Héroe ",elegido,", vuelo, vela, aterrizaje y HUD · ",c.liga.total," por ",c.liga.tam," · sin esqueleto lejano ",remotos)
 s.opcion("inicio")
