extends Node3D
# En la escena de Godot X es este, Y es altura y -Z es norte.
var datos: Dictionary
var villas: Array
var cuerpo: CharacterBody3D
var camara: Camera3D
var sol: DirectionalLight3D
var hud: Label
var clima: CPUParticles3D
var reloj := 0.0
var villa := 5
var foco := ""
var recogidos := {}
var objetos := {}
var cajas := {}
var aspas := []
var tiempo_manual := 0
var direccion := 0.0
var techo := false
var aviso := ""
var segundos := 0.0
var prueba := false
var cargado := false
var nivel: PackedFloat32Array
func altura_agua(p: Vector3) -> float:
 var x := clampf(200.0+p.x/10.0,0,399.999)
 var y := clampf(200.0-p.z/10.0,0,399.999)
 var i := floori(x)+401*floori(y)
 var u:=x-floorf(x)
 var v:=y-floorf(y)
 var a:=nivel[i]
 var d:=nivel[i+402]
 if u>v:return a+(nivel[i+1]-a)*u+(d-nivel[i+1])*v
 return a+(nivel[i+401]-a)*v+(d-nivel[i+401])*u


func vec(p: Array) -> Vector3:
 return Vector3(p[0],p[2],-p[1])

# Partida.gd usa sus propios rayos, mapa de alturas y colisiones.
# En exploración independiente se mantiene la física de CharacterBody3D.
var partida=false
var ambar=preload("res://Ambar.gd").new()
var detalle_movil=preload("res://RelieveMovil.gd").new()
var movil=OS.has_feature("android") or "--movil" in OS.get_cmdline_user_args()
var relieve=[]
var lagos=[]
var veta:ImageTexture
var exposicion:ImageTexture
var acabados:ImageTexture
func campo(archivo,lado):
 var bytes=FileAccess.get_file_as_bytes("res://"+archivo+".bin")
 assert(bytes.size()==lado*lado)
 var img=Image.create_from_data(lado,lado,false,Image.FORMAT_R8,bytes)
 img.generate_mipmaps()
 return ImageTexture.create_from_image(img)
func volumen(arbol=false,roca=false):
 var mat=ShaderMaterial.new()
 mat.shader=preload("res://Volumen.gdshader")
 mat.set_shader_parameter("veta",veta)
 mat.set_shader_parameter("exposicion",exposicion)
 mat.set_shader_parameter("acabados",acabados)
 mat.set_shader_parameter("bosque",1. if arbol else 0.)
 mat.set_shader_parameter("piedra",1. if roca else 0.)
 return mat
