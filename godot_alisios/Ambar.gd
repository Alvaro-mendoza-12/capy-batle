extends RefCounted
# El mismo atlas delimita la senda en el material y en la siembra.
const CENTRO=Vector2(786.,-504.)
const ENTRADA=Vector2(795.5,-506.1)
const LADO=384
const ANCHO=112.
var atlas:ImageTexture
var datos:PackedByteArray
var mallas={}
var hojas=ShaderMaterial.new()
var laja=ShaderMaterial.new()

func iniciar():
 datos=FileAccess.get_file_as_bytes("res://Ambar.bin")
 assert(datos.size()==LADO*LADO*4)
 var img=Image.create_from_data(LADO,LADO,false,Image.FORMAT_RGBA8,datos)
 img.generate_mipmaps()
 atlas=ImageTexture.create_from_image(img)
 for mat in [hojas,laja]:
  mat.shader=preload("res://Arboleda.gdshader")
  mat.set_shader_parameter("atlas",atlas)
  mat.set_shader_parameter("piedra",mat==laja)

static func peso(p):
 return 1.-smoothstep(38.,54.,p.distance_to(CENTRO))
func muestra(p):
 var q=Vector2i(((p-CENTRO)*(LADO/ANCHO)+Vector2.ONE*LADO*.5).floor())
 return 4*(clampi(q.x,0,LADO-1)+clampi(q.y,0,LADO-1)*LADO)
var reducido=false
func modelo(tipo,lejos):
 var indice=tipo+10*int(lejos)
 reducido=lejos
 if not mallas.has(indice):mallas[indice]=arbol(tipo)
 return mallas[indice]

# Eje Z local hacia arriba, al igual que las mallas Silva de Alisios.
var vertices:PackedVector3Array
var tintes:PackedColorArray
func cara(a,b,d,x,y,z):
 vertices.append(a);vertices.append(b);vertices.append(d)
 tintes.append(x);tintes.append(y);tintes.append(z)
func rama(a,b,r,fin):
 var eje=(b-a).normalized()
 var iz=eje.cross(Vector3.RIGHT).normalized()
 var der=eje.cross(iz)
 var lados=5 if reducido else 8
 for i in lados:
  var ang=i*TAU/lados
  var v=iz*cos(ang)+der*sin(ang)
  var w=iz*cos(ang+TAU/lados)+der*sin(ang+TAU/lados)
  var luz=clampf(.42+v.dot(Vector3(-.6,.45,.8))*.52,.02,1.)
  var c=Color("422f37").lerp(Color("ad7550"),luz)
  c.a=0.
  cara(a+v*r,a+w*r,b+w*fin,c,c,c)
  cara(a+v*r,b+w*fin,b+v*fin,c,c,c)
func hojas_de(n,base,claro,sombra):
 var k=smoothstep(-.61,.85,n.dot(Vector3(-.48,.36,.8)))
 var tin=base.lerp(claro,k)
 return Color(tin.darkened(sombra),1.)
