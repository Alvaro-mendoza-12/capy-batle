extends Node3D
const Arte=preload("res://Aerostato.gd")
const Descenso=preload("res://Descenso.gd")
const Tripulacion=preload("res://Combate.gd")
const Armas=preload("res://Catalogo.gd")
const CONFIG="user://capy-puerto.cfg"
enum {PUERTO, VUELO, RONDA, ESPERA}
var isla_espera
var estado=PUERTO
var s
var ui
var tripulante=0
var candidato=0
var modelo=0
var armas=false
var modo=0
var tiempo=0.
var giro=.19
var tilt=.0
var auto_giro=true
var radio=1.
var animacion=""
var anim_t=0.
var avion
var paracaidas
var base
var peana=Node3D.new()
var arma=MeshInstance3D.new()
var sala=Vector3(329.,87.,1090.)
var viaje
var pausa=false
var tocar_giro=-99
var tocar_mando=-99
var mando=Vector2.ZERO
var objetivo=""
var botones_dedos={}
var mapa_abierto=false
var marca_vuelo=Vector2.INF
var aviso_marca=0.
var destino=""
var sesion=""
var ronda_guardada=-1
var marca_reloj=0
var cartel=""
var hasta=0.
var entorno
var niebla
var luz
var desde_cubierta=false
var practica_ave=false

func _ready():
 var cfg=ConfigFile.new()
 if cfg.load(CONFIG)==OK:
  tripulante=clampi(int(cfg.get_value("lobby","actor",0)),0,6)
  modo=clampi(int(cfg.get_value("lobby","modo",0)),0,2)
 for arg in OS.get_cmdline_user_args():
  if arg in ["--partida","--practica-ave"]:
   desde_cubierta=true
   practica_ave=arg=="--practica-ave"
  if arg.begins_with("--heroe=") and arg.trim_prefix("--heroe=").is_valid_int():
   tripulante=clampi(int(arg.trim_prefix("--heroe=")),0,6)
  if arg.begins_with("--modo=") and arg.trim_prefix("--modo=").is_valid_int():
   modo=clampi(int(arg.trim_prefix("--modo=")),0,2)
  if arg=="--armas":armas=true
  if arg.begins_with("--salida="):destino=arg.trim_prefix("--salida=")
  if arg.begins_with("--sesion="):sesion=arg.trim_prefix("--sesion=")
 sincronizar()
 s=preload("res://Royale.tscn").instantiate()
 s.desde_cubierta=desde_cubierta
 add_child(s)
 entorno=s.nivel.find_children("*","WorldEnvironment",true,false)[0].environment
 niebla=entorno.fog_density
 base=Arte.terraza();add_child(base);base.position=sala
 avion=Arte.globo();add_child(avion)
 paracaidas=Arte.vela();add_child(paracaidas)
 add_child(peana);peana.add_child(arma)
 luz=OmniLight3D.new();luz.light_color=Color("ffe6ba");luz.omni_range=5.
 luz.light_energy=2.05;luz.position=sala+Vector3(1.32,1.94,2.1);add_child(luz)
 ui=preload("res://Cubierta.gd").new()
 ui.puerto=self;add_child(ui)
 s.regreso_puerto.connect(regresar)
 if desde_cubierta:
  candidato=tripulante
  armas=false
  if practica_ave:desafio()
  else:iniciar()
 else:regresar()
 if OS.has_feature("android") and Engine.has_singleton("AndroidRuntime"):
  # Mantener la ilustración mientras se presenta el primer cuadro completo.
  await RenderingServer.frame_post_draw
  if is_inside_tree():RenderingServer.frame_post_draw.connect(revelar_partida,CONNECT_ONE_SHOT)
func revelar_partida():
 marca_reloj=Time.get_ticks_usec()
 var actividad=Engine.get_singleton("AndroidRuntime").getActivity()
 if actividad!=null:actividad.capyReady()
func sincronizar():
 if desde_cubierta:return
 if destino.is_empty() or sesion.is_empty():return
 var f=FileAccess.open(destino+".hero",FileAccess.WRITE)
 if f!=null:f.store_string(str(tripulante));f.close()