func _ready():
 nivel=FileAccess.get_file_as_bytes("res://Nivel.bin").to_float32_array()
 prueba = "--validar" in OS.get_cmdline_user_args()
 datos = JSON.parse_string(FileAccess.get_file_as_string("res://Villas.json"))
 villas = datos.towns
 var mapa:Node
 if (partida and movil) or not FileAccess.file_exists("res://Villas.bin"):
  mapa=load("res://movil/Villas.scn").instantiate()
 else:
  var state := GLTFState.new()
  var documento := GLTFDocument.new()
  var error := documento.append_from_buffer(FileAccess.get_file_as_bytes("res://Villas.bin"),"",state)
  if error != OK:
   push_error("No se pudo cargar la geometría")
   get_tree().quit(2)
   return
  mapa=documento.generate_scene(state)
 add_child(mapa)
 var terreno := StaticBody3D.new()
 add_child(terreno)
 var fuentes := {}
 if partida:
  ambar.iniciar()
  var datos_acabados=FileAccess.get_file_as_bytes("res://Acabados.bin")
  var acabado=Image.create_from_data(256,256,false,Image.FORMAT_RGB8,datos_acabados)
  acabado.generate_mipmaps()
  acabados=ImageTexture.create_from_image(acabado)
  veta=campo("Detalle",256)
  exposicion=campo("Exposicion",2048)
 var fachadas=volumen() if partida else null
 var follaje=volumen(true) if partida else null
 var roca=volumen(true,true) if partida else null
 for n in mapa.find_children("*","MeshInstance3D",true,false):
  var nombre := str(n.name)
  if nombre.contains("Rover_"):
   if not partida:vehiculo(n)
   continue
  if nombre.contains("Boveda_"):n.visibility_range_end=0.
  if nombre.contains("Margaritas") or nombre.contains("Farol_"):n.visibility_range_end=94
  if nombre.contains("Arcón"):n.visibility_range_end=118
  if nombre.begins_with("Silva"):
   fuentes[nombre] = n.mesh
   n.visible = false
   continue
  if partida and not nombre.begins_with("Relieve") and not nombre.begins_with("Agua"):
   n.material_override=fachadas
  if partida and movil and not nombre.begins_with("Relieve") and not nombre.begins_with("Agua"):
   detalle_movil.registrar(n)
   if n.visibility_range_end==0.:
    n.visibility_range_end=660.
    n.visibility_range_end_margin=35.
  if nombre.begins_with("Relieve"):relieve.append(n)
  if nombre.begins_with("Agua"):lagos.append(n)
  if not partida and (nombre.begins_with("Relieve") or nombre.begins_with("Puente")):
   var col := CollisionShape3D.new()
   col.shape = n.mesh.create_trimesh_shape()
   col.shape.backface_collision = true
   terreno.add_child(col)
   col.global_transform = n.global_transform
  elif nombre.contains("Arcón"):
   objetos[nombre.left(6)] = n
  elif nombre.begins_with("Velas"):
   for v in datos.aspas:
    if n.global_position.distance_to(Vector3(v[1],v[3],-v[2]))<0.15:
     aspas.append([n,Vector3(-sin(v[4]),0,-cos(v[4]))])
  elif nombre.begins_with("Casa") or nombre.contains(" Casa_") or nombre.contains("Puesto_") or nombre.contains("Arbol_"):
   n.visibility_range_end = 510.0
   n.visibility_range_end_margin = 24.0
 if partida:
  var cantera=preload("res://Cantera.gd")
  for k in 3:fuentes["Silva"+str(8+k)]=cantera.bloque(k)
  fuentes["Silva6"]=cantera.pino(false)
  fuentes["Silva7"]=cantera.pino(true)
 var sectores := {}
 var colision := {}
 for tipo in datos.bosque:
  var arbol := int(tipo.substr(5))<8
  for pt in datos.bosque[tipo]:
   var lugar := vec(pt)
   var sc := float(pt[3])
   var zona := Vector2i(floor(lugar.x/140),floor(lugar.z/140))
   var distancia=Vector2(lugar.x,lugar.z).distance_squared_to(ambar.CENTRO)
   var especial=partida and int(tipo.substr(5)) not in [6,7] and distancia<(94.*94. if arbol else 54.*54.)
   var orilla=especial and distancia>32.*32.
   var indice := str(zona)+str(tipo)+("b" if orilla else ("a" if especial else ""))
   if not sectores.has(indice):sectores[indice]=[tipo,[],zona,especial,orilla]
   var orient := Basis(Vector3.UP,sc*2)*Basis(Vector3.RIGHT,-PI/2)
   sectores[indice][1].append(Transform3D(orient.scaled(Vector3.ONE*sc),lugar))
   if partida:continue
   if not colision.has(zona):
    var local := StaticBody3D.new()
    add_child(local)
    colision[zona] = local
   cilindro(colision[zona],lugar,sc*(0.365 if arbol else 0.705),sc*(3.95 if arbol else 0.98))
 for grupo in sectores.values():
  var parte := MultiMeshInstance3D.new()
  var lotes := MultiMesh.new()
  lotes.transform_format=MultiMesh.TRANSFORM_3D
  lotes.mesh=fuentes[grupo[0]]
  lotes.instance_count=grupo[1].size()
  for i in grupo[1].size():lotes.set_instance_transform(i,grupo[1][i])
  parte.multimesh=lotes
  if partida and DisplayServer.get_name()=="headless":parte.set_meta("anclajes",grupo[1])
  if partida:parte.material_override=roca if int(grupo[0].substr(5))>=8 else follaje
  if grupo[3]:
   var especie=int(grupo[0].substr(5))
   if especie<8:lotes.mesh=ambar.modelo(especie,grupo[4])
   parte.material_override=ambar.hojas if especie<8 else ambar.laja
   parte.extra_cull_margin=.18
  if partida and movil:parte.set_meta("bosque",lotes.mesh)
  parte.visibility_range_end=610
  parte.visibility_range_end_margin=32
  add_child(parte)
  if partida and movil:detalle_movil.bosque(grupo[2],parte)
 if partida:
  if movil:
   var vista=load("res://movil/Tejados.scn").instantiate()
   add_child(vista)
   detalle_movil.aereo(vista,fachadas)
   detalle_movil.dividir(relieve,50)
   detalle_movil.dividir(lagos,25)
  entorno()
  print("Casas de partida ",objetos.size()," · sectores ",sectores.size()," · molinos ",aspas.size())
  cargado=true
  return
 for p in datos.bases:
  cilindro(terreno,Vector3(p[0],-32,-p[1]),p[2]*0.93,350)
 var grupos := {}
 for c in datos.cajas:
  var id := str(c.instancia)
  if not grupos.has(id):
   var body := StaticBody3D.new()
   body.name="Base_"+id
   add_child(body)
   grupos[id]=body
   if c.modelo=="Arcón":cajas[c.casa]=body
  var forma := BoxShape3D.new()
  forma.size=Vector3(float(c.semiancho)*2,float(c.altura),float(c.semifondo)*2)
  var objeto := CollisionShape3D.new()
  objeto.shape=forma
  objeto.rotation.y=float(c.angulo_rad)
  objeto.position=Vector3(float(c.x),float(c.suelo)+forma.size.y*.5,-float(c.y))
  grupos[id].add_child(objeto)
 print("Viviendas y botín ",objetos.size()," / ",cajas.size()," · grupos de vegetación ",sectores.size()," · aspas ",aspas.size())
 escaleras(terreno)
 iluminacion()
 print("Vehículos ",flota.size())
 entorno()
 cuerpo=CharacterBody3D.new()
 add_child(cuerpo)
 cuerpo.floor_snap_length=.42
 cuerpo.floor_max_angle=deg_to_rad(48)
 var shape := CollisionShape3D.new()
 var capsule := CapsuleShape3D.new()
 capsule.height=1.86
 capsule.radius=.38
 shape.shape=capsule
 shape.position.y=.93
 cuerpo.add_child(shape)
 camara=Camera3D.new()
 cuerpo.add_child(camara)
 camara.current=true
 camara.position.y=1.78
 camara.near=.09
 camara.far=1800
 hud=Label.new()
 add_child(hud)
 hud.position=Vector2(22,18)
 hud.add_theme_font_size_override("font_size",18)
 hud.add_theme_constant_override("outline_size",7)
 hud.add_theme_color_override("font_outline_color",Color("192f45"))
 viajar(5)
 cargado=true
 if not prueba:
  elegir(0)
  camara.rotation.x=-.175
 if prueba:comprobar()
 else:Input.mouse_mode=Input.MOUSE_MODE_CAPTURED

