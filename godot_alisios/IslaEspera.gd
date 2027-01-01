extends Node3D
# El calentamiento usa la misma plaza, relieve y colisiones de Puerto Brisa.
# Las posiciones de los participantes de la ronda se mantienen intactas.
const DURACION=15.
var turno_extras=0
var postura=0
var carrera=false
var gesto=0.
var mirar_abajo=0.
func accion(k):
 if k=="salto":
  if salto<=0.:
   postura=0;gesto=0.;salto=.66
  return
 if salto>0.:return
 carrera=(not carrera) if k=="correr" else false
 var nueva=1 if k=="agachar" else (2 if k=="tumbar" else 0)
 postura=0 if postura==nueva else nueva
 gesto=2.2 if k=="gesto" else 0.
const SALIDA=Vector2(347.,1041.)
const RUMBO=1.81
var restante=DURACION
var posicion=SALIDA
var yaw=RUMBO
var pitch=.095
var salto=0.
var extras=[]
var reloj=0.
var velocidad=Vector2.ZERO
var brazo=0.
var origenes=[]
var avance=[]
var curso=[]
var altura=0.
func colocar(c,p):
 return Vector3(p.x,c.suelo(p)+.06,p.y)
func preparar(l):
 name="Puerto Brisa"
 banderines(l.s.c.mapa.cajas)
 var s=l.s
 var c=s.c
 var frente=Vector2(sin(yaw),cos(yaw))
 var lado=frente.orthogonal()
 var grupo=[Vector2(-3.1,3.4),Vector2(3.15,4.2),Vector2(.55,7.2),Vector2(5.6,8.2),Vector2(1.95,11.8)]
 for i in grupo.size():
  var b=s.actores[(l.tripulante+i+1)%7]
  var p=posicion+lado*grupo[i].x+frente*grupo[i].y
  if c.bloqueado(p,.46):p=posicion+frente*(1.5+i)+lado*1.4
  s.ajustar_actor(b,s.ui.movil and s.ui.calidad==0)
  b.n.position=colocar(c,p)
  b.n.show();b.pieza.hide();b.br.active=true
  b.pl.play(["Gesto","Correr","Caminar","Gesto","Correr"][i])
  b.pl.seek(.16*i,true)
  origenes.append(p);avance.append(p)
  curso.append([Vector2.ZERO,-lado,frente,Vector2.ZERO,lado][i])
  extras.append(b)
 var principal=s.actores[l.tripulante]
 principal.n.rotation.y=yaw
 principal.br.active=true
 s.ojo.far=270. if s.ui.movil else 680.
 s.sombras.show();s.pradera.visible=true
 l.paracaidas.hide()
 l.avion.show()
 l.entorno.fog_density=.00238
 altura=c.suelo(posicion)+.06
 l.luz.position=colocar(c,posicion)+Vector3(1.5,2.6,1.7)
 l.luz.light_energy=.62;l.luz.show()
func paso(c,p,delta):
 var pasos=maxi(1,ceili(delta.length()/.16))
 for tramo in pasos:
  for i in 2:
   var q=p;q[i]+=delta[i]/pasos
   if q.distance_squared_to(SALIDA)>34.*34. or c.bloqueado(q,.39):continue
   if absf(c.suelo(q)-c.suelo(p))<.49:p=q
 return p
