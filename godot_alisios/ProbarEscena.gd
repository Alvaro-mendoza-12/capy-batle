extends SceneTree
func _initialize():call_deferred("run")
func run():
 var s=load("res://Royale.tscn").instantiate();root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true
 for i in 15:
  for tipo in ["bala","recargar"]:
   var audio=s.sonidos[s.sonido_arma(tipo,i)]
   assert(audio!=null and audio.mix_rate==48000 and audio.get_length()>.08)
   if tipo=="recargar":assert(absf(audio.get_length()-s.c.CAT.REC[i]/24.)<.0001)
 for base in ["libre","contacto","cambio"]:assert(s.sonidos[base].get_length()>.1)
 print("OK · Carga en Godot de 33 sonidos y duración de las 15 recargas")
 for a in s.actores:
  for k in 15:
   s.equipar(a.id,k)
   assert(a.pieza.mesh==s.piezas[k].original)
   var roles=[]
   for i in a.pieza.mesh.get_surface_count():
    roles.append(a.pieza.mesh.surface_get_material(i).resource_name)
   if not ("Pulso" in roles and "Carcasa" in roles):print(k," ",roles)
   assert("Pulso" in roles and "Carcasa" in roles and a.luces.size()>0)
   var vinculados=[]
   for sitio in a.pieza.skin.get_bind_count():
    var bone=a.pieza.skin.get_bind_bone(sitio)
    if bone>=0:vinculados.append(a.sk.get_bone_name(bone))
    else:vinculados.append(a.pieza.skin.get_bind_name(sitio))
   for nombre in ["Culata","Boca","Cargador","Cerrojo"]:
    assert(nombre in vinculados)
 print("OK · 105 combinaciones de personajes y armas")
 var ui=s.ui;ui.resetear();s.rotular()
 assert(ui.inicio and s.actores.size()==7)
 s.tocar(2,Vector2(894,466),true);assert(ui.ajuste)
 s.tocar(2,Vector2(894,466),false)
 s.tocar(2,Vector2(868,266),true);s.tocar(2,Vector2(868,266),false);assert(ui.editar)
 s.tocar(2,Vector2(1148,640),true)
 for i in 45:s.arrastrar(2,Vector2(1148,640).lerp(Vector2(973,298),i/44.),Vector2.ZERO)
 s.tocar(2,Vector2(973,298),false);assert(ui.puesto(6)==Vector2(973,298))
 for pos in [Vector2(574,149),Vector2(523,197)]:
  s.tocar(2,pos,true);s.tocar(2,pos,false)
 assert(ui.tamanos[6]>1.5 and ui.tintas[6]<.68)
 s.tocar(2,Vector2(780,42),true);s.tocar(2,Vector2(780,42),false)
 assert(ui.ajuste and not ui.editar and ui.inicio)
 print("OK · Ajustes, editar, arrastrar salto, tamaño ",ui.tamanos[6],", opacidad ",ui.tintas[6],", guardar y volver")
 s.opcion("reset");s.opcion("cerrar")
 s.opcion("id0");s.opcion("jugar")
 for k in 112:s.simular()
 s.mostrar(.04)
 s.opcion("mapa");s.tocar(1,Vector2(690,407),true)
 assert(s.c.jugadores[0].marca!=s.c.NADA)
 s.opcion("borrar");s.opcion("mapa");s.opcion("bolsa");s.opcion("bolsa")
 s.tocar(3,Vector2(111,502),true)
 var a=s.c.jugadores[0];var ini=a.p
 for i in 12:s.simular()
 assert(a.p.distance_to(ini)>.22)
 s.tocar(3,Vector2.ZERO,false)
 s.tocar(4,Vector2(1061,552),true);s.simular();assert(a.canal==1 and s.ui.concentrando and a.acto=="")
 s.tocar(4,Vector2(1061,552),false);s.simular();assert(a.acto=="especial" and not s.ui.concentrando)
 s.opcion("inicio")
 s.opcion("ajuste")
 for i in 3:
  s.opcion("tab1");s.opcion("cal"+str(i));s.opcion("fps"+str(i))
  assert(ui.limite==[30,45,60][i])
  assert(absf(s.get_viewport().scaling_3d_scale-[.7,.85,1.][i])<.001)
  s.opcion("tab2");s.opcion("skin"+str(i))
  var pieza=s.actores[0].pieza
  for j in pieza.mesh.get_surface_count():
   var rol=pieza.mesh.surface_get_material(j).resource_name
   var mat0=pieza.get_surface_override_material(j)
   assert(mat0!=null)
   if rol=="Carcasa":assert(mat0.vertex_color_use_as_albedo==(i==0))
   elif rol in ["Aleación","Empuñadura"]:assert(mat0.vertex_color_use_as_albedo)
 s.opcion("medidor");s.opcion("cerrar")
 for id in 7:
  s.opcion("id"+str(id));s.opcion("practica");s.mostrar(.045)
  var b=s.c.jugadores[id]
  assert(not b.flight and b.arma==id and b.hp==54)
  s.tocar(4,Vector2(113,399),true);assert(s.sprint)
  s.simular();s.mostrar(.04);assert(b.clip==25 or b.vel<.3)
  s.tocar(4,Vector2(1183,265),true);assert(s.ads and not s.sprint)
  for i in 11:s.simular();s.mostrar(.04)
  assert(s.ojo.fov<41 and b.clip==24)
  s.tocar(4,Vector2(258,631),true);assert(ui.bolsa)
  s.opcion("venda")
  for i in 30:s.simular();s.mostrar(.04)
  assert(b.vendas==7 and b.hp==72)
  var icono=s.ui.puesto(13)
  s.tocar(3,icono,true);s.tocar(3,icono,false);assert(s.fiesta.activa)
  var sitio=s.fiesta.ruedas[id].find(0)
  assert(sitio>=0)
  var saludo=Vector2(640,346)+Vector2.UP.rotated(sitio*TAU/8.)*172.
  s.tocar(3,saludo,true);s.tocar(3,saludo,false);s.simular();s.mostrar(.04)
  assert(not s.fiesta.activa and b.emote==0)
  assert(b.clip==3)
  for i in 55:s.simular()
  s.opcion("giro");s.simular();s.mostrar(.04);assert(b.clip==11)
  for i in 32:s.simular()
  s.opcion("cambiar");assert(s.ui.armeria)
  s.opcion("elegir"+str((id+1)%7));assert(b.arma==(id+1)%7)
  s.tocar(7,Vector2(1208,120),true)
  for i in 11:s.simular();s.mostrar(.04)
  assert(b.arma==-1 and b.sel==-1 and not s.actores[id].pieza.visible)
  s.tocar(8,Vector2(1172,505),true);s.simular();s.mostrar(.04)
  s.tocar(8,Vector2.ZERO,false);assert(b.clip==28)
  for i in 13:s.simular();s.mostrar(.04)
  s.tocar(1,Vector2(1090,123),true)
  for i in 12:s.simular();s.mostrar(.04)
  assert(b.sel==1 and b.arma==id+7 and s.actores[id].pieza.visible)
  s.tocar(2,Vector2(911,121),true)
  for i in 12:s.simular();s.mostrar(.04)
  assert(b.sel==0 and b.arma==(id+1)%7 and s.actores[id].pieza.visible)
  for w in 15:
   s.opcion("armeria")
   s.tocar(1,Vector2(160+w%5*224,190+int(w/5.)*164),true)
   assert(not s.ui.armeria and b.arma==w)
   s.activar("disparo")
   for i in 24:
    s.simular();s.mostrar(.04)
    if i==1:assert(b.clip==31+2*w and s.actores[id].pieza.visible)
   s.activar("recargar");s.simular();s.mostrar(.04)
   assert(b.clip==32+2*w and s.actores[id].pieza.visible)
   for i in 54:s.simular()
   s.mostrar(.04)
   assert(b.carga==s.c.MAG[w])
  print("HUD, tiro y recarga en 15 modelos para ",s.c.N[id])
  s.ads=true;s.stick=Vector2(.84,0.)
  for i in 6:s.simular();s.mostrar(.04)
  if b.vel>.3:
   assert(b.clip==16)
   var sk=s.actores[id].sk
   assert(sk.get_bone_pose_scale(sk.find_bone("Culata")).x>.8)
  s.opcion("inicio")
 print("OK · Práctica x7, sprint, mira, mochila, venda, emote, giro, arma, 3 acabados y 3 perfiles")
 s.opcion("demo")
 for i in 26500:
  s.simular()
  if s.c.fin>=0:break
  if i%240==0:
   s.mostrar(.04);await process_frame
   assert(s.ojo.transform.is_finite())
 assert(s.c.campeon>=0 and s.es and s.piloto==s.c.campeon and s.c.activos==1)
 print("OK · Escena principal, menú, pantalla táctil, mapa, habilidad, espectador, ",s.c.eventos.size()," eventos, ",s.restos.size()," restos.")
 quit()
