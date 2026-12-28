extends SceneTree
const P=preload("res://Pulso.gd")
var c=preload("res://Partida.gd").new()
var neutro=[Vector2.ZERO,Vector2.RIGHT,"",false,false]
var mantener=[Vector2.ZERO,Vector2.RIGHT,"canalizar",false,false]
func _initialize():call_deferred("probar")
func listo(a):
 a.p=Vector2(323,1043);a.dir=Vector2.RIGHT;a.arma=-1;a.sel=-1
func probar():
 for id in 7:
  for n in [0,1,12,17,18,24,60,120,180,239,240,400]:
   c.empezar(id,0,true)
   var a=c.jugadores[id];listo(a)
   for i in n:c.paso(mantener)
   if n==0:c.paso([Vector2.ZERO,Vector2.RIGHT,"especial",false,false])
   assert(a.canal==mini(n,240))
   for i in 65:c.paso(neutro)
   var magia=c.pulsos.filter(func(e):return e[2]=="magia")
   var ondas=c.eventos.filter(func(e):return e[2]=="onda")
   assert(magia.size()==1 and ondas.size()==1,str([id,n,ondas.size()]))
   assert(magia[0][8]==mini(n,240))
   assert(is_equal_approx(float(ondas[0][4]),clampf(2800.*n/240.,20.,2800.)))
   if n>=18:assert(ondas[0][0]==magia[0][0]+roundi(P.TIEMPO[id]*54.))
  c.empezar(id,0,true)
  var a=c.jugadores[id];listo(a)
  c.reto(a)
  assert(c.blanco_practica==P.VENCE[id])
  var energia=a.hp+a.esc
  for i in 160:c.paso(mantener)
  var bloqueos=c.eventos.filter(func(e):return e[2]=="contrarrestar")
  assert(bloqueos.size()==1 and a.burn<=0. and a.lento<=0. and a.imp.length()<.001,str([id,bloqueos,a.hp,a.esc]))
  print(c.N[id]," frena a ",c.N[P.VENCE[id]]," · daño neto ",energia-a.hp-a.esc)
  for dt in [-.05,.05]:
   c.empezar(id,0,true)
   a=c.jugadores[id];listo(a)
   var b=c.jugadores[(id+1)%7];b.vivo=true;b.p=a.p+Vector2.RIGHT*(P.radio(240)+dt)
   b.hp=100.;b.esc=0.;b.imm=0.;b.flight=false
   assert(c.vera(a.p,b.p))
   P.impactar(c,{id=id,pasos=240,lugar=a.p,origen=a.p})
   assert((b.hp<100)==(dt<0.),str([id,dt,b.hp]))
 c.empezar(3,0,true)
 var a=c.jugadores[3];listo(a);c.fortificar(a.p)
 var piedra=c.piedras[-1]
 assert(piedra.p.distance_to(a.p)<12.61)
 assert(c.bloqueado(piedra.p))
 assert(c.poner_barrera(a))
 var ataque={id=3,pasos=239,lugar=a.p,origen=a.p}
 P.impactar(c,ataque)
 assert(piedra.vida==1. and c.barreras[0].vida==72.)
 ataque.pasos=240;P.impactar(c,ataque)
 assert(not c.bloqueado(piedra.p) and c.barreras[0].vida==0)
 print("OK · 84 cargas, 7 defensas, 14 posiciones de borde, barrera y cobertura")
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true;s.ui.resetear();s.opcion("id3");s.opcion("practica")
 var ficha=s.ui.puntos[2];var pos=Vector2(ficha[0],ficha[1])
 var h=s.c.jugadores[3]
 assert(s.ui.tocar(pos)==2)
 s.tocar(7,pos,true)
 for i in 120:s.simular()
 s.mostrar(.025)
 assert(h.canal==120 and s.c.tablero().heroes[3].area==1400.)
 assert(s.ui.cmd.any(func(z):return z[0]==1 and z[3]=="1400 m²"))
 s.tocar(7,Vector2(0,0),false);s.simular()
 assert(h.canal==0 and h.intensidad==120 and h.cd>0)
 s.opcion("restaurar");h=s.c.jugadores[3]
 var q=InputEventKey.new();q.keycode=KEY_Q;q.pressed=true;s._input(q)
 for i in 240:s.simular()
 assert(h.canal==240 and h.cd==0.)
 for i in 314:s.simular()
 assert(h.canal==240 and h.cd==0.)
 q.pressed=false;s._input(q);s.simular()
 assert(h.canal==0 and h.intensidad==240 and h.cd>0.)
 assert(s.c.pulsos.filter(func(e):return e[2]=="magia").size()==1)
 s.opcion("restaurar");h=s.c.jugadores[3]
 s.tocar(9,pos,true)
 for i in 30:s.simular()
 s.opcion("ajuste");s.opcion("cerrar");s.simular();assert(h.canal==0 and h.cd==0.)
 print("OK · control táctil, medidor de área, teclado, pulsación prolongada y pausa")
 s.queue_free();await process_frame;quit()
