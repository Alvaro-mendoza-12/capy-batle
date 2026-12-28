extends SceneTree
func _initialize():call_deferred("run")
func run():
 var s=load("res://Royale.tscn").instantiate();root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true;s.ui.resetear();s.jugador=4;s.opcion("liga2")
 var c=s.c
 assert(c.jugadores.size()==60 and s.actores.size()==60)
 var nombres={}
 for b in s.actores:
  assert(b.sk!=null and not nombres.has(b.sk.get_instance_id()));nombres[b.sk.get_instance_id()]=true
 print("60 cuerpos, 60 esqueletos")
 for j in 360:
  s.simular()
  if j%18==0:s.mostrar(.04167)
  if j%60==0:await process_frame
 for i in 60:
  s.es=true;s.piloto=i;s.inicializar_cam();s.mostrar(.04167)
  assert(s.ojo.global_position.is_finite())
 print("60 perspectivas y simulación con escena")
 s.iniciar(4,false,false,false,2,60,2);s.es=false
 var a=c.jugadores[4];var aliado=c.jugadores[5];var enemigo=c.jugadores[6]
 for h in c.jugadores:
  h.flight=false;h.vivo=h.id in [4,5,6,7];h.muerte=-100.;h.paso=5
 c.activos=4
 a.p=Vector2(515,985);aliado.p=a.p+Vector2.RIGHT*2.;enemigo.p=a.p+Vector2.DOWN*16.
 enemigo.hielo=20.;c.jugadores[7].hielo=20.
 var hp=a.hp;c.golpe(aliado,a,400.,"filo");assert(a.hp==hp)
 c.golpe(enemigo,a,400.,"filo");assert(a.caido and a.vivo)
 for k in 84:
  s.simular()
  if k%8==0:s.mostrar(.04)
 assert(a.vivo and not a.caido and a.hp>0.)
 print("Rescate con aliado automático")
 for h in [a,aliado]:
  h.imm=0.;h.paso=5;h.acto="";h.hp=100.;h.esc=0.;h.canal=0;h.imp=Vector2.ZERO
 aliado.p=a.p+Vector2.RIGHT*2.
 c.golpe(enemigo,aliado,400.,"filo")
 assert(aliado.caido)
 s.opcion("ayudar")
 for i in 78:s.simular()
 print("Reanimación ",a.auxilio," · ",a.salvando," · ",aliado.hp," · ",a.ultimo," / ",c.reloj)
 assert(not aliado.caido and aliado.vivo)
 print("Rescate por el usuario")
 a.imm=0.;a.kits=2;aliado.kits=0;a.acto="";a.dir=Vector2.RIGHT
 assert(s.arrastre.soltar(c,a,"kits").begins_with("En el suelo"))
 var item=c.cambios.back();aliado.p=item[0]
 for grande in [false,true]:
  s.ui.mapa=grande;s.rotular()
  assert(s.ui.cmd.any(func(z):return z[0]==2 and z[4]=="c51142"))
 c.recurso(aliado);c.recurso(aliado)
 for grande in [true,false]:
  s.ui.mapa=grande;s.rotular()
  assert(not s.ui.cmd.any(func(z):return z[0]==2 and z[4]=="c51142"))
 print("Marca de botiquín en el mapa y minimapa. Retirada tras recogerlo.")
 assert(aliado.kits==1 and c.saqueados[item[1]]==aliado.id and a.kits==1)
 print("Transferencia de un botiquín con recogida única")
 for h in [a,aliado]:h.imm=0.;h.acto="";h.esc=0.
 c.golpe(enemigo,aliado,400.,"filo");c.golpe(enemigo,a,400.,"filo")
 assert(c.fin>=0 and c.liga.ganadores==[6,7])
 for k in 58:
  s.simular();s.mostrar(.042)
  if k==51:assert(s.actores[4].sk.get_bone_pose_scale(s.actores[4].sk.find_bone("Raiz")).x<.01)
  if k<55:assert(s.piloto==4 and s.actores[4].n.visible)
 assert(s.es and s.piloto==c.campeon and s.actores[6].n.visible and s.actores[7].n.visible)
 print("2,35 s de despedida y celebración en pareja")
 s.iniciar(4,false,true)
 assert(s.actores[4].sk.get_bone_pose_scale(s.actores[4].sk.find_bone("Raiz")).x>.99)
 print("Tamaño restablecido al reaparecer")
 for j in 8:
  var p=s.ui.puesto(13)
  s.tocar(5,p,true);s.tocar(5,p,false);assert(s.fiesta.activa)
  var pos=Vector2(640,346)+Vector2.UP.rotated(TAU*j/8.)*172.
  if j>0:
   s.tocar(5,pos,true);s.tocar(5,pos,false)
   s.tocar(5,pos,true);s.tocar(5,pos,false)
  s.tocar(5,pos,true);s.tocar(5,pos,false);s.simular();s.mostrar(.04167)
  assert(not s.fiesta.activa and c.jugadores[4].acto=="gesto" and c.jugadores[4].emote==j)
  for k in 57:s.simular()
 print("OK · rueda táctil de ocho gestos")
 s.queue_free();await process_frame;quit()
