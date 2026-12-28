config();s.render.fps=24
task=os.getenv('TASK','test')
ids=[int(j) for j in os.getenv('I','0,1,2,3,4,5,6').split(',')]
def lights():
 s.world.color=(.27,.36,.57)
 light('Softbox',(-3.6,-4.3,5.9),656,4.1,'ffe1bf',(0,0,1.57))
 light('Resplandor',(4,-3,3.8),345,2.8,'aaddff',(0,0,1.44))
 light('Halo',(2,2.9,4.8),1020,2.6,'ffe2ad',(0,0,1.68))
 light('Perfil',(-2.8,2,3),545,2,'77deff',(0,0,1.33))
def snap(f):
 s.render.filepath=str(Path(f+'.png').absolute());bpy.ops.render.render(write_still=True)
def frame(i,a,w=4.21):
 x=.23 if i in [0,1,3,5,6] else .106
 z=[1.54,1.49,1.613,1.74,1.556,1.765,1.545][i]
 cam.data.ortho_scale=w;cam.location=(x,-8,z+1.07);point(cam,(x,0,z))
if task=='test':
 lights();cam=camera();cam.data.type='ORTHO'
 for i in ids:
  r=build(i);a=float(os.getenv('A','-17'))
  pose(r,i,.3,0);r.rotation_euler.z=rad(a);frame(i,a)
  snap('prev/'+os.getenv('P','p')+str(i));cur.hide_render=True
if task=='poses':
 lights();cam=camera();cam.data.type='ORTHO'
 for i in ids:
  r=build(i)
  for j,(mode,t) in enumerate([(2,.75),(4,1),(5,.29),(6,.44),(7,.48),(3,.41)]):
   a=-32 if j!=3 else 25
   pose(r,i,t,mode);r.rotation_euler.z=rad(a);frame(i,a,4.32)
   snap('prev/h%d%d'%(j,i))
  cur.hide_render=True
def performance(r,i,f):
 # 3,5 segundos. Arranque en guardia, carrera, ataque y recuperación.
 u=f/84
 if f<20:mode=5;t=f/48
 elif f<52:mode=2;t=(f-20)/16
 else:mode=6;t=(f-52)/32
 pose(r,i,t%1,mode)
 if f in range(20,27) or f in range(52,58) or f>77:
  q=[(b.rotation_quaternion.copy(),b.location.copy())for b in r.pose.bones]
  if f<27:pose(r,i,f/48,5);v=smooth((27-f)/7)
  elif f<58:pose(r,i,(f-20)/16,2);v=smooth((58-f)/6)
  else:pose(r,i,0,5);v=smooth((f-77)/7)
  for b,(ori,loc)in zip(r.pose.bones,q):
   b.rotation_quaternion=ori.slerp(b.rotation_quaternion,v)
   b.location=loc.lerp(b.location,v)
  r.pose.bones['Raiz'].location.z+=.011*4*v*(1-v)
 a=9+55*smooth((f-5)/31)-84*smooth((f-39)/28)+29*smooth((f-67)/17)
 return a
def compose(r,i,a,hero=False):
 z=[1.46,1.44,1.551,1.672,1.483,1.76,1.462][i]
 r.rotation_euler.z=rad(a)
 x=.315 if i in (0,1,3,5,6)else .208
 if not hero:x=.17+.21*sin(rad(a))+(.134 if i==1 else .036 if i in (0,6)else 0)
 w=[3.59,3.53,3.74,4.035,3.69,4.21,3.57][i]
 cam.data.ortho_scale=w if hero else w+.26
 cam.location=(x,-8,z+.864);point(cam,(x,0,z))
def check(r,fr):
 bpy.context.view_layer.update()
 graph=bpy.context.evaluated_depsgraph_get();cl=np.array(cam.matrix_world.inverted()@r.matrix_world)
 border=cam.data.ortho_scale/2
 worst=np.array([99.,99.,99.,99.,99.]);who=''
 for ob in r.children:
  o=ob.evaluated_get(graph);m=o.data
  c=np.empty(len(m.vertices)*3,dtype='f');m.vertices.foreach_get('co',c)
  c=c.reshape(-1,3);uv=c@cl[:2,:3].T+cl[:2,3]
  if c[:,2].min()<worst[4]:who=ob.name
  worst=np.minimum(worst,(*((border+uv.min(0))/(2*border)),*((border-uv.max(0))/(2*border)),c[:,2].min()))
 if worst[4]<-.006:print('SUELO',fr,who,round(worst[4],4),flush=True)
 return worst
