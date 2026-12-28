extends SceneTree
func _initialize():call_deferred("test")
var s
var error_largo=0.
var error_mano=0.
var max_pie=0.
var escala=0.
var alturas=0
var plantados=0
var error_firme=0.
var min_vertical=1.
func comprobar(j,etapa):
 var b=s.actores[j];var sk=b.sk
 for lado in [".I",".D"]:
  var pierna=sk.find_bone("Pierna"+lado);var rodilla=sk.find_bone("Rodilla"+lado);var pie=sk.find_bone("Bota"+lado)
  for par in [[pierna,rodilla],[rodilla,pie]]:
   var largo=sk.get_bone_global_pose(par[0]).origin.distance_to(sk.get_bone_global_pose(par[1]).origin)
   var ref_l=sk.get_bone_global_rest(par[0]).origin.distance_to(sk.get_bone_global_rest(par[1]).origin)
   assert(is_finite(largo))
   error_largo=maxf(error_largo,absf(largo-ref_l)*escala)
  var tr=sk.global_transform*sk.get_bone_global_pose(pie)
  var botin=tr.origin
  if etapa!="salto" and botin.y-b.n.position.y<.224*escala:
   var dy=botin.y-s.c.suelo(Vector2(botin.x,botin.z))-.05-.196*escala
   if b.apoyo.pesos[lado]>.999:
    error_firme=maxf(error_firme,absf(dy));plantados+=1
   max_pie=maxf(max_pie,absf(dy));alturas+=1
 var cabeza=sk.find_bone("Cabeza")
 var delta=sk.get_bone_global_pose(cabeza)*sk.get_bone_global_rest(cabeza).affine_inverse()
 min_vertical=minf(min_vertical,delta.basis.y.normalized().y)
 var mano=sk.find_bone("Mano.I");var arma=sk.find_bone("Culata")
 assert(sk.get_bone_parent(arma)==mano)
 var relativo=sk.get_bone_global_pose(mano).affine_inverse()*sk.get_bone_global_pose(arma)
 assert(relativo.is_finite())
 var dif=(relativo.origin-sk.get_bone_pose_position(arma)).length()*escala
 error_mano=maxf(error_mano,dif)
func paso(a,dir,cmd):
 var c=s.c
 for b in c.jugadores:s.pos_anterior[b.id]=Vector3(b.p.x,c.altura(b),b.p.y)
 c.paso([dir,Vector2.RIGHT,cmd,true,false]);s.sucesos()
 s.acum=.999/24.;s.mostrar(1./24.)
func test():
 s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true;s.ui.resetear();s.ui.calidad=0;s.imagen()
 var c=s.c;var lotes=0;var combinaciones=0
 assert(s.nivel.objetos.size()==383 and s.nivel.relieve.size()==16 and s.nivel.lagos.size()==16)
 for j in 7:
  s.jugador=j;s.iniciar(j,false,true)
  var a=c.jugadores[j];var b=s.actores[j]
  escala=b.n.scale.x;var ini=Vector2(515.,985.)
  for w in 15:
   a.p=ini;a.dir=Vector2.RIGHT;a.hp=100.;a.gun=0.;a.vel=0.;a.acto="";a.sprint=true;a.air=0.;a.imp=Vector2.ZERO
   a.sel=-1;a.slots=[[w,c.MAG[w],120],[-1,0,0]];c.seleccionar(a,0)
   s.equipar(j,w)
   paso(a,Vector2.ZERO,"")
   for cmd in ["disparo","recargar"]:
    var previo=a.carga;var reserva=a.balas
    paso(a,Vector2.RIGHT,cmd)
    assert(a.acto==cmd)
    for k in 65:
     if a.acto=="":break
     if k%3==0:comprobar(j,cmd)
     if k%4==0:paso(a,Vector2.RIGHT,"")
     else:c.paso([Vector2.RIGHT,Vector2.RIGHT,"",true,false]);s.sucesos()
    assert(a.acto=="")
    if cmd=="disparo":assert(a.carga<previo)
    else:assert(a.carga==c.MAG[w] and reserva>a.balas)
   combinaciones+=1
   c.eventos.clear();s.cursor=0;c.pulsos.clear()
  a.p=ini
  for k in 44:
   paso(a,Vector2.RIGHT,"salto" if k==9 else "")
   comprobar(j,"salto")
  assert(a.air==0. and b.apoyo.pasos>0)
  print(c.N[j]," · 15 armas y salto · ajustes ",b.apoyo.pasos)
  await process_frame
 s.ui.calidad=2;s.imagen();s.iniciar(4,false,true)
 var a=c.jugadores[4];var total=0
 for sitio in [Vector2(515,985),Vector2(375,1039),Vector2(-475,-605),Vector2(-395,755),Vector2(-55,-105)]:
  a.p=sitio;s.pradera.actualizar(c,a,true)
  for id in s.pradera.parcelas:
   for hijo in s.pradera.parcelas[id].get_children():
    lotes+=1
    var mm=hijo.multimesh
    for k in mm.instance_count:
     var v=hijo.get_meta("fuente")[k][0].origin;var p=Vector2(v.x,v.z)
     assert(s.pradera.bioma(p) in [1,2,3] and s.pradera.valido(c,p,id))
     assert(absf(c.suelo(p)-v.y-.009)<.001)
     total+=1
  await process_frame
 print("Apoyo completo · ",plantados," muestras · error máximo ", error_firme, " m · mínimo eje cabeza ", min_vertical)
 print("Resumen · ",combinaciones," combinaciones · anclaje mano ",error_mano," m · desviación de longitud ",error_largo," m · desviación durante el paso y apoyo ",max_pie," m · ",alturas," muestras de pie")
 print("Pradera · ",total," grupos de hierba y flores en ",lotes," lotes")
 assert(combinaciones==105 and error_mano<.0002 and total>2000)
 assert(plantados>1800 and error_firme<.005 and min_vertical>.80 and error_largo<.001)
 s.queue_free();await process_frame;quit()
