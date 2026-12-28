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
var extras
var plano_actual=0
var fotograma=0
var textos=["Gestos","Suministros","Auxilio","Último aliento","Victoria individual","Marea celeste","Sol de obsidiana","Loto del alba","Fénix carmesí","Rey del abismo","Catedral de hielo","Corona del ocaso","Victoria en escuadra"]
var largo=[138,76,129,71,94,143,145,143,145,146,166,181,121]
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
  var loc=b.n.position
  hero.append([loc.x,loc.y,loc.z,b.n.rotation.y,b.clip if b.clip>=0 else 0,h.f,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma if b.pieza.visible else -1,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura,b.n.visible])
 var d0={seg=c.reloj,skin=0,mx=0.,my=0.,vivos=c.activos,acto=c.jugadores[j].acto}
 rotulo(j,u,sec)
 txt.store_line(JSON.stringify(s.ui.cmd))
 var off0=s.ojo.global_basis.z*4.
 var center=s.ojo.global_position-off0-Vector3(hero[j][0],hero[j][1],hero[j][2])
 var fov=rad_to_deg(2.*atan(tan(deg_to_rad(s.ojo.fov*.5))*16./9.))
 pistas.append([j,t,center.x,center.y,off0.x,off0.y,off0.z,center.z,0.,fov])
 cortes.append([i,j,"magia",c.PODER[j],sec,u])
 tomas.append([hero,4200.,off,fx.v.size(),d0])
 matriz.store_buffer(datos_huesos(j))
 for otro in 7:
  if otro!=j and s.actores[otro].n.visible:extras.store_buffer(datos_huesos(otro))
 i+=1
func datos_huesos(j):
 var sk=s.actores[j].sk
 var m=PackedFloat32Array()
 for nom in huesos[j].bones:
  var ib=sk.find_bone(nom)
  assert(ib>=0)
  var q=sk.get_bone_global_pose(ib)*sk.get_bone_global_rest(ib).affine_inverse()
  for v in [q.basis.x,q.basis.y,q.basis.z,q.origin]:m.append_array([v.x,v.y,v.z,0.])
  m[m.size()-1]=1.
 return m.to_byte_array()
func run():
 s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true;s.rodando=true;s.ui.resetear();s.ui.calidad=2
 var raiz=OS.get_cmdline_user_args()[0]
 huesos=JSON.parse_string(FileAccess.get_file_as_string(raiz+"/../../pruebas/fichas.json"))
 archivo=FileAccess.open(raiz+"/luz.bin",FileAccess.WRITE)
 extras=FileAccess.open(raiz+"/extras.bin",FileAccess.WRITE)
 matriz=FileAccess.open(raiz+"/postura.bin",FileAccess.WRITE)
 txt=FileAccess.open(raiz+"/rotulos.txt",FileAccess.WRITE)
 var c=s.c
 var titulos=["Pradera","Retroceso","Carrera","Ráfaga","Ventana","Espada","Corona"]
 var pasto=FileAccess.open(raiz+"/pradera.bin",FileAccess.WRITE)
 var plantas=[]
 for v in s.pradera.mallas:
  var a0=v.surface_get_arrays(0)
  var a1=[];var a2=[]
  for v1 in a0[Mesh.ARRAY_VERTEX]:a1.append([v1.x,v1.y,v1.z])
  for v2 in a0[Mesh.ARRAY_COLOR]:a2.append([v2.r,v2.g,v2.b])
  plantas.append([a1,a2])
 var lugares=[Vector2(515,985),Vector2(-475,-605),Vector2(515,985),Vector2(515,985),Vector2(515,985),Vector2(-55,-105),Vector2(-465,695),Vector2(-475,-605),Vector2(515,985),Vector2(-55,-105),Vector2(515,985),Vector2(-465,695),Vector2(515,985)]
 for indice in largo.size():
  plano_actual=indice
  var j=[4,1,4,2,0,0,1,4,5,6,2,3,0][indice]
  var n=largo[indice];var grupo=4 if indice==12 else 2 if indice==2 else 1
  if indice==8:lugares[indice]=Vector2(-55,-105)
  var magia=indice>=5 and indice<=11
  var podio=indice in [4,12]
  var inicio=i
  s.jugador=j;s.iniciar(j,false,false,false,1,7,grupo)
  var a=c.jugadores[j];var o=lugares[indice]
  c.practica=true
  for h in c.jugadores:
   h.flight=false;h.paso=5;h.vivo=false;h.muerte=-50.;h.acto="";h.air=0.;h.canal=0
   h.p=o+Vector2(140+h.id*4,180)
  c.activos=1;a.p=o;a.vivo=true;a.muerte=0.;a.dir=Vector2.RIGHT;a.kits=2
  var amigo=c.jugadores[(j+1)%7]
  var malo=c.jugadores[6]
  if indice==0:
   s.fiesta.ruedas[j]=[0,1,2,3,4,5,6,7]
  if indice in [1,2,10]:
   amigo.vivo=true;amigo.p=o+Vector2.RIGHT*(5. if indice==10 else 2.02);c.activos=2
   amigo.dir=Vector2.LEFT;c.blanco_practica=amigo.id
  if indice==3:
   malo.vivo=true;c.activos=2;malo.p=o+Vector2.RIGHT*9.;c.blanco_practica=6
   a.sel=-1;a.slots=[[2,c.MAG[2],95],[-1,0,0]];c.seleccionar(a,0)
  if podio:
   for h in c.jugadores:
    if h.grupo==a.grupo:h.vivo=true;h.p=o
   malo.vivo=true;c.activos=grupo+1;c.golpe(a,malo,320.,"filo")
   s.es=true
  for h in c.jugadores:s.actores[h.id].n.rotation.y=atan2(h.dir.x,h.dir.y)
  s.inicializar_cam();s.pradera.actualizar(c,a,true)
  var data=PackedFloat32Array()
  for id in s.pradera.parcelas:
   for h in s.pradera.parcelas[id].get_children():
    for k in h.get_meta("fuente"):
     var q=k[0];var co=k[1]
     for d in [q.basis.x,q.basis.y,q.basis.z,q.origin]:data.append_array([d.x,d.y,d.z])
     data.append_array([co.r,co.g,co.b,h.get_meta("tipo")])
  pasto.store_32(data.size());pasto.store_buffer(data.to_byte_array())
  var extra=218 if magia else 0
  for k in range(-extra,n):
   var orden=""
   var dir=Vector2.RIGHT
   if indice==0:
    if k==28:a.emote=0;orden="gesto"
    if k==85:a.emote=2;orden="gesto"
   if indice==1:
    if k==6:s.arrastre.soltar(c,a,"kits")
    if k==48:c.recurso(amigo);assert(amigo.kits==1)
   if indice==2:
    if k==6:
     c.blanco_practica=-1;c.golpe(malo,amigo,400.,"filo");assert(amigo.caido)
    if k==28:orden="abrir"
    if k>=99:c.blanco_practica=amigo.id
    if k==102:assert(not amigo.caido)
   if indice==3 and k==15:c.golpe(malo,a,400.,"filo")
   if magia and k<22:orden="canalizar"
   for h in c.jugadores:s.pos_anterior[h.id]=Vector3(h.p.x,c.altura(h),h.p.y)
   c.paso([Vector2.ZERO,dir,orden,false,false]);s.sucesos()
   if k<0:continue

   s.acum=.999/24.;s.mostrar(1./24.)
   fotograma=k
   capturar(j,k+4. if magia else -45.,150+indice,k/float(n-1))
  for e in c.eventos:
   var cuando=inicio+e[0]-extra-1
   if cuando>=inicio and cuando<i:notas.append([cuando,e[1],e[2],e[4],0])
  print(indice," ",textos[indice]," · ",n," f · total ",i," · ",archivo.get_position()/1000000," MB")
  await process_frame
 extras.close()
 archivo.close();matriz.close();txt.close();pasto.close()
 for k in [["pistas",pistas],["br",[tomas,[],[],3,0.]],["cortes",cortes],["notas",notas],["plantas",plantas]]:
  var o=FileAccess.open(raiz+"/"+k[0]+".json",FileAccess.WRITE)
  o.store_string(JSON.stringify(k[1]));o.close()
 print("OK · ",i," fotogramas")
 s.queue_free();await process_frame;quit()
