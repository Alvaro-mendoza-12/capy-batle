extends RefCounted
# Capa posterior a los clips. Ambos agarres heredan el mismo movimiento de pecho.
var huesos={}
# Devolver al reproductor la pose sin la capa aditiva. Las pistas constantes
# pueden estar ausentes del GLB exportado y no reiniciarse automáticamente.
var base_clip={}
func restaurar(sk):
 for i in base_clip:sk.set_bone_pose(i,base_clip[i])
func guardar(sk):
 for i in huesos.values():base_clip[i]=sk.get_bone_pose(i)
var ejes={}
var torsion=0.
var freno=0.
var anterior=Vector3.ZERO
var descenso=0.
var golpe=0.
var disparo=0.
var balance=0.
var previo=false
var pasos=0
var max_ajuste=0.
var pesos={".D":0.,".I":0.}
func preparar(sk):
 for nombre in ["Lumbar","Pecho","Cuello","Cabeza","Cadera","Pierna.D","Rodilla.D","Bota.D","Punta.D","Pierna.I","Rodilla.I","Bota.I","Punta.I"]:
  var i=sk.find_bone(nombre)
  assert(i>=0)
  huesos[nombre]=i
  ejes[nombre]=sk.get_bone_global_rest(i).basis.orthonormalized().get_rotation_quaternion()
 for nombre in ["Cola","Cola2","Cola3","Cola4","Brazo.I","Brazo.D","Antebrazo.I","Antebrazo.D"]:
  var i=sk.find_bone(nombre)
  if i>=0:
   huesos[nombre]=i;ejes[nombre]=sk.get_bone_global_rest(i).basis.orthonormalized().get_rotation_quaternion()
func reset():
 torsion=0.;freno=0.;anterior=Vector3.ZERO;descenso=0.;golpe=0.;disparo=0.;balance=0.;previo=false;pasos=0;max_ajuste=0.
func girar(sk,n,angulo):
 var i=huesos[n];var ref=ejes[n]
 var q=Quaternion.from_euler(angulo)
 sk.set_bone_pose_rotation(i,(sk.get_bone_pose_rotation(i)*ref.inverse()*q*ref).normalized())
func adaptar(c,b,lado):
 var sk=b.sk
 var i=huesos["Pierna"+lado];var j=huesos["Rodilla"+lado];var k=huesos["Bota"+lado]
 var a=sk.get_bone_global_pose(i);var r=sk.get_bone_global_pose(j);var pie=sk.get_bone_global_pose(k)
 var mundo=sk.global_transform;var botin=mundo*pie.origin
 var esc=b.n.scale.x
 var h=botin.y-c.suelo(Vector2(botin.x,botin.z))-.05
 var peso=1.-smoothstep(.24,.346,minf(h,botin.y-b.n.position.y)/esc)
 pesos[lado]=peso
 if peso<=.002:return
 var p=Vector2(botin.x,botin.z)
 var suelo=c.suelo(p)
 var correccion=clampf(suelo+.05+.196*esc-botin.y,-.131,.115)*peso
 if absf(correccion)<.0003:correccion=0.
 var objetivo=mundo.affine_inverse()*(botin+Vector3.UP*correccion)
 var l=a.origin.distance_to(r.origin);var m=r.origin.distance_to(pie.origin)
 var dir=(objetivo-a.origin).normalized()
 var dist=clampf(a.origin.distance_to(objetivo),absf(l-m)+.02,l+m-.001)
 var longitudinal=(l*l-m*m+dist*dist)/(2.*dist)
 var lateral=(r.origin-a.origin).slide(dir)
 if lateral.length_squared()<.00001:return
 var rodilla=a.origin+dir*longitudinal+lateral.normalized()*sqrt(maxf(0.,l*l-longitudinal*longitudinal))
 var final=a.origin+dir*dist
 var q1=Quaternion((r.origin-a.origin).normalized(),(rodilla-a.origin).normalized())
 var q2=Quaternion((pie.origin-r.origin).normalized(),(final-rodilla).normalized())
 a.basis=Basis(q1)*a.basis;r.basis=Basis(q2)*r.basis
 r.origin=rodilla;pie.origin=final
 # Pivota la suela alrededor del tobillo sin cambiar la longitud de los segmentos.
 var frente=b.n.global_basis.z.normalized()
 var d=Vector2(frente.x,frente.z)*.125
 var pendiente=clampf(atan2(c.suelo(p+d)-c.suelo(p-d),.25),-.25,.25)
 var eje=mundo.basis.inverse()*b.n.global_basis.x.normalized()
 pie.basis=Basis(eje.normalized(),-pendiente*peso)*pie.basis
 sk.set_bone_global_pose(i,a);sk.set_bone_global_pose(j,r);sk.set_bone_global_pose(k,pie)
 max_ajuste=maxf(max_ajuste,absf(correccion));pasos+=1
