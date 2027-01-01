extends Node3D
const Motor=preload("res://Partida.gd")
const Efectos=preload("res://Vortice.gd")
const Brisa=preload("res://Brisa.gd")
const HUD=preload("res://Horizonte.gd")
const NOMBRES=["Reposo","Caminar","Correr","Gesto","Agacharse","Guardia","Ataque","Salto","Agachado","Avance bajo","Especial","Giro360","Esquiva","Impacto","Caida","Victoria","PasoLateral","Disparo","Recarga","Curar","Recoger","Planear","Tajo","Estocada","Apuntar","CarreraArmada","Aterrizar"]+Motor.CAT.CLIPS+["Tendido","Reptar"]

const DT=1./24.
const comandos=["","disparo","especial","esquiva","recargar","arma","salto","curar","","abrir"]
var desde_cubierta=false
var c=Motor.new()
var guardiana=preload("res://AlaAzul.gd").new()
var fx=Efectos.new()
var optica=ColorRect.new()
var cristal=ShaderMaterial.new()
var toma_nova=false
var eje_nova=Vector3.FORWARD
var foco_nova=Vector3.ZERO
var margen_nova=[null,null]
var pista=Node3D.new()
var nivel
var ojo=Camera3D.new()
var bajar=0.
var distancia_segura=0.
var interior=0.
var trazos=MeshInstance3D.new()
var mira_limpia=ShaderMaterial.new()
var focos=[]
# Punto de paso fijo respecto del hombro al cambiar de óptica.
const HOMBRO=.59
const EJE=1.20
var mat=StandardMaterial3D.new()
var ui=HUD.new()
var arrastre=preload("res://Descartar.gd").new()
var actores=[]
var piezas={}
var recargas={}
var flores=[]
func sonido_arma(tipo,w):
 if tipo=="recargar":return "carga%02d"%w
 if tipo=="bala":return "tiro%02d"%w
 return ""
var jugador=0
var piloto=0
var anclado=false
var es=true
var acum=0.
var cursor=0
var ang=0.
var alto=.045
var distancia=1.
var stick=Vector2.ZERO
var manos={}
var dedo_poder=-999
func empezar_pulso(dedo):
 if modal() or es or toma_nova or c.fin>=0 or dedo_poder!=-999:return
 var a=c.jugadores[jugador]
 if a.caido or a.salvando>=0 or a.hielo>0. or a.acto!="" or a.flight or a.cd>0. or not a.vivo:return
 manos.clear();manos[dedo]=2;stick=Vector2.ZERO
 dedo_poder=dedo;ads=false;sprint=false;orden="";buffer=0.
 rotular()
func fin_pulso(dedo,cancelado=false):
 if dedo!=dedo_poder or dedo_poder==-999:return
 manos.erase(dedo);dedo_poder=-999;stick=Vector2.ZERO
 var a=c.jugadores[jugador]
 if cancelado or modal() or es or c.fin>=0 or not a.vivo:
  a.canal=0;orden="";buffer=0.
 elif not a.agotada and a.cd<=0. and a.acto=="":
  if a.canal>0:Motor.Pulso.soltar(c,a,a.canal)
  else:activar("especial")
 rotular()
func _notification(what):
 if what in [NOTIFICATION_APPLICATION_FOCUS_OUT,NOTIFICATION_APPLICATION_PAUSED]:
  rendimiento.interrumpir()
  manos.clear();stick=Vector2.ZERO
  sprint=false;ads=false;orden="";buffer=0.
  arrastre.limpiar();fiesta.activa=false
  if is_instance_valid(ui):
   ui.dedo=-99;ui.accion_ed="";ui.gesto_actual.clear()
  if dedo_poder!=-999:fin_pulso(dedo_poder,true)
  if inicial and is_physics_processing():rotular()
var sonidos={}
var orden=""
var buffer=0.
var pared=MeshInstance3D.new()
var restos={}
var volver=false
var pos_anterior=[]
var inicial=false
var siguiente=0.
var pruebas_ui=false
var sprint=false
var ads=false
var zoom=0.
var retroceso=0.
var en_mira=-1
var enganche=Vector3.ZERO
var auxiliar=0.
# Brazos específicos por combinación. Las piernas conservan su fase incluso durante una recarga.
func guardar_postura(pl,sk):
 var brazos=[];var piernas=[]
 for b in sk.get_bone_count():
  var n=String(sk.get_bone_name(b))
  if n.begins_with("Clavicula") or n.begins_with("Brazo.") or n.begins_with("Mano.") or n.begins_with("Antebrazo.") or n.begins_with("Falange") or n.begins_with("Pulgar") or n in ["Culata","Cargador","Cerrojo","Equipo.I","Boca"]:brazos.append(b)
  if n.begins_with("Pierna.") or n.begins_with("Rodilla.") or n.begins_with("Bota.") or n.begins_with("Apoyo") or n.begins_with("Punta.") or n.begins_with("Tobillo.") or n=="Cadera":piernas.append(b)
 var poses=[];var pies=[]
 for w in 15:
  pl.play(NOMBRES[31+w*2],0.);pl.seek(0.,true);pl.advance(0.)
  var pose=[]
  for b in brazos:pose.append([b,sk.get_bone_pose_rotation(b),sk.get_bone_pose_scale(b),sk.get_bone_pose_position(b)])
  poses.append(pose)
 var bajos=[]
 for j in sk.get_bone_count():
  var n=String(sk.get_bone_name(j))
  if j in piernas or n in ["Raiz","Lumbar","Pecho","Cuello","Cabeza"] or n.begins_with("Faldon."):bajos.append(j)
 for accion in ["Caminar","PasoLateral","CarreraArmada","Agachado","Avance bajo","Tendido","Reptar"]:
  var ciclo=[]
  pl.play(accion,0.)
  for f in 48:
   pl.seek(pl.current_animation_length*f/48.,true);pl.advance(0.)
   var muestra=[]
   for b in (piernas if pies.size()<3 else bajos):muestra.append([sk.get_bone_pose_rotation(b),sk.get_bone_pose_position(b)])
   ciclo.append(muestra)
  pies.append(ciclo)
 pl.stop()
 return {bajos=bajos,arma=poses,pies=pies,piernas=piernas,pecho=sk.find_bone("Pecho"),fase=0.,mezcla=0.,inclinacion=0.}
func superponer_arma(b,h,dt):
 var cfg=b.postura;var sk=b.sk
 var normal=h.clip in [1,7,8,9,16,24,25,61,62]
 var ocupado=h.clip>=31 or h.clip==30
 if not h.vivo or h.caido or h.arma<0 or not (normal or ocupado):cfg.mezcla=0.;return
 if normal:
  for pose in cfg.arma[h.arma]:
   sk.set_bone_pose_rotation(pose[0],pose[1]);sk.set_bone_pose_scale(pose[0],pose[2]);sk.set_bone_pose_position(pose[0],pose[3])
 if h.clip in [7,8,9,61,62]:
  cfg.mezcla=0.
  return
 if h.postura>0:
  var mov=h.vel>.12
  var t=48.*(h.pasos if mov else fposmod(c.reloj*.63,1.))
  var ciclo=cfg.pies[3+(h.postura-1)*2+int(mov)]
  var u=int(t)%48;var v=(u+1)%48;var w=t-u
  for j in cfg.bajos.size():
   var ib=cfg.bajos[j]
   sk.set_bone_pose_rotation(ib,ciclo[u][j][0].slerp(ciclo[v][j][0],w))
   sk.set_bone_pose_position(ib,ciclo[u][j][1].lerp(ciclo[v][j][1],w))
  return
 var avanza=clampf(h.vel/.8,0.,1.)
 cfg.mezcla=move_toward(cfg.mezcla,avanza,dt*8.)
 cfg.fase=fposmod(h.pasos-h.avance_pie*(1.-clampf(acum/DT,0.,1.)),1.)
 if cfg.mezcla>0.:
  var ciclo=cfg.pies[1 if h.lateral else (2 if h.vel>3.9 else 0)]
  var t=cfg.fase*48.;var u=int(t)%48;var v=(u+1)%48;var w=t-u
  for j in cfg.piernas.size():
   var id=cfg.piernas[j];var q=ciclo[u][j][0].slerp(ciclo[v][j][0],w)
   sk.set_bone_pose_rotation(id,sk.get_bone_pose_rotation(id).slerp(q,cfg.mezcla))
   var pos=ciclo[u][j][1].lerp(ciclo[v][j][1],w)
   sk.set_bone_pose_position(id,sk.get_bone_pose_position(id).lerp(pos,cfg.mezcla))
 # La inclinación del pecho gira ambas manos y el arma como conjunto.
 var phi=cfg.fase*TAU
 var inclinacion=(.23 if h.clip==25 else .032)*cfg.mezcla
 if b.id==piloto and not es and not ui.inicio and h.acto!="recargar":
  inclinacion+=clampf(alto-.018,-.38,.59)*(.94 if ads else .68)
 cfg.inclinacion=lerpf(cfg.inclinacion,inclinacion,1.-exp(-dt*14.))
 var actual=sk.get_bone_pose_rotation(cfg.pecho)
 var base=sk.get_bone_rest(cfg.pecho).basis.get_rotation_quaternion()
 var cambio=Quaternion(Vector3.RIGHT,cfg.inclinacion+.027*cos(phi*2)*cfg.mezcla)*Quaternion(Vector3.UP,.048*sin(phi)*cfg.mezcla)
 sk.set_bone_pose_rotation(cfg.pecho,(actual*base.inverse()*cambio*base).normalized())
var sombras=preload("res://Huellas.gd").new()
var pradera=preload("res://Pradera.gd").new()
var dinamica=true
var rendimiento=preload("res://RendimientoMovil.gd").new()
var turno_pose=0
var poses_actualizadas=0
func imagen():
 if DisplayServer.get_name()!="headless":
  DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
  Engine.max_fps=ui.limite
 var vp=get_viewport()
 rendimiento.reset();ui.p95_ms=-1
 if ui.movil:
  Engine.physics_ticks_per_second=30
  Engine.max_physics_steps_per_frame=4
 vp.scaling_3d_scale=[rendimiento.ESCALAS[0] if ui.movil else .7,.85,1.][ui.calidad]
 vp.msaa_3d=Viewport.MSAA_2X if ui.calidad==2 else Viewport.MSAA_DISABLED
 pradera.configurar(ui.calidad)
 nivel.sol.shadow_enabled=ui.calidad>0
 nivel.sol.directional_shadow_max_distance=[48.,84.,140.][ui.calidad]
 restaurar_distancia()
 for grupo in nivel.find_children("*","MultiMeshInstance3D",true,false):
  grupo.visibility_range_end=[144. if ui.movil else 280.,430.,610.][ui.calidad]
  grupo.visibility_range_end_margin=[16.,24.,32.][ui.calidad]
  if grupo.has_meta("bosque"):
   var original=grupo.get_meta("bosque")
   grupo.multimesh.mesh=original.get_meta("media",original) if ui.calidad==0 else original
