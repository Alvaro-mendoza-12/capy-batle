# Ejes del mundo en reposo. Éste es el único paso de conversión a las bases de los huesos.
from math import degrees,acos
gestos=['Saludo','Puños arriba','Cabezada','Conjuro','Al acecho','Doble salto','Reverencia']
modes=['Reposo','Caminar','Correr','Gesto','Agacharse','Guardia','Ataque','Salto','Agachado','Avance bajo']
periods=[72,24,16,72,24,48,32,32,48,32]
def turn(r,k,x=0,y=0,z=0,v=(0,0,0),wide=1,R=None):
 j=r.pose.bones.get(k)
 if not j:return
 a=j.bone.matrix_local.to_3x3();j.rotation_mode='QUATERNION'
 j.rotation_quaternion=(a.transposed()@(rot(x,y,z) if R is None else R)@a).to_quaternion()
 j.location=a.transposed()@V(v);j.scale=(1,wide,1)
def pulse(t,a,h):return exp(-((t-a)/h)**2)
def ramp(t,a,b,c,d):return smooth((t-a)/(b-a))*smooth((d-t)/(d-c))
def leg(r,g,drop,front,h,lateral,tip=0):
 # Cinemática inversa analítica de dos tramos, apoyo de la suela en el plano Z=0.
 sf=side(g);a=.389;b=.407
 z=a+b+drop-h
 y=-front
 d=max(.09,min(a+b-.0001,sqrt(y*y+z*z+lateral*lateral)))
 roll=-degrees(atan2(g*lateral,z))
 hip=degrees(atan2(y,sqrt(z*z+lateral*lateral))-acos((d*d+a*a-b*b)/(2*a*d)))
 shin=degrees(acos((d*d-a*a-b*b)/(2*a*b)))
 turn(r,'Pierna'+sf,hip,roll)
 turn(r,'Rodilla'+sf,shin)
 turn(r,'Bota'+sf,R=(rot(hip,roll)@rot(shin)).transposed()@rot(tip,0,g*6))
 turn(r,'Punta'+sf,tip*-.47)
