extends SceneTree
# Contrato táctil de la entrada desde Unity con héroe 3 en individual.
func _initialize():call_deferred("probar")
func toque(l,p):
 l.dedo(5,p,true);l.dedo(5,p,false)
func probar():
 var l=preload("res://Puerto.tscn").instantiate()
 root.size=Vector2i(1612,720)
 root.add_child(l);l.set_process(false)
 var s=l.s;var c=s.c;var u=s.ui
 var detalle=s.nivel.detalle_movil
 assert(detalle.barrios.size()==8)
 var centros=0
 for grupo in detalle.barrios:centros+=grupo[2].size()
 assert(centros==383)
 assert(detalle.cambios<detalle.construcciones.size())
 var visibles=0
 for zona in detalle.vecinos:visibles+=detalle.sectores[zona].size()
 assert(visibles>0 and visibles<=275)
 var w=l.isla_espera
 for perfil in 3:
  u.aplicar_diseno(u.fabrica(perfil))
  l.ui.queue_redraw()
  await process_frame
  for i in l.ui.ACCIONES:assert(l.ui.boton_en(u.puesto(i))==l.ui.ACCIONES[i])
 u.aplicar_diseno(u.fabrica(0));l.ui.queue_redraw();await process_frame
 toque(l,u.puesto(14));l._process(.04);assert(l.animacion=="Agachado")
 toque(l,u.puesto(15));l._process(.04);assert(l.animacion=="Tendido")
 toque(l,u.puesto(13));l._process(.04);assert(l.animacion=="Gesto")
 toque(l,u.puesto(10));l._process(.04);assert(w.carrera)
 toque(l,u.puesto(10))
 var inicio=w.posicion
 l.dedo(0,u.puesto(0)+Vector2.RIGHT*60.,true)
 l.dedo(2,Vector2(690,370),true)
 toque(l,u.puesto(6))
 assert(w.salto>0. and l.tocar_mando==0 and l.tocar_giro==2)
 for i in 4:l._process(.04)
 assert((w.posicion-inicio).dot(Vector2(-cos(w.yaw),sin(w.yaw)))>0.)
 var yaw=w.yaw
 l.arrastre(2,Vector2(750,370),Vector2(60,0))
 assert(w.yaw<yaw)
 l.dedo(0,Vector2.ZERO,false);l.dedo(2,Vector2.ZERO,false)
 var mapa=Vector2(99-u.Pantalla.margen(u),99)
 toque(l,mapa);assert(l.mapa_abierto)
 l.ui.queue_redraw();await process_frame
 toque(l,l.ui.CARTA.position+Vector2(8,8));assert(l.marca_vuelo==Vector2.INF and l.mapa_abierto)
 l.atras();assert(not l.mapa_abierto and not l.pausa)
 l.comando("embarcar");l.ui.queue_redraw();await process_frame
 for grupo in detalle.barrios:
  assert(grupo[0].visible)
  for casa in grupo[2]:assert(not casa.visible)
 toque(l,mapa);assert(l.mapa_abierto)
 l._process(.05);await process_frame
 var destino=Vector2(347,1041)
 toque(l,l.ui.CARTA.get_center()+destino*628./4000.)
 assert(not l.mapa_abierto and l.marca_vuelo.distance_to(destino)<.01)
 l._process(.04);await process_frame
 l.comando("salto")
 for i in 1800:
  l._process(.04)
  if l.estado==l.RONDA:break
 assert(l.estado==l.RONDA)
 s.set_physics_process(false)
 var a=c.jugadores[3]
 assert(a.marca.distance_to(destino)<.01 and not c.bloqueado(a.p,.4))
 var sitio=a.p
 var suelo=c.suministros
 var item=suelo.todas.filter(func(o):return o[4]==0)[0]
 a.p=item[0];a.flight=false;a.acto=""
 suelo.recoger_al_pasar(c,a)
 assert(c.saqueados.has(item[1]) and a.arma==item[3])
 var otro=suelo.todas.filter(func(o):return o[4]==0 and o[3]!=item[3])[0]
 a.p=otro[0];suelo.recoger_al_pasar(c,a)
 assert(not c.saqueados.has(otro[1]) and a.arma==item[3])
 a.p=sitio
 var b=c.jugadores[8]
 b.p=a.p+Vector2.RIGHT*4.;b.flight=false;a.flight=false;a.imm=0.
 c.golpe(b,a,10,"balas")
 assert(a.t_impacto==c.reloj)
 s.rotular()
 assert(u.cmd.any(func(x):return x[0]==3 and str(x[5]).begins_with("ff5744")))
 c.liga.eliminar(c,a,b.id,"libre")
 s.rotular()
 assert(a.autor==8 and a.causa=="Puños" and c.drops.size()>0)
 s.simular();assert(s.piloto==3 and not s.es)
 for i in 60:s.simular()
 assert(s.es and s.piloto==8)
 s.rotular()
 assert(u.tocar(Vector2(100,348))=="inicio")
 print("OK · 3 perfiles, 3 dedos, postura, rumbo, mapa y marca, daño y cámara del rival. Bosque en el puerto: ",visibles," grupos activos. Casas: ",centros)
 quit()