func restaurar_distancia():
 ojo.far=[295. if ui.movil else 780.,1090.,1350.][ui.calidad]
 rendimiento.interrumpir();ui.p95_ms=-1
func acabado(b):
 if not b.has("sk"):return
 var pieza=b.pieza
 var estilo=ui.piel if b.id==jugador else 0
 var destello=Color(Motor.CAT.COLOR[maxi(0,b.equipo)])
 if estilo:destello=Color("8cfcff" if estilo==1 else "ffca59")
 b.luces=[]
 for j in pieza.mesh.get_surface_count():
  var base=pieza.mesh.surface_get_material(j)
  var zona=base.resource_name
  var mat0=base.duplicate()
  mat0.vertex_color_use_as_albedo=true
  mat0.rim_enabled=true;mat0.rim=.21;mat0.rim_tint=.24
  if zona=="Carcasa":
   mat0.clearcoat_enabled=true;mat0.clearcoat=.55;mat0.clearcoat_roughness=.21
   mat0.metallic=.39;mat0.roughness=.265
   if estilo:
    mat0.vertex_color_use_as_albedo=false
    mat0.albedo_color=Color("288cff" if estilo==1 else "f54558")
  elif zona=="Bisel":
   mat0.roughness=.26;mat0.metallic=.61
   if estilo:
    mat0.vertex_color_use_as_albedo=false
    mat0.albedo_color=Color("dcefff" if estilo==1 else "f4973c")
  elif zona=="Pulso":
   mat0.vertex_color_use_as_albedo=false;mat0.albedo_color=destello
   mat0.emission_enabled=true;mat0.emission=destello;mat0.emission_energy_multiplier=.68
   b.luces.append(mat0)
  elif zona=="Aleación":mat0.roughness=.32;mat0.metallic=.63
  elif zona=="Empuñadura":mat0.roughness=.72;mat0.metallic=.035
  pieza.set_surface_override_material(j,mat0)
func apuntar():
 if c.jugadores[piloto].arma<0:return
 ads=not ads
 sprint=false
func carrera():
 if not es and not ui.inicio:c.jugadores[piloto].postura=0
 sprint=not sprint
 ads=false
func _ready():
 nivel=load("res://Isla.tscn").instantiate()
 nivel.partida=true
 add_child(nivel)
 c.iniciar_terreno(nivel.datos)
 add_child(sombras)
 add_child(pradera);pradera.preparar(c,nivel)
 nivel.set_physics_process(false);nivel.set_process_unhandled_input(false)
 nivel.clima.emitting=false
 add_child(pista);pista.add_child(guardiana)
 pista.add_child(ojo);ojo.make_current();ojo.fov=53.;ojo.near=.09;ojo.far=1350.
 mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
 mat.vertex_color_use_as_albedo=true;mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
 mat.cull_mode=BaseMaterial3D.CULL_DISABLED
 trazos.mesh=ArrayMesh.new();trazos.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 pista.add_child(trazos)
 mira_limpia.shader=Shader.new()
 mira_limpia.shader.code="""
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
void fragment(){
 vec2 q=(SCREEN_UV-vec2(.5))*vec2(VIEWPORT_SIZE.x/VIEWPORT_SIZE.y,1.);
 ALBEDO=COLOR.rgb;
 ALPHA=COLOR.a*mix(.34,1.,smoothstep(.038,.188,length(q)));
}
"""
 for i in 4:
  var foco=OmniLight3D.new()
  foco.visible=false;foco.shadow_enabled=false
  pista.add_child(foco);focos.append(foco)
 cristal.shader=preload("res://Nova.gdshader")
 optica.material=cristal
 optica.mouse_filter=Control.MOUSE_FILTER_IGNORE
 optica.visible=false
 add_child(optica)
 optica.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
 ui.desde_cubierta=desde_cubierta
 add_child(ui)
 Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
 for nombre in ["golpe","pesado","metal","aire","vuelta","cierre","pulso","tesoro","p0","p1","p2","p3","p4","p5","p6"]:
  var ruta="res://sonido/"+nombre+".wav"
  if FileAccess.file_exists(ruta):sonidos[nombre]=AudioStreamWAV.load_from_file(ruta)

 for j in 15:
  for base in ["tiro","carga"]:
   var nombre=base+("%02d"%j)
   sonidos[nombre]=AudioStreamWAV.load_from_file("res://sonido/"+nombre+".wav")
 for nombre in ["cambio","libre","contacto"]:
  sonidos[nombre]=AudioStreamWAV.load_from_file("res://sonido/"+nombre+".wav")
 var forma=CylinderMesh.new()
 forma.radial_segments=224;forma.height=460.;forma.top_radius=1.;forma.bottom_radius=1.
 forma.cap_top=false;forma.cap_bottom=false
 var cielo=ShaderMaterial.new();cielo.shader=Shader.new()
 cielo.shader.code="shader_type spatial; render_mode unshaded, cull_disabled, depth_draw_never; void fragment(){float i=pow(.5+.5*sin(UV.y*1500.+TIME*5.),8.);float f=pow(.5+.5*sin(UV.x*330.+TIME*2.),10.);float g=pow(.5+.5*sin(UV.x*1920.+sin(UV.y*830.+TIME*4.)*5.+TIME*1.8),16.);ALBEDO=mix(vec3(.24,.10,.89),vec3(.13,.91,1.),f+.58*g);ALPHA=.13+.08*i+.17*f+.16*g;}"
 forma.material=cielo;pared.mesh=forma;pared.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 pista.add_child(pared);pared.position=Vector3(c.META.x,163,c.META.y)
 for k in 7:actores.append(actor(k))
 assert(piezas.size()==15)
 imagen()
 if not desde_cubierta:iniciar(-1,true)
func pintar(mesh:ArrayMesh,f):
 mesh.clear_surfaces()
 if f.v.is_empty():return
 var t=[];t.resize(Mesh.ARRAY_MAX)
 t[Mesh.ARRAY_VERTEX]=f.v;t[Mesh.ARRAY_COLOR]=f.c
 mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,t)
 mesh.surface_set_material(0,mira_limpia if mesh==trazos.mesh and not toma_nova and not ui.inicio else mat)
func iluminar():
 var n=0
 var max_luces=1 if ui.movil and ui.calidad==0 and rendimiento.nivel==2 else ui.calidad+2
 for k in range(c.pulsos.size()-1,-1,-1):
  var e=c.pulsos[k];var edad=(c.tick-e[0]+fx.subpaso)/24.
  if edad>2.27 or n>=max_luces:break
  var tipo=e[2]
  if tipo not in ["tiro","magia","carga","bloqueo"]:continue
  var disparo=tipo in ["tiro","bloqueo"]
  var u=edad/(.13 if disparo else e[7])
  if u<0 or u>=1:continue
  var p0=Vector2(e[3],e[4]);var p1=Vector2(e[5],e[6])
  var p=p0
  if tipo=="tiro":p+=(p1-p0).normalized()*.83
  elif tipo=="bloqueo" or (tipo=="magia" and e[1]%7>=3):p=p1
  if p.distance_squared_to(c.jugadores[piloto].p)>1296.:continue
  var luz=focos[n];n+=1
  luz.visible=true
  luz.position=Vector3(p.x,c.suelo(p)+1.18,p.y)
  luz.light_color=Color("ffbd72") if tipo=="tiro" else (Color("65efff") if tipo=="bloqueo" else Color(c.COLORES[e[1]%7]))
  luz.omni_range=3.3 if disparo else 6.5
  luz.light_energy=2.4*(1.-u) if disparo else (u*u*1.6 if tipo=="carga" else 6.9*pow(1.-u,2)+1.45*exp(-pow((u-.49)/.12,2)))
  if tipo=="magia":
   var pico=exp(-pow((u-fx.GOLPE[e[1]%7]-.039)/.074,2))
   luz.omni_range=6.3+pico*2.6
   luz.light_color=Color(fx.TONO[e[1]%7]).lerp(Color(fx.LUZ[e[1]%7]),pico*.44)
   luz.light_energy+=pico*6.8
   if e[1]%7==3:
    var sol=smoothstep(.16,.461,u)*(1.-smoothstep(.62,.956,u))
    luz.light_color=Color("ff4320").lerp(Color("ffbe42"),sol)
    luz.omni_range=7.+6.7*sol
    luz.light_energy+=7.3*sol
    luz.position.y+=1.34*sol
  elif tipo=="carga" and e[1]%7==3:
   luz.light_color=Color("ff1562").lerp(Color("ff852c"),u)
   luz.light_energy=2.9*smoothstep(.02,.68,u)
 for i in range(n,focos.size()):focos[i].visible=false
func destello_nova(a):
 var t=(c.reloj-a.ult)+fx.subpaso*DT
 optica.visible=ui.calidad>0 and t>=.04 and t<2.97 and a.ult>=0. and a.vivo and not ui.inicio and not ads and not es and not modal()
 if not optica.visible:return
 var pos=actores[a.id].n.position+Vector3.UP*1.12
 if t>=.75:
  for k in range(c.pulsos.size()-1,-1,-1):
   var e=c.pulsos[k]
   if (c.tick-e[0])>55:break
   if e[1]==a.id and e[2]=="magia":
    var ix=5 if a.tipo>=3 else 3
    var q=Vector2(e[ix],e[ix+1])
    pos=Vector3(q.x,c.suelo(q)+1.47,q.y)
    break
 if ojo.is_position_behind(pos):optica.visible=false;return
 var centro=ojo.unproject_position(pos)/get_viewport().get_visible_rect().size
 var fuerza=smoothstep(.06,.69,t)*(1.-smoothstep(2.36,2.95,t))
 var t2=.75+2.25*fx.GOLPE[a.id%7]
 var delta=t-(t2 if t>=t2 else .75)
 var shock=smoothstep(-.032,.034,delta)*(1.-smoothstep(.057,.38,delta))
 cristal.set_shader_parameter("centro",centro.clamp(Vector2.ZERO,Vector2.ONE))
 cristal.set_shader_parameter("fuerza",fuerza)
 cristal.set_shader_parameter("instante",t)
 cristal.set_shader_parameter("calidad",float(ui.calidad))
 cristal.set_shader_parameter("radio",.07+.72*(1.-pow(1.-clampf(delta/.39,0.,1.),2.)))
 cristal.set_shader_parameter("impacto",shock)
 var tint=Color(fx.BORDE[a.id%7])
 if a.tipo==3:tint=Color("fe317f").lerp(Color("ffb43a"),smoothstep(.47,1.29,t))
 cristal.set_shader_parameter("ocaso",1. if a.tipo==3 else 0.)
 cristal.set_shader_parameter("tono",Vector3(tint.r,tint.g,tint.b))
