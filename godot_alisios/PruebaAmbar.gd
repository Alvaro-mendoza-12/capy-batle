extends SceneTree
# godot --headless -s PruebaAmbar.gd -- --movil --partida --heroe=4 --modo=1
func _initialize():call_deferred("probar")
func probar():
 var l=preload("res://Puerto.tscn").instantiate()
 root.size=Vector2i(1612,720)
 root.add_child(l);l.set_process(false)
 var s=l.s;var c=s.c
 await process_frame
 var boton=Vector2(1123+l.ui.Pantalla.margen(l.ui),192)
 assert(l.estado==l.ESPERA and l.ui.boton_en(boton)=="ambar")
 l.dedo(1,boton,true);l.dedo(1,boton,false,true)
 assert(l.estado==l.ESPERA)
 l.dedo(1,boton,true);l.dedo(1,boton,false)
 s.set_physics_process(false)
 await process_frame
 assert(l.estado==l.RONDA and c.practica and l.isla_espera==null)
 var a=c.jugadores[s.piloto]
 assert(a.id==4 and s.piloto==l.tripulante and not c.bloqueado(a.p,.75))
 var ambar=s.nivel.ambar
 var pr=s.pradera
 for especie in ambar.mallas:
  var ar=ambar.mallas[especie].surface_get_arrays(0)
  assert(ar[0].size()>(1900 if especie>=10 else 6900) and ar[0].size()==ar[Mesh.ARRAY_COLOR].size())
  for q in ar[0]:assert(q.is_finite())
 var anterior=Vector2.ZERO
 for i in range(-130,131):
  var pos=ambar.CENTRO+Vector2(i*.1,-2.1*sin(i*.018))
  assert(not c.bloqueado(pos,.48))
  assert(ambar.datos[ambar.muestra(pos)]>=150)
  if i>-130:assert(absf(c.suelo(pos)-c.suelo(anterior))<.3)
  anterior=pos
 print("OK · práctica táctil con Kiro y paso libre en 261 puntos de la senda")
 for n in 3:
  s.ui.calidad=n;s.imagen()
  pr.actualizar(c,a,true)
  var total=0;var flores=0
  for celda in pr.parcelas.values():
   for g in celda.get_children():
    for t in g.get_meta("fuente"):
     var q=t[0].origin
     var v=Vector2(q.x,q.z)
     assert(ambar.datos[ambar.muestra(v)]<=135 and not c.bloqueado(v,.14))
     total+=1
     if g.get_meta("tipo")>0:flores+=1
  assert(flores>0 and total>750)
  print("OK · calidad ",n," matas ",total," flores ",flores," parcelas ",pr.parcelas.size())
  await process_frame
 s.ui.calidad=0;s.imagen()
 for i in 20:s.simular();s.mostrar(.041)
 var ini=a.p
 s.activar("especial")
 var visto=false
 for i in 90:
  s.simular();s.mostrar(.041)
  if c.pulsos.any(func(e):return e[2]=="magia" and e[1]==4):visto=true
  assert(s.fx.v.size()==s.fx.c.size())
 assert(visto and a.vivo and not c.bloqueado(a.p))
 var f=s.fx
 for duracion in [0,240]:
  for n in [0,2]:
   f.nivel=n
   for k in 55:
    f.v.clear();f.c.clear()
    if n==0 and k<54:f.loto_ligero(c,Vector3(ini.x+6.,c.suelo(ini),ini.y),Vector3(ini.x,c.suelo(ini),ini.y),k/54.,duracion)
    f.brote(c,Vector3(ini.x,c.suelo(ini),ini.y),k/54.,duracion)
    assert(f.v.size()==f.c.size() and f.v.size()<3800)
    for v in f.v:assert(v.is_finite())
    if k==37:assert(f.v.size()>0 or duracion==0)
    if k==54:assert(f.v.is_empty())
 print("OK · activación real de Loto del alba, ráfagas cortas y cargadas acotadas")
 quit()
