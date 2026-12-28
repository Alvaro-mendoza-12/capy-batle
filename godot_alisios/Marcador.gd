extends Control
const M=preload("res://Combate.gd")
const INK=Color("061928e9")
const ORO=Color("ffd07b")
var d
var fuente=ThemeDB.fallback_font
var tactil=DisplayServer.is_touchscreen_available()
var botones=[]
func _ready():
 mouse_filter=Control.MOUSE_FILTER_IGNORE
 size=Vector2(1280,720)
func txt(s,x,y,sz,col=Color.WHITE,alinear=.5):
 var v=str(s)
 var pos=Vector2(x-alinear*fuente.get_string_size(v,HORIZONTAL_ALIGNMENT_LEFT,-1,sz).x,y)
 draw_string_outline(fuente,pos,v,HORIZONTAL_ALIGNMENT_LEFT,-1,sz,5,Color("041225db"))
 draw_string(fuente,pos,v,HORIZONTAL_ALIGNMENT_LEFT,-1,sz,col)
func caja(x,y,w,h,tono=INK):draw_rect(Rect2(x,y,w,h),tono)
func boton(x,y,w,h,s,tecla,color=Color.WHITE):
 botones.append([Rect2(x,y,w,h),tecla])
 caja(x,y,w,h);caja(x,y+h-3,w,3,color)
 txt(s,x+w*.5,y+h*.5+6,17,color)
func tocar(pt,i):
 for b in botones:
  if b[0].has_point(pt):
   if b[1]==KEY_X:d.mano[i]="X"
   else:d.accion(b[1])
   return true
 if tactil and pt.distance_to(Vector2(124,560))<127:
  d.mano[i]=((pt-Vector2(124,560))/67.).limit_length()
  return true
 return false
func _draw():
 if not is_instance_valid(d) or d.c.luchadores.is_empty():return
 botones=[]
 var c=d.c;var h=c.luchadores[0]
 for j in 2:
  var a=c.luchadores[j];var x=20+796*j
  var tono=Color(M.COLORES[a.id])
  caja(x,16,444,71);caja(x,16,5,71,tono)
  txt(M.NOMBRES[a.id].to_upper(),x+18,48,25,tono,0)
  txt(str(int(a.hp))+" / 100",x+427,47,20,Color.WHITE,1)
  caja(x+18,59,410,13,Color("25405c"));caja(x+18,59,4.1*a.hp,13,tono if a.hp>23 else Color("ff6562"))
  if a.bar>0:caja(x+18,75,a.bar*4.1,5,Color("89eeff"))
  var detalle=a.tag if a.mask>0 else ("Guardia" if a.block else "")
  if a.burn>0:detalle+="   ·   Quemadura"
  if a.slow>0:detalle+="   ·   Lento"
  if a.bar>0:detalle+="   ·   Escudo +"+str(int(a.bar))
  if detalle!="":txt(detalle,x+222,116,20)
 caja(474,16,332,71)
 txt("ALISIOS    /    "+("REPETICIÓN" if d.repetir else "DUELO"),640,44,16,ORO)
 txt(d.nivel.villas[M.ARENAS[d.arena]].name,640,74,22)
 for n in range(c.golpes.size()-1,-1,-1):
  var p=c.golpes[n];var t=c.reloj-p[0]
  if t>.58:break
  var a=d.actores[1-p[1]].n
  var pt=d.ojo.unproject_position(a.global_position+Vector3.UP*1.7)
  txt("−"+str(p[2]),pt.x+(86 if p[1]==0 else -86),maxf(147.,pt.y-120*t),34,ORO if p[2]>24 else Color.WHITE)
 for i in 5:
  var t=h.cd[i+1] if i<4 else 0.
  var s=["Q   Ataque","E   Especial","R   Giro 360°","Espacio   Esquiva","X   Guardia"][i]
  if t>.01:s=s.split("  ")[0]+"    %.1f s"%t
  boton(205+i*175,607,166,46,s,[KEY_Q,KEY_E,KEY_R,KEY_SPACE,KEY_X][i],Color("acc3cc") if t>.01 else Color("a5f6ff"))
 if tactil:
  draw_circle(Vector2(124,560),72,INK)
  var v=Vector2.ZERO
  for a in d.mano.values():
   if a is Vector2:v=a
  draw_circle(Vector2(124,560)+v*48,25,ORO)
 if not d.listo or d.pausa or c.fin>=0:
  var s="EN PAUSA" if d.pausa else "TU PODER   /   "+M.PODER[d.jugador].to_upper()
  if c.fin>=0:s="K.O.    /    VICTORIA DE "+M.NOMBRES[c.luchadores[c.ganador].id].to_upper()
  caja(341,468,598,99)
  txt(s,640,505,26,ORO)
  boton(503,517,274,43,"Continuar" if d.pausa else ("Enter    Volver a luchar" if c.fin>=0 else "Enter    Iniciar duelo"),KEY_ESCAPE if d.pausa else KEY_ENTER)
 elif not tactil:txt("WASD    Mover       •       Arrastra con el botón derecho para girar la cámara       •       Esc    Pausa",640,597,16)
 boton(18,667,173,39,"Tab   Personaje",KEY_TAB)
 boton(201,667,142,39,"C   Rival",KEY_C)
 boton(353,667,169,39,"P   "+("Jugar" if d.repetir else "Ver duelos"),KEY_P)
 boton(533,667,145,39,"M   Isla libre",KEY_M)
 for i in 4:boton(699+58*i,667,49,39,str(i+1),KEY_1+i,ORO if d.arena==i else Color.WHITE)
 boton(945,667,138,39,"Esc   Pausa",KEY_ESCAPE)
 boton(1092,667,169,39,"H   "+("Silenciar" if d.efectos else "Sonido"),KEY_H)
