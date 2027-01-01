extends Control
const Pantalla=preload("res://Pantalla.gd")
const Insignia=preload("res://Insignias.gd")
const Tinta="071a2b"
const Nube="f9f6e7"
const Sol="ffcc61"
const Brisa="76efde"
const Humo="c4d8de"
var puerto
var botones=[]
var normal=ThemeDB.fallback_font
var titulo=FontVariation.new()
func _ready():
 Pantalla.instalar(self)
 size=Vector2(1280,720);mouse_filter=MOUSE_FILTER_IGNORE
 titulo.base_font=normal;titulo.variation_embolden=.85
func boton_en(p):
 for b in botones:
  if b[0].has_point(p) and (b.size()==2 or p.distance_to(b[0].get_center())<=b[2]):return b[1]
 return ""
func caja(x,y,w,h,c,r=12,borde="",g=1):
 var m=StyleBoxFlat.new();m.bg_color=Color(c);m.set_corner_radius_all(r)
 if borde!="":m.border_color=Color(borde);m.set_border_width_all(g)
 draw_style_box(m,Rect2(x,y,w,h))
func txt(x,y,s,z,c=Nube,a=0.,b=false):
 var f=titulo if b else normal
 var p=Vector2(x-f.get_string_size(s,0,-1,z).x*a,y)
 draw_string(f,p,s,HORIZONTAL_ALIGNMENT_LEFT,-1,z,Color(c))
func li(x,y,u,v,c,w=2.):draw_line(Vector2(x,y),Vector2(u,v),Color(c),w,true)
func cir(x,y,r,c,w=-1.):draw_circle(Vector2(x,y),r,Color(c),w<0,w,true)
func trazo(x,y,f,pts,col,g=3.):
 for i in range(2,pts.size(),2):li(x+pts[i-2]*f,y+pts[i-1]*f,x+pts[i]*f,y+pts[i+1]*f,col,g*f)
func btn(x,y,w,h,s,k,tono="",z=19):
 var fondo=tono if tono!="" else "092136ed"
 if puerto.objetivo==k:fondo="def9e8"
 caja(x,y,w,h,fondo,12,"fffcda59" if tono=="" else fondo)
 txt(x+w*.5,y+h*.5+z*.34,s,z,Tinta if tono!="" or puerto.objetivo==k else Nube,.5,true)
 botones.append([Rect2(x,y,w,h),k])
func flecha(x,y,izq):
 var r=1 if izq else -1
 cir(x,y,31,"081b30e8");cir(x,y,30,"fff9da85",1.5)
 li(x+5*r,y-10,x-5*r,y,Nube,3.)
 li(x-5*r,y,x+5*r,y+10,Nube,3.)
 botones.append([Rect2(x-38,y-38,76,76),"anterior" if izq else "siguiente"])
func lobby():
 var l=puerto;var a=l.armas;var k=l.modelo if a else l.candidato
 var trip=l.Tripulacion;var cat=l.Armas
 var tono=cat.COLOR[k] if a else trip.COLORES[k]
 for j in 65:
  var c=Color(Tinta);c.a=.95*(1.-smoothstep(.33,1.,j/64.))
  draw_rect(Rect2(j*10,0,10,720),c)
 txt(48,52,"CAPY  BATTLE",19,Sol,0,true)
 li(218,44,265,44,Sol,1.6);txt(286,51,"PUERTO  /  01",15,Humo)
 txt(44,127,"Alisios",68,Nube,0,true)
 txt(49,160,"ARCHIPIÉLAGO   •   ECLIPSE",16,Brisa,0,true)
 btn(48,198,185,52,"Personajes","heroes",Brisa if not a else "")
 btn(242,198,153,52,"Armas","armas",Brisa if a else "")
 txt(50,300,"%02d    /    %02d"%[k+1,15 if a else 7],17,tono,0,true)
 txt(46,364,cat.NOM[k] if a else trip.NOMBRES[k],53,Nube,0,true)
 if a:
  txt(50,401,cat.TIPOS[k],23,tono)
  for i in 3:
   var v=[cat.DMG[k],cat.ALC[k],cat.MAG[k]][i]
   txt(50,448+44*i,["Daño","Alcance","Cargador"][i],17,Humo)
   caja(164,437+44*i,155,8,"344a58",4);caja(164,437+44*i,maxf(6.,155.*v/[40.,122.,35.][i]),8,tono,4)
   txt(393,449+44*i,str(v)+(" m" if i==1 else ""),17,Nube,1.,true)
  txt(49,578,"Encuentra estas armas en la isla.",17,Humo)
 else:
  Insignia.emblema(self,k,78,421,29)
  txt(122,415,"PODER",14,tono,0,true);txt(122,443,trip.PODER[k],22,Nube,0,true)
  btn(49,482,342,59,"Equipado" if k==l.tripulante else "Equipar a "+trip.NOMBRES[k],"equipar",tono)
  txt(51,578,"Elige tu personaje y salta a la isla.",17,Humo)
 btn(46,626,192,57,"Más modos","mas")
 btn(249,626,145,57,"Volver" if l.sesion!="" else "Salir","volver")
 btn(461,34,269,52,"Desafiar a Ala Azul","ave","8feafa",18)
 btn(983,35,131,49,"Giro "+("sí" if l.auto_giro else "no"),"girar","",16)
 btn(1126,35,115,49,"Zoom","zoom","",16)
 flecha(507,351,true);flecha(1184,351,false)
 caja(670,545,301,41,"07192cd8",21)
 txt(820,572,"Arrastra para girar en 360°",17,Nube,.5)
 btn(544,614,322,72,["Individual   /   50","Dúos   /   60","Escuadra   /   60"][l.modo]+"     ›","modo")
 btn(882,614,357,72,"JUGAR   ·   "+trip.NOMBRES[l.tripulante if a else k],"jugar",Sol,23)
 if l.tiempo<l.hasta:
  caja(603,94,410,48,Tinta);txt(808,126,l.cartel,20,Brisa,.5,true)
