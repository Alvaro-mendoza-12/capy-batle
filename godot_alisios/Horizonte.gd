extends Control
const Pantalla=preload("res://Pantalla.gd")
const Sello=preload("res://Insignias.gd")
var desde_cubierta=false
var movil=OS.has_feature("android") or "--movil" in OS.get_cmdline_user_args()
var concentrando=false
const CAT=preload("res://Catalogo.gd")
var armeria=false
var fichas=[]
const cfg="user://alisios_hud_v3.cfg"
const partidas=preload("res://Combate.gd")
const azul="091930df"
const oro="ffcf68"
const agua="64e3ff"
const blanco="ffffff"
const tonos=["25e5fc","ff8139","7bacff","dc97ff","b1f375","ff7299","ffb945"]
const centros=[[113,548],[1172,505],[1039,555],[935,617],[1200,373],[967,438],[1148,640],[850,519],[1231,42],[1089,349],[113,399],[258,631],[1183,265],[261,515],[1041,654],[1064,443]]
const teclas=["Mover","Disparar","Poder","Rodar","Recarga","Espada","Saltar","Curar","Ajustes","Recoger","Correr","Mochila","Mira","Gesto","Agacharse","Tumbarse"]
const hit=[65,52,43,33,32,32,33,32,24,33,39,36,34,29,32,32]
var tab=0
var calidad=2
var limite=60
var medidor=false
var botin_auto=true
var piel=0
var precision=.65
var correr=false
var mira=false
var fps=-1
var p95_ms=-1
var informe=[]
var zum=.0
var retro=0.
var puntos=[]
var escala=1.
var opacidad=.83
var nivel=0
var cam=1.
var sonido=true
var partes=[]
var mapa=false
var bolsa=false
var ajuste=false
var editar=false
var cap=-1
var carta:ImageTexture
var fuente=ThemeDB.fallback_font
var cmd=[]
var datos={}
var piloto=0
var subtitulo=""
var espectador=true
var inicio=true
var tip=""
func _init():
 resetear()
func _ready():
 Pantalla.instalar(self)
 size=Vector2(1280,720);mouse_filter=Control.MOUSE_FILTER_IGNORE
 var im=Image.new()
 im.load_png_from_buffer(FileAccess.get_file_as_bytes("res://Carta.bin"));carta=ImageTexture.create_from_image(im)
 fichas.resize(45)
 cargar()
func miniatura(id):
 if fichas[id]==null:
  var img=Image.new()
  var ruta="res://fichas/%02d.png"%id
  var ok
  if movil or not FileAccess.file_exists(ruta):
   ok=img.load_webp_from_buffer(FileAccess.get_file_as_bytes("res://movil/%02d.bin"%id))
  else:
   ok=img.load_png_from_buffer(FileAccess.get_file_as_bytes(ruta))
  if ok!=OK:return null
  img.generate_mipmaps()
  fichas[id]=ImageTexture.create_from_image(img)
 return fichas[id]
# Tres diseños por dispositivo. Todos los tamaños y posiciones están en 1280 x 720.
var tamanos=[]
var tintas=[]
var perfiles=[]
var perfil=0
var elegido=6
var anteriores=[]
var original={}
var gesto_actual={}
var observar=false
var desplazamiento=Vector2.ZERO
var dedo=-99
var accion_ed=""
var plegado=false
var aviso_ed=""
func puesto(i):
 var p=Vector2(puntos[i][0],puntos[i][1])
 if not editar and not inicio and not ajuste and not mapa and not bolsa:
  var extra=Pantalla.margen(self)
  if p.x<330.:p.x-=extra
  elif p.x>825.:p.x+=extra
 return p
func radio_de(i):
 return float(hit[i])*float(tamanos[i])
func tomar_diseno():
 return [puntos.duplicate(true),tamanos.duplicate(),tintas.duplicate()]
func aplicar_diseno(a):
 puntos=a[0].duplicate(true);tamanos=a[1].duplicate();tintas=a[2].duplicate()
func fabrica(n):
 var sitios=centros.duplicate(true)
 if n==1:
  for j in sitios.size():
   if j!=8:sitios[j][0]=1280-sitios[j][0]
  sitios[1]=[110,491];sitios[7]=[412,485];sitios[12]=[250,252];sitios[3]=[316,632]
 if n==2:
  sitios[1]=[279,244];sitios[10]=[111,381];sitios[6]=[1132,499];sitios[2]=[1032,571]
 var tam=[];var al=[]
 for i in centros.size():
  tam.append((1.23 if i==1 and n==2 else 1.));al.append(1. if i==8 else .86)
 return [sitios,tam,al]
func resetear():
 escala=1.;opacidad=.86;cam=1.;sonido=true;precision=.65;calidad=0 if movil else 2;limite=30 if movil else 60;medidor=false;botin_auto=true;piel=0
 perfiles=[fabrica(0),fabrica(1),fabrica(2)];perfil=0;aplicar_diseno(perfiles[0])
func cabe(k,v,r):
 var margen=r+6
 if v.x<margen or v.x>1280.-margen or v.y<margen or v.y>720.-margen:return false
 var hueco=k==8 and v.x>1200 and v.y<50 and r<=30.
 if not hueco:
  if v.y<172+margen:return false
  if Rect2(17,178,180,99).grow(margen).has_point(v):return false
  if Rect2(370,597,445,107).grow(margen).has_point(v):return false
 for i in puntos.size():
  if k!=i and puesto(i).distance_to(v)<r+radio_de(i)+7.:return false
 return true
func mover(k,v):
 var r=radio_de(k)+6.
 var p=v.round().clamp(Vector2(r,r),Vector2(1280.-r,720.-r))
 if not cabe(k,p,radio_de(k)):return false
 puntos[k]=[p.x,p.y]
 return true
func ajustar(k,objetivo):
 var v=clampf(snappedf(objetivo,.01),.60,1.80)
 var previo=tamanos[k]
 if v>previo:
  while v>previo+.0001 and not cabe(k,puesto(k),hit[k]*v):v-=.01
  v=maxf(previo,v)
 tamanos[k]=snappedf(v,.01)
 aviso_ed="Sin espacio" if v<objetivo-.009 else ""
func cambiar_escala(inc):
 escala=clampf(escala+inc,.7,1.2)
 for i in puntos.size():
  if i!=8:ajustar(i,escala)
