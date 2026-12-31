extends MultiMeshInstance3D
# Una sola llamada de dibujo para todas las sombras de contacto cercanas.
const MAXIMO=16
func _ready():
 cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
 var suelo=PlaneMesh.new()
 suelo.size=Vector2(1.45,1.08)
 var material=ShaderMaterial.new()
 material.shader=Shader.new()
 material.shader.code="""
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
void fragment(){
 vec2 p=UV*2.0-1.0;
 float a=max(0.0,1.0-dot(p,p));
 ALBEDO=vec3(.045,.028,.079);
 ALPHA=.46*a*a;
}
"""
 suelo.material=material
 multimesh=MultiMesh.new()
 multimesh.transform_format=MultiMesh.TRANSFORM_3D
 multimesh.mesh=suelo
 multimesh.instance_count=MAXIMO
 multimesh.visible_instance_count=0
func colocar(c,lista):
 var i=0
 for pos in lista:
  var p=Vector2(pos.x,pos.z)
  var h=c.suelo(p)
  if pos.y>h+2.:continue
  var u=Vector3(1.,c.suelo(p+Vector2(.5,0))-c.suelo(p-Vector2(.5,0)),0.)
  var v=Vector3(0.,c.suelo(p+Vector2(0,.5))-c.suelo(p-Vector2(0,.5)),1.)
  var e=clampf(1.-(pos.y-h)*.23,.5,1.)
  var base=Basis(u*e,Vector3.UP,v*e)
  multimesh.set_instance_transform(i,Transform3D(base,Vector3(p.x,h+(.145 if pos.y-h>.095 and pos.y-h<.17 else .058),p.y)))
  i+=1
  if i==MAXIMO:break
 multimesh.visible_instance_count=i
 visible=i>0
