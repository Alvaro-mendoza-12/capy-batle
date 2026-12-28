extends SceneTree
func _initialize():call_deferred("run")
func run():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true;s.ui.resetear();s.opcion("id3");s.opcion("practica")
 var c=s.c
 var a=c.jugadores[3]
 a.p=Vector2(-1003.,259.);a.dir=Vector2.RIGHT;a.arma=-1;a.sel=-1
 s.inicializar_cam();s.alto=.062;s.distancia=1.76
 s.ui.calidad=2
 s.opcion("reto")
 assert(c.duelo)
 s.ang=atan2(a.dir.x,a.dir.y)
 var point=s.ui.puntos[2]
 var pos=Vector2(point[0],point[1])
 var rival=c.jugadores[c.blanco_practica]
 print("Rival ",rival.id," posición ",rival.p," PV ",rival.hp)
 var ini=c.tick
 var raiz=OS.get_cmdline_user_args()[0]
 var f=FileAccess.open(raiz+"/luz.bin",FileAccess.WRITE)
 var txt=FileAccess.open(raiz+"/rotulos.txt",FileAccess.WRITE)
 var tomas=[];var cortes=[];var pistas=[]
 for i in 230:
  var reloj=float(i)
  while c.tick<ini+floori(reloj)+1:
   if c.tick==ini+48:s.tocar(71,pos,true)
   if c.tick==ini+161:s.tocar(71,pos,false)
   s.simular()
  var sub=fmod(reloj,1.)
  s.acum=sub/24.;s.mostrar(1./24.)
  var fx=s.fx
  var off=f.get_position()
  f.store_buffer(fx.v.to_byte_array());f.store_buffer(fx.c.to_byte_array())
  var hero=[]
  for h in c.jugadores:
   var fase=clampf(h.f+(sub-1.)/40.,0.,1.) if h.clip==10 else h.f
   hero.append([h.p.x,c.altura(h),h.p.y,atan2(h.dir.x,h.dir.y),h.clip,fase,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura])
  var d0=c.tablero();d0.skin=0
  txt.store_line(JSON.stringify(s.ui.cmd))
  var off0=s.ojo.global_basis.z*4.
  var center=s.ojo.global_position-off0-s.actores[3].n.position
  var fov=rad_to_deg(2.*atan(tan(deg_to_rad(s.ojo.fov*.5))*16./9.))
  pistas.append([3,reloj-135.,center.x,center.y,off0.x,off0.y,off0.z,center.z,0.,fov])
  cortes.append([i,3,"magia",c.PODER[3],93,i/230.])
  tomas.append([hero,c.radio,off,fx.v.size(),d0])
  if i==152:print("Defensa de Lila · PV ",a.hp," · escudo ",a.esc)
 assert(c.eventos.any(func(e):return e[2]=="contrarrestar" and e[1]==3))
 assert(rival.hp<100.)
 print("Guardia ",a.intensidad," pasos  ·  ",rival.hp," PV del rival")
 assert(c.pulsos.filter(func(x):return x[2]=="magia" and x[1]==3).size()==1)
 f.close();txt.close()
 for k in [["pistas",pistas],["br",[tomas,[],[],c.campeon,c.fin]],["cortes",cortes]]:
  var o=FileAccess.open(raiz+"/"+k[0]+".json",FileAccess.WRITE)
  o.store_string(JSON.stringify(k[1]));o.close()
 print("OK · ",tomas.size()," vistas del HUD, una descarga, salud de la diana ",rival.hp)
 s.queue_free();await process_frame;quit()
