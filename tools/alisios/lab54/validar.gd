extends SceneTree
# Ejecutar en una carpeta de datos temporal. Usar --movil --partida --heroe=3 --modo=0.
func _initialize():call_deferred("prueba")
func prueba():
 root.size=Vector2i(1536,686)
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l);l.set_process(false)
 var s=l.s;var u=s.ui
 await process_frame
 assert(l.estado==l.ESPERA and l.tripulante==3)
 var perfil=u.fabrica(0)
 u.aplicar_diseno(perfil);u.editar=true
 assert(u.mover(6,Vector2(1109,218)))
 assert(u.distribucion_valida(u.tomar_diseno()))
 u.editar=false
 for forma in [Vector2i(1280,720),Vector2i(1536,686),Vector2i(2048,1536)]:
  root.size=forma;l.ui.queue_redraw()
  await process_frame
  await process_frame
  var acceso=l.ui.botones.filter(func(b):return b[1]=="ambar")
  assert(acceso.size()==1)
  var p=acceso[0][0].get_center()
  assert(l.ui.boton_en(p)=="ambar" and l.ui.boton_en(u.puesto(6))=="salto")
  assert(l.ui.boton_en(Vector2(1133,123)+Vector2.RIGHT*u.Pantalla.margen(l.ui))=="embarcar")
  l.dedo(1,p,true);l.dedo(1,p,false,true)
  assert(l.estado==l.ESPERA)
 print("OK · Ámbar y Saltar responden por separado en tres formatos, también al cancelar")
 u.aplicar_diseno(perfil)
 var cfg=ConfigFile.new()
 cfg.set_value("hud","perfiles",[perfil,u.fabrica(1),u.fabrica(2)])
 cfg.set_value("hud","perfil",1)
 cfg.set_value("hud","sonido",false)
 cfg.set_value("hud","limite",0)
 cfg.set_value("hud","piel",55)
 cfg.set_value("hud","cam","error")
 for dato in [3,-1,"alta",null]:
  cfg.set_value("hud","calidad",dato)
  assert(cfg.save("user://qacfg54.cfg")==OK)
  u.cargar("user://qacfg54.cfg")
  assert(u.calidad==0 and u.piel==0 and u.limite==30 and u.cam==1.)
  assert(not u.sonido and u.perfil==1 and u.puntos==u.fabrica(1)[0])
 var r=s.rendimiento
 r.interrumpir();u.medidor=true
 for i in 100:r.medir(21000 if i<95 else 40000,u)
 assert(u.p95_ms==21000/1000)
 r.interrumpir();u.resetear()
 print("OK · configuración inválida aislada, perfil zurdo y audio conservados, P95 verificado")
 var inicio=l.isla_espera.restante
 l.isla_espera.carrera=true
 l._notification(Node.NOTIFICATION_APPLICATION_PAUSED)
 l._process(45.)
 assert(l.pausa and not l.isla_espera.carrera and l.isla_espera.restante==inicio)
 l.comando("pausa")
 l._process(.2)
 assert(is_equal_approx(l.isla_espera.restante,inicio-.2))
 for i in 74:l._process(.2)
 assert(l.estado==l.VUELO and l.viaje.fase==l.viaje.GLOBO)
 for i in 75:l._process(.2)
 assert(l.viaje.fase==l.viaje.LIBRE)
 print("OK · pausa de 45 segundos excluida y dos fases de 15 segundos a 5 FPS")
 var lod=s.nivel.detalle_movil
 lod.actualizar(Vector3(0,1100,0),2)
 var lejos=lod.celda
 lod.actualizar(Vector3(347.,51.,1041.),2)
 assert(lod.celda!=lejos and not lod.vecinos.is_empty())
 assert(lod.barrios.any(func(grupo):return not grupo[0].visible))
 print("OK · casas y bosque se reactivan al descender en calidad alta")
 for i in 1000:
  if l.estado==l.RONDA:break
  l._process(.05)
 assert(l.estado==l.RONDA)
 s.set_physics_process(false)
 s.tocar(4,u.puesto(0)+Vector2.UP*45.,true)
 assert(not s.stick.is_zero_approx())
 s.sprint=true;s.ads=true;s.orden="disparo"
 s._notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
 assert(s.stick.is_zero_approx() and s.manos.is_empty() and not s.sprint and not s.ads and s.orden=="")
 print("OK · sin movimiento, mira ni disparo pendientes al perder foco")
 l.destino="user://prueba-lab54.jsonl";l.sesion="qa"
 if FileAccess.file_exists(l.destino):DirAccess.remove_absolute(ProjectSettings.globalize_path(l.destino))
 var c=s.c
 var ids=[]
 for tam in [1,2,4]:
  var total=50 if tam==1 else 60
  s.iniciar(3,false,false,false,4,total,tam)
  var a=c.jugadores[3]
  l.resultado()
  assert(registros(l).size()==ids.size())
  c.reloj=43.5
  c.liga.perder(c,null,a,"zona")
  if tam>1:
   assert(a.caido and a.vivo)
   l.resultado();assert(registros(l).size()==ids.size())
   c.liga.eliminar(c,a,-1,"zona")
   l.resultado();assert(registros(l).size()==ids.size())
   for id in c.liga.miembros[a.grupo]:
    if id!=3:c.liga.eliminar(c,c.jugadores[id],-1,"zona")
  assert(not a.vivo and c.fin<0.)
  l._process(.01);l.resultado();l.resultado()
  var filas=registros(l)
  assert(filas.size()==ids.size()+1)
  var dato=JSON.parse_string(filas[-1])
  assert(dato.id=="qa" and dato.puesto==total-tam+1 and dato.segundos==43 and dato.total==total)
  assert(dato.ronda not in ids)
  ids.append(dato.ronda)
  c.fin=955.;l._process(.01)
  assert(registros(l).size()==ids.size())
 s.iniciar(3,false,true)
 s.c.fin=42.;l.resultado()
 assert(registros(l).size()==3)
 print("OK · individual, dúo y escuadra, sin pagar por derribos, práctica o repetición")
 DirAccess.remove_absolute(ProjectSettings.globalize_path(l.destino))
 quit()
func registros(l):
 if not FileAccess.file_exists(l.destino):return []
 return FileAccess.get_file_as_string(l.destino).strip_edges().split("\n")
