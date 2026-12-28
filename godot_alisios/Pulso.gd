extends RefCounted
# Valores en metros y en pasos del reloj de combate (24 Hz).
const MAXIMO=240
const TRAMO=180.
const VENCE=[1,2,4,0,6,3,5]
const TIEMPO=[.548,.428,.579,.463,.564,.59,.51]
const ALCANCE=[0.,0.,0.,18.,25.,18.,16.]
const BASE=[34.,41.,24.,29.,35.,37.,33.]
static func superficie(pasos):
 return clampf(float(pasos)/MAXIMO*2800.,20.,2800.)
static func radio(pasos):
 return sqrt(superficie(pasos)/PI)
static func punto(c,a):
 if a.tipo<3:return a.p
 var dir=a.dir.normalized()
 var largo=6.
 if a.objetivo>=0:
  var b=c.jugadores[a.objetivo]
  if b.vivo and not b.flight and c.vera(a.p,b.p):
   dir=(b.p-a.p).normalized();largo=minf(a.p.distance_to(b.p),ALCANCE[a.tipo])
 var destino=a.p+dir*largo
 if not c.vera(a.p,destino) or c.bloqueado(destino,.07):
  for i in range(1,ceili(largo/.24)+1):
   var p=a.p+dir*minf(largo,.24*i)
   if c.bloqueado(p,.08) or c.suelo(p)>c.suelo(a.p)+2.5:return a.p+dir*maxf(0.,(i-1)*.24)
 return destino
static func guardar(c,a):
 var p=punto(c,a)
 var pasos=a.intensidad
 var tipo=a.tipo
 var destino=p if tipo>=3 else a.p+a.dir*6.
 c.fx(a,"magia",destino,2.25,pasos)
 # El toque breve conserva la respuesta inmediata. Las cargas tienen una ventana de evasión.
 var espera=roundi(54.*TIEMPO[tipo]) if pasos>=18 else 0
 var ataque={id=a.id,lugar=p,pasos=pasos,cuando=c.tick+espera,origen=a.p}
 if espera==0:impactar(c,ataque)
 else:c.impactos.append(ataque)
static func impactar(c,e):
 var a=c.jugadores[e.id];var k=a.tipo;var r=radio(e.pasos);var objetivo=e.lugar
 if c.fin>=0.:return
 var f=e.pasos/float(MAXIMO)
 c.registrar(a,"onda",-1,superficie(e.pasos))
 if c.ave.p.distance_to(objetivo)<=r and c.ave.y-c.suelo(objetivo)<r+3. and c.linea_tiro(a,c.ave.p,c.ave.y):
  c.ave.herir(c,a,BASE[k]*(1.+1.42*f))
 c.zonas.append({id=a.id,tipo=k,exentos={},helados={},origen=objetivo,inicio=c.tick,fin=c.tick+(164 if k==2 else 126),r=r,f=f})
 if k==2 and a.vivo:a.esc=minf(50.,a.esc+28.+12.*f)
 if e.pasos>=MAXIMO:
  for x in c.piedras+c.barreras:
   if x.vida>0 and x.p.distance_to(objetivo)<=r and c.vera(objetivo,x.p,true):
    x.vida=0.
    c.fx(a,"fractura",x.p,1.13,0,x.p)
    c.registrar(a,"derrumbe")
 for b in c.jugadores:
  if a.grupo==b.grupo or not b.vivo or b.flight or b.imm>0. or c.fin>=0.:continue
  var sep=b.p-objetivo;var distancia=sep.length()
  if distancia>r or not c.vera(objetivo,b.p):continue
  var contra=VENCE[b.tipo]==k and (b.canal>=24 or c.tick<b.guardia)
  var fuerza=BASE[k]*(1.+1.42*f)*(1.-.35*f*pow(distancia/r,2))
  if contra:
   c.zonas[-1].exentos[b.id]=true
   c.fx(b,"respuesta",b.p,.77,k,b.p)
   c.cartel(b,"¡Contraataque!   ·   −80 %",1.41)
   c.cartel(a,c.N[b.tipo]+" bloqueó tu poder",1.31)
   c.registrar(b,"contrarrestar",k)
   c.golpe(a,b,fuerza*.2,"poder")
   continue
  c.golpe(a,b,fuerza,"poder")
  if not b.vivo:continue
  if k==3:b.burn=1.59;b.dot=.51;b.quemado=a.id
  if k==2 and not b.caido:
   c.zonas[-1].helados[b.id]=true
   b.hielo=.3+1.3*f;b.canal=0;b.salvando=-1;b.auxilio=0.;c.registrar(a,"congelar",b.id,b.hielo)
  if k in [2,4]:b.lento=1.74+f*.79
  if k==6:b.imp=(e.origen-b.p).normalized()*(16.+4.*f)
  else:b.imp+=sep.normalized()*(6.4 if k<4 else 2.)*(1.+f)
static func avanzar(c):
 var siguen=[]
 for e in c.impactos:
  if e.cuando<=c.tick:impactar(c,e)
  else:siguen.append(e)
 c.impactos=siguen
static func concentrar(c,a):
 if a.cd>0. or a.acto!="" or a.flight or a.agotada or not a.vivo:return
 # El jugador conserva la carga máxima hasta que levanta el dedo.
 if a.canal==0:c.registrar(a,"preparar")
 a.canal=mini(MAXIMO,a.canal+1);a.postura=0;a.sprint=false
 if a.canal>=MAXIMO and a.id!=c.manual:
  soltar(c,a,MAXIMO)
  a.agotada=true
static func soltar(c,a,pasos):
 a.canal=0
 if a.cd>0. or a.acto!="" or a.flight or not a.vivo:return
 a.intensidad=clampi(pasos,0,MAXIMO)
 a.guardia=c.tick+72
 a.cd=2.*TRAMO
 a.ult=c.reloj
 c.cartel(a,"%s  ·  %d m²"%[c.PODER[a.tipo],roundi(superficie(a.intensidad))],1.47)
 c.lanzar(a,"especial",40./24.,10)
 if a.intensidad>=18:
  a.ult-=.75;a.t=.75;a.cast=true
  guardar(c,a)
 else:c.fx(a,"carga",a.p+a.dir,.75,a.intensidad)