# La cámara de muestra solo se activa por elección del jugador en Práctica.
func mostrar_poder():
 if not c.practica or es or modal() or toma_nova:return
 var a=c.jugadores[piloto]
 if a.flight or a.enCasa:
  c.cartel(a,"Busca un espacio abierto")
  return
 if a.acto!="" or a.cd>0.:
  c.cartel(a,"Recarga restante   %.1f s"%a.cd if a.cd>0. else "Termina el movimiento")
  return
 manos.clear();stick=Vector2.ZERO
 if dedo_poder!=-999:return
 activar("exhibir")
 toma_nova=true; margen_nova=[null,null]
 eje_nova=Vector3(sin(ang),0,cos(ang))
 foco_nova=actores[piloto].n.position
func despejar_nova(cen,offset):
 for k in range(1,51):
  var pt=cen+offset*(k/50.)
  var xz=Vector2(pt.x,pt.z)
  if c.bloqueado(xz,.19) or pt.y<c.suelo(xz)+.29:return (k-1)/50.
 return 1.
func camara_nova(a):
 var t=c.reloj-a.ult+clampf(acum,0.,DT)
 if orden in ["especial","exhibir"] and a.cd==0.:return
 if not c.practica or modal() or es or t>=6.11 or a.enCasa or a.flight or not a.vivo:
  toma_nova=false
  return
 if t<.75:eje_nova=Vector3(a.dir.x,0,a.dir.y)
 var id=a.id
 var q=actores[id].n.position
 var pre=t<.741
 var h=.75+fx.GOLPE[id]*2.25
 var f=smoothstep(.75,h,t)
 var av=smoothstep(h-.086,h+.44,t)
 var z=smoothstep(h+.33,3.03,t)
 var s1=smoothstep(.01,.45,t)
 var s2=smoothstep(.46,.76,t)
 var lat=eje_nova.cross(Vector3.UP)
 var cen=q+Vector3.UP*(1.09+s1*[.38,.49,.21,.31,.26,.35,.18][id])+eje_nova*.15
 var giro=[.71,-.61,.97,.79,.65,-.12,.71][id]+s1*.24
 var dist=2.62+s2*1.3
 var alto0=.17-s1*.23+s2*.57
 if not pre:
  for k in range(c.pulsos.size()-1,-1,-1):
   var e=c.pulsos[k]
   if c.tick-e[0]>55:break
   if e[1]==a.id and e[2]=="magia":
    var ix=3 if id<3 else 5
    var p0=Vector2(e[ix],e[ix+1])
    foco_nova=Vector3(p0.x,c.suelo(p0),p0.y)
    break
  cen=foco_nova+Vector3.UP*([1.44,1.9,1.86,2.04,1.75,1.84,1.69][id]+.31*av-.57*z)
  giro=[-1.45,.97,-.94,.27,-1.04,.455,1.31][id]+[1.92,-1.55,1.22,-.397,1.39,-.79,-1.95][id]*(t-.75)/2.25
  dist=9.36-1.58*f+3.8*av-2.11*z
  alto0=[3.06,3.38,2.99,2.07,5.47,1.69,4.21][id]-1.14*f+.64*av+.86*z
 if id==3:
  if pre:
   cen=q+Vector3.UP*(1.04+.25*s1)
   giro=.88*s1-.43
   dist=2.36+1.88*s1
   alto0=.18+.74*s1-.94*s2
  else:
   giro=-.91+.62*f-.29*av
   dist=10.49+.26*f+2.78*av-2.67*z
   alto0=5.26-4.43*f+.76*av+2.76*z
   cen=foco_nova+Vector3.UP*(2.9-.33*av-.68*z)
 if not pre:
  dist=[14.,15.,14.8,19.5,14.6,16.9,15.4][id]+2.31*av-1.08*z
  cen=foco_nova+Vector3.UP*([3.85,6.17-2.73*f,4.6,4.89,3.72,5.28,5.22][id]-1.66*z)
  alto0=[5.2,3.6,2.93,8.02,6.88,2.11,3.62][id]-(6.24 if id==3 else 1.27)*f+2.64*z
 if not pre and a.intensidad>=240:
  var zoom0=smoothstep(.82,1.18,t)
  var eje0=smoothstep(1.43,1.94,t)
  dist=[26.,31.,26.8,36.,25.,29.,28.7][id]+4.*av
  cen=foco_nova+Vector3.UP*([8.61,11.14-4.22*f,9.4,9.,7.01,10.6,11.1][id]-2.74*z)
  alto0=[14.,11.,5.,21.,11.6,6.6,9.7][id]+5.2*z
  if id==3:
   cen.y+=26.*(1.-eje0)
   dist=lerpf(73.,34.,eje0)
   alto0=lerpf(31.,68.,zoom0)*(1.-eje0)+16.*eje0
 if not pre and a.intensidad>=240:
  var etapa=smoothstep(h-.9,h+.82,t)
  var orbita=smoothstep(h+.47,h+3.81,t)
  var lejos=[54.,61.,53.,87.,60.,78.,56.][id]
  var altura=[26.,21.,53.,34.,39.,18.,24.][id]
  var foco=[7.,11.,9.,22.,11.,17.,13.][id]
  dist=lerpf(dist,lejos+8.*orbita,etapa)
  alto0=lerpf(alto0,altura+7.*orbita,etapa)
  cen.y=lerpf(cen.y,foco_nova.y+foco,etapa)
  giro=lerpf(giro,[-.56,.26,-1.3,.37,-.42,-1.61,.74][id]+(.76 if id!=5 else .27)*orbita,smoothstep(h-.5,h+.89,t))
 var toma=0 if pre else 1
 if margen_nova[toma]==null:
  # Seleccionar el arco una vez por plano. Ponderar los extremos además del primer ángulo.
  var mejor=-1.
  var barrido=.24 if pre else [1.92,-1.55,1.22,-.397,1.39,-.79,-1.95][id]
  for g in [0.,.51,-.51,1.047,-1.047,1.57,-1.57,2.09,-2.09,2.61,-2.61,PI]:
   var nota=1.
   for h0 in [0.,.27,.54,.78,1.]:
    var a0=giro+g+h0*barrido
    var u0=eje_nova*dist*cos(a0)-lat*dist*sin(a0)+Vector3.UP*alto0
    nota=minf(nota,despejar_nova(cen,u0))
   nota-=.028*absf(g)
   if nota>mejor:
    margen_nova[toma]=g;mejor=nota
   if mejor>=.98:break
 giro+=margen_nova[toma]
 var offset=eje_nova*dist*cos(giro)-lat*dist*sin(giro)+Vector3.UP*alto0
 var inicio=cen+offset*despejar_nova(cen,offset)
 var meta=cen+offset
 if inicio.distance_to(cen)<(1.77 if pre else 4.15):return
 ojo.position=inicio;ojo.look_at(cen)
 ojo.fov=(45. if pre else 49.)+minf(16.,(meta-inicio).length()*3.7)
 actores[id].n.visible=true
func actor(id):
 var precalculado="res://movil/"+Motor.N[id]+".scn"
 var ruta="res://modelos/"+Motor.N[id]+".glb"
 var body
 if ui.movil or not FileAccess.file_exists(ruta):
  body=load(precalculado).instantiate()
 else:
  var doc=GLTFDocument.new();var estado=GLTFState.new()
  var ok=doc.append_from_buffer(FileAccess.get_file_as_bytes(ruta),"",estado)
  assert(ok==OK)
  body=doc.generate_scene(estado,24)
 body.scale=Vector3.ONE*Motor.Arsenal.ESCALA[id]
 pista.add_child(body)
 var sk=body.find_children("*","Skeleton3D",true,false)[0]
 var pl=body.find_children("*","AnimationPlayer",true,false)[0]
 var br=Brisa.new();sk.add_child(br);br.preparar(sk)
 pl.callback_mode_process=AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
 var pieza=null
 var cuerpo=null
 for mesh in body.find_children("*","MeshInstance3D",true,false):
  if mesh.mesh.has_meta("rival"):cuerpo=mesh
  if "42  " in mesh.name or "49  " in mesh.name:
   for w in 15:
    if not mesh.name.ends_with("  "+Motor.NOM[w]):continue
    piezas[w]={original=mesh.mesh,vinculo=mesh.skin,sk=sk}
    if w==id:pieza=mesh
    else:mesh.visible=false
    break
 assert(pieza!=null and pieza.skin!=null)
 var apoyo=preload("res://Apoyo.gd").new();apoyo.preparar(sk)
 return {cuerpo=cuerpo,completo=cuerpo.mesh if cuerpo else null,apoyo=apoyo,luces=[],pulso=0.,postura=guardar_postura(pl,sk),n=body,pl=pl,sk=sk,br=br,clip=-1,id=id,prev=Vector2.ZERO,pieza=pieza,original=pieza.mesh,vinculo=pieza.skin,equipo=id}
func equipar(destino,modelo):
 var propio=actores[destino]
 if not propio.has("sk"):return
 propio.pieza.visible=modelo>=0
 if modelo<0:propio.equipo=-1;return
 var origen=piezas[modelo]
 if propio.equipo==modelo:acabado(propio);return
 var enlace=origen.vinculo
 var nuevo=Skin.new()
 for i in enlace.get_bind_count():
  var n=enlace.get_bind_name(i)
  if n=="" and enlace.get_bind_bone(i)>=0:
   n=origen.sk.get_bone_name(enlace.get_bind_bone(i))
  var j=propio.sk.find_bone(n)
  # Cada arma mantiene el origen del modelo que la fabricó. Los huesos ajenos al arma no reciben peso.
  nuevo.add_bind(maxi(0,j),enlace.get_bind_pose(i))
 propio.pieza.mesh=origen.original
 propio.pieza.skin=nuevo
 propio.equipo=modelo;acabado(propio)