const portada_cfg="res://alisios_hud_v3.cfg"
func extender(a,n):
 if not a is Array or a.size()!=3:return
 for fila in a:
  if not fila is Array or fila.size()!=14:return
 var anterior=tomar_diseno()
 if not a[0].all(func(pt):return pt is Array and pt.size()==2 and (pt[0] is float or pt[0] is int) and (pt[1] is float or pt[1] is int)):return
 if not a[1].all(func(z):return z is float or z is int):return
 aplicar_diseno(a)
 for i in [14,15]:
  var ori=fabrica(n)[0][i];var pos=Vector2(ori[0],ori[1]);var best=1.e9
  if not cabe(i,pos,32):
   for k in 23:
    for j in 48:
     var v=Vector2(49+j*25,202+21*k)
     if v.distance_squared_to(pos)<best and cabe(i,v,32):
      ori=[v.x,v.y];best=v.distance_squared_to(pos)
  puntos.append(ori);tamanos.append(1.);tintas.append(.86)
 a[0]=puntos;a[1]=tamanos;a[2]=tintas
 aplicar_diseno(anterior)
func distribucion_valida(a):
 if not a is Array or a.size()!=3:return false
 for fila in a:
  if not fila is Array or fila.size()!=centros.size():return false
 for i in centros.size():
  if not a[0][i] is Array or a[0][i].size()!=2:return false
  for val in [a[0][i][0],a[0][i][1],a[1][i],a[2][i]]:
   if not (val is int or val is float) or not is_finite(val):return false
  if a[1][i]<.59999 or a[1][i]>1.80001 or a[2][i]<.09999 or a[2][i]>1.00001:return false
 var prev=tomar_diseno()
 aplicar_diseno(a)
 var valido=true
 for i in centros.size():
  if not cabe(i,puesto(i),radio_de(i)-.001):valido=false
 aplicar_diseno(prev)
 return valido
func importar_hud(ruta=portada_cfg):
 # Aplica la propuesta al editor abierto. Solo "Guardar" modifica el diseño persistente.
 var f=ConfigFile.new()
 if not editar or f.load(ruta)!=OK:return false
 var entrada=f.get_value("hud","perfiles",[])
 var activo=f.get_value("hud","perfil",-1)
 if not entrada is Array or entrada.size()!=3 or not activo is int or activo<0 or activo>2:return false
 for esquema in entrada:
  extender(esquema,entrada.find(esquema))
  if not distribucion_valida(esquema):return false
 var respaldo=instantanea()
 perfiles=entrada.duplicate(true);perfil=activo;aplicar_diseno(perfiles[perfil]);anotar(respaldo)
 aviso_ed="Diseño importado"
 return true
func guardar(ruta=cfg):
 perfiles[perfil]=tomar_diseno()
 var f=ConfigFile.new()
 for k in ["puntos","escala","opacidad","cam","sonido","precision","calidad","limite","medidor","botin_auto","piel","perfiles","perfil"]:f.set_value("hud",k,get(k))
 return f.save(ruta)
func cargar(ruta=cfg):
 var f=ConfigFile.new()
 if f.load(ruta)!=OK:
  if ruta==cfg and movil:calidad=0;limite=30
  return
 # Aislar los ajustes defectuosos. Un campo inválido no debe borrar los perfiles.
 for k in ["sonido","medidor","botin_auto"]:
  var valor=f.get_value("hud",k,get(k))
  if valor is bool:set(k,valor)
 for k in ["calidad","limite","piel"]:
  var opciones=[30,45,60] if k=="limite" else [0,1,2]
  var valor=f.get_value("hud",k,get(k))
  if valor is int and valor in opciones:set(k,valor)
 var limites={"escala":[.7,1.2],"opacidad":[.42,1.],"cam":[.3,2.5],"precision":[.2,1.4]}
 for k in limites:
  var valor=f.get_value("hud",k,get(k))
  if (valor is float or valor is int) and is_finite(valor):
   set(k,clampf(valor,limites[k][0],limites[k][1]))
 var anteriores_cfg=f.get_value("hud","perfiles",[])
 if anteriores_cfg is Array and anteriores_cfg.size()==3:
  perfiles=anteriores_cfg
  var activo=f.get_value("hud","perfil",0)
  perfil=clampi(activo,0,2) if activo is int else 0
  for i in 3:
   var a=perfiles[i]
   extender(a,i)
   if not distribucion_valida(a):perfiles[i]=fabrica(i)
 else:
  var legado=f.get_value("hud","puntos",[])
  if not legado is Array or legado.size() not in [14,16]:return
  var propuesta=fabrica(0)
  for i in legado.size():
   propuesta[0][i]=legado[i]
   if i!=8:propuesta[1][i]=escala;propuesta[2][i]=opacidad
  if not distribucion_valida(propuesta):return
  perfiles[0]=propuesta;perfil=0
 aplicar_diseno(perfiles[perfil])
func instantanea():
 perfiles[perfil]=tomar_diseno()
 return {perfil=perfil,perfiles=perfiles.duplicate(true),elegido=elegido}
func recuperar(a):
 perfil=a.perfil;perfiles=a.perfiles.duplicate(true);elegido=a.elegido;aplicar_diseno(perfiles[perfil])
func entrar_editor():
 original=instantanea();anteriores.clear();editar=true;plegado=false;aviso_ed="";dedo=-99;accion_ed=""
func salir_editor(aceptar):
 if not aceptar and not original.is_empty():recuperar(original)
 perfiles[perfil]=tomar_diseno();editar=false;dedo=-99;accion_ed="";anteriores.clear()
func anotar(antes):
 if antes.perfiles==instantanea().perfiles and antes.perfil==perfil:return
 anteriores.append(antes)
 if anteriores.size()>48:anteriores.pop_front()
func editar_opcion(code):
 aviso_ed=""
 if code=="edplegar":plegado=not plegado;return
 if code=="edundo":
  if anteriores:recuperar(anteriores.pop_back())
  return
 var pre=instantanea()
 if code.begins_with("edperfil"):
  perfil=int(code.right(1));aplicar_diseno(perfiles[perfil])
 elif code=="edorigen":aplicar_diseno(fabrica(perfil))
 elif code=="edmas" or code=="edmenos":ajustar(elegido,tamanos[elegido]+(.05 if code=="edmas" else -.05))
 elif code=="edclaro" or code=="edoscuro":tintas[elegido]=clampf(tintas[elegido]+(.05 if code=="edclaro" else -.05),.10,1.)
 anotar(pre)
func iniciar_edicion(id,pos):
 if dedo!=-99:return ""
 var b=tocar(pos)
 if b is String and b not in ["edtam","edalfa"]:return b
 if b is int and b<0:return ""
 dedo=id;aviso_ed=""
 if b is int:
  elegido=b;accion_ed="pos";desplazamiento=puesto(b)-pos
 else:accion_ed=b
 gesto_actual=instantanea()
 if accion_ed!="pos":deslizar(id,pos)
 return ""
func deslizar(id,pos):
 if id!=dedo:return
 var w=clampf((pos.x-365.)/267.,0.,1.)
 if accion_ed=="pos":
  aviso_ed="" if mover(elegido,pos+desplazamiento) else "Sin espacio"
 elif accion_ed=="edtam":ajustar(elegido,.60+w*1.20)
 elif accion_ed=="edalfa":tintas[elegido]=snappedf(.10+.90*w,.01)
