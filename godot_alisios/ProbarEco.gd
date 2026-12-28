extends SceneTree
func _initialize():call_deferred("test")
func test():
 var c=preload("res://Partida.gd").new()
 var fx=preload("res://Vortice.gd").new()
 for i in 7:
  c.empezar(i,0,true)
  var a=c.jugadores[i];a.p=Vector2(515,985);a.dir=Vector2.RIGHT
  var o=[Vector2.ZERO,Vector2.RIGHT,"",false]
  for k in 240:c.paso([Vector2.ZERO,Vector2.RIGHT,"canalizar",false])
  c.paso(o);assert(a.cd==360 and a.intensidad==240)
  var pts=0;var maxr=0.
  for j in 201:
   c.paso(o)
   if c.zonas.size()>0 and j%3==0:
    var z=c.zonas[0]
    assert(is_equal_approx(z.r*z.r*PI,2800.))
    fx.v.clear();fx.c.clear();fx.residuo(c,i)
    assert(fx.v.size()==fx.c.size() and fx.v.size()%3==0)
    for x in fx.v:
     assert(x.is_finite())
     maxr=maxf(maxr,Vector2(x.x,x.z).distance_to(z.origen))
    pts=maxi(pts,fx.v.size())
  assert(c.zonas.is_empty() and maxr>=719.9 and pts>100)
  for j in (4320-201):c.paso(o)
  c.Pulso.concentrar(c,a);assert(a.canal==0 and absf(a.cd-180.)<.001)
  for j in 4319:c.paso(o)
  c.Pulso.concentrar(c,a);assert(a.canal==0 and a.cd>0.)
  c.paso([Vector2.ZERO,Vector2.RIGHT,"canalizar",false]);assert(a.canal==1)
  print(c.N[i]," · eco ",snappedf(maxr*2.,.1)," m de diámetro · técnica disponible al paso 8640 · vértices de estela ",pts)
 c.empezar(1,0,true)
 var h=c.jugadores[1];h.p=Vector2(515,985)
 var rival=c.jugadores[2];rival.vivo=true;rival.flight=false;rival.p=h.p+Vector2.RIGHT*3.
 c.blanco_practica=2
 c.Pulso.impactar(c,{id=2,pasos=240,origen=rival.p,lugar=rival.p})
 assert(h.hielo>1.5)
 var ini=h.p
 for i in 35:c.paso([Vector2.DOWN,Vector2.DOWN,"",false])
 assert(h.p==ini)
 for i in 14:c.paso([Vector2.DOWN,Vector2.DOWN,"",false])
 assert(h.hielo<=0 and h.p!=ini)
 var nuevo=c.jugadores[0];nuevo.flight=false;nuevo.vivo=true;nuevo.p=rival.p+Vector2.RIGHT*1.8
 var aliado=c.jugadores[4];aliado.flight=false;aliado.vivo=true;aliado.p=rival.p+Vector2.UP*1.8;aliado.grupo=rival.grupo
 for j in 6:c.paso([Vector2.ZERO,Vector2.DOWN,"",false])
 assert(nuevo.hielo>.7 and aliado.hielo==0. and h.hielo==0.)
 for j in 39:c.paso([Vector2.ZERO,Vector2.DOWN,"",false])
 assert(nuevo.hielo==0. and h.hielo==0. and aliado.hielo==0.)
 assert(c.eventos.filter(func(e):return e[2]=="congelar" and e[3]==nuevo.id).size()==1)
 print("OK · congelación inicial y tardía, deshielo, aliados y una sola inmovilización por campo")
 quit()
