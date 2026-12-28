extends Node3D
# Grupos rígidos y matrices de AlaAzul.blend (corona) y Guardiana.blend (aleteo).
var grupos=[]
var pistas=[]
var vuelo=0
var tormenta=0
var material=StandardMaterial3D.new()
var pos_previa=Vector3.ZERO
var fotograma=-10
var angulo=0.
var previo=-1
var inicio_retorno=[]
var retorno=0.
func _ready():
 hide()
 material.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
 material.vertex_color_use_as_albedo=true
 material.vertex_color_is_srgb=true
 material.cull_mode=BaseMaterial3D.CULL_DISABLED
 var f=FileAccess.open("res://AlaAzul.bin",FileAccess.READ)
 if f==null or f.get_buffer(4).get_string_from_ascii()!="ALA1":
  push_error("Falta la malla de Ala Azul");return
 var n=f.get_32();vuelo=f.get_32();tormenta=f.get_32()
 for i in n:
  var nv=f.get_32();var ni=f.get_32()
  var a=[];a.resize(Mesh.ARRAY_MAX)
  a[Mesh.ARRAY_VERTEX]=f.get_buffer(nv*12).to_vector3_array()
  a[Mesh.ARRAY_COLOR]=f.get_buffer(nv*16).to_color_array()
  a[Mesh.ARRAY_INDEX]=f.get_buffer(ni*4).to_int32_array()
  var pieza=MeshInstance3D.new();pieza.mesh=ArrayMesh.new()
  pieza.mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a)
  pieza.material_override=material
  pieza.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
  add_child(pieza);grupos.append(pieza)
 var datos=f.get_buffer(f.get_length()-f.get_position()).to_vector3_array()
 assert(datos.size()==(vuelo+tormenta)*n*4)
 for j in range(0,datos.size(),4):
  pistas.append(Transform3D(Basis(datos[j+1],datos[j+2],datos[j+3]),datos[j]))
 f.close()

func muestra(i,t,base,cantidad):
 var j=floori(t)
 var a=(base+j)*grupos.size()+i
 var b=(base+(j+1)%cantidad)*grupos.size()+i
 return pistas[a].interpolate_with(pistas[b],t-j)

func reiniciar():
 hide();fotograma=-10;previo=-1;retorno=0.;inicio_retorno.clear()

func ante_camara(ojo,q,radio):
 var v=q-ojo.global_position
 var eje=-ojo.global_basis.z
 var d=v.dot(eje)
 return d<4.3 and d>-2.8 and (v-eje*d).length_squared()<radio*radio

func dibujar(s,dt):
 var c=s.c;var g=c.ave;var a=c.jugadores[s.piloto]
 if g.estado==g.DORMIDA or s.ui.inicio or c.fin>=0 or grupos.is_empty() or g.p.distance_squared_to(a.p)>360.*360.:
  hide();return
 var centro=Vector3(g.p.x,g.y,g.p.y)
 if c.tick!=fotograma:
  if not visible or c.tick-fotograma>1:pos_previa=centro
  else:pos_previa=meta
  meta=centro;fotograma=c.tick
 var proa=atan2(-g.rumbo.x,-g.rumbo.y)
 angulo=lerp_angle(angulo,proa,1.-exp(-dt*9.)) if visible else proa
 show()
 var t=c.reloj+s.fx.subpaso/24.
 position=pos_previa.lerp(centro,s.fx.subpaso)+Vector3.UP*(.17*sin(t*6.2))
 rotation=Vector3(0.,angulo,.07*sin(t*2.5))
 var cura=g.estado==g.RETIRADA
 var atacar=g.estado==g.ATAQUE
 if previo==g.ATAQUE and not atacar:
  inicio_retorno.clear()
  for parte in grupos:inicio_retorno.append(parte.transform)
  retorno=1.
 previo=g.estado
 retorno=maxf(0.,retorno-dt*2.6)
 var u=(g.turno+s.fx.subpaso)/float(g.DURACION)
 var fuerza=smoothstep(0.,.105,u)*(1.-smoothstep(.919,1.,u)) if atacar else 0.
 var aleteo=fposmod(t*24.,float(vuelo))
 var punto=Vector3(g.marca.x,c.suelo(g.marca)+.1,g.marca.y)
 var lejos=global_basis.inverse()*(punto-global_position)
 var suelta=smoothstep(.10,.31,u)*(1.-smoothstep(.77,.96,u))
 var cae=smoothstep(.38,.55,u)*(1.-smoothstep(.78,.96,u))
 for i in grupos.size():
  var m=muestra(i,aleteo,0,vuelo)
  if fuerza>0.:
   var ataque=muestra(i,u*(tormenta-1),vuelo,tormenta)
   if i>=grupos.size()-18:
    # Desplaza la corona original hacia el punto anunciado. La última parte se ajusta al suelo.
    var v=ataque.origin
    v.x=lerpf(v.x,v.x*.65+lejos.x,suelta)
    v.z=lerpf(v.z,v.z*.65+lejos.z,suelta)
    var mundo=to_global(v)
    var alto=c.suelo(Vector2(mundo.x,mundo.z))
    v.y+=cae*(alto-global_position.y+3.96)
    ataque.origin=v
   m=m.interpolate_with(ataque,fuerza)
  if retorno>0.:m=m.interpolate_with(inicio_retorno[i],retorno)
  grupos[i].transform=m
  # Cuando la cámara está dentro del círculo conserva la silueta del jugador.
  grupos[i].visible=i<grupos.size()-18 or not ante_camara(s.ojo,to_global(m.origin),2.15)
 material.albedo_color=Color("82ffe2") if cura else Color.WHITE
 if g.luz>0.:material.albedo_color=Color(1.6,1.6,2.)
 if a.p.distance_squared_to(g.p)<140.*140.:
  estelas(s.fx,g,t,punto,s.ojo)