func terminar_edicion(id):
 if dedo!=id:return
 anotar(gesto_actual);dedo=-99;accion_ed=""
func degradar(inicio0,trans):
 for n in range(inicio0,cmd.size()):
  var a=cmd[n]
  var i=[5,5,4,5,-1,5,-1][a[0]]
  if i<0:continue
  var c=Color(a[i]);c.a*=trans;a[i]=c.to_html()
func boton_ed(x,y,w,h,s,k,activo=false,primary=false):
 partes.append([Rect2(x,y,w,h),k])
 placa(x,y,w,h,oro if primary else ("145971" if activo else "1a334b"),7)
 txt(x+w*.5,y+h*.5+6,s,17,"0a1d30" if primary else (agua if activo else blanco))
func correr_panel(desde,elementos,dx):
 for n in range(desde,cmd.size()):
  cmd[n][1]+=dx
  if cmd[n][0]==3:cmd[n][3]+=dx
 for n in range(elementos,partes.size()):
  partes[n][0].position.x+=dx
func panel_ed():
 var pos=puesto(elegido);var rr=radio_de(elegido)
 if accion_ed=="pos":
  li(pos.x,0,pos.x,720,"82efff88",1.6);li(0,pos.y,1280,pos.y,"82efff88",1.6)
 cir(pos.x,pos.y,rr+6,oro,3.2)
 for j in 4:
  var e=pos+Vector2.RIGHT.rotated(PI*.5*j)*(rr+6)
  cir(e.x,e.y,5.8,"132333");cir(e.x,e.y,3.9,oro)
 var tx=clampf(pos.x,57.,1223.);var ty=pos.y+rr+30 if pos.y<615 else pos.y-rr-20
 placa(tx-54,ty-18,108,25,"122035ea",6);txt(tx,ty,teclas[elegido],15,oro)
 var head0=cmd.size();var headp=partes.size()
 placa(299,11,682,64,"041226ed",13);placa(300,10,680,62,"0a2036fc",12)
 txt(327,48,"HUD",22,agua,0.)
 for i in 3:boton_ed(389+i*56,21,49,40,"0"+str(i+1),"edperfil"+str(i),perfil==i)
 boton_ed(565,21,105,40,"Deshacer","edundo")
 boton_ed(679,21,77,40,"Base","edorigen")
 boton_ed(765,21,95,40,"Cancelar","cancelar")
 boton_ed(868,21,99,40,"Guardar","listo",false,true)
 correr_panel(head0,headp,-130)
 if plegado:
  boton_ed(548,79,184,37,"Mostrar ajustes","edplegar",true)
  return
 var idc=cmd.size();var idp=partes.size()
 placa(330,81,620,150,"0513246e",14);placa(330,78,620,148,"091c32f7",14)
 rect(353,122,574,1,"395269")
 txt(354,108,teclas[elegido].to_upper(),19,oro,0.)
 txt(499,107,["Clásico","Zurdo","Tres dedos"][perfil]+"    /    "+("Arrastra el botón" if aviso_ed=="" else aviso_ed),15,"b0cde6",0.)
 boton_ed(831,87,98,30,"Ocultar","edplegar",true)
 for k in 2:
  var y=149+48*k
  var v=tamanos[elegido] if k==0 else tintas[elegido]
  var u=(v-.60)/1.2 if k==0 else (v-.1)/.9
  var tono=oro if k==0 else agua
  txt(353,y+6,["Tamaño","Opacidad"][k],18,blanco,0.)
  boton_ed(443,y-18,36,36,"−",["edmenos","edoscuro"][k])
  boton_ed(778,y-18,36,36,"+",["edmas","edclaro"][k])
  placa(495,y-4,267,8,"365069",4);placa(495,y-4,267*u,8,tono,4)
  cir(495+267*u,y,13,"07162c");cir(495+267*u,y,10,tono);cir(495+267*u,y,4,blanco)
  partes.append([Rect2(482,y-21,294,42),["edtam","edalfa"][k]])
  txt(922,y+7,str(roundi(100*v))+" %",21,tono,1.)
 correr_panel(idc,idp,-130)
func placa(x,y,w,h,c=azul,rr=8.):cmd.append([5,x,y,w,h,c,rr])
func trazo(x,y,f,pts,col,g=3.):
 for k in range(2,pts.size(),2):
  li(x+pts[k-2]*f,y+pts[k-1]*f,x+pts[k]*f,y+pts[k+1]*f,col,g*f)
func rect(x,y,w,h,c=azul):cmd.append([0,x,y,w,h,c])
func txt(x,y,s,z,c=blanco,a=.5):cmd.append([1,x,y,str(s),z,c,a])
func cir(x,y,r,c,w=-1.):cmd.append([2,x,y,r,c,w])
func li(x,y,u,v,c,w=2.):cmd.append([3,x,y,u,v,c,w])
func btn(x,y,w,h,s,k,cl=blanco):
 partes.append([Rect2(x,y,w,h),k]);placa(x,y,w,h,"163653fa");rect(x+6,y+h-3,w-12,3,cl);txt(x+w/2,y+h*.5+6,s,18,cl)
func tocar(p):
 if concentrando:return 2 if p.distance_to(puesto(2))<=radio_de(2)+3 else "nada"
 for b in partes:
  if b[0].has_point(p):return b[1]
 if editar and not plegado and Rect2(200,78,620,148).has_point(p):return -1
 if ajuste or inicio or mapa or bolsa or armeria or (espectador and not editar):return "nada"
 for i in puntos.size():
  if i in [4,5,12] and not editar and datos.has("heroes") and datos.heroes[piloto].get("actual",0)<0:continue
  if p.distance_to(puesto(i))<=radio_de(i)+3:return i
 return -1
func puno(x,y,f,c):
 # Cuatro nudillos y el pulgar cruzado forman el icono de mano cerrada.
 for k in 4:
  var a=[-11,-15,-14,-10][k]
  placa(x+(-15+8*k)*f,y+a*f,6.7*f,(-a+2)*f,c,2.8*f)
 placa(x-14*f,y+3*f,29*f,10*f,c,3*f)
 placa(x-10*f,y+10*f,21*f,6*f,c,2*f)
 trazo(x,y,f,[-14,1,-6,1,0,0],"091729",7.)
 trazo(x,y,f,[-15,7,-15,1,-6,-1,0,-1],c,4.5)
func ficha(x,y,w,n,estilo=-1):
 if n>=0:cmd.append([6,x,y,w,n+15*((0 if espectador else piel) if estilo<0 else estilo)])