func cilindro(body: StaticBody3D,p: Vector3,r: float,h: float):
 var c := CylinderShape3D.new()
 c.radius=r
 c.height=h
 var col := CollisionShape3D.new()
 col.shape=c
 col.position=p+Vector3.UP*(h*.5-.16)
 body.add_child(col)

func entorno():
 sol=DirectionalLight3D.new()
 sol.rotation_degrees=Vector3(-51,-54,0)
 sol.shadow_enabled=true
 sol.directional_shadow_max_distance=140
 add_child(sol)
 var world := WorldEnvironment.new()
 var env := Environment.new()
 world.environment=env
 env.background_mode=Environment.BG_SKY
 env.sky=Sky.new()
 if partida and movil:
  var cielo=ShaderMaterial.new()
  cielo.shader=preload("res://CieloMovil.gdshader")
  cielo.set_shader_parameter("veta",veta)
  env.sky.sky_material=cielo
 elif partida:
  var firmamento=ShaderMaterial.new()
  firmamento.shader=load("res://Alisios.gdshader")
  env.sky.sky_material=firmamento
 else:env.sky.sky_material=ProceduralSkyMaterial.new()
 env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
 env.ambient_light_color=Color("e1eaff")
 env.ambient_light_energy=.91
 sol.light_color=Color("fff1d6")
 sol.light_energy=.91
 env.fog_enabled=true
 env.fog_density=.00195
 env.fog_light_color=Color("b8dcf6")
 add_child(world)
 clima=CPUParticles3D.new()
 clima.emitting=false
 clima.amount=1200
 clima.lifetime=1.14
 clima.emission_shape=CPUParticles3D.EMISSION_SHAPE_BOX
 clima.emission_box_extents=Vector3(9,0,9)
 clima.direction=Vector3(0,-1,0)
 clima.spread=2.0
 clima.gravity=Vector3(.1,-2,0)
 clima.mesh=BoxMesh.new()
 var material := StandardMaterial3D.new()
 material.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
 material.albedo_color=Color("d0ebff")
 clima.mesh.material=material
 add_child(clima)

func viajar(k:int):
 parar()
 villa=k
 var b=villas[k].homes[0]
 direccion=b.a
 cuerpo.position=vec(b.puertas[0])+Vector3.UP*.26
 cuerpo.velocity=Vector3.ZERO
 cuerpo.rotation.y=direccion
 camara.rotation.x=.045

