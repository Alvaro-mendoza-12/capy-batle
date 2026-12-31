extends RefCounted
const Pulso=preload("res://Pulso.gd")
var duelo=false
var impactos=[]
var piedras=[]
var ventanas=preload("res://Ventanas.gd").new()
func fortificar(centro,cuantos=6):
 for i in cuantos:
  var u=TAU*i/float(cuantos)+.52
  var sitio=centro+Vector2.from_angle(u)*(8.5+1.37*sin(i*2.41))
  if bloqueado(sitio,1.14) or absf(suelo(sitio)-suelo(centro))>1.7:continue
  var libre=true
  for a in jugadores:
   if minf(a.p.distance_to(sitio),a.home.distance_to(sitio))<2.4:libre=false
  if not libre:continue
  var piedra={p=sitio,vida=1.,alto=1.67+.36*cos(i*6.33+u),angulo=u}
  piedras.append(piedra)
  agregar(sitio,Vector2(.55,.54),u,piedra)
const Arsenal=preload("res://Combate.gd")
const N=Arsenal.NOMBRES
const PODER=Arsenal.PODER
const COLORES=Arsenal.COLORES
const ACENTO=Arsenal.ACENTO
const CAT=preload("res://Catalogo.gd")
const NOM=CAT.NOM
const TIPOS=CAT.TIPOS
const MAG=CAT.MAG
const DMG=CAT.DMG
const ALC=CAT.ALC
const CAD=CAT.CAD
const META=Vector2(-285,415)
const TI=[0.,250.,450.,625.,768.,878.,969.,1038.,1080.]
const SE=[135.,330.,525.,685.,814.,914.,988.,1052.]
const RA=[1940.,1390.,987.,688.,448.,255.,126.,39.,0.]
const PELIGRO=[1.,1.5,2.,3.,4.,6.,10.,19.]
var centro=Vector2.ZERO
var proximo=Vector2.ZERO
var final=META
var semilla=0
var cerrando=false
var avance_z=0.
var feed=[]
var practica=false
var suministros=preload("res://Suministros.gd").new()
var cofres={}
var cambios=[]
const NADA=Vector2(9000,9000)
const DT=1./24.
var mapa
var casas=[]
var lugares=[]
var puntos
var hts:PackedFloat32Array
var agua:PackedFloat32Array
var obst={}
var altos={}
var jugadores=[]
var reloj=0.
var radio=1940.
var siguiente=1065.
var fase=1
var restante=0.
var activos=7
var fin=-1.
var campeon=-1
var eventos=[]
var pulsos=[]
var nota=""
var nota_hasta=0.
var saqueados={}
var drops=[]
const ALTURA_SALTO=.80
const PASO_SALTO=1.
const AIRE=20
const CARGA_SALTO=3
const FIN_SALTO=26
var manual=-1
var tick=0
var serial=0
var muros={}
func v(a):return Vector2(a[0],a[1])
func iniciar_terreno(compartido=null):
 mapa=compartido if compartido!=null else JSON.parse_string(FileAccess.get_file_as_string("res://Villas.json"))
 puntos=JSON.parse_string(FileAccess.get_file_as_string("res://Salidas.json"))
 hts=FileAccess.get_file_as_bytes("res://Cota.bin").to_float32_array()
 agua=FileAccess.get_file_as_bytes("res://Nivel.bin").to_float32_array()
 for town in mapa.towns:
  lugares.append([town.x,-town.y,town.name])
  for k in town.homes:
   if town==mapa.towns[0]:tejados.append([k.x,-k.y,k.w,k.d,-k.a])
   ventanas.incluir(k,town.z)
   casas.append([Vector2(k.use[0],-k.use[1]),k.id,Vector2(k.loot[0],-k.loot[1]),casas.size()%15])
 for o in mapa.cajas:
  var alt=float(o.altura)
  if alt<.3 or o.modelo=="Arcón":continue
  var pos=Vector2(float(o.x),-float(o.y));var base=float(o.suelo)-suelo(pos)
  var w=Vector2(float(o.semiancho),float(o.semifondo))
  if base+alt<.3:continue
  if base>1.83:
   # Los dinteles y cubiertas no deben tapar la puerta a ras de suelo.
   var piso=float(o.suelo)
   indexar(altos,pos,w,[pos,w,float(o.angulo_rad),piso,piso+alt])
   continue
  agregar(pos,w,float(o.angulo_rad),null,ventanas.etiqueta(o,pos,w),float(o.suelo)+alt)
 # Torre, molino y cada menhir tienen su propia huella. El espacio entre ellos queda libre.
 for base in mapa.bases:
  var p=Vector2(base[0],-base[1])
  var radio=base[2]
  var cima=suelo(p)+(68. if radio>=6.7 else (32. if radio>3. else 24.))
  agregar(p,Vector2.ONE*radio,0.,null,"",cima,true)
 for key in mapa.bosque:
  for p in mapa.bosque[key]:
   # La base de Silva8..10 tiene siete caras, radio 0.957 y altura 1.203.
   # No dejar pasar por el interior de las rocas ni bloquear las esquinas del tronco.
   var arbol=int(key.substr(5))<8
   var escala=p[3]
   var radio=escala*(.42 if arbol else .957)
   agregar(Vector2(p[0],-p[1]),Vector2.ONE*radio,0,null,"",p[2]+(14. if arbol else 1.203)*escala,true,0. if arbol else escala,0 if arbol else int(key.substr(5))-8)
 for k in casas:
  var cel=Vector2i((k[0]/10.).floor())
  if not cofres.has(cel):cofres[cel]=[]
  cofres[cel].append(k)
 suministros.generar(self)
func agregar(p,w,g,rompible=null,hueco="",techo=INF,circular=false,roca=0.,variante=0):
 indexar(obst,p,w,[p,w,g,rompible,hueco,techo,circular,roca,variante])
func indexar(indice,p,w,caja):
 var e=Vector2.ONE*(w.length()+1.2)
 var a=Vector2i(((p-e)/10.).floor());var b=Vector2i(((p+e)/10.).floor())
 for x in range(a.x,b.x+1):
  for y in range(a.y,b.y+1):
   var k=Vector2i(x,y)
   if not indice.has(k):indice[k]=[]
   indice[k].append(caja)
func bloqueado(p,r=.287,ignorar=false,paso="",y_camara=-999.,camara=false):
 var celda=Vector2i((p/10.).floor())
 if camara:
  for borde in altos.get(celda,[]):
   if y_camara<borde[3]-r or y_camara>borde[4]+r:continue
   var d=(p-borde[0]).rotated(borde[2]).abs()-borde[1]
   if maxf(d.x,d.y)<r:return true
 for box in obst.get(celda,[]):
  if box.size()>3 and box[3]!=null and (ignorar or box[3].vida<=0.):continue
  if box.size()>6 and box[6]:
   if y_camara>box[5]+r:continue
   var radio=box[1].x+r
   if p.distance_squared_to(box[0])>=radio*radio:continue
   if box[7]>0.:
    if toca_roca(box,p,r,y_camara):return true
    continue
   return true
  var d=(p-box[0]).rotated(box[2]).abs()-box[1]
  if maxf(d.x,d.y)<r:
   if camara and box.size()>5 and y_camara>box[5]+r:continue
   if box.size()>4 and box[4]!="":
    if paso==box[4]:continue
    if y_camara>-900. and ventanas.hueco(p,y_camara,box[4],r if camara else 0.):continue
   return true
 return false
# Silueta a la altura de los pies, la mira o la cámara. Repite la rotación
# usada en Isla.gd, y pliega el ángulo hacia la normal de la cara más próxima.
func toca_roca(box,p,r,y):
 var escala=box[7]
 var z=((suelo(p) if y<=-900. else y)-box[5])/escala+1.203
 if z>1.203+r/escala:return false
 var radio=preload("res://Cantera.gd").radio(minf(z,1.203),box[8] if box.size()>8 else 0)
 var d=p-box[0]
 var angulo=fposmod(d.angle()+2.*escala,TAU/7.)-PI/7.
 return d.length()*cos(angulo)<radio*escala*cos(PI/7.)+r