if task in ('clip','bounds','hero'):
 lights();cam=camera();cam.data.type='ORTHO'
 s.render.film_transparent=True;s.render.image_settings.color_mode='RGBA';s.render.image_settings.compression=16
 for i in ids:
  r=build(i)
  if task=='hero':
   pose(r,i,[.27,.8,.29,.44,.15,.32,.34][i],[5,0,5,5,5,0,0][i])
   compose(r,i,[-8,11,-14,-7,-12,-12,-12][i],True)
   snap('placas/'+names[i]);cur.hide_render=True;continue
  borders=[]
  for fr in range(84):
   a=performance(r,i,fr);compose(r,i,a)
   if task=='bounds':borders.append(check(r,fr))
   else:
    file='film/f%04d'%(i*84+fr)
    if not Path(file+'.png').exists():snap(file)
  if borders:print('BORDE',names[i],np.round(np.min(borders,0),3),np.argmin(borders,0),flush=True)
  cur.hide_render=True
if task=='glb':
 os.environ['FUR']='0'
 exec(Path('Sombra.py').read_text())
 Path('modelos').mkdir(exist_ok=True)
 # Cada GLB solo debe heredar las 61 acciones del personaje.
 for i in ids:
  for a in B.actions:a.use_fake_user=False;B.actions.remove(a)
  rig=build(i);bake(rig);acts=clips(rig,i)
  rig.animation_data.action=acts[0]
  s.frame_start=1;s.frame_end=73;s.frame_set(1)
  for j,act in enumerate(acts):act.name=modes[j]
  rig['Nombre']=names[i];rig['Oficio']=jobs[i];rig['Gesto']=gestos[i]
  bpy.ops.object.select_all(action='DESELECT')
  for o in list(rig.children)+[rig]:o.select_set(True)
  bpy.context.view_layer.objects.active=rig
  if i==ids[0]:
   for m in mats:
    b=m.node_tree.nodes.get('Principled BSDF')
    for l in list(b.inputs['Emission Color'].links):m.node_tree.links.remove(l)
    b.inputs['Emission Strength'].default_value=0
  bpy.ops.export_scene.gltf(filepath=str(Path('modelos',names[i]+'.glb').absolute()),export_format='GLB',
   use_selection=True,export_skins=True,export_animations=True,export_animation_mode='ACTIONS',export_frame_range=False,export_anim_slide_to_zero=True,
   export_force_sampling=True,export_vertex_color='ACTIVE',export_extras=True,export_yup=True,export_def_bones=False,export_optimize_animation_size=False)
  rig.animation_data_clear()
  for o in list(rig.children)+[rig]:B.objects.remove(o,do_unlink=True)
if task in ('master','group'):lights();cam=camera();cam.data.type='ORTHO';exec(Path('Reparto.py').read_text())
if task=='rayos':
 cam=camera();cam.data.type='ORTHO';out=[]
 for i in ids:
  r=build(i)
  for f in range(84):
   a=performance(r,i,f);compose(r,i,a)
   bpy.context.view_layer.update()
   P=cam.matrix_world.inverted()@r.matrix_world
   def xy(point):
    q=P@point
    return [round(662*(.5+q.x/cam.data.ortho_scale),3),round(662*(.5-q.y/cam.data.ortho_scale),3)]
   seg=[]
   for bone_ in r.pose.bones:
    if bone_.name not in ('Raiz','Barba'):
     seg.append([bone_.name,xy(bone_.head),xy(bone_.tail)])
   out.append([i*84+f,seg])
  cur.hide_render=True
 Path('pruebas/rayos.json').write_text(json.dumps(out))
if task=='ocaso':
 os.environ['TASK']='master'
 rig=build(3)
 act=clip(rig,3,10)
 exec(Path('EstudioLila.py').read_text())
if task=='titanes':
 os.environ['TASK']='master'
 exec(Path('EstudioTitanes.py').read_text())