func mover(l,dt,lapso=-1.):
 var s=l.s;var c=s.c
 reloj+=dt
 restante-=dt if lapso<0. else lapso
 if restante<.000001:restante=0.
 var pad=l.mando+Input.get_vector("ui_left","ui_right","ui_up","ui_down")
 pad+=Vector2(int(Input.is_key_pressed(KEY_D))-int(Input.is_key_pressed(KEY_A)),int(Input.is_key_pressed(KEY_S))-int(Input.is_key_pressed(KEY_W)))
 var f=Vector2(sin(yaw),cos(yaw))
 var marcha=(-f.orthogonal()*pad.x-f*pad.y).limit_length()
 if pad.y>.43:carrera=false
 if carrera and marcha.length()<.12:marcha=f
 gesto=0. if marcha.length()>.1 else maxf(0.,gesto-dt)
 var paso_actual=[6.55 if carrera else 4.6,2.22,1.14][postura]
 velocidad=velocidad.lerp(marcha*paso_actual,1.-exp(-dt*16.))
 var antes=posicion
 posicion=paso(c,posicion,velocidad*dt)
 salto=maxf(0.,salto-dt)
 var b=s.actores[l.tripulante]
 altura=lerpf(altura,c.suelo(posicion)+.06,1.-exp(-dt*18.))
 b.n.position=Vector3(posicion.x,altura+3.2*salto*(.66-salto)/(.66*.66),posicion.y)
 if marcha.length_squared()>.01:b.n.rotation.y=lerp_angle(b.n.rotation.y,atan2(marcha.x,marcha.y),1.-exp(-dt*13.))
 var rapidez=antes.distance_to(posicion)/maxf(.001,dt)
 var clip="Correr" if rapidez>2.55 else ("Caminar" if rapidez>.18 else "Reposo")
 if salto>0.:clip="Salto"
 elif postura==1:clip="Avance bajo" if rapidez>.18 else "Agachado"
 elif postura==2:clip="Reptar" if rapidez>.18 else "Tendido"
 elif gesto>0.:clip="Gesto"
 l.posar(l.tripulante,clip,dt)
 var sombras=[b.n.position]
 turno_extras+=1
 for i in extras.size():
  var otro=extras[i]
  var andar=curso[i]
  var p=avance[i]
  if andar!=Vector2.ZERO:
   var destino=paso(c,p,andar*dt*(1.32 if i==2 else 3.25))
   if (destino==p and dt>0.) or destino.distance_to(origenes[i])>3.5:
    curso[i]=-andar
   else:avance[i]=destino
  else:andar=posicion-p
  otro.n.position=colocar(c,avance[i])
  otro.n.rotation.y=lerp_angle(otro.n.rotation.y,atan2(andar.x,andar.y),1. if dt==0. else 1.-exp(-dt*9.))
  # Mantener posiciones, sombras y fases. Alternar los figurantes lejanos
  # en el perfil móvil cuando el control de carga lo necesite.
  sombras.append(otro.n.position)
  if s.ui.movil and s.ui.calidad==0 and s.rendimiento.nivel>0 and dt>0.:
   var d2=posicion.distance_squared_to(avance[i])
   var frecuencia=3 if s.rendimiento.nivel==2 and d2>49. else 2
   if d2>16. and (turno_extras+i)%frecuencia!=0:
    otro.br.active=false
    continue
  otro.br.active=true
  otro.pl.seek(fposmod(reloj+.23*i,otro.pl.current_animation_length),true)
  otro.br.alimentar(Vector3.ZERO,.82,dt)
  for h in ["Equipo.I","Equipo.D"]:otro.sk.set_bone_pose_scale(otro.sk.find_bone(h),Vector3.ONE*.0003)
 l.avion.position=Vector3(391.+.4*reloj,56.+sin(reloj*1.3)*.46,1031.-.35*reloj)
 l.avion.rotation.y=.18*reloj
 mirar_abajo=lerpf(mirar_abajo,[0.,.22,.61][postura],1.-exp(-dt*13.))
 var centro=b.n.position+Vector3.UP*(1.18-mirar_abajo-(b.n.position.y-altura)*.62)
 var direccion=Vector3(-f.x*cos(pitch),sin(pitch),-f.y*cos(pitch))
 var hombro=Vector3(-f.y,0.,f.x)*.39
 if c.libre_camara(centro+hombro) and c.libre_camara(centro+hombro*.5):centro+=hombro
 var maximo=c.brazo_camara(centro,direccion,3.85)
 brazo=maximo if brazo<=0. or maximo<brazo else lerpf(brazo,maximo,1.-exp(-dt*9.))
 b.n.visible=brazo>.8
 s.ojo.position=centro+direccion*brazo
 s.ojo.look_at(centro);s.ojo.fov=54.
 s.nivel.detalle_movil.actualizar(s.ojo.position,s.ui.calidad,s.rendimiento.nivel)
 s.pradera.actualizar(c,{p=posicion,air=0.,enCasa=false,flight=false},false,s.rendimiento.nivel)
 s.sombras.colocar(c,sombras)

# Los aparejos se sujetan a los faroles existentes y se retiran al embarcar.
# Una sola superficie para todas las cuerdas y las telas móviles.
func banderines(cajas):
 var st=SurfaceTool.new()
 st.begin(Mesh.PRIMITIVE_TRIANGLES)
 var tonos=[Color("f0583b"),Color("ffcc54"),Color("14a4b1"),Color("f7edcd")]
 var n=0
 for farol in cajas:
  if farol.modelo!="Farol_0":continue
  var base=Vector3(360.,float(farol.suelo),1030.)
  var poste=Vector3(float(farol.x),base.y,-float(farol.y))
  var inicio=base.lerp(poste,.224)+Vector3.UP*7.2
  var fin=poste+Vector3.UP*3.27
  var a=inicio
  for k in 18:
   var t=(k+1)/18.
   var b=inicio.lerp(fin,t)-Vector3.UP*(t*(1.-t)*4.2)
   var grosor=Vector3.UP*.03
   st.set_color(Color("68462c"))
   for v in [a,b,b+grosor,a,b+grosor,a+grosor]:st.add_vertex(v)
   if k%2==0:
    var centro=a.lerp(b,.5)
    var punta=centro-Vector3.UP*(.69-.28*t)
    var tinte=tonos[(k/2+n)%4]
    st.set_color(tinte)
    st.add_vertex(a.lerp(b,.09));st.add_vertex(b.lerp(a,.09))
    st.set_color(Color(tinte,.0));st.add_vertex(punta)
   a=b
  n+=1
 var tela=MeshInstance3D.new()
 tela.mesh=st.commit()
 tela.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 var mat=ShaderMaterial.new()
 mat.shader=Shader.new()
 mat.shader.code="""
shader_type spatial;
render_mode cull_disabled, unshaded;
void vertex(){
 float viento=sin(VERTEX.x*1.24+VERTEX.z*.31-TIME*3.6);
 VERTEX.xz+=(1.-COLOR.a)*vec2(.16,.24)*viento;
}
void fragment(){ALBEDO=COLOR.rgb*(.81+.19*COLOR.a);}
"""
 tela.material_override=mat
 add_child(tela)