# Barre el volumen de la cámara, no sólo su centro, incluido el tramo final.
func libre_camara(q,r=.20):
 var p=Vector2(q.x,q.z)
 return q.y>=suelo(p)+r and not bloqueado(p,r,false,"",q.y,true)
func brazo_camara(foco,direccion,largo):
 var anterior=0.
 for k in range(1,ceili(largo/.16)+1):
  var t=minf(k*.16,largo)
  if not libre_camara(foco+direccion*t):
   # Refinar el último tramo reduce saltos al girar junto a una pared.
   var limite=t
   for j in 4:
    var medio=(anterior+limite)*.5
    if libre_camara(foco+direccion*medio):anterior=medio
    else:limite=medio
   return maxf(.01,anterior-.025)
  anterior=t
 return largo
func plano(p,datos,n,sep):
 var q=(p/sep+Vector2.ONE*((n-1)*.5)).clamp(Vector2.ZERO,Vector2.ONE*(n-1.001))
 var k=floori(q.x)+n*floori(q.y);var u=q.x-floorf(q.x);var w=q.y-floorf(q.y)
 if u>w:return datos[k]*(1.-u)+datos[k+1]*(u-w)+datos[k+n+1]*w
 return datos[k]*(1.-w)+datos[k+n]*(w-u)+datos[k+n+1]*u
func suelo(p):
 var q=Vector2(p.x,-p.y)
 return maxf(plano(q,hts,801,5.),plano(q,agua,401,10.))
func vera(a,b,ignorar=false):
 var dist=a.distance_to(b)
 var ya=suelo(a);var yb=suelo(b)
 for k in range(1,ceili(dist/.42)):
  var w=k*.42/dist;var p=a.lerp(b,w)
  if bloqueado(p,.025,ignorar) or suelo(p)>lerpf(ya,yb,w)+1.01:return false
 return true
var tejados=[]
var cerco=false
var ia=preload("res://Tactica.gd").new()
var liga=preload("res://Liga.gd").new()
const Guardiana=preload("res://Guardiana.gd")
var ave=Guardiana.new()
var zonas=[]
func empezar(j=-1,modo=0,ensayo=false,urbano=false,n=7,m=1):
 zonas.clear()
 liga.iniciar(n,m)
 cerco=urbano and not ensayo
 barreras.clear();blanco_practica=-1;duelo=false;impactos.clear()
 if not piedras.is_empty():
  for cajas in obst.values():
   for i in range(cajas.size()-1,-1,-1):
    if cajas[i].size()>3 and cajas[i][3]!=null:cajas.remove_at(i)
 piedras.clear()
 semilla=modo;cambios=[];feed=[];practica=ensayo
 final=[META,Vector2(-710,-380),Vector2(540,165)][semilla%3]
 if not mapa:iniciar_terreno()
 suministros.repartir(self,semilla)
 manual=j;reloj=0.;tick=0;activos=n;fin=-1.;campeon=-1;serial=0
 nota="";nota_hasta=0.;jugadores=[];eventos=[];pulsos=[];saqueados={};drops=[];zona()
 for k in n:
  var t=puntos[k%7];var p=v(t[2]);var dir=(v(t[3])-p).normalized()
  var a={id=k,cruce=null,canal=0,agotada=false,intensidad=0,guardia=-1,postura=0,slots=[[-1,0,0],[-1,0,0]],sel=-1,elegida=-1,pendiente=-2,reciente=0,suelta=0,serie=0,golpes=0,mirando=false,vendas=0,omitir="",parado=0.,rumbo=Vector2.ZERO,ult_cura=-10.,lateral=false,p=p,dir=dir,base=mapa.towns[int(t[0])].z,villa=int(t[0]),nombre=t[1],hp=100.,esc=0.,bajas=0,vivo=true,fuera=false,arma=-1,carga=0,balas=0,kits=0,mochila=0,casco=0,chaleco=0,dur_casco=0.,dur_chaleco=0.,campo=1,cam=null,ray=null,acierto=-999,critico=false,absorbido=0.,marcador=0.,cd=0.,gun=0.,sword=0.,dodge=0.,burn=0.,dot=0.,quemado=-1,lento=0.,rx=0.,imp=Vector2.ZERO,imm=0.,clip=21,f=0.,acto="",ataque=-1,dur=.1,t=0.,cast=false,msg="",hasta=0.,paso=0,lugar=0,objetivo=-1,items="",enCasa=false,flight=false,alt=26.,ini=p,dest=p,vd=1.,vt=0.,apex=0.,offset=0.,muerte=0.,num=0,combo=0,cerca="",marca=NADA,vel=0.,evade=-10.,ult=-10.,rec=0.,sprint=false,air=0.,land=0.,salida_salto=Vector2.ZERO,dir_salto=Vector2.RIGHT,paso_salto=0,impulso_salto=0.,pasos=0.,avance_pie=0.,inverso=false,tope_salto=false,cut=0,ancla=NADA,danio=0.,ultimo=-10.,ala=0.,med=0,home=v(t[4]),uso=v(t[5]),out=p,via=v(t[3])}
  liga.preparar(self,a)
  if cerco:ia.desplegar(self,a)
  jugadores.append(a);volar(a,a.p,3.3+.15*(k%7),0.,22.)
 if practica:
  var a=jugadores[j]
  a.flight=false;a.vel=0.;a.hp=54.;a.esc=30.;a.slots=[[j,MAG[j],120],[j+7,MAG[j+7],120]];seleccionar(a,0);a.mochila=3;a.kits=5;a.vendas=8
  a.dir=-a.dir
  for b in jugadores:
   if b!=a:b.vivo=false;b.air=0.;b.muerte=-100.;b.flight=false
  activos=1
 if practica:fortificar(jugadores[j].p)
 else:
  for villa in mapa.towns:fortificar(Vector2(villa.x,-villa.y),9)
 ia.preparar(self)
 ave=Guardiana.new();ave.iniciar(self)
func zona():
 if cerco:ia.zona(self);return
 var l=0
 while l<7 and reloj>=TI[l+1]:l+=1
 cerrando=reloj>=SE[l]
 var fin_etapa=TI[l+1] if cerrando else SE[l]
 var ini=SE[l] if cerrando else TI[l]
 avance_z=clampf((reloj-ini)/(fin_etapa-ini),0.,1.)
 fase=l+1;restante=maxf(0.,fin_etapa-reloj)
 radio=lerpf(RA[l],RA[l+1],avance_z if cerrando else 0.);siguiente=RA[l+1]
 centro=final*(1.-radio/RA[0]);proximo=final*(1.-siguiente/RA[0])
func volar(a,d,dur,altura=0.,arriba=0.):
 a.ini=a.p;a.dest=d;a.vd=dur;a.vt=0.;a.flight=true;a.offset=arriba;a.apex=altura
 if d.distance_to(a.p)>2.:
  a.dir=(d-a.p).normalized()
  for k in range(1,51):
   var w=k/51.
   var dif=suelo(a.p.lerp(d,w))-lerpf(suelo(a.p),suelo(d),w)
   a.apex=maxf(a.apex,(dif+minf(15.,minf(w,1.-w)*d.distance_to(a.p)*.51))/(4.*w*(1.-w)))
 a.acto="";a.alt=arriba;a.imm=0.;a.imp=Vector2.ZERO
func altura(a):
 if a.flight:
  var w=clampf(a.vt/a.vd,0.,1.)
  return lerpf(suelo(a.ini)+a.offset,suelo(a.dest),w)+4*a.apex*w*(1.-w)
 return suelo(a.p)+a.air+(.11 if a.enCasa else .05)
func registrar(a,what,b=-1,amount=0):
 eventos.append([tick,a.id,what,b,amount])
