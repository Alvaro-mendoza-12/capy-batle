extends SceneTree
func _initialize():
 var fx=preload("res://Colosos.gd").new()
 var f=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
 for id in [3]:
  var n=0
  for k in 72:
   fx.v.clear();fx.c.clear()
   var ang=-.83+.069*k if k<19 else (-.845-.021*(k-19) if k<27 else -.63+.012*(k-27))
   var altura=(.21-.015*k if k<19 else (.22 if k<27 else .43-.32*smoothstep(27.,45.,k)+.29*smoothstep(52.,71.,k)))
   fx.vista=Vector3(-sin(ang),altura,-cos(ang)).normalized()
   var q=Vector3(0,.042 if id==3 else .07,0)
   if k<18:fx.antes(id,q,Vector3.FORWARD,k/18.)
   else:fx.liberar(id,q,q+Vector3.FORWARD*6,(k-18)/54.)
   var cantidad=fx.v.size();n+=cantidad
   f.store_32(cantidad);f.store_buffer(fx.v.to_byte_array())
   f.store_buffer(fx.c.to_byte_array())
  print(id," · 72 fotogramas   ",n/3," caras en secuencia")
 f.close();quit()
