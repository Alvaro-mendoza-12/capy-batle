# Ejecutar en Blender con la escena maestra ya abierta.
import bpy as b, numpy as np,os,math,struct
from pathlib import Path
from mathutils import Vector
D=b.data
master=b.context.scene
names=['Bruna','Rolo','Numa','Lila','Kiro','Yuna','Taro']
titles=['Ciclón de agua','Falla de magma','Cúpula de hielo','Nova de eclipse','Lluvia de espinas','Cometa doble','Garfio abisal']
pigment=[(.068,.92,1.),(1.,.12,.02),(.29,.61,1.),(.52,.06,1.),(.39,.94,.09),(1.,.19,.44),(1.,.5,.03)]
material=D.materials.new('Luz elemental · tinta y cobertura');material.use_nodes=True
material.surface_render_method='BLENDED'
nodes=material.node_tree.nodes;nodes.clear()
pal=nodes.new('ShaderNodeVertexColor');pal.layer_name='Iris';pal.location=(-525,65)
em=nodes.new('ShaderNodeEmission');em.inputs[1].default_value=1.47;em.location=(-274,106)
veil=nodes.new('ShaderNodeBsdfTransparent');veil.location=(-278,-75)
com=nodes.new('ShaderNodeMixShader');com.location=(46,73)
dest=nodes.new('ShaderNodeOutputMaterial');dest.location=(260,80)
for out,pin in [(pal.outputs[0],em.inputs[0]),(pal.outputs[1],com.inputs[0]),(veil.outputs[0],com.inputs[1]),(em.outputs[0],com.inputs[2]),(com.outputs[0],dest.inputs[0])]:material.node_tree.links.new(out,pin)
floor=D.materials.new('Plataforma · noche');floor.use_nodes=True
floor.diffuse_color=(.03,.068,.135,1);floor.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=floor.diffuse_color
def put(name,obj,coll):
 ob=D.objects.new(name,obj);coll.objects.link(ob);return ob
def focus(ob,q):ob.rotation_euler=(Vector(q)-ob.location).to_track_quat('-Z','Y').to_euler()
def keys(ob,k):
 for frame,on in [(0,True),(k+1,False),(k+2,True)]:
  ob.hide_render=on;ob.hide_viewport=on
  for p in ('hide_viewport','hide_render'):ob.keyframe_insert(data_path=p,frame=frame)