var director=preload("res://CamaraCerco.gd").new()
var rodando=false
func inicializar_cam():
 director.lado=0.;director.conservar=0
 interior=0.
 var a=c.jugadores[piloto];ang=atan2(a.dir.x,a.dir.y)
 distancia_segura=0.;alto=.045;distancia=1.;siguiente=c.reloj+4.
const Fin=preload("res://Desenlace.gd")
var fiesta=preload("res://Fiesta.gd").new()
# La simulación conserva todos los participantes. Una copia del esqueleto solo
# se necesita si el rival entra en el radio visible o sube al podio.
func reserva(i):
 if not ui.movil:return copia(i)
 var nodo=Node3D.new()
 pista.add_child(nodo);nodo.hide()
 return {id=i,n=nodo,pulso=0.}
func copia(i):
 var ref=actores[i%7]
 var raiz=ref.n.duplicate(0);pista.add_child(raiz)
 var sk=raiz.get_node(ref.n.get_path_to(ref.sk));var pl=raiz.get_node(ref.n.get_path_to(ref.pl))
 var pieza=raiz.get_node(ref.n.get_path_to(ref.pieza))
 for hijo in sk.get_children():
  if hijo is SkeletonModifier3D:hijo.free()
 var br=Brisa.new();sk.add_child(br);br.preparar(sk)
 var apoyo=preload("res://Apoyo.gd").new();apoyo.preparar(sk)
 pl.callback_mode_process=AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
 var cuerpo=raiz.get_node(ref.n.get_path_to(ref.cuerpo)) if ref.cuerpo else null
 return {cuerpo=cuerpo,completo=ref.completo,n=raiz,sk=sk,br=br,pl=pl,pieza=pieza,apoyo=apoyo,luces=[],pulso=0.,postura=ref.postura.duplicate(false),clip=-1,id=i,prev=Vector3.ZERO,equipo=-1,original=ref.original,vinculo=ref.vinculo}
var ronda_id=0
func iniciar(k,portada=false,ensayo=false,urbano=false,fija=-1,n=7,m=1):
 rendimiento.nueva_ronda();ui.informe.clear();ui.p95_ms=-1
 ronda_id=maxi(ronda_id+1,Time.get_ticks_usec())
 guardiana.reiniciar()
 fiesta.activa=false
 while actores.size()>n:actores.pop_back().n.queue_free()
 while actores.size()<n:actores.append(reserva(actores.size()))
 fiesta.colas.clear()
 anclado=false;dedo_poder=-999
 toma_nova=false;optica.visible=false
 sprint=false;ads=false;zoom=0.;retroceso=0.;auxiliar=0.;en_mira=-1
 c.empezar(k,randi_range(0,14) if fija<0 else fija,ensayo,urbano,n,m);es=k<0;piloto=jugador if k<0 else k
 ui.armeria=false;ui.inicio=portada;ui.mapa=false;ui.bolsa=false;ui.ajuste=false;ui.editar=false
 volver=false;acum=0.;cursor=0;orden="";stick=Vector2.ZERO;manos.clear()
 pos_anterior=[]
 for f in restos.values():f.queue_free()
 for f in recargas.values():
  if is_instance_valid(f):f.stop();f.queue_free()
 recargas.clear()
 restos.clear()
 for f in nivel.objetos.values():f.show()
 for h in c.jugadores:
  equipar(h.id,h.arma)
  pos_anterior.append(Vector3(h.p.x,c.altura(h),h.p.y))
  var b=actores[h.id]
  if not b.has("sk"):continue
  b.prev=h.p;b.clip=-1;b.pl.stop();b.br.anterior=Vector3.ZERO
  b.br.retraso=Vector3.ZERO;b.br.impulso=Vector3.ZERO
  b.apoyo.reset()
 inicializar_cam();inicial=true;reloj_hud=1.;mostrar(DT)
func activar(q):
 if es or ui.inicio or c.fin>=0.:return
 if q in ["gesto","giro","curar","venda","especial","arma"]:ads=false;sprint=false
 if q in ["agachar","tumbar"]:sprint=false
 orden=q;buffer=.19
func vuelta():
 for i in range(1,c.jugadores.size()+1):
  if c.jugadores[(piloto+i)%c.jugadores.size()].vivo:
   piloto=(piloto+i)%c.jugadores.size();inicializar_cam();return
signal regreso_puerto
func alternar_medidor():
 ui.medidor=not ui.medidor;ui.p95_ms=-1
 rendimiento.nueva_ronda();ui.informe.clear()
func opcion(q):
 if q=="inicio" and regreso_puerto.has_connections():
  if not pruebas_ui:ui.guardar()
  regreso_puerto.emit();return
 arrastre.limpiar()
 if q in ["slot0","slot1","libre0"]:
  if not es and not ui.inicio:
   ui.bolsa=false;ads=false;sprint=false;orden="";buffer=0.
   c.cambiar(c.jugadores[piloto],["slot0","slot1"].find(q))
 elif q.begins_with("elegir") and c.practica and ui.armeria:
  var w=int(q.substr(6))
  if c.elegir_practica(c.jugadores[piloto],w):
   equipar(piloto,w);ui.armeria=false;sonido("cambio");ads=false;orden=""
 elif q.begins_with("ed") and ui.editar:ui.editar_opcion(q)
 elif q.begins_with("tab"):ui.tab=int(q.right(1))
 elif q.begins_with("cal"):ui.calidad=int(q.right(1));imagen()
 elif q.begins_with("fps"):ui.limite=[30,45,60][int(q.right(1))];imagen()
 elif q.begins_with("skin"):
  ui.piel=int(q.right(1))
  for b in actores:acabado(b)
 elif q.begins_with("id"):
  jugador=int(q.right(1));piloto=jugador;inicializar_cam()
 elif q.begins_with("mas") or q.begins_with("menos"):
  var inc=.05 if q.begins_with("mas") else -.05
  match q.right(1):
   "0":ui.cambiar_escala(inc)
   "3":ui.precision=clampf(ui.precision+inc,.2,1.4)
   "1":ui.opacidad=clampf(ui.opacidad+inc,.42,1.)
   "2":ui.cam=clampf(ui.cam+inc*2.,.3,2.5)
 else:
  match q:
   "practica":iniciar(jugador,false,true)
   "medidor":alternar_medidor()
   "informe":
    if ui.ajuste and ui.medidor:ui.informe=rendimiento.resumen()
   "regresar_fps":ui.informe.clear()
   "botin_auto":ui.botin_auto=not ui.botin_auto
   "venda":ui.bolsa=false;activar("venda")
   "campo":activar("campo")
   "reto":c.reto(c.jugadores[piloto])
   "ventana":ensayar_ventana()
   "diana":
    var a=c.jugadores[piloto]
    if c.entrenar(a) and c.blanco_practica>=0:
     var objetivo=c.jugadores[c.blanco_practica]
     var dis=a.p.distance_to(objetivo.p)
     ang=atan2(a.dir.x,a.dir.y)+asin(HOMBRO/dis);alto=atan2(c.altura(a)+EJE-c.altura(objetivo)-.91,dis)
     ads=false;sprint=false
   "siguiente_id":jugador=(jugador+1)%7;iniciar(jugador,false,true)
   "ver_poder":mostrar_poder()
   "giro":activar("giro")
   "restaurar":iniciar(jugador,false,true)
   "cambiar","armeria":
    if c.practica:
     if ui.armeria or c.jugadores[piloto].acto=="":ui.armeria=not ui.armeria
     else:c.cartel(c.jugadores[piloto],"Espera a terminar la acción")
   "observar":ui.observar=not ui.observar
   "liga0","liga1","liga2":
    var i=int(q.right(1))
    iniciar(-1 if ui.observar else jugador,false,false,false,-1,[50,60,60][i],[1,2,4][i])
   "ayudar":sprint=false;activar("abrir")
   "jugar":iniciar(jugador)
   "demo":iniciar(-1)
   "cerco":iniciar(jugador,false,false,true)
   "tribuna":iniciar(-1,false,false,true)
   "repetir":
    if c.fin>=0.:iniciar(c.manual,false,false,c.cerco,c.semilla,c.liga.total,c.liga.tam)
   "fijar":anclado=not anclado
   "ajuste":ui.ajuste=true
   "cerrar":ui.informe.clear();ui.ajuste=false
   "mover","importar":
    volver=ui.inicio;ui.inicio=false;ui.ajuste=false;ui.entrar_editor()
    if q=="importar" and not ui.importar_hud():ui.aviso_ed="Archivo no válido"
   "listo","cancelar":ui.salir_editor(q=="listo");ui.ajuste=true;ui.inicio=volver
   "audio":ui.sonido=not ui.sonido
   "reset":
    rendimiento.nueva_ronda();ui.informe.clear();ui.resetear();imagen()
    for b in actores:acabado(b)
   "inicio":iniciar(-1,true)
   "mapa":ui.mapa=not ui.mapa
   "bolsa":ui.bolsa=not ui.bolsa
   "cura":ui.bolsa=false;activar("curar")
   "borrar":c.jugadores[piloto].marca=c.NADA
   "volar":activar("volar")
   "siguiente":vuelta()
 if not pruebas_ui and q not in ["informe","regresar_fps","nada"] and (q in ["cerrar","listo","inicio","audio","reset"] or ui.ajuste):ui.guardar()
 if modal():
  rendimiento.interrumpir()
  fin_pulso(dedo_poder,true);manos.clear();stick=Vector2.ZERO
 rotular()
func modal():return ui.armeria or ui.ajuste or ui.inicio or ui.bolsa or ui.mapa or ui.editar
func rueda():
 if es or modal() or dedo_poder!=-999 or c.fin>=0 or not c.jugadores[piloto].vivo or c.jugadores[piloto].caido:return
 sprint=false;ads=false;stick=Vector2.ZERO;manos.clear();orden="";fiesta.abrir();rotular()
