extends SceneTree
# Extrae del propio juego los iconos y los valores base del editor portátil.
func _initialize():
 var ui=preload("res://Horizonte.gd").new()
 var mundo=preload("res://Partida.gd").new()
 mundo.empezar(0,0,true);ui.inicio=false;ui.entrar_editor()
 var d=mundo.tablero()
 ui.componer(d,0,false)
 var estilos=[]
 for i in ui.centros.size():
  ui.cmd=[];ui.icon(i,0.,0.,ui.hit[i]);estilos.append(ui.cmd.duplicate(true))
 var datos={"base":[ui.fabrica(0),ui.fabrica(1),ui.fabrica(2)],"n":ui.teclas,"r":ui.hit,"icons":estilos}
 var sellos=[]
 for i in 7:
  ui.piloto=i;ui.cmd=[];ui.icon(2,0.,0.,ui.hit[2])
  sellos.append({nombre=mundo.N[i],efecto=mundo.PODER[i],contrario=mundo.N[mundo.Pulso.VENCE[i]],color=ui.Sello.TINTA[i],dibujo=ui.cmd.duplicate(true)})
 datos.sellos=sellos
 var f=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
 f.store_string(JSON.stringify(datos));f.close();ui.free();quit()
