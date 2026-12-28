extends SceneTree
func _initialize() -> void:
 call_deferred("pruebas")
func fail(msg: String) -> void:
 push_error(msg)
 quit(2)
func pruebas() -> void:
 for id in ["Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro"]:
  var doc=GLTFDocument.new()
  var state=GLTFState.new()
  var path=ProjectSettings.globalize_path("res://modelos/"+id+".glb")
  var err=doc.append_from_buffer(FileAccess.get_file_as_bytes(path),"",state)
  if err!=OK:
   fail("GLB "+id)
   return
  var inst=doc.generate_scene(state,24)
  root.add_child(inst)
  var skels=inst.find_children("*","Skeleton3D",true,false)
  var players=inst.find_children("*","AnimationPlayer",true,false)
  var pieces=inst.find_children("*","MeshInstance3D",true,false)
  if skels.size()!=1 or players.size()!=1 or pieces.size()<20:
   fail("Estructura "+id)
   return
  var sk=skels[0]
  var pl=players[0]
  for mesh in pieces:
   for j in range(mesh.mesh.get_surface_count()):
    var mat=mesh.mesh.surface_get_material(j)
    if not mat or not mat.vertex_color_use_as_albedo:
     fail("Falta color en "+mesh.name)
     return
  for anim in ["Reposo","Caminar","Correr","Gesto","Agacharse","Guardia","Ataque","Salto","Agachado","Avance bajo","Especial","Giro360","Esquiva","Impacto","Caida","Victoria","PasoLateral","Disparo","Recarga","Curar","Recoger","Planear","Tajo","Estocada","Apuntar","CarreraArmada","Aterrizar"]+preload("res://Catalogo.gd").CLIPS+["Tendido","Reptar"]:
   if not pl.has_animation(anim):
    fail("No hay "+anim)
    return
   var clip=pl.get_animation(anim)
   clip.loop_mode=Animation.LOOP_LINEAR
   pl.play(anim)
   var change=0.
   var old=[]
   for t in range(roundi(clip.length*24)+1):
    pl.seek(t/24.,true)
    pl.advance(0)
    for j in sk.get_bone_count():
     var tr=sk.get_bone_global_pose(j)
     if not tr.is_finite():
      fail("Transformación")
      return
     if t==0:old.append(tr)
     else:change=maxf(change,(tr.origin-old[j].origin).length())
   if change<.003:
    fail("Sin movimiento "+id+" "+anim)
    return
   print(id," ",anim," ",clip.length," s   Δ ",snappedf(change,.0001))
  inst.free()
 print("VALIDADOS 7 personajes y 441 acciones")
 quit(0)
