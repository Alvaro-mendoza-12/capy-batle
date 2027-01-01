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

# Todas las versiones de una casa comparten origen, tamaño y colisiones.
# Recalcular por desplazamiento, nunca por giro de la cámara.
var construcciones=[]
var barrios=[]
var sectores={}
var vecinos={}
var cobertura=0
var celda=Vector2i(-1000,-1000)
var celdas={}
var activos=[]
var cambios=0

# Cada celda puede contener varias especies. Desactivar grupos completos
# apartados evita enviar miles de MultiMesh al renderizador en móviles.
func bosque(zona,nodo):
 if not sectores.has(zona):sectores[zona]=[]
 sectores[zona].append(nodo)
 nodo.hide()

func activar_bosque(ojo,calidad):
 var centro=Vector2i(floori(ojo.x/140.),floori(ojo.z/140.))
 var radio=[2,4,6][calidad]
 if centro==celda and cobertura==radio:return
 celda=centro;cobertura=radio
 var nuevos={}
 for x in range(centro.x-radio,centro.x+radio+1):
  for y in range(centro.y-radio,centro.y+radio+1):
   var k=Vector2i(x,y)
   if not sectores.has(k):continue
   nuevos[k]=true
   if not vecinos.has(k):
    for n in sectores[k]:n.show()
 for k in vecinos:
  if not nuevos.has(k):
   for n in sectores[k]:n.hide()
 vecinos=nuevos

func aereo(escena,material):
 var por_nombre={}
 for entrada in construcciones:por_nombre[str(entrada[0].name)]=entrada[0]
 for barrio in escena.get_children():
  var casas=[]
  for nombre in barrio.get_meta("casas"):casas.append(por_nombre[nombre])
  barrio.material_override=material
  barrio.hide()
  barrios.append([barrio,barrio.mesh.get_aabb(),casas])

func actualizar_barrios(ojo):
 for grupo in barrios:
  var limites=grupo[1]
  var d=ojo.distance_squared_to(ojo.clamp(limites.position,limites.end))
  var lejos=d>(230.*230. if grupo[0].visible else 265.*265.)
  if lejos==grupo[0].visible:continue
  grupo[0].visible=lejos
  for casa in grupo[2]:casa.visible=not lejos

var referencia=Vector3.INF
var calidad_objetos=-1
var detalle_objetos=-1
func registrar(n):
 var m=n.mesh
 if m.has_meta("media"):
  var caja=n.global_transform*m.get_aabb()
  construcciones.append([n,caja,m,m.get_meta("media"),m.get_meta("lejana")])
  var centro=caja.get_center()
  var k=Vector2i(floori(centro.x/128.),floori(centro.z/128.))
  if not celdas.has(k):celdas[k]=[]
  celdas[k].append(construcciones.back())
  n.mesh=m.get_meta("lejana")
func actualizar(ojo,calidad,presion=0):
 # El bosque y las casas agrupadas siguen a la cámara también en calidad alta.
 # Sus mallas completas sólo se intercambian al cambiar de calidad.
 if calidad_objetos!=calidad or detalle_objetos!=presion or ojo.distance_squared_to(referencia)>64.:
  activar_bosque(ojo,calidad)
  actualizar_barrios(ojo)
  if calidad==2 and calidad_objetos==2:
   referencia=ojo;detalle_objetos=presion
   return
  var completo=calidad==2 or calidad_objetos==2
  referencia=ojo;calidad_objetos=calidad;detalle_objetos=presion
  var pleno=23.-presion*4. if calidad==0 else 60.
  var medio=56.-presion*9. if calidad==0 else 135.
  # Reconsiderar también el conjunto anterior al alejarnos o saltar de pueblo.
  var cerca=[]
  if calidad<2:
   var k=Vector2i(floori(ojo.x/128.),floori(ojo.z/128.))
   var r=1 if calidad==0 else 2
   for x in range(k.x-r,k.x+r+1):
    for y in range(k.y-r,k.y+r+1):
     var zona=Vector2i(x,y)
     if celdas.has(zona):cerca.append(zona)
  var pendientes=construcciones if completo else []
  if not completo:
   for zona in activos:
    if not zona in cerca:pendientes.append_array(celdas[zona])
   for zona in cerca:pendientes.append_array(celdas[zona])
  activos=cerca
  cambios=pendientes.size()
  for p in pendientes:
   var n=p[0]
   var caja=p[1]
   var d=ojo.distance_squared_to(ojo.clamp(caja.position,caja.end))
   var proxima=pleno+(6. if n.mesh==p[2] else 0.)
   var intermedia=medio+(8. if n.mesh==p[3] else 0.)
   var mesh=p[2] if calidad==2 or d<proxima*proxima else (p[3] if d<intermedia*intermedia else p[4])
   if n.mesh!=mesh:n.mesh=mesh
 if tramos.is_empty():return
 if calidad==ajuste and (calidad==2 or ojo.distance_squared_to(anterior)<24.*24.):return
 ajuste=calidad
 anterior=ojo
 for t in tramos:
  var nodo=t[0]
  var caja=t[1]
  var q=ojo.clamp(caja.position,caja.end)
  var radio=95. if calidad==0 else 305.
  if nodo.mesh==t[2]:radio+=35.
  var destino=t[2] if calidad==2 or ojo.distance_squared_to(q)<radio*radio else t[3]
  if destino!=nodo.mesh:nodo.mesh=destino
