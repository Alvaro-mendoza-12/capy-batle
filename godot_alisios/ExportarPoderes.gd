extends SceneTree
func _initialize():
 var fx=preload("res://Cenit.gd").new()
 var f=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
 var camaras=JSON.parse_string(FileAccess.get_file_as_string(OS.get_cmdline_user_args()[1]))
 for id in 7:
  var n=0
  for k in 72:
   fx.v.clear();fx.c.clear()
   var toma=camaras[id][k]
   var ang=toma[0]
   fx.vista=Vector3(-sin(ang),toma[4],-cos(ang)).normalized()
   var q=Vector3(0,.042 if id==3 else .07,0)
   if k<18:
    var t=10.*k/18.
    fx.preparando(null,id,q if id<3 else q+Vector3.FORWARD*6.,q,Vector3.FORWARD,24.*t,t)
   else:fx.liberar_amplio(id,q,q+Vector3.FORWARD*6,(k-18)/54.,240)
   var cantidad=fx.v.size();n+=cantidad
   f.store_32(cantidad);f.store_buffer(fx.v.to_byte_array())
   f.store_buffer(fx.c.to_byte_array())
  print(id," · 72 fotogramas   ",n/3," caras en secuencia")
 f.close();quit()
