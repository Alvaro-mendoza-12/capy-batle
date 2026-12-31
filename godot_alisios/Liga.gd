extends RefCounted
# Los dorsales identifican jugadores. La apariencia y la técnica se repiten cada siete dorsales.
const SANGRADO=20.
const RESCATE=3.
const CAMARA=2.35
var miembros={}
var caidos={}
var ganadores=[]
var usados={}
var celdas={}
var mayor=0
var total=7
var tam=1
func iniciar(n,m):
 total=n;tam=m;miembros.clear();caidos.clear();ganadores.clear();usados.clear();celdas.clear();mayor=0
func preparar(c,a):
 var g=floori(a.id/float(tam))
 a.merge({tipo=a.id%7,grupo=g,caido=false,caida=-100.,vence=0.,autor=-1,salvando=-1,auxilio=0.,revivido=-100.,hielo=0.,emote=0,previo=false,derrota=false})
 if not miembros.has(g):miembros[g]=[]
 miembros[g].append(a.id)
 if total<=7:return
 var v=(g+c.semilla)%c.mapa.towns.size()
 var pueblo=c.mapa.towns[v];var casas=pueblo.homes
 var base=posmod(floori(g/8.)*tam+int(c.semilla)*3+v*5,casas.size())
 var centro=Vector2(casas[base].x,-casas[base].y)
 var mejor=INF;var casa=null;var salida;var via
 for h in casas:
  if usados.has(h.id):continue
  var lugar=Vector2(h.x,-h.y);var coste=lugar.distance_squared_to(centro)
  if coste>=mejor:continue
  for puerta in h.puertas:
   var q=Vector2(puerta[0],-puerta[1]);var d=(q-lugar).normalized();var p=q+d*4.5
   if c.bloqueado(p,.57) or not c.vera(lugar,p):continue
   if c.jugadores.any(func(b):return b.p.distance_squared_to(p)<6.25):continue
   casa=h;via=q;salida=p;mejor=coste;break
 assert(casa!=null,"Faltan puntos de inicio seguros")
 a.home=Vector2(casa.x,-casa.y);a.uso=Vector2(casa.use[0],-casa.use[1])
 a.p=salida;a.via=via;a.out=salida;a.dir=(via-salida).normalized()
 a.base=pueblo.z;a.villa=v;a.nombre=casa.id;usados[casa.id]=true
func nombre(c,i):
 return c.N[i%7]+(" · %02d"%(i+1) if total>7 else "")
func cerca(c,a):
 if tam==1 or caidos.is_empty():return null
 var mejor=INF;var dst=null
 for j in miembros[a.grupo]:
  if not caidos.has(j):continue
  var b=c.jugadores[j];var d=b.p.distance_squared_to(a.p)
  if d<mejor and d<=5.76 and c.vera(a.p,b.p):mejor=d;dst=b
 return dst
func limpiar(a):
 a.acto="";a.cruce=null;a.canal=0;a.flight=false;a.air=0.;a.hielo=0.;a.vel=0.;a.imp=Vector2.ZERO;a.sprint=false
 a.salvando=-1;a.auxilio=0.;a.burn=0.;a.objetivo=-1;a.pendiente=-2;a.mirando=false
func perder(c,a,b,tag):
 var autor=a.id if a!=null and tag!="zona" else -1
 var sigue=false
 for j in miembros[b.grupo]:
  if j!=b.id and c.jugadores[j].vivo and not c.jugadores[j].caido:sigue=true;break
 if sigue and not b.caido:
  limpiar(b);b.caido=true;b.caida=c.reloj;b.vence=c.reloj+SANGRADO;b.hp=34.;b.esc=0.;b.postura=2;b.autor=autor
  caidos[b.id]=true;b.f=0.;b.clip=14;c.registrar(b,"derribo",autor)
  c.fx(b,"caida",b.p,1.2);c.feed.push_front([c.reloj+3.,nombre(c,b.id)+" necesita ayuda"])
  if c.feed.size()>3:c.feed.pop_back()
  return
 if autor<0:autor=b.autor
 eliminar(c,b,autor,tag)
 if not sigue:
  for i in miembros[b.grupo]:
   var otro=c.jugadores[i]
   if otro.vivo and otro.caido:eliminar(c,otro,otro.autor,"equipo")
 var grupo=-1;var rey=-1
 for h in c.jugadores:
  if not h.vivo or h.caido:continue
  if grupo<0:grupo=h.grupo;rey=h.id
  elif grupo!=h.grupo:return
 if rey<0:return
 c.fin=c.reloj;c.campeon=rey
 for i in miembros[grupo]:
  var h=c.jugadores[i]
  ganadores.append(i)
  if h.vivo and h.caido:h.caido=false;h.hp=1.;caidos.erase(i)
  limpiar(h);h.postura=0;c.registrar(h,"victoria")
