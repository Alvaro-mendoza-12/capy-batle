extends "res://Aurora.gd"
# Una segunda acción por poder. Escala en metros, reloj relativo al impacto.
func esfera_e(q,r,t,k,c0,c1,n):
 for i in n:
  var a=radial(t+i*TAU/n);var b=radial(t+(i+1)*TAU/n)
  var x=q-UP*r;var y=x
  var tono=Color(c1,k)
  for j in range(1,9):
   var ang=PI*(j/8.-.5)
   var u=q+(a*cos(ang)+UP*sin(ang))*r
   var w=q+(b*cos(ang)+UP*sin(ang))*r
   var co=Color(c0.lerp(c1,clampf(absf(sin(ang))*.57+.14*cos(i*7.+j*9.+t*4.),0.,1.)),k)
   superficie(x,y,w,u,tono,tono,co,co)
   x=u;y=w;tono=co
func ola_e(q,r,t,k,n):
 for j in 3:
  var fin=q;var ant=q;var prev_e=q
  var giro=t*1.88+j*TAU/3.
  var azul=Color("064dce",.64*k)
  var agua=Color(AGUA,k*.72);var luz=Color(ESPUMA,k)
  for i in range(n+1):
   var u=i/float(n);var a=giro-u*1.94
   var d=radial(a);var lat=d.cross(UP)
   var m=pow(sin(u*PI),.67)
   var base=q+d*r*(.88-.55*u)+UP*.31
   var alto=base+r*((UP*(.57+.12*sin(a*5.-t*3.))-d*.17)*m+lat*.16*u)
   var punta=alto+(d*.23-UP*.12)*r*m
   if i:
    superficie(ant,base,alto,fin,azul,agua,luz,agua)
    superficie(fin,alto,punta,prev_e,luz,Color(BL,k),Color(AGUA,.18*k),Color(AGUA,.08*k))
    raya(fin,alto,UP,.008*r,Color(BL,k))
    for l in [0.27,.61,.8]:
     raya(ant.lerp(fin,l),base.lerp(alto,l),UP,.005*r,Color(ESPUMA,.72*k))
    if i%2==0:
     var f=fposmod(i*.371+t*1.41,1.)
     var o=alto+r*(UP*.23*sin(f*PI)+d*.24*f)
     joya(o,.012*r*m,.024*r*m,Color(BL,k))
   fin=alto;ant=base;prev_e=punta
func obsidiana_e(m,q,r,t,k,n):
 var b=q+UP*(.56+.11*cos(t*4.))*r
 var sol_r=r*(.196+.04*sin(t*6.))
 esfera_e(b,sol_r,t,k,Color("210e2b"),LAVA,16)
 for j in 3:
  var dir=radial(t*.62+j*PI/3.)
  var lado=(dir.cross(UP)+UP*(j-1.)*1.74).normalized()
  rueda(b,dir,lado,sol_r*1.26,.012*r,Color(ASC,k))
  rueda(b,dir,lado,sol_r*1.29,.004*r,Color(BL,k))
 for i in n:
  var ang=i*TAU/n
  var x=radial(ang)
  var base=borde(m,q,r*.79,ang,-.36)
  var subida=smoothstep(.0,.46,t-.07*(i%3))
  var alto=r*(.21+.46*numero(73+i))*subida
  var v0=base+(UP+x*.32)*alto
  var cristal=r*.087*subida
  gema(base.lerp(v0,.26),v0-base,cristal,Color("511530",k),Color("180e28",k))
  var borde0=base.lerp(v0,.26)-x*cristal
  lumbre(borde0,v0+(v0-base)*.26,cristal*.072,Color(ORO,k))
  if i%2==0:relampago(v0,b,LAVA,ORO,i+t*3.8,k,.004*r)
func nevada_e(m,q,r,t,k,n):
 var giro=t*.35
 var base=q+UP*r*(.48+.18*smoothstep(.5,2.5,t))
 var dim=r*(.21+.65*smoothstep(.14,1.49,t))*(1.-.64*smoothstep(3.,4.8,t))
 var violeta=Color("4297ff",.95*k);var claro=Color("dcffff",k)
 var eje=Vector3.RIGHT
 var lado=Vector3.BACK
 for j in 6:
  var a=giro+j*TAU/6.
  var d=radial(a);var lat=d.cross(UP)
  var fin=base+d*dim
  raya(base,fin,lat,.019*dim,violeta);raya(base,fin,lat,.007*dim,claro)
  joya(fin,.031*dim,.067*dim,claro)
  for sig in [-1.,1.]:
   for l in 3:
    var raiz=base+d*dim*(.31+.195*l)
    var punta=raiz+(d+lat*sig)*dim*(.225-.038*l)
    raya(raiz,punta,lat,.019*dim,Color(FR,k));raya(raiz,punta,lat,.007*dim,claro)
    if l==0:raya(punta,fin,lat,.006*dim,claro)
  var tierra=borde(m,q,r*.9,a-giro,-.3)
  var esc=smoothstep(.5,1.37,t-.16*(j%2))*(1.-smoothstep(3.6,5.5,t))
  if esc>.001:
   var dir=radial(a-giro)
   var pico=tierra+(UP*.68+dir*.2)*r*esc
   punta_hielo(tierra,pico,r*.099*esc,k)
   for sig in [-1,1]:punta_hielo(tierra,tierra.lerp(pico,.69)+dir.cross(UP)*r*.225*sig*esc,r*.057*esc,k)
 rueda(base,eje,lado,dim*.35,.006*dim,claro,giro,TAU,n*3)
 orla(base,eje,lado,dim*1.055,-giro,k,24,HIELO,false)
