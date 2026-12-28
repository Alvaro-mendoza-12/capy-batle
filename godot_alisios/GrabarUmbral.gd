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
 archivo.store_buffer(fx.v.to_byte_array());archivo.store_buffer(fx.c.to_byte_array())
 var hero=[]
 for h in c.jugadores:
  var b=s.actores[h.id]
  hero.append([h.p.x,c.altura(h),h.p.y,b.n.rotation.y,h.clip,h.f,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura,b.n.visible])
 var d0=c.tablero();d0.skin=0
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
 s.pruebas_ui=true;s.ui.resetear();s.ui.calidad=2
 var raiz=OS.get_cmdline_user_args()[0]
 huesos=JSON.parse_string(FileAccess.get_file_as_string(raiz+"/../../pruebas/fichas.json"))
 archivo=FileAccess.open(raiz+"/luz.bin",FileAccess.WRITE)
 matriz=FileAccess.open(raiz+"/postura.bin",FileAccess.WRITE)
 txt=FileAccess.open(raiz+"/rotulos.txt",FileAccess.WRITE)
 var c=s.c
 for sec in [100,101,102,103]:
  var j={100:3,101:3,102:4,103:5}[sec]
  var n={100:36,101:374,102:196,103:158}[sec]
  s.opcion("id"+str(j));s.opcion("practica")
  var a=c.jugadores[j]
  if sec==102:s.opcion("ventana")
  else:
   a.p=Vector2(-1003.,259.);a.dir=Vector2.RIGHT
   s.inicializar_cam();s.alto=.077;s.distancia=1.5
   if sec==101:s.opcion("reto")
   if sec==103:s.opcion("diana")
   if sec==100:s.ui.inicio=true
  var k0=s.ang;var pos=s.ui.puesto(2)
  var ini=i
  for k in n:
   var reloj=-45.
   if sec==100:
    s.ui.inicio=true
   if sec==101:
    if k==27:s.tocar(11,pos,true)
    if k==279:
     assert(a.canal==240);s.tocar(11,pos,false)
    if k==283:assert(not s.ui.concentrando)
    reloj=k-279.+26.
    if k>30 and k<245:
     var f=(k-30.)/215.
     s.arrastrar(11,pos,Vector2(.23*sin(f*TAU),-.57*sin(f*TAU)))
   if sec==102:
    if k in [26,138]:boton(6)
    if k>73 and k<=117:
     s.ang=k0+PI*smoothstep(73.,117.,k)
    s.stick=Vector2.UP*.75 if (k>=53 and k<69) or (k>=117 and k<133) or (k>=165 and k<188) else Vector2.ZERO
   if sec==103:
    if k==10:boton(1)
    if k==32:s.tocar(9,pos,true)
    if k==104:s.tocar(9,pos,false)
    reloj=k-104.+26.
   s.simular();s.acum=.999/24.;s.mostrar(1./24.)
   capturar(j,reloj,sec,k/float(n-1))
   if k%80==0:print(i," · ",sec," · ",a.acto," · ",a.canal," · ",archivo.get_position()/1000000," MB")
   if sec==102 and k in [51,74,121,164,186]:print(k," · casa ",a.enCasa," · ",a.p," · ",s.ojo.position)
  if sec==101:assert(c.eventos.any(func(e):return e[2]=="contrarrestar") and a.intensidad==240)
  if sec==102:assert(c.eventos.any(func(e):return e[2]=="entrada_ventana") and c.eventos.any(func(e):return e[2]=="salida_ventana") and not a.enCasa)
  if sec==103:assert(a.intensidad==72 and c.eventos.any(func(e):return e[2]=="bala"))
  for e in c.eventos:
   if e[2] in ["bala","preparar","especial","contrarrestar","impulso","pisada","onda","impacto_balas"]:notas.append([ini+e[0]-1,e[1],e[2],e[4]])
  s.ui.inicio=false
 archivo.close();matriz.close();txt.close()
 for k in [["pistas",pistas],["br",[tomas,[],[],c.campeon,c.fin]],["cortes",cortes],["notas",notas]]:
  var o=FileAccess.open(raiz+"/"+k[0]+".json",FileAccess.WRITE)
  o.store_string(JSON.stringify(k[1]));o.close()
 print("OK · ",i," vistas · ",notas)
 s.queue_free();await process_frame;quit()
