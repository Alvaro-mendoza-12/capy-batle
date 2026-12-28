extends RefCounted
# Una sola superficie por vela. Costillas, ribetes y gajos comparten material.
const MAR="0d354b"
const ORO="ffbd4e"
const SOL="fff0bf"
const CORAL="e0533a"
const CIELO="20bcb2"
static func pieza(p,m,pos,c):
 var n=MeshInstance3D.new()
 n.mesh=m
 var mat=StandardMaterial3D.new()
 mat.albedo_color=Color(c)
 mat.metallic=.52 if c==ORO else .05
 mat.roughness=.48
 n.material_override=mat;n.position=pos;p.add_child(n)
 return n
static func barra(p,a,b,r,c):
 var d=b-a
 var m=CylinderMesh.new()
 m.radial_segments=8;m.rings=1;m.height=d.length();m.top_radius=r;m.bottom_radius=r
 var n=pieza(p,m,(a+b)*.5,c)
 n.quaternion=Quaternion(Vector3.UP,d.normalized())
static func aro(p,y,r,g,c):
 var m=TorusMesh.new()
 m.rings=64;m.ring_segments=6;m.inner_radius=r-g;m.outer_radius=r+g
 return pieza(p,m,Vector3.UP*y,c)
static func disco(p,y,r,h,c):
 var m=CylinderMesh.new()
 m.radial_segments=64;m.height=h;m.top_radius=r;m.bottom_radius=r*.95
 return pieza(p,m,Vector3.UP*y,c)
static func casco(curva,gajos,colores,bordes):
 var st=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
 var pts=[]
 for q in curva:
  var fila=[]
  for i in gajos*4:
   var a=TAU*i/(4.*gajos)
   var radio=q.x*(1.+.038*sin(PI*(i%4)/4.))
   fila.append(Vector3(cos(a)*radio,q.y,sin(a)*radio))
  pts.append(fila)
 for j in curva.size()-1:
  for i in gajos*4:
   var k=(i+1)%(gajos*4)
   var c=Color(bordes.get(j,colores[floori(i/4.)%colores.size()]))
   if i%4==0:c=c.darkened(.105)
   for v in [pts[j][i],pts[j+1][i],pts[j+1][k],pts[j][i],pts[j+1][k],pts[j][k]]:
    st.set_color(c);st.add_vertex(v)
 st.generate_normals();st.index()
 var n=MeshInstance3D.new();n.mesh=st.commit()
 var mat=StandardMaterial3D.new();mat.cull_mode=BaseMaterial3D.CULL_DISABLED
 mat.vertex_color_use_as_albedo=true;mat.vertex_color_is_srgb=true;mat.roughness=.73
 n.material_override=mat
 return n
static func globo():
 var p=Node3D.new();p.name="Viento de levante"
 p.add_child(casco([Vector2(.91,3.6),Vector2(1.31,4.32),Vector2(1.43,4.55),Vector2(2.4,5.9),Vector2(3.43,7.57),Vector2(3.54,7.83),Vector2(3.8,8.75),Vector2(3.9,9.62),Vector2(3.8,10.55),Vector2(3.39,11.55),Vector2(2.6,12.42),Vector2(1.55,13.08),Vector2(.05,13.31)],16,[CORAL,SOL,MAR,CIELO],{0:MAR,1:ORO,4:ORO,10:ORO,11:MAR}))
 disco(p,.01,1.36,.12,"865032")
 disco(p,-.17,1.26,.25,MAR);aro(p,.06,1.34,.05,ORO)
 for i in 8:
  var v=Vector3(cos(PI*i/4.),0,sin(PI*i/4.))
  barra(p,v*1.25,v*1.25+Vector3.UP*.75,.052,ORO)
  barra(p,v*1.25+Vector3.UP*.75,v*1.11+Vector3.UP*4.,.018,SOL)
 aro(p,.74,1.25,.052,MAR);aro(p,.52,1.25,.025,ORO);aro(p,3.6,.9,.06,ORO)
 disco(p,2.82,.36,.36,MAR);disco(p,3.01,.3,.07,ORO)
 var luz=OmniLight3D.new();luz.position.y=3.34;luz.light_color=Color("ff9244");luz.light_energy=5.;luz.omni_range=3.
 p.add_child(luz)
 return p
static func vela():
 var p=Node3D.new();p.name="Ala de marea"
 p.add_child(casco([Vector2(3.08,3.62),Vector2(3.1,3.74),Vector2(2.95,4.26),Vector2(2.47,4.8),Vector2(1.72,5.13),Vector2(.92,5.32),Vector2(.08,5.35)],16,[CIELO,SOL,MAR,CORAL],{0:ORO,4:ORO,5:MAR}))
 for i in 12:
  var a=TAU*(i+.5)/12.
  barra(p,Vector3(signf(cos(a))*.29,1.18,0),Vector3(3.08*cos(a),3.65,3.08*sin(a)),.012,SOL)
 return p
static func terraza():
 var p=Node3D.new()
 disco(p,-.12,3.7,.23,MAR);disco(p,-.014,3.45,.025,"417684")
 for r in [1.09,1.17,2.65,3.34]:aro(p,.006,r,.014,ORO)
 for i in 16:
  var a=TAU*i/16.
  var v=Vector3(cos(a),0,sin(a))
  barra(p,v*1.21,v*(1.57 if i%4==0 else 1.32),.015,ORO)
  if v.z<.15:
   barra(p,v*3.3,v*3.3+Vector3.UP*.74,.038,ORO)
   var fin=Vector3(cos(a+PI/8.),0,sin(a+PI/8.))
   if fin.z<.15:barra(p,v*3.3+Vector3.UP*.72,fin*3.3+Vector3.UP*.72,.035,MAR)
 return p