func rotulo(j,u,sec):
 var ui=s.ui;var c=s.c;var a=c.jugadores[j];var k=plano_actual;var t=fotograma
 if k==0 and t<28:s.fiesta.pintar(ui,a);return
 if k==3 and not a.vivo:return
 if k in [4,12]:return
 ui.cmd=[]
 var ac=ui.Sello.TINTA[j]
 ui.placa(33,29,261,47,"04172ee0",9);ui.rect(40,35,4,35,ac)
 ui.txt(62,60,"ALISIOS",20,"fff8e2",0.);ui.txt(170,60,"ECLIPSE",17,ui.agua,0.)
 var subtitulo=["Rueda de ocho gestos","Entrega de botiquín","Rescate en pareja","Vista del jugador"][k] if k<4 else textos[k]
 ui.placa(34,591,371,95,"04172ee0",12)
 ui.Sello.emblema(ui,j,86,638,32)
 ui.txt(136,630,c.N[j].to_upper(),23,ac,0.);ui.txt(136,661,subtitulo,20,ui.blanco,0.)
 if k==1:
  ui.atlas(1034,127,151);s.marcas_botin(a,Vector2(1109.5,202.5))
  ui.placa(898,540,338,49,"04172ee0")
  ui.txt(1067,571,"En el suelo" if t>=6 and t<48 else ("Numa lo recogió" if t>=48 else "Botiquín"),19,ui.agua)
  ui.placa(900,605,333,66,"04172ee0");ui.txt(1065,646,"Rolo   %d       +       Numa   %d"%[a.kits,c.jugadores[2].kits],21,ui.blanco)
 if k==2 and t>=6:
  ui.placa(864,605,365,68,"04172ee0")
  ui.txt(1046,641,"Yuna derribada" if t<28 else ("Reanimando   %.1f s"%(3.-a.auxilio) if c.jugadores[5].caido else "Yuna vuelve al combate"),21,ui.agua)
  ui.rect(880,656,330*clampf((t-28)/72.,0.,1.),5,"76ffbe")
 if k in [5,6,7,8,9,10,11]:
  ui.placa(946,33,292,63,"05162ada",9)
  var leyenda="2800 m²    ·    "+ui.tiempo(ceili(a.cd))
  if t<22:leyenda="%d m²   /   %.1f s"%[roundi(c.Pulso.superficie(a.canal)),float(a.canal)/24.0]
  if j==3 and t>=83 and t<111:leyenda="Onda visual   ·   720 m"
  ui.txt(1092,62,leyenda,20,ui.blanco)
  if t<22:ui.rect(960,80,262*minf((218.+t)/240.,1.),4,ac)
  else:
   ui.rect(960,80,262,4,"2f485e");ui.rect(960,80,262*clampf((t-22)/36.,0.,1.),4,ac)
