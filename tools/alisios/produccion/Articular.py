# Armamento de ficción, controles digitales, secundarios de mochila y guías de pelaje.
fusiles=['Brisa','Trueno','Boreal','Vesper','Cauce','Chispa','Orca']
def equipar(i):
 T=hand(1);base=V((0,0,0))
 # Influencia radial sobre mandíbula, nuca y arcos de Numa.
 for key,(vs,fs,cs,js,ms) in parts.items():
  if not key.startswith('01 '):continue
  for n,pt in enumerate(vs):
   x,y,z=pt;sf=side(x);pos=V((abs(x),y,z))
   anchors=[('Barba',(.0,-.565,1.974),.299,.51),('Dorso'+sf,(.335,.402,2.199),.34,.44)]
   if i==2:anchors.append(('Ceja'+sf,(.29,-.431,2.45),.236,.68))
   for b,a,r,f in anchors:
    val=f*max(0,1.-(pos-V(a)).length/r)**1.35
    if val>.009:js[n]=blend('Cabeza',b,val);break
 for g in [1,-1]:
  sf=side(g)
  # Punteras independientes y dos mechones flexibles en el puño
  for j in range(2):
   x=.21*g+(j-.5)*.127
   base0=V((x,-.209,.099))
   nombre='Apoyo%d'%j+sf
   addBone(nombre,base0,base0+V((0,-.119,0)),'Punta'+sf)
   group('47  Botines',nombre)
   orb(base0+V((0,-.064,.005)),(.069,.09,.059),steel,10,7,.66,mat=1)
   orb(base0+V((0,-.098,.033)),(.043,.057,.022),gold,8,6,mat=1)
   base0=wrist(g)+V((g*.116,.039+j*.064,.026))
   nombre='Puño%d'%j+sf
   addBone(nombre,base0,base0+V((g*.064,.038,.139)),'Antebrazo'+sf)
   group('48  Puños',nombre)
   orb(base0+V((g*.017,.029,.045)),(.046,.059,.106),accent if j==0 else gold,9,7,.84,R=rot(-16,g*14,0))
  for idx in range(4):
   p=hand(g)+V((g*(idx-1.5)*.062,-.118,.037))
   par='Mano'+sf
   for q in range(3):
    key='Falange%d_%d'%(idx,q)+sf
    b=p+V((0,.012+q*.021,-.061+q*.008))
    addBone(key,p,b,par)
    group('44  Nudillos',key)
    orb((p+b)*.5,(.036,.039,.048),dark if q else steel,9,6,.63,R=rot(19+12*q),mat=1 if q==0 else 0)
    p=b;par=key
  a=hand(g)+V((-g*.1,-.048,.077))
  addBone('Pulgar'+sf,a,a+V((-g*.045,-.091,-.052)),'Mano'+sf)
  group('44  Nudillos','Pulgar'+sf)
  orb(a+V((-.026*g,-.032,-.029)),(.056,.089,.053),dark,10,7,.67,R=rot(25,10,-26*g))
 for k in ['Culata','Sutura']:addBone(k,T,T+V((0,-.2,0)),'Mano.I')
 for k,p in [('Cerrojo',(0,-.03,.18)),('Cargador',(0,-.238,.114)),('Boca',(0,-1.06,.19))]:
  p=T+V(p);addBone(k,p,p+V((0,-.097,0)),'Culata')
 addBone('Bolsa',(0,.255,1.598),(0,.42,1.165),'Pecho')
 addBone('Botella',(.305,.382,1.417),(.305,.382,1.111),'Bolsa')
 for g in [-1,1]:
  k='Aleta'+side(g);a=V((.21*g,.4,1.56));addBone(k,a,a+V((.58*g,.1,.15)),'Bolsa')
  group('47  Aeroaletas',k)
  for j in range(3):
   end=V(((1.92-j*.36)*g,.76+j*.29,1.96-j*.25))
   path([a,end],[.095,.014],steel,8,1)
   path([a+V((0,.11,-.04)),end+V((0,.12,-.086))],[.221,.007],hot if j==0 else accent,10,3 if j==0 else 1,flat=.24,axis=(0,0,1))
 group('45  Mochila','Bolsa')
 def box(pt,r,c,m=1):orb(pt,r,c,14,9,.29,mat=m)
 box((0,.412,1.329),(.367,.211,.356),dark,0)
 box((0,.514,1.368),(.336,.145,.28),body if i!=1 else accent,0)
 box((0,.622,1.288),(.262,.096,.14),accent)
 for g in [1,-1]:
  box((g*.219,.635,1.46),(.032,.025,.176),dark)
  box((g*.219,.67,1.442),(.043,.025,.042),gold)
 for j in range(3):box((0,.732,1.345-j*.058),(.112-.019*j,.01,.012),hot,3)
 group('45  Mochila','Botella')
 for z1,z2,th,c in [(1.125,1.43,.083,steel),(1.275,1.42,.086,hot),(1.432,1.47,.064,gold)]:
  path([(.368,.402,z1),(.368,.402,z2)],th,c,12,1)
 group('46  Cura','Sutura')
 box(T,(.203,.163,.201),'ca3945');box(T+V((0,-.13,0)),(.193,.052,.184),'fff1dd')
 for r in [(.098,.014,.033),(.031,.016,.108)]:box(T+V((0,-.19,0)),r,'ec3644')
 for p in [-1,1]:
  for r in [(.01,.1,.03),(.014,.03,.1)]:box(T+V((p*.206,0,0)),r,'f9ffe2')
 group('42  '+fusiles[i],'Culata')
 def gun(x,y,z,rx,ry,rz,c,m=1):box(T+V((x,y,z)),(rx,ry,rz),c,m)
 gun(0,0,.027,.068,.083,.213,dark)
 gun(0,.248,.169,.081,.171,.093,steel)
 gun(0,.39,.16,.095,.045,.131,dark)
 gun(0,-.19,.19,.092,.37,.123,dark)
 gun(0,-.194,.231,.095,.34,.074,accent)
 gun(0,-.36,.122,.096,.132,.048,steel)
 for j in range(6):gun(0,-.51+j*.05,.159,.102,.011,.031,'32485e')
 long=[1.08,1.01,1.13,.945,1.34,.84,1.14][i]
 for yy,zz,rr,c in [(-.48,-long,.047,steel),(-.525,-long+.188,.066,dark),(-long+.223,-long+.171,.073,hot),(-long+.134,-long,.082,steel),(-long,-long-.041,.068,dark)]:
  for xx in ([-.064,.064] if i==1 else [0.]):path([T+V((xx,yy,.198)),T+V((xx,zz,.198))],rr,c,14,1 if c!=hot else 3)
 for g in (-1,1):
  gun(g*.096,-.102,.22,.01,.122,.033,hot,3)
  for j in range(3):gun(g*.109,.035-j*.046,.12,.011,.011,.026,gold)
 if i in [2,4,6]:
  gun(0,-.088,.331,.052,.081,.036,steel)
  path([T+V((0,.091,.414)),T+V((0,-.31,.414))],.087,dark,15,1)
  for q in [-.32,.095]:
   path([T+V((0,q,.414)),T+V((0,q+.024,.414))],.093,gold,14,1)
   orb(T+V((0,q,.414)),(.076,.041,.076),hot,14,8,mat=3)
 else:gun(0,-.05,.344,.054,.056,.048,steel)
 # Lectura lateral por familia y por distancia
 for g in (-1,1):
  def tubo(x,y0,z0,y1,z1,r,c=hot):
   path([T+V((x,y0,z0)),T+V((x,y1,z1))],r,c,10,3 if c==hot else 1)
  if i==0:
   for j in range(3):tubo(g*.081,-.37-.084*j,.258,-.25-.096*j,.358-.019*j,.026,gold if j==0 else hot)
   gun(g*.072,-.31,.353,.013,.03,.068,steel)
  if i==1:
   tubo(.091*g,-.62,.202,-.897,.202,.069,accent)
   for j in range(4):tubo(g*.096,-.6-.058*j,.202,-.625-.058*j,.202,.076,gold)
   gun(g*.073,-.64,.107,.078,.153,.051,dark)
  if i==2:
   for j in range(3):
    y=-.57-.095*j
    orb(T+V((g*.064,y,.247)),(.057,.052,.151-j*.021),hot if j==1 else accent,7,5,R=rot(-32,18*g,0),mat=2)
  if i==3:
   orb(T+V((g*.112,-.31,.203)),(.041,.157,.154),gold,14,9,mat=1)
   orb(T+V((g*.136,-.31,.203)),(.043,.112,.115),hot,14,9,mat=3)
   tubo(.096*g,-.59,.175,-.93,.281,.031,accent)
  if i==4:
   tubo(g*.074,-.45,.186,-.963,.201,.044,accent)
   tubo(g*.078,-.718,.123,-.487,-.003,.024,gold)
   tubo(.0,-.245,.412,-.421,.412,.106,steel)
   tubo(.0,-.42,.412,-.443,.412,.1)
  if i==5:
   tubo(g*.079,.084,.226,.384,.101,.027,hot)
   for j in range(3):tubo(g*.092,-.382+j*.067,.108,-.41+j*.067,.27,.02,hot if j==0 else gold)
  if i==6:
   for j in range(4):tubo(.0,-.53-.141*j,.196,-.662-.141*j,.196,.169-j*.009,accent if j%2 else steel)
   tubo(g*.135,-.57,.188,-.99,.188,.024)
   tubo(0,-1.014,.196,-1.064,.196,.156,gold)
 group('42  '+fusiles[i],'Cargador')
 gun(0,-.202,-.039,.066,.087,.158,steel)
 gun(0,-.202,-.173,.075,.099,.037,accent)
 group('42  '+fusiles[i],'Cerrojo');gun(0,.02,.29,.113,.051,.042,steel)
 group('42  '+fusiles[i],'Boca');orb(T+V((0,-long-.04,.198)),.031,hot,10,6,mat=3)
 extras(i,T)
 forjar(i,T)
 if os.getenv('TASK')=='master':
  # Regiones vecinas de fibras se agrupan por posición de implantación.
  vs,fs,cs,js,ms=next(v for k,v in parts.items() if k.startswith('39 '))
  roots=np.asarray(vs)[::5]
  count=360-len(bones);ids=np.arange(len(roots))
  groups=[ids]
  while len(groups)<count:
   k=max(range(len(groups)),key=lambda k:len(groups[k]))
   a=groups.pop(k);xyz=roots[a];axis=np.ptp(xyz,axis=0).argmax()
   a=a[xyz[:,axis].argsort()];groups.extend(np.array_split(a,2))
  for k,ids in enumerate(groups):
   key='Fibra%03d'%k
   p=V(roots[ids].mean(0));parent=js[5*ids[0]]
   if not isinstance(parent,str):parent=parent[0][0]
   addBone(key,p,p+V((.007,.019,.043)),parent)
   for j in ids:
    b=js[5*j]
    if not isinstance(b,str):b=b[0][0]
    if b!=parent:continue
    for u,weight in [(2,.058),(3,.058),(4,.39)]:js[j*5+u]=blend(b,key,weight)