func fx(a,tag,b,duracion=.36,valor=0,origen=NADA):
 serial+=1
 var o=origen if origen!=NADA else a.p
 pulsos.append([tick,a.id,tag,o.x,o.y,b.x,b.y,duracion,valor,serial])
func cartel(a,s,tiempo=1.):
 a.msg=s;a.hasta=reloj+tiempo
func golpe(a,b,q,tag,empuje=0.,cabeza=false):
 if a!=null and a.grupo==b.grupo:return
 if not b.vivo or fin>=0. or (b.imm>0 and tag not in ["zona","fuego"]):return
 if tag!="zona":q=roundf(q*.64)
 if tag=="balas":
  if cabeza:q=roundf(q*1.55)
  var equipo="casco" if cabeza else "chaleco"
  var vida="dur_"+equipo
  var porcentaje=[0.,.21,.32,.43] if cabeza else [0.,.16,.24,.32]
  var stop=minf(b[vida],roundf(q*porcentaje[b[equipo]]))
  b.absorbido=stop
  if stop>0:
   q-=stop;b[vida]-=stop
   if b[vida]<=0:
    b[equipo]=0;cartel(b,equipo.capitalize()+" roto");registrar(b,"rotura")
  a.critico=cabeza
  if cabeza:registrar(a,"critico",b.id,q)
 var prev=b.hp;var absorbe=0. if tag=="zona" else minf(b.esc,q)
 b.esc-=absorbe;b.hp=maxf(0.,b.hp-q+absorbe);b.rx=.203
 if tag!="zona":
  var real=prev-b.hp+absorbe;a.danio+=real;b.ultimo=reloj
  if real>0. and tag!="fuego":
   b.origen_impacto=a.p
   b.t_impacto=reloj
  registrar(a,"impacto_"+tag,b.id,real)
  a.acierto=tick;a.marcador=real
  if tag!="balas":a.critico=false
  fx(a,"hit",b.p,.36,real,b.p)
  b.imp+=(b.p-a.p).normalized()*empuje
 if b.id==blanco_practica and b.hp<=.001:
  b.hp=100.;b.casco=1;b.chaleco=1;b.dur_casco=28.;b.dur_chaleco=40.;b.burn=0.
  cartel(a,"Blanco derribado   ·   Reiniciado");registrar(a,"diana",b.id);return
 if b.hp<=.001:liga.perder(self,a,b,tag)
# La copia rápida se sincroniza con la ranura activa tras cada cambio de munición.
func guardar(a):
 if a.sel>=0:a.slots[a.sel]=[a.arma,a.carga,a.balas]
func seleccionar(a,ranura):
 if ranura not in [-1,0,1] or ranura>=0 and a.slots[ranura][0]<0:return false
 guardar(a);a.sel=ranura
 if ranura>=0:a.reciente=ranura
 var v=a.slots[ranura] if ranura>=0 else [-1,0,0]
 a.arma=v[0];a.carga=v[1];a.balas=v[2];a.mirando=false
 return true
func cambiar(a,k):
 if not a.vivo or fin>=0. or a.flight or k not in [-1,0,1]:return false
 if k>=0 and a.slots[k][0]<0:cartel(a,"Ranura vacía");return false
 if a.acto in ["disparo","libre","cambio"]:
  var despues=a.elegida if a.acto=="cambio" else a.sel
  a.pendiente=k if k!=despues else -2
  return k!=despues
 if k==a.sel or a.acto not in ["","recargar","gesto"]:return false
 if a.acto=="recargar":registrar(a,"interrumpir")
 a.elegida=k;lanzar(a,"cambio",9./24.,30)
 return true
func soltar(p,item):
 if item[0]<0:return
 cambios.append([p,"X"+str(cambios.size()),p,item[0],0,1,NOM[item[0]],item.duplicate()])
func municion(a,n):
 if a.sel>=0:
  a.balas=mini(36+a.mochila*28,a.balas+n);guardar(a)
 elif a.slots[a.reciente][0]>=0:a.slots[a.reciente][2]=mini(36+a.mochila*28,a.slots[a.reciente][2]+n)
 else:a.suelta=mini(36+a.mochila*28,a.suelta+n)
func capacidad(a):
 return (a.balas if a.sel>=0 else (a.slots[a.reciente][2] if a.slots[a.reciente][0]>=0 else a.suelta))<36+a.mochila*28
func recibir(a,item,ensayo=false):
 guardar(a)
 if item[0]<0:return true
 var ranura=-1
 for j in 2:
  if a.slots[j][0]==item[0]:
   if ensayo:ranura=j;break
   var antes=a.slots[j][2];var capacidad0=36+28*a.mochila
   if antes>=capacidad0:cartel(a,"Reserva completa");return false
   if a.sel==j:municion(a,item[1]+item[2])
   else:a.slots[j][2]=mini(capacidad0,antes+item[1]+item[2])
   cartel(a,"+ Munición de "+NOM[item[0]]);return true
  if a.slots[j][0]<0 and ranura==-1:ranura=j
 if ranura==-1:
  if a.sel<0 and not ensayo:cartel(a,"Elige qué arma reemplazar");return false
  ranura=a.sel if a.sel>=0 else a.reciente
  if not ensayo:soltar(a.p,a.slots[ranura])
 a.sel=-1
 a.slots[ranura]=[item[0],item[1],mini(36+a.mochila*28,item[2]+a.suelta)]
 a.suelta=0;seleccionar(a,ranura);cartel(a,NOM[item[0]]+"   /   Ranura "+str(ranura+1))
 return true
func elegir_practica(a,w):
 if not practica or w<0 or w>=15 or a.acto!="" or a.flight:return false
 return recibir(a,[w,MAG[w],120],true)
func cerca(a) -> Variant:
 if a.flight:return null
 # Dar prioridad a un objeto recién soltado que sí cabe.
 var elegido=null;var dist=3.24
 for k in cambios:
  var r0=k[0].distance_squared_to(a.p)
  if r0>=dist or saqueados.has(k[1]):continue
  if k[4]==0:
   if a.id!=manual and a.slots[1][0]>=0:continue
   if a.sel<0 and a.slots[0][0]>=0 and a.slots[1][0]>=0 and k[3] not in [a.slots[0][0],a.slots[1][0]]:continue
   if a.slots.any(func(v0):return v0[0]==k[3] and v0[2]>=36+a.mochila*28):continue
  elif not suministros.admite(a,k[4],k[3]):continue
  if vera(a.p,k[0]):dist=r0;elegido=k
 if elegido!=null:return elegido
 for k in drops:
  if not saqueados.has(k[1]) and a.p.distance_squared_to(k[0])<3.9 and vera(a.p,k[0]):return k
 var cel=Vector2i((a.p/10.).floor())
 for x in range(cel.x-1,cel.x+2):
  for y in range(cel.y-1,cel.y+2):
   for k in cofres.get(Vector2i(x,y),[]):
    if not saqueados.has(k[1]) and a.p.distance_squared_to(k[0])<2.61 and vera(a.p,k[0]):return k
 var mejor=null;var minimo=3.24
 for k in suministros.vecinos(a.p,1.8):
  if a.id!=manual:
   if k[4]==0 and a.slots[1][0]>=0:continue
   if not suministros.admite(a,k[4],k[3]) or k[1]==a.omitir:continue
  var r=a.p.distance_squared_to(k[0])
  if r<minimo and not saqueados.has(k[1]) and vera(a.p,k[0]):mejor=k;minimo=r
 return mejor
func lanzar(a,s,sec,clip):
 a.acto=s;a.dur=sec;a.t=0.;a.ataque=clip;a.cast=false
 registrar(a,s)