func _unhandled_input(e):
 if not cargado or prueba:return
 if e is InputEventMouseButton and e.pressed:
  if e.button_index==MOUSE_BUTTON_LEFT and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:golpear()
  Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
 if e is InputEventMouseMotion and not conductor and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
  cuerpo.rotation.y-=e.relative.x*.0027
  camara.rotation.x=clamp(camara.rotation.x-e.relative.y*.0027,-1.20,1.24)
 if e is InputEventKey and e.pressed and not e.echo:
  if e.keycode==KEY_J:
   get_tree().change_scene_to_file("res://Duelo.tscn")
   return
  if e.keycode==KEY_Q:golpear()
  if e.keycode==KEY_TAB:elegir((actual+1)%equipo.size())
  if e.keycode==KEY_V:
   tercera=not tercera
   if tercera:camara.rotation.x=-.175
  if e.keycode==KEY_F and not conductor:
   saludo=3.
   tercera=true
   camara.rotation.x=-.145
  if e.keycode==KEY_ESCAPE:Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
  if e.keycode>=KEY_1 and e.keycode<=KEY_8:viajar(e.keycode-KEY_1)
  if e.keycode==KEY_E:usar()
  if e.keycode==KEY_G:lugar(0,villa)
  if e.keycode==KEY_O:lugar(1,villa)
  if e.keycode==KEY_B:lugar(2,villa)
  if e.keycode==KEY_N:nueva()
  if e.keycode==KEY_R:viajar(villa)
  if e.keycode==KEY_C:tiempo_manual=(tiempo_manual+1)%3

func detectar():
 var p:=cuerpo.position
 var menor:=INF
 for k in villas.size():
  var t=villas[k]
  var distancia=Vector2(p.x-t.x,-p.z-t.y).length()
  if distancia<menor:
   menor=distancia
   villa=k
 techo=false
 foco=""
 for h in villas[villa].homes:
  var local:=Vector2(p.x-h.x,-p.z-h.y).rotated(-h.a)
  if abs(local.x)<h.w and abs(local.y)<h.d and p.y<villas[villa].z+3.4*h.levels:
   techo=true
   if not recogidos.has(h.id) and p.distance_to(vec(h.loot))<1.85:foco=h.id
   break
 proximidad()
 return menor

func recoger():
 if foco=="" or recogidos.has(foco):return
 recogidos[foco]=true
 objetos[foco].hide()
 cajas[foco].set_deferred("collision_layer",0)
 aviso="Suministros de "+foco
 segundos=2
 foco=""

func _physics_process(dt):
 if not cargado or prueba:return
 if conductor:
  manejar(float(Input.is_key_pressed(KEY_W))-float(Input.is_key_pressed(KEY_S)),float(Input.is_key_pressed(KEY_D))-float(Input.is_key_pressed(KEY_A)),Input.is_key_pressed(KEY_SPACE),dt)
 else:
  var dir:=Vector3(float(Input.is_key_pressed(KEY_D))-float(Input.is_key_pressed(KEY_A)),0,float(Input.is_key_pressed(KEY_S))-float(Input.is_key_pressed(KEY_W))).normalized()
  var sigilo=Input.is_key_pressed(KEY_CTRL)
  if sigilo and not bajo:cambio_postura=.31
  bajo=sigilo
  defender=Input.is_mouse_button_pressed(MOUSE_BUTTON_RIGHT) or Input.is_key_pressed(KEY_X)
  dir=cuerpo.transform.basis*dir*(2.1 if bajo else (8.3 if Input.is_key_pressed(KEY_SHIFT) else 4.35))
  cuerpo.velocity.x=dir.x
  cuerpo.velocity.z=dir.z
  cuerpo.velocity.y=max(-29.,cuerpo.velocity.y-22.*dt)
  if cuerpo.is_on_floor() and Input.is_key_pressed(KEY_SPACE):
   cuerpo.velocity.y=5.6
   en_salto=.56
  cuerpo.move_and_slide()
  if bodega==null and cuerpo.position.y < altura_agua(cuerpo.position)-1.25 or max(abs(cuerpo.position.x),abs(cuerpo.position.z))>1999:
   viajar(villa)
   aviso="Regreso a tierra firme"
   segundos=2
 var dist=detectar()
 actualizar_actor(dt)
 var c=datos.clima[villa]
 reloj+=dt
 var fase:=fposmod(reloj-c[1],c[0])
 var precipita:bool=(fase<c[2] and dist<c[6] and tiempo_manual==0) or tiempo_manual==1
 if bodega!=null:precipita=false
 var nieve:=villa==3
 sol.light_energy=.47 if precipita else 1.17
 clima.position=cuerpo.position+Vector3.UP*(3.55 if nieve else 9.3)
 var activa=precipita and not techo
 if activa and (not clima.emitting or (clima.initial_velocity_min<5)!=nieve):
  clima.mesh.size=Vector3(.059,.059,.059) if nieve else Vector3(.013,.38,.013)
  clima.initial_velocity_min=2.44 if nieve else 10.9
  clima.initial_velocity_max=3.92 if nieve else 12.3
  clima.restart()
 clima.emitting=activa
 clima.visible=activa
 for par in aspas:par[0].global_rotate(par[1],.46*dt)
 segundos-=dt
 var tiempo=("Nieve" if nieve else "Lluvia") if precipita else "Despejado"
 var estado="Bóveda" if bodega!=null else tiempo
 if conductor:estado=str(round(abs(rapidez)*3.6))+" km/h"
 hud.text="%s   ·   %s   ·   %d / 383 cofres   ·   %d / 8 sellos\nWASD   Mover    /    1–8   Viajar    /    G   Garaje    /    O   Obra    /    B   Ruinas    /    C   Clima\n%s    %s"%[villas[villa].name,estado,recogidos.size(),sellos.size(),"E   Abrir cofre" if foco!="" else pista,aviso if segundos>0 else ""]

 hud.text+="\n"+str(equipo[actual])+"    ·    Tab   Cambiar    /    F   Gesto    /    V   Cámara    /    Ctrl   Agacharse    /    Q   Atacar    /    X   Guardia    /    J   Duelos"
