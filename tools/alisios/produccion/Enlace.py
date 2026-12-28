# Los dos brazos resuelven un mismo marco rígido, en el espacio local del pecho.
# Para cada modelo se indica punto de apoyo, avance de la mano dominante, descenso y masa visual.
perfiles=[
 (.304,.056,.456,.000,1),(.332,.055,.433,.052,1.21),(.365,.064,.428,.049,1.09),
 (.248,.059,.478,.001,.93),(.391,.063,.406,.046,1.33),(.258,.061,.465,.004,.82),
 (.337,.031,.416,.093,1.49),(.057,-.045,.627,-.018,.55),(.096,.023,.607,-.017,.79),
 (.347,.089,.441,.068,1.20),(.289,.039,.457,.027,.87),(.371,.011,.408,.105,1.7),
 (.323,.066,.449,.030,1.04),(.354,.041,.425,.104,1.59),(.342,.069,.446,.073,1.42)]
def cintura_g(g):
 # El hombro acompaña el agarre. Desplazar el origen evita plegar la muñeca hacia la casaca.
 piv=V((g*.08,0,1.695));C=rot(0,-1*g,-24*g)
 return piv+C@(shoulder(g)-piv),C
def brazo2(r,g,goal,A,pole):
 sf=side(g);s0,C=cintura_g(g);e=elbow(g);w=wrist(g)
 a=(e-shoulder(g)).length;b=(w-e).length;vec=goal-A@(hand(g)-w)-s0
 d=vec.normalized();l=max(abs(a-b)+.001,min(vec.length,a+b-.002))
 j=(a*a-b*b+l*l)/(2*l)
 c=d*j+(pole-d*pole.dot(d)).normalized()*sqrt(max(0,a*a-j*j))
 U=(e-shoulder(g)).rotation_difference(c).to_matrix()
 L=(w-e).rotation_difference(l*d-c).to_matrix()
 turn(r,'Clavicula'+sf,R=C);turn(r,'Brazo'+sf,R=C.transposed()@U)
 turn(r,'Antebrazo'+sf,R=U.transposed()@L)
 turn(r,'Mano'+sf,R=L.transposed()@A)
 return l*d-vec
def marco(z,i,u,isfire,load,run,ads):
 d,h,reach,down,m=perfiles[z]
 # La anchura de guardia, fuerza de recuperación y altura cambian según el personaje.
 dx,dy,dz,elastic,abierto=[(.01,0,.01,1.,.12),(.025,-.013,-.022,.78,.25),(-.015,.006,-.021,.91,.18),(-.022,.014,.018,1.08,.05),(-.016,-.014,.022,.85,.28),(.0,.01,.008,1.15,.1),(.024,-.015,-.013,.82,.26)][i]
 p=0.;settle=0.;index=0.
 if isfire:
  for t in ([.143,.43,.715] if z==12 else [.21]):
   v=(u-t)*(3.15 if z==12 else 1.)
   p+=ramp(v,-.039,.088,.116,.47);settle+=ramp(v,.288,.468,.513,.763)
   index+=ramp(v,-.17,-.025,.08,.352)
 force=datos[z][9]*elastic
 k=force*(p-.205*settle)
 pull=ramp(u,.158,.386,.505,.775) if load else 0
 pivot=ramp(u,.04,.251,.635,.975) if load else 0
 tap=ramp(u,.73,.819,.85,.944) if load else 0
 phase=tau*u;osc=sin(phase);swing=osc*run
 pitch=2.9+14*run+4.7*swing+5*pivot-7.3*k/m-2*tap
 roll=[-19,-11,-14,-28,-17,-13,-31,-19,-33,-21,-32,-14,-12,-21,-28][z]*pivot
 G=rot(pitch+.65*ads*osc,.68*roll+2*swing,6-12*run-4*swing-16*pivot+1.75*k)
 main=V((.145+dx+.026*pivot+.025*swing+.016*k,-reach+dy-.127+.035*k+.021*run-.074*pivot,1.482+dz-down-.126*run+.036*sin(phase*2)*run+.012*osc*ads-.062*pivot+.026*k))
 R=G@rot(-10.,-8,3)
 compact=z in (7,8)
 L=G@rot(-35+23*pivot,30 if not compact else 15,-6)
 second=V((-.082 if not compact else -.091,-d,h))
 cl=datos[z][11]
 mag=V((-.083,-.20,-.117)); delta=V((-.068,-.022,-.263))
 if z==7:mag=V((-.066,.02,-.155))
 if z==8:mag=V((-.124,-.22,.165));delta=V((-.114,0,-.11))
 if z in (11,13):mag=V((-.157,-.20,.027));delta=V((-.094,0,-.146))
 if z in (10,14):mag=V((-.179,-.04,.138));delta=V((-.098,.01,.113))
 if z==9:mag=V((-.04,-.39,.303));delta=V((0,.205,.092))
 follow=ramp(u,.04,.17,.723,.829) if load else 0.
 # Arco libre lateral para sacar y reinsertar el cargador.
 second=second.lerp(mag+delta*pull,follow)
 if load:second+=V((-.095*sin(follow*pi),-.071*sin(follow*pi),.009*sin(follow*pi)))
 if z==1:second.y+=.092*max(0.,ramp(u,.41,.625,.68,.926) if isfire else tap)
 if z in [2,4]:second=second.lerp(V((-.113,0,.257)),tap)
 # Si el apoyo queda lejos, se recoge el arma completa, nunca se estiran los huesos.
 for _ in range(4):
  for g,pt,H in [(1,main,R),(-1,main+G@second,L)]:
   dif=pt-H@(hand(g)-wrist(g))-cintura_g(g)[0]
   lim=(elbow(g)-shoulder(g)).length+(wrist(g)-elbow(g)).length-.009
   if dif.length>lim:main-=dif.normalized()*(dif.length-lim)
 return main,R,main+G@second,L,G,abierto,k,pivot,delta*pull,tap,index,follow
