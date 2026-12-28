extends SceneTree
# Repetición determinista. El estado, la cámara, las mallas de efectos y los huesos se leen de la partida.
var s
var archivo
var matriz
var txt
var notas=[]
var tomas=[]
var cortes=[]
var pistas=[]
var huesos
var i=0
func _initialize():call_deferred("run")
func boton(k):
 var p=s.ui.puesto(k);s.tocar(8,p,true);s.tocar(8,p,false)
func capturar(j,t,sec,u):
 var c=s.c;var fx=s.fx;var actor=s.actores[j]
 var off=archivo.get_position()
 var plano=fx.v.to_byte_array()
 plano.append_array(fx.c.to_byte_array())
 var z=plano.compress(FileAccess.COMPRESSION_ZSTD)
 archivo.store_32(z.size());archivo.store_buffer(z)
 var hero=[]
 for h in c.jugadores:
  var b=s.actores[h.id]
  hero.append([h.p.x,c.altura(h),h.p.y,b.n.rotation.y,h.clip,h.f,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura,b.n.visible])
 var d0={seg=c.reloj,skin=0,mx=c.centro.x,my=c.centro.y,vivos=c.activos,acto=c.jugadores[j].acto}
 rotulo(j,u)
 txt.store_line(JSON.stringify(s.ui.cmd))
 var off0=s.ojo.global_basis.z*4.
 var center=s.ojo.global_position-off0-Vector3(hero[j][0],hero[j][1],hero[j][2])
 var fov=rad_to_deg(2.*atan(tan(deg_to_rad(s.ojo.fov*.5))*16./9.))
 pistas.append([j,t,center.x,center.y,off0.x,off0.y,off0.z,center.z,0.,fov])
 cortes.append([i,j,"magia",c.PODER[j],sec,u])
 tomas.append([hero,c.radio,off,fx.v.size(),d0])
 var sk=actor.sk
 var m=PackedFloat32Array()
 for nom in huesos[j].bones:
  var ib=sk.find_bone(nom)
  assert(ib>=0)
  var q=sk.get_bone_global_pose(ib)*sk.get_bone_global_rest(ib).affine_inverse()
  for v in [q.basis.x,q.basis.y,q.basis.z,q.origin]:m.append_array([v.x,v.y,v.z,0.])
  m[m.size()-1]=1.
 matriz.store_buffer(m.to_byte_array());i+=1
func run():
 s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true;s.rodando=true;s.ui.resetear();s.ui.calidad=2
 var raiz=OS.get_cmdline_user_args()[0]
 huesos=JSON.parse_string(FileAccess.get_file_as_string(raiz+"/../../pruebas/fichas.json"))
 archivo=FileAccess.open(raiz+"/luz.bin",FileAccess.WRITE)
 matriz=FileAccess.open(raiz+"/postura.bin",FileAccess.WRITE)
 txt=FileAccess.open(raiz+"/rotulos.txt",FileAccess.WRITE)
 var c=s.c
 s.iniciar(-1,false,false,true,1);s.anclado=true
 var orden=[[1,1],[101,0],[184,1],[262,6],[337,5],[391,3],[469,4],[541,2],[600,5],[660,0],[723,3],[830,1],[914,4],[973,3],[1102,0],[1158,3],[1224,3]]
 var ind=-1
 for f in range(1,1296):
  if ind+1<orden.size() and f==orden[ind+1][0]:
   ind+=1;s.piloto=orden[ind][1];s.inicializar_cam()
   s.alto=.16 if f>1 else .52;s.distancia=1.17
  var j=orden[ind][1]
  s.simular()
  var a=c.jugadores[j]
  s.piloto=j
  s.acum=.999/24.;s.mostrar(1./24.)
  var reloj=(c.reloj-a.ult)*24.+8. if c.reloj-a.ult<3.3 else (-8.+28.*minf(1.,a.canal/64.) if a.canal else -45.)
  var hasta=orden[ind+1][0] if ind+1<orden.size() else 1296
  var u=(f-orden[ind][0])/float(hasta-orden[ind][0])
  capturar(j,reloj,120+ind,u)
  if f%72==0:print(f," ",archivo.get_position()/1000000," MB · ",c.activos," vivos")
 for e in c.eventos:
  if e[2] in ["bala","preparar","especial","contrarrestar","impulso","pisada","onda","impacto_balas","campo","baja","victoria","salud","botin","recargar","bloqueo","arma","aterrizar","impacto_filo","esquiva","cobertura","entrada_ventana","salida_ventana"]:notas.append([e[0]-1,e[1],e[2],e[4],e[3]])
 archivo.close();matriz.close();txt.close()
 for k in [["pistas",pistas],["br",[tomas,[],[],c.campeon,c.fin]],["cortes",cortes],["notas",notas]]:
  var o=FileAccess.open(raiz+"/"+k[0]+".json",FileAccess.WRITE)
  o.store_string(JSON.stringify(k[1]));o.close()
 print("OK · ",i," vistas · ",c.fin," · ",c.campeon)
 s.queue_free();await process_frame;quit()
