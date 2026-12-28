def base(i):
 global body,shadow,hem,accent,tip
 body,shadow,hem,accent,tip=[
 ('ffb329','c36916','ffdf74','e64333','184956'),
 ('29546b','18293f','5a91a2','f27628','692f28'),
 ('4dadc0','234878','88e2e4','254687','362941'),
 ('65477c','38264e','ae74b5','ae3261','382231'),
 ('2e8361','184739','8db440','bd4834','442c27'),
 ('22b2ac','125069','83eeee','fa6269','984034'),
 ('254562','202c48','5481a6','aa2936','423044')][i]
 bone('Raiz',(0,0,0));bone('Cadera',(0,0,.433),'Raiz')
 bone('Pecho',(0,0,.544),'Cadera');bone('Cabeza',(0,0,1.129),'Pecho')
 cabeza(i)
 group('06  Cadera','Cadera')
 orb((0,.01,.475),(.391,.348,.219),shadow,22,12,.87)
 group('07  Casaca','Pecho')
 # Traje ceñido en el pecho, holgura en el bajo.
 profile([(.407,.346,.304),(.425,.412,.338),(.483,.444,.376),(.612,.442,.382),(.703,.439,.381),(.821,.425,.356),(.94,.393,.325),(1.022,.362,.303),(1.117,.271,.245)],lambda v:mix(shadow,body,.6+.4*smooth((v[2]-.45)/.28)),28,.94)
 ring((0,0,.451),.433,.357,.023,hem,32)
 ring((0,0,.476),.443,.371,.009,shadow,32)
 if i in (0,1,2,5,6):
  path([(0,-.375,.47),(0,-.388,.693),(0,-.374,.8),(0,-.335,.95),(0,-.314,1.044)],.014,shadow,8)
  for j in range(3):
   z=.673+.104*j
   for s in ([-1,1] if i in (0,6) else [0]):
    coin((s*.117,-.371+.019*j,z),.025,.026,gold if i!=2 else cream,1,n=12)
 if i in (0,1,3,4,6):
  group('08  Cinturón','Pecho')
  profile([(.543,.444,.386),(.55,.457,.398),(.63,.457,.398),(.644,.445,.388)],wood,30)
  ring((0,0,.627),.457,.397,.007,cuero)
  orb((0,-.401,.589),(.091,.019,.061),gold,12,8,.33,mat=1)
  orb((0,-.42,.589),(.063,.009,.036),tip,12,7,.36)
  star((0,-.436,.59),.026,gold)
 for s in [-1,1]:
  suf='.I' if s==1 else '.D'
  # Pierna, bota y suela
  x=.219*s
  bone('Pierna'+suf,(x,0,.451),'Cadera',(x,0,.244));bone('Bota'+suf,(x,0,.196),'Pierna'+suf)
  group('09  Piernas'+suf,'Pierna'+suf)
  orb((x,.014,.326),(.163,.163,.204),shadow if i!=5 else pelaje,16,11,.87)
  group('10  Botas'+suf,'Bota'+suf)
  orb((x,-.061,.067),(.196,.254,.066),sole,18,10,.78,.58)
  orb((x,-.071,.151),(.187,.242,.117),tip,19,11,.81,.78)
  orb((x,.004,.222),(.173,.175,.129),tip,16,9,.88,.7)
  ring((x,0,.305),.172,.166,.029,cream if i==2 else (hem if i in (1,5)else cuero),18)
  ring((x,-.07,.098),.186,.247,.011,laton if i!=5 else cream,22,p=.81)
  for h in [0,1]:
   line((x-.067,-.213+.045*h,.234+.028*h),(x+.067,-.213+.045*h,.234+.028*h),.012,cream if i in (0,1,5) else laton)
  coin((x+s*.181,-.007,.238),.03,.017,gold,1,rot(0,90*s),12)
  # Dos segmentos de brazo, puño y pulgar
  bone('Brazo'+suf,(.369*s,-.018,.957),'Pecho',(.519*s,-.037,.737))
  bone('Mano'+suf,(.515*s,-.057,.744),'Brazo'+suf,(.564*s,-.13,.523))
  group('11  Mangas'+suf,'Brazo'+suf)
  u=V((s*.39,0,.952));v=V((s*.518,-.054,.73))
  orb(u.lerp(v,.48),(.162,.178,.241),body if i!=1 else accent,16,11,.91,R=rot(-10,-s*28))
  R=rot(-11,-s*26)
  if i in (0,1,4,6):
   ring((s*.487,-.031,.815),.158,.175,.015,cream if i==1 else hem,17,R)
  group('12  Guantes'+suf,'Mano'+suf)
  orb((s*.553,-.09,.683),(.137,.149,.16),body if i!=1 else accent,14,10,R=rot(-17,-s*16))
  ring((s*.565,-.111,.649),.132,.138,.031,cream if i in (2,5) else shadow,17,rot(-19,-s*15))
  cc=pelaje if i in (0,3,5) else tip
  orb((s*.583,-.149,.548),(.126,.133,.153),cc,16,10,.9,R=rot(-11,-s*14))
  orb((s*.508,-.24,.573),(.064,.065,.088),cc,12,8,R=rot(12,-s*16))
  for j in range(3):
   orb((s*(.526+j*.056),-.211,.462+.009*abs(1-j)),(.041,.048,.055),labio if i in (0,3,5) else tint(tip,1.34),10,7)
