extends SceneTree
func _initialize():
 var c=preload("res://Partida.gd").new();c.empezar()
 var p=preload("res://Horizonte.gd").new()
 var cantidades=[0,0,0,0,0,0,0,0]
 var choques=0
 for o in c.suministros.todas:
  assert(not c.bloqueado(o[0],.58))
  assert(c.suministros.vecinos(o[0],2.405).size()==1)
  cantidades[o[4]]+=1
  if o[5]==0:
   var dentro=false
   for t in c.mapa.towns:
    if o[0].distance_to(Vector2(t.x,-t.y))>180:continue
    for h in t.homes:
     var d=(o[0]-Vector2(h.x,-h.y)).rotated(h.a).abs()
     if d.x<h.w and d.y<h.d:
      dentro=true
      assert(o[0].distance_to(Vector2(h.loot[0],-h.loot[1]))>=2.97)
      break
   assert(dentro)
 print("Posiciones libres y separadas  ",c.suministros.todas.size(),"   lugares por categoría  ",c.suministros.cantidad,"  tipos  ",cantidades)
 print("Viviendas  ",c.casas.size(),"  pueblos  ",c.lugares.size())
 for id in 7:
  c.empezar(id,0,true)
  var a=c.jugadores[id]
  var direccion=a.dir
  var clips=[]
  for par in [["gesto",3],["giro",11],["salto",7],["curar",19],["disparo",31+id*2],["recargar",32+id*2],["especial",10],["arma",22 if id==0 else 6],["arma",23 if id==0 else 6],["esquiva",12]]:
   c.paso([Vector2.ZERO,direccion,par[0],false,true])
   assert(a.clip==par[1])
   clips.append(a.clip)
   for i in 55:c.paso([Vector2.ZERO,direccion,"",false,false])
  print(c.N[id]," gestos, salto, cura, tiro, recarga, poder, dos ataques y esquiva  ",clips)
 for k in 8:
  var a=c.jugadores[6];a.slots=[[-1,0,0],[-1,0,0]];a.sel=-1;a.arma=-1;a.esc=0.;a.mochila=0;a.kits=0;a.vendas=0;a.balas=0
  var n=0
  for o in c.suministros.todas:
   if o[4]!=k:continue
   a.p=o[0]
   if c.cerca(a)!=o:continue
   c.iniciar(a,"abrir",a.dir)
   for f in 14:c.paso([Vector2.ZERO,a.dir,"",false,false])
   assert(c.saqueados.has(o[1]))
   n+=1;break
  assert(n==1)
 print("Recogida verificada para todos los tipos")
 p.inicio=false;p.espectador=false
 for z in [0.7,1.,1.2]:
  p.cambiar_escala(z-p.escala)
  assert(is_equal_approx(p.escala,z))
  for k in p.puntos.size():
   var pt=Vector2(p.puntos[k][0],p.puntos[k][1])
   var accion=p.tocar(pt)
   assert(accion is int and accion==k)
   for i in k:
    var otra=Vector2(p.puntos[i][0],p.puntos[i][1])
    assert(pt.distance_to(otra)>=p.radio_de(i)+p.radio_de(k)+5)
 p.piel=2;p.limite=45;p.precision=.73;p.calidad=1;p.medidor=true
 p.guardar("user://controlRafaga.cfg");p.resetear();p.cargar("user://controlRafaga.cfg")
 assert(p.piel==2 and p.limite==45 and p.calidad==1 and p.medidor and absf(p.precision-.73)<.001)
 print("16 centros táctiles y separación a 70, 100 y 120 %. Preferencias guardadas y recuperadas.")
 p.free();quit()