func recurso(a):
 var obj:Variant=cerca(a)
 if obj==null:return
 if obj[1].begins_with("T") and obj.size()==8 and obj[7] is float:
  bolsa_suelo.recoger(self,a,obj);return
 if obj.size()==7:
  suministros.tomar(self,a,obj);return
 if obj[1].begins_with("X"):
  if recibir(a,obj[7]):
   saqueados[obj[1]]=a.id;registrar(a,"suelo",0,obj[3]);fx(a,"loot",a.p,.53)
  return
 var w=a.tipo if obj[1]==a.nombre else obj[3]
 var prev=a.mochila
 a.mochila=maxi(1,a.mochila)
 var lote=obj[6] if obj.size()==8 else [w,MAG[w],MAG[w]*4+12]
 if not recibir(a,lote):
  if a.sel==-1 and w>=0 and a.slots[1][0]>=0:a.mochila=prev;return
 saqueados[obj[1]]=a.id
 a.kits=mini(2+a.mochila,a.kits+(1 if obj.size()<5 else obj[4]))
 a.esc=minf(50.,a.esc+39.)
 cartel(a,(NOM[w] if w>=0 else "Equipo")+"   ·   Mochila "+str(a.mochila)+"   ·   Escudo",1.8)
 registrar(a,"botin",a.arma,a.balas);fx(a,"loot",a.p,1.)
# Cálculo del rayo de cámara y de la trayectoria desde el personaje.
var bolsa_suelo=preload("res://Descartar.gd").new()
var barreras=[]
var blanco_practica=-1
func poner_barrera(a):
 if not a.vivo or a.flight or a.campo<=0 or a.acto!="" or fin>=0:return false
 var dir=a.dir.normalized()
 var o=a.p+dir*1.56
 for s in range(-5,6):
  var q=o+dir.orthogonal()*.29*s
  if bloqueado(q,.18) or absf(suelo(q)-suelo(a.p))>.49 or not vera(a.p,q):
   cartel(a,"Busca un espacio libre");return false
 for otra in barreras:
  if otra.p.distance_to(o)<2.95:cartel(a,"Demasiado cerca del campo");return false
 barreras.append({p=o,n=dir,vida=72.,fin=reloj+8.,id=a.id})
 a.campo-=1;registrar(a,"campo");cartel(a,"Barrera de luz   ·   8 s");return true
func en_linea(a,b):
 var d=b-a;var t=1.00001;var hit=null
 for item in barreras:
  if item.vida<=0. or reloj>=item.fin:continue
  var den=d.dot(item.n)
  if absf(den)<.0001:continue
  var f=(item.p-a).dot(item.n)/den
  if f>=0. and f<=1. and f<t and (a+d*f).distance_to(item.p)<=1.45:t=f;hit=item
 return [hit,t]
func linea_tiro(a,fin,altura_final):
 # Se comprueba el vuelo desde el arma. Una mira elevada no permite disparar
 # a través del alféizar desde una postura tendida.
 var inicio=a.p
 var alto=altura(a)+[1.035,.78,.44][a.postura]
 var largo=inicio.distance_to(fin)
 var n=maxi(1,ceili(largo/(.09 if largo<9. else .20)))
 for k in range(1,n):
  var t=k/float(n);var punto=inicio.lerp(fin,t)
  var y=lerpf(alto,altura_final,t)
  if bloqueado(punto,.021,false,"",y) or suelo(punto)>y:return false
  for borde in altos.get(Vector2i((punto/10.).floor()),[]):
   if y<borde[3] or y>borde[4]:continue
   var d=(punto-borde[0]).rotated(borde[2]).abs()-borde[1]
   if maxf(d.x,d.y)<.021:return false
 return true
func puntero(a,cam,ray,ads=false,error=0.):
 var normal=ray.normalized().rotated(Vector3.UP,error)
 var alcance=ALC[a.arma] if a.arma>=0 else 2.
 var fo=Vector2(normal.x,normal.z).normalized();var ua=Vector2(cam.x,cam.z)
 var res={id=-1,altura=0.,cabeza=false,dist=alcance,dir=fo}
 var d0=(a.p-ua).dot(fo)
 var factor=normal.y/maxf(.01,Vector2(normal.x,normal.z).length())
 var goal=ua+fo*(alcance+d0)
 res.dir=(goal-a.p).normalized();res.altura=cam.y+factor*(alcance+d0)
 for b in jugadores:
  if a.grupo==b.grupo or not b.vivo or b.flight:continue
  var dist=b.p.distance_to(a.p);var l=(b.p-ua).dot(fo)
  if l<.01 or dist>res.dist or (b.p-a.p).dot(fo)<.05:continue
  var sc=Arsenal.ESCALA[b.tipo]
  var y=(cam.y+factor*l-altura(b))/sc
  var descenso=[0.,.35,.94][b.postura]
  if b.postura==2:
   var atras=b.p-b.dir*.57
   if y<.93:
    var d2=(atras-ua).dot(fo)
    if minf(absf((b.p-ua).cross(fo)),absf((atras-ua).cross(fo)))<.31 and d2>.01 and y>=0. and linea_tiro(a,b.p,cam.y+factor*l):
     res={id=b.id,altura=cam.y+factor*l,cabeza=false,dir=(b.p-a.p).normalized(),dist=dist}
     continue
  y+=descenso
  var radio=.37 if y>1.74 else .32
  if a.arma in [1,14]:radio+=minf(.56,dist*.035)
  if not ads:radio+=.045
  if y<descenso or y>2.85 or absf((b.p-ua).cross(fo))>radio:continue
  if not linea_tiro(a,b.p,cam.y+factor*l):continue
  res={id=b.id,altura=cam.y+factor*l,cabeza=y>1.79,dir=(b.p-a.p).normalized(),dist=dist}
 if a.arma>=0:ave.apuntar(self,a,cam,normal,res)
 return res
func entrenar(a,contrario=-1):
 if not practica:return false
 var rival=jugadores[blanco_practica if blanco_practica>=0 else (contrario if contrario>=0 else (a.id+1)%7)]
 if rival.vivo:
  duelo=false;rival.canal=0;impactos=impactos.filter(func(e):return e.id!=rival.id)
  rival.vivo=false;rival.muerte=-100.;activos=1;blanco_practica=-1;return true
 for giro in [0.,.45,-.45,.95,-.95,1.7,-1.7,3.14]:
  for d in [8.,5.,3.5]:
   var v0=a.dir.rotated(giro);var sitio=a.p+v0*d
   if bloqueado(sitio,.68) or not vera(a.p,sitio) or absf(suelo(sitio)-suelo(a.p))>.5:continue
   rival.canal=0;rival.agotada=false;rival.cd=0.;rival.guardia=-1;rival.ult=-10.
   rival.vivo=true;rival.p=sitio;rival.dir=-v0;rival.hp=100.;rival.esc=0.;rival.acto="";rival.vel=0.;rival.rx=0.
   rival.burn=0.;rival.imp=Vector2.ZERO;rival.casco=1;rival.chaleco=1;rival.dur_casco=28.;rival.dur_chaleco=40.
   rival.flight=false;rival.imm=0.;rival.arma=-1;rival.sel=-1
   a.dir=v0;blanco_practica=rival.id;activos=2;cartel(a,"Blanco de práctica   ·   "+str(d)+" m")
   return true
 cartel(a,"Busca una zona despejada");return false
func reto(a):
 if not practica or a.acto!="" or a.canal>0:return
 if blanco_practica>=0:entrenar(a)
 if entrenar(a,Pulso.VENCE[a.tipo]):
  duelo=true;a.cd=0.;a.guardia=-1
  cartel(a,"Mantén el poder para bloquear a "+N[blanco_practica],3.5)
func destino(a,cmd,manual_mode=false):
 var dist=130. if manual_mode else 80.;var who=-1
 for b in jugadores:
  if not b.vivo or a.grupo==b.grupo or b.flight:continue
  var u=b.p-a.p;var largo=u.length()
  if largo>dist:continue
  if manual_mode and u.normalized().dot(cmd)<(.993 if a.mirando else (.67 if largo<4 else .965)):continue
  if not vera(a.p,b.p):continue
  dist=largo;who=b.id
 return who