def pose(r,i,u,mode):
 # 0 reposo, 1 marcha, 2 carrera, 3 gesto, 4 transición, 5 defensa, 6 ataque, 7 salto, 8 bajo, 9 paso bajo.
 tick=tau*u
 b=sin(tick);c=cos(tick);m=sin(2*tick);breath=1-c
 run=mode==2;walk=mode in (1,2,9);charge=mode==6;guard=mode==5
 salute=mode==3;jumping=mode==7
 crouch=(smooth(u) if mode==4 else 1 if mode in (8,9) else 0)
 show=ramp(u,.015,.23,.71,.977) if salute else 0
 windup=ramp(u,0,.23,.26,.39) if charge else 0
 hit=ramp(u,.259,.43,.571,1) if charge else 0
 spin=sin(tick)*windup if charge else 0
 leap=0;tuck=0;lift=0
 if jumping or (salute and i==5):
  for start,span,H in ([(3/26,20/26,(.80/[.611,.633,.574,.54,.596,.525,.63][i] if os.getenv('TASK')!='glb' else 0.))] if jumping else [(.18,.24,.173),(.51,.29,.27)]):
   f=max(0,min(1,(u-start)/span))
   leap+=sin(pi*f);lift+=4*H*f*(1-f);tuck+=pulse(u,start-.084,.061)+pulse(u,start+span+.067,.062)
 air=(6 if walk else 0)+(6 if run else 0)+leap*5+windup*10-hit*17
 bounce=.019*(1-cos(2*tick)) if walk else .0
 drop=-.060-.013*breath+bounce-.254*crouch-.05*guard-.068*hit-.12*tuck
 if run:drop+=.076*b*b
 turn(r,'Raiz',v=(0,0,lift))
 turn(r,'Cadera',v=(0,.095*crouch+.033*tuck,drop))
 swing=8*b if walk else 1.7*b
 yaw=-4+swing+22*windup-40*hit+9*guard
 lean=3-.94*breath+14*run+walk*3+13*crouch+7*guard-7*windup+11*hit+13*tuck+6*leap
 bank=1.5*b-3*leap-8*windup+6*hit
 hx=-lean*.77-1.4+1.5*m;hy=-3-b;hz=9-yaw*.58+3*b
 if salute:
  if i==0:bank+=5*show;hy+=7*show;hz-=11*show
  if i==1:hy-=7*show;hx+=7*show*sin(2*tick)
  if i==2:hx+=13*show;hy+=12*show;lean+=4*show
  if i==3:hy+=10*show;hz+=14*show
  if i==4:hz+=33*show*(1-2*smooth((u-.327)/.27));lean+=5*show
  if i==6:lean+=20*show;hx+=6*show;hz-=9*show
 lo=rot(lean*.44,bank*.37,yaw*.41)
 hi=rot(lean*.56,bank*.63,yaw*.59)
 turn(r,'Lumbar',R=lo);turn(r,'Pecho',R=hi)
 turn(r,'Cuello',hx*.36,hy*.25,hz*.27)
 turn(r,'Cabeza',hx*.64,hy*.75,hz*.73)
 turn(r,'Pompón',-hx*.6+7*m,-hy*.6+6*b)
 turn(r,'Lucero',hx*.45+9*m,-hy+15*b)
 turn(r,'Lazo',-m*8,-5*b,-air*1.5-b*8)
 turn(r,'LazoPunta',8*b,10*m,-air-13*sin(2*tick-.89))
 turn(r,'Capa',-2+2*m+air*.6)
 turn(r,'Fleco',2*b-air*.38,4*m+3*hit,-4*b)
 turn(r,'Melena',2.9*m+air*.12,1.77*b)
 turn(r,'Barba',2*b)
 for k,name in enumerate(['Cola','Cola2','Cola3','Cola4']):
  turn(r,name,2.8*sin(2*tick-k*.6),(-5 if k==0 else -1)+5.4*sin(tick-k*.69)+crouch*-3.2,4*sin(tick-.48*k)+1.6*walk)
 for g in [-1,1]:
  sf=side(g)
  blink=0 if i==2 else (pulse(u,.5,.023) if mode in [0,8] else pulse(u,.698,.025) if salute else 0)
  if i in (3,6) and g==1 and salute:blink=max(blink,ramp(u,.36,.45,.55,.609))
  turn(r,'Ojo'+sf,wide=max(.065,1-blink))
  turn(r,'Ceja'+sf,0,-g*(windup*7+guard*7+5*hit+show*-5),v=(0,0,.009*b-.023*guard-.028*hit))
  jig=sin(tick*2+.9*g)
  turn(r,'Oreja'+sf,air*.61+jig*3+7*leap,g*(3*b+3*leap+4*hit))
  turn(r,'OrejaPunta'+sf,7*jig+air*.45,g*(5*sin(tick-.5)+4*tuck))
  turn(r,'Mejilla'+sf,6*jig,g*(6*sin(tick-.63*g)+.32*air),g*air*.39)
  turn(r,'Patilla'+sf,3*jig+air*.35,g*(6*m+4*hit),3*b)
  # Desfase de media vuelta, recuperación con pie levantado y apoyo plantígrado.
  phase=g*b;sw=max(0,g*c) if walk else 0
  h=.0;front=.087*g;lateral=.109
  if walk:
   front=phase*(.364 if run else .208 if mode==1 else .174)
   h=(.222 if run else .134)*sw**1.25
   lateral=.055
  if mode in [4,8,9]:
   front=front+.095*crouch
   lateral+=.057*crouch
  front+=.106*guard*g+.158*hit*g
  h+=leap*(.262-.125*g);front+=leap*g*.324
  leg(r,g,drop,front-.095*crouch-.033*tuck,h,lateral,sw*10+leap*11)
  # Muñecas y antebrazos independientes. El eje del objeto sigue la mano durante el ataque.
  upper=-6+phase*(37 if run else 24 if walk else 2)-17*crouch
  fan=9+1.3*breath+g*2+leap*25
  twist=0;lower=-18-(23 if run else 4 if walk else 0);flex=-3
  if g>0:
   upper-=18*guard;fan+=9*guard+32*windup+9*hit
   upper+=31*windup-48*hit;lower+=11*windup+6*hit-20*guard;twist=-18*hit
   if i in [1,3,4]:fan+=6
   if i==3:lower-=7;fan+=5*crouch
   if salute:fan+=15*show
  else:
   upper-=21*guard+24*windup;lower-=46*guard+18*windup;upper+=32*hit;fan+=16*hit
   if salute and i in (0,3,5):
    fan+=show*55;flex-=show*15;lower-=28*show
   elif salute and i==1:upper-=36*show;lower-=61*show
   elif salute and i in (4,6):fan+=20*show;upper-=21*show
  collar=rot(0,-g*(2+leap*5),-g*3*hit)
  ar=rot(upper,-g*fan,twist);fore=rot(lower,0,0);palm=rot(flex,0,0)
  turn(r,'Clavicula'+sf,R=collar);turn(r,'Brazo'+sf,R=ar);turn(r,'Antebrazo'+sf,R=fore);turn(r,'Mano'+sf,R=palm)
  turn(r,'Dedos'+sf,-8-12*guard-13*windup-9*hit)
  if g==1:
   grip=lo@hi@collar@ar@fore@palm
   target=rot(4+4*b+(16 if run else 0)-30*windup+65*hit,5+5*m+17*windup+15*hit+12*guard,6-27*hit)
   if i in (3,4):target=target@rot(16*crouch+19*run+12*walk+14*leap,7)
   if i==2:target=rot(0,0,-5-20*guard+11*hit)
   turn(r,'Equipo.I',R=grip.transposed()@target)
niveles=json.load(open('baseAltura.json'))
def clip(r,i,mode):
 n=periods[mode];act=B.actions.new(names[i]+' | '+modes[mode])
 act.use_fake_user=True;r.animation_data_create().action=act
 prev={}
 for f in range(n+1):
  pose(r,i,f/n if f!=n or mode in (4,14) else 0,mode)
  cor=niveles[i]['correction'][sum(periods[:mode])+mode+f] if mode<17 and mode!=6 and mode!=10 and len(niveles[i]['correction'])<sum(periods)+len(periods) else (niveles[i]['correction'][sum(periods[:mode])+mode+f] if len(niveles[i]['correction'])>=sum(periods)+len(periods) else 0.)
  if mode not in (1,2,7,8,9,16,25):r.pose.bones['Raiz'].location.z+=cor
  for j in r.pose.bones:
   if j.name.startswith('Fibra') and f%6!=0 and f!=n:continue
   q=j.rotation_quaternion.copy()
   if j.name in prev and q.dot(prev[j.name])<0:q.negate();j.rotation_quaternion=q
   prev[j.name]=q
   j.keyframe_insert(data_path='rotation_quaternion',frame=f+1,group=j.name)
   if j.name.startswith(('Raiz','Cadera','Ceja','Cerrojo','Cargador')):j.keyframe_insert(data_path='location',frame=f+1,group=j.name)
   if j.name.startswith(('Ojo','Culata','Sutura','Equipo','Aleta')):j.keyframe_insert(data_path='scale',frame=f+1,group=j.name)
 for ch in act.fcurves:
  for k in ch.keyframe_points:k.interpolation='LINEAR'
 return act
def clips(r,i):return [clip(r,i,m)for m in range(len(modes))]
