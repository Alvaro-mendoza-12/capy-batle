extends RefCounted
# La cámara del observador puede buscar un lateral libre sin girar la mira de quien juega.
var lado=0.
var conservar=0
func libre(c,inicio,dir,dist):
 for i in range(1,ceili(dist/.16)+1):
  var p=inicio-dir*i*.16
  var plano=Vector2(p.x,p.z)
  if c.bloqueado(plano,.15,false,"",p.y,true) or p.y<c.suelo(plano)+.22:return maxf(.095,i*.16-.23)
 return dist
func encuadrar(c,base,offset,radio,deseado):
 if radio>2.84 and conservar<c.tick:
  lado=0.;return [offset,radio]
 if lado==0. and radio>1.82:return [offset,radio]
 if lado!=0.:
  var ang=offset.rotated(Vector3.UP,lado)
  var ancho=libre(c,base,ang,deseado)
  if ancho>1.83 and (c.tick<conservar or radio<2.4):return [ang,ancho]
 var mejor=radio;var nuevo=0.
 for i in [1,-1,2,-2,3,-3,4,-4,5,-5,6]:
  var salida=offset.rotated(Vector3.UP,i*PI/6.)
  var largo=libre(c,base,salida,deseado)
  if largo>mejor+.13:
   mejor=largo;nuevo=i*PI/6.
   if mejor>=deseado-.035:break
 lado=nuevo;conservar=c.tick+17
 return [offset.rotated(Vector3.UP,lado),mejor]