func tecla(key):
 if key==KEY_ESCAPE and ui.inicio and not ui.ajuste and regreso_puerto.has_connections():opcion("inicio");return
 if fiesta.activa:
  if key in [KEY_ESCAPE,KEY_J]:fiesta.activa=false
  if key>=KEY_1 and key<=KEY_8:fiesta.elegir(self,key-KEY_1)
  rotular();return
 if key==KEY_J:rueda();return
 if dedo_poder!=-999 and key!=KEY_ESCAPE:return
 if toma_nova:
  toma_nova=false;mostrar(.001);return
 if key==KEY_V and c.practica and not modal():opcion("ver_poder");return
 if key==KEY_ESCAPE:
  if ui.armeria:opcion("armeria")
  elif ui.editar:opcion("cancelar")
  elif ui.mapa:opcion("mapa")
  elif ui.bolsa:opcion("bolsa")
  elif not ui.informe.is_empty():opcion("regresar_fps")
  else:opcion("cerrar" if ui.ajuste else "ajuste")
  return
 if ui.inicio and not ui.ajuste:
  if key==KEY_P:opcion("practica")
  if key==KEY_ENTER:opcion("jugar")
  if key==KEY_V:opcion("demo")
  if key==KEY_U:opcion("cerco")
  if key==KEY_I:opcion("tribuna")
  if key>=KEY_1 and key<=KEY_7:opcion("id"+str(key-KEY_1))
  return
 if key==KEY_M and (ui.mapa or not modal()):opcion("mapa");return
 if key==KEY_B and (ui.bolsa or not modal()):opcion("bolsa");return
 if modal():return
 if key==KEY_ENTER and c.fin>=0.:opcion("inicio");return
 if key==KEY_TAB and es:vuelta();return
 if key in [KEY_1,KEY_2,KEY_3]:opcion(["slot0","slot1","libre0"][key-KEY_1]);return
 if key==KEY_L and c.practica:opcion("armeria");return
 if key==KEY_N and c.practica:opcion("diana");return
 if key==KEY_Y:activar("campo");return
 if key==KEY_T:carrera();return
 if key==KEY_V:apuntar();return
 if key==KEY_TAB and c.practica:opcion("siguiente_id");return
 var q={KEY_CTRL:"agachar",KEY_P:"tumbar",KEY_Z:"venda",KEY_J:"gesto",KEY_K:"giro",KEY_F:"disparo",KEY_Q:"especial",KEY_C:"esquiva",KEY_R:"recargar",KEY_X:"arma",KEY_SPACE:"salto",KEY_H:"curar",KEY_E:"abrir",KEY_G:"volar"}
 if q.has(key):activar(q[key])
func tocar(id,p,apretar):
 if fiesta.activa:
  if apretar:fiesta.elegir(self,fiesta.opcion(p));rotular()
  return
 if apretar and c.fin<0 and not ui.inicio and not modal() and not es:
  var estado=c.jugadores[piloto]
  if not estado.vivo:return
  if estado.caido:
   var accion=ui.tocar(p)
   if accion is int and accion==0:manos[id]=0;arrastrar(id,p,Vector2.ZERO)
   return
 if not apretar and id==dedo_poder:
  fin_pulso(id);manos.erase(id);return
 if dedo_poder!=-999:return
 if toma_nova and apretar:
  toma_nova=false;mostrar(.001);return
 if ui.bolsa:
  var a=c.jugadores[piloto]
  if apretar:
   if arrastre.pulsar(a,id,p):rotular();return
  elif arrastre.dedo==id:
   arrastre.mover(id,p)
   var k=arrastre.objeto
   var tiro=arrastre.arrastra and not arrastre.PANEL.has_point(p)
   var toque=not arrastre.arrastra and arrastre.ZONAS[k].has_point(p)
   arrastre.limpiar()
   if tiro:
    arrastre.nota=arrastre.soltar(c,a,k)
    if arrastre.nota.begins_with("En el suelo"):
     ads=false;orden="";buffer=0.;sonido("cambio")
     equipar(piloto,a.arma);actores[piloto].pieza.visible=a.arma>=0
     fx.crear_br(c,piloto);pintar(trazos.mesh,fx)
   elif toque and k.begins_with("arma"):opcion("slot"+k.right(1));return
   rotular();return
  else:return
 if ui.editar:
  if apretar:
   var tecla0=ui.iniciar_edicion(id,p)
   if tecla0!="":opcion(tecla0);return
  else:ui.terminar_edicion(id)
  rotular();return
 if not apretar:
  if manos.get(id,-2)==0:stick=Vector2.ZERO
  manos.erase(id);return
 if ui.mapa and not es and not c.cerco and Rect2(326,44,628,628).has_point(p):
  var a=c.jugadores[piloto];var dest=(p-Vector2(640,358))*4000./628.
  for k in 18:
   var fin=dest+Vector2.RIGHT.rotated(k*2.4)*k*.96
   if not c.bloqueado(fin,.52) and c.suelo(fin)>.12 and fin.abs().x<1995 and fin.abs().y<1995:
    a.marca=fin;rotular();return
  return
 var b:Variant=ui.tocar(p)
 if b is String:opcion(b);return
 if b==8:opcion("ajuste");return
 if b==10:carrera();return
 if b==11:opcion("bolsa");return
 if b==12:apuntar();return
 if b==13:rueda();return
 if b==14 or b==15:activar("agachar" if b==14 else "tumbar");return
 if id==-3 and b==-1 and not es:b=1
 if b==9 and c.cerca(c.jugadores[piloto])==null:b=-1
 manos[id]=b
 if b==2:empezar_pulso(id)
 elif b>0:activar(comandos[b])
 if b==0:arrastrar(id,p,Vector2.ZERO)
func girar(d):
 if toma_nova:toma_nova=false
 d*=ui.precision if ads else 1.
 ang-=d.x*.005*ui.cam;alto=clampf(alto+d.y*.004*ui.cam,-.50,1.04)
 siguiente=c.reloj+5.
func arrastrar(id,p,d):
 if ui.bolsa:arrastre.mover(id,p);rotular();return
 if ui.editar:
  if id==ui.dedo:ui.deslizar(id,p);rotular()
  return
 if not manos.has(id):return
 var n=manos[id]
 if n==0:
  var centro=ui.puesto(0)
  stick=((p-Vector2(centro[0],centro[1]))/ui.radio_de(0)).limit_length()
 elif n in [-1,1,2]:girar(d)
func _input(e):
 if not inicial:return
 e=ui.make_input_local(e)
 if e is InputEventKey and not e.echo:
  if e.keycode==KEY_Q:
   if e.pressed:empezar_pulso(-4)
   else:fin_pulso(-4)
  elif e.pressed:tecla(e.keycode)
 if e is InputEventScreenTouch:
  if e.canceled and e.index==dedo_poder:fin_pulso(e.index,true);manos.erase(e.index);return
  if e.canceled and ui.bolsa:arrastre.limpiar();rotular();return
  if e.canceled:
   if manos.get(e.index,-2)==0:stick=Vector2.ZERO
   manos.erase(e.index)
   if ui.editar and ui.dedo==e.index:ui.terminar_edicion(e.index)
   return
  tocar(e.index,e.position,e.pressed)
 if e is InputEventScreenDrag:arrastrar(e.index,e.position,e.relative)
 if e is InputEventMouseButton and e.device!=-1:
  if e.button_index==MOUSE_BUTTON_LEFT:tocar(-3,e.position,e.pressed)
  if e.button_index==MOUSE_BUTTON_WHEEL_DOWN:distancia=minf(1.8,distancia+.1)
  if e.button_index==MOUSE_BUTTON_WHEEL_UP:distancia=maxf(.69,distancia-.1)
 if e is InputEventMouseMotion and e.device!=-1:
  arrastrar(-3,e.position,e.relative)
  if e.button_mask&MOUSE_BUTTON_MASK_RIGHT and not modal():girar(e.relative)
func leer():
 var f=Vector2(sin(ang),cos(ang));var r=Vector2(-f.y,f.x)
 var d=stick+Vector2(int(Input.is_key_pressed(KEY_D))-int(Input.is_key_pressed(KEY_A)),int(Input.is_key_pressed(KEY_S))-int(Input.is_key_pressed(KEY_W)))
 var m=(r*d.x-f*d.y).limit_length()
 if toma_nova and m.length()>.12:toma_nova=false
 if d.y>.43:sprint=false
 if sprint and m.length()<.12:m=f
 var q=orden
 if dedo_poder!=-999:
  q="canalizar";orden="";buffer=0.
 if not toma_nova and q=="" and (Input.is_key_pressed(KEY_F) or manos.values().has(1)):q="disparo"
 buffer-=DT
 if q in ["agachar","tumbar"] or buffer<=0. or c.jugadores[jugador].acto=="":orden=""
 if q in ["curar","venda","abrir","gesto","disparo","giro"]:sprint=false
 return [m,f,q,sprint or Input.is_key_pressed(KEY_SHIFT) or stick.length()>.93,ads,ojo.global_position,-ojo.global_basis.z]
func sonido(nombre,db=-8.):
 if not ui.sonido or not sonidos.has(nombre) or DisplayServer.get_name()=="headless":return null
 var src=AudioStreamPlayer.new();src.stream=sonidos[nombre];src.volume_db=db
 add_child(src);src.finished.connect(src.queue_free);src.play();return src