func guardar():
 if desde_cubierta:return
 sincronizar()
 var cfg=ConfigFile.new()
 cfg.set_value("lobby","actor",tripulante);cfg.set_value("lobby","modo",modo)
 if cfg.save(CONFIG)!=OK:aviso("No se pudo guardar la selección")
func aviso(texto):
 cartel=texto;hasta=tiempo+2.
func manos():
 tocar_mando=-99; tocar_giro=-99;mando=Vector2.ZERO;objetivo=""
 botones_dedos.clear()
func desconectar():
 s.set_physics_process(false);s.set_process_input(false);s.ui.hide()
 s.sombras.hide();s.optica.hide();s.pared.hide();s.trazos.hide();s.pradera.visible=false
 for f in s.focos:f.hide()
 for b in s.actores:b.n.hide()
func regresar():
 if desde_cubierta:
  if estado==RONDA:resultado()
  get_tree().quit()
  return
 manos();pausa=false
 if estado!=PUERTO:armas=false
 if estado==RONDA:
  resultado()
  s.iniciar(-1,true)
 estado=PUERTO;candidato=tripulante
 desconectar();base.show();luz.show();paracaidas.hide();avion.show()
 entorno.fog_density=niebla;s.imagen();ui.show()
 presentar()
func presentar():
 for b in s.actores:b.n.hide()
 peana.visible=armas
 radio=1.;giro=-.18;tilt=.0;animacion="";anim_t=0.;auto_giro=true
 if armas:
  s.equipar(candidato,modelo)
  var ref=s.actores[candidato].pieza
  arma.mesh=ref.mesh
  var caja=arma.mesh.get_aabb()
  arma.position=-caja.get_center()
  peana.scale=Vector3.ONE*2.21/maxf(.25,caja.size[caja.size.max_axis_index()])
  for i in arma.mesh.get_surface_count():arma.set_surface_override_material(i,ref.get_surface_override_material(i))
 else:
  var b=s.actores[candidato]
  b.n.show();b.pieza.hide();b.n.position=sala+Vector3.UP*.035
  b.pl.stop();b.clip=-1
 actualizar_sala(.001)
func posar(id,nombre,dt):
 var b=s.actores[id]
 if animacion!=nombre:
  animacion=nombre;anim_t=0.;b.pl.play(nombre,.12)
 anim_t+=dt
 b.pl.seek(fposmod(anim_t,b.pl.current_animation_length),true)
 b.br.alimentar(Vector3.ZERO,.8,dt)
 if nombre!="Especial":
  for h in ["Equipo.I","Equipo.D"]:b.sk.set_bone_pose_scale(b.sk.find_bone(h),Vector3.ONE*.0003)
func actualizar_sala(dt):
 avion.position=sala+Vector3(14.+sin(tiempo*.2),-1.8+sin(tiempo*.72)*.67,-32.)
 avion.rotation.y=.08*tiempo
 var f=giro+((tiempo*.38 if armas else .29*sin(tiempo*.75)) if auto_giro else 0.)
 if armas:
  peana.rotation=Vector3(tilt-.12,PI*.5+f,.14)
  peana.position=sala+Vector3.UP*(1.12+.048*sin(tiempo*2.))
 else:
  s.actores[candidato].n.rotation=Vector3(0,f,0)
  posar(candidato,"Gesto" if fmod(tiempo,12.)>10.1 else "Reposo",dt)
 var foco=sala+Vector3(-.67,1.05,0.)
 s.ojo.position=foco+Vector3(0.,.29+(0. if armas else tilt*2.),3.78*radio)
 s.ojo.look_at(foco);s.ojo.fov=38.
func elegir(cambio):
 if armas:modelo=posmod(modelo+cambio,15)
 else:candidato=posmod(candidato+cambio,7)
 presentar()
func equipar():
 tripulante=candidato;guardar()
 aviso(Tripulacion.NOMBRES[tripulante]+" en tu equipo")