func hundir(c,b,dt):
 var sk=b.sk;var delta=0.
 for lado in [".D",".I"]:
  var a=sk.get_bone_global_pose(huesos["Pierna"+lado]).origin
  var r=sk.get_bone_global_pose(huesos["Rodilla"+lado]).origin
  var pie=sk.get_bone_global_pose(huesos["Bota"+lado]).origin
  var botin=sk.global_transform*pie
  var esc=b.n.scale.x
  var peso=1.-smoothstep(.24,.346,minf(botin.y-c.suelo(Vector2(botin.x,botin.z))-.05,botin.y-b.n.position.y)/esc)
  if peso<=0.:continue
  botin.y=c.suelo(Vector2(botin.x,botin.z))+.05+.196*esc
  var meta=sk.global_transform.affine_inverse()*botin
  var tramo=a.distance_to(r)+r.distance_to(pie)
  var diff=a-meta
  var bajo=diff.y-sqrt(maxf(.001,pow(tramo-.003,2.)-diff.x*diff.x-diff.z*diff.z))
  delta=maxf(delta,(bajo+.009)*peso)
 descenso=lerpf(descenso,clampf(delta,0.,.199),1.-exp(-dt*(112. if delta>descenso else 15.)))
 if descenso>.0001:
  var i=huesos["Cadera"]
  var tr=sk.get_bone_global_pose(i)
  tr.origin-=sk.global_basis.inverse()*Vector3.UP*descenso*b.n.scale.x
  sk.set_bone_global_pose(i,tr)
func aplicar(c,b,h,vel,dt,apoyar):
 pesos[".I"]=0.;pesos[".D"]=0.
 var sk=b.sk;var factor=1.-exp(-dt*13.)
 var v=vel.rotated(Vector3.UP,-b.n.rotation.y).limit_length(6.)
 if not previo:anterior=v;previo=true
 var cambio=(v-anterior).limit_length(4.);anterior=v
 freno=lerpf(freno,clampf(-cambio.z*.049,-.094,.115),factor)
 balance=lerpf(balance,clampf(v.x*.025,-.11,.11),factor)
 var listo=h.acto in ["","disparo","recargar","salto"] and h.postura==0
 if not h.vivo or h.caido or h.salvando>=0 or h.flight or c.fin>=0. or not listo:
  golpe=0.;disparo=0.;torsion=0.;descenso=0.;return
 if h.acto=="salto" and h.cruce==null and h.paso_salto==23:golpe=1.
 golpe*=exp(-dt*10.)
 var prepara=0.
 if h.acto=="salto" and h.cruce==null:
  prepara=sin(PI*clampf(h.paso_salto/6.,0.,1.))*.72
 var alza=.0
 if h.arma>=0:
  var impulso=b.pulso*c.CAT.RET[h.arma]
  disparo=lerpf(disparo,impulso,1.-exp(-dt*29.))
  alza=.093*disparo
  if h.acto=="recargar":torsion=lerpf(torsion,sin(PI*h.f)*.149,factor)
  else:torsion=lerpf(torsion,0.,factor)
 else:disparo=0.;torsion=0.
 var inclina=freno+.139*golpe+.087*prepara-alza
 var costado=-balance+.081*torsion
 girar(sk,"Lumbar",Vector3(inclina*.64,-torsion*.41,costado))
 girar(sk,"Pecho",Vector3(inclina*.36+.054*torsion,-torsion*.59,0.))
 girar(sk,"Cuello",Vector3(-inclina*.49+torsion*.71,torsion*.57,-costado*.48))
 girar(sk,"Cabeza",Vector3(-inclina*.20,torsion*.24,-costado*.22))
 if apoyar and not h.enCasa and h.cruce==null and h.air<.005 and h.acto!="salto":
  hundir(c,b,dt)
  adaptar(c,b,".I");adaptar(c,b,".D")
 else:descenso=0.
