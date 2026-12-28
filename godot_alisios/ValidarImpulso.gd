extends SceneTree
var ui=preload("res://Horizonte.gd").new()
var mundo=preload("res://Partida.gd").new()
var fx=preload("res://Vortice.gd").new()
func _initialize():call_deferred("pruebas")
func pruebas():
 mundo.empezar(0,0,true)
 var d=mundo.tablero()
 ui.inicio=false;ui.entrar_editor()
 ui.componer(d,0,false)
 var cantidad=0
 for perfil in 3:
  ui.editar_opcion("edperfil"+str(perfil))
  for k in 16:
   if not ui.cabe(k,ui.puesto(k),ui.radio_de(k)):print("Colisión en perfil ",perfil," control ",k)
   assert(ui.cabe(k,ui.puesto(k),ui.radio_de(k)))
   ui.elegido=k
   for i in 24:
    var altura=ui.puesto(k);var radio=ui.radio_de(k)
    ui.componer(d,0,false)
    assert(ui.tocar(altura)==k)
    var pos=Vector2(365+267*(i/23.),149)
    ui.iniciar_edicion(2,pos);ui.terminar_edicion(2)
    assert(ui.cabe(k,altura,ui.radio_de(k)))
    ui.iniciar_edicion(2,Vector2(pos.x,197));ui.terminar_edicion(2)
    assert(absf(ui.tintas[k]-(.10+.9*i/23.))<.006)
    cantidad+=1
   ui.editar_opcion("edorigen")
 print("OK ",cantidad," pares de ajustes individuales. Tres perfiles y dieciséis controles.")
 ui.editar_opcion("edperfil0");ui.componer(d,0,false)
 var origen=ui.puesto(6)
 ui.iniciar_edicion(3,origen);ui.deslizar(3,Vector2(700,388));ui.terminar_edicion(3)
 assert(ui.puesto(6)==Vector2(700,388))
 ui.editar_opcion("edundo");assert(ui.puesto(6)==origen)
 ui.iniciar_edicion(4,origen);ui.deslizar(4,ui.puesto(0));ui.terminar_edicion(4);assert(ui.puesto(6)==origen)
 ui.elegido=1;ui.ajustar(1,1.27);ui.tintas[1]=.24
 ui.salir_editor(false);assert(ui.tamanos[1]==1. and ui.tintas[1]==.86)
 ui.entrar_editor();ui.elegido=6;ui.ajustar(6,1.37);ui.tintas[6]=.57
 ui.editar_opcion("edperfil1");ui.tintas[1]=.18;ui.editar_opcion("edperfil0");ui.salir_editor(true)
 assert(ui.guardar("user://prueba_impulso.cfg")==OK)
 ui.resetear();ui.cargar("user://prueba_impulso.cfg")
 assert(is_equal_approx(ui.tamanos[6],1.37) and ui.tintas[6]==.57 and ui.perfiles[1][2][1]==.18)
 print("OK · Arrastre, rechazo de solape, deshacer, cancelar y persistencia")
 var casos=0
 for k in 7:
  mundo.empezar(k,0,true)
  var a=mundo.jugadores[k]
  var base=a.p
  for h in 100:
   a.p=base;a.dir=Vector2.from_angle(TAU*h/100.)
   var dir=a.dir
   var mov=Vector2.ZERO
   var cima=0.
   mundo.paso([mov,dir,"salto",h%3==0,false])
   assert(a.clip==7)
   for t in 26:
    mundo.paso([mov,dir,"salto" if t==6 else "",h%3==0,false])
    cima=maxf(cima,a.air)
    if h==0:
     fx.crear_br(mundo,k)
     assert(fx.v.size()==fx.c.size())
   assert(is_equal_approx(cima,.80))
   assert(a.air==0. and a.acto=="")
   assert(not a.tope_salto and a.p.distance_to(base+dir)<.0003)
   casos+=1
  print(mundo.N[k]," · 100 saltos en 100 ángulos")
  var fin=base+Vector2.RIGHT*.88
  mundo.agregar(fin,Vector2(.10,.51),0.)
  a.p=base
  mundo.paso([Vector2.ZERO,Vector2.RIGHT,"salto",false,false])
  for t in 26:mundo.paso([Vector2.ZERO,Vector2.RIGHT,"",false,false])
  assert(a.tope_salto and not mundo.bloqueado(a.p) and a.p.distance_to(base)<.6 and a.air==0.)
 print("OK · ",casos," saltos de 0,80 m por 1,00 m y 7 pruebas contra paredes")
 ui.free();quit()