func cataclismo_e(q,r,t,k,n):
 var golpe=smoothstep(.69,1.06,t)
 var centro=q+UP*r*(.93-.59*smoothstep(.0,.73,t)+.37*golpe)
 var dim=r*(.31-.24*smoothstep(.15,.68,t)+.49*golpe)*(1.-smoothstep(1.43,3.27,t))
 if dim>.01:
  esfera_e(centro,dim,t*2.,k,BL,ORO,n)
  for i in n:
   var d=radial(i*TAU/n+t*.86)
   var lat=d.cross(UP)
   var alto=1.41+.69*numero(i+42)
   pluma(centro+d*dim*.55,centro+(d*1.25+UP*alto)*dim,(d*.37+lat*.41)*dim,lat*dim*.27,ORO,ASC,RUBI,k*.84,6)
 var eje=q+UP*r*(1.08+.39*golpe)
 sol(eje,Vector3.RIGHT,Vector3.BACK,r*.91,-t*.65,k,n>12)
 var ola=clampf((t-.75)/1.78,0.,1.)
 if ola>0. and ola<1.:
  for i in n:
   var d=radial(i*TAU/n+t*.15);var x=d.cross(UP)
   var punta=q+r*(d*(.31+.91*ola)+UP*((.61+numero(i+9))*sin(ola*PI)+.47*(1.-ola)))
   var cola=punta-r*(d*.19+UP*.53*cos(ola*PI))
   var op=sin(PI*ola)*k
   cinta(punta,cola,x*r*.063,x*r*.002,Color(ASC,op),Color(ORO,op))
   fulgor(punta,x,UP,r*.089,ORO,op)
func primavera_e(q,r,t,k,n):
 var abre=smoothstep(.18,1.84,t)
 for j in 3:
  var total=8+j*2
  for i in total:
   var a=i*TAU/total+.71*j+t*(.18-.104*j)
   var d=radial(a);var x=d.cross(UP)
   var f=clampf(abre*1.32-.19*(2-j),0.,1.)
   var punta=q+r*(d*(.26+f*(.34+.21*j))+UP*(.92-f*(.24+.27*j)+.034*sin(i+t*4.)))
   pluma(q+d*.04*r,punta,(d*.32-UP*.17)*r,x*r*.179,SELVA if j==2 else Color("be176f"),CAL if j==2 else PETALO,BL,k*(.94 if j<2 else .79),8)
 for i in n:
  var f=fposmod(numero(i)*7.+t*.27,1.)
  var d=radial(i*2.4+t*1.15);var x=d.cross(UP)
  var pt=q+(d*(.4+.56*f)+UP*(.34+f*.87))*r
  var an=.081*r*sin(PI*f)
  for sig in [-1.,1.]:
   var ala=(x*sig*(.83+.35*sin(t*17.+i))+UP*.72)*an
   grad(pt,pt+ala,pt+ala*.7-UP*an,Color(ORO,k),Color(BL,k),Color(PETALO,k))
  estrella(pt,.63*an,Color(BL,k))
func alas_e(q,r,t,k,n):
 var eje=radial(-.14+.26*sin(t*1.39));var lado=eje.cross(UP)
 var centro=q+UP*r*(.37+.27*smoothstep(.0,1.52,t)+.058*sin(t*5.))
 var fase=sin(t*4.2)
 for s0 in [-1.,1.]:
  var x=eje*s0
  var muneca=centro+(x*.47+UP*(.25+.21*fase))*r
  for j in 2:
   for i in n:
    var u=i/float(n-1)
    var raiz=centro.lerp(muneca,pow(u,.77))
    var tip=centro+r*(x*(.18+u*1.031)+UP*(-.48+.91*u+.15*j+(.07+.35*u)*sin(t*4.2-u*.92))+lado*(.22-.31*u-.075*j))
    pluma(raiz,tip,r*(UP*.21+x*.09),r*(x*.066+UP*.044),RUBI if not j else ASC,ASC if not j else ORO,ORO if not j else BL,k,7)
  lumbre(centro,muneca,r*.018,Color(ORO,k))
 for i in range(-3,4):
  pluma(centro,centro+r*(UP*(-.59+.021*i*i)+eje*(i*.11+.073*sin(t*4.+i*.6))),lado*r*.22,eje*r*.06,RUBI,ASC,ORO,k,7)
 gema(centro,UP*.26*r,.089*r,Color(ASC,k),Color(BL,k))
 rueda(centro+UP*.12*r,eje,UP,.28*r,.006*r,Color(ORO,k))