func disparo(a):
 var w=a.arma;var dir=a.dir;var r=ALC[w];var quien=-1
 a.num+=1
 var sesgo=(.0034 if a.mirando else .016)*sin(2.81*a.num+5*a.id)
 if manual!=a.id and (a.num+2*a.id)%5==2:sesgo=.24
 var directo=a.id==manual and a.cam!=null and a.ray!=null
 var alto_impacto=null
 var es_cabeza=false
 if directo:
  var precision=.27 if a.mirando and a.vel<.42 else (1.32 if a.vel>1. else .67)
  var resultado=puntero(a,a.cam,a.ray,a.mirando,sesgo*precision)
  r=resultado.dist;dir=resultado.dir;quien=resultado.id;alto_impacto=resultado.altura;es_cabeza=resultado.cabeza
  a.dir=dir
 else:
  dir=dir.rotated(sesgo)
  for b in jugadores:
   if not b.vivo or a.grupo==b.grupo or b.flight:continue
   var delta=b.p-a.p;var d=delta.dot(dir)
   if d<=0 or d>=r or absf(delta.cross(dir))>(.72+.084*d if w==14 else (.52 if w!=1 else .7+.077*d)):continue
   if not ia.ojo(self,a,b):continue
   r=d;quien=b.id
 a.carga-=1;guardar(a)
 var pos=a.p+dir*r
 var zona_barrera=en_linea(a.p,pos)
 var choca=zona_barrera[0]!=null
 if choca:
  var campo=zona_barrera[0]
  pos=a.p.lerp(pos,zona_barrera[1]);quien=-1
  if linea_tiro(a,pos,lerpf(altura(a)+1.035,alto_impacto,zona_barrera[1]) if directo and alto_impacto!=null else suelo(pos)+1.05):
   campo.vida-=DMG[w];fx(a,"bloqueo",pos,.32);registrar(a,"bloqueo",campo.id,DMG[w])
  else:choca=false
  alto_impacto=null
 if quien==Guardiana.ID_AVE:
  ave.herir(self,a,DMG[w]);pos=ave.p
 elif quien>=0:
  var victima=jugadores[quien];pos=victima.p
  golpe(a,victima,roundf(DMG[w]*(clampf(1.28-r*.049,.36,1.1) if w==1 else 1.)),"balas",2.,es_cabeza)
 elif not choca:
  var y0=altura(a)+[1.035,.78,.44][a.postura]
  for j in range(1,ceili(r/.31)):
   var d0=.31*j;var punto=a.p+dir*d0
   var y1=lerpf(y0,alto_impacto,d0/r) if directo else suelo(punto)+.85
   if bloqueado(punto,.02,false,"",y1) or suelo(punto)>y1:
    pos=punto;alto_impacto=maxf(y1,suelo(pos)+.08);break
 if w==13 and not choca:
  fx(a,"onda",pos,.55,w)
  for b in jugadores:
   if b!=a and b.vivo and b.id!=quien and not b.flight and b.p.distance_to(pos)<3.6 and vera(pos,b.p) and en_linea(pos,b.p)[0]==null:golpe(a,b,14.,"balas",4.)
 if w==14 and quien>=0:jugadores[quien].burn=.86;jugadores[quien].dot=.45;jugadores[quien].quemado=a.id
 fx(a,"tiro",pos,.205,w)
 pulsos[-1].append(alto_impacto)
 registrar(a,"bala",quien,a.carga)
func poder(a):
 Pulso.guardar(self,a)
func resolver(a,dt):
 a.t+=dt
 var u=a.t/a.dur;var w=a.arma
 if a.acto=="salto" and a.cruce!=null:
  a.paso_salto+=1
  ventanas.avanzar(self,a)
  u=a.paso_salto/float(FIN_SALTO)
 elif a.acto=="salto":
  a.paso_salto+=1
  var f=clampf((a.paso_salto-CARGA_SALTO)/float(AIRE),0.,1.)
  if a.paso_salto==CARGA_SALTO:
   fx(a,"impulso",a.p,.35);registrar(a,"impulso")
  # El salto desde reposo sigue midiendo un metro. En movimiento se conserva el impulso horizontal.
  var carrera=a.impulso_salto>.05
  var largo=a.impulso_salto*minf(FIN_SALTO,a.paso_salto)*DT if carrera else PASO_SALTO*f
  var meta=a.salida_salto+a.dir_salto*largo
  var previa=a.p
  if not a.tope_salto and (carrera or (f>0. and a.paso_salto<=CARGA_SALTO+AIRE)):
   if maxf(absf(meta.x),absf(meta.y))>1997. or bloqueado(previa.lerp(meta,.5),.30) or bloqueado(meta,.30) or absf(suelo(meta)-suelo(a.p))>.30:
    a.tope_salto=true
   else:a.p=meta
  a.vel=previa.distance_to(a.p)/dt
  a.air=4.*ALTURA_SALTO*f*(1.-f)
  if a.paso_salto==CARGA_SALTO+AIRE:
   fx(a,"pisada",a.p,.42);registrar(a,"pisada")
  u=a.paso_salto/float(FIN_SALTO)
 if a.acto=="disparo" and w==12:
  while a.serie<3 and u>=[.143,.43,.715][a.serie] and a.carga>0 and fin<0:
   disparo(a);a.serie+=1
  a.cast=true
 var aplica=.93 if a.acto in ["curar","recargar","abrir","venda"] else (.21 if a.acto=="disparo" else .433)
 if not a.cast and u>=aplica:
  a.cast=true
  match a.acto:
   "abrir":recurso(a)
   "disparo":disparo(a)
   "cambio":
    seleccionar(a,a.elegida);registrar(a,"equipada",a.sel,a.arma)
   "libre":
    fx(a,"guante",a.p+a.dir*1.32,.27,a.golpes%2)
    var elegido=-1;var r0=2.04
    for b in jugadores:
     if a==b or not b.vivo or b.flight:continue
     var v=b.p-a.p
     if v.length()<r0 and v.normalized().dot(a.dir)>.39 and vera(a.p,b.p):
      elegido=b.id;r0=v.length()
    if elegido>=0:golpe(a,jugadores[elegido],15. if a.golpes%2 else 21.,"libre",3.)
   "venda":
    var cura=minf(18.,100.-a.hp)
    a.hp+=cura;a.vendas-=1;fx(a,"cura",a.p,.89);cartel(a,"Vida   +"+str(int(cura)));registrar(a,"salud",a.id,cura)
   "curar":
    var valor=minf(43.,100.-a.hp)
    a.hp+=valor;a.kits-=1;a.med+=1;fx(a,"cura",a.p,1.25)
    cartel(a,"Vida   +"+str(int(valor)));registrar(a,"salud",a.id,valor)
   "recargar":
    var n=mini(MAG[w]-a.carga,a.balas);a.carga+=n;a.balas-=n;guardar(a);registrar(a,"cargador",w,n)
   "especial":poder(a)
   "arma":
    fx(a,"corte",a.p+a.dir*2.7,.52,a.combo%2)
    for b in jugadores:
     if a.grupo==b.grupo or not b.vivo or b.flight:continue
     var sep=b.p-a.p;var r=sep.length()
     if r<=([3.07,2.89,2.81,8.9,10.2,7.8,3.4][a.tipo]) and sep.normalized().dot(a.dir)>.14 and vera(a.p,b.p):
      golpe(a,b,Arsenal.FUERZA[a.tipo],"filo",3.)
      if a.id in [3,4,5]:fx(a,"rayo",b.p,.31)
 if u>=1.:
  a.acto=""
  if a.pendiente!=-2:
   var proxima=a.pendiente;a.pendiente=-2
   cambiar(a,proxima)
