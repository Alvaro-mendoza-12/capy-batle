# Posturas con pivote en la cadera y gestos de invocación asimétricos.
modes.extend(['Tendido','Reptar'])
periods.extend([42,36])
antesInvocar=pose
def pose(r,i,u,mode):
 antesInvocar(r,i,u,0 if mode>=61 else mode)
 if mode==10:
  # Un movimiento distinto para cada silueta, con golpe en el 43 %.
  inhale=ramp(u,.015,.24,.29,.43)
  hit=ramp(u,.29,.435,.492,.73)
  follow=ramp(u,.449,.605,.672,.967)
  wave=sin(pi*u)**2
  lift=[.52,.772,.21,.61,.39,.72,.29][i]
  env=[ramp(u,.12,.4,.45,.68),ramp(u,.058,.267,.279,.442),ramp(u,.22,.4,.46,.755),ramp(u,.062,.28,.52,.91),ramp(u,.165,.343,.396,.57),ramp(u,.04,.352,.47,.82),ramp(u,.13,.29,.32,.465)][i]
  spin0=[-45,18,-26,47,-64,40,57][i];spin1=[39,-14,22,-27,17,-52,-46][i]
  rz=spin0*inhale+spin1*hit+spin1*.53*follow
  if i in (0,5):rz+=(-1 if i==0 else 1)*360*smooth((u-.06)/.427)
  turn(r,'Raiz',0,0,rz,v=(0,.087*inhale-.14*hit,lift*env))
  flex=[-6,22,-14,-8,12,-18,16][i]
  turn(r,'Lumbar',-flex*.49*inhale+flex*hit+5*follow,6*inhale-8*hit,-.16*spin0*inhale)
  turn(r,'Pecho',-6*inhale+hit*(14 if i in (1,6) else -6),7*wave,-.49*spin1*hit)
  turn(r,'Cabeza',5*inhale-.6*flex*hit+3*follow,-5*wave,-.34*spin0*inhale-.41*spin1*hit)
  for g in [-1,1]:
   primary=g==[1,1,-1,1,-1,1,-1][i];sf=side(g)
   high=([-118,-159,-61,-128,-104,-137,-166] if primary else [-61,-141,-72,-34,-68,-37,-48])[i]
   release=([-69,-29,-140,-102,-85,-55,-52] if primary else [-111,-47,-126,-102,-72,-138,-74])[i]
   turn(r,'Brazo'+sf,-16+(high+16)*inhale+(release+16)*hit+(release*.54+9)*follow,-g*(14+wave*(43 if i in (0,2,3,5) else 18)),g*(18*inhale-24*hit))
   turn(r,'Antebrazo'+sf,-22-43*inhale+13*hit-6*follow,0,g*(19*inhale+9*follow))
   turn(r,'Mano'+sf,-26*inhale+11*hit+9*follow,g*10*hit,0)
   if i in (1,3,5) and g==1:
    turn(r,'Pierna'+sf,-41*env,-17*env);turn(r,'Rodilla'+sf,81*env)
   turn(r,'Faldon'+sf,-11-26*hit-28*follow,g*24*wave,g*13*hit)
 if mode in (8,9):
  phase=tau*u;w=float(mode==9)
  drop=-.362+.029*cos(2*phase)*w+.012*sin(phase)
  turn(r,'Raiz');turn(r,'Cadera',v=(.027*sin(phase)*w,.069,drop))
  turn(r,'Lumbar',18,0,3*cos(phase)*w);turn(r,'Pecho',-16);turn(r,'Cabeza',-5)
  for g in [-1,1]:
   sf=side(g);k=u if g>0 else (u+.5)%1;xx,h,q=curva(k,.536)
   pisar(r,g,V((g*.119,-.12*g-.182*w*xx,-.796-drop+.086*w*h)),4*w*h)
   turn(r,'Brazo'+sf,-41-17*g*w*sin(phase),-g*26);turn(r,'Antebrazo'+sf,-46)
   turn(r,'Faldon'+sf,-36,g*31,-7*g)
 if mode in (61,62):
  a=tau*u;w=float(mode==62);lift=sin(a)*.012+w*.023*sin(2*a)
  turn(r,'Raiz');turn(r,'Cadera',78,0,4*sin(a)*w,v=(.045*cos(a)*w,.204,-.668+lift))
  turn(r,'Lumbar',-6,3*w*sin(a),0)
  turn(r,'Pecho',-66,-2*w*sin(a),0)
  turn(r,'Cuello',-7);turn(r,'Cabeza',-5-1.4*cos(a),0,-4*w*sin(a))
  for g in [-1,1]:
   sf=side(g);t=.5+.5*g*sin(a);k=g*cos(a)
   turn(r,'Pierna'+sf,-6-10*t*w,-g*(17+17*t*w),0)
   turn(r,'Rodilla'+sf,15+29*w*t);turn(r,'Bota'+sf,-25)
   turn(r,'Brazo'+sf,-45-27*w*k,-31*g,4*g)
   turn(r,'Antebrazo'+sf,-71+23*w*k,0,-g*21)
   turn(r,'Mano'+sf,23)
   turn(r,'Faldon'+sf,-9,g*21);turn(r,'Cola'+sf,-11)
