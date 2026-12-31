extends RefCounted
# Índice independiente de la rotación de las casas. Las fachadas apuntan hacia fuera.
var lista=[]
var celdas={}

var fachadas={}
func insertar(pos,normal,casa,parte,lateral,z):
 var clave=casa.id+"_"+str(parte)
 var v={p=pos,n=normal,casa=casa.id,lado=lateral,z=z,clave=clave,semi=.722 if not lateral else 1.12,escalera=lateral and parte==4 and casa.levels>1}
 lista.append(v);fachadas[clave]=v
 var k=Vector2i((pos/6.).floor())
 for i in range(-1,2):
  for j in range(-1,2):
   var cel=k+Vector2i(i,j)
   if not celdas.has(cel):celdas[cel]=[]
   celdas[cel].append(v)
func incluir(h,z):
 var centro=Vector2(h.x,-h.y)
 var x=Vector2.RIGHT.rotated(-h.a);var y=x.orthogonal()
 for j in [-1,1]:
  for s in [-1,1]:
   insertar(centro+y*(j*h.d)+x*(s*(h.w+1.32)*.5),y*j,h,(2 if j>0 else 0)+(1 if s>0 else 0),false,z)
  insertar(centro+x*(j*h.w),x*j,h,4 if j<0 else 5,true,z)
func etiqueta(o,p,w):
 if not o.modelo.begins_with("Casa_") or o.casa=="":return ""
 var seto=absf(w.x-.50)<.01 and absf(w.y-3.67)<.03
 if not seto and absf(float(o.altura)-2.85)>.01:return ""
 for n in range(4 if seto else 0,6):
  var clave=o.casa+"_"+str(n)
  var v=fachadas.get(clave)
  if v!=null and p.distance_squared_to(v.p+v.n*(.51 if seto else 0.))<.001:return clave
 return ""
func proximas(p):
 return celdas.get(Vector2i((p/6.).floor()),[])
func hueco(p,y,clave,radio=0.):
 var v=fachadas.get(clave)
 if v==null:return false
 return y>v.z+.91+radio and y<v.z+2.78-radio and absf((p-v.p).cross(v.n))<v.semi-maxf(.16,radio)
# Cada trayectoria atraviesa UNA sola fachada. El resto de las colisiones permanece.
func buscar(c,p,rumbo):
 if rumbo.length_squared()<.16:return null
 var r=rumbo.normalized()
 for v in proximas(p):
  if v.escalera:continue
  var delta=p-v.p;var normal=delta.dot(v.n)
  var dist=absf(normal)
  if dist<.42 or dist>2.36:continue
  var dir=v.n if normal<0 else -v.n
  if dir.dot(r)<.70:continue
  var cruz=delta.cross(v.n);var proyectado=cruz+dist*r.cross(v.n)/dir.dot(r)
  if absf(cruz)>v.semi+.13 or absf(proyectado)>v.semi+.12:continue
  var fin=v.p+dir*(1.7 if normal<0 and v.lado else 1.19)
  if c.bloqueado(fin,.34) or absf(c.suelo(fin)-v.z)>.34:continue
  var libre=true
  for i in range(1,17):
   var t=i/16.
   var q=p.lerp(v.p,t*2.) if t<.5 else v.p.lerp(fin,t*2.-1.)
   if c.bloqueado(q,.306,false,v.clave) or absf(c.suelo(q)-v.z)>.37:
    libre=false;break
  if not libre:continue
  for b in c.jugadores:
   if b.vivo and not b.flight and b.p.distance_to(fin)<.61:libre=false;break
  if libre:return {v=v,dir=dir,fin=fin,entrada=normal>0,inicio=p}
 return null
func avanzar(c,a):
 var b=a.cruce;var v=b.v;var k=a.paso_salto
 var t=clampf((k-2.)/21.,0.,1.)
 var f=t*t*(3.-2.*t)
 var origen=a.p
 var a0=b.inicio-v.p;var largo=-a0.dot(b.dir)
 var x=lerpf(-largo,(b.fin-v.p).dot(b.dir),f)
 var costado=a0+b.dir*largo
 a.p=v.p+b.dir*x+costado*(1.-smoothstep(.0,.39,t))
 var alto=smoothstep(.035,.326,t)*(1.-smoothstep(.717,1.,t))
 # Cruzar por encima del alféizar y recuperar apoyo en el suelo local.
 a.air=maxf(.0,(v.z+.978-c.suelo(a.p)-(.11 if a.enCasa else .05))*alto)
 a.vel=a.p.distance_to(origen)/c.DT
 a.dir=b.dir
 if k==3:
  c.fx(a,"impulso",a.p,.31);c.registrar(a,"impulso")
 if k==23:
  a.p=b.fin;a.air=0.
  c.fx(a,"pisada",a.p,.38);c.registrar(a,"pisada");c.registrar(a,"entrada_ventana" if b.entrada else "salida_ventana")
 if k>=c.FIN_SALTO:
  a.cruce=null;a.air=0.;a.imp=Vector2.ZERO
