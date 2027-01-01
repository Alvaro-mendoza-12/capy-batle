extends SceneTree
func _initialize():call_deferred("test")
func test():
 root.size=Vector2i(1536,686)
 for hz in [30,15,10,5,3]:
  var l=preload("res://Puerto.tscn").instantiate()
  root.add_child(l);l.set_process(false)
  await process_frame
  var n=0
  while l.estado==l.ESPERA and n<3000:
   l._process(1./hz)
   n+=1
  var g=0
  while l.viaje.fase==l.viaje.GLOBO and g<3000:
   l._process(1./hz)
   g+=1
  print("Hz ",hz," espera ",n/float(hz)," globo ",g/float(hz)," total hasta caída ",(n+g)/float(hz))
  l.queue_free()
  await process_frame
 quit()
