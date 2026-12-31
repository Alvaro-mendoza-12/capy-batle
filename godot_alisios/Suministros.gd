extends RefCounted
var todas=[]
var rejilla={}
var cantidad=[0,0,0]
var rng=RandomNumberGenerator.new()
const TIPOS=["Arma","Munición","Botiquín","Vendas","Escudo","Mochila","Casco","Chaleco"]
func zona(p):return Vector2i((p/18.).floor())
func vecinos(p,radio=2.):
 var k=zona(p);var n=ceili(radio/18.);var lista=[]
 for x in range(k.x-n,k.x+n+1):
  for y in range(k.y-n,k.y+n+1):
   for j in rejilla.get(Vector2i(x,y),[]):
    if j[0].distance_squared_to(p)<radio*radio:lista.append(j)
 return lista
func poner(m,p,clase,tipo):
 if p.abs().x>1994 or p.abs().y>1994 or m.bloqueado(p,.58) or vecinos(p,2.41).size():return false
 var h=m.suelo(p)
 if h<.8 or m.plano(Vector2(p.x,-p.y),m.hts,801,5.)<h-.01:return false
 for g in [Vector2.UP,Vector2.LEFT,Vector2.RIGHT,Vector2.DOWN]:
  if absf(m.suelo(p+g*.63)-h)>.26:return false
 var arma=rng.randi_range(0,14)
 var item=[p,"S"+str(todas.size()),p,arma,tipo,clase,m.NOM[arma] if tipo==0 else TIPOS[tipo]]
 var k=zona(p)
 if not rejilla.has(k):rejilla[k]=[]
 rejilla[k].append(item);todas.append(item);cantidad[clase]+=1
 return true
func generar(m):
 rng.seed=67541
 var num_casa=0
 for town in m.mapa.towns:
  for h in town.homes:
   var c=Vector2(h.x,-h.y)
   num_casa+=1
   for i in (1 if num_casa%3==0 else 2):
    for u in 76:
     var p=c+Vector2(rng.randf_range(-h.w+.94,h.w-.94),rng.randf_range(-h.d+.94,h.d-.94)).rotated(-h.a)
     if p.distance_to(Vector2(h.loot[0],-h.loot[1]))<2.98 or p.distance_to(Vector2(h.use[0],-h.use[1]))<2.35 or not m.vera(p,c):continue
     if poner(m,p,0,([0,1,0,2,3,4,1,5,0,2])[todas.size()%10]):break
   var door=h.puertas[0];var pt=Vector2(door[0],-door[1]);var d=(pt-c).normalized()
   for u in 16:
    if poner(m,pt+d*rng.randf_range(1.8,3.4)+d.orthogonal()*rng.randf_range(-3.,3.),1,rng.randi_range(0,5)):break
  for j in 27:
   for u in 14:
    var pt=Vector2(town.x,-town.y)+Vector2.RIGHT.rotated(rng.randf()*TAU)*rng.randf_range(28.,119.)
    if pt.distance_to(Vector2(town.x,-town.y))<85.:continue
    if poner(m,pt,1,rng.randi_range(0,5)):break
 var usados={}
 var arboles=[]
 for k in m.mapa.bosque:
  if int(k.substr(5))<8:arboles.append_array(m.mapa.bosque[k])
 for i in 15000:
  if cantidad[2]>=380 or not arboles:break
  var p0=arboles[rng.randi()%arboles.size()]
  var p=Vector2(p0[0],-p0[1])+Vector2.RIGHT.rotated(rng.randf()*TAU)*rng.randf_range(2.,6.)
  var celda=Vector2i((p/87.).floor())
  if usados.has(celda):continue
  var cerca=false
  for t in m.lugares:
   if p.distance_to(Vector2(t[0],t[1]))<131:cerca=true;break
  if not cerca and poner(m,p,2,rng.randi_range(0,5)):usados[celda]=true
# Las posiciones se validan una vez. Los contenidos cambian según la partida.
func repartir(m,semilla):
 var azar=RandomNumberGenerator.new();azar.seed=29803+semilla*140569
 var tablas=[
  [0,1,2,7,0,3,6,4,0,1,5,7,0,1,3,6,0,5,2,1],
  [1,3,0,4,6,1,0,5,7,3,1,2,0,4,7,1,5,0,6,1],
  [1,3,0,1,6,3,4,5,0,1,7,1,3,4,0,3,2,1,5,1]]
 var ix=[0,0,0];var anterior=-1;var lugar=Vector2.INF
 for o in todas:
  var c=o[5]
  var tipo=tablas[c][(ix[c]+7*semilla)%20];ix[c]+=1
  if c==0 and lugar.distance_to(o[0])<18. and anterior==tipo:tipo=(1 if tipo!=1 else 0)
  o[4]=tipo
  if c==0:anterior=tipo;lugar=o[0]
  o[3]=azar.randi_range(0,14)
  if tipo>=5:
   var r=azar.randf()
   o[3]=3 if r<(.12 if c==0 else .065) else (2 if r<.42 else 1)
   o[6]=TIPOS[tipo]+"   ·   Niv. "+str(o[3])
  else:o[6]=m.NOM[o[3]] if tipo==0 else TIPOS[tipo]
func admite(a,k,nivel=3):
 match k:
  0:return true
  1:return (a.balas if a.sel>=0 else (a.slots[a.reciente][2] if a.slots[a.reciente][0]>=0 else a.suelta))<36+a.mochila*28
  2:return a.kits<2+a.mochila
  3:return a.vendas<2+2*a.mochila
  4:return a.esc<50
  5:return nivel>a.mochila
  6:return nivel>a.casco or (nivel==a.casco and a.dur_casco<nivel*28.)
  7:return nivel>a.chaleco or (nivel==a.chaleco and a.dur_chaleco<nivel*40.)
 return false
func tomar(m,a,o):
 var k=o[4];var n=o[3]
 if m.saqueados.has(o[1]):return
 if not admite(a,k,n):m.cartel(a,"Equipo igual o superior" if k>=5 else "Capacidad completa");a.omitir=o[1];return
 match k:
  0:
   if not m.recibir(a,[o[3],m.MAG[o[3]],18]):a.omitir=o[1];return
  1:m.municion(a,24)
  2:a.kits+=1
  3:a.vendas=mini(2+2*a.mochila,a.vendas+2)
  4:a.esc=minf(50.,a.esc+25.)
  5:a.mochila=n
  6:a.casco=n;a.dur_casco=n*28.
  7:a.chaleco=n;a.dur_chaleco=n*40.
 m.saqueados[o[1]]=a.id;m.cartel(a,"+   "+o[6]);m.registrar(a,"suelo",k,o[3]);m.fx(a,"loot",a.p,.57)

# Sólo botín generado en el suelo. Cofres, cajas de otros combatientes y
# objetos que el usuario tiró siguen requiriendo un toque deliberado.
func recoger_al_pasar(m,a):
 if a.flight or a.caido or not a.vivo or a.acto!="" or a.canal>0 or a.salvando>=0 or a.mirando or m.fin>=0.:return
 var proximo=null
 var mejor=1.45*1.45
 for o in vecinos(a.p,1.45):
  var distancia=o[0].distance_squared_to(a.p)
  if distancia>=mejor or m.saqueados.has(o[1]) or not admite(a,o[4],o[3]):continue
  # Nunca cambiar de arma ni reemplazar una ranura ocupada en automático.
  if o[4]==0 and (a.slots[0][0]>=0 or a.slots[1][0]>=0):continue
  if not m.vera(a.p,o[0]):continue
  mejor=distancia;proximo=o
 if proximo!=null:tomar(m,a,proximo)