# Nova · Anticipación con apoyo, liberación, compresión al aterrizar y rebote.
# El cuerpo usa la curva de carga del ataque, el pelo y las cintas la siguen con retraso.
posePrisma=pose
def pose(r,i,u,mode):
 if mode!=10:return posePrisma(r,i,u,mode)
 a=[.22,.258,.30,.259,.27,.214,.29][i]
 t=np.interp(u,[0,a,.341,.45,.51,.67,.82,1.],[0,.234,.312,.442,.493,.575,.742,1.])
 posePrisma(r,i,float(t),mode)
 def extra(n,x,y,z):
  h=r.pose.bones.get(n)
  if h is not None:
   m=h.bone.matrix_local.to_3x3()
   h.rotation_quaternion=(m.transposed()@rot(x,y,z)@m).to_quaternion()@h.rotation_quaternion
 F=sin(pi*u)**2
 sg=[1,1,-1,1,-1,1,-1][i]
 pre=ramp(u,.01,.124,.136,.24)
 reach=ramp(u,.125,a,.31,.443)
 end=[.62,.45,.68,.72,.49,.72,.5][i]
 take=[.139,.122,.24,.178,.24,.124,.173][i]
 sky=max(0.,min(1.,(u-take)/(end-take)))
 airborne=sin(pi*sky)**2
 z=[.90,1.18,.37,.78,.5,1.33,.56][i]*airborne
 settle=ramp(u,end-.072,end+.047,end+.073,end+.252)
 land=ramp(u,.362,.449,.493,.622)
 whip=ramp(u,.425,.51,.553,.72)
 recoil=ramp(u,.563,.668,.704,.913)
 turn0=[-1,0,0,0,0,1,0][i]
 twist=360*turn0*smooth(sky/.822)
 theta=[-48,17,-24,41,-59,37,71][i]*reach+[31,-8,18,-29,28,-41,-57][i]*(land+.64*whip+.46*recoil)
 turn(r,'Raiz',0,0,twist+theta,v=(sg*.052*airborne,-[.22,.21,.08,.22,.21,.31,.23][i]*land+.083*reach,z))
 drop=-.146*pre-.201*settle-.058*F
 sway=sg*(-.069*reach+.063*whip)
 turn(r,'Cadera',v=(sway,0,drop))
 extra('Lumbar',13*pre+10*settle-4*recoil,-7*sg*reach,8*sg*whip)
 extra('Pecho',-9*reach+6*whip,2*recoil,sg*(9*reach-12*land))
 extra('Cabeza',-7*pre-9*settle+7*whip,3*reach,-sg*(9*reach-6*land))
 for g in [-1,1]:
  name=side(g);master=g==sg
  h=(.238 if master else .094)*airborne
  step=(.167+.03*master)*F
  pisar(r,g,V((.127*g*F-sway,g*sg*(step-.21*airborne),-.796-drop+h)),(-16 if master else 25)*airborne,-12*airborne,6*g*airborne)
  extra('Clavicula'+name,-7*reach+8*whip,g*(9*reach-5*whip),g*(-6*reach+11*land))
  extra('Brazo'+name,10*pre-9*reach+([19,30,-22,-6,14,22,16][i] if master else 6)*whip-14*recoil,-g*16*whip,g*(8*reach-12*whip))
  extra('Antebrazo'+name,-21*reach+11*land-22*whip+7*recoil,g*7*whip,g*13*recoil)
  extra('Mano'+name,10*reach-22*land+24*whip-17*recoil,14*g*reach,0)
  extra('Oreja'+name,11*pre-21*reach+17*whip-13*recoil,-5*g*whip,0)
  extra('Mejilla'+name,6*pre+10*whip,g*(4*reach-11*land),-g*4*recoil)
  extra('Ribete'+name,23*reach-34*whip+17*recoil,18*g*whip,-7*g*recoil)
 for j,n in enumerate(['Lazo','LazoPunta','LazoLibre']):
  extra(n,F*(15*sin(19*u-j*.7)-12*whip),21*airborne-11*recoil,13*F*cos(22*u-.8*j))
