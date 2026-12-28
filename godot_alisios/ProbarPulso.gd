extends SceneTree
var c=preload("res://Partida.gd").new()
var fx=preload("res://Vortice.gd").new()
func _initialize():call_deferred("probar")
func probar():
 var disparos=0;var locales=0
 for i in 7:
  c.empezar(i,0,true)
  var a=c.jugadores[i]
  assert(c.entrenar(a))
  var b=c.jugadores[c.blanco_practica]
  var f=a.dir;var cost=f.orthogonal()
  var ojo=Vector3(a.p.x-3*f.x+.43*cost.x,c.altura(a)+1.25,a.p.y-3*f.y+.43*cost.y)
  for w in 15:
   assert(c.elegir_practica(a,w))
   for t in [.87,2.22*c.Arsenal.ESCALA[b.id]]:
    b.esc=0.;b.casco=0;b.chaleco=0;b.hp=100.
    var r=(Vector3(b.p.x,c.altura(b)+t,b.p.y)-ojo).normalized()
    a.cam=ojo;a.ray=r;a.mirando=true
    var ap=c.puntero(a,ojo,r,true)
    assert(ap.id==b.id and ap.cabeza==(t>.9))
    a.carga=c.MAG[w];c.disparo(a)
    assert(b.hp<100. and a.carga==c.MAG[w]-1)
    assert(c.puntero(a,ojo,Vector3.UP,true).id==-1)
    disparos+=1
  b.esc=0.;b.casco=0;b.chaleco=0;b.hp=100.
  a.cam=null;a.ray=null;a.dir=f;a.campo=1
  assert(c.elegir_practica(a,2))
  if c.poner_barrera(a):
   locales+=1
   var p=b.hp;c.disparo(a);assert(b.hp==p and c.barreras[0].vida<72)
   assert(c.en_linea(b.p,a.p)[0]!=null)
   c.reloj+=8.1;assert(c.en_linea(a.p,b.p)[0]==null)
   c.disparo(a);assert(b.hp<p)
  for nivel in range(1,4):
   for cabeza in [true,false]:
    var key="casco" if cabeza else "chaleco";var d="dur_"+key
    b.hp=100.;b[key]=nivel;b[d]=28.*nivel
    c.golpe(a,b,24.,"balas",0.,cabeza)
    assert(b.absorbido==roundf((23. if cabeza else 15.)*(([0.,.21,.32,.43] if cabeza else [0.,.16,.24,.32])[nivel])))
    b[d]=1.;c.golpe(a,b,24.,"balas",0.,cabeza)
    assert(b[key]==0 and b[d]==0)
  print(c.N[i]," · precisión y protecciones comprobadas")
 assert(locales>0)
 print("OK · ",disparos," pruebas de tiro directo y ",locales," barreras con bloqueo, desgaste y caducidad.")
 for semilla in 15:
  c.empezar(-1,semilla,false)
  var tipos=[0,0,0,0,0,0,0,0];var hogares={};var modelos={}
  var por_pueblo=[]
  for lugar in c.lugares:por_pueblo.append({})
  for o in c.suministros.todas:
   tipos[o[4]]+=1
   if o[4]==0:modelos[o[3]]=1
   if o[4]>=5:assert(o[3] in [1,2,3])
   if o[5]!=0:continue
   for j in c.mapa.towns.size():
    var town=c.mapa.towns[j]
    if Vector2(town.x,-town.y).distance_to(o[0])>180:continue
    for h in town.homes:
     var d=(o[0]-Vector2(h.x,-h.y)).rotated(h.a).abs()
     if d.x<h.w and d.y<h.d:
      hogares[h.id]=hogares.get(h.id,0)+1;por_pueblo[j][o[4]]=1
  for z in por_pueblo:assert(z.size()==8)
  assert(hogares.size()==383 and hogares.values().max()<=2 and modelos.size()==15)
  print("Semilla ",semilla," · viviendas ",hogares.size()," · tipos ",tipos)
  var a=c.jugadores[0]
  for n in range(4):
   a.mochila=n;a.kits=0;a.vendas=0;a.suelta=0
   for k in 12:
    for tipo in [1,2,3]:
     var obj=[a.p,"%s-%s-%s"%[n,k,tipo],a.p,1,tipo,0,"Prueba"]
     c.suministros.tomar(c,a,obj)
   assert(a.kits==2+n and a.vendas==2+n*2 and a.suelta==36+n*28)
 print("OK · 15 distribuciones, 383 casas, cuatro capacidades y ocho categorías en cada pueblo.")
 for j in 7:
  c.empezar(j,0,true)
  var a=c.jugadores[j];var mx=0;var actividad=0
  for k in 82:
   c.paso([Vector2.ZERO,a.dir,"especial" if k==0 else "",false,false]);fx.crear_br(c,j)
   assert(fx.v.size()==fx.c.size() and fx.v.size()%3==0)
   for pos in fx.v:assert(pos.is_finite())
   mx=maxi(mx,fx.v.size())
   if fx.v.size()>900:actividad+=1
  print("Poder ",c.PODER[j]," · máximo ",mx/3," triángulos · actividad ",actividad)
  assert(mx>1800)
 print("OK · 7 poderes, 574 pasos con geometría válida")
 quit()