def frameobj(id,k,fx,f):
 n=struct.unpack('<I',f.read(4))[0]
 xyz=np.frombuffer(f.read(n*12),'f').reshape(n,3)
 rgba=np.frombuffer(f.read(n*16),'f').reshape(n,4).copy()
 coords=xyz[:,[0,2,1]].copy();coords[:,0]*=-1.
 name='%s · VFX %02d'%(names[id],k+1)
 m=D.meshes.new(name);m.vertices.add(n);m.vertices.foreach_set('co',coords.ravel())
 m.loops.add(n);m.loops.foreach_set('vertex_index',np.arange(n,dtype='i'))
 m.polygons.add(n//3);m.polygons.foreach_set('loop_start',np.arange(0,n,3,dtype='i'))
 m.update(calc_edges=True)
 rgba[:,:3]=np.power(np.clip(rgba[:,:3],0,1),2.1)
 attr=m.color_attributes.new('Iris','BYTE_COLOR','CORNER')
 attr.data.foreach_set('color',rgba.ravel())
 m.materials.append(material);ob=put(name,m,fx)
 keys(ob,k)
with open('assets/poderes.bin','rb') as f:
 for i,n in enumerate(names):
  s=D.scenes.new('%02d  ·  '%(i+1)+n+'  /  '+titles[i]);s.world=D.worlds.new('Azul · '+n);s.world.color=(.007,.019,.054)
  s.render.fps=24;s.frame_start=1;s.frame_end=78;s.render.resolution_x=1600;s.render.resolution_y=900;s.render.resolution_percentage=100
  s.render.engine='CYCLES';s.cycles.samples=36;s.cycles.use_denoising=False;s.cycles.transparent_max_bounces=26
  s.view_settings.view_transform='AgX'
  s.use_nodes=True;tree=s.node_tree;tree.nodes.get('Render Layers').scene=s;glow=tree.nodes.new('CompositorNodeGlare');glow.glare_type='FOG_GLOW';glow.threshold=.96;glow.quality='HIGH';glow.size=7
  tree.links.new(tree.nodes.get('Render Layers').outputs[0],glow.inputs[0]);tree.links.new(glow.outputs[0],tree.nodes.get('Composite').inputs[0])
  fx=D.collections.new(n+' · Efectos por fotograma');s.collection.children.link(fx)
  model=D.collections.new(n+' · Especial');s.collection.children.link(model)
  rig=D.objects[n];clone=rig.copy();clone.name=n+' · Invocación';model.objects.link(clone)
  clone.location=(0.,0.,0.);clone.rotation_euler=(0.,0.,0.)
  clone.scale=([.611,.633,.574,.54,.596,.525,.63][i],)*3
  clone.animation_data.action=D.actions[n+' | Especial']
  act=clone.animation_data.action
  for fc in act.fcurves:
   for kp in fc.keyframe_points:kp.co[0]=1.+(kp.co[0]-1.)*1.25
   fc.update()
  for child in rig.children:
   if child.animation_data and len(child.animation_data.drivers)>0:continue
   ob=child.copy();ob.parent=clone
   for mod in ob.modifiers:
    if mod.type=='ARMATURE':mod.object=clone
   model.objects.link(ob)
  mesh=D.meshes.new('Foro');mesh.from_pydata([(-50,-50,0),(50,-50,0),(50,50,0),(-50,50,0)],[],[(0,1,2,3)])
  mesh.materials.append(floor);put('Piso · '+n,mesh,s.collection)
  for j,(loc,energy,col) in enumerate([((2,-4,5),710,(1.,.74,.50)),((-3,-2,4),490,(.49,.73,1.)),((1,2,4),740,pigment[i])]):
   data=D.lights.new(n+' · foco','AREA');data.energy=energy;data.color=col;data.size=3.
   a=put(n+' · luz',data,s.collection);a.location=loc;focus(a,(0,0,1))
  data=D.lights.new(n+' · pulso','POINT');data.color=pigment[i];data.shadow_soft_size=1.
  a=put(n+' · expansión',data,s.collection);a.location=(.25,-1 if i<3 else -4.7,1.61)
  frame_b=19+round(54*[.548,.428,.579,.636,.564,.59,.51][i])
  for k,v in [(1,2),(15,95),(20,624),(30,103),(frame_b-2,51),(frame_b+2,890),(frame_b+7,189),(72,0)]:
   data.energy=v;data.keyframe_insert('energy',frame=k)
  cam=put('Órbita · '+n,D.cameras.new(n),s.collection);cam.data.lens=36;s.camera=cam
  y0=-.16 if i<3 else -4.5
  ang0=[-1.12,1.26,-.99,.36,-1.24,.36,1.33][i]
  ang1=[.28,-.18,.51,.47,-.58,-.27,.44][i]
  altura=[4.1,6.8,4.9,4.1,6.45,3.1,5.18][i]
  for k,ang,dist,h,cy,cz in [(1,.92,4.15,1.3,-.2,1.06),(13,1.18,3.64,1.49,-.38,1.32),(22,ang0,10.23,altura,y0,1.65),(41,.7*ang0+.3*ang1,10.61,altura*.91,y0,1.58),(61,ang1,10.2,altura*.79,y0,1.41),(77,ang1,6.43,2.29,-.56,.99)]:
   cam.location=(math.sin(ang)*dist,cy-math.cos(ang)*dist,h);focus(cam,(0,cy,cz))
   cam.keyframe_insert('location',frame=k);cam.keyframe_insert('rotation_euler',frame=k)
  cam.data.lens=32
  for k,l in [(1,'Invocación'),(19,'Impacto'),(32,'Despliegue'),(frame_b,'Ruptura'),(63,'Estela'),(73,'Reposo')]:s.timeline_markers.new(l,frame=k)
  for k in range(72):frameobj(i,k,fx,f)
  b.context.window.scene=s
  b.context.view_layer.update()
  for k in [1,8,16,19,36,45,55,64,72,76]:
   s.frame_set(k);dg=b.context.evaluated_depsgraph_get();cnt=len([ob for ob in fx.objects if not ob.evaluated_get(dg).hide_render]);assert cnt==int(k<73),(k,cnt)
  s.frame_set(frame_b+3)
  print(n,len(fx.objects),'fases de geometría',len(model.objects),'objetos',flush=True)
 assert not f.read(1)
master.cycles.use_denoising=False
b.context.window.scene=master
D.texts['LEEME · Alisios'].write('\nEl selector de escenas contiene la armería y siete tomas individuales. En cada toma, fotogramas 1 a 78, pulsa Espacio para reproducir. Usa F12 para ver las transparencias, la luz y el resplandor. La malla de cada fase es editable por separado en la colección Efectos por fotograma. El motor la vuelve a calcular en tiempo real desde Elementos.gd.\n')
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(Path("salida/Nova_Estudio.blend").absolute()),compress=True)