func iniciar(a,q,dir):
 if q in ["slot0","slot1","libre0"]:
  cambiar(a,["slot0","slot1"].find(q));return
 if a.acto!="" or a.flight or not a.vivo:return
 if q in ["arma","disparo"] and a.arma<0:
  a.golpes+=1;lanzar(a,"libre",(11. if a.golpes%2 else 14.)/24.,28 if a.golpes%2 else 29);return
 match q:
  "campo":poner_barrera(a)
  "abrir":
   var obj=cerca(a)
   if obj!=null:lanzar(a,q,.47 if obj.size()==7 or obj[1].begins_with("X") or obj[1].begins_with("T") else 1.,20)
  "venda":
   if a.vendas>0 and a.hp<99.99:lanzar(a,q,.93,19)
  "gesto":lanzar(a,q,2.24,3 if a.emote==0 else 0)
  "giro":lanzar(a,q,1.17,11)
  "curar":
   if a.kits>0 and a.hp<99.99:a.ult_cura=reloj;lanzar(a,q,1.78,19)
  "disparo":
   if a.carga==0:iniciar(a,"recargar",dir)
   elif a.gun<=0:
    a.gun=CAD[a.arma]
    a.serie=0;lanzar(a,q,CAT.DIS[a.arma]/24.,31+a.arma*2)
  "recargar":
   if a.arma>=0 and a.carga<MAG[a.arma] and a.balas>0:lanzar(a,q,CAT.REC[a.arma]/24.,32+a.arma*2)
  "especial":Pulso.soltar(self,a,0)
  "exhibir":
   if practica and a.cd<=0.:
    Pulso.soltar(self,a,0);a.intensidad=240
    cartel(a,PODER[a.tipo]+"   ·   2800 m²",1.4)
  "arma":
   if a.sword<=0:
    a.combo+=1;a.sword=.86
    lanzar(a,q,.814,(22 if a.combo%2 else 23) if a.id==0 else 6)
  "esquiva":
   if a.dodge<=0:
    a.imm=.354;a.dodge=2.3;a.evade=reloj;a.imp=dir*12.;lanzar(a,q,.563,12)
  "salto":
   if a.air==0:
    a.salida_salto=a.p;a.dir_salto=dir.normalized() if dir.length()>.1 else a.dir.normalized()
    a.dir=a.dir_salto;a.paso_salto=0;a.tope_salto=false;a.impulso_salto=clampf(a.vel,0.,5.6) if a.vel>1. else 0.;a.imp=Vector2.ZERO
    a.cruce=ventanas.buscar(self,a.p,a.dir_salto)
    if a.cruce!=null:
     a.dir=a.cruce.dir;a.dir_salto=a.dir;registrar(a,"ventana")
    lanzar(a,q,FIN_SALTO/24.,7)
func avanzar_pie(a,v,dt):
 var x=(v+a.imp)*dt;a.imp*=exp(-5.5*dt)
 var prev=a.p
 # Subdividir impulsos grandes. El personaje puede deslizarse a lo largo del muro.
 var pasos=maxi(1,ceili(maxf(absf(x.x),absf(x.y))/.27))
 x/=pasos
 for k in pasos:
  for dim in 2:
   if x[dim]==0.:continue
   var pos=a.p;pos[dim]+=x[dim]
   if absf(pos[dim])<=1997. and not bloqueado(pos) and suelo(pos)-suelo(a.p)<.68:a.p=pos
 a.vel=(prev-a.p).length()/dt
func ruta(a,dt):
 if a.acto=="salto":return
 var t=a.ia
 if t.umbral!=null and ia.cruzar(self,a,dt):return
 a.agotada=false
 var k=a.tipo
 if a.paso<=4:
  var path=[a.via,a.home,a.uso,a.home,a.out]
  var goal=path[a.paso];var vector=goal-a.p

  if vector.length()<.14:
   if a.paso==2 and a.arma<0 and not saqueados.has(a.nombre):
    iniciar(a,"abrir",a.dir);a.vel=0.;return
   a.paso+=1
   if a.paso==4 and cerco:
    t.umbral=ia.atajo(self,a,centro,true)
    if t.umbral!=null:a.paso=5
   return
  a.dir=vector.normalized()
  avanzar_pie(a,vector.limit_length(4.75*dt)/dt,dt)
  return
 if a.objetivo>=0 and not jugadores[a.objetivo].vivo:a.objetivo=-1
 ia.ver(self,a)
 var b=jugadores[a.objetivo] if a.objetivo>=0 else null
 if ia.cubrir(self,a,b,dt):return
 var move=Vector2.ZERO;var q=""
 if not b and (cerco or (t.memoria!=NADA and not a.fuera)):
  a.canal=0;ia.patrullar(self,a,dt);return
 if not b:a.canal=0
 if b:
  var delta=b.p-a.p;var dis=delta.length()
  if a.sel>=0 and a.slots[1-a.sel][0]>=0 and a.acto=="":
   var alternativa=a.slots[1-a.sel]
   if alternativa[1]>0 and (a.carga==0 or dis>ALC[a.arma] and ALC[alternativa[0]]>dis):
    cambiar(a,1-a.sel);return
  if a.acto=="" or a.acto=="disparo":a.dir=delta.normalized()
  var tact=2.12 if k in [0,1,6] or a.balas+a.carga<=0 else (4.35 if k==2 else 7.)
  move=a.dir*clampf((dis-tact)*1.45,-1.,1.)+Vector2(-a.dir.y,a.dir.x)*sin(reloj*1.37+4*k)*.61
  a.sprint=dis>19.
  if a.canal==0 and a.acto=="" and dis>3. and not ia.despejado(self,a.p,a.p+a.dir*1.3) and (a.enCasa or dis<12.):
   ia.guiar(self,a,b.p,dt);return
  if en_linea(a.p,b.p)[0]!=null:
   move=a.dir.orthogonal()*(1. if k%2 else -1.)+a.dir*.25
  if a.acto=="" and a.cd<=0. and (a.canal>0 or dis<[9.,9.,9.,18.,27.,22.,18.][k]):
   var cuanto=clampi(roundi(24.*PI*pow(dis+.84,2)/70.),26,201) if k<3 else [64,76,98,112,240,72,94][k]
   if b.canal>0 and Pulso.VENCE[k]==b.tipo:cuanto=32
   if a.canal>=cuanto or (a.canal>=24 and a.hp<30.):Pulso.soltar(self,a,a.canal)
   else:Pulso.concentrar(self,a)
   a.vel=0.;return

  elif dis<2.91 and a.sword<=0:q="arma"
  elif a.arma>=0 and a.carga==0 and a.balas>0:q="recargar"
  elif b.acto=="especial" and a.dodge<=0 and sin(2.1*reloj+3*k)>.42:q="esquiva"
  elif a.gun<=0 and a.balas+a.carga>0 and a.arma>=0 and dis<minf(ALC[a.arma],44.) and sin(reloj*(1.12+.031*k)+k*2.)<.15:q="disparo"
  elif a.balas+a.carga<=0 and dis<7.:q="arma"
  if a.p.distance_to(centro)>radio-.5:move=(centro-a.p).normalized()
  a.lateral=absf(move.cross(a.dir))>.43
  a.inverso=move.cross(a.dir)>0 if a.lateral else move.dot(a.dir)<0
 else:
  a.lateral=false;a.inverso=false
  if a.hp<74 and a.kits>0:q="curar"
  elif a.hp<78 and a.vendas>0:q="venda"
  elif a.arma>=0 and a.carga<MAG[a.arma] and a.balas>0:q="recargar"
  if (tick+k)%31==0 or a.rumbo==Vector2.ZERO:
   a.rumbo=rumbo(a)
   var distancia=39.
   if radio>54. and not a.fuera:
    for obj in suministros.vecinos(a.p,39.)+drops+cambios:
     var r=obj[0].distance_to(a.p)
     if r>=distancia or saqueados.has(obj[1]) or a.omitir==obj[1]:continue
     if obj.size()==7 and (obj[5]==0 or not suministros.admite(a,obj[4],obj[3]) or (obj[4]==0 and a.slots[1][0]>=0)):continue
     if vera(a.p,obj[0]):a.rumbo=obj[0];distancia=r
  var des=(proximo if a.fuera else a.rumbo)-a.p
  var largo=des.length()
  a.parado=a.parado+dt if a.vel<.32 and largo>1.5 and not a.acto else 0.
  if (largo>142 or a.parado>2.4) and a.ala<=0 and radio>37 and a.acto=="":
   var objetivo=aterrizaje(a.p+des.limit_length(246.))
   var r=a.p.distance_to(objetivo)
   if r>8:
    volar(a,objetivo,maxf(2.,r/24.),minf(48.,12+largo*.14));a.ala=28.;registrar(a,"viaje");return
  if largo<1.46 and not a.fuera and cerca(a)!=null:q="abrir"
  a.sprint=largo>22.
  for giro in [0,1,-1,2,-2,3,-3,4,-4,5,-5]:
   var d=des.normalized().rotated(giro*.36)
   if not bloqueado(a.p+d*.7,.42) and not bloqueado(a.p+d*1.27,.4):
    move=d*minf(1.,largo);break
  if move.length()>.02:a.dir=move.normalized()
 if a.acto=="":iniciar(a,q,move.normalized() if q!="esquiva" else Vector2(a.dir.y,-a.dir.x))
 avance(a,move,dt)
