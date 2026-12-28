extends SceneTree
var c=preload("res://Partida.gd").new()
var fx=preload("res://Vortice.gd").new()
var ui=preload("res://Horizonte.gd").new()
var f
var texto
var tomas=[]
var cortes=[]
var eventos=[]
var raiz=""
var camara=""
var titulo=""
var esc=0
var j=0
var frente=Vector2.RIGHT
var actor
var sendero=false
var drag=preload("res://Descartar.gd").new()
var plazas=[Vector2(324,1038),Vector2(1250,30),Vector2(869,-466),Vector2(-714,-775),Vector2(-1028,226),Vector2(-540,493),Vector2(498,407),Vector2(-489,-451)]
func cuadro(q="",avance=Vector2.ZERO,apuntar=false):
 c.paso([avance,frente,q,sendero,apuntar])
 fx.crear_br(c,j)
 var ini=f.get_position()
 f.store_buffer(fx.v.to_byte_array())
 var col=PackedFloat32Array()
 for x in fx.c:col.append_array(PackedFloat32Array([x.r,x.g,x.b,x.a]))
 f.store_buffer(col.to_byte_array())
 var hero=[]
 for h in c.jugadores:
  hero.append([h.p.x,c.altura(h),h.p.y,atan2(h.dir.x,h.dir.y),h.clip,h.f,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura])
 for i in range(c.eventos.size()-1,-1,-1):
  var e=c.eventos[i]
  if e[0]!=c.tick:break
  if c.jugadores[e[1]].p.distance_to(actor.p)<40:eventos.append([1+tomas.size(),e[1],e[2],e[3],e[4],c.jugadores[e[1]].arma])
 var d=c.tablero();d.skin=ui.piel;d.inicio_x=origen.x;d.distancia=actor.p.distance_to(origen);ui.mira=apuntar;ui.correr=actor.sprint;ui.retro=1.-actor.f if actor.acto=="disparo" else 0.
 var frase=titulo
 var item=c.cerca(actor)
 if item!=null and item.size()==7:frase="E   /   "+item[6]
 ui.componer(d,j,false,frase)
 if ui.bolsa:drag.mostrar(ui,c,actor)
 if c.practica and not (ui.editar or ui.ajuste or ui.armeria or ui.bolsa):
  for k in 5:ui.btn(192+k*129,126,123,40,["Animal","Armería","Giro 360","Reiniciar","Diana" if c.blanco_practica<0 else "Retirar"][k],"d",ui.oro if k==0 else ui.agua)
 if not (ui.editar or ui.ajuste or ui.armeria or ui.bolsa):ui.btn(22,228,165,46,"Planear   G","volar",ui.oro)
 if pulso>0.:
  ui.cir(toque.x,toque.y,23,"ffdd782f");ui.cir(toque.x,toque.y,21,"ffdc77",3.);ui.cir(toque.x,toque.y,7,"ffefcb")
 if camara=="forja":
  ui.cmd.clear()
  var w=esc-20 if esc<40 else 0
  var color=c.CAT.COLOR[w] if esc<40 else [ui.oro,"73ebff","ff856c"][ui.piel]
  ui.rect(64,50,6,71,color)
  ui.txt(88,74,"ALISIOS    /    "+("ARMERÍA" if esc<40 else "ACABADOS"),19,color,0.)
  ui.txt(86,119,c.NOM[w].to_upper(),42,ui.blanco,0.)
  ui.txt(1215,94,("%02d  /  15"%(w+1)) if esc<40 else ["ORIGINAL","GLACIAR","CORAL"][ui.piel],27,color,1.)
  ui.txt(66,660,c.TIPOS[w].to_upper(),23,ui.blanco,0.)
  ui.txt(1215,660,"CAPACIDAD    "+str(c.MAG[w])+"      /      RECARGA    %.2f s"%(c.CAT.REC[w]/24.),19,ui.blanco,1.)
  ui.rect(67,683,1147,4,"546782")
  ui.rect(67,683,1147*((w+1)/15. if esc<40 else (ui.piel+1)/3.),4,color)
 if camara=="prueba":
  ui.cmd.clear()
  ui.placa(40,36,348,105,"081a30ef",14);ui.rect(40,49,5,80,ui.agua)
  ui.txt(65,73,"SALTO    /    "+c.N[j].to_upper(),19,ui.agua,0.)
  ui.txt(65,118,"%.2f m"%actor.air,31,ui.blanco,0.)
  ui.txt(202,118,"de altura",18,"b6cede",0.)
  ui.placa(797,596,437,86,"081a30ef",14)
  ui.txt(820,631,"Avance",21,ui.blanco,0.);ui.txt(1207,634,"%.2f m"%d.distancia,26,ui.oro,1.)
  ui.rect(820,650,387,7,"3b526c");ui.rect(820,650,387*d.distancia,7,ui.oro)
 if camara=="perfil":
  var w=actor.arma;var acento=c.CAT.COLOR[w]
  ui.cmd.clear()
  ui.placa(35,32,306,122,"071c33e8",12)
  ui.rect(35,47,5,92,acento)
  ui.txt(59,63,"PRISMA   /    "+c.N[j].to_upper(),17,acento,0.)
  ui.txt(58,108,c.NOM[w],42,ui.blanco,0.)
  ui.txt(60,135,c.TIPOS[w],19,ui.blanco,0.)
  ui.placa(919,533,326,150,"071c33eb",12)
  ui.ficha(932,547,161,w)
  ui.txt(1220,596,str(actor.carga)+" / "+str(c.MAG[w]),30,ui.blanco,1.)
  var carga=actor.acto=="recargar"
  ui.txt(944,645,"Recargando" if carga else ("Disparo" if actor.acto=="disparo" else "En guardia"),20,acento,0.)
  ui.txt(1220,645,("%.2f s"%(c.CAT.REC[w]/24.)) if carga else c.N[j],19,ui.blanco,1.)
  ui.rect(944,660,276,5,"435770")
  ui.rect(944,660,276*(actor.f if carga else float(actor.carga)/c.MAG[w]),5,acento)
 if camara=="magia":
  ui.cmd.clear()
  var col0=fx.RIBETE[j]
  var f0=c.tick
  var fase=clampi(floori((f0-8.)/9.),0,8)
  ui.placa(31,30,309,75,"04122ae8",13);ui.rect(31,48,4,39,col0)
  ui.txt(52,57,("%02d  /  07     "%(j+1))+c.N[j].to_upper(),14,col0,0.)
  ui.txt(51,89,c.PODER[j],25,ui.blanco,0.)
  ui.placa(971,626,271,59,"041227d8",11)
  var fase0=0 if f0<27 else (1 if f0<39 else (2 if f0<65 else 3))
  ui.txt(1107,655,["INVOCACIÓN","IMPACTO","DESPLIEGUE","DISIPACIÓN"][fase0],16,ui.blanco)
  ui.rect(993,667,226,3,"486172")
  ui.rect(993,667,226*minf(1.,f0/82.),3,col0)
 if camara=="postura" and esc>40:
  ui.cmd.clear()
  ui.placa(35,33,312,80,"05182ce9",10)
  ui.txt(58,62,"PRISMA    /    "+c.N[j].to_upper(),15,ui.agua,0.)
  ui.txt(57,94,["De pie","Agachado","Cuerpo a tierra"][actor.postura],25,ui.blanco,0.)
  for z in [14,15]:ui.icon(z,1052+102*(z-14),627,43)
 if camara in ["marcha","orbita","tirar","suelo"]:
  ui.cmd.clear();ui.placa(38,34,342,88,"07182ce9",11)
  ui.txt(58,68,"PRISMA    /    "+c.N[j].to_upper(),16,ui.agua,0.)
  ui.txt(59,101,"Salto en carrera" if actor.acto=="salto" else "Recarga en marcha" if actor.acto=="recargar" else titulo,24,ui.blanco,0.)
  if camara=="marcha":
   ui.placa(950,607,290,76);ui.txt(1095,657,"%.1f m/s   ·   %s"%[actor.vel,c.NOM[actor.arma]],22,ui.oro)
  if camara=="orbita":
   ui.placa(962,611,275,72);ui.txt(1099,658,"Los Molinos   /   360°",21,ui.oro)
 if camara=="campo":
  ui.cmd.clear();ui.placa(38,38,335,80,"061931ea")
  ui.txt(58,72,"BARRERA DE LUZ",23,ui.agua,0.)
  ui.txt(58,98,"Resistencia    "+str(int(c.barreras[0].vida))+" / 72" if c.barreras else "Despliegue",17,ui.blanco,0.)
 if camara=="combate":d.objetivo=c.blanco_practica
 texto.store_line(JSON.stringify(ui.cmd))
 cortes.append([tomas.size(),j,camara,titulo,esc,0.])
 tomas.append([hero,c.radio,ini,fx.v.size(),d])
