extends SceneTree
func _initialize():call_deferred("probar")
func probar():
 var c=preload("res://Partida.gd").new()
 var fx=preload("res://Vortice.gd").new()
 c.empezar(59,2,false,false,60,4)
 var yo=c.jugadores[59]
 var origen=Vector2(515,985);var radio=c.Pulso.radio(240)
 for a in c.jugadores:
  a.flight=false;a.p=origen+Vector2.RIGHT.rotated(a.id*2.4)*(2.+a.id*.24)
  c.zonas.append({id=a.id,tipo=a.tipo,exentos={},helados={},origen=a.p,inicio=0,fin=126,r=radio,f=1.})
 c.tick=36;c.reloj=1.5
 for calidad in [0,1,2]:
  fx.nivel=calidad;fx.v.clear();fx.c.clear()
  fx.residuo(c,yo.id)
  print("Perfil ",calidad," · 60 campos a la vez · ",fx.v.size()/3," triángulos")
  assert(fx.v.size()%3==0 and fx.v.size()==fx.c.size())
  assert(fx.prioridad.has(yo.id) and fx.prioridad.size()==[2,3,5][calidad])
  assert(fx.v.size()/3<48000)
  for pt in fx.v:assert(pt.is_finite())
 print("OK · geometría finita en los tres perfiles")
 quit()
