extends RefCounted
const Motor=preload("res://Combate.gd")
var v:=PackedVector3Array()
var c:=PackedColorArray()
const UP=Vector3.UP
func p(a:Vector2,y:float=0.):return Vector3(a.x,y,a.y)
func radial(t:float,y:float=0.):return Vector3(cos(t),y,sin(t))
func tri(a:Vector3,b:Vector3,d:Vector3,col:Color):
 v.push_back(a);v.push_back(b);v.push_back(d)
 c.push_back(col);c.push_back(col);c.push_back(col)
func quad(a,b,d,e,col):
 tri(a,b,d,col);tri(a,d,e,col)
func anillo(o:Vector3,r:float,w:float,col:Color,ang=0.,longitud=TAU,sube=0.,n=42):
 for j in n:
  var f=float(j)/n;var g=float(j+1)/n
  var a=radial(ang+f*longitud);var b=radial(ang+g*longitud)
  var t=o+UP*f*sube;var q=o+UP*g*sube
  quad(t+a*r,q+b*r,q+b*(r+w),t+a*(r+w),col)
func linea(a:Vector3,b:Vector3,w:float,col:Color):
 var dir=(b-a).normalized()
 var u=dir.cross(UP if absf(dir.y)<.88 else Vector3.RIGHT).normalized()*w
 var q=dir.cross(u)
 quad(a+u,a-u,b-u,b+u,col);quad(a+q,a-q,b-q,b+q,col)
func joya(o:Vector3,r:float,h:float,col:Color):
 for j in 5:
  var a=o+radial(TAU*j/5)*r;var b=o+radial(TAU*(j+1)/5)*r
  tri(o+h*UP,a,b,col);tri(o-h*.63*UP,b,a,col.darkened(.22))
func aura(o:Vector3,t:float,r:float,col:Color):
 for k in 3:
  var a=Vector3(k==0,k==1,k==2)
  var u=Vector3(k==1,k==2,k==0)
  for j in 20:
   var f=TAU*j/20+t;var g=f+TAU/20
   linea(o+r*(cos(f)*a+sin(f)*u),o+r*(cos(g)*a+sin(g)*u),.012,col)
func cadena(a:Vector3,b:Vector3,col:Color,t:float):
 var q=a
 for j in range(1,9):
  var s=j/8.
  var w=a.lerp(b,s)+Vector3(.22*cos(j*51+t),.245*sin(t+j*43),.165*cos(t-j*16))*sin(s*PI)
  linea(q,w,.046,Color(col,.49));linea(q,w,.014,Color(1,1,.91));q=w
