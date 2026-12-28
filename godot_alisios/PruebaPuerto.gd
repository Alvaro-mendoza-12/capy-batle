extends SceneTree
func _initialize():call_deferred("verificar")
func verificar():
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l)
 l.set_process(false)
 var s=l.s
 await process_frame
 assert(l.estado==l.PUERTO and s.actores.size()==7)
 assert(l.ui.boton_en(Vector2(1050,646))=="jugar")
 for i in 7:
  l.candidato=i;l.presentar();l.equipar();l.actualizar_sala(.05)
  assert(s.actores[i].n.visible and l.tripulante==i)
  for clip in s.NOMBRES:assert(s.actores[i].pl.has_animation(clip))
 l.comando("armas")
 for i in 15:
  l.modelo=i;l.presentar();l.actualizar_sala(.05)
  assert(l.arma.mesh==s.piezas[i].original and l.peana.visible)
  assert(l.peana.scale.is_finite() and l.arma.mesh.get_surface_count()>0)
  l.dedo(2,Vector2(722,294),true);l.arrastre(2,Vector2(917,365),Vector2(195,71));l.dedo(2,Vector2(917,365),false)
  assert(l.giro>1. and l.tilt>0.)
 print("OK · siete personajes con 63 animaciones cada uno, 15 mallas originales y arrastre")
 l.comando("jugar")
 assert(l.estado==l.VUELO and l.s.jugador==6)
 l.comando("salir")
 assert(not l.armas and l.candidato==6 and l.s.actores[6].n.visible)
 for i in 3:
  l.modo=i;l.candidato=[0,4,6][i];l.presentar()
  if i==2:l.equipar();l.comando("armas")
  l.comando("jugar")
  assert(l.estado==l.VUELO and s.c.manual==l.candidato and s.c.liga.total==[50,60,60][i])
  assert(l.avion.visible and s.c.liga.tam==[1,2,4][i])
  l.comando("pausa");var p=l.viaje.p;l._process(.04);assert(l.viaje.p==p);l.comando("pausa")
  await process_frame
  var vela=false
  for f in 2100:
   if f==62 and i!=1:l.comando("salto")
   if f==126 and i==2:l.comando("salto")
   l.actualizar_vuelo(1./24.)
   if l.paracaidas.visible:vela=true
   if l.estado==l.RONDA:break
  assert(l.estado==l.RONDA and vela and s.is_physics_processing())
  s.set_physics_process(false)
  for j in 40:s.simular()
  var a=s.c.jugadores[s.jugador]
  assert(not a.flight and a.vivo and not s.c.bloqueado(a.p))
  s.mostrar(.042)
  print("OK · llegada ",s.jugador,"  ",s.c.liga.total," / ",s.c.liga.tam," en ",a.p)
  s.opcion("inicio")
  assert(l.estado==l.PUERTO and not s.ui.visible and not l.armas and s.actores[l.tripulante].n.visible)
  await process_frame
 l.comando("mas");s.tecla(KEY_ESCAPE)
 assert(l.estado==l.PUERTO)
 l.modo=0;l.candidato=3;l.iniciar()
 l.destino="user://resultado-test.jsonl";l.sesion="QA"
 l.sincronizar()
 assert(FileAccess.get_file_as_string(l.destino+".hero")=="3")
 DirAccess.remove_absolute(ProjectSettings.globalize_path(l.destino+".hero"))
 var archivo=ProjectSettings.globalize_path(l.destino)
 if FileAccess.file_exists(archivo):DirAccess.remove_absolute(archivo)
 l.viaje.p=l.viaje.seguro(s.c,Vector2(351,1027));l.aterrizar()
 s.c.fin=46.;s.c.liga.ganadores=[3];l.resultado();l.resultado()
 var d=FileAccess.get_file_as_string(archivo).strip_edges().split("\n")
 assert(d.size()==1 and JSON.parse_string(d[0]).puesto==1)
 DirAccess.remove_absolute(archivo)
 print("OK · regreso, pausa y resultado único")
 quit()
