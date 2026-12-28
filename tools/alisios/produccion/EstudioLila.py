# Escenario de edición con las claves originales de la maga y fotogramas de malla de Godot.
from math import atan
assert len(rig.pose.bones)==360
for ob in list(rig.children):
 if '  |  42 ' in ob.name or '  |  49 ' in ob.name:B.objects.remove(ob,do_unlink=True)
rig.scale=(.54,)*3;rig.show_in_front=False;rig.hide_render=True
rig['Especial']='Corona del ocaso'
act.name='Lila | Corona del ocaso'
for fc in act.fcurves:
 for key in fc.keyframe_points:key.co[0]=1.+(key.co[0]-1.)*1.25
 fc.update()
exec(Path('Escenas.py').read_text().split("with open('assets/poderes.bin'")[0])
s.name='Lila  ·  Corona del ocaso'
s.render.fps=24;s.frame_start=1;s.frame_end=78
s.render.resolution_x=1920;s.render.resolution_y=1080
s.render.use_persistent_data=False;s.render.image_settings.color_mode='RGB'
s.cycles.max_bounces=2;s.cycles.transparent_max_bounces=52;s.cycles.samples=36
s.cycles.sample_clamp_indirect=1.2
s.world.color=(.006,.009,.023)
s.view_settings.view_transform='Standard';s.view_settings.look='Medium High Contrast'
s.use_nodes=True
tree=s.node_tree
glow=tree.nodes.new('CompositorNodeGlare');glow.glare_type='FOG_GLOW';glow.threshold=.83;glow.quality='HIGH';glow.size=7;glow.location=(56,30)
tree.nodes.get('Render Layers').location=(-320,20)
tree.nodes.get('Composite').location=(397,15)
tree.links.new(tree.nodes.get('Render Layers').outputs[0],glow.inputs[0]);tree.links.new(glow.outputs[0],tree.nodes.get('Composite').inputs[0])
material.cycles.emission_sampling='NONE'
em.inputs[1].default_value=1.38
fx=coll('02   Corona  /  72 mallas animadas')
rig.users_collection[0].name='01   Lila  /  personaje y esqueleto'
with open('assets/Lila.bin','rb') as stream:
 for k in range(72):frameobj(3,k,fx,stream)
 assert not stream.read(1)
for ob in fx.objects:
 ob.visible_diffuse=False;ob.visible_glossy=False;ob.visible_shadow=False
mesh=D.meshes.new('Suelo')
mesh.from_pydata([(-110,-110,0),(110,-110,0),(110,110,0),(-110,110,0)],[],[(0,1,2,3)])
floor.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.34
mesh.materials.append(floor);put('Baldosa de obsidiana',mesh,s.collection)
light('Rostro',(2.4,-4.,4.8),315,3.4,'ffddb8',(0,0,1.2))
light('Silueta',(-2.5,1.,3.1),347,2.2,'c086ff',(0,0,1.3))
light('Contraluz',(1.2,2.,4.8),192,2.,'92a8ff',(0,0,1.4))
for pos,col,steps in [((-.28,-.56,1.94),'ff3968',[(1,0),(9,59),(16,81),(19,153),(24,4),(30,0)]),((0,-6.,2.18),'ff8430',[(1,0),(18,0),(19,914),(29,224),(40,355),(44,1730),(51,2300),(58,1440),(67,261),(74,0)])]:
 data=D.lights.new('Encendido','POINT');data.color=rgb(col);data.shadow_soft_size=1.;data.use_shadow=False
 lamp=put('Energía reflejada',data,s.collection);lamp.location=pos
 for k,val in steps:
  data.energy=val;data.keyframe_insert('energy',frame=k)
cam=camera();cam.name='Cámara  /  tres planos';cam.data.lens=25.
for k in range(78):
 if k<19:
  ang=-.83+.069*k;cy=-.09;cz=.96+.329*smooth(k/14.);dist=3.44+.73*smooth(k/11.);alt=.21-.015*k
 elif k<27:
  ang=-.845-.021*(k-19);cy=-2.59;cz=1.74;dist=7.51+.22*(k-19);alt=.22
 else:
  ang=-.63+.012*(k-27);cy=-6.;cz=2.82-.61*smooth((k-49.)/22.)
  alt=.43-.32*smooth((k-27)/18.)+.29*smooth((k-52)/19.)
  dist=10.97+2.47*smooth((k-44.)/9.)-1.31*smooth((k-58)/14.)
 cam.location=(sin(ang)*dist,cy-cos(ang)*dist,cz+dist*alt)
 point(cam,(0,cy,cz))
 cam.keyframe_insert('location',frame=k+1);cam.keyframe_insert('rotation_euler',frame=k+1)
for fc in cam.animation_data.action.fcurves:
 for key in fc.keyframe_points:key.interpolation='LINEAR'
for k,label0 in [(1,'Ascenso'),(7,'Mirada'),(12,'Rubí'),(19,'Disparo'),(28,'Sellos'),(39,'Columna'),(44,'Impacto'),(60,'Rescoldos'),(73,'Reposo')]:s.timeline_markers.new(label0,frame=k)
ed=s.sequence_editor_create()
snd=ed.sequences.new_sound('Corona del ocaso',str(Path('isla/sonido/p3.wav').absolute()),1,1)
snd.volume=.79;snd.sound.pack();assert snd.sound.packed_file
s.render.use_sequencer=False
txt=D.texts.new('Guía de edición')
txt.write('Lila   /   Corona del ocaso\nLa acción de Lila contiene las articulaciones, las guías del pelaje y la caída.\nLos efectos son 72 mallas en espacio 3D con un atributo de color llamado Iris.\nAjusta el material compartido para cambiar su brillo. Los destellos se orientan a la cámara de esta escena.\nPara transformar todo el gesto, vuelve a generar los efectos desde el código del paquete.\nEl visor sólido permite editar las mallas. F12 muestra la luz y el color.\n')
for ar in b.context.screen.areas:
 if ar.type=='VIEW_3D':
  ar.spaces.active.region_3d.view_perspective='CAMERA'
  ar.spaces.active.overlay.show_overlays=False
  ar.spaces.active.shading.color_type='VERTEX'
s.render.filepath='//Corona_'
b.context.preferences.filepaths.save_version=0
s.frame_set(12)
b.ops.wm.save_as_mainfile(filepath=str(Path('salida/Lila_Corona.blend').absolute()),compress=True)
print('OK · Lila, 360 huesos, 72 mallas con sonido',flush=True)