var meta=Vector3.ZERO
func estelas(f,g,t,q,ojo):
 var hielo=Color("78eaff");var blanco=Color("e6fcff");var azul=Color("3982ef")
 var curando=g.estado==g.RETIRADA
 if curando:
  for k in 3:
   var w=fposmod(t*.91+k/3.,1.)
   var o=global_position+Vector3.UP*(w*6.-3.)
   f.anillo(o,3.4-w,.096,Color("76ffcc",1.-w),t*3.+k,4.,.85,23)
   f.joya(o+f.radial(t*3.+k)*(3.4-w),.19,.37,blanco)
 if g.estado!=g.ATAQUE:
  for l in [-1,1]:
   var ini=to_global(Vector3(4.6*l,1.2,0))
   for i in 9:
    var fin=ini+global_basis*Vector3(l*.11,.13*sin(t*8.-i*.5),1.3)
    f.linea(ini,fin,.058-i*.005,Color(hielo if not curando else Color("66ffd9"),.78-.08*i));ini=fin
  return
 var w=(g.turno+f.subpaso-g.IMPACTO)/24.
 var alcance=g.RADIO
 if w<0.:
  var r=clampf(-w/1.84,0.,1.)
  f.anillo(q,alcance,.115,Color(hielo,.84))
  f.anillo(q+Vector3.UP*.03,alcance*r,.08,blanco,t*3.,TAU)
  for k in 6:
   var radio=f.radial(k*TAU/6.)
   var centro=q+radio*(alcance*.55)
   f.linea(centro,centro+radio*1.53,.035,Color(hielo,.76))
   for l in [-1,1]:f.linea(centro,centro+radio.rotated(Vector3.UP,l*.86)*.88,.034,hielo)
 elif w<1.42:
  var z=sin(PI*pow(w/1.42,.48))
  f.anillo(q,alcance+w*1.9,.22*(1.-w/1.42),Color(blanco,z))
  for k in 18:
   var eje=f.radial(TAU*k/18.)
   var v=q+eje*(2.68+.45*cos(17.*k))
   if ante_camara(ojo,v+Vector3.UP,1.6):continue
   var h=z*(.63+1.51*absf(sin(k*3.63)))
   f.joya(v+Vector3.UP*h*.45,.24*z,h,azul if k%2 else hielo)
   f.linea(v,v+Vector3.UP*h*1.44,.032*z,blanco)
   f.joya(v+eje*z*1.26+Vector3.UP*z*3.28,.09*z,.18*z,blanco)
 if absf(w)<.21:
  for j in 4:
   var o=q+f.radial(j*PI/2.)*2.1
   if ante_camara(ojo,o+Vector3.UP,1.4):continue
   for i in 7:
    var e=o+Vector3.UP*1.7+f.radial(sin(t*52.+i+j)*6.)*.71
    f.linea(o,e,.092,Color(azul,.72));f.linea(o,e,.044,blanco);o=e

func hud(s,a):
 var c=s.c;var g=c.ave;var ui=s.ui
 if g.estado==g.DORMIDA or ui.inicio or c.fin>=0:return
 if ui.mapa:
  var m=Vector2(640,358)+g.p*(628./4000.)
  ui.cir(m.x,m.y,10,"071c34");ui.cir(m.x,m.y,7,"7ce9ff")
  ui.txt(m.x,m.y-16,"Ala Azul",15,"b3f7ff");return
 if s.modal():return
 var d=a.p.distance_to(g.p)
 if d<145.:
  var m=Vector2(98.5,99.5)+g.p.direction_to(a.p)*(-minf(d,74.)*151./160.)
  ui.cir(m.x,m.y,6,"091b3b");ui.cir(m.x,m.y,4,"7ce9ff")
 if d>90. and g.objetivo!=a.id and not (g.estado==g.RETIRADA and g.ultimo==a.id):return
 var titulo="ALA AZUL   ·   %d m"%roundi(d)
 var color_ave="73e6ff"
 if g.estado==g.RETIRADA:titulo="EN RETIRADA   ·   %d %%"%roundi(100.*g.hp/g.VIDA);color_ave="6bffcc"
 elif g.objetivo==a.id:
  titulo="ALA AZUL    /    ¡Esquiva!" if g.estado==g.ATAQUE and g.turno<g.IMPACTO else "ALA AZUL   ·   %d m"%roundi(d)
 ui.placa(480,76,320,52,"061426de")
 ui.txt(640,100,titulo,17,color_ave)
 ui.rect(502,111,276,5,"243e54")
 ui.rect(502,111,276*g.hp/g.VIDA,5,color_ave)