func comprobar():
 await get_tree().physics_frame
 await get_tree().physics_frame
 var shape:=CapsuleShape3D.new()
 shape.radius=.38
 shape.height=1.86
 var q:=PhysicsShapeQueryParameters3D.new()
 q.shape=shape
 var estado=get_world_3d().direct_space_state
 var errores:=0
 var total:=0
 var cortes:=0
 for i in villas.size():
  var t=villas[i]
  for p in t.spawn:
   q.transform=Transform3D(Basis(),vec(p)+Vector3.UP*.986)
   if not estado.intersect_shape(q,1).is_empty():errores+=1
  for h in t.homes:
   var c=vec(h.use)
   var a=vec(h.puertas[0])
   var b=vec(h.puertas[1])
   var m=Vector3(h.x,t.z,-h.y)
   var axis=(b-a).normalized()
   var mitad=m+axis*axis.dot(c-m)
   c.y=t.z
   for path in [[a,mitad],[mitad,c],[mitad,b]]:
    q.transform=Transform3D(Basis(),path[0]+Vector3.UP*1.037)
    q.motion=path[1]-path[0]
    var collision=estado.cast_motion(q)
    if collision[0]<.999:
     errores+=1
     if errores<5:print("Obstáculo en ",h.id," ",collision)
    cortes+=1
   cuerpo.position=c
   detectar()
   if foco!=h.id or not objetos.has(h.id) or objetos[h.id].global_position.distance_to(vec(h.loot))>.02:errores+=1
   else:recoger()
   total+=1
  q.motion=Vector3.ZERO
 print("Prueba de Godot · barridos ",cortes," casas ",total," recogidos ",recogidos.size()," errores ",errores)
 get_tree().quit(0 if errores==0 and total==383 else 2)

var flota={}
var conductor:CharacterBody3D
var rapidez:=0.0
var bodega=null
var sellos={}
var pista=""
var accion=null
var tesoros={}
var serie=1
func punto(p,u:float,v:float,z:float)->Vector3:
 return Vector3(p.x,z,-p.y)+Basis(Vector3.UP,p.a)*Vector3(u,0,-v)
func escaleras(suelo):
 var cantidad=0
 for t in villas:
  for casa in t.homes:
   for j in range(1,int(casa.levels)):
    var inicio=t.z if j==1 else t.z+.125+(j-1)*3.4
    var fin=t.z+.125+j*3.4
    var largo=2*(casa.d-1.66)
    var obj=CollisionShape3D.new()
    var forma=BoxShape3D.new()
    forma.size=Vector3(2.18,.11,Vector2(largo,fin-inicio).length())
    obj.shape=forma
    var giro=Basis(Vector3.UP,casa.a)*Basis(Vector3.RIGHT,atan2(fin-inicio,largo))
    obj.transform=Transform3D(giro,punto(casa,-casa.w+1.39,0,.5*(inicio+fin))-giro.y*.055)
    suelo.add_child(obj)
    cantidad+=1
 print("Tramos transitables ",cantidad)
