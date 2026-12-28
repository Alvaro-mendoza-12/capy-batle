extends SceneTree
func _initialize():
 var ui=preload("res://Horizonte.gd").new()
 var c=preload("res://Partida.gd").new()
 c.empezar(0,0,true)
 ui.inicio=false;ui.entrar_editor()
 var d=c.tablero();var arr=[]
 for k in 3:
  ui.editar_opcion("edperfil"+str(k));ui.elegido=6
  ui.mover(6,Vector2(1000,305));ui.ajustar(6,1.53);ui.tintas[6]=.64
  arr.append(ui.componer(d,0,false).duplicate(true))
 ui.salir_editor(false);ui.ajuste=true
 for k in [0,2]:
  ui.tab=k;arr.append(ui.componer(d,0,false).duplicate(true))
 var destino=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
 destino.store_string(JSON.stringify(arr));destino.close();ui.free();quit()
