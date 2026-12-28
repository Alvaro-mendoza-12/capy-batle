extends SceneTree
func _initialize():
 var ui=preload("res://Horizonte.gd").new()
 var ruta=OS.get_cmdline_user_args()[0]
 ui.entrar_editor()
 assert(ui.importar_hud(ruta))
 assert(ui.perfil==1)
 ui.salir_editor(false)
 assert(ui.perfil==0 and ui.puesto(6)==Vector2(1148,640))
 ui.entrar_editor();assert(ui.importar_hud(ruta));ui.salir_editor(true)
 assert(ui.guardar("user://prueba_portatil.cfg")==OK)
 ui.resetear();ui.cargar("user://prueba_portatil.cfg");assert(ui.perfil==1)
 ui.entrar_editor();ui.editar_opcion("edperfil0")
 assert(ui.puesto(6)==Vector2(973,298) and is_equal_approx(ui.tamanos[6],1.54) and is_equal_approx(ui.tintas[6],.68))
 var malo=ui.tomar_diseno()
 malo[0][6]=malo[0][3].duplicate()
 assert(not ui.distribucion_valida(malo) and ui.puesto(6)==Vector2(973,298))
 print("OK · CFG del simulador en Godot. Cancelación, guardado, recarga, tres perfiles y rechazo de solapes.")
 ui.free();quit()
