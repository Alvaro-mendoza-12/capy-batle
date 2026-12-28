def addBone(b,h,t,parent=None):bone(b,h,parent,t)
def blend(a,b,u):
 u=max(0,min(1,float(u)))
 return ((a,1-u),(b,u)) if u>.00001 and u<.99999 else (a if u<.5 else b)
def side(g):return '.I' if g>0 else '.D'
def head(v):
 x,y,z=v
 return V((x*.904,y*.904,1.88+(z-1.12)*.904))
def chest(v):
 x,y,z=v
 return V((x*.902,y*.88,.986+(z-.45)*1.27))
def appendage(v):
 x,y,z=v
 return V((x,y+.005,.75+z*1.01))
def shoulder(g):return V((.366*g,-.022,1.648))
def elbow(g):return V((.527*g,-.031,1.307))
def wrist(g):return V((.61*g,-.199,1.016))
def hand(g):return V((.635*g,-.255,.944))
def adapt(i):
 global bones
 src=bones;bones={}
 addBone('Raiz',(0,0,0),(0,.2,0))
 addBone('Cadera',(0,0,1.025),(0,0,1.172),'Raiz')
 addBone('Lumbar',(0,0,1.172),(0,0,1.405),'Cadera')
 addBone('Pecho',(0,0,1.405),(0,0,1.738),'Lumbar')
 addBone('Cuello',(0,0,1.738),(0,0,1.898),'Pecho')
 addBone('Cabeza',(0,0,1.898),(0,0,2.498),'Cuello')
 addBone('Fleco',head((0,-.105,2.067)),head((-.113,-.41,1.97)),'Cabeza')
 addBone('Melena',head((0,.3,1.755)),head((0,.55,1.358)),'Cabeza')
 addBone('Barba',head((0,-.55,1.41)),head((0,-.78,1.18)),'Cabeza')
 for g in [-1,1]:
  sf=side(g)
  addBone('Clavicula'+sf,(.08*g,0,1.695),shoulder(g),'Pecho')
  addBone('Brazo'+sf,shoulder(g),elbow(g),'Clavicula'+sf)
  addBone('Antebrazo'+sf,elbow(g),wrist(g),'Brazo'+sf)
  addBone('Mano'+sf,wrist(g),(.661*g,-.318,.853),'Antebrazo'+sf)
  addBone('Dedos'+sf,hand(g),(.656*g,-.309,.85),'Mano'+sf)
  addBone('Equipo'+sf,hand(g),hand(g)+V((0,-.152,0)),'Mano'+sf)
  addBone('Pierna'+sf,(.21*g,0,.992),(.21*g,0,.603),'Cadera')
  addBone('Rodilla'+sf,(.21*g,0,.603),(.21*g,0,.196),'Pierna'+sf)
  addBone('Bota'+sf,(.21*g,0,.196),(.21*g,-.17,.095),'Rodilla'+sf)
  addBone('Punta'+sf,(.21*g,-.17,.095),(.21*g,-.31,.078),'Bota'+sf)
  addBone('Mejilla'+sf,head((.51*g,-.18,1.531)),head((.716*g,-.144,1.435)),'Cabeza')
  addBone('Patilla'+sf,head((.47*g,.16,1.711)),head((.655*g,.185,1.541)),'Cabeza')
  ep=head(src['Oreja'+sf][0]);ot=ep+V((.118*g,0,.182 if i!=5 else .354))
  addBone('Oreja'+sf,ep,ot,'Cabeza')
  addBone('OrejaPunta'+sf,ot,ot+V((.093*g,0,.195 if i==5 else .082)),'Oreja'+sf)
  addBone('Ceja'+sf,head((.31*g,-.45,1.73)),head((.46*g,-.39,1.763)),'Cabeza')
 for b,(v,p,t)in src.items():
  if b in bones or b=='Cola':continue
  fun=head if p=='Cabeza' else chest
  addBone(b,fun(v),fun(t),p)
 if 'Lazo'in bones:addBone('LazoPunta',chest((-.6,.17,1.0)),chest((-.843,.364,.842)),'Lazo')
 if i in (4,6):
  for k in range(4):
   addBone(['Cola','Cola2','Cola3','Cola4'][k],tailPos(k/4),tailPos((k+1)/4),['Cadera','Cola','Cola2','Cola3'][k])
 if i==5:addBone('Cola',(0,.278,1.09),(0,.509,1.17),'Cadera')
 if i in (3,4):addBone('Capa',(0,.278,1.733),(0,.432,1.251),'Pecho')
 for key in list(parts):
  vs,fs,cs,js,ms=parts[key]
  if key.startswith('06'):cs[:]=[rgb('172438')]*len(vs)
  if key.startswith(('09  ','11  ')):del parts[key];continue
  for j,(v,b) in enumerate(zip(vs,js)):
   x,y,z=v;g=1 if x>=0 else -1;sf=side(g);t=chest(v);new=b
   if b in ('Cabeza','Pompón','Lucero') or b.startswith(('Oreja','Ojo')):
    t=head(v)
    if b.startswith('Oreja'):
     new=blend(b,'OrejaPunta'+b[-2:],smooth((z-(2.15 if i==5 else 2.048))/(.32 if i==5 else .22)))
    if key.startswith('05'):new=blend('Cabeza','Fleco',smooth((-y-.12)/.24))
    if key.startswith('03'):new='Ceja'+sf
    if key.startswith('01') and abs(x)>.55 and z<1.7:
     new=blend('Cabeza','Mejilla'+sf,smooth((abs(x)-.55)/.201)*.72)
   elif b.startswith('Bota'):
    t=V((x-.009*g,y,z))
    new=blend(b,'Punta'+sf,smooth((-y-.143)/.09))
   elif b.startswith('Mano'):
    t=V((x+.052*g,y-.106,z+.408))
    new=blend('Antebrazo'+sf,'Mano'+sf,smooth((1.091-t.z)/.13))
    if t.z<.898:new=blend('Mano'+sf,'Dedos'+sf,.77*smooth((.898-t.z)/.043))
    if key.startswith('12') and z<.615:cs[j]=mix('152231','334055',smooth((z-.404)/.19)) if z>.486 else (rgb(hem) if z<.44 else rgb('181c2c'))
   elif b=='Cola':
    t=appendage(v);new=tailWeight(t)
   elif key=='21  Cola':new='Cola'
   elif b=='Lazo':
    new=blend('Lazo','LazoPunta',smooth((-x-.5)/.235))
   elif b=='Pecho':
    if key.startswith('18') and y>.1 and z>.54:new=blend('Pecho','Capa',smooth((y-.1)/.18)*smooth((1.048-z)/.24))
    elif z<.535:new=blend('Cadera','Lumbar',smooth((z-.45)/.133))
    else:new=blend('Lumbar','Pecho',smooth((z-.694)/.18))
   vs[j]=tuple(t);js[j]=new
