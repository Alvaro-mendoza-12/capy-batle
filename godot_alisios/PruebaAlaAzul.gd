extends SceneTree
func _initialize():call_deferred("prueba")

func prueba():
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l);l.set_process(false)
 await process_frame
 var s=l.s;var c=s.c
 s.pruebas_ui=true
 assert(l.ui.boton_en(Vector2(552,50))=="ave")
 l.candidato=4;l.comando("ave");s.set_physics_process(false)
 assert(s.guardiana.grupos.size()==36 and s.guardiana.pistas.size()==10404)
 var g=c.ave;var a=c.jugadores[4]
 assert(c.practica and g.ensayo and s.piloto==4)
 var salud=[100.];var poses=0;var plumas=false;var despeje=false
 for k in 555:
  s.simular()
  if k%3==0:
   s.mostrar(.041)
   if s.guardiana.visible:
    poses+=1
    for parte in s.guardiana.grupos:
     assert(parte.global_transform.is_finite())
     if not parte.visible:despeje=true
    for i in range(18,36):
     var pluma=s.guardiana.grupos[i]
     assert(not pluma.visible or not s.guardiana.ante_camara(s.ojo,pluma.global_position,2.15))
   if g.estado==g.ATAQUE and g.turno>34 and g.turno<52:
    var u=s.guardiana.grupos[-1].global_position
    if Vector2(u.x,u.z).distance_to(g.marca)<6.:plumas=true
  if a.hp!=salud[-1]:salud.append(a.hp)
  assert(a.hp>=20 and a.vivo and not a.caido and c.fin<0)
 print("Secuencia de vida ",salud," · poses ",poses," · corona ",plumas)
 assert(salud==[100.,72.,44.,20.] and poses>75 and plumas and despeje)
 assert(g.hp==g.VIDA and g.estado==g.DORMIDA and g.retiradas==1)
 s.opcion("inicio")
 assert(l.estado==l.PUERTO and not s.guardiana.visible)
 l.comando("ave");s.set_physics_process(false)
 g=c.ave;a=c.jugadores[s.piloto]
 for k in 58:s.simular();s.mostrar(.041)
 assert(g.estado==g.ATAQUE)
 a.cam=s.ojo.global_position
 a.ray=(Vector3(g.p.x,g.y,g.p.y)-a.cam).normalized()
 assert(c.puntero(a,a.cam,a.ray).id==g.ID_AVE)
 c.disparo(a);assert(g.hp<g.VIDA and a.bajas==0)
 c.Pulso.impactar(c,{id=a.id,pasos=240,lugar=a.p,origen=a.p})
 assert(g.hp<=g.VIDA-24.)
 g.herir(c,a,1000000.)
 assert(g.hp==g.UMBRAL and g.estado==g.RETIRADA)
 for k in 192:
  var antes=g.hp
  g.herir(c,a,1000000.);s.simular()
  if k%6==0:s.mostrar(.041)
  assert(g.hp>=antes and a.hp==100. and a.bajas==0)
 assert(g.hp==g.VIDA)
 print("OK · tiro, poder, daño excesivo y recuperación durante el vuelo")
 s.opcion("inicio")
 c.empezar(-1,1,false,false,60,4)
 g=c.ave;a=c.jugadores[0]
 var b=c.jugadores[31]
 for h in c.jugadores:h.flight=true
 for h in [a,b]:
  h.p=Vector2(505,975);h.flight=false;h.enCasa=false;h.fuera=false
 g.p=a.p+Vector2.RIGHT*17.;g.y=c.suelo(a.p)+5.
 g.marca=a.p;g.objetivo=0;g.estado_nuevo(g.ATAQUE)
 a.esc=12.;g.atacar(c,a);assert(a.hp==84. and a.esc==0.)
 a.hp=30.;a.imm=.1;g.atacar(c,a);assert(a.hp==30.)
 a.imm=0.;a.enCasa=true;g.atacar(c,a);assert(a.hp==30.)
 a.enCasa=false;g.marca=a.p+Vector2(0,6);g.atacar(c,a);assert(a.hp==30.)
 g.marca=a.p;a.dir=Vector2.RIGHT
 assert(c.poner_barrera(a));g.atacar(c,a);assert(a.hp==30.)
 c.barreras.clear();g.atacar(c,a);assert(a.hp==20 and not a.caido)
 a.hp=3.;g.atacar(c,a);assert(a.hp==3. and a.vivo)
 a.hp=100.;g.herir(c,a,999.);assert(g.hp==g.UMBRAL)
 for k in 192:
  c.tick+=1;g.paso(c)
  assert(g.objetivo<0)
 assert(g.hp==g.VIDA and g.estado==g.PATRULLA)
 c.tick=300;c.reloj=12.5
 g.p=b.p+Vector2.RIGHT*12.;g.paso(c)
 assert(g.objetivo==31 and g.hp==g.VIDA)
 b.caido=true;g.paso(c);assert(g.estado==g.RETIRADA)
 assert(c.activos==60 and c.liga.ganadores.is_empty())
 print("OK · cobertura, escudo, esquiva, mínimos de vida y cambio de objetivo al 100 %")
 for h in c.jugadores:h.flight=true
 g=c.Guardiana.new();g.iniciar(c)
 var vistos={}
 for k in 20000:
  c.tick+=1;c.reloj+=c.DT;g.paso(c)
  if g.p.distance_to(g.ruta[g.tramo])<8.:vistos[g.tramo]=true
  if vistos.size()==10:break
 assert(vistos.size()==10)
 print("OK · recorrido de ocho pueblos y dos cruces del interior")
 quit()