func vehiculo(vista):
 var carro=CharacterBody3D.new()
 carro.name="Rover_"+str(flota.size())
 var k=int(str(vista.name).split("_")[-1])
 var base=datos.sites[k]
 add_child(carro)
 carro.position=vista.global_position
 carro.rotation.y=base.a+PI
 carro.floor_snap_length=.56
 carro.floor_max_angle=deg_to_rad(49)
 carro.floor_constant_speed=true
 carro.max_slides=6
 vista.reparent(carro,true)
 var col=CollisionShape3D.new()
 col.shape=BoxShape3D.new()
 col.shape.size=Vector3(2.28,1.83,4.15)
 col.position.y=.915
 carro.add_child(col)
 flota[k]=carro
func iluminacion():
 for k in 8:
  var p=datos.sites[k+16]
  for i in [-1,1]:
   var luz=OmniLight3D.new()
   luz.light_color=Color("8ac6ff")
   luz.omni_range=24
   luz.light_energy=1.74
   luz.position=punto(p,0,11*i,-83.22)
   add_child(luz)
  var sello=OmniLight3D.new()
  sello.light_color=Color("ffb13a")
  sello.omni_range=7.28
  sello.light_energy=8.86
  add_child(sello)
  sello.position=objetivo(p)+Vector3.UP*2.42
  tesoros[k]=sello
func objetivo(p)->Vector3:
 var n=(serie+3*int(p.k))%4
 return punto(p,8.54 if n%2==0 else -8.54,-13.27 if n<2 else 13.27,-88)
func nueva():
 serie+=1
 for k in 8:
  tesoros[k].position=objetivo(datos.sites[k+16])+Vector3.UP*2.42
  tesoros[k].visible=true
 sellos.clear()
 for n in recogidos:
  objetos[n].show()
  cajas[n].set_deferred("collision_layer",1)
 recogidos.clear()
 viajar(villa)
func avisar(texto):
 aviso=texto
 segundos=3.7
func lugar(i:int,k:int):
 viajar(k)
 var p=datos.sites[k+8*i]
 cuerpo.position=punto(p,1.41 if i==1 else 0,[-5.03,-8.5,-7.12][i],p.z+.19)
 cuerpo.rotation.y=p.a
 camara.rotation.x=-.087 if i==0 else .125
func parar():
 if conductor:
  conductor.velocity=Vector3.ZERO
  cuerpo.remove_collision_exception_with(conductor)
 conductor=null
 rapidez=0
 bodega=null
 accion=null
 pista=""
 camara.position=Vector3(0,1.78,0)
func proximidad():
 accion=null
 pista=""
 if conductor:
  accion=[0,conductor]
  pista="E  Frenar" if abs(rapidez)>1.3 else "E  Bajar"
 elif bodega!=null:
  techo=true
  if cuerpo.position.distance_to(punto(bodega,0,-17,-88))<2.51:
   accion=[2,bodega]
   pista="E  Salir de la bóveda"
  elif not sellos.has(bodega.id) and cuerpo.position.distance_to(objetivo(bodega))<2.41:
   accion=[3,bodega]
   pista="E  Tomar el sello"
 elif not techo:
  for c in flota.values():
   if cuerpo.position.distance_to(c.position)<4.02:
    accion=[0,c]
    pista="E  Conducir"
    return
  for b in datos.sites:
   if b.kind==2 and cuerpo.position.distance_to(punto(b,0,2,b.z))<2.8:
    accion=[1,b]
    pista="E  Entrar en la bóveda"
   if b.kind==1 and cuerpo.position.distance_to(punto(b,-4.66,2.71,b.z))<2.68:
    accion=[4,b]
    pista="E  Leer pista"
   if b.kind==0:
    var a:Vector2=Vector2(cuerpo.position.x-b.x,-cuerpo.position.z-b.y).rotated(-b.a)
    if abs(a.x)<6 and abs(a.y)<5.5:techo=true
 else:
  for h in villas[villa].homes:
   if h.levels<2:continue
   var pt=punto(h,h.w-1.18,-1.62,cuerpo.position.y)
   if cuerpo.position.y>villas[villa].z+2.51 and pt.distance_to(cuerpo.position)<2.11:
    accion=[5,h]
    pista="E  Leer carta"