const CARTA=Rect2(326,44,628,628)
const ACCIONES={6:"salto",8:"pausa",10:"correr",13:"gesto",14:"agachar",15:"tumbar"}
func mapa(rect,grande):
 var l=puerto;var v=l.viaje;var espera=l.estado==l.ESPERA
 var pos=l.isla_espera.posicion if espera else v.p
 var rumbo=l.isla_espera.yaw if espera else v.yaw
 var escala=rect.size.x/4000.
 var centro=rect.get_center()
 var q=centro+pos*escala
 var dir=Vector2(sin(rumbo),cos(rumbo))
 caja(rect.position.x-4,rect.position.y-4,rect.size.x+8,rect.size.y+8,Tinta,7,"f5cf8588",2)
 draw_texture_rect(l.s.ui.carta,rect,false)
 if not espera:
  var a=centro+v.origen*escala
  var b=centro-v.origen*escala
  draw_line(a,b,Color(Tinta,.7),5)
  draw_dashed_line(a,b,Color(Sol),2.5,9)
  var u=v.trayectoria
  for signo in [-1.,1.]:draw_line(b,b-u*11.+u.orthogonal()*signo*6.,Color(Sol),3.)
  if grande:
   for sitio in l.s.c.lugares:
    var punto=centro+Vector2(sitio[0],sitio[1])*escala
    var nombre=str(sitio[2])
    var w=normal.get_string_size(nombre,0,-1,14).x
    punto.x=clampf(punto.x,rect.position.x+w*.5+3.,rect.end.x-w*.5-3.)
    draw_string_outline(normal,punto-Vector2(w*.5,0),nombre,0,-1,14,4,Color(Tinta))
    txt(punto.x,punto.y,nombre,14,Nube,.5)
 if l.marca_vuelo!=Vector2.INF:
  var m=centro+l.marca_vuelo*escala
  draw_dashed_line(q,m,Color(Brisa),2.,5.)
  cir(m.x,m.y,9,Tinta);cir(m.x,m.y,7,Brisa,3.);cir(m.x,m.y,2,Nube)
 cir(q.x,q.y,8,Tinta);cir(q.x,q.y,5,Nube)
 draw_colored_polygon(PackedVector2Array([q+dir*17.,q+dir*5.+dir.orthogonal()*5.,q+dir*5.-dir.orthogonal()*5.]),Color(Brisa))
 botones.append([rect,"marcar" if grande else "mapa"])
func carta():
 var l=puerto
 draw_rect(Rect2(-position/scale,get_viewport_rect().size/scale),Color("041222b0"))
 mapa(CARTA,true)
 caja(974,44,279,300,"071a2bef")
 txt(999,89,"ALISIOS",30,Sol,0,true)
 txt(999,119,"Toca tierra para marcar",17,Nube)
 txt(999,145,"un destino de aterrizaje.",17,Nube)
 var espera=l.estado==l.ESPERA
 if l.tiempo<l.aviso_marca:txt(999,189,"Elige tierra más adentro",17,"ffad88")
 elif l.marca_vuelo!=Vector2.INF:
  var p=l.isla_espera.posicion if espera else l.viaje.p
  txt(999,189,"Destino   %d m"%roundi(p.distance_to(l.marca_vuelo)),20,Brisa,0,true)
 if l.marca_vuelo!=Vector2.INF:btn(994,204,237,51,"Quitar marca","borrar_marca","",17)
 btn(994,269,237,54,"Cerrar mapa","mapa",Sol)
 if espera or l.viaje.fase==l.viaje.GLOBO:
  var segundos=l.isla_espera.restante if espera else l.viaje.DURACION-l.viaje.tiempo
  caja(44,44,248,58,"071a2bea")
  txt(168,81,("Embarque" if espera else "Salto")+" en %d s"%ceili(segundos),20,Sol,.5,true)