func sucesos():
 while cursor<c.eventos.size():
  var e=c.eventos[cursor];cursor+=1
  var id=e[1];var tipo=e[2];var h=c.jugadores[id]
  if tipo=="bala":actores[id].pulso=1.
  if tipo=="bala" and id==piloto:retroceso=Motor.CAT.RET[h.arma]*.65
  if tipo=="equipada":equipar(id,h.arma)
  if tipo=="interrumpir" and is_instance_valid(recargas.get(id)):
   recargas[id].stop();recargas[id].queue_free();recargas.erase(id)
  if tipo=="suelo" and e[3]==0:equipar(id,h.arma)
  if tipo=="botin":
   equipar(id,h.arma)
   for n in c.saqueados:
    if nivel.objetos.has(n):nivel.objetos[n].hide()
    if restos.has(n):restos[n].hide()
  if tipo in ["baja","zona"]:
   for obj in c.drops:
    if not restos.has(obj[1]):
     var caja=MeshInstance3D.new();var box=BoxMesh.new();var oro=StandardMaterial3D.new()
     oro.albedo_color=Color("ffd66b");oro.emission_enabled=true;oro.emission=Color("d6851e")
     box.material=oro;box.size=Vector3(.54,.38,.43);caja.mesh=box;pista.add_child(caja)
     caja.position=Vector3(obj[0].x,c.suelo(obj[0])+.35,obj[0].y)
     restos[obj[1]]=caja
  var d=c.jugadores[piloto].p.distance_to(h.p)
  if d>38 and tipo!="victoria":continue
  var name_s={"suelo":"tesoro","bala":"pulso","baja":"pesado","botin":"tesoro","salud":"tesoro","especial":"p"+str(id%7),"cargador":"metal","arma":"aire","victoria":"cierre","impacto_filo":"golpe","impacto_balas":"golpe","esquiva":"aire","aterrizar":"pesado","viaje":"vuelta"}.get(tipo,"")
  if tipo in ["recargar","bala"]:name_s=sonido_arma(tipo,h.arma)
  if tipo in ["cambio","libre"]:name_s=tipo
  if tipo=="impacto_libre":name_s="contacto"
  if tipo=="impulso":name_s="aire"
  if tipo in ["campo","bloqueo","rotura"]:name_s="metal"
  if tipo=="pisada":name_s="pesado"
  if tipo=="contrarrestar":name_s="metal"
  if tipo=="preparar":name_s="aire"
  if tipo=="victoria" and id!=c.campeon:continue
  if tipo=="rescate":name_s="tesoro"
  if tipo=="derribo":name_s="pesado"
  if tipo=="avistamiento_ave":name_s="vuelta"
  if tipo=="escarcha_ave":name_s="p2"
  if tipo=="retirada_ave":name_s="aire"
  if tipo=="herida_ave":name_s="metal"
  if tipo=="cargador":continue
  var src=sonido(name_s,-5.-minf(25.,d*.75))
  if tipo=="especial" and src!=null and h.cast and h.intensidad>=18:src.seek(.75)
  if tipo=="recargar":recargas[id]=src
func ensayar_ventana():
 if not c.practica or es or modal() or dedo_poder!=-999:return
 var a=c.jugadores[piloto]
 if a.acto!="" or a.flight:return
 if c.blanco_practica>=0:c.entrenar(a)
 for v in c.ventanas.lista:
  if v.casa!=a.nombre or v.lado or v.escalera:continue
  var p=v.p+v.n*1.94
  if c.bloqueado(p,.38) or c.ventanas.buscar(c,p,-v.n)==null:continue
  a.p=p;a.dir=-v.n;a.postura=0;a.enCasa=false;a.imp=Vector2.ZERO;a.vel=0.
  sprint=false;ads=false;orden="";stick=Vector2.ZERO;manos.clear()
  a.marca=c.NADA
  pos_anterior[a.id]=Vector3(p.x,c.altura(a),p.y)
  actores[a.id].n.rotation.y=atan2(a.dir.x,a.dir.y)
  inicializar_cam();distancia_segura=0.;alto=.11;ang=atan2(a.dir.x,a.dir.y)
  mostrar(.04)
  return
 c.cartel(a,"Busca una ventana despejada")
func rotular():
 if ui.inicio and regreso_puerto.has_connections() and not ui.ajuste:
  ui.componer(c.tablero(piloto),piloto,false);ui.btn(36,36,206,52,"Volver al puerto","inicio",ui.oro);ui.queue_redraw();return
 var a=c.jugadores[piloto]
 if not modal() and (c.fin>=0. or not a.vivo or a.caido):
  ui.concentrando=false;Fin.pantalla(self,a);return
 if fiesta.activa:fiesta.pintar(ui,a);ui.queue_redraw();return
 ui.concentrando=dedo_poder!=-999 and not es and not modal() and a.vivo and c.fin<0.
 if ui.concentrando:
  ui.componer(c.tablero(piloto),piloto,false)
  ui.queue_redraw()
  return
 if toma_nova:
  ui.cmd.clear();ui.partes.clear()
  ui.placa(32,594,349,89,"07152cc7")
  ui.rect(32,610,4,57,fx.BORDE[piloto%7])
  ui.txt(56,623,Motor.N[piloto%7].to_upper(),16,fx.LUZ[piloto%7],0.)
  ui.txt(55,660,Motor.PODER[piloto%7],28,ui.blanco,0.)
  ui.placa(971,633,272,46,"07152ccc")
  ui.txt(1107,663,"Toca para salir",18,ui.blanco)
  ui.queue_redraw();return
 var texto=""
 var salto_libre=false
 if not es:
  if a.acto=="" and not a.flight:
   var dir=Vector2(sin(ang),cos(ang))
   salto_libre=c.ventanas.buscar(c,a.p,dir)!=null
  if salto_libre:texto="SALTAR VENTANA"
  elif a.flight:texto="PLANEANDO"
  elif c.cerca(a)!=null:
   var obj=c.cerca(a)
   var es_arma=(obj.size()==7 and obj[4]==0) or obj[1].begins_with("X")
   var nombre=obj[6] if obj.size()==7 or obj[1].begins_with("X") or obj[1].begins_with("T") else "Recoger equipo"
   texto="E   /   "+nombre
   if es_arma and a.slots[1][0]>=0:
    if obj[3] in [a.slots[0][0],a.slots[1][0]]:texto="E   /   Balas de "+nombre
    elif a.sel<0:texto="Elige una ranura para "+nombre
    else:texto="E   /   Cambiar "+Motor.NOM[a.arma]+" por "+nombre
  elif a.arma<0 and a.p.distance_to(a.uso)<30:texto="COFRE    /    "+str(roundi(a.p.distance_to(a.uso)))+" m"
  elif a.enCasa:texto="SAL PARA PLANEAR"
 if ui.movil:texto=texto.trim_prefix("E   /   ")
 ui.correr=sprint or a.sprint;ui.mira=ads and not es;ui.retro=retroceso;ui.fps=Engine.get_frames_per_second()
 ui.componer(c.tablero(piloto),piloto,es,texto)
 if salto_libre and not modal() and c.fin<0.:
  var pos=ui.puesto(6);var radio=ui.radio_de(6)
  ui.cir(pos.x,pos.y,radio+4.,ui.agua,3.4)
  ui.cir(pos.x,pos.y,radio+9.+sin(c.reloj*6.)*3.,"6cf8fc55",2.)
 if ui.bolsa:arrastre.mostrar(ui,c,a)
 if ui.mapa and not es and not c.cerco:
  ui.txt(994,273,"Toca el destino",19,ui.agua,0.)
  ui.txt(994,304,"Planear hacia la marca" if ui.movil else "G    /    Planear",18,ui.blanco,0.)
  if a.marca!=c.NADA:
   var x=640+a.marca.x*628./4000.;var y=358+a.marca.y*628./4000.
   ui.cir(x,y,12,ui.oro,3);ui.cir(x,y,4,ui.oro)
   ui.btn(988,342,192,48,"Borrar destino","borrar",ui.oro)
 if not modal():
  if es:
   if c.manual>=0 and not c.jugadores[c.manual].vivo:
    ui.btn(22,334,188,50,"Volver a cubierta" if desde_cubierta else "Volver al puerto","inicio",ui.oro)
   ui.btn(22,226,154,43,"Siguiente","siguiente",ui.agua)
   ui.btn(22,278,154,43,"Automática" if anclado else "Fijar cámara","fijar",ui.oro)
   var estado="En ruta"
   if a.flight:estado="Descenso"
   elif a.cruce!=null:estado="Salto de ventana"
   elif a.acto=="curar":estado="Usando botiquín"
   elif a.acto=="recargar":estado="Recargando"
   elif a.acto=="abrir":estado="Recogiendo equipo"
   elif a.canal>0:estado=c.PODER[piloto%7]+"   "+str(floori(a.canal/24.))+"/10"
   elif a.acto=="especial":estado=c.PODER[piloto%7]
   elif a.ia.retiro!=null:estado="Buscando cobertura"
   elif a.objetivo>=0:estado="Combate con "+c.liga.nombre(c,a.objetivo)
   elif a.ia.memoria!=c.NADA:estado="Siguiendo la pista"
   elif a.enCasa:estado="Dentro de casa"
   ui.placa(836,646,299,46,"061429db");ui.txt(985,676,estado,18,ui.tonos[piloto%7])
  else:
   if c.practica:
    ui.btn(727,126,103,38,"Ver poder","ver_poder",ui.oro)
    ui.btn(192,170,145,36,"Contrarrestar","reto",ui.agua)
    ui.btn(343,170,108,36,"Ventana","ventana",ui.agua)
    if a.canal==0 and a.cd<=0. and not c.duelo and not salto_libre and a.acto=="" and not a.enCasa:
     ui.placa(457,170,272,36,"05142cdc")
     ui.txt(593,194,"Mantén el poder  ·  10 s" if ui.movil else "Mantén el poder o Q  ·  10 s",16,ui.blanco)
    for i in 5:ui.btn(192+i*107,126,102,38,["Animal","Armería","Giro 360","Reiniciar","Diana" if c.blanco_practica<0 else "Retirar"][i],["siguiente_id","cambiar","giro","restaurar","diana"][i],ui.oro if i==0 else ui.agua)
   if not a.flight and not a.enCasa and not c.cerco:
    ui.btn(22-ui.Pantalla.margen(ui),228,165,46,("Planear" if ui.movil else "Planear   G") if a.ala<=0 else "Alas   %.1f s"%a.ala,"volar",ui.oro)
   if a.arma<0 and a.p.distance_to(a.uso)<40 and not c.saqueados.has(a.nombre):
    var b=Vector3(a.uso.x,c.suelo(a.uso)+1.19,a.uso.y)
    var pt=ui.get_global_transform().affine_inverse()*ojo.unproject_position(b)
    if ojo.is_position_behind(b):pt=Vector2(1045 if pt.x<640 else 207,300)
    pt=pt.clamp(Vector2(194,138),Vector2(1045,494))
    ui.cir(pt.x,pt.y,10,ui.oro,3);ui.cir(pt.x,pt.y,3,ui.blanco)
   if stick.length()>.07:
    var mid=ui.puesto(0);ui.cir(mid[0]+stick.x*42,mid[1]+stick.y*42,19,"97fcffb8")
   if a.marca!=c.NADA and not c.cerco:
    var m=Vector2(98.5-ui.Pantalla.margen(ui),99.5)+a.marca*151./4000.
    ui.cir(m.x,m.y,6,ui.oro,2.5)
    var dist=a.p.distance_to(a.marca)
    var rumbo=Vector2(sin(ang),cos(ang))
    var angulo=wrapf((a.marca-a.p).angle()-rumbo.angle(),-PI,PI)
    var guia=640.+clampf(angulo*180.,-185.,185.)
    ui.placa(guia-48,126,96,29,"081829d5")
    ui.txt(guia,147,("‹ " if angulo<-.9 else "")+str(roundi(dist))+" m"+(" ›" if angulo>.9 else ""),16,ui.oro)
   var edad_impacto=c.reloj-a.get("t_impacto",-100.)
   if edad_impacto<.9:
    var fuente=a.origen_impacto-a.p
    var vector=Vector2.UP.rotated(fuente.angle()-Vector2(sin(ang),cos(ang)).angle())
    ui.direccion_danio(vector,edad_impacto)
   if en_mira>=0:
    ui.cir(640,360,3.25,"ff9464")
    ui.txt(640,413,str(roundi(a.p.distance_to(c.jugadores[en_mira].p)))+" m",15,ui.oro)
   for b in c.jugadores:
    if not b.vivo or b.id==piloto or b.flight or b.p.distance_to(a.p)>34 or not c.vera(a.p,b.p):continue
    var punto=Vector3(b.p.x,c.altura(b)+2.34,b.p.y)
    if ojo.is_position_behind(punto):continue
    var p=ui.get_global_transform().affine_inverse()*ojo.unproject_position(punto)
    if p.y<115 or p.x<154 or p.x>1120 or p.y>564:continue
    ui.txt(p.x,p.y,c.liga.nombre(c,b.id),17);ui.rect(p.x-38,p.y+6,76,6);ui.rect(p.x-38,p.y+6,b.hp*.76,6,"ff815e")
 if not modal() and not es and c.liga.tam>1:
  var y0=130
  for i in c.liga.miembros[a.grupo]:
   if i==piloto:continue
   var h=c.jugadores[i]
   ui.placa(200,y0,167,32,"04132cd5");ui.txt(210,y0+21,c.liga.nombre(c,i),15,ui.agua,0.)
   ui.txt(355,y0+21,("+" if h.caido else str(ceili(h.hp)) if h.vivo else "—"),16,ui.oro if h.caido else ui.blanco,1.)
   y0+=35
  if a.salvando>=0:
   ui.placa(490,431,300,57);ui.txt(640,461,"Reanimando   %.1f s"%(3.-a.auxilio),19,ui.agua)
   ui.rect(504,475,272*a.auxilio/3.,4,ui.agua)
  elif c.liga.cerca(c,a)!=null:ui.btn(533,435,214,57,"Reanimar" if ui.movil else "Reanimar   E","ayudar",ui.agua)
 if ui.mapa or not modal():marcas_botin(a)
 guardiana.hud(self,a)
 if not modal() and a.hielo>0.:ui.txt(640,221,"CONGELADO    %.1f s"%a.hielo,21,"b9fdff")
 ui.queue_redraw()