func eliminar(c,b,autor,tag):
 if not b.vivo:return
 b.previo=b.caido;limpiar(b);b.caido=false;b.postura=0;caidos.erase(b.id)
 b.autor=autor;b.causa="Tormenta"
 b.hp=0.;b.vivo=false;b.muerte=c.reloj;b.clip=14;b.f=0.;c.activos-=1
 if autor>=0:
  var a=c.jugadores[autor]
  var causa="Puños" if tag=="libre" else c.NOM[a.arma] if tag=="balas" and a.arma>=0 else c.Arsenal.BASE[a.tipo] if tag=="filo" else c.PODER[a.tipo] if tag in ["poder","fuego"] else "Derribo"
  b.causa=causa
  a.bajas+=1;c.nota=nombre(c,autor)+" eliminó a "+nombre(c,b.id)+"  ·  "+causa;c.registrar(a,"baja",b.id)
 else:c.nota=nombre(c,b.id)+" cayó en la tormenta";c.registrar(b,"zona")
 c.feed.push_front([c.reloj+4.2,c.nota])
 if c.feed.size()>3:c.feed.pop_back()
 c.nota_hasta=c.reloj+3.;c.fx(b,"ko",b.p,2.23)
 c.guardar(b)
 var j=b.sel if b.sel>=0 else b.reciente;var obj=b.slots[j]
 c.drops.append([b.p,"D"+str(b.id),b.p,obj[0],b.kits,obj[2],obj.duplicate(),true])
 if b.slots[1-j][0]>=0:c.soltar(b.p,b.slots[1-j])
func auxilio(c,a,orden):
 if a.caido:
  if c.reloj>=a.vence:perder(c,null,a,"tiempo")
  elif c.reloj-a.caida>.85 and a.id==c.manual and orden.size()>0:
   var d=orden[0].limit_length()
   if d.length()>.05:a.dir=d.normalized()
   c.avanzar_pie(a,d*.58,c.DT)
  return true
 if a.salvando>=0:
  var b=c.jugadores[a.salvando]
  if not b.caido or a.ultimo>c.reloj-a.auxilio-c.DT*.5 or a.p.distance_to(b.p)>2.4 or not c.vera(a.p,b.p) or (a.id==c.manual and (orden[0].length()>.18 or orden[2] not in ["","abrir"])):
   a.salvando=-1;a.auxilio=0.;return false
  a.auxilio+=c.DT;a.vel=0.
  if a.auxilio>=RESCATE-.00001:
   b.caido=false;b.hp=40.;b.postura=0;b.imm=1.4;b.revivido=c.reloj;b.autor=-1;b.paso=5
   caidos.erase(b.id);a.salvando=-1;a.auxilio=0.;c.registrar(a,"rescate",b.id);c.fx(b,"rescate",b.p,1.21)
  return true
 if caidos.is_empty() or a.flight or a.acto!="" or a.canal>0:return false
 if a.id==c.manual and orden[2]!="abrir":return false
 var b=cerca(c,a)
 if b!=null:
  a.salvando=b.id;a.auxilio=0.;a.dir=(b.p-a.p).normalized();a.vel=0.;c.registrar(a,"auxilio",b.id);return true
 if a.id!=c.manual and a.ultimo<c.reloj-1.7:
  for j in miembros[a.grupo]:
   var h=c.jugadores[j]
   if h.caido and a.p.distance_to(h.p)<23. and c.vera(a.p,h.p):
    a.dir=(h.p-a.p).normalized();a.sprint=true;c.avance(a,a.dir,c.DT);return true
 return false
func agrupar(c):
 celdas.clear()
 for a in c.jugadores:
  if not a.vivo or a.flight:continue
  var id=Vector2i((a.p/6.).floor())
  if not celdas.has(id):celdas[id]=[]
  celdas[id].append(a)
func vecinos(a):
 var lista=[];var celda=Vector2i((a.p/6.).floor())
 for x in range(celda.x-1,celda.x+2):
  for y in range(celda.y-1,celda.y+2):
   var k=Vector2i(x,y)
   if celdas.has(k):lista.append_array(celdas[k])
 return lista