func manejar(avance:float,giro:float,freno:bool,dt:float):
 rapidez=move_toward(rapidez,0 if freno else (-6 if avance<0 else 19.2)*abs(avance),dt*(36 if freno else 18 if rapidez*avance<0 else 8))
 var antes=conductor.transform
 conductor.rotation.y-=giro*rapidez*dt*1.38/(5+abs(rapidez))
 var horizontal=-conductor.basis.z*rapidez
 conductor.velocity=Vector3(horizontal.x,max(-18.,conductor.velocity.y-24*dt),horizontal.z)
 conductor.move_and_slide()
 var v=conductor.position
 if v.y<altura_agua(v)-.32 or abs(v.x)>1997 or abs(v.z)>1997:
  conductor.transform=antes
  conductor.velocity=Vector3.ZERO
  rapidez=0
 elif abs(rapidez)>2 and v.distance_to(antes.origin)<abs(rapidez)*dt*.29:rapidez=0
 cuerpo.position=conductor.position
 cuerpo.rotation.y=conductor.rotation.y
 cuerpo.velocity=Vector3.ZERO
 camara.position=Vector3(0,1.68,0)
 camara.rotation.x=-.118
func bajar():
 if abs(rapidez)>1.3:
  rapidez=0
  return
 var espacio=get_world_3d().direct_space_state
 var forma=CapsuleShape3D.new()
 forma.radius=.39
 forma.height=1.86
 var par=PhysicsShapeQueryParameters3D.new()
 par.shape=forma
 par.exclude=[cuerpo.get_rid()]
 for offset in [Vector3(2,0,0),Vector3(-2,0,0),Vector3(0,0,3.18),Vector3(0,0,-3.18)]:
  var dest=conductor.to_global(offset)
  var r=PhysicsRayQueryParameters3D.create(dest+Vector3.UP*1.14,dest-Vector3.UP*1.32)
  r.exclude=[cuerpo.get_rid(),conductor.get_rid()]
  var piso=espacio.intersect_ray(r)
  if piso.is_empty() or piso.position.y<altura_agua(piso.position)-.19:continue
  par.transform=Transform3D(Basis(),piso.position+Vector3.UP*1.1)
  if not espacio.intersect_shape(par,1).is_empty():continue
  cuerpo.position=piso.position+Vector3.UP*.14
  parar()
  return
 avisar("Hace falta espacio. Retrocede para bajar.")
func usar():
 if accion==null:
  recoger()
  return
 var p=accion[1]
 match accion[0]:
  0:
   if conductor:
    bajar()
   else:
    conductor=p
    cuerpo.add_collision_exception_with(conductor)
    rapidez=0
    avisar("W y S   Acelerar y retroceder   /   A y D   Girar   /   Espacio   Frenar")
  1:
   bodega=p
   cuerpo.position=punto(p,0,-16,-87.86)
   cuerpo.rotation.y=p.a
   cuerpo.velocity=Vector3.ZERO
   camara.rotation.x=-.076
   avisar("Busca una luz dorada y regresa al rombo.")
  2:
   cuerpo.position=punto(p,0,-1.54,p.z+.14)
   cuerpo.rotation.y=p.a+PI
   cuerpo.velocity=Vector3.ZERO
   bodega=null
  3:
   sellos[p.id]=true
   tesoros[int(p.k)].visible=false
   avisar("Sello "+str(p.id)+" recuperado. Regresa al rombo.")
  4:
   var q=datos.sites[16+int(p.k)]
   var rumbo=Vector2(q.x-p.x,q.y-p.y)
   avisar("Santuario a %d m hacia %s"%[round(rumbo.length()),["E","NE","N","NO","O","SO","S","SE"][posmod(round(rumbo.angle()/(PI/4)),8)]])
  5:avisar("Carta de "+p.id+" · Revisa las cajas de la obra. Pulsa O para ir.")
 proximidad()

# La física se mantiene en el cuerpo de la isla. Los modelos son hijos visuales.
const equipo=["Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro"]
const escalas=[.611,.633,.574,.54,.596,.525,.63]
var actual:=0
const Brisa=preload("res://Brisa.gd")
var rafagas:={}
var ataque:=0.
var en_salto:=0.
var bajo:=false
var defender:=false
var cambio_postura:=0.
func golpear():
 if not conductor and ataque<=0.:
  ataque=1.3333
  saludo=0.
  tercera=true

var tercera:=true
var actor:Node3D
var reproductor:AnimationPlayer
var saludo:=0.
var sonda:PhysicsShapeQueryParameters3D
var tomas:={}
var brazo_camara:=4.05

