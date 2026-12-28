# Articulaciones de torsión y apéndices. Se insertan después del modelado en reposo.
def extender(i):
 for g in [-1,1]:
  sf=side(g);A=elbow(g);W=wrist(g)
  addBone('GiroCodo'+sf,A.lerp(W,.17),A.lerp(W,.84),'Antebrazo'+sf)
  addBone('Dorso'+sf,head((.325*g,.355,1.638)),head((.411*g,.438,1.395)),'Cabeza')
  addBone('Falda'+sf,(.267*g,.118,1.266),(.361*g,.265,.956),'Lumbar')
  addBone('Tobillo'+sf,(.21*g,.005,.375),(.21*g,.003,.202),'Rodilla'+sf)
 # Cintas de equipo sobre el arnés, ancladas a la espalda.
 for g in [-1,1]:
  sf=side(g)
  a=V((.207*g,.279,1.326));b=V((.352*g,.431,1.094));d=V((.508*g,.611,.829-.084*(g==1)))
  addBone('Faldon'+sf,a,b,'Lumbar')
  addBone('Ribete'+sf,b,d,'Faldon'+sf)
  group('41  Faldón'+sf,'Faldon'+sf)
  for side_ in [0,-1,1]:
   k=V((.094*side_,0,0));end=d+k*.36
   curve([a+k*.55,b+k*1.22,d+V((g*.017,.027,.122))+k,end],
     [.083,.126,.112,.03] if not side_ else .011,accent if not side_ else lightcol,9 if not side_ else 6,11,0 if not side_ else 1,flat=.18 if not side_ else 1,axis=(1,0,0))
 if 'LazoPunta' in bones:addBone('LazoLibre',chest((-.684,.239,.923)),chest((-.89,.396,.843)),'LazoPunta')
 if i in [4,6]:addBone('Plumero',tailPos(.834),tailPos(.989),'Cola4')
 for key,(vs,fs,cs,js,ms)in parts.items():
  for j,(p,k)in enumerate(zip(vs,js)):
   x,y,z=p;sf=side(x)
   if key.startswith('41 '):js[j]=blend('Faldon'+sf,'Ribete'+sf,smooth((1.216-z)/.233))
   elif key.startswith('12 ') and k=='Antebrazo'+sf:js[j]=blend(k,'GiroCodo'+sf,.48*smooth((1.279-z)/.144))
   elif key.startswith('10  Gre') and z<.41:js[j]=blend(k,'Tobillo'+sf,smooth((.44-z)/.092)*.62)
   elif key.startswith('07 ') and z<1.128 and isinstance(k,str) and k in ['Lumbar','Cadera']:js[j]=blend(k,'Falda'+sf,.36*smooth((1.128-z)/.145))
   elif key.startswith('16 ') and k=='LazoPunta':js[j]=blend(k,'LazoLibre',smooth((-x-.701)/.189))
   elif key.startswith(('38 ','39 ')) and isinstance(k,str) and k=='Cabeza' and y>.255 and abs(x)>.23 and z<2.5 and j%5>1:
    js[j]=blend(k,'Dorso'+sf,(.26 if j%5==4 else .072))
   elif i in (4,6) and key.startswith(('24 ','38 ','39 ')) and k=='Cola4':js[j]=blend(k,'Plumero',smooth((z-1.582)/.29))