# Lila · el bastón sale de la palma, se alza en el costado y gira hacia el blanco.
poseNova=pose
def pose(r,i,u,mode):
 poseNova(r,i,u,mode)
 if i!=3 or mode!=10:return
 open0=ramp(u,.01,.185,.342,.452)
 draw=ramp(u,.09,.3,.322,.437)
 push=ramp(u,.324,.446,.511,.799)
 drift=ramp(u,.46,.56,.606,.835)
 land=ramp(u,.619,.736,.785,.98)
 f=sin(pi*u)**2
 up0=sin(pi*min(1.,max(0.,(u-.125)/.612)))**2
 pre=ramp(u,0.,.115,.128,.211)
 turn(r,'Raiz',0,0,14*draw-16*push+6*drift,v=(.021*f,.043*draw-.118*push,.91*up0))
 dip=-.06-.099*pre-.168*land
 turn(r,'Cadera',v=(-.035*draw,0,dip))
 turn(r,'Lumbar',-9*draw+10*push+7*land,-3*draw,2*draw-8*push)
 turn(r,'Pecho',-4*draw+6*push-10*drift,3*draw-3*push,-3*draw+5*drift)
 turn(r,'Cuello',-9*push)
 turn(r,'Cabeza',6*pre+4*draw-6*push-6*land,-7*draw+4*push,6*draw+10*push)
 for g in [-1,1]:
  sf=side(g);a=g==1
  turn(r,'Clavicula'+sf,-5*draw,(-6*draw-2*push)*g,(4*open0-11*push)*g)
  turn(r,'Brazo'+sf,-15+(-49*draw-58*push-10*drift if a else 20*draw-61*push+27*drift),-g*(12+(42 if a else 56)*open0+(5 if a else 17)*push+6*drift),g*(3*draw-4*push))
  turn(r,'Antebrazo'+sf,-23+(-38*draw+14*push-10*drift if a else 18*draw-6*push),g*5*push,0)
  turn(r,'Mano'+sf,-17*draw+14*push+6*drift,7*g*f,4*drift)
  pisar(r,g,V((g*.109*f+.035*draw,g*(.163*f-.39*up0),-.796-dip+(.32 if a else .041)*up0)),(-18 if a else 21)*up0,-14*up0,6*g*up0)
  turn(r,'Faldon'+sf,-9-31*up0-18*drift,g*23*f,g*9*push)