modes.extend(['Disparo','Recarga','Curar','Recoger','Planear','Tajo','Estocada','Apuntar','CarreraArmada','Aterrizar'])
periods.extend([10,34,45,25,36,22,22,38,16,18])
anterior=pose
def pose(r,i,u,mode):
 active=mode in [17,18,24,25]
 fuente={17:5,18:5,19:8,20:4,21:0,22:6,23:6,24:5,25:2,26:0}.get(mode,mode)
 anterior(r,i,sin(pi*u)**2 if mode==20 else u,fuente)
 def mv(key,x=0,y=0,z=0,off=(0,0,0),size=1):turn(r,key,x,y,z,off,wide=size)
 def scale(key,on):r.pose.bones[key].scale=(1,1,1) if on else (.0003,)*3
 scale('Culata',active);scale('Sutura',mode==19);scale('Equipo.I',not active and mode not in (19,20,21,26))
 pulse0=[.85,1.58,1.03,.9,1.33,.62,1.42][i]*ramp(u,.066,.232,.27,.774) if mode==17 else 0
 load=ramp(u,.016,.32,.58,.968) if mode==18 else 0
 lev=ramp(u,.06,.367,.72,.984) if mode==19 else 0
 a=u*tau;cycle=sin(a)
 if mode in (22,23) or (i==0 and mode in (6,10)):
  prep=ramp(u,0,.215,.265,.482)
  cut=ramp(u,.225,.47,.608,.976)
  out=ramp(u,.42,.65,.74,.993)
  if mode==10:mv('Raiz',off=(0,0,.277*sin(pi*u)**2))
  stab=mode==23
  mv('Lumbar',5-11*prep+16*cut,5*prep,14*prep-18*cut)
  mv('Pecho',-5*prep+12*cut,4*prep,17*prep-(21 if stab else 38)*cut)
  mv('Clavicula.I',-15*cut,-7*prep,-7*cut)
  mv('Brazo.I',-26+48*prep-67*cut-12*out,-12-56*prep-4*cut-24*out,-7*prep-28*cut)
  mv('Antebrazo.I',-26-38*prep+22*cut)
  mv('Mano.I',-6*prep-5*cut,12*prep)
  mv('Equipo.I',23+26*prep-(29 if stab else 55)*cut+21*out,17*prep-28*cut,12*prep-20*cut)
  mv('Brazo.D',-29-27*prep+26*cut,17+14*cut)
  mv('Cabeza',-6*cut,3*prep,-16*prep+26*cut)
 if mode==21:
  mv('Pecho',24,7*cycle);mv('Cabeza',-20,-6*cycle)
 if mode==26:
  mv("Cadera",off=(0,0,-.054-.22*sin(pi*u)**2))
  for g0 in [1,-1]:leg(r,g0,-.054-.22*sin(pi*u)**2,g0*.066,0,.109,0)
  mv('Pecho',17*sin(pi*u)**2)
 for g in [1,-1]:
  sf=side(g)
  for j in range(2):
   paso=max(0,sin(a+g*pi*.5-.22*j)) if mode in (1,2,9,16,25) else 0
   mv('Apoyo%d'%j+sf,-11*paso-7*sin(pi*u)**2*(mode in (7,26)),g*paso*2)
   mv('Puño%d'%j+sf,(10 if mode in (2,21,25) else 4)*sin(a-.52*j+g)+16*pulse0,g*5*cos(a-.7*j))
  scale('Aleta'+sf,mode==21)
  if mode==21:
   mv('Aleta'+sf,5*cycle,g*(4+9*sin(a+.5*g)),g*3*cycle)
   mv('Brazo'+sf,33,-g*64,0);mv('Pierna'+sf,18+5*g*cycle)
  if active or mode in (19,20):
   forward=1 if g==1 else 0
   # Resolver los dos segmentos del brazo en el marco de los hombros.
   mv('Lumbar',1.2+.8*cycle,0,0)
   mv('Pecho',1.-5*pulse0+4*load,0,-6+8*load)
   mv('Cabeza',-6+3*pulse0+11*load,0,5)
   mv('Cuello',0,0,1)
   S=shoulder(g);E=elbow(g);W=wrist(g)
   a1=(E-S).length;a2=(W-E).length
   dst=V((.182 if forward else -.076,(-.368 if forward else -.579)+.062*pulse0,1.538 if forward else 1.572))
   dst+=V((.018*cycle if mode==25 else 0,.048*load,(-.098 if forward else -.319)*load))
   if mode==19:dst=V((g*.17,-.498,1.252+.334*lev))
   if mode==20:dst=V((g*.311,-.27-.29*sin(pi*u)**2,1.183-.191*sin(pi*u)**2))
   direction=(dst-S).normalized();length=min((dst-S).length,a1+a2-.001)
   proj=(a1*a1-a2*a2+length*length)/(2*length)
   pole=V((.63*g,.07,-1));sideDir=(pole-direction*pole.dot(direction)).normalized()
   de=S+direction*proj+sideDir*sqrt(max(0,a1*a1-proj*proj))
   jointS=(E-S).rotation_difference(de-S).to_matrix()
   jointE=(W-E).rotation_difference(S+direction*length-de).to_matrix()
   mv('Clavicula'+sf)
   turn(r,'Brazo'+sf,R=jointS)
   turn(r,'Antebrazo'+sf,R=jointS.transposed()@jointE)
   turn(r,'Mano'+sf,R=jointE.transposed())
   if g==1:mv('Culata',-5-6*pulse0+21*load,0,6)
  for h in range(4):
   for k in range(3):mv('Falange%d_%d'%(h,k)+sf,(-9-5*k)*(1 if active else .31)+(-16*pulse0 if h==0 and g==1 else 2*sin(a-k*.4+h)),g*2*cycle)
  mv('Pulgar'+sf,-14*load-9*lev+4*cycle,4*g)
 mv('Cerrojo',off=(0,.122*pulse0,0))
 mv('Cargador',11*load,off=(.038*load,-.096*load,-.315*ramp(u,.18,.37,.48,.686)))
 mv('Bolsa',2*cycle,0,2*sin(a-.6));mv('Botella',6*sin(a-.82),2*cycle)
 if len(r.pose.bones)>250:
  for j in r.pose.bones:
   if j.name.startswith('Fibra'):
    k=int(j.name[5:])
    if k%2==0:mv(j.name,4.6*sin(a+k*.16),6*sin(2*a-k*.094),2*cycle)
    else:mv(j.name,4.5*sin(a-k*.096),4*cos(a+k*.07),2.5*cycle)
 # En la curación, el arma y sus submódulos permanecen retraídos.
 scale('Culata',active)
 if i==0 and mode in (6,10,22,23):
  prep=ramp(u,.005,.203,.222,.433);cut=ramp(u,.197,.431,.533,.851);end=ramp(u,.43,.677,.713,.999)
  es=mode==23
  def orient(k):
   p=r.pose.bones[k];a=p.bone.matrix_local.to_3x3()
   return a@p.rotation_quaternion.to_matrix()@a.transposed()
  S=shoulder(1);E=elbow(1);W=wrist(1)
  torso=orient('Lumbar')@orient('Pecho')
  mv("Clavicula.I")
  dst=V((.62+.246*prep-(.255 if es else .457)*cut-.12*end,-.438+.251*prep-(.255 if es else .16)*cut+.04*end,1.36+.77*prep+.14*cut-.053*end))
  direction=(dst-S).normalized();length=min((dst-S).length,.709)
  proj=((E-S).length_squared-(W-E).length_squared+length*length)/(2*length)
  pole=V((.56,.16,-1));sideDir=(pole-direction*pole.dot(direction)).normalized()
  de=S+direction*proj+sideDir*sqrt(max(0,(E-S).length_squared-proj*proj))
  jointS=(E-S).rotation_difference(de-S).to_matrix()
  jointE=(W-E).rotation_difference(S+direction*length-de).to_matrix()
  turn(r,'Brazo.I',R=jointS)
  turn(r,'Antebrazo.I',R=jointS.transposed()@jointE)
  turn(r,'Mano.I',R=jointE.transposed())
  tip=V((.33+.56*prep-(.42 if es else 1.04)*cut+.25*end,-.48+.48*prep-.54*cut-.29*end,.77+.19*prep-(.77 if es else .91)*cut-.68*end))
  axis=rot(15,18,-7)@V((0,0,1))
  turn(r,'Equipo.I',R=torso.transposed()@axis.rotation_difference(tip.normalized()).to_matrix())
