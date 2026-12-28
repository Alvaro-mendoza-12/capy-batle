extends SceneTree
func _initialize():call_deferred("validar")
func lanzar(s,p,q):
 s.tocar(3,p,true);s.arrastrar(3,q,q-p);s.tocar(3,q,false)
func validar():
 var s=load("res://Royale.tscn").instantiate()
 root.add_child(s);s.set_physics_process(false)
 await process_frame
 s.pruebas_ui=true;s.ui.resetear()
 var fuera=Vector2(1125,328)
 var num=0;var planta=0
 for i in 7:
  s.opcion("id"+str(i));s.opcion("practica");s.mostrar(.04)
  var a=s.c.jugadores[i];var b=s.actores[i]
  for lado in [".I",".D"]:
   for key in ["Rodilla","Bota","Punta","Tobillo"]:
    assert(b.postura.piernas.has(b.sk.find_bone(key+lado)))
  var m=s.c;var inicio=a.p
  for h in 360:
   s.ang=h*TAU/360.;s.mostrar(.016)
   var p=Vector2(s.ojo.position.x,s.ojo.position.z)
   assert(s.ojo.transform.is_finite() and s.ojo.position.y>m.suelo(p)+.2)
   assert(not m.bloqueado(p,.02,false,"",s.ojo.position.y,true))
  print(m.N[i]," · órbita libre")
  for w in 15:
   assert(m.elegir_practica(a,w))
   s.equipar(i,w)
   var dir=Vector2.RIGHT
   for t in 60:
    dir=Vector2.from_angle(t*.104719755)
    var libre=true
    for f in 40:
     var u=inicio+dir*(f*.2)
     if m.bloqueado(u,.34) or absf(m.suelo(u)-m.suelo(inicio))>.20:libre=false;break
    if libre:break
   a.p=inicio;a.dir=dir;s.ang=atan2(dir.x,dir.y)
   s.sprint=true;s.stick=Vector2.UP
   for k in 4:s.simular();s.mostrar(.042)
   assert(a.clip==25 and b.pieza.visible)
   var base=a.p;s.activar("salto")
   var cima=0.
   for k in 27:
    s.simular();s.mostrar(.042)
    cima=maxf(cima,a.air)
    if k<26:
     assert(a.clip==7 and b.pieza.visible and a.arma==w)
     assert(b.sk.get_bone_pose_scale(b.sk.find_bone("Culata")).x>.9)
   var recorrido=base.distance_to(a.p)
   if recorrido<6.:print("Distancia corta ",i," ",w," ",recorrido," ",a.tope_salto)
   assert(recorrido>6. and recorrido<6.1 and cima>.797)
   s.simular();s.mostrar(.04);assert(a.clip==25 and b.pieza.visible)
   num+=1
  print(m.N[i]," · 15 carreras, despegue armado, vuelo y aterrizaje")
  s.opcion("restaurar");a=m.jugadores[i]
  a.casco=2;a.chaleco=3;a.dur_casco=29.;a.dur_chaleco=40.
  s.opcion("bolsa")
  var d=s.arrastre
  for k in ["kits","vendas","balas","casco","chaleco","arma1","arma0","mochila"]:
   if k=="mochila":
    lanzar(s,d.ZONAS[k].get_center(),fuera)
    assert(a.mochila==3)
    a.kits=1;a.vendas=1;a.slots[0][2]=12;a.slots[1][2]=11;a.balas=a.slots[a.sel][2]
   var elem=d.ZONAS[k].get_center()
   var antes=[a.kits,a.vendas,a.balas,a.arma,a.dur_casco,a.dur_chaleco,a.slots.duplicate(true),a.mochila]
   var n=m.cambios.size()
   lanzar(s,elem,Vector2(630,350));assert(m.cambios.size()==n)
   s.tocar(2,elem,true);s.arrastrar(2,fuera,Vector2.ZERO);s.tocar(4,fuera,false)
   assert(m.cambios.size()==n);s.tocar(2,fuera,false)
   assert(m.cambios.size()==n+1)
   var obj=m.cambios.back()
   assert(not m.bloqueado(obj[0],.22))
   a.p=obj[0];assert(m.cerca(a)==obj);m.recurso(a)
   assert(m.saqueados.has(obj[1]))
   if k=="arma1":m.seleccionar(a,0)
   var despues=[a.kits,a.vendas,a.balas,a.arma,a.dur_casco,a.dur_chaleco,a.slots.duplicate(true),a.mochila]
   if antes!=despues:print(k," ",antes," => ",despues)
   assert(antes==despues);planta+=1
  print(m.N[i]," · 8 objetos recuperados, cancelación y dos dedos")
  s.opcion("bolsa");s.opcion("inicio")
 print("OK · ",num," saltos armados · ",planta," descartes recuperados · 2520 direcciones de cámara")
 quit()
