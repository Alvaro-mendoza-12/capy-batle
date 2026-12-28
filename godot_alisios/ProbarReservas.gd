extends SceneTree
func _initialize():call_deferred("prueba")
func tiene(p,c,n):
 var lineas=p.componer(c.tablero(),0,false,"PLAZA")
 for linea in lineas:
  if linea[0]==1 and linea[3]==str(n)+" / "+str(36+28*c.jugadores[0].mochila) and linea[2]==299:return true
 return false
func prueba():
 var p=preload("res://Horizonte.gd").new()
 root.add_child(p)
 p.inicio=false;p.bolsa=true
 var c=preload("res://Partida.gd").new()
 for nivel in 4:
  c.empezar(0,nivel,false);var a=c.jugadores[0];a.flight=false
  a.mochila=nivel;c.municion(a,12)
  assert(tiene(p,c,12))
  assert(c.recibir(a,[0,12,5]) and tiene(p,c,17))
  assert(c.recibir(a,[1,4,9]) and tiene(p,c,9))
  c.seleccionar(a,-1)
  c.municion(a,2);assert(tiene(p,c,11) and a.slots[0][2]==17)
  c.municion(a,500);assert(tiene(p,c,36+28*nivel))
  assert(not c.recibir(a,[1,4,9]))
  assert(not c.recibir(a,[2,4,9]))
  c.seleccionar(a,0);assert(tiene(p,c,17))
 print("OK · Cuatro mochilas. Reserva antes de recoger, dos armas, puños, máximo y duplicados.")
 quit()
