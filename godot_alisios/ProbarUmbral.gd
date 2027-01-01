extends SceneTree
func _initialize():call_deferred("prueba")
func tocar(s,id,p,b,c=false):
 var e=InputEventScreenTouch.new();e.index=id;e.position=s.ui.get_global_transform()*p;e.pressed=b;e.canceled=c;s._input(e)
func prueba():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false);await process_frame
 s.pruebas_ui=true
 var u=s.ui;u.resetear()
 var muestras=[];var caras=[];var saltos=0
 var o=OS.get_cmdline_user_args()
 for i in 7:
  s.opcion("id"+str(i));s.opcion("practica")
  for perfil in 3:
   u.aplicar_diseno(u.fabrica(perfil));s.opcion("restaurar")
   var a=s.c.jugadores[i]
   var p=u.puesto(2);var arm=a.arma
   var inicio=a.p;var j=u.puesto(0)
   assert(u.tocar(p)==2 and u.tocar(j)==0)
   if perfil==0:
    u.cmd=[];u.icon(2,70,70,45);var forma=hash(u.cmd)
    assert(not forma in caras);caras.append(forma);s.rotular()
   tocar(s,2,j,true);s.arrastrar(2,j+Vector2.UP*48,Vector2.UP*48)
   tocar(s,5,p,true)
   assert(u.concentrando and u.partes.is_empty() and s.stick==Vector2.ZERO)
   assert(u.cmd.any(func(b):return b[0]==1 and b[3]=="0"))
   for k in u.puntos.size():
    if k==2:continue
    assert(u.tocar(u.puesto(k))=="nada")
    tocar(s,8,u.puesto(k),true);tocar(s,8,u.puesto(k),false)
   for tecla in [KEY_G,KEY_TAB,KEY_V,KEY_F,KEY_SPACE,KEY_B,KEY_2]:s.tecla(tecla)
   s.arrastrar(5,p+Vector2.RIGHT*19,Vector2.RIGHT*19)
   tocar(s,2,j,false);tocar(s,9,p,false)
   assert(s.dedo_poder==5 and not s.modal() and s.manos.size()==1 and a.arma==arm)
   var n=[120,263,19][perfil]
   for k in n:s.simular()
   s.mostrar(.042)
   if perfil==0:muestras.append(u.cmd.duplicate(true))
   assert(a.canal==mini(240,n) and a.p==inicio and s.dedo_poder==5)
   assert(u.cmd.any(func(b):return b[0]==1 and b[3]==str(mini(10,floori(n/24.)))))
   assert(s.c.pulsos.all(func(e):return e[2]!="magia"))
   tocar(s,5,Vector2(8,713),false)
   assert(not u.concentrando and u.tocar(j)==0 and u.tocar(u.puesto(8))==8)
   assert(a.intensidad==mini(240,n) and a.cd>0. and a.acto=="especial")
   for k in 70:s.simular()
   assert(s.c.eventos.filter(func(e):return e[2]=="onda").size()==1)
   s.opcion("restaurar");a=s.c.jugadores[i]
   tocar(s,4,p,true);s.simular()
   if perfil==0:tocar(s,4,p,false,true)
   elif perfil==1:s._notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
   else:s.tecla(KEY_ESCAPE);s.tecla(KEY_ESCAPE)
   s.simular()
   assert(a.canal==0 and a.cd==0 and s.dedo_poder==-999 and not u.concentrando and not s.modal())
  u.resetear();s.opcion("restaurar");s.opcion("ventana")
  var a=s.c.jugadores[i]
  assert(u.cmd.any(func(b):return b[0]==1 and b[3]=="SALTAR VENTANA"))
  for ida in [true,false]:
   var j=u.puesto(6)
   tocar(s,7,j,true);tocar(s,7,j,false);s.simular()
   assert(a.cruce!=null)
   for f in 26:
    s.simular();s.mostrar(.04167)
    assert(s.ojo.position.is_finite())
   assert(a.enCasa==ida and not s.c.bloqueado(a.p) and a.acto=="")
   saltos+=1;s.ang+=PI;s.mostrar(.04)
  print(s.c.N[i]," · perfiles, cancelación, habilidad y ventana correctos")
 if o:
  var fichero=FileAccess.open(o[0],FileAccess.WRITE)
  fichero.store_string(JSON.stringify(muestras));fichero.close()
 print("OK · ",caras.size()," iconos, 21 combinaciones de personaje y perfil, ",saltos," saltos táctiles")
 s.queue_free();await process_frame;quit()
