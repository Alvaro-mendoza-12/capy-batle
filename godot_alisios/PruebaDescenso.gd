extends SceneTree
func _initialize():
 var c=preload("res://Partida.gd").new()
 c.empezar(2,4,false,false,60,4)
 var mayor=0.;var n=0
 for k in 112:
  c.semilla=k%15
  var v=preload("res://Descenso.gd").new();v.empezar(c,k%7)
  var vio=false
  for j in 3000:
   if k%5!=0 and j==k%350:v.saltar()
   if k%6==1 and j==k%350+27:v.saltar()
   v.avanzar(c,1./24.,Vector2.from_angle(k*.536) if k%3 else Vector2.ZERO)
   if v.fase==v.VELA:vio=true
   if v.fase==v.SUELO:break
  if v.fase!=v.SUELO or not vio or not v.libre(c,v.p):
   print("Fallo ",k," ",v.fase," ",v.p," ",v.z);quit(1);return
  mayor=maxf(mayor,v.reloj);n+=1
 print("OK · ",n," descensos con 60 actores. Tiempo máximo ",mayor)
 quit()
