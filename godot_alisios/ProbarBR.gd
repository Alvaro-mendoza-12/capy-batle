extends SceneTree
const BR=preload("res://Partida.gd")
var mal=0
func verificar(verdad,msg):
 if not verdad:mal+=1;push_error(msg)
func _initialize():call_deferred("correr")
func correr():
 var c=BR.new()
 for id in 7:
  c.empezar(id)
  var a=c.jugadores[id]
  var pasos=[a.via,a.home,a.uso,a.home,a.out]
  var k=0;var dentro=false
  for f in 405:
   var delta=pasos[k]-a.p;var q=""
   if delta.length()<.16 and a.acto=="" and not a.flight:
    if k==2 and a.arma<0:q="abrir"
    else:
     k+=1
     if k>=pasos.size():break
     delta=pasos[k]-a.p
   c.paso([delta.limit_length(),delta.normalized(),q,false]);dentro=dentro or a.enCasa
  print(c.N[id]," paso ",k," distancia ",a.p.distance_to(a.out)," dentro ",dentro," arma ",a.arma," botiquines ",a.kits," escudo ",a.esc)
  verificar(k==5 and dentro and a.arma==id and a.esc==39 and a.kits==1 and a.mochila==1 and not a.enCasa,"Fallo ruta "+c.N[id])
  var dir=Vector2.RIGHT
  var full=a.carga
  for cmd in ["disparo","recargar","curar","arma","arma","especial","esquiva","salto","volar"]:
   if cmd=="curar":a.hp=30
   c.paso([Vector2.ZERO,dir,cmd,false])
   verificar((a.acto==cmd or (cmd=="volar" and a.flight)),c.N[id]+" no ejecutó "+cmd)
   for f in 48:c.paso([Vector2.ZERO,dir,"",false])
   if cmd=="curar":verificar(a.kits==0 and a.hp==73.,"salud")
   if cmd=="disparo":verificar(a.carga==full-1,"tiro")
   if cmd=="recargar":verificar(a.carga==full,"recarga")
  for step in 26500:
   c.paso([Vector2.ZERO,dir,"disparo" if step%12==0 else "",false])
   if c.fin>=0:break
  verificar(c.fin>=0 and c.activos==1 and c.campeon>=0,"sin fin manual "+str(id))
  print("Partida con jugador ",id," y seis bots · final ",snappedf(c.fin,.01)," s")
 c.empezar()
 var r=c.radio;var poderes=[];var num={};var casas=[]
 for i in 26500:
  c.paso()
  verificar(c.radio<=r+.0001,"radio");r=c.radio
  for a in c.jugadores:
   verificar(a.hp>=0 and a.hp<=100 and a.esc>=0 and a.esc<=50 and a.kits>=0 and a.carga>=0 and a.balas>=0,"estado")
   if a.enCasa and a.id not in casas:casas.append(a.id)
  if c.fin>=0:break
 for e in c.eventos:
  num[e[2]]=num.get(e[2],0)+1
  if e[2]=="especial" and e[1] not in poderes:poderes.append(e[1])
 print(num)
 verificar(num.get("baja",0)+num.get("zona",0)==6 and c.activos==1 and c.campeon>=0 and poderes.size()>0 and casas.size()==7,"partida")
 print("Fin ",c.fin," · ",c.N[c.campeon]," · ",mal," fallos, ",casas.size()," casas de inicio, ",poderes.size()," poderes.")
 quit(1 if mal else 0)
