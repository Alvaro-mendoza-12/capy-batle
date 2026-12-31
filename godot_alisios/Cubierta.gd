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
  if b[0].has_point(p):return b[1]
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
func vuelo():
 var l=puerto;var v=l.viaje
 if l.pausa:
  draw_rect(Rect2(0,0,1280,720),Color("041124ad"))
  caja(414,203,452,307,Tinta,24,"fff3be5d")
  txt(640,277,"En pausa",32,Nube,.5,true)
  btn(460,313,360,66,"Continuar","pausa",Sol)
  btn(460,393,360,66,"Volver a cubierta" if l.desde_cubierta else "Volver al puerto","salir")
  return
 if l.estado==l.ESPERA:
  caja(458,19,364,58,"071a2bd9",24,"e9c4799b")
  cir(490,48,18,"cfedd43a",3.)
  draw_arc(Vector2(490,48),18,-PI*.5,TAU*l.isla_espera.restante/l.isla_espera.DURACION-PI*.5,34,Color(Sol),3.,true)
  txt(490,55,str(ceili(l.isla_espera.restante)),20,Sol,.5,true)
  txt(658,55,"Puerto Brisa   ·   Embarque",20,Nube,.5,true)
  caja(39,28,243,71,"071a2be9")
  txt(58,57,l.Tripulacion.NOMBRES[l.tripulante],21,Nube,0,true)
  txt(58,81,["Individual","Dúos","Escuadra"][l.modo]+"  ·  "+str(l.s.c.liga.total)+" con bots",16,Brisa)
  btn(1091,32,151,54,"Pausa","pausa")
  btn(976,584,251,69,"Embarcar ahora","embarcar",Sol,21)
  btn(1038,486,189,64,"Saltar","salto")
  cir(151,551,91,"081a2a9f");cir(151,551,78,"c6fffccf",2.)
  cir(151+l.mando.x*78,551+l.mando.y*78,30,"fff4c3ef")
  if l.isla_espera.reloj<2.7 and l.mando.is_zero_approx():
   caja(417,634,446,46,"081a2abf",23)
   txt(640,665,"Usa la palanca y arrastra para mirar",18,Nube,.5)
  return
 caja(31,27,224,273,"071a2bea",16)
 draw_texture_rect(l.s.ui.carta,Rect2(41,37,204,204),false)
 var p=Vector2(143,139)+v.p*.051
 var a=Vector2(143,139)+v.origen*.051
 var b=Vector2(143,139)-v.origen*.051
 draw_dashed_line(a,b,Color("fff5ad"),2,7)
 cir(p.x,p.y,7,Tinta);cir(p.x,p.y,4,Sol)
 draw_line(p,p+Vector2(sin(v.yaw),cos(v.yaw))*15,Color(Sol),3,true)
 txt(143,275,v.cerca,15,Nube,.5,true)
 caja(420,31,440,78,"071a2be9",14)
 txt(640,64,["GLOBO  AEROSTÁTICO","CAÍDA  LIBRE","PARACAÍDAS","TIERRA"][v.fase],21,Sol,.5,true)
 txt(640,91,("Salto en %d s"%ceili(v.DURACION-v.tiempo) if v.fase==v.GLOBO else ("Buscando terreno firme" if v.fijada else "Guía el descenso"))+"    /    %d m"%roundi(v.altura),17,Nube,.5)
 btn(1091,32,151,54,"Pausa","pausa")
 btn(1091,98,151,54,"Acercar" if v.zoom>1.4 else "Ampliar","zoom")
 if v.fase==v.GLOBO:btn(957,575,270,86,"SALTAR","salto",Sol,26)
 elif v.fase==v.LIBRE:btn(932,575,295,86,"Abrir paracaídas","salto",Sol,23)
 if v.fase!=v.GLOBO:
  cir(151,551,97,"081a2a9f");cir(151,551,78,"c6fffccf",2.)
  cir(151+l.mando.x*78,551+l.mando.y*78,30,"fff4c3ef")
 caja(415,636,450,46,"081a2adf",23)
 txt(640,666,"Arrastra para mirar y toca Saltar" if v.fase==v.GLOBO else "Usa la palanca y arrastra para mirar",18,Nube,.5)
func _draw():
 botones.clear()
 if puerto.estado==puerto.PUERTO:lobby()
 elif puerto.estado in [puerto.VUELO,puerto.ESPERA]:vuelo()
