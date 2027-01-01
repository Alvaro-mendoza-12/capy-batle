extends SceneTree
# Contrato de pruebas para el importador de Unity. No escribir en los datos de una partida real.
func _initialize():call_deferred("probar")
func probar():
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l);l.set_process(false)
 l.sesion="qa-lab55"
 l.destino="user://qa-lab55-%d.jsonl"%Time.get_ticks_usec()
 var s=l.s
 s.set_physics_process(false)
 for i in 6:
  var n=50 if i<2 else 60
  s.iniciar(3,false,false,false,2,n,1 if n==50 else 2)
  s.ronda_id=4300000000+i
  var c=s.c
  c.reloj=24.+i
  if i==1:
   c.fin=c.reloj;c.liga.ganadores=[3];c.jugadores[3].bajas=6
  else:
   for id in c.liga.miembros[c.jugadores[3].grupo]:
    c.liga.eliminar(c,c.jugadores[id],-1,"zona")
  l.resultado();l.resultado()
 var filas=FileAccess.get_file_as_string(l.destino).strip_edges().split("\n")
 assert(filas.size()==6)
 for i in filas.size():
  var fila=JSON.parse_string(filas[i])
  assert(fila.id==l.sesion and fila.ronda==4300000000+i and fila.segundos==24+i)
  assert(fila.puesto==[50,1,59,59,59,59][i])
  print(filas[i])
 DirAccess.remove_absolute(ProjectSettings.globalize_path(l.destino))
 print("OK · Seis rondas, seis filas con identificadores de 64 bits y dos intentos de registro por ronda")
 quit()