def bandolera(c=wood,fl=1):
 group('13  Bandolera','Pecho')
 pts=[(-.341*fl,-.209,1.029),(-.218*fl,-.309,.956),(-.121*fl,-.367,.883),(.02*fl,-.38,.801),(.157*fl,-.371,.71),(.272*fl,-.329,.646),(.38*fl,-.241,.573)]
 path(pts,.057,c,9,flat=.37,axis=(.6*fl,0,1))
 for s in [-1,1]:
  path([(x+.019*s*fl,y-.014,z+.034*s)for x,y,z in pts],.005,tint(c,1.9),5)
 orb((-.113*fl,-.395,.88),(.057,.013,.065),laton,12,7,.25,R=rot(0,fl*32),mat=1)
 orb((-.113*fl,-.405,.88),(.035,.011,.044),c,12,7,.25,R=rot(0,fl*32))
def bag(s=1,main=wood,flap=cuero,letter=False):
 group('14  Alforja','Pecho')
 r=rot(0,7*s,28*s);o=V((s*.338,-.3,.56))
 def pt(x,y,z):return o+r@V((x,y,z))
 orb(o,(.157,.071,.129),main,16,10,.39,.43,r)
 orb(pt(0,-.046,.042),(.164,.046,.078),flap,16,8,.47,.46,r)
 if letter:
  orb(pt(0,-.089,.029),(.115,.012,.072),cream,16,8,.29,R=r)
  for j in [-1,1]:line(pt(.101*j,-.106,.082),pt(0,-.109,.016),.006,'c87750',7)
  coin(pt(0,-.118,.015),.028,.014,red,1,r@rot(90),12)
 else:
  orb(pt(0,-.089,-.017),(.028,.011,.06),main,12,8,.46,R=r)
  coin(pt(0,-.102,-.017),.023,.022,gold,1,r@rot(90),12)
def collar(c,trim=None,tail=True):
 group('15  Pañuelo','Pecho')
 profile([(.965,.31,.299,0,-.046),(.99,.391,.351,0,-.043),(1.057,.455,.395,0,-.047),(1.137,.456,.4,0,-.031),(1.172,.402,.372,0,-.01)],c,32)
 ring((0,-.023,1.132),.415,.36,.061,tint(c,1.15),32,R=rot(0,6,0))
 curve([(-.388,-.305,1.115),(-.234,-.453,.979),(.02,-.487,.951),(.383,-.293,1.082)],[.022,.05,.059,.018],c,11,16)
 if trim:curve([(-.383,-.316,1.082),(-.193,-.441,.939),(.078,-.418,.924),(.367,-.292,1.042)],.012,trim,7,13)
 if tail:
  bone('Lazo',(-.347,.039,1.051),'Pecho')
  group('16  Lazo','Lazo')
  for j in range(2):
   curve([(-.328,.042,1.051),(-.627,.091,1.11),(-.709,.226,.811-j*.109),(-.918+j*.208,.385,.924-j*.23)],[.059,.099,.082,.075,.01],c if j==0 else tint(c,.78),10,14,flat=.29,axis=(0,0,1))
