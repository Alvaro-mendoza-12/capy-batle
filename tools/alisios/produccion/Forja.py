# Carcasas originales. Las placas tienen canto propio y conservan su unión esquelética.
pinturas=['168cba','e45329','5175ec','ac41de','519276','f25395','5552c3','da7335','ae3451','348973','36bfb5','ec5f19','c1a237','8150d5','ef4628']
energias=['67f5ff','ffbb48','74efff','ff93ff','e4ff73','ff8fa1','ffb858','ffe0a1','ff5050','bbff81','61fff7','ffab31','fff99d','da89ff','ffae27']
def forjar(i,T):
 for w in range(i,15,7):
  clave=('42  ' if w<7 else '49  ')+datos[w][0]
  largo=[1.08,1.01,1.13,.945,1.34,.84,1.14,.56,.81,1.18,1.17,1.16,.98,1.09,1.17][w]
  p=pinturas[w];l=energias[w];g='f6ae57' if w not in (2,4,5,7,9,10,12) else 'c5e4fa'
  acero='425369';titanio='768799';negro='172135';hule='0f1520'
  group(clave,'Culata')
  vv,ff,cc,jj,mm=parts[clave]
  for k,face in enumerate(ff):
   col=cc[face[0]]
   if mm[k]==3:mm[k]=7
   elif max(col)<.072:mm[k]=8
   elif max(col)>.62 and min(col)>.25:mm[k]=9
   elif max(col)>.26 and col[0]>col[2]*2.7 and col[1]>.28:mm[k]=9
   elif max(col)-min(col)>.15:mm[k]=6
   else:mm[k]=5
  for n,col in enumerate(cc):
   if max(col)<.12:cc[n]=mix(col,negro,.44)
  def pos(x,y,z):return T+V((x,-y,z))
  def placa(b,e,poly,c,m=5,s=.009):
   # Dos biseles alrededor de cada volumen para separar el brillo del canto y del plano.
   center=np.mean(poly,axis=0);rings=[]
   for x,h in [(b,.81),(b+.004,.97),(e-s,1.),(e-.002,.95),(e,.82)]:
    rings.append([tuple(pos(x,*((np.asarray(v)-center)*h+center))) for v in poly])
   for sign in [1,-1]:
    r=[[tuple(pos(sign*(a-T.x),T.y-y,z-T.z))for a,y,z in row]for row in rings]
    if sum(poly[k-1][0]*a[1]-poly[k-1][1]*a[0] for k,a in enumerate(poly))*sign>0:r=[row[::-1]for row in r]
    loft(r,c,m)
  def remache(x,y,z,r=.017):
   for d in [1,-1]:
    for u,v,h,col in [(0,.011,r,'a6bcc9'),(.010,.013,r*.53,'0b1622')]:
     path([pos(d*(x+u),y,z),pos(d*(x+v),y,z)],h,col,6,5)
  def franja(x,y,z,a,b,d,c,m=7):
   placa(x-.005,x,[(y,z),(y+a,z+b),(y+a-d,z+b),(y-d,z)],c,m,.002)
  def aro(y,z,r,ancho,c,m=5,xx=0,n=14):
   path([pos(xx,y+i*ancho,z)for i in [0,.08,.22,.78,.92,1]],[r*k for k in [.81,.97,1.,1.,.98,.83]],c,n,m)
  # Cubierta lateral en dos niveles y señal luminosa de tres trazos.
  if w not in (3,8):
   a=.398 if w<7 else (.263 if w==7 else .348)
   placa(.074,.109,[(-.12,.144),(-.075,.258),(.026,.301),(a-.052,.292),(a,.243),(a-.042,.118),(.17,.092),(.068,.123)],negro)
   placa(.107,.125,[(-.086,.169),(-.05,.246),(.024,.266),(a-.046,.261),(a-.027,.229),(a-.077,.142),(.105,.146)],p,6)
   placa(.123,.132,[(-.027,.184),(.006,.238),(a-.085,.232),(a-.113,.179),(.079,.168)],hule,8,.004)
   for k in range(3):franja(.136,.036+.036*k,.188,.02,.034,.019,l)
   remache(.12,-.042,.207,.013);remache(.121,a-.068,.226,.011)
   franja(.128,.243 if w!=7 else .193,.148,-.064,.005,.038,g,9)
  else:
   for d in [-1,1]:
    for a,u,col,m in [(.134,.139,acero,5),(.149,.105,g,9),(.163,.09,negro,5),(.17,.063,l,7),(.175,.047,negro,5)]:
     path([pos(d*a,.293 if w==3 else .226,.198),pos(d*(a+.012),.293 if w==3 else .226,.198)],u,col,12,m)
   remache(.19,.293 if w==3 else .226,.198,.026)
  if w not in (7,8):
   # Culata articulada de silueta distinta por familia.
   t=[-.45,-.385,-.48,-.356,-.52,-.321,-.419,-.45,-.41,-.47,-.43,-.4,-.446,-.46,-.41][w]
   base=.015 if w in (1,2,4,6,13) else .058
   placa(.002,.086,[(t,base),(t-.013,.264),(t+.046,.324),(-.15,.303),(-.072,.235),(-.096,.18),(t+.091,.112)],acero)
   placa(.084,.104,[(t+.009,base+.014),(t+.002,.244),(t+.055,.305),(-.181,.296),(-.146,.26),(-.255,.174)],p,6)
   placa(.0,.107,[(t-.049,base-.023),(t-.068,.289),(t-.035,.304),(t,.281),(t+.009,base)],hule,8)
   remache(.103,t+.048,.223)
   for k in range(3):franja(.107,t+.09+.032*k,.212+k*.009,.027,.055,.011,g if not k else negro,9 if k==0 else 5)
  # Guardamanos en secciones, aletas y ranuras de ventilación.
  if w in (0,1,2,4,5,6,7,8,9,12):
   a=.39 if w!=7 else .268;b=largo-(.28 if w!=7 else .125)
   if w==9:b=.686
   x=.179 if w in (1,6) else .104
   z=.362 if w in (2,6) else (.274 if w==7 else .308)
   placa(x-.06,x+.008,[(a,.138),(a+.02,z-.022),(b-.058,z),(b,z-.071),(b-.029,.12),(b-.083,.075),(a+.066,.078)],acero)
   placa(x+.007,x+.021,[(a+.01,.172),(a+.035,z-.033),(b-.046,z-.024),(b-.008,.23),(b-.044,.119),(a+.079,.115)],p,6)
   n=max(1,int((b-a-.05)/.057))
   for q in range(n):
    y=a+.069+q*(b-a-.097)/n
    franja(x+.025,y,.155,.027,.066,.023,negro,8)
    if q%3==0:franja(x+.029,y,.168,.015,.035,.008,l)
   remache(x+.022,b-.046,.216,.012)
  if w in (0,1,2,4,5,6,12):
   for j in range(5):
    y=.299+.036*j
    placa(.0,.054,[(y,.291),(y,.333),(y+.023,.333),(y+.023,.294)],negro,5,.004)
  if w in (0,5,12):
   placa(.013,.049,[(.025,.293),(.04,.405),(.123,.393),(.167,.306)],negro,5)
   franja(.053,.089,.319,.016,.052,.014,l)
  if w in (2,4,6,13):
   for h in [.012,.079,.264]:aro(h,.414 if w!=13 else .445,.102 if w!=13 else .092,.036,acero)
  if w not in (9,10,11):
   for xx in ([-.064,.064] if w==1 else [0.]):
    r={6:.156,13:.202,14:.142,7:.052,8:.086,1:.06}.get(w,.087)
    z=.206 if w>=7 else .198
    for a,b,r0,col,ma in [(-.094,.07,1.15,negro,5),(-.027,.027,1.12,l,7),(0.,.065,1.25,acero,5),(.057,.019,1.06,g,9),(.073,.008,.84,hule,8),(.081,.005,.44,l,7),(.086,.003,.3,hule,8)]:
     aro(largo+a,z,r*r0,b,col,ma,xx,12)
  if w in (10,11,13,14):
   x=.205 if w!=14 else .157
   for d in [-1,1]:
    for k in range(3):
     a=.446+.158*k
     path([pos(x*d,a,.196),pos((x+.013)*d,a+.069,.26),pos(x*d,a+.137,.251)],[.022,.031,.014],g,7,9)
  if w<7 or w in (7,10,12):
   group(clave,'Cargador');y=.205 if w<7 else (.24 if w==12 else -.04)
   for r in range(3):
    franja(.072,y-.032+.037*r,-.16,.012,.123,.018,negro,8)
   franja(.075,y-.034,-.141,.008,.077,.011,l)