func aterrizaje(q):
 for j in 84:
  var p0=q+Vector2.RIGHT.rotated(j*2.39996)*(.8*j)
  if bloqueado(p0,.81) or suelo(p0)<1.:continue
  var cerca_villa=false
  for t in lugares:
   if p0.distance_to(Vector2(t[0],t[1]))<108.:cerca_villa=true;break
  if not cerca_villa:return p0
 return final
func rumbo(a):
 var i=a.tipo
 if liga.total>7:
  var ang0=TAU*(a.grupo+.5)/liga.miembros.size()+semilla*.23+.0007*reloj
  var base0=centro.lerp(proximo,.34)+Vector2.RIGHT.rotated(ang0)*radio*(.51+.12*sin(a.grupo*2.41+reloj*.021))
  return base0+Vector2.RIGHT.rotated(a.id*2.399)*minf(7.,radio*.11)
 var ang=[2.12,1.22,-2.74,-1.84,-.78,.13,2.98][i]
 var duos=[2.12,2.12,-2.74,-2.74,.13,.13,3.54][i]
 var cita=[150.,150.,397.,397.,636.,636.,806.][i]+(semilla%5)*3
 ang=lerp_angle(ang,duos,smoothstep(cita-46.,cita,reloj))
 var baja=1.-.74*smoothstep(910.,994.,reloj)
 var dist=lerpf(radio,siguiente,.48 if cerrando else .19)*(.68+.062*sin(.023*reloj+duos))*baja
 var sentido=Vector2.RIGHT.rotated(ang+.29*sin(.0067*reloj+semilla*.75))
 var q=centro.lerp(proximo,.4)+sentido*dist+Vector2.RIGHT.rotated(i*1.71+reloj*.059)*minf(9.,radio*.19)
 return aterrizaje(q) if radio>50 else q
func avance(a,m,dt):
 if a.acto=="salto":return
 var rapidez=5.6 if a.sprint else (2.44 if a.mirando else 3.6)
 if a.postura>0:rapidez=(1.64 if a.postura==1 else .82)*(.77 if a.mirando else 1.)
 if a.lento>0:rapidez*=.55
 if a.acto in ["curar","abrir","venda","gesto","giro","aterrizar"]:rapidez=0.
 elif a.acto in ["arma","especial","libre"]:rapidez*=.39
 elif a.acto=="esquiva":rapidez=.2
 elif a.acto!="" and a.acto!="salto":rapidez*=.56
 avanzar_pie(a,m.limit_length()*rapidez,dt)
func accion(a,orden,dt):
 var m=orden[0];var frente=orden[1];var q=orden[2];a.sprint=orden[3]
 a.mirando=orden.size()>=5 and orden[4] and a.arma>=0
 if q in ["agachar","tumbar"]:
  if not a.flight and a.acto in ["","disparo","recargar"]:
   var sig=1 if q=="agachar" else 2
   a.postura=0 if a.postura==sig else sig
   registrar(a,q)
  q=""
 if q in ["salto","volar","arma","especial","esquiva","gesto","giro","curar","venda","abrir"] and a.acto=="" and (q!="especial" or a.cd<=0.):a.postura=0
 if a.mirando or a.postura:a.sprint=false
 a.lateral=(a.mirando or a.acto in ["disparo","recargar"]) and absf(m.cross(frente))>.4
 a.inverso=m.cross(frente)>.0 if a.lateral else (a.mirando and m.dot(frente)<0.)
 if a.acto=="gesto" and (m.length()>.18 or q in ["disparo","salto","arma","canalizar"]):a.acto=""
 a.cam=orden[5] if orden.size()>6 else null
 a.ray=orden[6] if orden.size()>6 else null
 a.objetivo=destino(a,frente,true)
 if q!="canalizar":a.agotada=false
 if q=="cancelar":a.canal=0;q=""
 if q=="canalizar" or a.canal>0:
  if a.acto=="":
   a.dir=frente
   if a.objetivo>=0:a.dir=(jugadores[a.objetivo].p-a.p).normalized()
  if q=="canalizar":Pulso.concentrar(self,a)
  elif a.canal>0:Pulso.soltar(self,a,a.canal)
  q=""
  if a.canal>0:m=Vector2.ZERO
 if a.cam!=null and a.arma>=0 and a.canal==0 and q not in ["arma","especial","exhibir"]:
  var ap=puntero(a,a.cam,a.ray,a.mirando)
  a.objetivo=ap.id
  if q=="disparo" or a.acto=="disparo" or a.mirando:frente=ap.dir
 if a.acto=="":
  if a.canal>0:pass
  elif a.objetivo>=0 and q in ["especial","exhibir","disparo","arma"]:a.dir=(jugadores[a.objetivo].p-a.p).normalized()
  else:a.dir=frente if m.length()<.12 or q!="" or a.mirando else m.normalized()
 if q=="volar" and not cerco and a.ala<=0. and a.acto=="" and not a.enCasa:
  var obj=a.marca if a.marca!=NADA else aterrizaje(proximo)
  if obj.distance_to(a.p)>23. and not bloqueado(obj,.48):
   volar(a,obj,clampf(obj.distance_to(a.p)/61.,3.,23.),68.)
   a.ala=22.;registrar(a,"viaje")
  return
 if q=="salto" and a.acto=="":
  # La intención del joystick también permite correr y despegar en el mismo paso de simulación.
  if m.length()>.12:a.vel=(5.6 if a.sprint else (2.44 if a.mirando else 3.6))*m.length()*(.55 if a.lento>0 else 1.)
  else:a.vel=0.
 iniciar(a,q,m.normalized() if m.length()>.1 else (frente if q=="salto" else Vector2(frente.y,-frente.x)))
 avance(a,m,dt)
 interior_de(a)
func interior_de(a):
 a.enCasa=false
 for h in mapa.towns:
  if Vector2(h.x,-h.y).distance_to(a.p)>160:continue
  for casa in h.homes:
   var u=(a.p-Vector2(casa.x,-casa.y)).rotated(casa.a).abs()
   if u.x<casa.w and u.y<casa.d:a.enCasa=true;break