def mochila(c):
 group('17  Mochila','Pecho')
 orb((0,.367,.816),(.369,.171,.336),c,21,14,.49,.44)
 orb((0,.49,.917),(.38,.098,.196),tint(c,1.29),18,12,.48,.5)
 for s in [-1,1]:
  orb((.221*s,.542,.78),(.044,.037,.178),cuero,14,9,.46)
  coin((s*.221,.582,.763),.036,.024,gold,1,rot(-90))
  line((s*.21,.353,1.015),(s*.427,.046,.887),.058,wood)
def robe(main,trim):
 group('18  Capa','Pecho')
 profile([(.361,.49,.412),(.394,.493,.417),(.452,.467,.402),(.551,.412,.351)],main,32)
 ring((0,0,.388),.494,.42,.016,trim,32)
 rings=[]
 for j in range(6):
  f=j/5;row=[]
  for k in range(37):
   t=-pi*.418+((pi*1.836)*k/36)
   gap=.37*(1-f);t+=gap*(1-2*k/36)
   row.append(((.523-.149*f)*cos(t),.057+(.461-.139*f)*sin(t),.68-.057*cos(t*9)*(1-f)+.426*f))
  rings.append(row)
 for j in range(5):
  mesh(rings[j]+rings[j+1],[(k,k+1,38+k,37+k)for k in range(36)],main)
 path(rings[0],.018,trim,7)
 for i in [0,-1]:path([p[i]for p in rings],.013,trim,7)
