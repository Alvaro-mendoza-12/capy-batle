extends Node3D
# Isla breve de calentamiento. No comparte reloj, daño ni botín con la ronda.
const Arte=preload("res://Aerostato.gd")
const DURACION=7.
var restante=DURACION
var posicion=Vector2(0,3)
var yaw=PI
var pitch=.20
var salto=0.
var extras=[]
var reloj=0.
func _ready():
 name="Isla del faro"
 Arte.disco(self,-1.13,190.,.24,"1daab4")
 Arte.disco(self,-.72,16.,1.2,"efc17e")
 Arte.disco(self,-.18,12.,.36,"8abb67")
 Arte.aro(self,.01,9.85,.055,"fef3a5")
 # Pasarela de embarque y balizas.
 for i in 9:
  var tabla=BoxMesh.new();tabla.size=Vector3(3.8,.21,.89)
  Arte.pieza(self,tabla,Vector3(0,-.068,-9.7-i*.94),"b77545" if i%2 else "c88b58")
 for signo in [-1,1]:
  for z in [-10,-13,-17]:
   var pie=Vector3(1.97*signo,0,z)
   Arte.barra(self,pie-Vector3.UP,pie+Vector3.UP*1.06,.14,"694434")
   Arte.barra(self,pie+Vector3.UP*1.06,pie+Vector3.UP*1.23,.16,Arte.ORO)
 # Faro, tejado y linterna sobre un islote en el horizonte.
 var torre=Node3D.new();add_child(torre);torre.position=Vector3(-14,0,-33)
 Arte.disco(torre,-.55,6.,1.3,"ecc28a")
 for i in 5:Arte.disco(torre,1.25+i*2.4,2.7-.24*i,2.43,Arte.CORAL if i%2 else "ffefdc")
 Arte.disco(torre,12.3,2.55,.5,Arte.MAR)
 Arte.disco(torre,13.6,1.57,2.2,"ffda73")
 Arte.disco(torre,14.86,2.18,.46,Arte.MAR)
 for i in 7:
  var d=Vector3(cos(i*TAU/7.),0,sin(i*TAU/7.))
  if d.z<-.7:continue
  var base=d*12.9
  var copa=base+Vector3.UP*(4.+i*.27)+d
  Arte.barra(self,base-Vector3.UP*.4,copa,.29,"a3673b")
  for j in 6:
   var hoja=SphereMesh.new();hoja.radial_segments=6;hoja.rings=3
   var rama=Arte.pieza(self,hoja,copa,"399354" if j%2 else "56b568")
   rama.rotation.y=j*TAU/6.+i
   rama.position+=rama.basis.z*1.19
   rama.scale=Vector3(1.14,.32,3.8)
func preparar(l):
 for i in 3:
  var b=l.s.actores[(l.tripulante+i+1)%7]
  var offset=[Vector3(-3.9,0,-2.7),Vector3(4.5,0,-4.),Vector3(1.9,0,-6.8)][i]
  l.s.ajustar_actor(b,l.s.ui.movil and l.s.ui.calidad==0)
  b.n.position=position+offset;b.n.rotation.y=[1.45,-1.02,2.8][i]
  b.n.show();b.pieza.hide();b.pl.play("Gesto" if i==0 else "Reposo")
  b.pl.seek(.16*i,true);extras.append(b)
 l.avion.show();l.avion.position=position+Vector3(14,1,-26)
 var principal=l.s.actores[l.tripulante]
 principal.n.rotation.y=PI
 principal.br.active=true
 l.s.ojo.far=160.
func mover(l,dt):
 reloj+=dt;restante=maxf(0.,restante-dt)
 var pad=l.mando+Input.get_vector("ui_left","ui_right","ui_up","ui_down")
 pad+=Vector2(int(Input.is_key_pressed(KEY_D))-int(Input.is_key_pressed(KEY_A)),int(Input.is_key_pressed(KEY_S))-int(Input.is_key_pressed(KEY_W)))
 var f=Vector2(sin(yaw),cos(yaw))
 var marcha=(Vector2(-f.y,f.x)*pad.x-f*pad.y).limit_length()
 posicion=(posicion+marcha*dt*4.8).limit_length(9.7)
 salto=maxf(0.,salto-dt)
 var b=l.s.actores[l.tripulante]
 b.n.position=position+Vector3(posicion.x,3.2*salto*(.66-salto)/(.66*.66),posicion.y)
 if marcha.length_squared()>.01:b.n.rotation.y=lerp_angle(b.n.rotation.y,atan2(marcha.x,marcha.y),minf(1.,dt*12.))
 l.posar(l.tripulante,"Salto" if salto>0. else ("Correr" if marcha.length_squared()>.01 else "Reposo"),dt)
 for otro in extras:otro.pl.advance(dt)
 l.avion.position.y=position.y+1.7+sin(reloj*1.28)*.46
 var centro=b.n.position+Vector3.UP*1.3
 l.s.ojo.position=centro-Vector3(f.x,0.,f.y)*5.7+Vector3.UP*5.7*pitch
 l.s.ojo.look_at(centro);l.s.ojo.fov=59.
