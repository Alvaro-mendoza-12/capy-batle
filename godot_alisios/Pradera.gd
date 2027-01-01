extends Node3D
# El personaje sólo conserva las celdas cercanas. Las posiciones son estables al volver.
const ANCHO=8
const INTERVALO=[2,3,4]
const MUESTRAS=[44,119,178]
const RADIOS=[11.,19.,27.]
var ambar
var mascara:PackedByteArray
var casas={}
var plazas={}
var mallas=[]
var compactas=[]
var plantas=ShaderMaterial.new()
var parcelas={}
var en_cola=[]
var sector=Vector2i(5000,5000)
var calidad=-1
var presion=0
var vert=[]
var color=[]
var materiales=[]
func superficie(a,b,c,x,y,z):
 vert.append_array([a,b,c]);color.append_array([x,y,z])
func modelo(tipo,ligero=false):
 vert=[];color=[]
 var rng=RandomNumberGenerator.new();rng.seed=31+tipo
 var raiz=Color("356042");var medio=Color("76ad44");var punta=Color("cde968")
 for k in ((13 if tipo==0 else 5) if ligero else (10 if tipo==0 else 7)):
  var ang=k*2.399+.31*tipo;var e=Vector3(cos(ang),0,sin(ang));var l=e.cross(Vector3.UP)
  var o=e*rng.randf_range(.014,.169)-Vector3.UP*.022
  var h=rng.randf_range(.16,.38)
  var t=o+e*.045+Vector3.UP*h*.54;var fin=o+e*.157+Vector3.UP*h
  var w=l*rng.randf_range(.018,.041)
  var m=medio.lerp(punta,rng.randf()*.37)
  if ligero:
   o+=e*.08
   superficie(o-w,o+w,fin+e*.175,raiz,medio,punta)
   continue
  superficie(o-w,o+w,t+w*.75,raiz,raiz,m)
  superficie(o-w,t+w*.75,t-w*.75,raiz,m,m)
  superficie(t-w*.75,t+w*.75,fin,m,m,punta)
 if tipo>0:
  var petalo=[Color.WHITE,Color("fff9df"),Color("b898ff"),Color("ffd254")][tipo]
  for i in 3:
   var ang=i*2.39+.35
   var e=Vector3(sin(ang),0,cos(ang))
   var o=e*.128;var t=o+Vector3.UP*(.29+.074*i)+e*.059
   var hoja=e.cross(Vector3.UP)*.009
   superficie(o-hoja,o+hoja,t,raiz,raiz,medio)
   for j in (5 if ligero else 6):
    var r=Vector3(cos(j*TAU/(5. if ligero else 6.)),.22,sin(j*TAU/(5. if ligero else 6.)))
    var l=r.cross(Vector3.UP)*(.036 if ligero else .024)
    var b=t+r*(.076 if ligero else .047);var centro=Color("ffae2c")
    superficie(t,b+l,b-l,centro,petalo,petalo)
    if not ligero:superficie(b-l,b+l,t+r*.065+Vector3.UP*.012,petalo,petalo,petalo)
 var ar=[];ar.resize(Mesh.ARRAY_MAX)
 ar[Mesh.ARRAY_VERTEX]=PackedVector3Array(vert);ar[Mesh.ARRAY_COLOR]=PackedColorArray(color)
 var malla=ArrayMesh.new();malla.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
 malla.surface_set_material(0,plantas)
 return malla
func preparar(c,nivel):
 ambar=nivel.ambar
 mascara=FileAccess.get_file_as_bytes("res://Biomas.bin")
 assert(mascara.size()==641601)
 plantas.shader=load("res://Pradera.gdshader")
 for j in 4:
  mallas.append(modelo(j));compactas.append(modelo(j,true))
 for pueblo in c.mapa.towns:
  var centro=Vector2(pueblo.x,-pueblo.y)
  var celda=Vector2i((centro/ANCHO).floor())
  for x in range(-3,4):
   for y in range(-3,4):plazas[celda+Vector2i(x,y)]=centro
  for h in pueblo.homes:
   var p=Vector2(h.x,-h.y)
   var low=Vector2i(((p-Vector2.ONE*11.)/ANCHO).floor());var high=Vector2i(((p+Vector2.ONE*11.)/ANCHO).floor())
   for x in range(low.x,high.x+1):
    for y in range(low.y,high.y+1):
     var id=Vector2i(x,y)
     if not casas.has(id):casas[id]=[]
     casas[id].append([p,h.a,Vector2(h.w+.88,h.d+.82)])
 for tipo in 2:
  var mat=ShaderMaterial.new()
  mat.shader=load("res://Relieve.gdshader") if tipo==0 else load("res://Agua.gdshader")
  mat.set_shader_parameter("veta",nivel.veta)
  if tipo==0:
   mat.set_shader_parameter("exposicion",nivel.exposicion)
   mat.set_shader_parameter("atlas",ambar.atlas)
  for zona in (nivel.relieve if tipo==0 else nivel.lagos):zona.material_override=mat
  materiales.append(mat)
func configurar(n):
 if n==calidad:return
 calidad=n;sector=Vector2i(5000,5000)
 plantas.set_shader_parameter("limite",RADIOS[n])
 for item in materiales:item.set_shader_parameter("detalle",float(n))
 for g in parcelas.values():g.queue_free()
 parcelas.clear()