func iniciar():
 if not armas:tripulante=candidato
 guardar();manos();mapa_abierto=false;marca_vuelo=Vector2.INF;aviso_marca=0.
 s.jugador=tripulante
 s.iniciar(tripulante,false,false,false,-1,[50,60,60][modo],[1,2,4][modo])
 marca_reloj=0
 desconectar();base.hide();luz.hide();peana.hide()
 var b=s.actores[tripulante];b.n.show();b.pieza.hide();b.pl.stop();animacion=""
 if desde_cubierta:
  estado=ESPERA
  isla_espera=preload("res://IslaEspera.gd").new()
  add_child(isla_espera)
  isla_espera.preparar(self)
  isla_espera.mover(self,0.)
 else:embarcar()
func dejar_puerto():
 manos();pausa=false
 if isla_espera!=null:
  for extra in isla_espera.extras:
   extra.n.hide();extra.pl.stop();extra.clip=-1
  s.actores[tripulante].n.show()
  s.pradera.hide();luz.hide();s.sombras.hide()
  avion.rotation=Vector3.ZERO
  isla_espera.hide();isla_espera.queue_free();isla_espera=null
 mapa_abierto=false
func explorar_ambar():
 if estado!=ESPERA or pausa:return
 dejar_puerto()
 s.iniciar(tripulante,false,true,false,0)
 var a=s.c.jugadores[tripulante]
 a.p=s.nivel.ambar.ENTRADA
 a.dir=Vector2(-1.,.16).normalized()
 a.home=a.p;a.ini=a.p;a.out=a.p;a.via=a.p;a.dest=a.p
 a.hp=100.;a.esc=0.;a.enCasa=false;a.flight=false
 s.pos_anterior[tripulante]=Vector3(a.p.x,s.c.altura(a),a.p.y)
 s.inicializar_cam();s.alto=.096;s.ojo.fov=53.
 s.restaurar_distancia();entorno.fog_density=niebla
 entrar_ronda();s.mostrar(.016)
 s.c.cartel(a,"Bosque de Ámbar   ·   Práctica libre",2.6)
func embarcar():
 dejar_puerto()
 marca_reloj=Time.get_ticks_usec()
 s.rendimiento.interrumpir();s.ui.p95_ms=-1
 estado=VUELO;viaje=Descenso.new();viaje.empezar(s.c,tripulante)
 s.ojo.far=4700.;entorno.fog_density=.00047
 actualizar_vuelo(0.)
func desafio():
 if not armas:tripulante=candidato
 guardar();s.jugador=tripulante
 s.iniciar(tripulante,false,true,false,0)
 var a=s.c.jugadores[tripulante]
 a.p=Vector2(505,975);a.dir=Vector2.RIGHT;a.hp=100.;a.esc=0.
 a.enCasa=false;a.flight=false
 s.pos_anterior[tripulante]=Vector3(a.p.x,s.c.altura(a),a.p.y)
 s.c.elegir_practica(a,0);s.equipar(tripulante,a.arma)
 s.c.ave.probar(s.c,a);s.inicializar_cam();s.alto=-.18
 entrar_ronda();s.mostrar(.016)