func crear(m):
 v.clear();c.clear()
 var tiempo=m.reloj
 for h in m.luchadores:
  var pal=Color(m.COLORES[h.id]);var base=p(h.p,.044)
  anillo(base,.442,.024,Color(pal,.82),tiempo*2,TAU*.81,0.,26)
  if h.slow>0:
   for u in 7:joya(base+.416*radial(u*.899+tiempo),.063,.29,Color("98fffc",.77))
  if h.burn>0:
   for u in 13:
    var f=fposmod(tiempo*1.6+u*.168,1.)
    joya(base+.41*radial(u*2.2+f)+UP*(.26+f*1.11),.065*(1.-f),.144,Color(1,.18,.82,.96-f*.91))
  if h.block:
   aura(base+p(h.dir,.78)*.53+UP*.45,tiempo,.56,Color(pal,.8))
  if h.ev>0:
   for j in 8:
    var a=h.p-h.dash*.105*j
    linea(p(a,.25),p(a-h.dash*.315,1.23),.03,Color(pal,.45-.05*j))
 for r in m.pendientes:
  if r.espera>0:continue
  var a=m.luchadores[r.j];var col=Color(m.COLORES[a.id])
  var q=p(r.prev,.904);var d=p(r.d)
  if a.id==6:
   linea(p(a.p,.822),q,.039,Color("cc6f35"));cadena(p(a.p,.821),q,col,tiempo*59)
   joya(q,.154,.276,col)
  elif a.id==4:
   var u=d.cross(UP)
   linea(q,q-d*.93,.033,col);linea(q,q-d*.66,.016,Color.WHITE)
   for g in [-1,1]:tri(q+d*.182,q-d*.22+u*.12*g,q-d*.17,col)
  elif a.id==5:
   anillo(q,.224,.066,col,tiempo*23,5.65,0.,19)
   anillo(q,.149,.043,Color("fffbb9"),tiempo*23,5.65,.07,19)
   linea(q,q-d*.42,.048,Color(col,.56))
  else:
   joya(q,.211,.266,col)
   aura(q,tiempo*12,.215,Color.WHITE)
   linea(q,q-.495*d,.061,Color(col,.56))
 for x in m.rastros:
  var col=Color(m.COLORES[x.k]);var secund=Color(m.ACENTO[x.k])
  var f=x.t/x.d;var k=x.k;var alp=1.-smoothstep(.44,1.,f)
  var o=p(x.a,.058);var d=p(x.b-x.a).normalized()
  var ang=atan2(d.z,d.x);var t=tiempo;var serial=x.s
  match x.fx:
   "impacto","cierre","bloqueo","fallo","esquiva":
    var q=o+UP*.936;var rad=x.r
    var n=19 if x.fx=="impacto" or x.fx=="cierre" else 9
    if x.fx=="bloqueo":col=Color("88ffff")
    if x.fx=="cierre":col=Color("ffbd32")
    for l in n:
     var u=radial(2.4*l+serial,sin(48.*l)*1.14).normalized()*rad
     var tip=q+u*(.25+1.18*sqrt(f))-.74*UP*f*f
     linea(tip,tip-u*.34*(1.-f),.033*alp,Color(col.lerp(Color.WHITE,.3 if l%3 else .91),alp))
    if f<.48:joya(q,.235*(1.-f),.59*(1.-f),Color(1.,.965,.71,alp))
    if x.fx=="cierre":anillo(o,f*2.3,.12*alp,Color(col,alp))
   "corte","giro":
    var s=x.fx=="giro"
    var signo=1 if x.j==0 else -1
    var r=(1.06+f*.99) if s else (.98+.76*f)
    var tam=5.73 if s else 2.46
    for l in 24:
     var ta=l/24.;var tb=(l+1)/24.
     var a=ang+signo*((ta-.5)*tam+(f-.37)*(5. if s else 2.))
     var b=ang+signo*((tb-.5)*tam+(f-.37)*(5. if s else 2.))
     var pa=o+radial(a)*r+UP*(.58+.79*ta);var pb=o+radial(b)*r+UP*(.58+.79*tb)
     var wa=sin(PI*ta);var wb=sin(PI*tb)
     quad(pa,pb,pb-radial(b)*.36*wb,pa-radial(a)*.36*wa,Color(col,.68*alp))
     linea(pa,pb,.03*wa,Color(col.lerp(Color.WHITE,.79),alp))
    if k==1:
     for l in 8:joya(p(x.b,.065)+radial(l*.786)*(.27+f*.82),.113*alp,.56*alp,Color(secund,alp))
   "escudo":
    var h=m.luchadores[x.j]
    if h.bar>.001:
     var b=p(h.p,.873)
     aura(b,t*1.4,x.r,Color(col,.63))
     for l in 8:
      var u=radial(.785*l+t*.7);var w=radial(.785*(l+1)+t*.7)
      quad(b+u,b+w,b+w*.8+UP*.71,b+u*.8+UP*.71,Color(col,.136))
   "carga":
    for l in 18:
     var u=radial(2.4*l+f*2)*(.3+1.06*(1.-f))
     var q=o+u+UP*(.91*f+.32*sin(l*7.)+.264)
     linea(q,q+u*.155,.019,Color(col,.91))
    anillo(o,.94-f*.714,.033,Color(col,.8),5.*f)
   "poder":
    if k==0:
     for l in 5:
      var r=.88+f*2.06+.08*l
      anillo(o+UP*(.19+l*.216),r,.144*alp,Color(col,.73*alp),f*9+l*1.7,4.55,.48,39)
      anillo(o+UP*(.2+l*.216),r+.14,.031,Color(.83,1.,1.,alp),f*9+l*1.7,4.55,.48,39)
     for l in 43:
      joya(o+radial(l*2.4+f*7)*(.96+2.36*f)+UP*(.218+1.53*abs(sin(34*l+f*3))),.034,.094,Color(col,alp))
    if k==1:
     var center=o+d*.853
     anillo(center,.42+3.12*sqrt(f),.24*alp,Color(col,alp))
     for l in 15:
      var u=radial(l*2.4);var q=center+u*(.44+f*2.47)
      linea(center,q,.034,Color(secund,alp));joya(q,.195*alp,(.422+.99*abs(sin(l*32.)))*alp,Color(col if l%2 else secund,alp))
      joya(q+UP*sin(PI*f)*1.864,.093*alp,.147,Color("492330",alp))
    if k==2:
     anillo(o,.28+f*3.56,.15*alp,Color("bdffff",alp))
     for l in 19:
      var q=o+radial(l*2.399)*(.463+2.61*sqrt(f))
      joya(q,.169*alp,(.37+1.13*abs(sin(l*44.)))*alp,Color(col.lerp(Color.WHITE,.53),alp))
    if k==3:
     var q=p(x.b,.074)
     for l in 5:
      var rad=radial(l*1.257+t*1.2)
      cadena(q+UP*4.3+rad*.85,q+rad*.37,Color(col,alp),t*23)
      linea(q+rad*1.4,q+radial(l*1.257+t*1.2+2.513)*1.4,.027,Color(col,alp))
     anillo(q,1.42,.059,Color(secund,alp))
     anillo(q+UP*f*.68,1.65,.039,Color(col,.69*alp))
   "estela":
    for l in range(7):linea(o+UP*l*.212,p(x.b,.15+l*.193),.024,Color(col,.34*alp))
   "vinculo":
    var b=p(m.luchadores[1-x.j].p,.81)
    if k==6:
     var a=p(m.luchadores[x.j].p,.82)
     var eje=(b-a).normalized()
     var lado=UP.cross(eje)
     for n in 16:
      var w=a.lerp(b,n/16.);var z=a.lerp(b,(n+1)/16.)
      var normal=lado if n%2 else UP
      linea(w,w.lerp(z,.5)+normal*.084,.025,Color(col,alp))
      linea(w.lerp(z,.5)+normal*.084,z,.025,Color(col,alp))
      linea(w,w.lerp(z,.5)-normal*.084,.025,Color(secund,alp))
      linea(w.lerp(z,.5)-normal*.084,z,.025,Color(secund,alp))
     anillo(b,.59,.068,Color(col,alp),t*10.,TAU,.29)
     anillo(b-UP*.21,.59,.058,Color(secund,alp),-t*10.,TAU,.29)
    elif k==4:
     for n in 10:
      var w=radial(n*.628+f*.45)*(.54+f*.71)
      var z=b+w-UP*.78
      var tip=z+w*.24+UP*(.23+abs(sin(n*8.6))*.65)*alp
      tri(z+w.cross(UP)*.101,z-w.cross(UP)*.101,tip,Color(col,alp))
      linea(z,tip,.027,Color(secund,alp))
    else:
     for n in 3:
      var w=b+UP*((n-1)*.37+f*.21)
      anillo(w,.64+f*.59,.065*alp,Color(col if n!=1 else secund,alp),n*2.1+f*9.,4.7,.5)
      for e in 6:joya(w+radial(e*1.047+f*7)*(.51+f*.87),.054*alp,.108*alp,Color(secund,alp))
