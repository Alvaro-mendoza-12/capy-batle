extends SceneTree
func _initialize():call_deferred("prueba")
func pulsa(s,p):
 s.tocar(20,p,true);s.tocar(20,p,false);s.mostrar(1./24.)
func prueba():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true
 var u=s.ui;u.resetear()
 var muestras=[];var opciones=OS.get_cmdline_user_args()
 s.opcion("inicio");s.opcion("id3");s.mostrar(1./24.)
 muestras.append(u.cmd.duplicate(true))
 assert(u.tocar(Vector2(281,536))=="cerco" and u.tocar(Vector2(558,536))=="tribuna")
 pulsa(s,Vector2(281,536));assert(s.c.manual==3 and s.c.cerco and not s.es)
 for k in 115:s.simular()
 s.mostrar(1./24.)
 muestras.append(u.cmd.duplicate(true))
 assert(u.tocar(u.puesto(2))==2)
 var icono=u.puesto(2)
 s.tocar(5,icono,true)
 for k in 28:s.simular()
 s.mostrar(1./24.)
 assert(u.concentrando and s.c.jugadores[3].canal>=24)
 muestras.append(u.cmd.duplicate(true))
 s.tocar(5,icono,false);s.simular();s.mostrar(1./24.)
 assert(not u.concentrando and s.c.jugadores[3].acto=="especial")
 s.opcion("inicio");s.mostrar(1./24.);pulsa(s,Vector2(562,540))
 assert(s.c.manual<0 and s.c.cerco and s.es)
 assert(u.tocar(u.puesto(2))=="nada")
 pulsa(s,Vector2(118,249))
 assert(s.piloto==4)
 pulsa(s,Vector2(121,301));assert(s.anclado)
 for k in 209:s.simular()
 s.mostrar(1./24.);assert(s.piloto==4)
 muestras.append(u.cmd.duplicate(true))
 pulsa(s,Vector2(100,87));assert(u.mapa)
 muestras.append(u.cmd.duplicate(true))
 pulsa(s,Vector2(1054,70));assert(not u.mapa)
 pulsa(s,Vector2(121,301));assert(not s.anclado)
 pulsa(s,Vector2(1232,39));assert(u.ajuste)
 s.opcion("cerrar")
 var cambios=0;var prev=4
 for k in 2740:
  s.simular()
  if prev!=s.piloto:cambios+=1;prev=s.piloto
  if k%23==0:s.mostrar(.04167);assert(s.ojo.position.is_finite())
  if s.c.fin>=0.:break
 assert(cambios>0 and s.c.fin>0 and s.piloto==s.c.campeon)
 s.mostrar(1./24.)
 muestras.append(u.cmd.duplicate(true))
 var ganadora=s.c.campeon;var fin=s.c.fin;var seed0=s.c.semilla
 pulsa(s,Vector2(372,645))
 assert(s.c.tick==0 and s.c.semilla==seed0 and s.es and s.c.cerco)
 for k in 3000:
  s.simular()
  if s.c.fin>=0:break
 assert(s.c.campeon==ganadora and s.c.fin==fin)
 var r=s.c.radio
 for k in 48:s.simular()
 assert(s.c.tablero().seg==fin and s.c.radio==r)
 s.mostrar(.04167)
 pulsa(s,Vector2(877,643));assert(u.inicio)
 pulsa(s,Vector2(296,466));assert(not s.c.cerco and not s.es and s.c.radio==1940.)
 if opciones:
  var f=FileAccess.open(opciones[0],FileAccess.WRITE);f.store_string(JSON.stringify(muestras));f.close()
 print("OK · Partida corta, cambio y bloqueo de cámara, mapa, ajustes, carga, final y regreso a isla")
 s.queue_free();await process_frame;quit()
