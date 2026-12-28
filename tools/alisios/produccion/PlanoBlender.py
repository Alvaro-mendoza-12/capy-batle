assert len(rig.pose.bones)==360
for ob in list(rig.children):
 if '  |  42 ' in ob.name or '  |  49 ' in ob.name:B.objects.remove(ob,do_unlink=True)
rig.scale=([.611,.633,.574,.54,.596,.525,.63][IDX],)*3;rig.show_in_front=False;rig.hide_render=True
rig['Especial']=titulos[IDX]
act.name=names[IDX]+' | '+titulos[IDX]
for fc in act.fcurves:
 for key in fc.keyframe_points:key.co[0]=1.+(key.co[0]-1.)*1.25
 fc.update()
exec(Path('Escenas.py').read_text().split("with open('assets/poderes.bin'")[0])
s.name='%02d · '%(IDX+1)+names[IDX]+' / '+titulos[IDX]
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
fx=coll('02   '+titulos[IDX]+' / 72 mallas animadas')
rig.users_collection[0].name='01   '+names[IDX]+' / personaje y esqueleto'
for k in range(72):frameobj(IDX,k,fx,stream)
for ob in fx.objects:
 ob.visible_diffuse=False;ob.visible_glossy=False;ob.visible_shadow=False
mesh=D.meshes.new('Suelo')
mesh.from_pydata([(-110,-110,0),(110,-110,0),(110,110,0),(-110,110,0)],[],[(0,1,2,3)])
floor.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.34
mesh.materials.append(floor);put('Baldosa de obsidiana',mesh,s.collection)
light('Rostro',(2.4,-4.,4.8),315,3.4,'ffddb8',(0,0,1.2))
light('Silueta',(-2.5,1.,3.1),347,2.2,'c086ff',(0,0,1.3))
light('Contraluz',(1.2,2.,4.8),192,2.,'92a8ff',(0,0,1.4))
for pos,col,steps in [((-.28,-.56,1.94),colores[IDX],[(1,0),(9,59),(16,81),(19,153),(24,4),(30,0)]),((0,-6. if IDX>=3 else 0.,2.18),secundarios[IDX],[(1,0),(18,0),(19,914),(29,224),(40,355),(44,1730),(51,2300),(58,1440),(67,261),(74,0)])]:
 data=D.lights.new('Encendido','POINT');data.color=rgb(col);data.shadow_soft_size=1.;data.use_shadow=False
 lamp=put('Energía reflejada',data,s.collection);lamp.location=pos
 for k,val in steps:
  data.energy=val;data.keyframe_insert('energy',frame=k)
cam=camera();cam.name='Cámara  /  tres planos';cam.data.lens=24.
for k in range(78):
 ang,cy,cz,dist,alt=toma(IDX,k)
 cam.location=(sin(ang)*dist,cy-cos(ang)*dist,cz+dist*alt)
 point(cam,(0,cy,cz))
 cam.keyframe_insert('location',frame=k+1);cam.keyframe_insert('rotation_euler',frame=k+1)
for fc in cam.animation_data.action.fcurves:
 for key in fc.keyframe_points:key.interpolation='LINEAR'
for k,label0 in [(1,'Ascenso'),(7,'Mirada'),(12,'Preparación'),(19,'Lanzamiento'),(26,'Invocación'),(19+round(golpes[IDX]*54),'Impacto'),(62,'Disipación'),(73,'Reposo')]:s.timeline_markers.new(label0,frame=k)
ed=s.sequence_editor_create()
snd=ed.sequences.new_sound(titulos[IDX],str(Path('isla/sonido/p%d.wav'%IDX).absolute()),1,1)
snd.volume=.79;snd.sound.pack();assert snd.sound.packed_file
s.render.use_sequencer=False