func plano(num,v,t):
 esc=num;camara=v;titulo=t
func tramo(n,q="",apuntar=false):
 for k in n:cuadro(q if k==0 else "",Vector2.ZERO,apuntar)
var toque=Vector2(-100.,-100.)
var pulso=0.
var origen=Vector2.ZERO
func dedo(x,y,intensidad):
 toque=Vector2(x,y);pulso=intensidad
func toques(pos,dest,n):
 ui.componer(c.tablero(),j,false)
 ui.iniciar_edicion(3,pos)
 for k in n:
  var punto=pos.lerp(dest,smoothstep(.09,.91,k/float(n-1)))
  ui.deslizar(3,punto)
  dedo(punto.x,punto.y,.85);cuadro()
 ui.terminar_edicion(3);pulso=0.
func nueva(id):
 j=id;c.empezar(id,0,true);actor=c.jugadores[id];frente=Vector2.RIGHT
 actor.p+=Vector2(2.40,0.);actor.dir=frente;origen=actor.p
func _initialize():
 raiz=OS.get_cmdline_user_args()[0];ui.inicio=false
 f=FileAccess.open(raiz+"/luz.bin",FileAccess.WRITE)
 texto=FileAccess.open(raiz+"/rotulos.txt",FileAccess.WRITE)
 secuencia()
 f.close();texto.close()
 for k in cortes.size():
  if k>0 and cortes[k-1][4]==cortes[k][4]:continue
  var fin=k
  while fin<cortes.size() and cortes[fin][4]==cortes[k][4]:fin+=1
  for h in range(k,fin):cortes[h][5]=(h-k)/float(fin-k)
 var out=FileAccess.open(raiz+"/br.json",FileAccess.WRITE)
 out.store_string(JSON.stringify([tomas,eventos,[],c.campeon,c.fin]));out.close()
 out=FileAccess.open(raiz+"/cortes.json",FileAccess.WRITE);out.store_string(JSON.stringify(cortes));out.close()
 print("Total  ",tomas.size(),"   eventos  ",eventos.size())
 ui.free();quit()