def tailPos(u):
 return appendage((.129+1.076*sin(1.918*u),.343+.349*sin(2.31*u),.497-.233*sin(u*pi*1.32)+.497*u*u))
def tailWeight(t):
 knots=[tailPos(j*.25)for j in range(5)]
 vals=[]
 for k,(a,b)in enumerate(zip(knots,knots[1:])):
  f=max(0,min(1,(t-a).dot(b-a)/(b-a).length_squared))
  vals.append(((t-a.lerp(b,f)).length,k+f))
 q=max(0,min(2.999,min(vals)[1]-.55));k=int(q);n=['Cola','Cola2','Cola3','Cola4']
 return blend(n[k],n[k+1],smooth(q-k))
def fit(i):
 global part
 for g in [-1,1]:
  sf=side(g);x=.21*g
  group('09  Pantalón'+sf,'Pierna'+sf)
  profile([(z,r,r*1.08,x,y) for z,r,y in [(.238,.117,.004),(.34,.148,.013),(.449,.151,.018),(.538,.129,.007),(.584,.14,-.003),(.628,.157,.002),(.687,.173,.007),(.771,.179,.011),(.928,.192,-.001),(1.014,.165,0),(1.09,.127,.012)]],lambda p:mix(dark,steel,.09+.16*(p[2]-.21)),18,.92)
  for j,p in enumerate(parts[part][0]):parts[part][3][j]=blend('Pierna'+sf,'Rodilla'+sf,smooth((.719-p[2])/.207))
  group('10  Greba'+sf,'Rodilla'+sf)
  ring((x,.015,.351),.15,.163,.031,body,18)
  ring((x,.013,.395),.153,.161,.013,lightcol,18,mat=1)
  orb((x,-.137,.552),(.154,.079,.155),dark,16,10,.67)
  shield((x,-.211,.556),.129,.123,steel,0)
  shield((x,-.227,.561),.098,.089,tint(body,.87),0)
  chevron((x,-.241,.564),.074,hot,1)
  ring((x,.002,.532),.143,.144,.027,dark,17)
  group('09  Táctico'+sf,'Pierna'+sf)
  for u in [.712,.823]:
   ring((x,.012,u),.178,.192,.026,dark,18,R=rot(0,-11*g))
  orb((x+g*.171,-.026,.764),(.05,.124,.118),steel,12,8,.31)
  orb((x+g*.209,-.032,.799),(.026,.115,.037),accent,12,6,.45)
  for v in [-1,1]:orb((x+g*.219,v*.058-.032,.794),.014,cream,8,5,mat=1)
  group('11  Traje interior'+sf,'Brazo'+sf)
  A,E,W=shoulder(g),elbow(g),wrist(g)
  path([A.lerp(E,t) for t in [-.18,0,.22,.47,.7,.85,1]]+[E.lerp(W,t)for t in [.16,.38,.65,.87,1.12]],[.094,.151,.178,.168,.15,.133,.129,.128,.132,.131,.117,.095],body if i!=1 else accent,16)
  for j,p in enumerate(parts[part][0]):parts[part][3][j]=blend('Brazo'+sf,'Antebrazo'+sf,smooth((1.414-p[2])/.21))
  group('11  Hombrera'+sf,'Brazo'+sf)
  R=rot(-6,-g*24,-7*g)
  P=A.lerp(E,.245)
  orb(P,(.201,.204,.205),dark,18,11,.71,R=R)
  orb(P+V((g*.027,0,.035)),(.204,.21,.172),steel,18,10,.63,R=R,mat=1)
  orb(P+V((g*.028,-.007,.057)),(.215,.214,.135),body if i!=1 else accent,20,9,.6,R=R)
  for q in [-1,1]:
   orb(P+V((g*.118+g*q*.038,-.19,.009+q*.06)),.019,cream,9,5,mat=1)
  coin(P+V((g*.059,-.208,.03)),.068,.033,dark,1)
  star(P+V((g*.059,-.234,.031)),.052,hot,3,angle=pi/4)
  group('12  Brazal'+sf,'Antebrazo'+sf)
  a=E.lerp(W,.29);b=E.lerp(W,.84)
  path([a,a.lerp(b,.14),a.lerp(b,.73),b],[.147,.16,.162,.138],dark,14)
  for k in [.17,.73]:
   path([a.lerp(b,k),a.lerp(b,k+.126)],[.163,.16],steel if k<.4 else lightcol,14,1)
  o=E.lerp(W,.54)
  orb(o+V((g*.013,-.121,.057)),(.094,.054,.092),steel,14,8,.49,mat=1)
  orb(o+V((g*.016,-.158,.066)),(.064,.02,.056),dark,12,7,.48)
  for k in [-1,0,1]:orb(o+V((g*.015+k*.028,-.18,.069)),(.007,.011,.03),hot,7,4,.55,mat=3)
def shield(o,x,z,c,mat=1):
 a=[(-.96,.52),(-.54,.94),(.54,.94),(.96,.52),(.84,-.37),(0,-1.1),(-.84,-.37)]
 loft([[tuple(V(o)+V((k*u*x,h,k*v*z)))for u,v in a[::-1]]for k,h in [(.92,.029),(1,.018),(1,.0),(.84,-.015)]],c,mat)
def chevron(o,r,c,mat):
 for g in [-1,1]:line(V(o)+V((g*r,0,.31*r)),V(o)-V((0,0,.27*r)),r*.137,c,6,mat)
def upgrade(i):
 global dark,steel,hot,lightcol
 dark='152034';steel=['25536a','40556b','386190','513757','27474a','26667a','38425c'][i]
 hot=['58fff2','ffae36','81ecff','f5a2ff','b8ff67','ffe178','ff7948'][i]
 lightcol=['ffbd36','ed6632','71c8f3','e2aa63','d6a143','fd697a','da7b3f'][i]
 adapt(i);fit(i);arsenal(i);groom(i);extender(i)