func actualizar_vuelo(dt):
 var v=viaje
 var pad=mando+Input.get_vector("ui_left","ui_right","ui_up","ui_down")
 pad+=Vector2(int(Input.is_key_pressed(KEY_D))-int(Input.is_key_pressed(KEY_A)),int(Input.is_key_pressed(KEY_S))-int(Input.is_key_pressed(KEY_W)))
 # Un cuadro lento no debe saltarse las comprobaciones de aterrizaje.
 if v.fase==v.GLOBO:v.avanzar(s.c,dt,pad)
 else:
  var pasos=clampi(ceili(dt/.04),1,10)
  for i in pasos:
   v.avanzar(s.c,minf(dt/float(pasos),.04),pad)
   if v.fase==v.SUELO:break
 if v.fase==v.SUELO:
  aterrizar();return
 var a=Vector3(v.p.x,v.z,v.p.y)
 var globo=v.fase==v.GLOBO
 var b=s.actores[tripulante]
 if globo:avion.position=a+Vector3.UP*.25*sin(tiempo*1.7)
 else:avion.position+=Vector3(v.trayectoria.x,0,v.trayectoria.y)*dt*168.
 avion.visible=globo or v.aire<4.
 avion.rotation.z=sin(tiempo*1.59)*.035
 b.n.position=avion.position+Vector3.UP*.09 if globo else a
 b.n.rotation=Vector3(-.23*(1.-v.volumen) if not globo else 0.,v.yaw,0.)
 posar(tripulante,"Reposo" if globo else "Planear",dt)
 paracaidas.visible=v.volumen>.01
 if paracaidas.visible:
  paracaidas.position=a;paracaidas.rotation=Vector3(.085*sin(tiempo*2.),v.yaw,.08*sin(tiempo*2.76))
  var w=smoothstep(0.,1.,v.volumen)
  paracaidas.scale=Vector3(maxf(.01,w),.38+.62*w,maxf(.01,w))
 var f=Vector3(sin(v.yaw),0.,cos(v.yaw))
 var foco=a+Vector3.UP*(5.4 if globo else 1.22)
 var sep=(21. if globo else 6.9+v.volumen*4.05)*v.zoom
 var ang=v.pitch*(.65 if globo else 1.)
 var eje=Vector3.UP*sin(ang)-f*cos(ang)
 if not globo and v.altura<85.:sep=s.c.brazo_camara(foco,eje,sep)
 s.ojo.position=foco+eje*sep
 s.ojo.position.y=maxf(s.ojo.position.y,s.c.suelo(Vector2(s.ojo.position.x,s.ojo.position.z))+1.3)
 if s.ui.movil and s.ui.calidad==0:s.ojo.far=lerpf(295.,4700.,smoothstep(10.,520.,v.altura))
 s.nivel.detalle_movil.actualizar(s.ojo.global_position,s.ui.calidad,s.rendimiento.nivel)
 s.ojo.look_at(foco);s.ojo.fov=53. if globo else 76.-12.*v.volumen
 entorno.fog_density=lerpf(niebla,.00047,smoothstep(10.,580.,v.altura))
func aterrizar():
 var c=s.c;var h=c.jugadores[tripulante]
 mapa_abierto=false
 if marca_vuelo!=Vector2.INF:h.marca=marca_vuelo
 var ang=viaje.yaw
 var p=viaje.p
 # Acompañantes de escuadra aterrizan en el mismo claro y conservan su identidad y grupo.
 for j in c.liga.miembros[h.grupo]:
  var b=c.jugadores[j];var q=p if j==h.id else viaje.seguro(c,p+Vector2.from_angle(j*2.4)*4.)
  b.p=q;b.out=q;b.ini=q;b.dest=q;b.dir=Vector2(sin(ang),cos(ang))
  b.home=q;b.via=q;b.uso=q;b.nombre=""
  b.paso=5
  b.offset=0.;b.apex=0.;b.vd=.04;b.vt=0.;b.flight=true;b.air=0.
  s.pos_anterior[j]=Vector3(q.x,c.suelo(q),q.y)
 s.actores[tripulante].n.rotation=Vector3(0,ang,0)
 s.inicializar_cam();s.ang=ang;s.alto=.14;s.acum=0.
 s.ojo.fov=53.;s.restaurar_distancia();entorno.fog_density=niebla
 entrar_ronda()
 s.mostrar(.016)
func entrar_ronda():
 manos();estado=RONDA;ui.hide()
 avion.hide();paracaidas.hide();base.hide();luz.hide();peana.hide()
 s.pared.show();s.trazos.show();s.pradera.visible=true
 s.ui.show();s.set_process_input(true);s.set_physics_process(true)
func resultado():
 if destino=="" or sesion=="" or ronda_guardada==s.ronda_id:return
 var c=s.c
 if c.manual<0 or c.practica:return
 var h=c.jugadores[c.manual]
 var victoria=h.id in c.liga.ganadores
 var cierre=c.fin
 var puesto=1
 if not victoria:
  # Un derribo es reversible. El resultado queda firme al perder el último aliado.
  if h.vivo:return
  cierre=h.muerte
  for id in c.liga.miembros[h.grupo]:
   var aliado=c.jugadores[id]
   if aliado.vivo:return
   cierre=maxf(cierre,aliado.muerte)
  # La escala que consume Unity usa participantes, también en dúos y escuadras.
  for rival in c.jugadores:
   if rival.grupo!=h.grupo and (rival.vivo or rival.muerte>cierre):puesto+=1
  puesto=clampi(puesto,2,c.liga.total)
 if cierre<0.:return
 var data={"id":sesion,"total":c.liga.total,"puesto":puesto,"segundos":int(cierre),"bajas":h.bajas,"ronda":s.ronda_id}
 var f=FileAccess.open(destino,FileAccess.READ_WRITE if FileAccess.file_exists(destino) else FileAccess.WRITE)
 if f==null:return
 f.seek_end()
 var escrito=f.store_line(JSON.stringify(data))
 f.flush()
 if escrito and f.get_error()==OK:ronda_guardada=s.ronda_id
 f.close()
