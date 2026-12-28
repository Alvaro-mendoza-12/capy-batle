extends SceneTree
func _initialize():call_deferred("run")
func run():
 var c=preload("res://Partida.gd").new()
 var total=0
 for i in range(15):
  for tam in [1,2,4]:
   var n=50 if tam==1 else 60
   c.empezar(-1,i,false,false,n,tam)
   assert(c.liga.usados.size()==n)
   for h in c.jugadores:
    assert(h.p.is_finite() and not c.bloqueado(h.p,.57))
    assert(c.vera(h.p,h.home))
    for otro in c.jugadores:
     if otro.id>h.id:assert(h.p.distance_squared_to(otro.p)>=6.25)
    total+=1
  print("Salida ",i," · 50 individuales, 30 dúos, 15 escuadras")
 print("OK · ",total," inicios válidos en 45 distribuciones, sin solapamientos")
 quit()