def look(i):
 if i==0:
  mochila(teal);bandolera();bag(1,pine,teal)
  group('19  Carta náutica','Pecho')
  r=rot(0,91,0)
  o=V((0,.397,1.143))
  line(o-V((.45,0,0)),o+V((.45,0,0)),.086,cream,18)
  for s in [-1,1]:
   ring(o+V((s*.204,0,0)),.086,.086,.021,wood,16,r)
   ring(o+V((s*.492,0,0)),.041,.041,.01,cuero,14,r)
  collar(red,gold);group('20  Brújula','Pecho');emblem(-.216,-.447,1.03,1.13)
  group('21  Jardín','Cabeza')
  leaf((-.241,-.236,2.031),(-.299,-.21,2.374),'44aa68',.084,.092)
  leaf((-.241,-.236,2.031),(-.559,-.179,2.243),'7fc941',.08,.048)
  blossom(-.279,-.32,2.064,1.26)
 elif i==1:
  mochila(wood);bag(-1,cuero,'ce5031');collar(pine,laton,False)
  group('21  Antiparras','Cabeza')
  ring((0,0,1.937),.554,.457,.057,wood,32,R=rot(-5))
  line((-.106,-.484,1.99),(.106,-.484,1.99),.034,laton,14,1)
  for s in [-1,1]:
   o=V((.236*s,-.435,2.007))
   R=rot(66,0,21*s)
   coin(o,.197,.098,wood,0,R)
   coin(o+R@V((0,0,.058)),.182,.053,gold,1,R)
   coin(o+R@V((0,0,.091)),.154,.021,pine,1,R)
   orb(o+R@V((0,0,.089)),(.139,.139,.046),'218aa1',20,10,R=R,mat=2)
   for j in range(2):
    a=-.085+j*.043;line(o+R@V((a,-.036,.128)),o+R@V((a+.07,.072,.129)),.009 if j else .015,'91fcff',7,3)
   orb((s*.445,-.343,1.977),(.036,.062,.064),gold,12,8,mat=1)
  group('20  Llave','Pecho')
  # llave inglesa forjada
  R=rot(0,26,13);o=V((.217,-.357,.756))
  def Q(x,y,z):return o+R@V((x,y,z))
  line(Q(0,0,-.209),Q(0,0,.091),.031,'b2bcca',11,1)
  for s in [-1,1]:
   path([Q(0,0,.071),Q(s*.061,0,.112),Q(s*.065,0,.173),Q(s*.043,0,.206)],[.028,.038,.026,.002],'d1dee1',10,1)
  ring(Q(0,0,-.2),.041,.041,.013,'9eafbf',16,R@rot(90),1)
  line((.176,-.369,.697),(.309,-.307,.695),.024,wood,9)
  emblem(-.228,-.332,.866,.85,accent)
 elif i==2:
  mochila(navy)
  collar(accent,cream)
  group('22  Abrigo','Pecho')
  for z,r,y in [(.57,.45,.39),(.718,.449,.384),(.857,.424,.357)]:ring((0,0,z),r,y,.014,teal,28)
  for j in range(3):
   z=.594+.134*j
   line((-.071,-.395+.016*j,z),(.071,-.395+.016*j,z+.014),.018,wood,9)
  # bufanda doble
  orb((.264,-.383,.855),(.103,.048,.231),accent,14,10,.37,R=rot(0,-12,10))
  for j in range(2):line((.203,-.432,.691+.051*j),(.365,-.416,.729+.051*j),.013,cream)
  group('21  Lana','Cabeza')
  profile([(1.91,.562,.458),(2.044,.565,.46),(2.149,.512,.413),(2.235,.397,.325),(2.309,.243,.19),(2.338,.091,.074)],accent,32)
  for z,u,w,c in [(2.018,.554,.466,'56d2d5'),(2.095,.545,.442,cream),(2.133,.524,.423,'f59431')]:
   ring((0,0,z),u,w,.021,c,32)
  ring((0,0,1.94),.548,.456,.079,'39789c',32,p=.92)
  for j in range(44):
   a=j*tau/44
   orb((.575*cos(a),.479*sin(a),1.946),(.053,.051,.092),'539bc1',10,7,R=rot(0,7,a*180/pi))
  bone('Pompón',(0,0,2.297),'Cabeza')
  group('22  Pompón','Pompón')
  orb((0,.016,2.441),.156,cream,18,11)
  for j in range(12):
   a=j*tau/12
   orb((.136*cos(a),.016+.121*sin(a),2.45+.051*sin(3*a)),.059,white,9,6)
  group('23  Insignia','Cabeza')
  emblem(0,-.541,1.97,1.14,'e0562e')
 elif i==3:
  robe('544076',gold);collar('972f67',gold,True)
  group('19  Gema','Pecho');emblem(.008,-.482,.998,1.11,'8b4793')
  for j,(f,c) in enumerate([(-1,'17cdb7'),(1,'f34d90')]):
   u=.278*f
   group('20  Elixires','Pecho')
   ring((u,-.33,.623),.083,.083,.014,wood,16)
   orb((u,-.354,.544),(.092,.084,.102),c,18,10,mat=2)
   coin((u,-.353,.642),.049,.059,'70c0cb',1,M.Identity(3),14)
   coin((u,-.353,.676),.058,.029,gold,1,M.Identity(3),14)
   coin((u,-.353,.707),.036,.036,cuero,0,M.Identity(3),14)
   star((u,-.439,.544),.042,cream,3)
  group('21  Sombrero','Cabeza')
  levels=[(.294,2.026),(.548,2.014),(.78,1.998),(.873,2.027),(.905,2.06),(.899,2.087),(.839,2.108),(.702,2.107),(.494,2.099)]
  def brim(x,a,z):
   return (x*cos(a)+.032,x*.832*sin(a),z+.078*x*sin(a*2+.31)+.074*x*cos(a-.4)+.033*x*sin(3*a))
  loft([[brim(x,tau*k/44,h)for k in range(44)]for x,h in levels],grape)
  path([brim(.901,tau*k/44,2.065)for k in range(44)],.014,gold,8,1,close=True)
  profile([(2.019,.496,.422),(2.176,.484,.403),(2.327,.387,.319,.016,.018),(2.455,.308,.236,.063,.042),(2.574,.231,.173,.153,.066),(2.676,.154,.125,.29,.063),(2.762,.084,.071,.408,.051),(2.815,.031,.021,.533,.02),(2.818,.005,.004,.594,.019)],lambda p:mix('352351','8b559e',smooth((p[2]-2.102)/.76)),28)
  profile([(2.089,.51,.431),(2.173,.498,.414),(2.273,.445,.37,.007,.013)],'a82860',30)
  ring((.007,.013,2.275),.445,.37,.017,gold,32)
  orb((.594,.019,2.807),.054,gold,12,8,mat=1)
  for k in range(9):
   a=-pi/2+k*tau/9
   star((.489*cos(a),.411*sin(a),2.176),.047,gold,1,R=rot(90,0,90+a*180/pi))
  # Media luna de latón en relieve
  o=V((-.225,-.384,2.209));R=rot(0,18,-20)
  path([o+R@V((.126*cos(.82+4.64*k/18),0,.141*sin(.82+4.64*k/18)))for k in range(19)],[.002+.049*sin(k*pi/18)**.73 for k in range(19)],gold,10,1)
  star(o+V((.042,-.038,.014)),.069,'ffe9a2',3)
  bone('Lucero',(.761,-.235,2.085),'Cabeza')
  group('22  Lucero','Lucero')
  line((.761,-.235,2.135),(.766,-.236,1.827),.009,laton,7,1)
  star((.766,-.24,1.758),.116,gold,1)
  orb((.766,-.261,1.758),.034,'72ead5',12,7,mat=2)
 elif i==4:
  robe('23674f','e6b951');bandolera(wood,-1);bag(-1,wood,cuero)
  collar('497d39','ffd257')
  group('19  Broche','Pecho');emblem(0,-.481,1.022,1.16,'095349')
  group('20  Carcaj','Pecho')
  o=V((-.13,.414,.821));R=rot(0,-37,0)
  def arrow(x,y,z):return o+R@V((x,y,z))
  path([arrow(0,0,-.537),arrow(0,0,-.492),arrow(0,0,.469)],[.107,.136,.146],wood,20)
  for z in [-.433,.394,.482]:ring(arrow(0,0,z),.146,.146,.026,laton,20,R,1)
  for j in range(3):
   x=(j-1)*.094;h=.88+j*.13
   line(arrow(x,0,.43),arrow(x,0,h),.016,'d09244',9)
   for ss in [-1,1]:
    path([arrow(x,0,h-.167),arrow(x+ss*.044,0,h-.092),arrow(x+ss*.051,0,h+.008)],[.007,.043,.038],'f4cd74' if j==2 else 'e24825',7,flat=.38,axis=R@V((1,0,0)))
  # Cola curvada con punta de crema
  tail(i)
  group('21  Plumas','Cabeza')
  leaf((-.449,-.278,1.874),(-.697,-.171,2.203),'2f926f',.078,-.078)
  leaf((-.418,-.268,1.897),(-.729,-.128,2.027),'88ba47',.061,-.06)
  orb((-.457,-.307,1.927),.057,gold,13,9,mat=1)
 elif i==5:
  mochila('cc5539');bandolera(wood,1);bag(1,'a9383b',accent,True)
  collar(accent,cream)
  group('19  Lazo','Cabeza')
  for j in [-1,1]:
   orb((.356+j*.098,-.203,2.046+j*.031),(.117,.068,.086),accent,15,9,.79,R=rot(0,-17+j*10,0))
  orb((.356,-.262,2.043),(.069,.036,.061),'ffc14b',12,8)
  group('20  Carrot','Pecho')
  path([(-.238,-.423,.86),(-.194,-.475,.987),(-.163,-.482,1.041)],[.004,.06,.059],'ff8528',14)
  for k in [-1,0,1]:leaf((-.164,-.482,1.041),(-.15+k*.05,-.478,1.12),'82bd48',.024)
  group('21  Cola','Cadera')
  orb((0,.411,.505),.167,cream,16,11)
  for k in range(7):
   a=tau*k/7;orb((.113*cos(a),.464,.508+.117*sin(a)),.075,white,11,7)
  group('22  Bajo','Pecho')
  for j in range(18):
   a=tau*j/18
   orb((.37*cos(a),.341*sin(a),.409),(.079,.068,.049),cream,11,7)
 elif i==6:
  bandolera(cuero,-1);bag(-1,tip,cuero)
  group('19  Levita','Pecho')
  for s in [-1,1]:
   path([(s*.363,-.178,1.063),(s*.257,-.306,.915),(s*.159,-.371,.752),(s*.104,-.396,.641)],[.073,.081,.043,.019],accent,9,flat=.28,axis=(1,0,0))
   path([(s*.391,-.202,1.063),(s*.309,-.32,.915),(s*.19,-.375,.752),(s*.108,-.396,.641)],.012,gold,7,1)
  collar(accent,gold,False)
  # Pañuelo marinero cruzado y catalejo de latón
  group('20  Paño','Cabeza')
  profile([(1.884,.54,.424,0,.021),(1.952,.535,.438,0,.017),(2.091,.445,.367,-.041,.021),(2.151,.296,.308,-.068,.011),(2.191,.09,.101,-.103,.041)],accent,30)
  ring((0,.01,1.932),.545,.442,.029,'ed613a',30,R=rot(0,-5,0))
  for j in range(8):
   a=-pi*.5+tau*j/8
   star((.483*cos(a)-.026,.41*sin(a),2.028),.044,cream,0,angle=pi/4,R=rot(90,0,90+a*180/pi))
  orb((-.421,-.269,2.063),(.101,.078,.101),red,14,9)
  for j in [0,1]:
   curve([(-.428,-.234,2.047),(-.633,-.239,2.164),(-.811+j*.063,-.217,1.854-.128*j)],[.067,.08,.079,.005],accent,10,11,flat=.38,axis=(0,0,1))
  group('21  Catalejo','Pecho')
  R=rot(0,115,27);o=V((.248,-.376,.691))
  def Q(z):return o+R@V((0,0,z))
  for a,b,r,c in [(-.231,-.14,.061,gold),(-.14,.151,.079,cuero),(.151,.203,.098,gold)]:path([Q(a),Q(b)],[r,r],c,16,1 if c==gold else 0)
  for j in [-.113,.082]:ring(Q(j),.08,.08,.012,laton,15,R,1)
  coin(Q(.209),.081,.016,teal,2,R)
  tail(i)
def tail(i):
 bone('Cola',(0,.283,.473),'Cadera')
 group('24  Cola','Cola')
 def knot(t):
  return V((.129+1.076*sin(1.918*t),.343+.349*sin(2.31*t),.497-.233*sin(t*pi*1.32)+.497*t*t))
 def thick(t):return (.088+.249*sin(pi*t)**.69)*(1-.95*t**9)
 steps=23
 pts=[knot(j/steps) for j in range(steps+1)]
 path(pts,[thick(j/steps)for j in range(steps+1)],pelaje,17)
 if i==4:
  path(pts[15:],[thick(j/steps)*1.046 for j in range(15,steps+1)],cream,17)
  for j in range(6):
   a=j*pi/3;v=V((.206*cos(a),.209*sin(a),0))
   curve([knot(.7)+v*.62,knot(.73)+v,knot(.624)+v*1.41],[.041,.091,.002],cream,8,6)
 else:
  for j in [4,10,16,21]:
   t=min(j+3,steps)
   path(pts[j:t+1],[thick(l/steps)*1.041 for l in range(j,t+1)],'392e3b',17)
