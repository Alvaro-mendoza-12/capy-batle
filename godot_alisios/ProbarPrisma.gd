extends SceneTree
func _initialize():call_deferred("ensayo")
func avanzar(s,n):
 for i in n:s.simular()
 s.mostrar(1./24.)
func boton(s,k):
 var pt=s.ui.puesto(k)
 assert(s.ui.tocar(pt)==k)
 s.tocar(4,pt,true);s.tocar(4,pt,false)
 avanzar(s,2)
func ensayo():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true;s.ui.resetear()
 for j in 3:
  var mig=s.ui.fabrica(j)
  for row in mig:row.resize(14)
  var vieja=mig[0].duplicate(true)
  s.ui.extender(mig,j)
  assert(s.ui.distribucion_valida(mig) and mig[0].slice(0,14)==vieja)
 print("OK · migración de tres perfiles de 14 a 16")
 var total=0
 for i in 7:
  s.opcion("id"+str(i));s.opcion("practica")
  var m=s.c;var a=m.jugadores[i];var b=s.actores[i]
  var inicio=a.p
  s.stick=Vector2.ZERO
  avanzar(s,4)
  for j in 3:
   s.ui.aplicar_diseno(s.ui.fabrica(j))
   s.rotular()
   boton(s,14);assert(a.postura==1 and a.clip==8)
   boton(s,15);assert(a.postura==2 and a.clip==61)
   boton(s,15);assert(a.postura==0)
  s.ui.resetear()
  s.tecla(KEY_CTRL);avanzar(s,3);assert(a.postura==1)
  s.stick=Vector2.UP;avanzar(s,5);assert(a.clip==9 and a.vel<=1.65)
  s.tecla(KEY_P);avanzar(s,5);assert(a.clip==62 and a.vel<=.83)
  s.stick=Vector2.ZERO;avanzar(s,7)
  s.carrera();avanzar(s,6);assert(a.postura==0 and a.sprint);s.carrera();avanzar(s,6)
  a.p=inicio
  for arma in 15:
   assert(m.elegir_practica(a,arma))
   s.equipar(i,arma);avanzar(s,3)
   for estado in [1,2]:
    if a.postura!=estado:boton(s,13+estado)
    assert(a.postura==estado)
    var viejo=a.carga
    s.activar("disparo");avanzar(s,2)
    assert(b.pieza.visible and a.postura==estado and a.acto=="disparo")
    avanzar(s,m.CAT.DIS[arma]+2);assert(a.carga<viejo)
    s.activar("recargar");avanzar(s,4);assert(a.acto=="recargar" and b.pieza.visible)
    boton(s,13+estado);avanzar(s,3);assert(a.postura==0)
    boton(s,13+estado);avanzar(s,3);assert(a.postura==estado)
    avanzar(s,m.CAT.REC[arma]+2)
    assert(a.carga==viejo and a.postura==estado and b.pieza.visible and s.ojo.transform.is_finite())
    for h in ["Raiz","Cadera","Pecho","Culata","Cabeza","Bota.I","Mano.D"]:
     assert(b.sk.get_bone_global_pose(b.sk.find_bone(h)).is_finite())
    total+=1
  s.activar("salto");avanzar(s,4);assert(a.postura==0 and a.paso_salto==3 and a.air==0.)
  avanzar(s,1);assert(a.air>0.)
  avanzar(s,27)
  print(m.N[i]," · 30 ciclos en dos posturas")
 print("OK · ",total," combinaciones con disparo y recarga, salto desde el suelo y controles táctiles")
 quit()