func abismo_e(q,r,t,k,n):
 var o=q+UP*r*(.45+.13*cos(t*2.4))
 var eje=radial(t*.47);var lat=(eje.cross(UP)+UP*.44).normalized()
 var dim=r*(.29+.062*sin(t*3.1))
 esfera_e(o,dim,t,k,Color("0a0323"),NOCHE,n)
 for j in 4:
  var a=t*2.49+j*PI*.5
  var ant=o+versor(eje,lat,a)*dim
  for i in range(1,2*n+1):
   var f=i/(2.*n);var ang=a-4.1*f
   var d=versor(eje,lat,ang)
   var pt=o+d*(dim+r*.85*f)+UP*r*.26*sin(f*TAU+j)*f
   var w=r*(.011+.09*sin(PI*f))
   cinta(ant,pt,d*w,d*w,Color(MAL,k*.93),Color(FR if j%2==0 else FU,k))
   raya(ant,pt,UP,.009*r,Color(MAL,k))
   if i%4==0:joya(pt,w*.26,w*.49,Color(BL,k))
   ant=pt
 rueda(o,eje,lat,dim*1.17,.019*r,Color(FU,k))
 rueda(o,eje,lat,dim*1.19,.006*r,Color(BL,k))
 rueda(o,lat,UP,dim*1.34,.008*r,Color(FR,k))
 orla(o,eje,lat,dim*1.57,-t,k,24,MAL,true)
func residuo(m,piloto):
 super.residuo(m,piloto)
 var yo=m.jugadores[piloto].p
 for z in m.zonas:
  var t=(m.tick-z.inicio+subpaso)/24.
  if t<.12 or z.f<.15 or yo.distance_squared_to(z.origen)>9025.:continue
  if z.id!=piloto and (not nivel or v.size()>78000 or (not prioridad.is_empty() and not prioridad.has(z.id))):continue
  var n=20 if nivel>0 else 10
  var q=p(z.origen,m.suelo(z.origen)+.09)
  var k=smoothstep(.12,.76,t)*(1.-smoothstep(3.12,4.52,t))*minf(1.,z.f*2.)
  if k<=.001:continue
  var r=z.r*(.56+.44*smoothstep(.12,.88,t))*(1.-.36*smoothstep(3.18,4.54,t))
  match z.tipo:
   0:ola_e(q,r,t,k,n+6)
   1:obsidiana_e(m,q,r,t,k,n)
   2:nevada_e(m,q,r,t,k,n)
   3:cataclismo_e(q,r,t,k,n)
   4:primavera_e(q,r,t,k,n)
   5:alas_e(q,r,t,k,n/2+3)
   6:abismo_e(q,r,t,k,n)
func victoria(q,n,t):
 super.victoria(q,n,t)
 for j in 4:
  var u=fposmod(t*.66-j*.26,1.)
  if t*.66<j*.26:continue
  var o=q+Vector3((-1. if j%2 else 1.)*(1.45+.32*n-.49*(j/2)),2.33+.32*(j/2),-1.82)
  var col=[ORO,FR,PETALO,ORO][j]
  for i in 15:
   var dir=Vector3(cos(i*TAU/15.),sin(i*TAU/15.),.24*sin(i*9.))
   var pt=o+dir*sqrt(u)*1.13-UP*u*u*.84
   var op=1.-smoothstep(.38,.94,u)
   lumbre(pt,pt-(dir-UP*u)*.18*op,.018,Color(col,op))
   estrella(pt,.083*op,Color(BL,op))
func partida(q,t,tipo):
 super.partida(q,t,tipo)
 var f=clampf((t-.75)/1.58,0.,1.)
 for j in 3:
  var dir=radial(j*TAU/3.+f*PI*1.26)
  var centro=q+UP*(.43+1.94*f)+dir*(.08+.41*sin(PI*f))
  for sig in [-1.,1.]:
   var x=dir.cross(UP)*sig
   var punta=centro+x*(.36+.17*sin(f*18.+j))+UP*.32
   pluma(centro,punta,UP*.12,x*.13-UP*.09,Color(TONO[tipo]),Color(BORDE[tipo]),BL,sin(f*PI),5)