func selector(h,x=842,y=84,grande=false):
 var lista=h.get("slots",[[-1,0,0],[-1,0,0]]);var sel=h.get("sel",-1)
 for i in 3:
  var u=x+i*163;var w=156 if i<2 else 80;var activo=sel==(i if i<2 else -1)
  var contorno=oro if activo else "5485a3ba"
  var tinta=oro if activo else "d4e8f4"
  placa(u,y,w,74,contorno,10)
  placa(u+2,y+2,w-4,70,"2d2921f9" if activo else "071830f7",8)
  if activo:placa(u+w*.32,y+70,w*.36,4,oro,2)
  if h.get("pendiente",-2)==(i if i<2 else -1):placa(u+w*.32,y+70,w*.36,4,agua,2)
  if not editar and not espectador:partes.append([Rect2(u,y,w,74),["slot0","slot1","libre0"][i]])
  if i==2:
   puno(u+40,y+27,1.02,tinta)
   txt(u+40,y+62,"PUÑOS",15,tinta)
  else:
   var iz=int(lista[i][0])
   placa(u+8,y+8,21,21,"675537" if activo else "244263",5)
   txt(u+18,y+24,str(i+1),15,tinta)
   if iz>=0:
    ficha(u+34,y+2,103,iz)
    txt(u+10,y+62,CAT.NOM[iz],16,tinta,0.)
    txt(u+w-10,y+62,"%d/%d"%[int(lista[i][1]),int(lista[i][2])],15,"ff856d" if int(lista[i][1])==0 else blanco,1.)
   else:
    trazo(u+80,y+29,1.,[-9,0,9,0],"9fb9cc",3.)
    trazo(u+80,y+29,1.,[0,-9,0,9],"9fb9cc",3.)
    txt(u+78,y+60,"Vacía",15,"adc4d7")
func vitrina(h):
 rect(0,0,1280,720,"041123e9");placa(53,30,1174,664,"0b2038fc",15)
 txt(86,82,"ARMERÍA",32,blanco,0.)
 txt(282,80,"PRÁCTICA     /     EQUIPA UNA DE LAS 15 ARMAS",17,agua,0.)
 btn(1044,48,151,45,"Volver","armeria",oro)
 for k in 15:
  var x=85+(k%5)*224;var y=119+int(k/5.)*164;var color=CAT.COLOR[k]
  var en=h.slots[0][0]==k or h.slots[1][0]==k
  var actual=h.actual==k
  placa(x,y,211,152,oro if actual else ("448c9e" if en else "183453"),11)
  placa(x+2,y+2,207,148,"142e47" if not actual else "35302b",10)
  txt(x+14,y+24,CAT.NOM[k],18,oro if actual else blanco,0.)
  txt(x+198,y+24,"EN USO" if actual else ("EQUIPO" if en else "%02d"%(k+1)),13,color,1.)
  ficha(x+15,y+30,181,k)
  rect(x+16,y+113,178,2,color)
  txt(x+14,y+138,CAT.TIPOS[k],14,"deeeff",0.)
  txt(x+199,y+138,str(CAT.MAG[k]),16,color,1.)
  partes.append([Rect2(x,y,211,152),"elegir"+str(k)])
 txt(86,657,"Las dos ranuras guardan su munición. Al probar otra arma se sustituye la seleccionada.",18,"c5ddec",0.)
func icon(i,x,y,r):
 if i==2:
  Sello.emblema(self,piloto%7,x,y,r)
  return
 var color=oro if i==2 or i==9 else blanco
 if i==10 or i==12:color=oro if (correr if i==10 else mira) else agua
 var activo=i>=14 and datos.has("heroes") and datos.heroes[piloto].get("postura",0)==i-13
 if i>=14:color=oro if activo else blanco
 var a=Color("865623" if activo else "061429",.58 if movil and not editar and not activo else .88).to_html()
 cir(x,y,r+2,"05142938");cir(x,y,r,a);cir(x,y,r-2,Color(color).to_html(),2.)
 var f=r/36.
 if i==10:
  cir(x+7*f,y-16*f,5*f,color)
  for pts in [[4,-9,-3,3,7,10,4,20],[-3,3,-10,14,-20,12],[-15,-5,-6,-11,3,-8,10,-1,18,-6]]:trazo(x,y,f,pts,color,4.2)
  trazo(x,y,f,[-23,2,-13,2],color,2.)
  if not editar:txt(x,y+r+15,"AUTO" if correr else "CORRER",14,color)
 elif i==11:
  cir(x,y-13*f,7*f,blanco,3*f)
  placa(x-14*f,y-14*f,28*f,32*f,blanco,7*f)
  placa(x-11*f,y-10*f,22*f,13*f,"243d57",4*f)
  placa(x-11*f,y+6*f,22*f,9*f,"243d57",3*f)
  for j in [-1,1]:li(x+j*18*f,y,x+j*18*f,y+12*f,blanco,4*f)
  li(x-5*f,y-4*f,x+5*f,y-4*f,oro,3*f)
 elif i==12:
  cir(x,y,15*f,color,3*f);cir(x,y,2.5*f,oro)
  for j in 4:
   var v=Vector2.RIGHT.rotated(j*PI*.5)*f
   li(x+v.x*9,y+v.y*9,x+v.x*23,y+v.y*23,color,2.7*f)
 elif i==14 or i==15:
  if i==14:
   cir(x+6*f,y-16*f,5*f,color)
   for pts in [[3,-9,-6,3,9,6,5,15,12,15],[-5,4,-13,13,-18,13],[1,-8,9,-3,19,-5]]:trazo(x,y,f,pts,color,4.3)
  else:
   cir(x+11*f,y-7*f,5*f,color)
   for pts in [[-21,5,-10,1,-2,4,5,-2],[4,0,11,4,23,2]]:trazo(x,y,f,pts,color,4.9)
  li(x-18*f,y+20*f if i==14 else y+12*f,x+18*f,y+20*f if i==14 else y+12*f,agua,2.1*f)
 elif i==13:
  cir(x,y,18*f,color,3*f)
  for j in [-1,1]:cir(x+6*j*f,y-4*f,2*f,color)
  trazo(x,y,f,[-9,4,-4,9,4,9,9,4],oro,3.)
 elif not editar and (i==1 or i==5) and datos.heroes[piloto].get("actual",0)<0:
  puno(x,y,1.02*f,blanco)
 elif i==1:
  trazo(x,y,f,[-13,4,3,-12,13,-13,12,-3,-4,13,-13,4],blanco,3.6)
  for j in [0,4,9]:trazo(x,y,f,[-9-j,j,0-j,9+j],color,2.7)
 elif i==8:
  cir(x,y,13*f,blanco,6*f)
  for j in 8:
   var q=Vector2.RIGHT.rotated(j*.7854)*f
   li(x+q.x*14,y+q.y*14,x+q.x*22,y+q.y*22,blanco,7*f)
 elif i==7:
  rect(x-5*f,y-16*f,10*f,32*f,"7bf2bc");rect(x-16*f,y-5*f,32*f,10*f,"7bf2bc")
 elif i==5:
  li(x-15*f,y+15*f,x+14*f,y-14*f,blanco,5*f)
  li(x-15*f,y-2*f,x+2*f,y+15*f,blanco,3*f)
  li(x+14*f,y-14*f,x+19*f,y-19*f,agua,3*f)
 elif i==0:
  cir(x,y,r*.46,"ffffff58");cir(x,y,r*.46,"ffffffbb",2.)
  for j in 4:
   var d=Vector2.RIGHT.rotated(j*PI*.5)
   li(x+d.x*r*.63,y+d.y*r*.63,x+d.x*r*.84,y+d.y*r*.84,blanco,4.)
 elif i==4:
  for j in [-1,0,1]:
   rect(x+10*j*f-3*f,y-8*f,6*f,19*f,blanco);cir(x+10*j*f,y-8*f,3*f,oro)
 elif i==9:
  rect(x-15*f,y-11*f,30*f,22*f,oro);rect(x-16*f,y-3*f,32*f,3*f,azul);rect(x-4*f,y-4*f,8*f,7*f,blanco)
 elif i==6:
  for j in [-1.,1.]:li(x,y-14*f,x+j*14*f,y+f,blanco,4*f)
  li(x,y-12*f,x,y+15*f,blanco,4*f)
 else:
  for j in [-1,1]:
   li(x+j*12*f,y-9*f,x+j*2*f,y,blanco,4*f)
   li(x+j*2*f,y,x+j*12*f,y+9*f,blanco,4*f)