func simular():
 for a in c.jugadores:pos_anterior[a.id]=Vector3(a.p.x,c.altura(a),a.p.y)
 var anterior=c.jugadores[jugador].canal if jugador>=0 else 0
 c.paso([] if c.manual<0 else leer())
 if c.manual>=0 and not es and ui.botin_auto and not c.practica and c.tick%5==0:
  c.suministros.recoger_al_pasar(c,c.jugadores[c.manual])
 if not es and c.manual>=0:
  var num=c.jugadores[jugador].canal
  if not c.jugadores[jugador].vivo or c.jugadores[jugador].caido or c.fin>=0:
   fiesta.activa=false;ads=false;sprint=false
  if dedo_poder!=-999 and (not c.jugadores[jugador].vivo or c.jugadores[jugador].caido or c.jugadores[jugador].hielo>0 or c.fin>=0):fin_pulso(dedo_poder,true)
  if num>0 and num%24==0 and (num<240 or anterior<240):
   var tono=sonido("pulso",-20.)
   if tono!=null:tono.pitch_scale=.77+num*.0023
 sucesos()
 if Fin.despedida(self):
  piloto=c.manual;es=false;return
 if c.fin>=0:
  if piloto!=c.campeon:piloto=c.campeon;inicializar_cam()
  es=true
 elif not c.jugadores[piloto].vivo and c.reloj-c.jugadores[piloto].muerte>1.:
  es=true
  for i in c.liga.miembros[c.jugadores[piloto].grupo]:
   if c.jugadores[i].vivo:piloto=i;inicializar_cam();return
  var adversario=c.jugadores[piloto].autor
  if piloto==c.manual and adversario>=0 and c.jugadores[adversario].vivo:
   piloto=adversario;inicializar_cam();siguiente=c.reloj+7.
  else:vuelta()
 elif es and not anclado and c.reloj>siguiente:
  var actual=c.jugadores[piloto]
  if actual.canal>0 or actual.cruce!=null or actual.acto=="especial":siguiente=c.reloj+.7
  else:
   var mejor=-1;var valor=-1.
   for rival in c.jugadores:
    if not rival.vivo or rival.id==piloto:continue
    var q=6. if rival.cruce!=null else 5. if rival.canal>0 else 4. if rival.acto=="especial" else 3. if rival.objetivo>=0 else 1. if rival.enCasa else 0.
    q+=.1*fposmod(rival.id-piloto,7.)
    if q>valor:valor=q;mejor=rival.id
   if mejor>=0:piloto=mejor;inicializar_cam()
var reloj_hud=0.
func ajustar_actor(b,lejano):
 if not b.cuerpo:return
 var modelo=b.completo.get_meta("rival") if lejano else b.completo
 if b.cuerpo.mesh!=modelo:b.cuerpo.mesh=modelo
