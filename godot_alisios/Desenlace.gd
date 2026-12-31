extends RefCounted
const ESCENARIO=Vector2(515.,985.)
static func despedida(s):
 var c=s.c
 if c.manual<0:return false
 var a=c.jugadores[c.manual]
 return not a.vivo and c.reloj-a.muerte<c.liga.CAMARA
static func celebrando(s):
 return s.c.fin>=0. and not despedida(s)
static func tiempo(s):
 var c=s.c
 var origen=c.fin
 if c.manual>=0 and not c.jugadores[c.manual].vivo:origen=maxf(origen,c.jugadores[c.manual].muerte+c.liga.CAMARA)
 return maxf(0.,c.reloj-origen)
static func posicion(c,j):
 var dx=(c.liga.ganadores.find(j)-(c.liga.ganadores.size()-1.)*.5)*1.44
 var p=ESCENARIO+Vector2(dx,-.16*dx*dx)
 return Vector3(p.x,c.suelo(p)+.05,p.y)
static func finalista(s,b,h):
 var c=s.c;var i=c.liga.ganadores.find(h.id)
 b.n.visible=i>=0
 if i<0:return
 var t=tiempo(s)
 b.n.position=posicion(c,h.id)
 b.n.rotation.y=(c.liga.ganadores.size()-1-i*2)*.06
 b.pieza.visible=false;b.apoyo.restaurar(b.sk)
 if b.clip!=15:b.pl.play("Victoria",0.);b.clip=15
 var u=fposmod(maxf(0.,t-i*.105)/2.4,1.)
 b.pl.seek(b.pl.current_animation_length*u,true);b.pl.advance(0.)
 b.apoyo.guardar(b.sk)
 for n in ["Equipo.I","Equipo.D","Culata"]:b.sk.set_bone_pose_scale(b.sk.find_bone(n),Vector3.ONE*.0003)
 b.apoyo.girar(b.sk,"Pecho",Vector3(-.08*sin(PI*u),.19*sin(t*3.+i*.6),.056*cos(t*4.+i)))
 b.apoyo.girar(b.sk,"Cabeza",Vector3(-.045*sin(t*3.),-.11*sin(t*3.),0.))
 b.n.position.y+=.19*pow(maxf(0.,sin(u*TAU)),4)
 var energia=smoothstep(.04,.48,t)*(.82+.18*sin(t*5.+i))
 var lado=".I" if i%2==0 else ".D"
 var giro=1. if i%2==0 else -1.
 b.apoyo.girar(b.sk,"Brazo"+lado,Vector3(.37*energia,.09*energia,giro*(.17+.24*sin(t*5.4+i))*energia))
 b.apoyo.girar(b.sk,"Antebrazo"+lado,Vector3(.32*(1.+sin(t*5.+i))*energia,0.,0.))
 b.n.rotation.y+=.19*sin(t*2.41+i)*energia
 s.fiesta.pose(c,h,b,t)
static func camara(s,a):
 var c=s.c
 if celebrando(s):
  var t=tiempo(s);var n=c.liga.ganadores.size()
  var centro=Vector3(ESCENARIO.x,c.suelo(ESCENARIO)+1.13,ESCENARIO.y)
  var d=3.6+n*.92+exp(-t*1.5)*2.1
  s.ojo.fov=42.;s.ojo.position=centro+Vector3(sin((t-2.4)*.27)*d*.32,.35+exp(-t*.95)*1.43,d)
  s.ojo.look_at(centro);return
 if a.vivo and not a.caido:return
 var t=clampf(c.reloj-(a.caida if a.caido else a.muerte),0.,2.4)
 var centro=Vector3(a.p.x,c.suelo(a.p)+.64+.41*exp(-t*3.),a.p.y)
 var eje=Vector3(a.dir.x,0,a.dir.y).rotated(Vector3.UP,.79+t*.29)
 var vista=Vector3.ZERO;var mejor=-1.
 for j in [0.,1.57,-1.57,3.14]:
  var lado=eje.rotated(Vector3.UP,j)
  var r=0.
  for k in 22:
   var p=centro+lado*.16*k+Vector3.UP*(.28+t*.16)*k*.16
   if c.bloqueado(Vector2(p.x,p.z),.15,false,"",p.y,true):break
   r=k*.16
  if r>mejor:mejor=r;vista=lado*r
  if r>=2.91:break
 s.ojo.position=centro+vista+Vector3.UP*maxf(.78,mejor*(.27+t*.16))
 s.ojo.look_at(centro,Vector3.FORWARD if vista.length()<.05 else Vector3.UP)
 s.ojo.fov=51.+12.*(1.-smoothstep(.4,2.,mejor));s.actores[a.id].n.visible=true
static func pantalla(s,a):
 var ui=s.ui;var c=s.c
 ui.cmd.clear();ui.partes.clear()
 if celebrando(s):
  var t=tiempo(s);var n=c.liga.ganadores.size()
  var gana=c.manual<0 or c.manual in c.liga.ganadores
  var titulo="VICTORIA" if gana else "EQUIPO GANADOR" if n>1 else "GANADOR"
  var y=39.-21.*exp(-t*4.)
  ui.placa(315,y,650,122,"061631de",14);ui.rect(390,y,500,4,ui.oro)
  ui.txt(640,y+37,titulo+"   /   1 DE "+str(c.liga.miembros.size()),22,ui.oro)
  var nombres=[];var bajas=0
  for id in c.liga.ganadores:
   nombres.append(c.liga.nombre(c,id));bajas+=c.jugadores[id].bajas
  ui.txt(640,y+78,"    ".join(nombres),25 if n>1 else 34,ui.blanco)
  ui.txt(640,y+104,ui.tiempo(floorf(c.fin))+"   /   "+str(bajas)+" bajas",17,ui.agua)
  ui.btn(762,622,265,54,"Volver a cubierta" if s.desde_cubierta else "Volver a la selección","inicio",ui.oro)
  ui.btn(253,622,265,54,"Repetir ronda" if c.manual<0 else "Revancha","repetir",ui.agua)
 elif a.caido:
  ui.placa(346,570,588,101,"221626e6");ui.txt(640,607,"DERRIBADO    /    %d s"%ceili(a.vence-c.reloj),25,"ffab86")
  ui.txt(640,638,"Arrástrate hacia un compañero",18,ui.blanco)
  ui.rect(367,653,546*clampf((a.vence-c.reloj)/20.,0.,1.),5,"ff776a")
  var p=ui.puesto(0);ui.cir(p.x,p.y,59,"ffffff88",2.);ui.cir(p.x,p.y,25,"ffffff88")
 else:
  ui.rect(0,0,1280,49,"030b17db");ui.rect(0,600,1280,120,"061329f0")
  var texto="La tormenta te alcanzó"
  if a.autor>=0: texto=c.liga.nombre(c,a.autor)+"   /   "+a.get("causa","Combate")
  ui.txt(640,33,"TUS BAJAS   "+str(a.bajas)+"      ·      "+ui.tiempo(floorf(a.muerte)),19,ui.oro)
  ui.txt(640,644,"ELIMINADO",30,"ffbd92")
  ui.txt(640,680,texto,19,ui.blanco)
  ui.rect(440,703,400*(1.-clampf((c.reloj-a.muerte)/c.liga.CAMARA,0.,1.)),3,ui.agua)
 ui.queue_redraw()
