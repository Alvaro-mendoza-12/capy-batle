extends SceneTree
func _initialize():call_deferred("banco")
func banco():
 var ruta=OS.get_cmdline_user_args()[0]
 var tic=Time.get_ticks_usec()
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 var inicio=Time.get_ticks_usec()-tic
 await process_frame
 s.pruebas_ui=true;s.ui.resetear()
 var informe={inicio=inicio,formas=s.nivel.find_children("*","CollisionShape3D",true,false).size(),total=s.nivel.find_children("*","Node",true,false).size(),perfiles=[]}
 print("INICIO ",informe)
 for nivel in [0,2]:
  s.ui.calidad=nivel;s.imagen()
  s.iniciar(-1,false,false,true,1);s.anclado=true
  for j in 270:s.simular()
  var costo=[];var log=[];var geo=0
  for i in 240:
   var t=Time.get_ticks_usec()
   s.simular()
   var t0=Time.get_ticks_usec()
   s.acum=.999/24.;s.mostrar(1./24.)
   var t1=Time.get_ticks_usec()
   if i>=12:costo.append([t0-t,t1-t0,s.fx.v.size()])
   if i%20==0:log.append([s.c.tick,s.c.activos,s.piloto,s.c.eventos.size(),s.c.jugadores.map(func(a):return [a.p.x,a.p.y,a.hp,a.esc,a.arma,a.carga,a.acto])])
   geo+=s.fx.v.size()
   if i%24==0:await process_frame
  print("Perfil ",nivel," vertices ",geo," tick ",s.c.tick)
  informe.perfiles.append({nivel=nivel,tiempos=costo,log=log})
 var f=FileAccess.open(ruta,FileAccess.WRITE);f.store_string(JSON.stringify(informe));f.close()
 s.queue_free();await process_frame;quit()