func rotulo(j,u):
 var c=s.c;var a=c.jugadores[j];var ui=s.ui
 ui.cmd=[]
 ui.placa(39,32,248,50,"06152cdf",9);ui.rect(39,40,4,34,ui.oro)
 ui.txt(59,64,"CERCO",22,ui.oro,0.);ui.txt(153,64,"Puerto Brisa",17,ui.blanco,0.)
 ui.placa(951,32,288,50,"06152cdf",9)
 ui.txt(1002,64,ui.tiempo(floorf(minf(c.reloj,c.fin if c.fin>0 else c.reloj))),19,ui.blanco)
 for k in 7:
  var h=c.jugadores[k];var x=1061+k*26
  ui.cir(x,57,8,ui.tonos[k] if h.vivo else "465066")
  if j==k:ui.cir(x,57,11,ui.blanco,1.7)
  if not h.vivo:ui.li(x-6,51,x+6,63,"8999ae",2)
 if c.fin>=0:
  ui.placa(422,558,436,121,"07172feb",14);ui.rect(462,558,356,3,ui.oro)
  ui.txt(640,594,"VICTORIA    /    1 DE 7",19,ui.oro)
  ui.txt(640,650,c.N[c.campeon].to_upper(),49)
  return
 var estado="Explorando"
 if a.flight:estado="Descenso"
 elif a.cruce!=null:estado="Salto de ventana"
 elif a.acto=="abrir":estado="Abriendo cofre"
 elif a.acto=="recargar":estado="Recargando"
 elif a.acto=="curar":estado="Botiquín"
 elif a.ia.retiro!=null:estado="Cobertura"
 elif a.canal>0 or c.reloj-a.ult<2.8:estado=c.PODER[j]
 elif a.objetivo>=0:estado="Contra "+c.N[a.objetivo]
 elif a.ia.memoria!=c.NADA:estado="En persecución"
 elif a.enCasa:estado="Buscando equipo"
 ui.placa(40,588,343,96,"05162de2",13)
 ui.Sello.emblema(ui,j,86,636,33)
 ui.txt(134,622,c.N[j].to_upper(),23,ui.blanco,0.)
 ui.txt(134,647,estado,17,ui.tonos[j],0.)
 ui.txt(358,622,str(ceili(a.hp))+" PV",16,ui.blanco,1.)
 ui.rect(134,658,224,7,"334763");ui.rect(134,658,2.24*a.hp,7,"64edb0");ui.rect(134,668,4.48*a.esc,3,ui.agua)
 var linea=0
 for aviso in c.feed:
  if aviso[0]>c.reloj:
   ui.placa(819,98+linea*39,420,34,"06152cdd",6);ui.txt(1225,121+linea*39,aviso[1],17,ui.blanco,1.);linea+=1
 ui.placa(1000,640,239,44,"07172fcc",9)
 ui.cir(1027,662,10,ui.agua,2.);ui.cir(1027,662,5,ui.agua,1.5)
 ui.txt(1048,669,"Zona  %d    /    %d m"%[c.fase,roundi(c.radio)],19,ui.blanco,0.)