func copa(o,esc,base,claro,rng):
 # Ocho lóbulos opacos. Los brotes rompen la silueta sin planos transparentes.
 var puntos=[];var tonos=[]
 for i in 6:
  var f=PI*(i/5.-.5)
  for j in 9:
   var a=TAU*j/9.+.19*i
   var n=Vector3(cos(a)*cos(f),sin(a)*cos(f),sin(f))
   var t=1. if i==0 or i==5 else rng.randf_range(.87,1.11)
   puntos.append(o+esc*n*t)
   tonos.append(hojas_de(n,base,claro,rng.randf_range(.01,.118)))
 for i in range(1,6):
  for j in 9:
   var k=(i-1)*9+j;var l=(i-1)*9+(j+8)%9
   if i>1:cara(puntos[l],puntos[k],puntos[k+9],tonos[l],tonos[k],tonos[k+9])
   if i<5:cara(puntos[l],puntos[k+9],puntos[l+9],tonos[l],tonos[k+9],tonos[l+9])
 if reducido:return
 for j in 88:
  var z=1.-2.*(j+.5)/88.
  var a=2.39996*j;var t=sqrt(1.-z*z)
  var n=Vector3(t*cos(a),t*sin(a),z)
  var l=Vector3(-sin(a),cos(a),0.)*rng.randf_range(.065,.168)
  var medio=o+esc*n*.975
  var punta=medio+n*rng.randf_range(.09,.201)+Vector3.BACK*.06
  var c=hojas_de(n,base,claro,rng.randf_range(0.,.14))
  var pluma=Color(c.lightened(.095),1.)
  var centro=medio+n*.072
  cara(medio-l,medio+l,punta,c,c,pluma)
  cara(medio-l,centro,punta-l*1.28,c,pluma,c)
  cara(medio+l,centro,punta+l*1.05,c,pluma,c)
  cara(medio-l,medio+l,medio-n*.23-Vector3.BACK*.16,c,c,c)
func arbol(tipo):
 vertices=PackedVector3Array();tintes=PackedColorArray()
 var rng=RandomNumberGenerator.new();rng.seed=391+tipo
 var base=Color("164743");var claro=Color("8ecf50")
 if tipo==1:base=Color("1b5245");claro=Color("e2bc48")
 if tipo==3:base=Color("94442e");claro=Color("ffcf4e")
 var codo=Vector3(.11,-.084,2.3)
 for i in (0 if reducido else 5):
  var t=i*TAU*.2
  var u=Vector3(cos(t),sin(t),0.)
  var largo=.4+.17*sin(t*4.+tipo)
  rama(u*.7-Vector3.BACK*.106,u*.252+Vector3.BACK*largo,.093,.173)
 rama(Vector3(0,0,-.48),codo,.43,.298)
 rama(codo,Vector3(-.1,.09,6.28),.30,.14)
 for k in 7:
  var a=k*2.39996
  var rumbo=Vector3(cos(a),sin(a),0.)
  var punto=rumbo*rng.randf_range(1.5,2.12)+Vector3.BACK*(4.14+.26*k)
  var horquilla=rumbo*.89+Vector3.BACK*(3.29+.215*k)
  rama(codo+Vector3.BACK*.176*k,horquilla,.184,.13)
  rama(horquilla,punto,.13,.046)
  if not reducido:rama(horquilla,horquilla+Vector3.BACK*1.42+rumbo*.14,.095,.034)
  copa(punto,Vector3(1.76,1.72,1.49)*rng.randf_range(.93,1.18),base,claro,rng)
 copa(Vector3(.06,.12,6.29),Vector3(1.99,1.89,1.64),base,claro,rng)
 if not reducido:
  # Helechos y hojas caídas junto al pie. Nunca obstruyen el paso.
  for i in 52:
   var u=Vector3(cos(2.4*i),sin(2.4*i),0.)
   var iz=u.cross(Vector3.BACK)
   var origen=u*rng.randf_range(.23,.72)-Vector3.BACK*.09
   var punta=origen+u*rng.randf_range(.22,.53)+Vector3.BACK*rng.randf_range(.13,.53)
   var mitad=origen.lerp(punta,.59)+Vector3.BACK*.138
   var col=Color("397e46").lerp(Color("a9d740"),rng.randf())
   var pie=Color("163b35")
   for lado in [-1.,1.]:
    var ala=mitad+lado*iz*.097-Vector3.BACK*.053
    var tin=col.darkened(.18 if lado<0. else .06)
    cara(origen,ala,mitad,pie,tin,col)
    cara(mitad,ala,punta,col,tin,col.lightened(.21))
 var ar=[];ar.resize(Mesh.ARRAY_MAX)
 ar[Mesh.ARRAY_VERTEX]=vertices;ar[Mesh.ARRAY_COLOR]=tintes
 var m=ArrayMesh.new();m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,ar)
 vertices.clear();tintes.clear()
 return m