func vuelo():
 var l=puerto;var v=l.viaje;var hud=l.s.ui
 if l.pausa:
  draw_rect(Rect2(-position/scale,get_viewport_rect().size/scale),Color("041124ad"))
  caja(414,203,452,377,Tinta,24,"fff3be5d")
  txt(640,277,"En pausa",32,Nube,.5,true)
  btn(460,313,360,66,"Continuar","pausa",Sol)
  btn(460,393,360,66,"Volver a cubierta" if l.desde_cubierta else "Volver al puerto","salir")
  btn(460,473,360,66,"Medidor de FPS   ·   "+("Activo" if hud.medidor else "Oculto"),"medir_fps")
  return
 if l.mapa_abierto:carta();return
 var margen=Pantalla.margen(self)
 if hud.medidor:
  caja(194-margen,84,191,30,"071a2bde",7)
  var tiempos="   ·   P95 %d ms"%hud.p95_ms if hud.p95_ms>=0 else ""
  txt(289-margen,105,"%d FPS"%Engine.get_frames_per_second()+tiempos,15,Brisa,.5)
 var espera=l.estado==l.ESPERA
 var globo=not espera and v.fase==v.GLOBO
 var controles=[0,6,8,10,13,14,15] if espera else ([8] if globo else [0,8])
 hud.controles_previos(self,controles,l.isla_espera)
 for i in controles:
  var p=hud.puesto(i)
  if i==0:
   if l.mando.length()>.07:cir(p.x+l.mando.x*42,p.y+l.mando.y*42,19,"97fcffb8")
   continue
  var r=hud.radio_de(i)+3.
  botones.append([Rect2(p-Vector2.ONE*r,Vector2.ONE*r*2.),ACCIONES[i],r])
 mapa(Rect2(23-margen,24,151,151),false)
 caja(18-margen,180,162,31,"071a2bde",6)
 txt(99-margen,201,"PUERTO BRISA" if espera else "MAPA   /   4 km",15,Nube,.5)
 if espera:
  var t=l.isla_espera.restante
  caja(484,20,312,55,"071a2be9",26,"f0d39570")
  cir(516,48,19,"cfedd43a",3.)
  draw_arc(Vector2(516,48),19,-PI*.5,TAU*t/l.isla_espera.DURACION-PI*.5,34,Color(Sol),3.,true)
  txt(516,55,str(ceili(t)),19,Sol,.5,true)
  txt(657,54,"Embarque en el puerto",18,Nube,.5,true)
  caja(194-margen,19,191,57,"071a2bd4",8)
  txt(208-margen,43,l.Tripulacion.NOMBRES[l.tripulante],20,Nube,0,true)
  txt(208-margen,65,["Individual","Dúos","Escuadra"][l.modo]+"  ·  "+str(l.s.c.liga.total)+" con bots",14,Brisa)
  btn(1020+margen,92,227,62,"Embarcar ahora","embarcar",Sol,19)
  # Los perfiles existentes pueden tener un control en la segunda fila.
  # La franja superior, libre en el editor, permite mover sólo este acceso.
  var zona=Rect2(1020+margen,166,227,55)
  for i in controles:
   var pos=hud.puesto(i)
   var alcance=hud.radio_de(i)*(1.38 if i==0 else 1.)+6.
   if pos.distance_squared_to(pos.clamp(zona.position,zona.end))<alcance*alcance:
    zona.position=Vector2(778+margen,95);break
  btn(zona.position.x,zona.position.y,227,55,"Explorar Ámbar","ambar","",18)
  return
 caja(460,19,360,70,"071a2bdf")
 txt(640,48,["GLOBO AEROSTÁTICO","CAÍDA LIBRE","PARACAÍDAS","TIERRA"][v.fase],20,Sol,.5,true)
 txt(640,74,("Salto en %d s"%ceili(v.DURACION-v.tiempo) if globo else ("Buscando terreno firme" if v.fijada else "Altura"))+"   /   %d m"%roundi(v.altura),17,Nube,.5)
 btn(1034+margen,22,144,48,"Acercar" if v.zoom>1.4 else "Alejar","zoom","",16)
 if globo or v.fase==v.LIBRE:
  var x=950+margen if hud.puesto(0).x<640. or globo else 38.-margen
  btn(x,564,290,80,"SALTAR" if globo else "Abrir paracaídas","salto",Sol,24)
 caja(464,644,352,46,"071a2bd9",23)
 if l.marca_vuelo==Vector2.INF:txt(640,674,v.cerca,17,Nube,.5,true)
 else:
  var delta=l.marca_vuelo-v.p
  var ang=delta.angle()-Vector2(sin(v.yaw),cos(v.yaw)).angle()
  var dir=Vector2.UP.rotated(ang)
  var punta=Vector2(530,667)
  for lado in [-1.,1.]:draw_line(punta+dir*12.,punta-dir*9.+dir.orthogonal()*lado*8.,Color(Brisa),3.)
  txt(665,674,"Destino    %d m"%roundi(delta.length()),19,Brisa,.5,true)
func _draw():
 botones.clear()
 if puerto.estado==puerto.PUERTO:lobby()
 elif puerto.estado in [puerto.VUELO,puerto.ESPERA]:vuelo()
