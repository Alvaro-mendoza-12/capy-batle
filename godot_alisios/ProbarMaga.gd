extends SceneTree
func _initialize():
 var fx=preload("res://Colosos.gd").new()
 var p=Vector3(0,.042,0)
 for nivel in 3:
  fx.nivel=nivel
  var total=0;var maxi0=0
  var tr0=Time.get_ticks_msec()
  for i in range(0,144,2):
   var f=float(i)/2.
   fx.v.clear();fx.c.clear()
   var d=Vector3(cos(.24*f),0,sin(.24*f))
   # Barrido rasante, cenital y un giro de cámara.
   fx.vista=(Vector3(sin(i*.09),1.65*sin(i*.184),cos(i*.09))).normalized() if i%17 else Vector3.UP
   if f<18:fx.antes(3,p,d,f/18.)
   else:fx.liberar(3,p,p+d*8.,(f-18.)/54.)
   assert(fx.v.size()==fx.c.size() and fx.v.size()%3==0)
   var n=fx.v.size()/3
   if i in [12,36,52,68,89,96,112,128,134]:assert(n>40)
   total+=n;maxi0=maxi(maxi0,n)
  print("Nivel ",nivel," · media ",total/72," y pico ",maxi0," triángulos")
 print("OK · 216 fases de la maga con tres calidades y cámara móvil")
 var c=load("res://Partida.gd").new()
 c.empezar(3,0,true)
 var a=c.jugadores[3];a.p=Vector2(866,-466);a.dir=Vector2.RIGHT
 assert(c.entrenar(a))
 var rival=c.jugadores[c.blanco_practica]
 var vida=rival.hp;var tap=0
 for i in 98:
  c.paso([Vector2.ZERO,Vector2.RIGHT,"especial" if i==0 else "",false,false])
  if rival.hp<vida:
   if not tap:assert(i==18)
   print("Daño en ",i,"/24 s   ",vida," → ",rival.hp)
   vida=rival.hp
   tap+=1
 assert(tap>=2 and vida==72.)
 assert(c.pulsos.filter(func(x):return x[2]=="magia" and x[1]==3).size()==1)
 print("OK · un disparo y quemadura en la diana a 8 m, sin daño adicional por la explosión visual")
 quit()