antesEnlace=pose
def pose(r,i,u,mode):
 antesEnlace(r,i,u,mode)
 if mode==10:
  # Contramovimiento, ataque, rebote y retorno, conservando los arcos individuales.
  c=ramp(u,.005,.159,.185,.352);f=ramp(u,.252,.408,.45,.674);fin=ramp(u,.476,.662,.698,.946)
  signo=[1,-1,1,-1,-1,1,1][i]
  def extra(n,x,y,z):
   b=r.pose.bones.get(n)
   if b:
    a=b.bone.matrix_local.to_3x3()
    b.rotation_quaternion=(a.transposed()@rot(x,y,z)@a).to_quaternion()@b.rotation_quaternion
  extra('Pecho',8*c-6*f+5*fin,signo*(6*f-3*c),signo*(12*c-8*f+4*fin))
  extra('Cabeza',-6*c+3*f-4*fin,0,signo*(-11*c+6*f))
  for g in [-1,1]:
   sf=side(g);extra('Clavicula'+sf,-9*c+7*f,g*(-12*c+16*f-5*fin),0)
   extra('Mano'+sf,-12*c+19*f-8*fin,signo*17*f,8*g*c)
   extra('OrejaPunta'+sf,19*c-18*f+13*fin,g*11*fin,0)
   extra('Faldon'+sf,-18*c+25*f-14*fin,g*11*f,0)
   for k in range(4):extra('Falange%d_0'%k+sf,-17*c+15*f-6*fin,g*k*3*f,0)
 if mode not in (17,18,24,25,30) and mode<31:return
 z=(mode-31)//2 if mode>=31 else i
 fire=mode==17 or (mode>=31 and mode%2==1)
 load=mode==18 or (mode>=31 and not fire)
 run=float(mode==25);ads=float(mode==24)
 P,R,Q,L,G,ab,k,roll,delta,tap,index,follow=marco(z,i,u,fire,load,run,ads)
 turn(r,'Pecho',1.6-3.8*k-2.1*roll+6*run,-.85*k,-6+9*roll+1.45*k)
 turn(r,'Cabeza',-3+4.6*k+9*roll,4*ads,6-9*roll)
 turn(r,'Cuello',0,0,0)
 if mode==30:
  dip=sin(pi*u)**2;S=rot(36*dip,0,-15*dip)
  Q=P+S@(Q-P);G=S@G;L=S@L;R=S@R
  P.z-=.158*dip;Q.z-=.158*dip
 for g,pt,H in [(1,P,R),(-1,Q,L)]:
  error=brazo2(r,g,pt,H,V(((.63+ab+.21*run)*g,-.27,-1)))
  if mode!=30:assert error.length<.003,(i,z,u,g,error)
  sf=side(g)
  for h in range(4):
   for j in range(3):
    curl=(-18-11*j-1.5*h) if g==1 else (-21-6*j+8*follow)
    if g==1 and h==0:curl=-5-6*j-19*index
    turn(r,'Falange%d_%d'%(h,j)+sf,curl,g*(6-2*h),g*3)
  turn(r,'Pulgar'+sf,-25+8*follow,13*g,-9*g)
 turn(r,'Culata',R=R.transposed()@G)
 turn(r,'Cargador',v=delta)
 if z==11:turn(r,'Cerrojo',0,-360*u if fire else 0,0)
 elif z==9:turn(r,'Cerrojo',v=(0,-.18*k+.14*follow,0))
 else:turn(r,'Cerrojo',0,17*tap if z in (2,4) else 0,0,(0,.108*k+.096*tap,-.018*tap))
