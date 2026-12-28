extends RefCounted
# El mismo dibujo vectorial se utiliza en el botón, el selector y el medidor.
const TINTA=["51f2ff","ffad4c","9bdcff","ff95e9","b2fb79","ff895d","53bfff"]
const FONDO=["083a57","55271e","223e71","4a1c52","12432f","582137","102955"]
const BL="fff8de"
static func linea(u,x,y,f,p,color,g=3.):
 u.trazo(x,y,f,p,color,g)
static func dibujo(u,i,x,y,r):
 var f=r/36.;var t=TINTA[i]
 match i:
  0: # Cresta de ola
   linea(u,x,y,f,[-23,10,-15,5,-10,-8,-3,-16,6,-18,16,-15,21,-6,13,-9,6,-6,4,0,9,6,17,8,22,6],t,3.6)
   linea(u,x,y,f,[-21,13,-12,15,-3,11,8,15,20,13],BL,3.1)
   linea(u,x,y,f,[-8,4,-5,-3,-1,-6],BL,3.2)
   u.cir(x-15*f,y-13*f,2.4*f,BL)
  1: # Sol eclipsado
   u.cir(x,y,11*f,t,3.35*f);u.cir(x,y,4*f,BL)
   for j in 8:
    var v=Vector2.from_angle(PI*j/4.)*f
    var q=v*(23. if j%2==0 else 19.)
    u.li(x+v.x*15.,y+v.y*15.,x+q.x,y+q.y,BL if j%2 else t,3.6*f)
  2: # Cristal de seis brazos
   for j in 6:
    var v=Vector2.from_angle(PI*(j/3.+.5))*f
    u.li(x,y,x+v.x*22.,y+v.y*22.,t,3.35*f)
    for lado in [-1.,1.]:
     var q=v*17.+v.orthogonal()*5.5*lado
     u.li(x+v.x*11.,y+v.y*11.,x+q.x,y+q.y,BL,2.65*f)
   u.cir(x,y,4.1*f,BL)
  3: # Corona y piedra solar
   linea(u,x,y,f,[-21,-11,-15,9,15,9,21,-11,8,-4,0,-18,-8,-4,-21,-11],t,3.6)
   linea(u,x,y,f,[-14,15,14,15],BL,3.1)
   linea(u,x,y,f,[0,-5,4,0,0,5,-4,0,0,-5],BL,2.2)
   for a in [-1,1]:u.cir(x+a*21*f,y-15*f,2.5*f,BL)
   u.cir(x,y-22*f,2.25*f,BL)
  4: # Loto
   linea(u,x,y,f,[0,12,-8,0,-6,-12,0,-21,6,-12,8,0,0,12],BL)
   for a in [-1,1]:
    linea(u,x,y,f,[0,13,a*14,8,a*20,-9,a*9,-5],t,3.7)
    linea(u,x,y,f,[a*7,16,a*17,15,a*22,9],t)
  5: # Fénix
   linea(u,x,y,f,[-3,-6,1,-14,8,-9,2,-8,0,1],BL,3.3)
   for a in [-1,1]:
    linea(u,x,y,f,[0,20,a*6,6,a*16,1,a*22,-17,a*10,-9,a*6,-1,0,4],t,3.4)
    linea(u,x,y,f,[a*7,11,a*16,8,a*22,2],BL,2.6)
  6: # Tridente
   linea(u,x,y,f,[0,23,0,-20],BL,3.5)
   linea(u,x,y,f,[-6,-12,0,-21,6,-12],t,3.)
   for a in [-1,1]:
    linea(u,x,y,f,[0,9,a*12,5,a*17,-12,a*10,-7],t,3.6)
   linea(u,x,y,f,[-6,15,6,15],BL)
static func emblema(u,i,x,y,r):
 u.cir(x,y,r+1,"02101ae8");u.cir(x,y,r-2,FONDO[i])
 u.cir(x,y,r-2,TINTA[i],2.6);u.cir(x,y,r*.805,"fff1c63d",1.25)
 dibujo(u,i,x,y,r)
static func cargar(u,h,i):
 var p=u.puesto(2);var r=u.radio_de(2)
 var pasos=clampi(h.canal,0,240)
 var energia=pasos/24.;var t=TINTA[i]
 var lleno=pasos==240
 var reloj=u.datos.seg;var pulso=sin(reloj*6.2)
 var brillo=Color(t,.2+.06*pulso).to_html()
 u.cir(p.x,p.y,r+9.+2.*pulso,brillo,5.)
 emblema(u,i,p.x,p.y,r)
 for j in 50:
  var a=(j-12.5)*TAU/50.
  var v=Vector2.from_angle(a);var b=p+v*(r+3.)
  var q=p+v*(r+(10. if j%5==0 else 7.5))
  u.li(b.x,b.y,q.x,q.y,BL if j<energia*5. else "445970",3.1 if j%5==0 else 2.2)
 var z=p+Vector2.from_angle(energia*TAU*.1-PI*.5)*(r+7.)
 u.cir(z.x,z.y,6.,brillo);u.cir(z.x,z.y,3.2,BL)
 # El medidor se aparta del pulgar cuando se utiliza un perfil personalizado.
 var y=557.
 if absf(p.x-640.)<237.+r and p.y>y-r-21.:y=38.
 u.placa(418,y,444,118,"071428ec",19.)
 u.placa(430,y+12,63,62,FONDO[i],16.);dibujo(u,i,461,y+43,35.)
 u.txt(508,y+34,u.partidas.PODER[i],22,BL,0.)
 u.txt(508,y+60,"%d m²"%roundi(h.area),18,t,0.)
 u.txt(831,y+43,str(floori(energia)),35,t,1.)
 u.txt(814,y+62,"/ 10",15,"caddf5")
 for k in 10:
  var x=435.+k*41.5;var f=clampf(energia-k,0.,1.)
  u.placa(x,y+78,36,8,"334665",3.)
  if f>.001:u.placa(x,y+78,36*f,8,t if f<1. else BL,minf(f*18,3.))
 var ayuda="Suelta para lanzar" if pasos<24 else "Guardia contra "+h.contrarresta+"    ·    Suelta para lanzar"
 if lleno:ayuda="Carga máxima    ·    Suelta para lanzar"
 if h.mensaje.begins_with("¡Contra"):ayuda=h.mensaje
 u.txt(640,y+108,ayuda,16,BL if lleno else t)
 if h.fuera:u.txt(640,519,"FUERA DE ZONA",20,"ff8965")