func bioma(p):
 var i=clampi(roundi(p.x*.2+400.),0,800);var j=clampi(roundi(-p.y*.2+400.),0,800)
 return mascara[j*801+i]
func valido(c,p,id):
 if plazas.has(id) and p.distance_squared_to(plazas[id])<22.5*22.5:return false
 for h in casas.get(id,[]):
  var z=(p-h[0]).rotated(h[1]).abs()
  if z.x<h[2].x and z.y<h[2].y:return false
 if c.bloqueado(p,.148):return false
 var q=Vector2(p.x,-p.y)
 return c.plano(q,c.hts,801,5.)>c.plano(q,c.agua,401,10.)+.02
func construir(c,id):
 var padre=Node3D.new();add_child(padre);parcelas[id]=padre
 var rng=RandomNumberGenerator.new();rng.seed=1749281+(id.x+255)*509+(id.y+255)
 var lotes=[[],[],[],[]];var inicio=Vector2(id)*ANCHO
 var region=(inicio+Vector2.ONE*4.).distance_squared_to(ambar.CENTRO)<60.*60.
 var muestras=[220,260,314][calidad] if region else MUESTRAS[calidad]
 for i in muestras:
  var p=inicio+Vector2(rng.randf(),rng.randf())*ANCHO
  var giro=rng.randf()*TAU;var clase=rng.randf();var al=rng.randf()
  var bi=bioma(p)
  var brisa=region and ambar.peso(p)>clase
  var luz=1.
  if brisa:
   var j=ambar.muestra(p)
   if ambar.datos[j]>113+int(22.*al):continue
   luz=ambar.datos[j+1]/255.
   bi=1
  elif bi<1 or bi>3 or i>=MUESTRAS[calidad]:continue
  var densidad=sin(p.x*.53+p.y*.35)+cos(p.y*.93-p.x*.21)*.65
  if densidad<-.7 and clase<.72:continue
  if not valido(c,p,id):continue
  var flor=0
  if clase<.128 and densidad>.32:flor=1+posmod(floori(p.y*.12+p.x*.22),3)
  var tin=[Color.WHITE,Color("d2ffad"),Color("76d7b4"),Color("ffda82")][bi].lerp(Color.WHITE,al*.48)
  var esc=.51+.36*al+.26*densidad
  if brisa:
   flor=0
   if al<.146 and densidad>.17:flor=1+posmod(floori(p.y*.4+p.x*.3),3)
   tin=Color("7ca8ad").lerp(Color("fffcdd"),luz) if flor==0 else Color.WHITE
   esc=.95+.26*al+.19*densidad
  var sitio=Vector3(p.x,c.suelo(p)-.009,p.y)
  lotes[flor].append([Transform3D(Basis(Vector3.UP,giro).scaled(Vector3.ONE*esc),sitio),tin])
 for j in 4:
  if lotes[j].is_empty():continue
  var multi=MultiMesh.new()
  multi.transform_format=MultiMesh.TRANSFORM_3D;multi.use_colors=true
  multi.mesh=compactas[j] if region and calidad==0 else mallas[j];multi.instance_count=lotes[j].size()
  for i in lotes[j].size():
   multi.set_instance_transform(i,lotes[j][i][0]);multi.set_instance_color(i,lotes[j][i][1])
  var nodo=MultiMeshInstance3D.new();nodo.multimesh=multi
  nodo.set_meta("original",multi.mesh);nodo.set_meta("variante",j)
  if calidad==0 and presion>0:multi.mesh=compactas[j]
  nodo.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  if DisplayServer.get_name()=="headless":nodo.set_meta("fuente",lotes[j]);nodo.set_meta("tipo",j)
  nodo.visibility_range_end=(16. if region and calidad==0 else RADIOS[calidad])+6.5
  nodo.extra_cull_margin=.52;padre.add_child(nodo)
func actualizar(c,a,completar=false,carga=0):
 if carga!=presion:
  presion=carga
  # Sustituir únicamente la malla compartida, sin volver a sembrar la parcela.
  if calidad==0:
   for celda in parcelas.values():
    for nodo in celda.get_children():
     var normal=nodo.get_meta("original")
     nodo.multimesh.mesh=compactas[nodo.get_meta("variante")] if carga>0 else normal
 var pos=a.p
 var casilla=Vector2i((pos/ANCHO).floor())
 if casilla!=sector:
  var margen=ambar.peso(pos) if calidad==0 else 0.
  plantas.set_shader_parameter("limite",RADIOS[calidad]+margen*5.)
  sector=casilla;en_cola.clear()
  var r=INTERVALO[calidad]
  for k in parcelas.keys():
   var dif=k-casilla
   if maxi(absi(dif.x),absi(dif.y))>r:
    parcelas[k].queue_free();parcelas.erase(k)
  for i in range(-r,r+1):
   for j in range(-r,r+1):
    var k=sector+Vector2i(i,j)
    if not parcelas.has(k):en_cola.append(k)
  en_cola.sort_custom(func(l,d):return l.distance_squared_to(sector)>d.distance_squared_to(sector))
 var limite=en_cola.size() if completar else (2 if calidad==0 and presion==0 else 1)
 for i in mini(limite,en_cola.size()):construir(c,en_cola.pop_back())
 plantas.set_shader_parameter("paso",Vector3(pos.x,c.altura(a),pos.y))
