extends SceneTree
# Godot 4.8 --headless --path godot_alisios -s ../tools/alisios/preparar_movil.gd
# Se conserva la fuente de escritorio. Android recibe escenas binarias ya importadas.
const DESTINO="res://movil/"
func _initialize():call_deferred("generar")

func guardar(nodo,nombre):
 var escena=PackedScene.new()
 var err=escena.pack(nodo)
 assert(err==OK)
 err=ResourceSaver.save(escena,DESTINO+nombre+".scn",ResourceSaver.FLAG_COMPRESS)
 assert(err==OK)
 nodo.free()
 print(nombre," exportado")

func importar(ruta):
 var doc=GLTFDocument.new()
 var estado=GLTFState.new()
 var err=doc.append_from_buffer(FileAccess.get_file_as_bytes(ruta),"",estado)
 assert(err==OK)
 return doc.generate_scene(estado,24)

# La piel, los huesos y los colores no cambian. Las armas quedan independientes.
func unir(modelo):
 var partes={}
 var cuerpo
 var antes=0
 var caras=0
 for n in modelo.find_children("*","MeshInstance3D",true,false):
  if "42  " in n.name or "49  " in n.name:continue
  if not cuerpo:cuerpo=n
  assert(n.transform==Transform3D.IDENTITY and cuerpo.skin==n.skin and n.get_parent()==cuerpo.get_parent())
  for j in n.mesh.get_surface_count():
   antes+=1
   var mat=n.mesh.surface_get_material(j)
   var src=n.mesh.surface_get_arrays(j)
   caras+=src[Mesh.ARRAY_INDEX].size()/3
   if not partes.has(mat):
    partes[mat]=src
    continue
   var dst=partes[mat]
   var offset=dst[Mesh.ARRAY_VERTEX].size()
   for k in Mesh.ARRAY_INDEX:
    if src[k]==null:continue
    assert(dst[k]!=null)
    dst[k].append_array(src[k])
   var idx=src[Mesh.ARRAY_INDEX]
   for i in idx.size():idx[i]+=offset
   dst[Mesh.ARRAY_INDEX].append_array(idx)
  if n!=cuerpo:n.free()
 var m=ArrayMesh.new()
 for mat in partes:
  m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,partes[mat])
  m.surface_set_material(m.get_surface_count()-1,mat)
  caras-=m.surface_get_array_index_len(m.get_surface_count()-1)/3
 assert(caras==0)
 cuerpo.mesh=m
 m.set_meta("rival",rival(m,cuerpo.skin.get_bind_count()))
 print("Superficies del cuerpo ",antes," -> ",m.get_surface_count())

# Los rivales distantes comparten el esqueleto original. Se compactan
# índices, color, normales y cuatro pesos por vértice en cada material.
func rival(m,huesos):
 var imp=ImporterMesh.new()
 var pose=[]
 for i in huesos:pose.append(Transform3D.IDENTITY)
 for i in m.get_surface_count():imp.add_surface(Mesh.PRIMITIVE_TRIANGLES,m.surface_get_arrays(i))
 imp.generate_lods(45.,25.,pose)
 var otro=ArrayMesh.new()
 for k in m.get_surface_count():
  var src=imp.get_surface_arrays(k)
  var n=imp.get_surface_lod_count(k)
  if n==0:
   otro.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,src)
  else:
   var indices=imp.get_surface_lod_indices(k,mini(2,n-1))
   var mapa={}
   var dst=[]
   dst.resize(Mesh.ARRAY_MAX)
   for j in Mesh.ARRAY_INDEX:
    if src[j]!=null:dst[j]=src[j].slice(0,0)
   for i in indices.size():
    var id=indices[i]
    if not mapa.has(id):
     mapa[id]=mapa.size()
     for j in Mesh.ARRAY_INDEX:
      if src[j]==null:continue
      if j in [Mesh.ARRAY_WEIGHTS,Mesh.ARRAY_BONES,Mesh.ARRAY_TANGENT]:
       for t in 4:dst[j].append(src[j][id*4+t])
      else:dst[j].append(src[j][id])
    indices[i]=mapa[id]
   dst[Mesh.ARRAY_INDEX]=indices
   otro.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,dst)
  otro.surface_set_material(k,m.surface_get_material(k))
 return otro

# Segunda y tercera malla para las construcciones vistas a distancia.
# Reindexar para que la GPU tampoco tenga que transformar vértices descartados.
func reducir(mesh):
 if mesh.get_surface_count()!=1 or mesh.surface_get_array_index_len(0)<540:return
 var ar=mesh.surface_get_arrays(0)
 if ar[Mesh.ARRAY_COLOR]==null:return
 var imp=ImporterMesh.new()
 imp.add_surface(Mesh.PRIMITIVE_TRIANGLES,ar)
 imp.generate_lods(60.,25.,[])
 var n=imp.get_surface_lod_count(0)
 if n==0:return
 for k in 2:
  var nivel=0 if k==0 else mini(2,n-1)
  var indices=imp.get_surface_lod_indices(0,nivel)
  var v=PackedVector3Array()
  var col=PackedColorArray()
  var mapa={}
  for i in indices.size():
   var id=indices[i]
   if not mapa.has(id):
    mapa[id]=v.size()
    v.append(ar[Mesh.ARRAY_VERTEX][id])
    col.append(ar[Mesh.ARRAY_COLOR][id])
   indices[i]=mapa[id]
  var datos=[]
  datos.resize(Mesh.ARRAY_MAX)
  datos[Mesh.ARRAY_VERTEX]=v;datos[Mesh.ARRAY_COLOR]=col;datos[Mesh.ARRAY_INDEX]=indices
  var otra=ArrayMesh.new()
  otra.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,datos)
  otra.surface_set_material(0,mesh.surface_get_material(0))
  mesh.set_meta("media" if k==0 else "lejana",otra)
  if n==1:
   mesh.set_meta("lejana",otra)
   break

func generar():
 DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(DESTINO))
 for nombre in preload("res://Combate.gd").NOMBRES:
  var modelo=importar("res://modelos/"+nombre+".glb")
  assert(modelo.find_children("*","AnimationPlayer",true,false)[0].get_animation_list().size()==63)
  unir(modelo)
  guardar(modelo,nombre)
 var mapa=importar("res://Villas.bin")
 var vistas={}
 for nodo in mapa.find_children("*","MeshInstance3D",true,false):
  if nodo.name.begins_with("Relieve") or nodo.name.begins_with("Agua"):continue
  if vistas.has(nodo.mesh):continue
  vistas[nodo.mesh]=true
  reducir(nodo.mesh)
 guardar(mapa,"Villas")
 # El HUD solo dibuja estas miniaturas a unos cientos de píxeles.
 for i in 45:
  var img=Image.new()
  var err=img.load_png_from_buffer(FileAccess.get_file_as_bytes("res://fichas/%02d.png"%i))
  assert(err==OK)
  img.resize(384,160,Image.INTERPOLATE_LANCZOS)
  var f=FileAccess.open(DESTINO+"%02d.bin"%i,FileAccess.WRITE)
  f.store_buffer(img.save_webp_to_buffer(true,.90))
  f.close()
 quit()