func mostrar(dt):
 var podio=Fin.celebrando(self)
 var origen=c.jugadores[piloto].p
 var contactos=[]
 var umbral_pose=32.-6.*rendimiento.nivel
 var ahorrar=ui.movil and ui.calidad==0 and not podio and c.fin<0. and not toma_nova
 turno_pose+=1;poses_actualizadas=0
 for h in c.jugadores:
  var b=actores[h.id]
  var distancia2=h.p.distance_squared_to(origen)
  var en_plano=h.id in c.liga.ganadores if podio else ((h.vivo or c.reloj-h.muerte<=2.39 or h.id==piloto) and distancia2<22500.)
  if not en_plano:
   if b.n.visible:b.n.hide()
   if b.has("sk") and b.br.active:b.br.active=false
   continue
  if not b.has("sk"):
   b.n.queue_free()
   b=copia(h.id);actores[h.id]=b
   equipar(h.id,h.arma)
  ajustar_actor(b,ahorrar and h.id!=piloto and distancia2>16.*16.)
  var reaparece=not b.n.visible
  if reaparece:b.n.show()
  if podio:
   if not b.br.active:b.br.active=true
   Fin.finalista(self,b,h);continue
  var vel=(h.p-Vector2(pos_anterior[h.id].x,pos_anterior[h.id].z))/DT
  b.prev=h.p
  var pos=Vector3(h.p.x,c.altura(h),h.p.y)
  b.n.position=pos_anterior[h.id].lerp(pos,clampf(acum/DT,0.,1.))
  if h.vivo and distancia2<484. and not h.flight:contactos.append(b.n.position)
  var giro=atan2(h.dir.x,h.dir.y)
  b.n.rotation.y=giro if b.clip<0 else lerp_angle(b.n.rotation.y,giro,1.-exp(-dt*24.))
  # Mantener desplazamiento y orientación cada cuadro. Repartir solo las poses
  # distantes, sin saltar un cambio de arma, animación o perspectiva.
  if ahorrar and not reaparece and distancia2>umbral_pose*umbral_pose and h.vivo and not h.caido and h.acto=="" and b.clip==h.clip and b.equipo==h.arma and h.clip in [0,1,2,8,9,16,25,61,62]:
   var salto=(3 if distancia2>75.*75. else 2)+rendimiento.nivel
   # La cámara conserva cada posición. Sólo se omite el esqueleto de marcha
   # que está por completo detrás del observador y no proyecta sombras.
   if ojo.is_position_behind(pos) and (pos-ojo.global_position).dot(ojo.global_basis.z)>4.:
    b.fuera_de_vista=true
    if b.br.active:b.br.active=false
    continue
   if b.get("fuera_de_vista",false):salto=1
   if (turno_pose+h.id)%salto!=0:
    if b.br.active:b.br.active=false
    continue
  b.fuera_de_vista=false
  poses_actualizadas+=1
  if not b.br.active:b.br.active=true
  b.br.alimentar(Vector3(vel.x,(pos.y-pos_anterior[h.id].y)/DT,vel.y).limit_length(11.).rotated(Vector3.UP,-b.n.rotation.y),1.25,dt)
  b.apoyo.restaurar(b.sk)
  if b.clip!=h.clip:
   b.pl.play(NOMBRES[h.clip],(.21 if h.clip in [8,9,61,62] or b.clip in [8,9,61,62] else (.037 if h.clip>=31 else .083)) if b.clip>=0 else 0.);b.clip=h.clip
  var fr=h.f
  if h.clip in [1,2,9,16,25,62]:fr=fposmod(h.pasos-h.avance_pie*(1.-clampf(acum/DT,0.,1.)),1.)
  elif h.acto!="" and h.dur>0.:fr=clampf((h.t-DT+acum)/h.dur,0.,1.)
  b.pl.seek(maxf(0.,b.pl.current_animation_length*fr-minf(dt,.021)),false)
  b.pl.advance(minf(dt,.021))
  b.apoyo.guardar(b.sk)
  superponer_arma(b,h,dt)
  if h.cruce!=null:
   # Inclinar el tronco y recoger las piernas sin perder el agarre del arma.
   var z=smoothstep(.06,.32,fr)*(1.-smoothstep(.64,.91,fr))
   for par in [["Lumbar",.27],["Cuello",-.16],["Rodilla.I",.27],["Rodilla.D",.15]]:
    var ib=b.sk.find_bone(par[0])
    if ib<0:continue
    var base=b.sk.get_bone_rest(ib).basis.get_rotation_quaternion()
    var q=base.inverse()*Quaternion(Vector3.RIGHT,z*par[1])*base
    b.sk.set_bone_pose_rotation(ib,(b.sk.get_bone_pose_rotation(ib)*q).normalized())
  if dinamica:
   var cerca_pie=h.id==piloto or (ui.calidad>0 and h.p.distance_squared_to(c.jugadores[piloto].p)<144.)
   b.apoyo.aplicar(c,b,h,Vector3(vel.x,0.,vel.y),dt,cerca_pie)
  fiesta.pose(c,h,b,c.reloj)
  if b.equipo!=h.arma:equipar(h.id,h.arma)
  b.pulso*=exp(-dt*12.)
  for luz in b.luces:luz.emission_energy_multiplier=.66+2.75*b.pulso+(.75*sin(h.f*PI) if h.acto=="recargar" else 0.)
  b.pieza.visible=h.vivo and not h.caido and h.arma>=0 and (h.clip in [1,7,8,9,16,17,18,24,25,30] or h.clip>=31)
  if h.clip not in [6,10,22,23]:
   for hueso in ["Equipo.I","Equipo.D"]:
    b.sk.set_bone_pose_scale(b.sk.find_bone(hueso),Vector3.ONE*.0003)
 var a=c.jugadores[piloto];var body=actores[piloto].n
 sombras.colocar(c,contactos)
 pradera.actualizar(c,a,false,rendimiento.nivel if ahorrar else 0)
 if c.fin>=0. or ui.inicio:
  ang=body.rotation.y+PI+.38*sin(c.reloj*1.5);alto=.13
 elif es:ang=lerp_angle(ang,body.rotation.y,1.-exp(-dt*4.3))
 var cerca=ads and not es and not a.flight and a.arma>=0 and not ui.inicio
 zoom=lerpf(zoom,1. if cerca else 0.,1.-exp(-dt*13.))
 retroceso*=exp(-dt*12.)
 # No secuestrar la mira durante la invocación. El ángulo se abre y vuelve por sí solo.
 var edad=c.reloj-a.ult
 var apertura=smoothstep(.22,.78,edad)*(1.-smoothstep(2.27,2.98,edad)) if a.ult>=0. and not cerca and ui.calidad>0 else 0.
 var golpe2=.75+2.25*fx.GOLPE[a.id%7]
 var pulso=exp(-pow((edad-.817)/.105,2))+exp(-pow((edad-golpe2-.052)/.135,2))
 ojo.fov=lerpf(54.,40.,zoom)+apertura*((13.4 if a.id<3 else 7.)+pulso*3.6)
 var lado=Vector3(-cos(ang),0,sin(ang))
 bajar=lerpf(bajar,[0.,.22,.61][a.postura],1.-exp(-dt*13.))
 var cruce=a.cruce!=null
 interior=lerpf(interior,1. if a.enCasa else 0.,1.-exp(-dt*10.))
 ojo.fov+=interior*4.5*(1.-zoom)
 var zona=body.position+Vector3.UP*(-.73*a.air+EJE-bajar+retroceso*.038)
 zona.y+=.225*interior*(1.-zoom)
 if cruce:zona.y=lerpf(zona.y,a.cruce.v.z+1.71,smoothstep(.0,.26,a.f)*(1.-smoothstep(.73,1.,a.f)))
 var lateral=lado*HOMBRO if not a.flight and not ui.inicio else Vector3.ZERO
 lateral*=1.-.61*interior*(1.-zoom)
 # Cerca de un hueco se centra el hombro antes de que choque con el marco.
 if not a.flight:
  for v in c.ventanas.proximas(a.p):
   var delta=a.p-v.p
   if delta.length_squared()>9.:continue
   var lado_v=absf(delta.cross(v.n))
   var centrar=1.-smoothstep(1.55,2.85,delta.length())
   lateral*=1.-centrar*(1.-smoothstep(.18,v.semi,lado_v))
 if cruce:lateral*=1.-smoothstep(.0,.23,a.f)*(1.-smoothstep(.76,1.,a.f))
 for i in range(1,5):
  var paso=zona+lateral*.25
  if not c.libre_camara(paso):break
  zona=paso
 var offset=Vector3(sin(ang)*cos(alto),-sin(alto),cos(ang)*cos(alto))
 var brazo=distancia*lerpf(3.04 if a.enCasa else (6.63 if a.flight else 3.7),2.61,zoom)
 if ui.inicio:brazo=10.
 if not c.libre_camara(zona):
  var eje=body.position+Vector3.UP*(EJE-bajar)
  if c.libre_camara(eje):zona=eje
 brazo=c.brazo_camara(zona,-offset,brazo)
 if es and not rodando and not a.flight and not ui.inicio and not cruce:
  var ajuste=director.encuadrar(c,zona,offset,brazo,3.25 if a.enCasa else 3.83)
  offset=ajuste[0];brazo=c.brazo_camara(zona,-offset,ajuste[1])
 # La cámara se detiene antes del muro y vuelve de forma amortiguada al salir.
 if distancia_segura<=0. or brazo<distancia_segura or ui.inicio:distancia_segura=brazo
 else:distancia_segura=lerpf(distancia_segura,brazo,1.-exp(-dt*10.))
 brazo=distancia_segura
 if brazo<.94:
  body.visible=false
  var alto_seguro=zona+Vector3.UP*.34*(1.-smoothstep(.21,.94,brazo))
  if c.libre_camara(alto_seguro):
   zona=alto_seguro
   brazo=c.brazo_camara(zona,-offset,brazo)
 ojo.position=zona-offset*brazo
 ojo.look_at(zona)
 if toma_nova:camara_nova(a)
 if not ui.inicio:Fin.camara(self,a)
 if not toma_nova and not podio and not c.libre_camara(ojo.position,.16):
  # Postura, aterrizaje y cámara de eliminación también respetan el volumen.
  var ancla=body.position+Vector3.UP*(EJE-bajar)
  for subir in [0.,.24,.48,.72]:
   var origen_libre=ancla+Vector3.UP*subir
   if not c.libre_camara(origen_libre):continue
   var eje_corto=-ojo.global_basis.z
   var retro=c.brazo_camara(origen_libre,-eje_corto,1.5)
   ojo.position=origen_libre-eje_corto*retro if retro>.04 else origen_libre
   body.visible=retro>.94
   break
 nivel.detalle_movil.actualizar(ojo.global_position,ui.calidad,rendimiento.nivel)
 en_mira=-1
 if not es and not toma_nova and a.arma>=0 and not ui.inicio:
  var destino=c.puntero(a,ojo.global_position,-ojo.global_basis.z,ads)
  if destino.id>=0 and c.en_linea(a.p,c.jugadores[destino.id].p)[0]==null:en_mira=destino.id
 pared.position=Vector3(c.centro.x,163,c.centro.y)
 pared.visible=c.fin<0. and not c.practica;pared.scale=Vector3(maxf(c.radio,.11),1,maxf(c.radio,.11))
 for b in restos.values():b.rotate_y(dt*1.77)
 # El modelo de juego usa directamente los huesos tras la mezcla de acciones.
 fx.ancla_en_vivo.clear()
 var maga=actores[3]
 if maga.n.visible and maga.clip==10:
  var sk=maga.sk
  var a0=sk.get_bone_global_pose(sk.find_bone("Dedos.I")).origin
  var b0=sk.get_bone_global_pose(sk.find_bone("Mano.I")).origin
  fx.ancla_en_vivo.append(sk.to_global(a0.lerp(b0,.19)))
  for g in [-1,1]:
   var m0=sk.get_bone_global_pose(sk.find_bone("Ojo.D" if g<0 else "Ojo.I"))
   fx.ancla_en_vivo.append(sk.to_global(m0*Vector3(.0295*g,-.002,.063)))
 fx.vista=ojo.global_basis.z
 fx.nivel=ui.calidad
 fx.presion=rendimiento.nivel if ahorrar else 0
 fx.subpaso=clampf(acum/DT,0.,.999)
 if Fin.celebrando(self):
  fx.v.clear();fx.c.clear();var q=Fin.ESCENARIO;fx.victoria(Vector3(q.x,c.suelo(q),q.y),c.liga.tam,Fin.tiempo(self))
 else:fx.crear_br(c,piloto)
 guardiana.dibujar(self,dt)
 pintar(trazos.mesh,fx);iluminar();destello_nova(a)
 reloj_hud+=dt
 if not ahorrar or turno_pose==1 or reloj_hud>=.06 or a.acto!="" or en_mira>=0 or ui.espectador!=es or ui.piloto!=piloto or not a.vivo or a.caido:
  rotular();reloj_hud=0.
func _physics_process(dt):
 if not inicial or modal():return
 if c.fin>=0. and Fin.tiempo(self)>7.:return
 for par in nivel.aspas:par[0].global_rotate(par[1],.46*dt)
 ang-=(float(Input.is_key_pressed(KEY_RIGHT))-float(Input.is_key_pressed(KEY_LEFT)))*dt*2.26
 acum+=minf(.15,dt)
 while acum>=DT:
  simular();acum-=DT

# No repetir la construcción de mallas, posturas y HUD por cada paso de
# recuperación cuando Android entrega menos frames que la física.
func _process(dt):
 if not inicial or not is_physics_processing() or modal():return
 if c.fin>=0. and Fin.tiempo(self)>7.:return
 rendimiento.ajustar(get_viewport(),ui,rendimiento.ESPECTADOR if es else rendimiento.JUEGO)
 mostrar(minf(dt,.1))

func marcas_botin(a,mini=Vector2(98.5,99.5)):
 var grande=ui.mapa
 var centro=Vector2(640,358) if grande else mini-Vector2(ui.Pantalla.margen(ui),0)
 var w=628. if grande else 151.
 var foco=Vector2(ui.datos.mx,ui.datos.my) if c.cerco else Vector2.ZERO
 var escala=w/(160. if c.cerco else 4000.)
 for obj in c.cambios:
  if c.saqueados.has(obj[1]):continue
  var med=obj[4]==2
  if not grande and (not med or obj[0].distance_squared_to(a.p)>22500.):continue
  var pos=(obj[0]-foco)*escala
  if maxf(absf(pos.x),absf(pos.y))>w*.5-3.:continue
  var p=centro+pos
  var r=9. if grande else 5.
  if med:
   var d=Vector2(1.,-1.) if pos.y>0. else Vector2(1.,1.)
   if pos.x>0.:d.x=-1.
   ui.li(p.x,p.y,p.x+d.x*r*1.67,p.y+d.y*r*1.67,"fffafd",1.7)
   p+=d*r*1.67
   ui.cir(p.x,p.y,r+2.6+1.6*sin(c.reloj*5.),"ff87989c",1.65)
   ui.cir(p.x,p.y,r,"c51142")
   ui.li(p.x-r*.67,p.y,p.x+r*.67,p.y,"fffafd",r*.36)
   ui.li(p.x,p.y-r*.67,p.x,p.y+r*.67,"fffafd",r*.36)
  else:
   ui.cir(p.x,p.y,5,"071426");ui.cir(p.x,p.y,3,ui.oro)