func atlas(x,y,w,grande=false):
 var d=datos
 if d.get("cerco",false):
  var mid=Vector2(x+w*.5,y+w*.5);var escala=w/160.
  var foco=Vector2(d.mx,d.my)
  rect(x-5,y-5,w+10,w+10,azul);rect(x,y,w,w,"153853")
  for i in range(1,8):
   var l=w*i/8.
   li(x+l,y,x+l,y+w,"a1daff21",1);li(x,y+l,x+w,y+l,"a1daff21",1)
  for b in d.plano:
   var p=Vector2(b[0],b[1])-foco
   if maxf(absf(p.x),absf(p.y))>71:continue
   var v=Vector2.RIGHT.rotated(b[4])*b[2]*escala
   var z=mid+p*escala
   li(z.x-v.x,z.y-v.y,z.x+v.x,z.y+v.y,"638594",2*b[3]*escala)
   li(z.x-v.x,z.y-v.y,z.x+v.x,z.y+v.y,"263e57",1.45*b[3]*escala)
  cir(mid.x,mid.y,maxf(1,d.rad*escala),"defff6",2.2)
  if d.sig>0:cir(mid.x,mid.y,d.sig*escala,oro,1.5)
  for h in d.heroes:
   if not h.vivo or (not espectador and h.id!=piloto and h.get("grupo",h.id)!=datos.heroes[piloto].get("grupo",piloto)):continue
   var pos=mid+(Vector2(h.x,h.y)-foco).limit_length(74.)*escala
   var r=7 if grande else 3
   cir(pos.x,pos.y,r+2,azul);cir(pos.x,pos.y,r,tonos[h.id%7])
   if h.id==piloto:cir(pos.x,pos.y,r+4,blanco,2)
   if grande:txt(pos.x,pos.y+26,partidas.NOMBRES[h.id%7],15,blanco)
  return
 rect(x-5,y-5,w+10,w+10,azul);cmd.append([4,x,y,w])
 var z=w/4000.;var cx=x+w*.5;var cy=y+w*.5
 var m=cx+d.mx*z;var n=cy+d.my*z
 cir(m,n,d.rad*z,"f3ffff",3 if grande else 1.65)
 cir(cx+d.get("nx",d.mx)*z,cy+d.get("ny",d.my)*z,d.sig*z,oro,1.7 if grande else 1.)
 if grande:
  for t in d.lugares:
   txt(cx+t[0]*z,cy+t[1]*z-9,t[2],15,"fff6db")
 for h in d.heroes:
  if not h.vivo or (not espectador and h.id!=piloto and h.get("grupo",h.id)!=datos.heroes[piloto].get("grupo",piloto)):continue
  var px=cx+h.x*z;var py=cy+h.y*z;var r=7 if grande else 4
  cir(px,py,r+2,"101e38");cir(px,py,r,tonos[h.id%7])
  if h.id==piloto:cir(px,py,r+4,blanco,2)
  if grande:txt(px,py+25,partidas.NOMBRES[h.id%7],14,blanco)
func ajustes():
 rect(0,0,1280,720,"050f24c9");placa(219,63,842,592,"091a30fa",18)
 if not informe.is_empty():
  txt(263,123,"RENDIMIENTO",30,blanco,0.)
  btn(839,87,178,47,"Volver","regresar_fps",oro)
  txt(265,163,"Esta ronda   ·   Solo en este dispositivo   ·   Sin menús ni pausas",17,agua,0.)
  var x=[275,476,590,697,826,956]
  var titulos=["Etapa","Seg.","FPS","P95 ms","Pico ms",">100 ms"]
  for j in titulos.size():txt(x[j],218,titulos[j],18,agua,0. if j==0 else .5)
  for i in informe.size():
   var y=233+i*52
   placa(260,y,754,47,"103551" if i%2==0 else "0c2840",8)
   for j in x.size():txt(x[j],y+30,informe[i][j],19,oro if j==2 else blanco,0. if j==0 else .5)
  txt(265,531,"P95 indica cuánto tardó en completarse el 95 % de los cuadros.",17,blanco,0.)
  txt(265,561,"La última columna cuenta los cuadros que tardaron más de 100 ms.",17,blanco,0.)
  txt(265,608,"Para medir desde el puerto, deja el medidor activo e inicia otra partida.",17,agua,0.)
  return
 txt(263,122,"AJUSTES",33,blanco,0.);btn(878,87,139,47,"Guardar","cerrar",oro)
 for i in 3:btn(259+i*255,158,246,51,["Controles","Imagen y FPS","Arsenal"][i],"tab"+str(i),oro if tab==i else agua)
 if tab==0:
  placa(262,231,740,72,"103551",9)
  txt(282,259,"Distribución del HUD",21,blanco,0.)
  txt(282,283,"Mueve, agranda o atenúa cada botón",16,"afcde5",0.)
  btn(743,243,241,47,"Editar HUD","mover",oro)
  for i in [2,3]:
   var y=236+52*i
   txt(268,y,["Tamaño de botones","Opacidad","Giro de cámara","Sensibilidad al apuntar"][i],20,blanco,0.)
   btn(697,y-27,62,40,"−","menos"+str(i));txt(849,y,str(roundi([escala,opacidad,cam,precision][i]*100))+" %",20,agua)
   btn(940,y-27,62,40,"+","mas"+str(i))
  btn(262,456,356,50,"Sonido   "+("Sí" if sonido else "No"),"audio")
  if FileAccess.file_exists(portada_cfg):btn(633,456,369,50,"Importar diseño del navegador","importar",agua)
  else:btn(633,456,369,50,"Diseño   /   "+["Clásico","Zurdo","Tres dedos"][perfil],"mover",agua)
 elif tab==1:
  for i in 2:
   var y=259+88*i
   txt(266,y+12,["Detalle 3D","Límite de FPS"][i],20,blanco,0.)
   for j in 3:
    var txt0=[["Ligero","Equilibrado","Alto"],["30","45","60"]][i][j]
    btn(505+j*168,y-20,160,50,txt0,("cal" if i==0 else "fps")+str(j),oro if j==[calidad,[30,45,60].find(limite)][i] else blanco)
  btn(263,407,302,49,"Medidor    "+("Activo" if medidor else "Oculto"),"medidor",agua)
  if medidor:btn(610,407,391,49,"Rendimiento por etapa","informe",oro)
  else:txt(612,437,"Escala del mundo   "+["Adaptativa" if movil else "70 %","85 %","100 %"][calidad],19,agua,0.)
  txt(266,484,["Menos hierba y destellos rivales. Tu habilidad conserva su detalle.","Más vegetación y efectos en los combates cercanos.","Praderas densas y mayor distancia de detalle."][calidad],17,agua,0.)
  var resumen="El límite es un objetivo. El rendimiento depende del dispositivo."
  if medidor:
   resumen="Midiendo los tiempos de cuadro durante la partida…"
   if p95_ms>=0:resumen="Última muestra   ·   %d FPS   ·   95 %% de cuadros en %d ms o menos"%[maxi(0,fps),p95_ms]
  txt(266,510,resumen,17,blanco,0.)
 else:
  txt(264,260,"ACABADO DEL ARMA",18,agua,0.)
  for j in 3:
   var x=261+253*j;var col=["ffbd64","62f1fa","ff7299"][j]
   placa(x,283,238,107,"103049")
   var modelo=datos.heroes[piloto].get("actual",-1)
   if modelo<0:modelo=piloto
   ficha(x+11,290,216,modelo,j)
   btn(x,401,238,50,["Original","Glaciar","Coral"][j],"skin"+str(j),oro if piel==j else blanco)
  btn(261,466,300,49,"Recogida auto.   "+("Sí" if botin_auto else "No"),"botin_auto",oro if botin_auto else blanco)
  txt(580,498,"Primera arma y suministros cercanos",17,agua,0.)
 btn(262,539,356,49,"Restablecer","reset");btn(633,539,369,49,"Volver a cubierta" if desde_cubierta else "Nueva partida","inicio",oro)
 txt(640,625,"Preferencias guardadas en este dispositivo",16,"aecde0")
