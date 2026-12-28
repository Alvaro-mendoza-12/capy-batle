extends SceneTree
func _initialize():call_deferred("probar")
func probar():
 var c=preload("res://Partida.gd").new()
 c.empezar(3,0,true);var a=c.jugadores[3]
 var libres=0;var dobles=0;var pares=0;var hogares={};var lados=0;var ensayos=0
 var causas={};var candidatos={}
 print("Viviendas ",c.casas.size()," huecos ",c.ventanas.lista.size())
 var error=0
 for v in c.ventanas.lista:
  var cuenta=0
  var inicio=v.p+v.n*(1.70 if v.lado else 1.19)
  var dentro=v.p-v.n*1.19
  assert(c.bloqueado(v.p,.04))
  assert(c.ventanas.buscar(c,inicio,v.n)==null)
  assert(c.ventanas.buscar(c,v.p+v.n*1.85+v.n.orthogonal()*1.43,-v.n)==null)
  for ida in [true,false]:
   var p=inicio if ida else dentro
   var dir=-v.n if ida else v.n
   a.p=p;a.dir=dir;a.enCasa=not ida;a.vel=0.;a.air=0.;a.imp=Vector2.ZERO;a.acto="";a.cruce=null
   if c.bloqueado(p,.307) or c.ventanas.buscar(c,p,dir)==null:
    causas[v.clave.right(1)]=causas.get(v.clave.right(1),0)+1
    continue
   var arma=a.arma;var carga=a.carga
   c.paso([Vector2.ZERO,dir,"salto",false,false])
   assert(a.cruce!=null and a.cruce.v.clave==v.clave)
   var anterior=a.p
   for t in 26:
    c.paso([Vector2.ZERO,dir,"",false,false])
    assert(a.p.distance_to(anterior)<.32)
    anterior=a.p
    if absf((a.p-v.p).dot(v.n))<.31 and c.altura(a)-v.z<.793:
     error+=1
     if error<3:print("Altura ",v.clave," ",t," ",c.altura(a)-v.z)
   if a.enCasa!=ida or c.bloqueado(a.p,.30) or a.air!=0. or a.acto!="" or a.cruce!=null or a.arma!=arma or a.carga!=carga:
    error+=1
    if error<8:print("Final ",v.clave," ",ida," casa ",a.enCasa," pos ",a.p," muro ",c.bloqueado(a.p,.30))
   cuenta+=1;ensayos+=1
   if c.tick%300<27:
    c.pulsos.clear();c.eventos.clear()
  if cuenta>0:libres+=1
  if cuenta==2:
   dobles+=1;hogares[v.casa]=true
   if v.lado:lados+=1
   # El mismo punto de apoyo al llegar debe permitir volver si hay un giro de 180°.
   var vuelta=c.ventanas.buscar(c,a.p,-v.n)
   if vuelta!=null:pares+=1
  if cuenta==1:candidatos[v.casa]=true;print("Asimétrica ",v.clave)
 for h in c.casas:
  if not hogares.has(h[1]):print("Falta cruce doble ",h[1])
 print("Hogares ",hogares.size()," libres ",libres," ida y vuelta ",dobles," laterales ",lados," recíprocos ",pares," recorridos ",ensayos," asimétricos ",candidatos.size()," excluidos por cara ",causas," fallos ",error)
 if error>0 or hogares.size()!=383 or pares!=dobles:quit(1);return
 print("OK · Cruces, colisiones, botín equipado y altura en el umbral")
 quit()