func tiempo_activo(delta):
 # El motor puede recortar delta cuando se acumulan pasos de física en Android.
 # Las simulaciones sin bucle automático inyectan los intervalos de sus pruebas.
 if not is_processing():return maxf(0.,delta)
 var ahora=Time.get_ticks_usec()
 var lapso=(ahora-marca_reloj)*.000001 if marca_reloj>0 else 0.
 marca_reloj=ahora
 return maxf(0.,lapso)
func _process(delta):
 if estado==RONDA:
  if s.c.manual>=0 and (s.c.fin>=0. or not s.c.jugadores[s.c.manual].vivo):resultado()
  return
 if pausa:return
 var transcurrido=tiempo_activo(delta)
 var dt=minf(.08,transcurrido)
 tiempo+=dt
 if estado==PUERTO:actualizar_sala(dt)
 else:
  var r=s.rendimiento
  var etapa=r.PUERTO if estado==ESPERA else (r.GLOBO if viaje.fase==viaje.GLOBO else r.CAIDA)
  if not mapa_abierto:r.ajustar(get_viewport(),s.ui,etapa)
  if estado==ESPERA:
   isla_espera.mover(self,dt,transcurrido)
   if isla_espera.restante<=0.:embarcar()
  else:actualizar_vuelo(transcurrido)
 ui.queue_redraw()
func comando(k):
 match k:
  "volver":sincronizar();get_tree().quit()
  "anterior":elegir(-1)
  "siguiente":elegir(1)
  "armas","heroes":armas=k=="armas";presentar()
  "equipar":equipar()
  "jugar":iniciar()
  "ave":desafio()
  "modo":modo=(modo+1)%3;guardar()
  "mas":
   s.jugador=tripulante;s.iniciar(-1,true);entrar_ronda()
  "salto":
   if estado==ESPERA:
    isla_espera.accion(k)
   elif estado==VUELO:viaje.saltar()
  "agachar","tumbar","gesto","correr":
   if estado==ESPERA:isla_espera.accion(k)
  "mapa":
   if estado in [ESPERA,VUELO] and not pausa:
    mapa_abierto=not mapa_abierto;manos();s.rendimiento.interrumpir()
  "borrar_marca":marca_vuelo=Vector2.INF
  "ambar":explorar_ambar()
  "embarcar":
   if estado==ESPERA:embarcar()
  "pausa":
   pausa=not pausa;mapa_abierto=false;manos()
   marca_reloj=0 if pausa else Time.get_ticks_usec()
   s.rendimiento.interrumpir()
   ui.queue_redraw()
  "medir_fps":
   if pausa and estado in [ESPERA,VUELO]:
    s.alternar_medidor()
    s.ui.guardar()
    ui.queue_redraw()
  "salir":regresar()
  "zoom":
   if estado==VUELO:viaje.zoom=1.72 if viaje.zoom<1.4 else 1.
   else:radio=.76 if radio>.9 else 1.
  "girar":auto_giro=not auto_giro
# Cada dedo conserva su función. El salto no cancela una mirada en curso.
func marcar(pos):
 var punto=(pos-ui.CARTA.get_center())*4000./ui.CARTA.size.x
 if punto.length()>1570. or s.c.suelo(punto)<1.2:
  aviso_marca=tiempo+1.6
  return
 aviso_marca=0.;marca_vuelo=punto
 comando("mapa")