func elegir(k:int):
 if k<0 or k>=equipo.size():return
 if not tomas.has(k):
  var doc=GLTFDocument.new()
  var state=GLTFState.new()
  var path="res://modelos/"+equipo[k]+".glb"
  var err=doc.append_from_buffer(FileAccess.get_file_as_bytes(path),"",state)
  if err!=OK:
   avisar("Modelo no disponible")
   return
  var modelo=doc.generate_scene(state,24)
  modelo.scale=Vector3.ONE*escalas[k]
  modelo.rotation.y=PI
  cuerpo.add_child(modelo)
  tomas[k]=modelo
  var esqueleto=modelo.find_children("*","Skeleton3D",true,false)[0]
  var brisa=Brisa.new()
  esqueleto.add_child(brisa)
  brisa.preparar(esqueleto)
  rafagas[k]=brisa
 if actor:
  actor.visible=false
  reproductor.stop()
 actor=tomas[k]
 actor.visible=not conductor and tercera
 reproductor=actor.find_children("*","AnimationPlayer",true,false)[0]
 for nombre in ["Reposo","Caminar","Correr","Gesto","Agacharse","Guardia","Ataque","Salto","Agachado","Avance bajo"]:
  var clip=reproductor.get_animation(nombre)
  clip.loop_mode=Animation.LOOP_NONE if nombre in ["Gesto","Ataque","Agacharse","Salto"] else Animation.LOOP_LINEAR
  if nombre=="Salto":
   for j in clip.get_track_count():
    if clip.track_get_type(j)==Animation.TYPE_POSITION_3D and str(clip.track_get_path(j)).ends_with(":Raiz"):clip.track_set_enabled(j,false)
 actual=k
 ataque=0.
 en_salto=0.
 saludo=0.
 actor.rotation.y=PI
 reproductor.play("Reposo")
 if not sonda:
  sonda=PhysicsShapeQueryParameters3D.new()
  var esfera=SphereShape3D.new()
  esfera.radius=.18
  sonda.shape=esfera
  sonda.exclude=[cuerpo.get_rid()]
 avisar(equipo[k])

func actualizar_actor(dt:float):
 if not actor:return
 if conductor or not tercera:
  actor.visible=false
  ataque=0.
  en_salto=0.
  saludo=0.
  if not conductor:camara.position=Vector3(0,1.78,0)
  return
 var v=cuerpo.basis.inverse()*cuerpo.velocity
 var velocidad=Vector2(v.x,v.z).length()
 var ritmo:=1.0
 var clip:="Reposo"
 if velocidad>.12:
  saludo=0.
  actor.rotation.y=lerp_angle(actor.rotation.y,atan2(v.x,v.z),1.-exp(-16.*dt))
  clip="Correr" if velocidad>5.4 else "Caminar"
  ritmo=1.46 if clip=="Correr" else 1.38
 elif saludo>0:
  saludo=maxf(0,saludo-dt)
  clip="Gesto"
  actor.rotation.y=lerp_angle(actor.rotation.y,0.,1.-exp(-18.*dt))
 if cambio_postura>0.:cambio_postura=maxf(0,cambio_postura-dt)
 if bajo:
  clip="Avance bajo" if velocidad>.12 else ("Agacharse" if cambio_postura>0. else "Agachado")
  ritmo=3.15 if clip=="Agacharse" else 1.
 if defender:clip="Guardia";ritmo=1.
 if ataque>0.:
  clip="Ataque"
  ritmo=1.
  ataque=maxf(0,ataque-dt)
 if en_salto>0.:
  clip="Salto"
  ritmo=2.36
  en_salto=maxf(0,en_salto-dt)
 if reproductor.current_animation!=clip:reproductor.play(clip,.09)
 var rel=actor.global_basis.orthonormalized().inverse()*cuerpo.velocity
 rafagas[actual].alimentar(rel,.35 if techo else (1.82 if clima.emitting else 1.),dt)
 reproductor.speed_scale=ritmo
 var pivote=Vector3(0,1.18,0)
 var distancia=4.05
 var mirada=camara.transform.basis.z
 sonda.transform=Transform3D(Basis(),cuerpo.to_global(pivote))
 sonda.motion=cuerpo.basis*mirada*distancia
 var espacio=get_world_3d().direct_space_state
 var hit=espacio.cast_motion(sonda)
 if hit.size()>=1:distancia=maxf(.12,distancia*hit[0]-.065)
 brazo_camara=minf(distancia,lerpf(brazo_camara,distancia,1.-exp(-8.*dt)))
 actor.visible=brazo_camara>1.02
 camara.position=pivote+mirada*brazo_camara
 if not actor.visible:camara.position=Vector3(0,1.57,0)
