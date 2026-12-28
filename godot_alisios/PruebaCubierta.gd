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
 assert(c.manual==3 and s.jugador==3 and s.piloto==3 and lobby.tripulante==3)
 assert(not FileAccess.file_exists(lobby.destino+".hero"))
 if "--practica-ave" in args:
  assert(lobby.estado==lobby.RONDA and c.practica and not lobby.ui.visible)
  print("OK · Lila entra directamente al desafío con Ala Azul")
 else:
  var modo=2 if "--modo=2" in args else (1 if "--modo=1" in args else 0)
  assert(lobby.estado==lobby.VUELO and lobby.viaje.fase==lobby.viaje.GLOBO)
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
  assert(vela and lobby.estado==lobby.RONDA and c.jugadores[3].p==v.p and not c.bloqueado(v.p,.69))
  assert(s.ui.visible and s.is_physics_processing() and not lobby.ui.visible)
  var remotos=0
  for actor in s.actores:
   if not actor.has("sk"):remotos+=1
  if s.ui.movil:assert(remotos>0)
  var a=c.jugadores[3]
  var b=c.jugadores.back()
  s.simular()
  b.p=a.p+Vector2.RIGHT*4.
  s.mostrar(1./30.)
  assert(s.actores[b.id].has("sk"))
  assert(c.tablero(3).heroes[3]==c.tablero().heroes[3])
  print("OK · Lila, vuelo, vela, aterrizaje y HUD · ",c.liga.total," por ",c.liga.tam," · sin esqueleto lejano ",remotos)
 s.opcion("inicio")