func tiempo(v):
 var t=ceili(v)
 return "%02d:%02d"%[int(t/60.),t%60]
func componer(d,j,es=true,rotulo=""):
 datos=d;piloto=j;espectador=es;subtitulo=rotulo
 var h=d.heroes[j];var tone=tonos[j%7]
 cmd=[];partes=[]
 if concentrando and not es and not (inicio or mapa or bolsa or ajuste or editar or armeria):
  Sello.cargar(self,h,piloto%7)
  return cmd
 atlas(23,24,151);partes.append([Rect2(20,20,158,158),"mapa"])
 placa(18,180,162,31);txt(99,201,"PUERTO BRISA" if d.get("cerco",false) else "MAPA   /   4 km",15,blanco)
 placa(194,19,184,57);rect(194,26,4,42,tone)
 txt(209,44,partidas.NOMBRES[j%7].to_upper(),22,blanco,0.)
 txt(209,65,("CÁMARA" if es else "PRÁCTICA" if d.get("practica",false) else "JUGADOR")+"   "+tiempo(floorf(d.get("seg",0))),14,tone,0.)
 if medidor and fps>=0 and es:
  placa(195,80,91,27);txt(240,100,str(fps)+" FPS",15,agua)
 var margen=Pantalla.margen(self)
 if margen>0.:correr_panel(0,0,-margen)
 var derecha=cmd.size()
 placa(954,17,232,55);rect(1068,28,2,33,"6988a6")
 txt(1010,52,str(int(d.vivos))+("  VIVO" if d.vivos==1 else "  VIVOS"),20,blanco);txt(1127,52,str(int(h.bajas))+("  BAJA" if h.bajas==1 else "  BAJAS"),19,oro)
 if margen>0.:correr_panel(derecha,partes.size(),margen)
 var iz=d.get("cierra",false);var color="ff8467" if h.fuera else (oro if iz else agua)
 placa(460,17,360,59)
 if d.get("practica",false):txt(640,54,"CAMPO DE PRUEBAS",21,oro)
 else:
  cir(489,44,15,color,2.5);cir(489,44,8,color,1.8)
  txt(518,41,"ZONA   "+str(int(d.fase))+"   /   "+("CIERRE" if iz else "ESPERA"),16,color,0.)
  txt(518,62,"%d m   >   %d m"%[roundi(d.rad),roundi(d.sig)],16,blanco,0.)
  txt(801,54,tiempo(d.tempo),28,blanco,1.)
  rect(468,72,344,3,"466685");rect(468,72,344*d.get("avance",0.),3,color)
 if not editar and not ajuste and not inicio and (h.fuera or rotulo!=""):
  placa(456,85,368,35,"091930c8");txt(640,109,"FUERA DE ZONA" if h.fuera else rotulo,17,"ff8467" if h.fuera else oro)
 var feed=d.get("feed",[d.nota] if d.nota!="" else [])
 for k in feed.size():
  var y=(262 if d.vivos==1 and not d.get("practica",false) else 164)+32*k
  placa(745,y,381,29,"07162cda",5);rect(1119,y+4,3,21,oro);txt(1108,y+20,feed[k],15,blanco,1.)
 if h.mensaje!="" and not editar and not inicio and not ajuste:
  placa(381,532,427,44,"051c32e3");txt(595,559,h.mensaje,18,oro)
  if h.progreso>0.:rect(390,570,h.progreso*408,4,agua)
 placa(370,597,445,107,"061429e2",12);rect(371,610,4,82,tone)
 txt(391,627,h.arma,19,blanco,0.)
 if h.get("actual",0)<0:txt(795,627,"CUERPO A CUERPO",16,oro,1.)
 else:txt(795,628,str(h.carga)+"  /  "+str(h.balas),23,oro,1.)
 trazo(401,650,.54,[-13,-12,0,-16,13,-12,12,3,0,16,-12,3,-13,-12],agua,4.)
 rect(392,674,18,6,blanco);rect(398,668,6,18,blanco)
 for k in 2:
  var y=644+25*k;var ancho=12+4*k
  rect(422,y,302,ancho,"385573")
  rect(422,y,302*([h.esc/50.,h.hp/100.][k]),ancho,[agua,"66f3a9" if h.hp>25 else "ff7858"][k])
  for i in range(1,4):rect(422+75.5*i,y,2,ancho,"071d3496")
  txt(791,y+ancho,str(ceili([h.esc,h.hp][k])),17,agua if k==0 else blanco,1.)
 if not mapa and not bolsa and not ajuste and not inicio:
  if editar:
   partes.clear();cmd.clear()
   rect(0,0,1280,720,"03122575")
   for gx in range(0,1281,40):li(gx,0,gx,720,"c4f6ff19" if gx%160 else "c4f6ff30",1.)
   for gy in range(0,721,40):li(0,gy,1280,gy,"c4f6ff19" if gy%160 else "c4f6ff30",1.)
   li(640,0,640,720,"b2f6ff60",1.);li(0,360,1280,360,"b2f6ff60",1.)
   atlas(22,22,146)
   placa(17,173,156,30);txt(95,194,"MAPA",15,blanco)
   selector(h);partes.clear()
   placa(370,597,445,106,"081c32bd",10)
   txt(396,628,"SALUD Y ESCUDO",17,"bdcfe4",0.)
   for jj in 2:
    placa(397,646+23*jj,389,9,"3a556b",4)
    placa(397,646+23*jj,[215,316][jj],9,[agua,"66f3a9"][jj],4)
   if plegado:txt(640,139,"Toca un control para editarlo",18,blanco)
  elif es:btn(1195+margen,17,78,55,"Ajustes","ajuste",agua)
  else:selector(h)
  for k in (0 if es and not editar else puntos.size()):
   if k in [4,5,12] and not editar and h.get("actual",0)<0:continue
   if k==9 and not h.cerca and not editar:continue
   var p=puesto(k);var r=radio_de(k)
   var antes=cmd.size()
   icon(k,p[0],p[1],r)
   if k==11:
    cir(p[0]+r*.77,p[1]+r*.64,12,azul);txt(p[0]+r*.77,p[1]+r*.64+6,h.mochila,16,oro)
   if k==7:txt(p[0]+r*.74,p[1]+r*.73,h.kits,18)
   if k==2 and not editar and h.cd>.01:
    cir(p[0],p[1],r*.84,"051222cb")
    txt(p[0],p[1]+7,tiempo(ceili(h.cd)),19)
    for tramo in 2:
     var barra_x=p[0]-28+tramo*30
     rect(barra_x,p[1]+16,26,4,"234753")
     rect(barra_x,p[1]+16,26*clampf(2.-h.cd/180.-tramo,0.,1.),4,agua if not tramo else oro)
   degradar(antes,tintas[k])
   if editar and k!=elegido and tintas[k]<.33:cir(p[0],p[1],r+2,"bbedff98",1.5)
  if editar:panel_ed()
  elif not es:
   reticula(h)
   if h.get("campo",0)>0:btn(195,80,154,41,"Barrera" if movil else "Barrera   ·   Y","campo",agua)
   if medidor and fps>=0:placa(355,83,91,31);txt(400,104,str(fps)+" FPS",15,agua)
 if ajuste or mapa or bolsa or inicio or armeria:partes.clear();cmd.clear()
 if armeria:vitrina(h)
 elif mapa:
  rect(0,0,1280,720,"040b1cd3");atlas(326,44,628,true)
  btn(990,54,177,45,"Cerrar mapa","mapa",oro)
  txt(989,173,"Blanco   Zona actual",18,blanco,0.)
  txt(989,209,"Oro   Próximo cierre",18,oro,0.)
 elif bolsa:inventario(h)
 elif ajuste:ajustes()
 elif inicio:
  rect(0,0,1280,720,"06142585");rect(198,142,884,540,"07192ef1")
  txt(640,200,"ALISIOS    /    ECLIPSE",35,oro)
  for k in 7:
   Sello.emblema(self,k,286+118*k,259,24)
   partes.append([Rect2(232+118*k,232,109,56),"id"+str(k)])
  for k in 7:btn(232+118*k,291,109,58,partidas.NOMBRES[k],"id"+str(k),tonos[k] if k!=j else oro)
  txt(640,394,"Elegiste a "+partidas.NOMBRES[j%7]+"    ·    "+partidas.PODER[j%7],24,tone)
  btn(238,444,182,59,"Jugar","jugar",oro);btn(430,444,183,59,"Ver partida","demo",agua);btn(835,444,200,59,"Ajustes","ajuste")
  btn(623,444,202,59,"Práctica","practica",agua)
  btn(238,517,182,59,"Jugar Cerco","cerco",oro)
  btn(430,517,183,59,"Ver Cerco","tribuna",agua)
  txt(634,543,"Puerto Brisa   /   Combate rápido",18,blanco,0.)
  txt(634,567,"7 combatientes en un solo pueblo",16,agua,0.)
  for idx in 3:btn(238+215*idx,596,205,57,["Individual   50","Dúos   60","Escuadra   60"][idx],"liga"+str(idx),oro)
  btn(883,596,152,57,"Mirar" if observar else "Participar","observar",agua)
 return cmd