func estado(a):
 if not a.vivo:
  var trans=reloj-a.muerte
  if a.previo or trans>.69:
   a.clip=61;a.f=.32;return
  a.clip=14;a.f=trans*.91;return
 if a.caido:
  var u=reloj-a.caida
  a.clip=14 if u<.9 else (62 if a.vel>.07 else 61)
  a.f=u*.87 if u<.9 else fposmod(reloj*.62,1.);return
 if a.salvando>=0:a.clip=19;a.f=a.auxilio/3.;return
 if fin>=0:a.clip=15;a.f=fposmod((reloj-fin)/2.4,1.);return
 if a.flight:a.clip=21;a.f=fposmod(reloj*.67,1.);return
 if a.acto!="salto" and a.vel>.16:
  var longitud=3.16 if a.vel>3.9 else (1.06 if a.lateral else 1.53)
  if a.postura:longitud=1.12 if a.postura==1 else .82
  a.avance_pie=DT*clampf(a.vel/longitud,.37,2.84)*(-1. if a.inverso else 1.)
  a.pasos=fposmod(a.pasos+a.avance_pie,1.)
 else:a.avance_pie=0.
 if a.canal>0:
  a.clip=10;a.f=minf(.346,a.canal/40.)+.027*sin(a.canal*.158)*minf(1.,a.canal/18.)+.062*a.canal/240.
  return
 if a.acto!="":a.clip=a.ataque;a.f=minf(1.,a.t/a.dur);return
 if a.rx>.062:a.clip=13;a.f=(.203-a.rx)/.203;return
 if a.postura>0:
  var mueve=a.vel>.12
  a.clip=(9 if mueve else 8) if a.postura==1 else (62 if mueve else 61)
  a.f=a.pasos if mueve else fposmod(a.f+DT*.63,1.)
  return
 if a.vel>.3:
  a.clip=16 if a.lateral else ((25 if a.arma>=0 else 2) if a.vel>3.9 else 1)
  a.f=a.pasos
 else:
  a.clip=24 if a.arma>=0 else 27;a.f=fposmod(a.f+DT*.7,1.)
func paso(orden=[]):
 tick+=1;reloj=tick*DT
 for k in range(barreras.size()-1,-1,-1):
  if barreras[k].fin<=reloj or barreras[k].vida<=0:barreras.remove_at(k)
 if manual>=0 and orden.size()>6:
  jugadores[manual].cam=orden[5];jugadores[manual].ray=orden[6]
 if not practica and fin<0.:zona()
 if not zonas.is_empty():zonas=zonas.filter(func(x):return tick<x.fin)
 for a in jugadores:
  if not a.vivo or fin>=0:continue
  for etiqueta in ["cd","gun","sword","dodge","imm","lento","rx","ala"]:a[etiqueta]=maxf(0.,a[etiqueta]-DT)
  if a.cd<.00001:a.cd=0.
  a.fuera=not practica and (a.p.distance_to(centro)>radio or radio<=0.)
  if a.fuera and tick%12==0:
   registrar(a,"tormenta")
   golpe(null,a,PELIGRO[fase-1]*.5,"zona")
  if a.burn>0:
   a.burn-=DT;a.dot-=DT
   if a.dot<=0:
    a.dot+=.51;golpe(jugadores[a.quemado],a,4.,"fuego")
  if not a.vivo or fin>=0:continue
  if tick%6==0 and not a.flight and not zonas.is_empty():
   for z in zonas:
    if z.tipo==2 and not z.exentos.has(a.id) and jugadores[z.id].grupo!=a.grupo and a.p.distance_squared_to(z.origen)<=z.r*z.r and vera(z.origen,a.p) and a.imm<=0. and not a.caido:
     a.lento=maxf(a.lento,.36)
     if not z.helados.has(a.id):
      z.helados[a.id]=true
      a.hielo=maxf(a.hielo,.38+.72*z.f);a.canal=0;a.salvando=-1;a.auxilio=0.
      registrar(jugadores[z.id],"congelar",a.id,a.hielo)
  if a.hielo>0. and not a.caido:a.hielo=maxf(0.,a.hielo-DT);a.vel=0.;continue
  if liga.tam>1 and liga.auxilio(self,a,orden):continue
  if a.id!=manual and reloj-a.revivido<.7:a.vel=0.;continue
  if a.flight:
   a.vt+=DT
   a.p=a.ini.lerp(a.dest,clampf(a.vt/a.vd,0.,1.))
   if a.vt>=a.vd:
    a.flight=false;a.vel=0.;lanzar(a,"aterrizar",.57,26);fx(a,"aterrizaje",a.p,.69)
   continue
  var termina_salto=a.acto=="salto" and a.paso_salto==FIN_SALTO-1
  if a.acto!="":resolver(a,DT)
  if fin>=0:break
  if termina_salto:
   if a.tope_salto:a.vel=0.
  elif a.id==blanco_practica:
   a.vel=0.;a.dir=(jugadores[manual].p-a.p).normalized()
   if duelo:
    a.objetivo=manual
    if a.canal>=120:
     Pulso.soltar(self,a,a.canal);duelo=false
    else:Pulso.concentrar(self,a)
  elif a.id==manual:accion(a,orden,DT)
  else:
   ruta(a,DT)
   if cerco or a.paso<5 or a.enCasa or not ventanas.proximas(a.p).is_empty():interior_de(a)
 Pulso.avanzar(self)
 ave.paso(self)
 if liga.total>7:liga.agrupar(self)
 for a in jugadores:
  if a.vivo and not a.flight and fin<0:
   for b in (liga.vecinos(a) if liga.total>7 else jugadores):
    if not b.vivo or b.id<=a.id or b.flight:continue
    var delta=b.p-a.p
    if delta.length()<1.38:
     var dir=delta.normalized() if delta.length()>.001 else Vector2.RIGHT
     var cor=dir*(1.38-delta.length())*.5
     if not bloqueado(a.p-cor):a.p-=cor
     if not bloqueado(b.p+cor):b.p+=cor
  estado(a)
func tablero(foco=-1):
 var hs=[]
 for a in jugadores:
  if foco>=0 and a.id!=foco:
   hs.append({id=a.id,vivo=a.vivo,grupo=a.grupo,x=a.p.x,y=a.p.y})
   continue
  var s=a.msg if a.hasta>reloj else ""
  var prog=0.
  if a.acto in ["abrir","curar","recargar","venda"]:
   s={"abrir":"Recogiendo","venda":"Aplicando venda","curar":"Aplicando botiquín","recargar":"Recargando"}[a.acto]
   prog=a.t/a.dur
  if not a.vivo:s="Eliminado"
  hs.append({grupo=a.grupo,caido=a.caido,canal=a.canal,area=Pulso.superficie(a.canal),contrarresta=N[Pulso.VENCE[a.tipo]],postura=a.postura,slots=a.slots.duplicate(true),suelta=a.suelta,reciente=a.reciente,sel=a.sel,pendiente=a.pendiente,actual=a.arma,vendas=a.vendas,id=a.id,x=a.p.x,y=a.p.y,vivo=a.vivo,bajas=a.bajas,fuera=a.fuera,mensaje=s,progreso=prog,arma=(NOM[a.arma]+"   /   "+TIPOS[a.arma] if a.arma>=0 else "Puños"),carga=a.carga,balas=a.balas,esc=a.esc,hp=a.hp,mochila=a.mochila,casco=a.casco,chaleco=a.chaleco,dur_casco=a.dur_casco,dur_chaleco=a.dur_chaleco,campo=a.campo,acierto=tick-a.acierto,critico=a.critico,marcador=a.marcador,vel=a.vel,kits=a.kits,cd=a.cd,cerca=(cerca(a)!=null if a.id==manual or liga.total<=7 else false)})
 var avisos=[]
 for e in feed:
  if reloj<e[0]:avisos.append(e[1])
 return {cerco=cerco,plano=(tejados if cerco else []),heroes=hs,lugares=lugares,practica=practica,feed=avisos,seg=(fin if fin>=0. else reloj),cierra=cerrando,avance=avance_z,nx=proximo.x,ny=proximo.y,mx=centro.x,my=centro.y,rad=radio,sig=siguiente,vivos=activos,nota=nota if reloj<nota_hasta else "",fase=fase,tempo=restante}
