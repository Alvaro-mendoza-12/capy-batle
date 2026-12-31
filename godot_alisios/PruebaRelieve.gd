extends SceneTree
func _initialize():call_deferred("medir")
func medir():
 var n=preload("res://Isla.tscn").instantiate()
 n.partida=true
 root.add_child(n)
 var lod=n.detalle_movil
 assert(lod.tramos.size()==512 and lod.completos==1600000)
 lod.actualizar(Vector3(0,1200,0),0)
 var cerca=0
 for t in lod.tramos:
  assert(t[0].mesh==t[3])
  var a=t[2].surface_get_arrays(0)
  var b=t[3].surface_get_arrays(0)
  var vertices={}
  for v in b[Mesh.ARRAY_VERTEX]:vertices[v]=true
  var puntos=a[Mesh.ARRAY_VERTEX]
  var ancho=roundi(sqrt(puntos.size()))
  for j in ancho:
   for i in [j,j*ancho,(j+1)*ancho-1,puntos.size()-1-j]:
    assert(vertices.has(puntos[i]))
 lod.actualizar(Vector3(8,40,0),0)
 for t in lod.tramos:
  if t[0].mesh==t[2]:cerca+=1
 assert(cerca>0 and cerca<lod.tramos.size())
 lod.actualizar(Vector3(8,40,0),2)
 for t in lod.tramos:assert(t[0].mesh==t[2])
 print("OK · 512 sectores sin grietas · caras en toda la isla ",lod.completos," / ",lod.lejanos," a distancia · sectores cercanos ",cerca)
 var c=preload("res://Partida.gd").new()
 c.iniciar_terreno(n.datos)
 var medidas=0
 for tipo in ["Silva8","Silva9","Silva10"]:
  for p in n.datos.bosque[tipo]:
   var centro=Vector2(p[0],-p[1])
   var sc=p[3]
   var roca=[centro,Vector2.ONE*sc*.957,0,null,"",p[2]+1.203*sc,true,sc]
   for i in 7:
    var normal=Vector2.from_angle((i+.5)*TAU/7.-2.*sc)
    var lado=centro+normal*.713*sc*cos(PI/7.)
    var altura=p[2]+sc*.641
    assert(c.bloqueado(lado-normal*.01,0.,false,"",altura,true))
    assert(not c.toca_roca(roca,lado+normal*.01,0.,altura))
    assert(not c.toca_roca(roca,centro,.12,roca[5]+.2))
    medidas+=1
 print("OK · ",medidas," caras de rocas contrastadas a nivel de la cámara")
 assert(c.mapa.bases.size()==63)
 for base in c.mapa.bases:
  var centro=Vector2(base[0],-base[1])
  var altura=c.suelo(centro)+1.35
  assert(c.bloqueado(centro))
  assert(not c.libre_camara(Vector3(centro.x,altura,centro.y)))
 # Pared fina centrada en una zona llana de Puerto Brisa, aislada de otras formas.
 var prueba=preload("res://Partida.gd").new()
 prueba.hts=c.hts;prueba.agua=c.agua
 var inicio=Vector2(343.,1040.)
 var a={p=inicio,vel=0.,imp=Vector2.ZERO}
 prueba.agregar(Vector2(345.,1040.),Vector2(.04,4.),0.,null,"",c.suelo(inicio)+3.)
 prueba.avanzar_pie(a,Vector2(100.,0.),.04)
 assert(a.p.x>344. and a.p.x<344.76)
 var foco=Vector3(inicio.x,c.suelo(inicio)+1.4,inicio.y)
 var brazo=prueba.brazo_camara(foco,Vector3.RIGHT,4.)
 assert(brazo>1.2 and brazo<1.8)
 assert(prueba.libre_camara(foco+brazo*Vector3.RIGHT))
 assert(prueba.brazo_camara(foco,Vector3.RIGHT,1.78)<1.78)
 assert(prueba.brazo_camara(foco+Vector3.UP*3.,Vector3.RIGHT,4.)==4.)
 assert(prueba.brazo_camara(foco,Vector3.LEFT,4.)==4.)
 print("OK · 63 bases, pared de 8 cm, carrera, cámara a ras de pared y paso por encima")
 quit()
