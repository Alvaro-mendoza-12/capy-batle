extends SceneTree
# Ejecutar con godot --headless --path godot_alisios -s ../tools/alisios/villas_aereas.gd
# Conservar la geometría exterior, el color y la orientación originales de cada
# tejado. Omitir molduras diminutas antes de empaquetar, nunca en el teléfono.
func _initialize():call_deferred("generar")
func generar():
 var fuente=load("res://movil/Villas.scn").instantiate()
 var datos=JSON.parse_string(FileAccess.get_file_as_string("res://Villas.json"))
 var salida=Node3D.new()
 salida.name="Tejados"
 root.add_child(fuente)
 var grupos={}
 for t in datos.towns:
  for h in t.homes:grupos[h.id]=t.homes[0].id
 var sitios={}
 var total=0
 for n in fuente.find_children("*","MeshInstance3D",true,false):
  if not " Casa_" in str(n.name):continue
  var id=str(n.name).get_slice(" ",0)
  var pueblo=grupos[id]
  if not sitios.has(pueblo):sitios[pueblo]=[PackedVector3Array(),PackedColorArray(),PackedInt32Array(),PackedStringArray()]
  var lote=sitios[pueblo]
  lote[3].append(str(n.name))
  var mesh=n.mesh.get_meta("lejana")
  for j in mesh.get_surface_count():
   var datos_mesh=mesh.surface_get_arrays(j)
   var v=datos_mesh[Mesh.ARRAY_VERTEX];var col=datos_mesh[Mesh.ARRAY_COLOR]
   var idx=datos_mesh[Mesh.ARRAY_INDEX]
   var pts=n.global_transform*v
   var usados={}
   for i in range(0,idx.size(),3):
    var a=pts[idx[i]];var b=pts[idx[i+1]];var c=pts[idx[i+2]]
    if (b-a).cross(c-a).length_squared()<.25:continue
    for k in range(i,i+3):
     var ind=idx[k]
     if not usados.has(ind):
      usados[ind]=lote[0].size();lote[0].append(pts[ind]);lote[1].append(col[ind])
     lote[2].append(usados[ind])
  total+=1
 assert(sitios.size()==8 and total==383)
 var tris=0
 for clave in sitios:
  var lote=sitios[clave]
  var n=MeshInstance3D.new()
  n.name="Villa_"+str(clave)
  var ar=[];ar.resize(Mesh.ARRAY_MAX)
  ar[Mesh.ARRAY_VERTEX]=lote[0];ar[Mesh.ARRAY_COLOR]=lote[1];ar[Mesh.ARRAY_INDEX]=lote[2]
  n.mesh=ArrayMesh.new();n.mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
  n.set_meta("casas",lote[3]);n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  salida.add_child(n);n.owner=salida
  tris+=lote[2].size()/3
 var escena=PackedScene.new()
 assert(escena.pack(salida)==OK)
 assert(ResourceSaver.save(escena,"res://movil/Tejados.scn",ResourceSaver.FLAG_COMPRESS)==OK)
 print(total," casas · ",tris," triángulos en ",sitios.size()," superficies")
 salida.free();quit()
