extends RefCounted
const PANEL=Rect2(298,72,684,573)
const ZONAS={
 "arma0":Rect2(542,424,156,74),"arma1":Rect2(705,424,156,74),
 "balas":Rect2(324,164,203,157),"kits":Rect2(538,164,203,157),"vendas":Rect2(752,164,203,157),
 "casco":Rect2(324,338,310,67),"chaleco":Rect2(645,338,310,67),"mochila":Rect2(322,88,355,68)
}
const CLAVES={"balas":1,"kits":2,"vendas":3,"mochila":5,"casco":6,"chaleco":7}
const TIT={"balas":"Munición","kits":"Botiquín","vendas":"Venda","mochila":"Mochila","casco":"Casco","chaleco":"Chaleco"}
var dedo=-99
var objeto=""
var inicio=Vector2.ZERO
var punto=Vector2.ZERO
var arrastra=false
var nota=""
func limpiar():
 dedo=-99;objeto="";arrastra=false;nota=""
func indice(a):return a.sel if a.sel>=0 else a.reciente
func reserva(a):
 var w=a.slots[indice(a)]
 return w[2] if w[0]>=0 else a.suelta
func tiene(a,k):
 if k.begins_with("arma"):return a.slots[int(k.right(1))][0]>=0
 return reserva(a)>0 if k=="balas" else a[k]>0
func pulsar(a,id,p):
 if dedo!=-99:return true
 nota=""
 for k in ZONAS:
  if ZONAS[k].has_point(p) and tiene(a,k):
   dedo=id;objeto=k;inicio=p;punto=p;arrastra=false;return true
 return false
func mover(id,p):
 if dedo!=id:return
 punto=p
 if p.distance_to(inicio)>16.:arrastra=true
func nombre(m,a,k):
 if k.begins_with("arma"):return m.NOM[a.slots[int(k.right(1))][0]]
 if k=="balas":return "Munición  × "+str(mini(reserva(a),24))
 return TIT[k]+("  ·  Niv. "+str(a[k]) if CLAVES[k]>=5 else "  × 1")
func celda(m,a):
 for i in 33:
  var q=a.p+a.dir.rotated(i*2.39996)*(.78+.34*(i%3))
  if q.abs().x>1996 or q.abs().y>1996 or m.bloqueado(q,.24) or not m.vera(a.p,q) or absf(m.suelo(q)-m.suelo(a.p))>.32:continue
  var libre=true
  for x in m.cambios:
   if not m.saqueados.has(x[1]) and q.distance_squared_to(x[0])<.34:libre=false;break
  if libre:return q
 return null
func soltar(m,a,k):
 if not tiene(a,k):return "Ya no está disponible"
 if not a.vivo or m.fin>=0 or a.flight or a.acto!="":return "Espera a terminar la acción"
 if k=="mochila" and (a.kits>2 or a.vendas>2 or a.suelta>36 or a.slots[0][2]>36 or a.slots[1][2]>36):return "Reduce la carga antes de soltar la mochila"
 var q=celda(m,a)
 if q==null:return "Acércate a un espacio libre"
 var titulo=nombre(m,a,k)
 m.guardar(a)
 if k.begins_with("arma"):
  var j=int(k.right(1))
  m.soltar(q,a.slots[j])
  if a.sel==j:m.seleccionar(a,-1)
  a.slots[j]=[-1,0,0]
  if a.reciente==j:a.reciente=1-j if a.slots[1-j][0]>=0 else 0
  a.elegida=-1;a.pendiente=-2
 else:
  var tipo=CLAVES[k];var nivel=0;var dato=1.
  if k=="balas":
   dato=mini(reserva(a),24)
   if a.sel>=0:a.balas-=int(dato);m.guardar(a)
   elif a.slots[a.reciente][0]>=0:a.slots[a.reciente][2]-=int(dato)
   else:a.suelta-=int(dato)
  elif k in ["kits","vendas"]:a[k]-=1
  else:
   nivel=a[k];a[k]=0
   if k!="mochila":dato=a["dur_"+k];a["dur_"+k]=0.
  m.cambios.append([q,"T"+str(m.cambios.size()),q,nivel,tipo,1,titulo,float(dato)])
 m.registrar(a,"tirado");m.fx(a,"loot",q,.48)
 return "En el suelo   ·   "+titulo
func recoger(m,a,obj):
 if m.saqueados.has(obj[1]):return
 var tipo=obj[4];var nivel=obj[3];var resto=obj[7]
 if not m.suministros.admite(a,tipo,nivel):m.cartel(a,"Sin espacio o equipo mejor");return
 match tipo:
  1:
   var n=mini(int(resto),36+28*a.mochila-reserva(a))
   m.municion(a,n);resto-=n
   if resto>0:obj[7]=resto;obj[6]="Munición  × "+str(int(resto));m.cartel(a,"Reserva completa");return
  2:a.kits+=1
  3:a.vendas+=1
  5:a.mochila=nivel
  6,7:
   var k="casco" if tipo==6 else "chaleco"
   if a[k]==nivel and a["dur_"+k]>=resto:m.cartel(a,"Tienes más resistencia");return
   a[k]=nivel;a["dur_"+k]=resto
 m.saqueados[obj[1]]=a.id
 m.cartel(a,"+   "+obj[6]);m.registrar(a,"suelo",tipo,nivel);m.fx(a,"loot",obj[0],.45)
func mostrar(ui,m,a):
 var fuera=arrastra and not PANEL.has_point(punto)
 var col="ff987c" if fuera else ui.agua
 ui.placa(301,651,678,49,"09192de8",12)
 ui.txt(640,683,("Suelta para tirar al suelo" if fuera else "Suelta aquí para cancelar") if arrastra else (nota if nota!="" else "Arrastra un objeto fuera de la mochila para soltarlo"),18,col)
 if arrastra:
  for x in [35,1008]:
   ui.placa(x,255,237,183,"9d3d34db" if fuera else "121e34cc",16)
   ui.txt(x+118,306,"SOLTAR",20,"ffdfba")
   ui.li(x+118,332,x+118,388,"ffe8d1",4.)
   for signo in [-1,1]:ui.li(x+118,388,x+118+signo*19,368,"ffe8d1",4.)
   ui.li(x+83,404,x+153,404,"ffe8d1",4.)
  var px=clampf(punto.x,118,1162);var py=clampf(punto.y-57,34,681)
  ui.placa(px-113,py-27,226,54,"071626f7",12)
  ui.txt(px,py+7,nombre(m,a,objeto),19,col)
  ui.cir(punto.x,punto.y,18,col,3.)
