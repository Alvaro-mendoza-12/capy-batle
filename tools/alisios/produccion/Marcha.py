# Suelo Z=0. Los ángulos de tibia y tobillo se resuelven respecto al mismo apoyo.
def pisar(r,g,dst,tip=0,flex=0,bank=0):
 sf=side(g);e=V((0,0,-1));a=.389;b=.407
 l=dst.length;d=dst.normalized()
 assert l<.7965 and l>.08,(l,tuple(dst))
 j=(a*a-b*b+l*l)/(2*l)
 guia=V((.135*g,-1,0))
 knee=d*j+(guia-d*d.dot(guia)).normalized()*sqrt(max(0.,a*a-j*j))
 U=e.rotation_difference(knee).to_matrix()
 S=e.rotation_difference(dst-knee).to_matrix()
 turn(r,'Pierna'+sf,R=U);turn(r,'Rodilla'+sf,R=U.transposed()@S)
 turn(r,'Tobillo'+sf,flex*.11)
 turn(r,'Bota'+sf,R=S.transposed()@rot(tip,bank,4*g))
 turn(r,'Punta'+sf,flex)
def curva(t,apoyo):
 # Velocidad constante en apoyo y derivada continua al cambiar de fase.
 if t<=apoyo:return 1-2*t/apoyo,0.,0.
 u=(t-apoyo)/(1-apoyo)
 a=-2*(1-apoyo)/apoyo
 return -1+2*smooth(u)+a*u*(1-u)*(1-2*u),sin(pi*u)**2,u
antesMarcha=pose
def pose(r,i,u,mode):
 antesMarcha(r,i,u,mode)
 if mode in (1,2,16,25):
  run=mode in (2,25);lat=mode==16
  A=tau*u
  f=.36 if run else (.515 if lat else .485)
  amplitude=.314 if run else (.129 if lat else .229)
  # La pelvis baja al contacto y sube al recuperar la pierna.
  sway=(.034 if not run else .022)*sin(A+.17)
  lift=sin(A-.32)**2
  drop=(-.133+.045*lift) if run else (-.083+.034*lift)
  if lat:drop=-.089+.036*lift
  turn(r,'Cadera',v=(sway,0,drop))
  for g in [-1,1]:
   t=(u+(.5 if g<0 else 0.))%1
   x,h,q=curva(t,f)
   front=amplitude*x if not lat else .047*g+.022*x
   side0=(.072 if not lat else .137)*g+(.129*x if lat else 0.)
   tip=(23. if run else 12.)*sin(2*pi*q)*h**.45 if h else 0.
   z=(.294 if run else (.10 if lat else .132))*h
   dst=V((side0-sway,-front,-.796-drop+z))
   pisar(r,g,dst,tip,-.63*tip,1.3*g*h)
  if not lat:
   for g in [-1,1]:
    if mode!=25:
     turn(r,'Brazo'+side(g),(-13 if run else -6)+(39 if run else 26)*g*cos(A+.08),-g*(18 if run else 12),4*g)
     turn(r,'Antebrazo'+side(g),(-47 if run else -25)-g*8*sin(A))
   turn(r,'Lumbar',(8 if run else 3)+1.6*sin(2*A),-sway*49,5.1*cos(A))
   turn(r,'Pecho',(6 if run else 3)+1.9*sin(2*A-.27),sway*35,4.9*cos(A-.16))
   turn(r,'Cabeza',(-10 if run else -5)-2.5*sin(2*A-.1),sway*14,-9*cos(A-.06))
 if mode==7:
  f=max(0.,min(1.,(26*u-3)/20.));s=sin(pi*f)
  tuck=.106*(ramp(u,0,.086,.11,.21)+ramp(u,.812,.89,.913,1.))
  drop=-.09-tuck
  turn(r,'Cadera',v=(0,.02*tuck,drop))
  for g in [-1,1]:
   dst=V((g*(.083+.018*s),-.055*g-s*g*.233,-.796-drop+s*(.219+.065*g)))
   pisar(r,g,dst,s*(13-9*g),-4*s)
 if mode==10:
  # Contrapeso de las piernas y los dos faldones, distinto por familia de habilidad.
  prep=ramp(u,0,.156,.211,.386);imp=ramp(u,.228,.39,.476,.83);rec=ramp(u,.56,.75,.779,1.)
  hand0=[1,-1,1,-1,1,1,-1][i]
  drop=-.091-.089*prep-.053*rec+.045*imp
  turn(r,'Cadera',v=(.047*hand0*(imp-prep),.034*prep,drop))
  for g in [-1,1]:
   kick=imp*(.135 if i in (0,3,5) else .032)*(1 if g==hand0 else .23)
   front=.111*g+(.064*g*prep)+kick
   dst=V((g*.124-.047*hand0*(imp-prep),-front,-.796-drop+kick))
   pisar(r,g,dst,54*kick,-19*kick)
   turn(r,'Faldon'+side(g),-12-32*imp+11*prep,17*g*imp,-13*g*rec)
   turn(r,'Ribete'+side(g),-27*imp+17*rec,19*g*rec,g*21*imp)
