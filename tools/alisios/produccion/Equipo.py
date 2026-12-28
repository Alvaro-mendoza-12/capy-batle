arma=['Filo de marea','Martillo de ignición','Baluarte glacial','Órbita de Lila','Arco del dosel','Aro de impulso','Ancla corsaria']
def arsenal(i):
 # El arma se une a la palma, con pivote propio y eje Z sobre la empuñadura.
 g=1
 group('30  '+arma[i],'Equipo.I')
 T=hand(g)+V((.025,-.044,-.001));R=rot(15,[18,16,12,7,4,5,18][i],-7)
 def p(x=0,y=0,z=0):return T+R@V((x,y,z))
 def rod(a,b,w,c,mat=1,x=0,y=0):path([p(x,y,a),p(x,y,b)],w,c,13,mat)
 def dot(x,y,z,r,c,mat=1):orb(p(x,y,z),r,c,15,8,R=R,mat=mat)
 def box(x,y,z,whd,col,mat=1):orb(p(x,y,z),whd,col,16,10,.32,R=R,mat=mat)
 def ring2(x,y,z,r,k,c,mat=1,rt=1):ring(p(x,y,z),r,r*rt,k,c,32,R@rot(90),mat)
 def badge(x,y,z,r,c):
  dot(x,y,z,(r,.048,r),dark)
  ring2(x,y-.024,z,r,.018,gold)
  star(p(x,y-.052,z),r*.839,c,3,R=R@rot(90))
 def plate(poly,y,w,c,mat=1):
  a=np.array(poly);m=a.mean(0)
  if sum(v[0]*u[1]-u[0]*v[1] for v,u in zip(a,np.roll(a,-1,axis=0)))<0:a=a[::-1]
  loft([[p(x,y+u,z)for x,z in (a-m)*k+m]for u,k in [(w,.91),(w*.74,1),(-.66*w,1),(-w,.895)]],c,mat)
 rod(-.214,.225,.044,dark);rod(-.202,-.158,.056,lightcol);rod(.123,.175,.057,gold)
 if i==0:
  rod(-.292,-.204,.048,steel);dot(0,0,-.292,.068,gold)
  plate([(-.072,.181),(.088,.171),(.138,.56),(.121,.894),(.034,1.341),(-.07,.986),(-.099,.467)],0,.046,'25516c')
  plate([(-.08,.232),(-.03,1.105),(.034,1.341),(.018,.77),(.025,.283)],-.043,.013,'6bf8fe',3)
  plate([(.09,.218),(.114,.849),(.034,1.341),(.151,.887),(.156,.656)],-.001,.052,'ffdf92')
  for g in (-1,1):
   plate([(0,.129),(g*.203,.257),(g*.292,.436),(g*.058,.279)],0,.066,gold)
  badge(0,-.065,.214,.1,hot)
  for k in range(3):dot(.067,-.061,.387+.079*k,.014,hot,3)
 if i==1:
  rod(-.38,.758,.064,steel);rod(-.35,-.291,.083,accent);rod(.43,.606,.106,gold)
  box(0,0,.752,(.322,.158,.162),dark)
  box(0,-.013,.755,(.26,.158,.184),accent,0)
  for g in [-1,1]:
   box(g*.293,0,.761,(.076,.204,.212),steel)
   box(g*.355,0,.761,(.027,.199,.19),hot,3)
   box(g*.401,0,.761,(.038,.224,.217),dark)
   for j in [-1,1]:dot(g*.268,-.204,.76+.125*j,.025,'e0be8d')
   for k in range(3):box(.178*g,-.175,.674+k*.069,(.036,.008,.013),hot,3)
  badge(0,-.19,.759,.117,hot)
 if i==2:
  for r,y,c in [(.492,-.076,'152b48'),(.454,-.109,'bcf5fc'),(.416,-.139,steel),(.343,-.18,'133c62')]:
   plate([(r*cos(k*tau/8),.245+r*sin(tau*k/8)*1.2)for k in range(8)],y,.036,c)
  for k in range(6):
   a=k*tau/6
   line(p(.085*sin(a),-.227,.245+.085*cos(a)),p(.274*sin(a),-.227,.245+.274*cos(a)),.013,hot,7,3)
   dot(.382*sin(a),-.184,.245+.382*cos(a)*1.12,.027,cream)
  badge(0,-.254,.245,.147,hot)
 if i==3:
  rod(-.743,.773,.038,'53396d')
  for z in [-.703,-.484,.187,.42,.619,.691,.736]:rod(z,z+.034,.05,gold)
  for g in [-1,1]:
   curve([p(),p(g*.191,0,.735),p(g*.315,0,1.018),p(g*.203,0,1.274)],[.007,.038,.059,.007],gold,9,17,1)
  ring2(0,0,1.014,.224,.017,lightcol,1)
  star(p(0,0,1.014),.187,'fa94fd',3,inner=.45,R=R@rot(90))
  dot(0,-.04,1.014,.076,'fff6ab',3)
  for a in [-1,1]:
   dot(a*.225,0,1.01,.045,hot,3)
  dot(0,0,-.727,.06,hot,3)
 if i==4:
  for g in [-1,1]:
   Q=[p(0,0,g*.077),p(.3,0,g*.308),p(.17,0,g*.658),p(-.092,0,g*.862)]
   curve(Q,[.037,.074,.051,.011],'ab6536',10,15,1)
   curve([V(v)+R@V((.031,-.041,0))for v in Q],[.007,.018,.008],hot,8,12,3)
   plate([(.094,g*.275),(.204,g*.338),(.254,g*.584),(.149,g*.438)],-.042,.023,'bade74')
   dot(-.092,0,g*.861,.035,gold)
  line(p(-.092,0,-.862),p(-.092,0,.862),.005,cream,5,3)
  badge(.025,-.071,.024,.075,hot)
 if i==5:
  for g in [-1,1]:
   line(p(0,0,g*.13),p(.27,0,.12+g*.288),.041,steel,9,1)
  ring2(.32,0,.15,.371,.052,'de454d')
  ring2(.32,0,.15,.421,.017,hot,3)
  ring2(.32,0,.15,.331,.021,'adfef2',3)
  for j in range(5):
   a=tau*j/5
   star(p(.32+.375*cos(a),-.069,.15+.375*sin(a)),.058,cream,3,R=R@rot(90))
  badge(.317,0,.141,.112,hot)
 if i==6:
  rod(-.357,.788,.051,steel);rod(.236,.743,.074,'ab492a')
  dot(0,0,-.31,.081,gold)
  for g in [-1,1]:
   curve([p(0,0,.765),p(g*.307,0,.779),p(g*.467,0,.591),p(g*.407,0,.436)],[.083,.092,.058,.005],steel,10,13,1)
   plate([(g*.273,.724),(g*.496,.635),(g*.411,.379),(g*.371,.54)],-.028,.052,gold)
   line(p(g*.153,-.059,.707),p(g*.31,-.067,.636),.016,hot,7,3)
  ring2(0,0,.936,.112,.036,gold)
  badge(0,-.075,.766,.135,hot)
 # Segundo brazo con emisor para bloquear o apuntar
 group('31  Radar','Equipo.D')
 o=hand(-1)+V((-.124,-.022,.028))
 orb(o,(.047,.125,.097),steel,14,8,.52,mat=1)
 for j in [-1,0,1]:orb(o+V((-.039,.054*j,0)),(.014,.014,.056),hot,8,5,mat=3)
 group('32  Portacargas','Lumbar')
 for g in [-1,1]:
  R=rot(0,0,16*g)
  for j in range(2):
   if (g==1 and i in (0,3,5,6))or(g==-1 and i in (1,3,4,6)):continue
   x=g*(.145+j*.114);y=-.362+j*.041
   orb((x,y,1.125),(.059,.064,.103),dark,12,8,.31,R=R)
   orb((x,y-.048,1.151),(.051,.031,.059),steel,12,7,.36,R=R)
   orb((x,y-.08,1.161),(.034,.012,.011),lightcol,8,5,.46,R=R,mat=1)
 group('33  Comunicador','Cabeza')
 if i in (0,1,2,5):
  x=-.574
  for r,x1,c in [(.147,x,dark),(.119,x-.051,steel),(.081,x-.084,lightcol),(.057,x-.106,dark)]:
   coin((x1,.048,2.381),r,.063,c,1,rot(0,-90))
  star((x-.14,.048,2.381),.044,hot,3,R=rot(0,-90))
  curve([(-.623,.006,2.35),(-.703,-.298,2.13),(-.497,-.543,2.133),(-.359,-.621,2.128)],.015,dark,7,15)
  orb((-.363,-.627,2.128),(.061,.034,.041),dark,12,8)
  orb((-.387,-.65,2.14),.015,hot,8,5,mat=3)