var estilos={}
func _draw():
 pintar_comandos(self,cmd)
func controles_previos(lienzo,ids,espera):
 var guardado=cmd;var auto=correr
 cmd=[]
 correr=espera!=null and espera.carrera
 for id in ids:
  var p=puesto(id);var r=radio_de(id);var antes=cmd.size()
  icon(id,p.x,p.y,r)
  if id>=14 and espera!=null and espera.postura==id-13:cir(p.x,p.y,r,oro,3.)
  degradar(antes,tintas[id])
 pintar_comandos(lienzo,cmd)
 cmd=guardado;correr=auto
func pintar_comandos(lienzo,ordenes):
 for a in ordenes:
  match int(a[0]):
   0:
    var fondo=a[1]==0 and a[2]==0 and a[3]==1280 and a[4]==720
    lienzo.draw_rect(Rect2(-position/scale,get_viewport_rect().size/scale) if fondo else Rect2(a[1],a[2],a[3],a[4]),Color(a[5]))
   1:
    var s=str(a[3]);var z=int(a[4]);var p=Vector2(a[1]-fuente.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,z).x*a[6],a[2])
    lienzo.draw_string_outline(fuente,p,s,HORIZONTAL_ALIGNMENT_LEFT,-1,z,4,Color("0a1526",.86*Color(a[5]).a))
    lienzo.draw_string(fuente,p,s,HORIZONTAL_ALIGNMENT_LEFT,-1,z,Color(a[5]))
   2:lienzo.draw_circle(Vector2(a[1],a[2]),a[3],Color(a[4]),a[5]<0,a[5],true)
   3:lienzo.draw_line(Vector2(a[1],a[2]),Vector2(a[3],a[4]),Color(a[5]),a[6],true)
   4:lienzo.draw_texture_rect(carta,Rect2(a[1],a[2],a[3],a[3]),false)

   6:lienzo.draw_texture_rect(miniatura(int(a[4])),Rect2(a[1],a[2],a[3],a[3]/2.4),false)
   5:
    var clave=Vector2i(Color(a[5]).to_rgba32(),int(a[6]))
    if not estilos.has(clave):
     if estilos.size()>=160:estilos.clear()
     var borde=StyleBoxFlat.new()
     borde.set_corner_radius_all(int(a[6]));borde.bg_color=Color(a[5])
     estilos[clave]=borde
    lienzo.draw_style_box(estilos[clave],Rect2(a[1],a[2],a[3],a[4]))


