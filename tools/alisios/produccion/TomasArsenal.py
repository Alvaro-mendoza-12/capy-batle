# Las acciones afectan a los dos brazos, dedos, eje central y subconjuntos móviles.
modes.extend(['GuardiaLibre','Directo','Cruzado','Cambio'])
periods.extend([32,11,14,9])
for fila in datos:
 modes.extend(['Tiro'+fila[0],'Carga'+fila[0]])
 periods.extend([fila[10],fila[8]])
anteriorArsenal=pose
def pose(r,i,u,mode):
 armaActual=(mode-31)//2 if mode>=31 else i
 real=(17+(mode-31)%2) if mode>=31 else mode
 modoBase={27:5,28:5,29:5,30:24}.get(real,real)
 anteriorArsenal(r,i,u,modoBase)
 def mv(k,x=0,y=0,z=0,off=(0,0,0)):turn(r,k,x,y,z,off)
 def esconder(k):r.pose.bones[k].scale=(.0003,)*3
 if mode in [27,28,29]:
  esconder('Equipo.I');esconder('Equipo.D');esconder('Culata')
  mov=mode!=27;signo=1 if mode==28 else -1
  golpe=ramp(u,.14,.42,.51,.94) if mov else 0.
  prep=ramp(u,.005,.14,.17,.387) if mov else 0.
  mv('Pecho',4+9*golpe,3*golpe,signo*(12*prep-19*golpe))
  mv('Lumbar',3+4*golpe,0,signo*(7*prep-12*golpe))
  mv('Cabeza',-8-8*golpe,0,signo*(26*golpe-14*prep))
  for g in [1,-1]:
   sf=side(g);ext=golpe if g==signo else 0
   A=shoulder(g);E=elbow(g);W=wrist(g)
   dst=V((g*(.253-.18*ext),-.394+.068*prep-.394*ext,1.65+.036*g+.034*sin(tau*u)+.071*ext))
   a=(E-A).length;b=(W-E).length;d=(dst-A).normalized();s0=min((dst-A).length,a+b-.001)
   l=(a*a-b*b+s0*s0)/(2*s0);pole=V((g*.64,.3,-1))
   elbow0=A+d*l+(pole-d*pole.dot(d)).normalized()*sqrt(max(0,a*a-l*l))
   R=(E-A).rotation_difference(elbow0-A).to_matrix()
   S=(W-E).rotation_difference(A+s0*d-elbow0).to_matrix()
   mv('Clavicula'+sf);turn(r,'Brazo'+sf,R=R);turn(r,'Antebrazo'+sf,R=R.transposed()@S)
   turn(r,'Mano'+sf,R=S.transposed()@rot(-47+9*ext,0,g*8))
   for h in range(4):
    for k in range(3):mv('Falange%d_%d'%(h,k)+sf,-37-5*k-8*ext)
   mv('Pulgar'+sf,-46,g*31)
 if mode==30:
  f=sin(pi*u)**2
  mv('Pecho',5+9*f,8*f,-6+18*f)
  mv('Cabeza',-3+8*f,2*f,6-8*f)
  for g in [-1,1]:
   b=r.pose.bones['Brazo'+side(g)];b.rotation_quaternion=b.rotation_quaternion@rot(45*f,g*7*f,g*14*f).to_quaternion()
  mv('Culata',-5+33*f,0,6-17*f)
 if mode<31:return
 z=armaActual;cl=datos[z][11];pat=datos[z][9]
 disparo=mode%2==1
 pulso=pat*ramp(u,.012,.213,.262,.831) if disparo else 0.
 if disparo and z==12:pulso=.73*sum(ramp(u,t,t+.11,t+.143,t+.292) for t in [.05,.34,.62])
 meter=ramp(u,.04,.274,.66,.967) if not disparo else 0.
 tirar=ramp(u,.166,.384,.548,.798) if not disparo else 0.
 cierre=ramp(u,.735,.838,.876,.959) if not disparo else 0.
 giro=[10,-11,13,24,9,17,22,3,-36,-16,40,12,-8,24,30][z]
 mv('Pecho',1.-5*pulso+4*meter,-pulso*(z%3),-6+8*meter)
 mv('Cabeza',-6+3*pulso+11*meter,0,5)
 mv('Culata',-5-8*pulso+(14+z*.65)*meter,giro*meter,6+sin(z*2.)*3*pulso)
 if cl in ('tambor','rueda'):
  mv('Cargador',0,57*pulso-87*tirar,21*tirar,(-.155*tirar,0,-.082*tirar))
 elif cl in ('celda','tanque'):
  mv('Cargador',giro*tirar,0,22*tirar,(-.152*tirar,.139*tirar,.185*tirar))
 elif cl=='arco':
  mv('Cargador',0,0,0,(0,.22*tirar,.178*tirar))
 else:
  mv('Cargador',(13+z)*meter,0,5*tirar,(-.067*tirar,-.109*tirar,-(.266+.008*z)*tirar))
 if cl=='rotor':mv('Cerrojo',0,-120*4*u if disparo else 0)
 elif cl=='arco':mv('Cerrojo',off=(0,-.235*pulso+.29*tirar,0))
 else:mv('Cerrojo',0,22*meter if cl=='cerrojo' else 0,0,(0,.126*pulso+.114*cierre,-.044*cierre if cl=='bomba' else 0))
 # La muñeca de soporte acompaña la extracción de celdas y tambores.
 for g in (-1,1):
  sf=side(g);b=r.pose.bones['Brazo'+sf];x=((giro*.38 if g<0 else 0.)*tirar)
  b.rotation_quaternion=b.rotation_quaternion@rot(-3*pulso+x,g*.9*pulso,-g*meter*3).to_quaternion()
