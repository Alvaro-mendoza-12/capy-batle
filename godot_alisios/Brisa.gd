extends SkeletonModifier3D
# Corrección posterior a AnimationPlayer. Amortiguación de segundo orden en espacio local.
var anterior:=Vector3.ZERO
var guia:=Vector3.ZERO
var retraso:=Vector3.ZERO
var impulso:=Vector3.ZERO
var reloj:=0.0
var indices:=[]
var amplitud:=1.
var pruebas:=0
func preparar(sk:Skeleton3D):
 for j in sk.get_bone_count():
  var n=sk.get_bone_name(j)
  var intensidad:=0.
  if n.begins_with("Puño"):intensidad=.88
  elif n.begins_with("Mejilla"):intensidad=.66
  elif n.begins_with("Patilla"):intensidad=.8
  elif n.begins_with("OrejaPunta"):intensidad=.93
  elif n.begins_with("Cola"):intensidad=.32
  elif n in ["Pompón","LazoPunta","LazoLibre","Fleco","Melena","Plumero"] or n.begins_with("Ribete"):intensidad=1.
  elif n in ["Lazo","Lucero","Capa"] or n.begins_with("Faldon") or n.begins_with("Dorso"):intensidad=.53
  if intensidad>0.:indices.append([j,intensidad,-1. if n.ends_with(".D") else 1.])
func alimentar(local:Vector3,viento:float,dt:float):
 dt=clampf(dt,.001,.034)
 reloj+=dt
 var freno=(local-anterior).limit_length(9.0)
 anterior=local
 impulso+=(Vector3(freno.z,-freno.x,-freno.y)*.17).limit_length(1.2)
 var aire=sin(3.45*reloj)+.42*sin(8.12*reloj)
 guia=Vector3(-local.z*.017+aire*.038*viento,-local.x*.021+sin(4.18*reloj)*.062*viento,-local.y*.015)
 impulso+=((guia-retraso)*142.-impulso*15.)*dt
 retraso=(retraso+impulso*dt).limit_length(.228)
func _process_modification():
 var sk=get_skeleton()
 if not is_instance_valid(sk):return
 pruebas+=1
 for par in indices:
  var j:int=par[0]
  var f:float=par[1]*amplitud
  var a:float=par[2]
  var q=Quaternion(Vector3.RIGHT,retraso.x*f)*Quaternion(Vector3.FORWARD,(a*retraso.z+retraso.y)*f)
  sk.set_bone_pose_rotation(j,(sk.get_bone_pose_rotation(j)*q).normalized())
