extends "res://Cenit.gd"
# Sellos de rivales con menor coste. El círculo y el impacto siguen el reloj de Pulso.
func contorno(m,q,r,tin,br,k,t):
 var ant=borde(m,q,r,0.,.096)
 for i in range(1,29):
  var a=i*TAU/28.;var fin=borde(m,q,r,a,.096)
  var h=UP*(.13+sin(t*PI)*.55)
  superficie(ant,fin,fin+h,ant+h,Color(tin,k),Color(tin,k),Color(br,0.),Color(br,0.))
  raya(ant,fin,radial(a),.06,Color(BL,k))
  if i%4==0:
   var ancho=radial(a+1.57)*.15
   grad(fin+ancho,fin-ancho,fin+h*2.,br,tin,Color(BL,.3))
  ant=fin
func presagio(m,id,q,o,d,pasos,t):
 var f=clampf(pasos/240.,0.,1.);var r=Pulso.radio(pasos)
 var tin=Color(BORDE[id]);var br=Color(LUZ[id]);var ang=t*2.+id*1.3
 var punto=o+UP*(1.15+.15*sin(ang*3))
 anillo(punto,.38+.56*f,.065,Color(tin,.78),ang,5.1,.24,18)
 anillo(o+UP*.03,.61,.052,Color(br,.8),-ang,5.6,0.,16)
 contorno(m,q,r,tin,br,.89,.02)
 for i in 5:
  var f0=i*TAU/5.+ang
  var e=d.cross(UP)*cos(f0)+UP*sin(f0)
  joya(punto+e*(.39+.25*f)+d*.54,.059,.136,br)
 if id==3 and f>.24:
  var tope=q+UP*72.*(.19+.81*s(.185,1.,f))
  linea(q,tope,.107,Color(ORO,.53));anillo(tope,r,.27,tin,ang,5.35,0.,22)
func impacto_breve(m,id,o,b,u,pasos):
 var q=b if id>=3 else o
 var r=Pulso.radio(pasos);var f=clampf(pasos/240.,0.,1.);var golpe=GOLPE[id]
 var tin=Color(BORDE[id]);var br=Color(LUZ[id]);var k=1.-smoothstep(.70,.997,u)
 var t=clampf((u-golpe)/(1.-golpe),0.,1.)
 var avance=smoothstep(0.,golpe,u);var fuente=o+UP*1.3
 var tope=q+UP*(ALTURAS[id]*(.32+.68*f))
 if u<golpe:
  var dest=fuente.lerp(q,avance)+UP*(1.+r*.84)*sin(PI*avance)
  if id==3:dest=tope.lerp(q,avance*avance)
  linea(dest,fuente.lerp(dest,.8),.085,Color(tin,.7))
  joya(dest,.34,.53,br)
  anillo(dest,r*.39,.12,Color(tin,.91),u*9.,5.8,0.,18)
 contorno(m,q,r,tin,br,k,t)
 if t<=0.:return
 var mov=1.-pow(1.-t,4.);var fuerza=sin(PI*sqrt(t));var centro=q+UP*.128
 anillo(centro,.15+mov*r*.92,.29*(1.-t),Color(br,k),t,TAU,0.,26)
 linea(q,q.lerp(tope,fuerza),r*(.08+.065*f),Color(tin,k*.47))
 linea(q,q.lerp(tope,fuerza),r*.047,Color(br,k*.81))
 var n=[9,8,11,7,8,10,12][id]
 for i in n:
  var ang=TAU*i/n+id+.58*t;var e=radial(ang);var lat=e.cross(UP)
  var base=centro+e*r*(.23+.53*mov);var alto=(.65+.28*cos(i*3.14))*fuerza*r
  var punta=base+UP*alto+e*r*.22
  match id:
   0:punta+=lat*r*.29
   1:punta+=UP*.5*alto
   2:punta-=e*r*.39
   3:punta+=UP*alto
   4:punta=base+e*.33*r+UP*alto*.63
   5:punta+=lat*sin(ang)*r*.35
   6:punta-=e*r*.62
  var cost=lat*r*.145*k
  grad(base-cost,base+cost,punta,Color(tin,k),Color(tin,.44*k),Color(br,k))
  raya(base,punta,lat,.044,Color(BL,k))
  joya(punta+UP*.32,.092*k,.25*k,Color(br,k))
