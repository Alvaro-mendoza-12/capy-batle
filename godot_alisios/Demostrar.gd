extends SceneTree
const HUD=preload("res://Horizonte.gd")
const BR=preload("res://Partida.gd")
func _initialize():
 var dir=OS.get_cmdline_user_args()[0]
 var c=BR.new();c.empezar()
 var ui=HUD.new();ui.inicio=false
 var out=FileAccess.open(dir+"/ajustes.jsonl",FileAccess.WRITE)
 var dest=Vector2(1180,511)
 for k in 218:c.paso()
 for k in 240:
  if k==16:
   assert(ui.tocar(Vector2(1231,42))==8);ui.ajuste=true
  if k in [31,39]:
   assert(ui.tocar(Vector2(927,220))=="mas0");ui.escala+=.05
  if k==60:
   assert(ui.tocar(Vector2(812,414))=="mover");ui.ajuste=false;ui.editar=true
  if k>=74 and k<=109:
   dest=Vector2(1180,511).lerp(Vector2(835,384),smoothstep(74.,109.,k));ui.mover(1,dest)
  if k==127:
   assert(ui.tocar(Vector2(640,130))=="listo");ui.editar=false;ui.ajuste=true
  if k==151:
   assert(ui.tocar(Vector2(915,149))=="cerrar");ui.ajuste=false
  if k==174:
   assert(ui.tocar(Vector2(276,655))=="bolsa");ui.bolsa=true
  if k==221:ui.bolsa=false
  ui.componer(c.tablero(),0,false,"")
  if ui.editar and k in range(74,110):
   ui.cir(dest.x,dest.y,19,"fffffff0");ui.cir(dest.x,dest.y,30,"ffcf68",4)
  for evento in [[16,1231,42],[31,927,220],[39,927,220],[60,812,414],[127,640,130],[151,915,149],[174,276,655],[221,508,475]]:
   var u=k-evento[0]
   if u<0 and u>=-6:
    ui.cir(evento[1],evento[2],14,"ffffffdd");ui.cir(evento[1],evento[2],36+u*3,"ffcf68",3)
  if k in range(152,174) or k>=221:
   ui.rect(461,86,358,47,"0a2139ee");ui.txt(640,118,"HUD PERSONALIZADO",21,HUD.oro)
  out.store_line(JSON.stringify(ui.cmd))
 print(ui.puntos[1]," posición final, escala ",ui.escala)
 out.close();ui.free();quit()
