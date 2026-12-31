extends RefCounted
# The height samples are shared by the mesh and the camera/footprint solver.
# x and y are horizontal in the source collection, z points up.
const ESTRATOS=[-.34,.07,.22,.50,.641,.86,1.04,1.15,1.203]
const PERFIL=[
 [.957,.929,.892,.793,.713,.62,.49,.29,0.],
 [.957,.901,.811,.769,.713,.657,.558,.445,0.],
 [.957,.921,.846,.824,.713,.627,.396,.207,0.]]
static func radio(z,tipo):
 var ancho=PERFIL[tipo]
 if z<=ESTRATOS[0]:return ancho[0]
 for i in range(1,ESTRATOS.size()):
  if z<=ESTRATOS[i]:return lerpf(ancho[i-1],ancho[i],inverse_lerp(ESTRATOS[i-1],ESTRATOS[i],z))
 return 0.
static func bloque(tipo):
 var st=SurfaceTool.new()
 st.begin(Mesh.PRIMITIVE_TRIANGLES)
 var ultimo=[]
 for j in ESTRATOS.size():
  var z=ESTRATOS[j]
  var fila=[]
  for k in 7:
   var t=k*TAU/7.
   var radio_k=PERFIL[tipo][j]
   var v=Vector3(cos(t)*radio_k,sin(t)*radio_k,z)
   var w=Vector3(cos(t+TAU/7.)*radio_k,sin(t+TAU/7.)*radio_k,z)
   # Break up the identical planar faces without extending outside the collider.
   var f=.45+.18*sin(2.73*k+tipo)
   fila.append(v.lerp(w,.08))
   fila.append(v.lerp(w,f)*Vector3(.99+.01*sin(k*5.77+j*1.29+tipo),.997,1.))
   fila.append(v.lerp(w,.92))
  if j>0:
   for k in fila.size():
    var sig=(k+1)%fila.size()
    var tonos=Color(.3,.31,.37)
    st.set_color(tonos)
    for p in [ultimo[k],ultimo[sig],fila[k]]:st.add_vertex(p)
    if j<ESTRATOS.size()-1:
     for p in [ultimo[sig],fila[sig],fila[k]]:st.add_vertex(p)
  ultimo=fila
 st.index()
 return st.commit()
# Uneven whorls of branches with a lighter spring tip, rather than stacked plain cones.
static func pino(nieve):
 var st=SurfaceTool.new()
 st.begin(Mesh.PRIMITIVE_TRIANGLES)
 for j in 6:
  var r=3.32-j*.49
  var h=3.26+j*1.75
  var a=j*1.52
  var color=Color(.068,.231,.177).lerp(Color(.25,.53,.255),j*.165)
  if nieve:color=Color(.058,.126,.20).lerp(Color(.148,.312,.323),j*.142)
  for k in 12:
   var t=a+k*TAU/12.
   var u=a+(k+1)*TAU/12.
   var b=Vector3(cos(t)*r,sin(t)*r,h+.26*sin(k*PI*.5))
   var d=Vector3(cos(u)*r,sin(u)*r,h+.26*sin((k+1)*PI*.5))
   var punta=(b+d)*.56-Vector3(0,0,h*.12+.53)
   var cima=Vector3(.14*sin(a),.12*cos(a),h+3.51-j*.18)
   st.set_color(color.darkened(.18));st.add_vertex(b)
   st.set_color(color);st.add_vertex(punta)
   st.set_color(Color(.74,.86,.96) if nieve else color.lightened(.10));st.add_vertex(cima)
   st.set_color(color);st.add_vertex(punta)
   st.set_color(color.darkened(.18));st.add_vertex(d)
   st.set_color(Color(.74,.86,.96) if nieve else color.lightened(.10));st.add_vertex(cima)
 for i in 8:
  var a=i*TAU/8.;var b=(i+1)*TAU/8.
  var x=Vector3(cos(a)*.41,sin(a)*.41,-.68)
  var y=Vector3(cos(b)*.41,sin(b)*.41,-.68)
  var alto=Vector3(0,0,6.82)
  st.set_color(Color(.142,.066,.038))
  for p in [x,y,y+alto,x,y+alto,x+alto]:st.add_vertex(p)
 st.index()
 return st.commit()