func lugar(id,punto):
 nueva(id);actor.p=plazas[punto];actor.dir=Vector2.RIGHT;frente=actor.dir;origen=actor.p
 actor.hasta=0;actor.esc=0;sendero=false
 assert(not c.bloqueado(actor.p))
func secuencia():
 for id in [0,1,2,3,4,5,6]:
  lugar(id,[5,0,3,2,1,4,6][id]);actor.arma=-1;actor.sel=-1
  if id>=3:actor.p-=Vector2(3.,0.)
  plano(90+id,"magia",c.PODER[id])
  tramo(8);tramo(78,"especial")
  assert(actor.cd>0)
 lugar(0,5);plano(40,"postura","")
 for i in 90:
  var key="agachar" if i==16 else "tumbar" if i==48 else ""
  if key!="":
   var pt=ui.puesto(14 if i==16 else 15)
   dedo(pt.x,pt.y,1.)
  if i in [24,56]:pulso=0.
  cuadro(key,Vector2.RIGHT if i>26 else Vector2.ZERO)
 lugar(4,5);plano(41,"postura","")
 for i in 132:
  cuadro("agachar" if i==8 else ("tumbar" if i==54 else ("disparo" if i in [32,91] else ("tumbar" if i==115 else ""))),Vector2.RIGHT if (i>15 and i<32) or (i>57 and i<88) else Vector2.ZERO)
 lugar(3,5);actor.casco=2;actor.dur_casco=47;actor.chaleco=1;actor.dur_chaleco=40
 plano(50,"bolsa","");ui.bolsa=true;tramo(19)
 for k in ["balas","kits"]:
  var p=drag.ZONAS[k].get_center()
  drag.pulsar(actor,0,p)
  var punto=Vector2(151 if k=="balas" else 1108,376)
  for t in 26:
   drag.mover(0,p.lerp(punto,smoothstep(.04,.91,t/25.)));cuadro()
  drag.limpiar();drag.nota=drag.soltar(c,actor,k)
  tramo(17)
 assert(c.cambios.size()==2);print("Munición y botiquín en el piso")
 ui.bolsa=false;plano(51,"suelo","Objetos en el suelo");tramo(35)