# El identificador de cada acción coincide en los siete GLB.
modes.extend(['Especial','Giro360','Esquiva','Impacto','Caida','Victoria','PasoLateral'])
periods.extend([32,22,16,11,24,48,20])
basePose=pose
def pose(r,i,u,mode):
 for j in r.pose.bones:
  j.rotation_mode="QUATERNION";j.rotation_quaternion=(1,0,0,0);j.location=(0,0,0);j.scale=(1,1,1)
 a=tau*u
 active=mode in [6,10,11];charge=mode==10
 baseMode={10:6,11:5,12:0,13:0,14:0,15:3,16:1}.get(mode,mode)
 basePose(r,i,u,baseMode)
 def add(k,x=0,y=0,z=0,off=(0,0,0)):
  j=r.pose.bones.get(k)
  if j==None:return
  mat=j.bone.matrix_local.to_3x3()
  q=(mat.transposed()@rot(x,y,z)@mat).to_quaternion()
  j.rotation_quaternion=q@j.rotation_quaternion
  j.location+=mat.transposed()@V(off)
 def arc(t1,t2,t3,t4):return ramp(u,t1,t2,t3,t4)
 ready=arc(0,.193,.212,.394);hit=arc(.22,.402,.532,.944);recover=arc(.42,.63,.687,1)
 power=1.0 if charge else .57
 if active:
  add('Ceja.I',0,-8*hit,0,(0,0,-.019*ready))
  add('Ceja.D',0,9*hit,0,(0,0,-.019*ready))
 if mode in (6,10):
  if i==0:
   add('Brazo.I',-22*ready,-32*ready-18*hit,-23*hit)
   add('Pecho',-7*ready,13*hit,-11*hit);add('Mano.I',-11*ready,14*hit)
   if charge:
    add('Raiz',0,0,-360*smooth((u-.117)/.561),(0,0,.216*arc(.08,.317,.397,.753)))
    add('Brazo.D',18*hit,36*hit)
  elif i==1:
   add('Brazo.I',-84*ready*power,-37*ready,0)
   add('Brazo.D',-71*ready*power,26*ready)
   add('Pecho',-14*ready,0,21*hit)
   add('Cadera',off=(0,0,-.159*hit*power))
   if charge:add('Raiz',off=(0,0,.382*arc(.044,.217,.229,.395)))
  elif i==2:
   add('Pecho',7*hit,0,14*hit)
   add('Brazo.I',-32*ready,-7*hit);add('Antebrazo.I',-25*ready)
   add('Brazo.D',-51*hit,25*ready);add('Antebrazo.D',-26*hit)
   if charge:add('Equipo.I',9*hit,-12*hit)
  elif i==3:
   add('Pecho',-9*hit,0,19*hit);add('Brazo.I',-65*ready,-30*ready)
   add('Brazo.D',-36*hit,37*hit)
   if charge:
    add('Raiz',off=(0,0,.407*arc(.031,.32,.53,.923)))
    add('Pierna.D',-18*hit);add('Rodilla.D',34*hit)
  elif i==4:
   add('Pecho',0,0,36*hit);add('Brazo.I',-58*ready,-18*ready)
   add('Brazo.D',-63*ready-35*hit,0,35*hit)
   add('Antebrazo.D',-52*ready);add('Equipo.I',-68*hit,19*hit)
   if charge:add('Raiz',off=(0,0,.225*arc(.04,.261,.406,.727)))
  elif i==5:
   add('Pecho',-3*ready,18*hit,-6*hit)
   add('Brazo.I',30*ready,-40*ready,-27*hit)
   if charge:
    add('Raiz',0,0,360*smooth((u-.096)/.603),(0,0,.43*arc(.052,.303,.417,.731)))
    add('Pierna.I',-23*hit,-22*hit);add('Rodilla.D',43*hit)
  else:
   add('Pecho',-7*ready,12*ready,5*hit)
   add('Brazo.I',-24*ready,-33*ready-16*hit,14*hit)
   add('Brazo.D',-20*hit,17*hit);add('Mano.I',0,0,-59*hit)
   if charge:add('Raiz',0,0,360*smooth((u-.037)/.63))
 if mode==11:
  add('Raiz',0,0,360*smooth((u-.024)/.935),(0,0,.145*sin(pi*u)**2))
  add('Brazo.I',0,-56*sin(pi*u),0);add('Brazo.D',0,48*sin(pi*u),0)
  add('Equipo.I',-11*sin(pi*u),14*sin(pi*u))
 if mode==12:
  j=sin(pi*u)**2
  add('Raiz',0,0,360*smooth(u),(0,0,.224*j))
  add('Pecho',18*j,15*j)
  add('Brazo.D',-37*j);add('Rodilla.D',29*j)
 if mode==13:
  j=arc(0,.27,.34,.99)
  add('Lumbar',-22*j,9*j,14*j);add('Cabeza',-12*j,5*j)
  add('Brazo.I',0,-27*j);add('Brazo.D',16*j,31*j)
  add('Raiz',off=(0,0,.132*j))
 if mode==14:
  j=smooth(u/.794);fall=smooth((u-.23)/.504)
  add('Raiz',off=(0,0,-.49*fall+.139*pulse(u,.304,.179)))
  add('Pecho',16*j,12*j);add('Cabeza',13*j,-9*j)
  for g in [-1,1]:
   add('Pierna'+side(g),-48*j,5*g*j)
   add('Rodilla'+side(g),106*j)
   add('Brazo'+side(g),14*j,-20*g*j)
 if mode==15:
  add('Brazo.D',-48*hit,29*hit);add('Pecho',-5*hit);add('Cabeza',-8*hit)
 if mode==16:
  add('Pecho',0,6*sin(a),0);add('Pierna.I',0,-9*sin(a));add('Pierna.D',0,-8*sin(a))
 movement=(1.75 if active or mode in [2,7,12,13] else .8)
 wind=movement*(sin(a-.41)+.4*sin(2*a+.1))+(.6 if mode==2 else 0)
 for g in [-1,1]:
  sf=side(g)
  add('GiroCodo'+sf,0,0,g*(9*sin(a)+14*hit*active))
  add('Dorso'+sf,4*wind,5*g*sin(2*a)*movement)
  add('Falda'+sf,3.2*wind,4.4*g*sin(a+.21))
  add('Tobillo'+sf,-5*sin(a)*g)
  add('Faldon'+sf,-7+7*wind,g*(3+4*sin(2*a+.7*g)),8*sin(a-.38*g)*movement)
  add('Ribete'+sf,9*movement*sin(a-1.16),7*g*sin(2*a-1.26),13*movement*sin(a-.97))
  add('OrejaPunta'+sf,6*sin(2*a-.46*g)*movement,4*g*wind)
  add('Mejilla'+sf,3*wind,g*4*sin(a+.32)*movement)
 add('LazoLibre',8*wind,10*sin(a-1.5),14*sin(2*a-1.52))
 add('Plumero',5*wind,10*sin(a-1.72)*movement,6*sin(2*a-.99))
