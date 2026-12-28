extends SceneTree
const PanelBR=preload("res://Horizonte.gd")
func _initialize():call_deferred("run")
func run():
 var p=PanelBR.new();root.add_child(p)
 var motor=preload("res://Partida.gd").new()
 motor.empezar(0,0,true)
 var estado=motor.tablero()
 var arr=[]
 for k in 6:
  p.inicio=k==0;p.ajuste=k==1;p.editar=k==2;p.mapa=k==3;p.bolsa=k==4
  arr.append(p.componer(estado,0,false,"LOS MOLINOS").duplicate(true));p.queue_redraw()
  await process_frame
 assert(p.tocar(Vector2(1231,42))==8 and p.tocar(Vector2(94,96))=="mapa")
 for z in [.7,1.,1.2]:
  p.escala=z;p.componer(estado,0,false,"PRUEBA")
  for i in 3:
   var item=["slot0","slot1","libre0"][i]
   for u in [5.,36.,74.]:
    for v in [5.,36.,68.]:
     assert(p.tocar(Vector2(842+i*163+u,84+v))==item)
  p.armeria=true;p.componer(estado,0,false,"PRUEBA")
  for i in 15:
   assert(p.tocar(Vector2(184+(i%5)*224,194+floori(i/5.)*164))=="elegir"+str(i))
  p.armeria=false
 print("OK · Zonas táctiles de las tres posiciones y las quince tarjetas en tres escalas")
 p.mover(1,Vector2(678,362));p.escala=.85;p.guardar("user://test_horizonte.cfg")
 p.resetear();p.cargar("user://test_horizonte.cfg")
 print(p.puntos[1],p.escala);assert(absf(float(p.puntos[1][0])-678)<1 and absf(float(p.puntos[1][1])-362)<1 and is_equal_approx(p.escala,.85))
 var arg=OS.get_cmdline_user_args()
 if arg:
  var f=FileAccess.open(arg[0],FileAccess.WRITE);f.store_string(JSON.stringify(arr));f.close()
 print("OK • Inicio, ajustes, edición, mapa, mochila, HUD y persistencia.")
 quit()
