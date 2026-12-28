extends RefCounted
# El suelo y el agua conservan todos los puntos en los bordes. Así combinamos
# dos resoluciones sin grietas y sin tocar los mapas de altura de la simulación.
const PASO=5
var tramos=[]
var anterior=Vector3.INF
var ajuste=-1
var completos=0
var lejanos=0

# Los índices cercanos siguen la diagonal original de Partida.plano.
func patron(lado,salto):
 var idx=PackedInt32Array()
 var fila=lado+1
 for y in range(0,lado,salto):
  for x in range(0,lado,salto):
   var a=x+y*fila
   var b=a+salto
   var c=b+salto*fila
   var d=c-salto
   if salto==1 or (x>0 and x+salto<lado and y>0 and y+salto<lado):
    idx.append_array(PackedInt32Array([a,c,b,a,d,c]))
    continue
   # Abanico solo en los cuadros exteriores. Las aristas interiores
   # usan el mismo segmento largo que el cuadro contiguo.
   var centro=a+(fila+1)*(salto>>1)
   for borde in [[a,fila,x==0],[d,1,y+salto==lado],[c,-fila,x+salto==lado],[b,-1,y==0]]:
    var n=salto if borde[2] else 1
    var inc=borde[1]*(1 if borde[2] else salto)
    var v=borde[0]
    for k in n:
     idx.append(centro);idx.append(v);idx.append(v+inc)
     v+=inc
 return idx

func malla(puntos,colores,indices):
 var datos=[]
 datos.resize(Mesh.ARRAY_MAX)
 datos[Mesh.ARRAY_VERTEX]=puntos
 datos[Mesh.ARRAY_COLOR]=colores
 datos[Mesh.ARRAY_INDEX]=indices
 var mesh=ArrayMesh.new()
 mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,datos)
 return mesh

func dividir(lista,lado):
 var originales=lista.duplicate()
 lista.clear()
 var alta=patron(lado,1)
 var baja=patron(lado,PASO)
 # Reutilizar únicamente los vértices necesarios en la vista distante.
 var remap={}
 var usados=PackedInt32Array()
 for i in baja.size():
  var n=baja[i]
  if not remap.has(n):
   remap[n]=usados.size()
   usados.append(n)
  baja[i]=remap[n]
 var fila=4*lado+1
 for fuente in originales:
  var ar=fuente.mesh.surface_get_arrays(0)
  var puntos=ar[Mesh.ARRAY_VERTEX]
  var tonos=ar[Mesh.ARRAY_COLOR]
  if puntos.size()!=fila*fila or tonos==null or tonos.size()!=puntos.size():
   lista.append(fuente)
   continue
  for y in 4:
   for x in 4:
    var pos=PackedVector3Array()
    var color=PackedColorArray()
    for f in lado+1:
     var inicio=(y*lado+f)*fila+x*lado
     pos.append_array(puntos.slice(inicio,inicio+lado+1))
     color.append_array(tonos.slice(inicio,inicio+lado+1))
    var corto=PackedVector3Array()
    var tinte=PackedColorArray()
    for k in usados:
     corto.append(pos[k]);tinte.append(color[k])
    var pieza=MeshInstance3D.new()
    var fina=malla(pos,color,alta)
    var simple=malla(corto,tinte,baja)
    pieza.mesh=simple
    pieza.transform=fuente.transform
    fuente.get_parent().add_child(pieza)
    var caja=pieza.global_transform*fina.get_aabb()
    tramos.append([pieza,caja,fina,simple])
    lista.append(pieza)
    completos+=alta.size()/3
    lejanos+=baja.size()/3
  fuente.free()

func actualizar(ojo,calidad):
 if tramos.is_empty():return
 if calidad==ajuste and (calidad==2 or ojo.distance_squared_to(anterior)<24.*24.):return
 ajuste=calidad
 anterior=ojo
 for t in tramos:
  var nodo=t[0]
  var caja=t[1]
  var q=ojo.clamp(caja.position,caja.end)
  var radio=150. if calidad==0 else 305.
  if nodo.mesh==t[2]:radio+=35.
  var destino=t[2] if calidad==2 or ojo.distance_squared_to(q)<radio*radio else t[3]
  if destino!=nodo.mesh:nodo.mesh=destino
