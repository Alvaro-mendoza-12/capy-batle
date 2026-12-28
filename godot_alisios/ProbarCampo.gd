extends SceneTree
func _initialize():call_deferred("run")
func pulsa(s,p):
 s.tocar(3,p,true)
 s.tocar(3,p,false)
func avanza(s,n):
 for k in n:
  s.simular()
  s.mostrar(1./24.)
func run():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true;s.ui.resetear()
 for i in 7:
  s.opcion("id"+str(i));s.opcion("practica");s.mostrar(.042)
  var a=s.c.jugadores[i]
  pulsa(s,s.ui.partes.filter(func(x):return x[1]=="diana")[0][0].get_center());avanza(s,6)
  var id=s.c.blanco_practica
  print(i," diana ",id," mira ",s.en_mira)
  assert(id>=0 and s.en_mira==id)
  var b=s.c.jugadores[id]
  pulsa(s,Vector2(1183,265));avanza(s,14)
  print("ads ",s.ads," mira ",s.en_mira)
  assert(s.ads and s.en_mira==id)
  pulsa(s,Vector2(1172,505));avanza(s,30)
  print("impacto ",100.-b.hp)
  assert(b.hp<100. and b.hp>0.)
  var vida=b.hp
  pulsa(s,Vector2(246,101));avanza(s,4)
  assert(a.campo==0 and s.en_mira<0)
  pulsa(s,Vector2(1172,505));avanza(s,32)
  assert(b.hp==vida and s.c.eventos.any(func(e):return e[2]=="bloqueo"))
  pulsa(s,s.ui.partes.filter(func(x):return x[1]=="diana")[0][0].get_center());avanza(s,5);assert(s.c.blanco_practica==-1)
  s.stick=Vector2(-.75,0.);avanza(s,7)
  s.activar("recargar");avanza(s,2)
  assert(a.vel>.2 and a.acto=="recargar" and s.actores[i].pieza.visible)
  print(s.c.N[i]," · OK diana táctil, ADS, daño, barrera, recarga en movimiento")
  s.opcion("inicio")
 print("OK · 7 circuitos completos")
 quit()