func dedo(id,pos,down,cancelado=false):
 if down:
  var k=ui.boton_en(pos)
  if k!="":
   botones_dedos[id]=k;objetivo=k
   return
  if pausa or mapa_abierto:return
  if estado in [VUELO,ESPERA] and tocar_mando==-99 and (estado==ESPERA or viaje.fase!=viaje.GLOBO) and pos.distance_to(s.ui.puesto(0))<=s.ui.radio_de(0)*1.38:
   tocar_mando=id;arrastre(id,pos,Vector2.ZERO)
  elif tocar_giro==-99:tocar_giro=id
 elif id==tocar_mando:tocar_mando=-99;mando=Vector2.ZERO
 elif id==tocar_giro:tocar_giro=-99
 elif botones_dedos.has(id):
  var k=botones_dedos[id];botones_dedos.erase(id);objetivo=""
  if not cancelado and k==ui.boton_en(pos):
   if k=="marcar" and mapa_abierto:marcar(pos)
   else:comando(k)
func arrastre(id,p,d):
 if pausa or mapa_abierto:return
 if id==tocar_mando:mando=((p-s.ui.puesto(0))/s.ui.radio_de(0)).limit_length()
 elif id==tocar_giro:
  if estado==PUERTO:
   giro+=d.x*.012;tilt=clampf(tilt+d.y*.006,-.65,.65);auto_giro=false
  elif estado==ESPERA:
   isla_espera.yaw-=d.x*.005*s.ui.cam
   isla_espera.pitch=clampf(isla_espera.pitch+d.y*.004*s.ui.cam,-.48,1.04)
  elif estado==VUELO:
   viaje.yaw-=d.x*.005*s.ui.cam;viaje.pitch=clampf(viaje.pitch+d.y*.004*s.ui.cam,.05,1.34)
func atras():
 if estado==RONDA:s.tecla(KEY_ESCAPE)
 elif mapa_abierto:comando("mapa")
 elif estado in [ESPERA,VUELO]:comando("pausa")
 elif armas:comando("heroes")
 else:comando("volver")
func _notification(n):
 if n==NOTIFICATION_WM_GO_BACK_REQUEST and is_instance_valid(ui):atras()
 if n in [NOTIFICATION_APPLICATION_FOCUS_OUT,NOTIFICATION_APPLICATION_PAUSED]:
  manos();marca_reloj=0
  if is_instance_valid(s):s.rendimiento.interrumpir()
  if estado in [ESPERA,VUELO]:
   pausa=true;mapa_abierto=false
   if estado==ESPERA and is_instance_valid(isla_espera):
    isla_espera.carrera=false;isla_espera.velocidad=Vector2.ZERO
   if is_instance_valid(ui):ui.queue_redraw()
 if n in [NOTIFICATION_APPLICATION_RESUMED,NOTIFICATION_APPLICATION_FOCUS_IN]:marca_reloj=0
func _input(e):
 if estado==RONDA:return
 e=ui.make_input_local(e)
 if e is InputEventKey and e.pressed and not e.echo:
  if e.keycode==KEY_ESCAPE:atras()
  elif e.keycode==KEY_M:comando("mapa")
  elif e.keycode==KEY_SPACE and estado in [ESPERA,VUELO] and not pausa:comando("salto")
  elif e.keycode==KEY_Z:comando("zoom")
  elif estado==PUERTO:
   if e.keycode==KEY_ENTER:comando("jugar")
   if e.keycode in [KEY_LEFT,KEY_RIGHT]:elegir(1 if e.keycode==KEY_RIGHT else -1)
   if e.keycode==KEY_TAB:comando("heroes" if armas else "armas")
 if e is InputEventScreenTouch:dedo(e.index,e.position,e.pressed,e.canceled)
 if e is InputEventScreenDrag:arrastre(e.index,e.position,e.relative)
 if e is InputEventMouseButton and e.device!=-1:
  if e.button_index==MOUSE_BUTTON_LEFT:dedo(-3,e.position,e.pressed)
  if e.pressed and e.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN]:
   var z=.1 if e.button_index==MOUSE_BUTTON_WHEEL_DOWN else -.1
   if estado==PUERTO:radio=clampf(radio+z,.65,1.45)
   elif estado==VUELO:viaje.zoom=clampf(viaje.zoom+z,.8,2.)
 if e is InputEventMouseMotion and e.device!=-1:arrastre(-3,e.position,e.relative)
