extends SceneTree
func _initialize():
 var c=load("res://Partida.gd").new()
 var partidas=[]
 for corta in [false,true]:
  c.empezar(-1,1 if corta else 0,false,corta)
  var frames=[]
  for i in 26500:
   if i>0:c.paso()
   if c.tick%(3 if corta else 12)==0 or c.fin>=0:
    var fila=[c.tick,roundi(c.centro.x*10.),roundi(c.centro.y*10.),roundi(c.radio*10.),c.fase,int(c.cerrando)]
    for a in c.jugadores:
     var gesto=a.acto
     if not a.vivo:gesto="fuera"
     elif a.flight:gesto="vuelo"
     elif a.canal:gesto="cargando"
     elif a.cruce!=null:gesto="ventana"
     elif a.ia.retiro!=null and not gesto:gesto="cobertura"
     elif a.objetivo>=0 and not gesto:gesto="duelo"
     elif a.ia.memoria!=c.NADA and not gesto:gesto="rastreo"
     elif a.enCasa and not gesto:gesto="casa"
     fila.append([roundi(a.p.x*10.),roundi(a.p.y*10.),ceili(a.hp),ceili(a.esc),a.bajas,a.arma,gesto,a.objetivo])
    frames.append(fila)
   if c.fin>=0:break
  var sucesos=[];var n={}
  for e in c.eventos:
   n[e[2]]=n.get(e[2],0)+1
   if e[2] in ["botin","baja","zona","victoria","especial","viaje","salud","contrarrestar","campo","cobertura","rastreo","entrada_ventana","salida_ventana","recargar","bloqueo"]:sucesos.append(e)
  print("Duración ",c.fin," · ",c.N[c.campeon]," ",n)
  assert(n.get("baja",0)+n.get("zona",0)==6 and c.activos==1 and c.campeon>=0)
  partidas.append({fotogramas=frames,eventos=sucesos,datos=n,ganador=c.campeon})
 var sal=FileAccess.open(OS.get_cmdline_user_args()[0],FileAccess.WRITE)
 sal.store_string(JSON.stringify({mapas=partidas,nombres=c.N,poderes=c.PODER,armas=c.NOM,casas=c.tejados,villas=c.lugares}))
 sal.close()
 quit()