func direccion_danio(dir,edad):
 var color=Color("ff5744",1.-smoothstep(.32,.90,edad)).to_html()
 var borde=Color("501523",.65*(1.-smoothstep(.32,.90,edad))).to_html()
 var centro=Vector2(640,360)
 var r=89.+5.*exp(-edad*12.)
 for k in range(-5,5):
  var p=centro+dir.rotated(k*.072)*r
  var q=centro+dir.rotated((k+1)*.072)*r
  var ancho=9.-absf(k+.5)*1.45
  li(p.x,p.y,q.x,q.y,borde,ancho+3.)
  li(p.x,p.y,q.x,q.y,color,ancho)
func reticula(h):
 var id=h.actual
 var amplia=id in [1,6,11,13,14]
 var precisa=id in [2,4,9]
 var dot=agua if mira else blanco
 var w0=(4. if mira else 8.)+retro*10.+minf(h.vel,5.)*(.5 if mira else 1.25)+(5. if amplia else 0.)
 cir(640,360,3.4,"04131e");cir(640,360,2.1,dot)
 if (mira and precisa) or amplia:
  var r=w0+(17 if precisa else 6)
  cir(640,360,r,"001526ac",3.5);cir(640,360,r,"a7f4ffdf",1.6)
 for a in [0.,PI*.5,PI,PI*1.5]:
  var v=Vector2.RIGHT.rotated(a)
  for grosor in [4.,2.]:
   var lon=13. if precisa and mira else 7.
   li(640+v.x*w0,360+v.y*w0,640+v.x*(w0+lon),360+v.y*(w0+lon),"001128d0" if grosor>3 else dot,grosor)
 if h.acierto<12:
  var tint=oro if h.critico else "7bffed"
  for a in [PI*.25,PI*.75,PI*1.25,PI*1.75]:
   var v=Vector2.RIGHT.rotated(a);var p=10.+h.acierto*.87
   li(640+v.x*p,360+v.y*p,640+v.x*(p+9),360+v.y*(p+9),tint,3.)
  txt(681,331-h.acierto*1.35,("◆ " if h.critico else "")+str(int(h.marcador)),24,tint,0.)

func paquete(x,y,tipo):
 var sombra="06152b"
 if tipo==0:
  # Estuche ámbar abierto y cinco cartuchos visibles.
  placa(x-35,y-24,70,49,"895525",6)
  placa(x-32,y-21,64,40,sombra,5)
  for j in 5:
   var p=x-26+j*13
   var h=y-23-(j%2)*6
   placa(p-4,h-4,9,32,"e98d44",4)
   rect(p-5,h+9,11,26,"ffce69")
   rect(p-3,h+9,3,21,"fff3bd")
  placa(x-39,y+4,78,26,"cf792c",6);rect(x-37,y+5,74,5,"ffda86")
  placa(x-12,y+7,24,17,"58312b",3)
  for j in 3:placa(x-7+6*j,y+10,3,10,"ffcf67",1)
 elif tipo==1:
  placa(x-14,y-29,28,14,"c5f3eb",5);rect(x-9,y-24,18,10,sombra)
  placa(x-32,y-18,64,47,"b83d52",9);placa(x-31,y-18,62,38,"ff6772",8)
  rect(x-30,y-11,60,3,"ffa7a8")
  rect(x-4,y-10,8,24,blanco);rect(x-12,y-2,24,8,blanco)
 else:
  placa(x-18,y+8,51,17,"8bb4cb",7);placa(x+9,y+3,23,15,"ddf5ff",5)
  cir(x-8,y-3,25,"9cc5dc");cir(x-8,y-7,25,"ecfafc")
  cir(x-8,y-7,17,"7bb5ce");cir(x-8,y-7,13,"d6effc");cir(x-8,y-7,8,"395776")
  rect(x-12,y+5,6,18,"f2fcff")
func inventario(h):
 rect(0,0,1280,720,"030b20a6");placa(298,72,684,573,"091729fa",22)
 placa(323,96,50,51,"16314b",10);icon(11,348,121,23)
 txt(389,130,"Mochila",33,blanco,0.)
 placa(541,102,113,36,"57432c",8);txt(598,127,"NIVEL  "+str(h.mochila),17,oro)
 txt(948,129,"Escudo   "+str(int(h.esc))+" / 50",19,agua,1.)
 var idx=h.sel if h.sel>=0 else h.get("reciente",0)
 var reserva=h.slots[idx][2] if h.slots[idx][0]>=0 else h.get("suelta",0)
 var n=[reserva,h.kits,h.vendas];var tope=[36+28*h.mochila,2+h.mochila,2+2*h.mochila]
 for j in 3:
  var x=324+214*j
  var tono=[oro,"ff9396","aedfff"][j]
  placa(x,164,203,157,"19344e",12);placa(x+2,166,199,153,"10283e",11)
  txt(x+101,193,["Munición","Botiquines","Vendas"][j],19,"d8eafd")
  paquete(x+101,232,j)
  txt(x+101,299,str(n[j])+" / "+str(tope[j]),24,tono)
  if n[j]>0:placa(x+17,315,169.*n[j]/tope[j],4,tono,2)
 for i in 2:
  var x=324+321*i;var lvl=[h.casco,h.chaleco][i];var dur=[h.dur_casco,h.dur_chaleco][i]
  var col=agua if lvl>0 else "657f9e"
  placa(x,338,310,67,"132b43",10)
  if i==0:
   cir(x+40,368,18,col);rect(x+19,368,43,19,"132b43");placa(x+19,368,45,6,col,3);placa(x+24,372,9,11,col,2)
  else:
   placa(x+24,355,33,35,col,5);cir(x+40,354,8,"132b43")
   for z in [-1,1]:cir(x+40+z*17,358,6,"132b43")
   rect(x+31,373,19,3,"123249");rect(x+31,380,19,3,"123249")
  txt(x+77,367,"Casco" if i==0 else "Chaleco",19,blanco,0.)
  txt(x+77,390,("Niv. "+str(lvl)+"   ·   "+str(int(dur))+" de resistencia") if lvl>0 else "Sin equipar",16,col,0.)
 txt(325,455,"Equipo",22,blanco,0.);txt(325,483,"2 ranuras",17,"9cbbd7",0.)
 selector(h,542,424,true)
 btn(324,535,166,63,"Cerrar","bolsa")
 btn(504,535,216,63,"Usar venda","venda","bfdef9")
 btn(734,535,221,63,"Usar botiquín","cura","ff969b")
