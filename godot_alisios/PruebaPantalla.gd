extends SceneTree
func _initialize():call_deferred("probar")
func probar():
 var ui=preload("res://Horizonte.gd").new()
 root.add_child(ui)
 ui.inicio=false;ui.espectador=false
 for i in 45:assert(ui.miniatura(i).get_width()==384)
 for tam in [Vector2i(1280,720),Vector2i(1600,720),Vector2i(2400,1080),Vector2i(1536,686),Vector2i(2048,1536)]:
  root.size=tam
  await process_frame
  var visible=root.get_visible_rect().size
  assert(absf(visible.aspect()-Vector2(tam).aspect())<.003)
  var centro=ui.get_global_transform()*Vector2(640,360)
  assert(centro.distance_to(visible/2.)<1.)
  for i in 16:
   var original=ui.puesto(i)
   var v=ui.get_global_transform()*original
   assert(Rect2(Vector2.ZERO,visible).has_point(v))
   var e=InputEventScreenTouch.new()
   e.position=v
   var punto=ui.make_input_local(e).position
   assert(punto.distance_to(original)<.01)
   assert(ui.tocar(punto)==i)
  print("Pantalla ",tam," vista ",visible," · 16 controles")
 quit()
