exec(Path('Catalogo.py').read_text().split("if __name__")[0])
def extras(i,T):
 for j in range(i+7,15,7):
  n='49  '+datos[j][0]
  group(n,'Culata')
  oscuro='142640';humo='354963';filo='ffe4a8';blanco='eaf6ff'
  luz=datos[j][2];pintura=datos[j][3]
  def pt(a,z,x=0.):return T+V((x,-a,z))
  def panel(a,z,r,h,w,c,x=0.,m=1,ang=0):
   orb(pt(a,z,x),(w,r,h),c,10,6,.265,R=rot(ang,0,0),mat=m)
  def rail(a,b,z,r,c,x=0.,m=1,z2=None):
   path([pt(a,z,x),pt(b,z if z2 is None else z2,x)],r,c,12,m)
  def anillo0(a,z,r,c):ring(pt(a,z),r,r,.012,c,16,rot(90),3)
  def tubo(a,z,c):
   rail(a-.195,a+.16,z,.074,oscuro)
   for q in [a-.192,a+.16]:
    rail(q,q+.044,z,.084,c);orb(pt(q,z),(.075,.033,.074),luz,12,6,mat=3)
   panel(a,z-.087,.048,.036,.051,humo)
  def insignia(a,z,b):
   for g in [-1,1]:
    orb(pt(a,z,g*b),(.014,.072,.072),filo,9,6,mat=1)
    orb(pt(a,z,g*(b+.009)),(.011,.047,.047),luz,8,5,mat=3)
  # empuñadura estriada y arco del gatillo
  panel(-.01,.006,.073,.185,.062,oscuro,ang=-13)
  for k in range(3):panel(.004-.014*k,.042-.058*k,.083,.008,.068,humo,ang=-9)
  for g in [-1,1]:
   path([pt(0,-.021,g*.042),pt(.162,.007,g*.042),pt(.191,.139,g*.042)],.013,filo,8,1)
  panel(.104,.178,.221,.093,.083,pintura)
  panel(.11,.252,.241,.039,.084,oscuro)
  for g in [-1,1]:panel(.139,.147,.13,.014,.008,luz,g*.084,3)
  largo=[.56,.81,1.18,1.17,1.13,.98,1.09,1.17][j-7]
  if j not in [7,8]:
   rail(-.09,-.398,.219,.057,humo,z2=.15)
   rail(-.09,-.398,.113,.022,filo,z2=.038)
   panel(-.361,.143,.076,.129,.088,pintura,ang=-10)
   panel(-.435,.151,.022,.149,.083,oscuro,ang=-10)
   panel(.42,.195,.182,.093,.092,humo)
   for g in [-1,1]:
    for k in range(4):panel(.411+k*.048,.183,.014,.056,.009,oscuro,g*.094,ang=18)
  if j==7:
   panel(.338,.172,.118,.05,.071,blanco)
   rail(.331,.55,.21,.048,humo)
   panel(.029,.291,.057,.048,.077,oscuro)
   panel(.376,.287,.023,.027,.032,luz,m=3)
   insignia(.013,.174,.086)
  if j==8:
   rail(.205,.797,.212,.078,humo);rail(.343,.746,.26,.049,pintura)
   rail(.385,.739,.117,.029,filo)
   for g in [-1,1]:
    for a in [.461,.543,.625]:panel(a,.224,.022,.031,.009,luz,.081*g,3,-22)
   panel(-.098,.283,.051,.023,.041,filo,ang=-42)
  if j==9:
   panel(.646,.236,.436,.048,.064,pintura)
   for g in [-1,1]:
    rail(.41,1.063,.284,.024,filo,g*.058)
    path([pt(.828,.213),pt(.762,.253,g*.343),pt(.49,.273,g*.669),pt(.608,.289,g*.786)],[.068,.069,.042,.017],pintura,9,1)
    path([pt(.84,.254),pt(.765,.315,g*.336),pt(.503,.32,g*.66),pt(.61,.316,g*.786)],.014,luz,7,3)
    path([pt(.607,.299,g*.786),pt(.229,.313)],.009,blanco,7,1)
   tubo(.092,.419,filo)
  if j==10:
   rail(.444,1.068,.22,.066,luz,m=3)
   for g in [-1,1]:
    rail(.486,1.159,.39,.048,blanco,g*.064,z2=.296)
    rail(.395,1.109,.066,.051,pintura,g*.072,z2=.128)
   for k in range(4):anillo0(.617+.121*k,.211,.182-k*.012,luz)
   insignia(.159,.19,.091)
   panel(.172,.323,.086,.046,.055,blanco)
  if j==11:
   rail(.357,.589,.196,.172,pintura)
   for q in [.421,.55,.924,1.072]:rail(q,q+.044,.198,.189,oscuro)
   for q in [.458,.592,.956,1.11]:anillo0(q,.198,.184,luz)
   panel(.033,.399,.159,.023,.044,humo)
   for q in [-.091,.172]:panel(q,.33,.023,.088,.048,pintura)
  if j==12:
   rail(.38,.977,.195,.042,oscuro);rail(.487,.785,.195,.084,pintura);rail(.856,.981,.195,.075,humo)
   for q in [.81,.89,.94]:anillo0(q,.195,.075,luz)
   panel(.115,.325,.094,.066,.063,oscuro)
   panel(.115,.323,.105,.038,.052,luz,m=3)
   for g in [-1,1]:
    panel(.406,.116,.291,.035,.024,blanco,g*.081,ang=3)
    for a in [.197,.255,.313]:panel(a,.225,.016,.055,.014,luz,g*.084,3,-22)
  if j==13:
   for k in range(6):
    q=.42+k*.109
    rail(q,q+.101,.193,.145+.012*k,pintura if k%2 else humo)
    anillo0(q,.193,.147+.012*k,luz)
   tubo(.08,.445,blanco)
   for g in [-1,1]:
    rail(.38,.715,.166,.036,filo,g*.18,z2=.23)
    orb(pt(.322,.147,.192*g),(.035,.135,.135),luz,12,6,mat=3)
  if j==14:
   rail(.464,1.023,.208,.105,oscuro)
   for k in range(5):
    q=.522+k*.092
    rail(q,q+.048,.21,.139-k*.007,humo if k%2==0 else pintura)
    anillo0(q+.049,.21,.116,luz)
   rail(1.,1.123,.202,[.069,.123],pintura);rail(1.117,1.165,.202,.121,filo)
   for g in [-1,1]:
    path([pt(.64,.192,g*.14),pt(.529,-.087,g*.177),pt(.18,-.157,g*.149),pt(.112,.088,g*.082)],.021,oscuro,9,1)
   rail(.42,.964,.375,.034,filo)
  group(n,'Cerrojo')
  if j==11:
   for k in range(6):
    x=.111*cos(k*tau/6);z=.196+.111*sin(k*tau/6)
    rail(.507,1.172,z,.048,humo,x);rail(1.16,1.194,z,.035,luz,x,3)
  elif j==9:
   rail(.23,1.08,.323,.022,filo);rail(1.06,1.21,.323,[.048,.002],luz,m=3)
  elif j==7:panel(.172,.242,.257,.046,.086,humo)
  else:
   panel(.071,.262,.117,.036,.103,blanco)
   panel(.024,.292,.038,.018,.107,luz,m=3)
  group(n,'Cargador')
  if j in [8,11,13]:
   a,z,r=(.232,.197,.137) if j==8 else (.203,-.008,.188)
   rail(a-.11,a+.11,z,r,oscuro)
   for k in range(8):
    c0=tau*k/8
    rail(a-.09,a+.088,z+r*sin(c0),.029,filo if k%2 else pintura,r*cos(c0))
  elif j in [10,14]:
   for g in [-1,1]:
    x=.139*g
    rail(-.209,.171,.171,.077,humo,x)
    rail(-.161,.117,.171,.081,luz,x,3)
    for q in [-.18,.091]:rail(q,q+.027,.171,.087,filo,x)
  elif j==9:
   panel(.598,.301,.186,.018,.036,luz,m=3)
  else:
   a=.24 if j==12 else -.039
   panel(a,-.088,.065,.157,.054,humo,ang=-11)
   panel(a-.021,-.223,.069,.028,.065,pintura)
   for g in [-1,1]:panel(a,-.093,.022,.088,.006,luz,g*.056,3,-11)
  group(n,'Boca')
  if j not in (9,10,11):orb(pt(largo,.199),(.037,.029,.037),luz,9,5,mat=3)
  if j==9:rail(1.022,1.077,.215,.066,humo)
  if j==10:rail(1.043,1.152,.214,.072,luz,m=3)
  if j==11:rail(1.069,1.175,.199,.042,oscuro)
