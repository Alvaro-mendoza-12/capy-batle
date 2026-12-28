extends SceneTree
func _initialize():call_deferred("test")
func test():
 var c=preload("res://Partida.gd").new()
 var args=OS.get_cmdline_user_args()
 var n=int(args[0]) if args else 60
 var tam=int(args[1]) if args.size()>1 else 4
 c.empezar(-1,2,false,false,n,tam)
 var ini=Time.get_ticks_usec()
 var maximo=0;var media=0.;var pasos=0;var r=0
 var registro={}
 var fotos=[]
 assert(c.liga.usados.size()==n)
 for a in c.jugadores:
  assert(a.p.is_finite() and not c.bloqueado(a.p))
  assert(a.grupo==floori(a.id/float(tam)))
 print("Inicio ",n," participantes en equipos de ",tam," · ",c.liga.usados.size()," casas distintas")
 for k in 26500:
  var t=Time.get_ticks_usec();c.paso()
  var u=Time.get_ticks_usec()-t
  maximo=maxi(maximo,u);media+=u;pasos+=1
  if args.size()>2 and (k%24==0 or c.fin>=0.):
   var el=[]
   for a in c.jugadores:el.append([roundi(a.p.x),roundi(a.p.y),roundi(a.hp),a.arma,0 if not a.vivo else (2 if a.caido else 1),a.bajas])
   fotos.append([snappedf(c.reloj,.01),roundi(c.centro.x),roundi(c.centro.y),roundi(c.radio),el])
  while r<c.eventos.size():
   var e=c.eventos[r];r+=1
   if e[2].begins_with("impacto_"):assert(c.jugadores[e[1]].grupo!=c.jugadores[e[3]].grupo)
   registro[e[2]]=registro.get(e[2],0)+1
  if k%1200==0 or k==250 or c.fin>=0.:
   assert(c.activos==c.jugadores.filter(func(a):return a.vivo).size())
   for a in c.jugadores:assert(a.p.is_finite() and a.hp>=0. and a.hp<=100.)
   print("t ",snappedf(c.reloj,.1)," · vivos ",c.activos," · armados ",c.jugadores.filter(func(a):return a.arma>=0).size()," · tiempo de prueba ",snappedf((Time.get_ticks_usec()-ini)/1e6,.1))
  if c.fin>=0.:break
 print(registro)
 assert(c.fin>0 and c.liga.ganadores.size()==tam and c.activos>0 and c.activos<=tam)
 for a in c.jugadores:
  if a.vivo:assert(a.id in c.liga.ganadores)
 if args.size()>2:
  var file=FileAccess.open(args[2],FileAccess.WRITE)
  file.store_string(JSON.stringify([fotos,c.eventos.filter(func(e):return e[2] in ["baja","derribo","rescate","victoria","onda","zona"]),c.liga.ganadores,c.N,c.NOM]))
  file.close()
 print("OK · ganadores ",c.liga.ganadores," · pasos ",pasos," · media ",snappedf(media/pasos/1000.,.001)," ms · máximo ",maximo/1000.," ms")
 quit()
