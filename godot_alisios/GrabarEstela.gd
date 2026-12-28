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
 var d0={seg=c.reloj,skin=0,mx=0.,my=0.,vivos=c.activos,acto=c.jugadores[j].acto}
 rotulo(j,u,sec)
 txt.store_line(JSON.stringify(s.ui.cmd))
 var off0=s.ojo.global_basis.z*4.
 var center=s.ojo.global_position-off0-Vector3(hero[j][0],hero[j][1],hero[j][2])
 var fov=rad_to_deg(2.*atan(tan(deg_to_rad(s.ojo.fov*.5))*16./9.))
 pistas.append([j,t,center.x,center.y,off0.x,off0.y,off0.z,center.z,0.,fov])
 cortes.append([i,j,"magia",c.PODER[j],sec,u])
 tomas.append([hero,4200.,off,fx.v.size(),d0])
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
 var titulos=["Pradera","Retroceso","Carrera","Ráfaga","Ventana","Espada","Corona"]
 var pasto=FileAccess.open(raiz+"/pradera.bin",FileAccess.WRITE)
 var plantas=[]
 for v in s.pradera.mallas:
  var a0=v.surface_get_arrays(0)
  var a1=[];var a2=[]
  for v1 in a0[Mesh.ARRAY_VERTEX]:a1.append([v1.x,v1.y,v1.z])
  for v2 in a0[Mesh.ARRAY_COLOR]:a2.append([v2.r,v2.g,v2.b])
  plantas.append([a1,a2])
 var ubicaciones=[Vector2(515,985),Vector2(-395,755),Vector2(-475,-605),Vector2(410,505),Vector2.ZERO,Vector2(-55,-105),Vector2(-465,695)]
 for indice in 7:
  var j=[6,1,4,2,5,0,3][indice]
  var n=[96,93,80,72,69,79,114][indice]
  var frente=Vector2.RIGHT
  s.jugador=j;s.iniciar(j,false,true,false,0)
  var a=c.jugadores[j]
  var w=[0,1,4,12,5,6,3][indice]
  a.hp=100.;a.sel=-1;a.slots=[[w,c.MAG[w],120],[-1,0,0]];c.seleccionar(a,0)
  s.equipar(j,w);s.ui.calidad=2;s.imagen()
  if indice==4:
   s.ensayar_ventana();frente=a.dir
  else:
   a.p=ubicaciones[indice];a.dir=frente
   if indice in [0,2]:a.p.x-=8.7
   s.inicializar_cam()
   s.actores[j].n.rotation.y=atan2(frente.x,frente.y)
  s.pradera.actualizar(c,a,true)
  var data=PackedFloat32Array()
  for id in s.pradera.parcelas:
   for h in s.pradera.parcelas[id].get_children():
    for k in h.get_meta("fuente"):
     var q=k[0];var co=k[1]
     for d in [q.basis.x,q.basis.y,q.basis.z,q.origin]:data.append_array([d.x,d.y,d.z])
     data.append_array([co.r,co.g,co.b,h.get_meta("tipo")])
  pasto.store_32(data.size());pasto.store_buffer(data.to_byte_array())
  var inicio=i
  var extra=191 if indice==6 else (0 if indice==4 else 6)
  for k in range(-extra,n):
   var orden="";var m=Vector2.ZERO;var correr=false;var mira=false
   match indice:
    0:
     if k<82:m=frente;correr=k>24
    1:
     if k in [7,32]:orden="disparo"
     if k==50:orden="recargar"
     if k>=40 and k<=77:m=Vector2.UP*.61
     mira=true
    2:
     if k<70:m=frente;correr=true
     if k==23:orden="salto"
    3:
     if k in [7,28,51]:orden="disparo"
     m=Vector2.DOWN*.83 if k<39 else Vector2.UP*.76;mira=true
    4:
     if k in [9,43]:orden="salto"
     if k==39:frente=-frente
    5:
     if k in [7,33]:orden="arma"
     if k==58:orden="esquiva"
     if k<40:m=frente*.66
    6:
     if k<49:orden="canalizar"
   for b in c.jugadores:s.pos_anterior[b.id]=Vector3(b.p.x,c.altura(b),b.p.y)
   c.paso([m,frente,orden,correr,mira]);s.sucesos()
   if k<0:
    if indice!=6:s.acum=.999/24.;s.mostrar(1./24.)
    continue
   s.acum=.999/24.;s.mostrar(1./24.)
   s.actores[j].n.visible=true
   var reloj=-45. if indice!=6 else float(k-49)+26.
   capturar(j,reloj,150+indice,k/float(n-1))
  for e in c.eventos:
   var momento=inicio+e[0]-extra-1
   if momento>=inicio:notas.append([momento,e[1],e[2],e[4],w])
  print(titulos[indice]," ",n," f · ",data.size()/16," plantas · ",a.p," · ",archivo.get_position()/1000000," MB")
  await process_frame
 archivo.close();matriz.close();txt.close();pasto.close()
 for k in [["pistas",pistas],["br",[tomas,[],[],3,0.]],["cortes",cortes],["notas",notas],["plantas",plantas]]:
  var o=FileAccess.open(raiz+"/"+k[0]+".json",FileAccess.WRITE)
  o.store_string(JSON.stringify(k[1]));o.close()
 print("OK · ",i," fotogramas")
 s.queue_free();await process_frame;quit()
func rotulo(j,u,sec):
 var c=s.c;var a=c.jugadores[j];var ui=s.ui
 ui.cmd=[]
 var k=sec-150
 var tin=ui.Sello.TINTA[j]
 ui.placa(38,33,242,45,"06162cda",7);ui.rect(38,38,4,35,"ffe2a8")
 ui.txt(57,63,"ALISIOS",20,"fff8e2",0.)
 ui.txt(163,62,"ESTELA",17,"8feadf",0.)
 var texto=["Pradera y viento","Disparo y recarga","Salto en carrera","Ráfaga lateral","Cruce de ventana","Corte y esquiva","Corona del ocaso"][k]
 ui.placa(38,592,353,94,"08162edf",10)
 ui.Sello.emblema(ui,j,84,638,31)
 ui.txt(133,631,c.N[j].to_upper(),24,tin,0.)
 ui.txt(133,662,texto,19,ui.blanco,0.)
 ui.placa(1080,33,160,45,"06162ccc",7)
 ui.txt(1160,63,"0%d   /   07"%(k+1),19,ui.blanco)
 ui.rect(1089,71,142,3,"43536a");ui.rect(1089,71,142*u,3,tin)
 if k in [1,3]:
  ui.placa(999,623,241,63,"06152ce0",9)
  ui.txt(1018,662,c.NOM[a.arma],21,ui.blanco,0.);ui.txt(1222,662,"%d  /  %d"%[a.carga,a.balas],19,tin,1.)
  if a.acto=="recargar":ui.rect(1016,677,207*a.f,3,tin)
