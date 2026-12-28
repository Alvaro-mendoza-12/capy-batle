from pathlib import Path
exec(Path('Forma.py').read_text())
exec(Path('Rostros.py').read_text())
exec(Path('Trajes.py').read_text())
B=bpy.data
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
names=['Bruna','Rolo','Numa','Lila','Kiro','Yuna','Taro']
jobs=['Cartógrafa','Mecánico','Montañista','Alquimista','Guardabosques','Mensajera','Buscatesoros']
pals=['ffbd42','ee612d','74ddec','ad7ae2','78cc7e','fe918f','fcba68']
def obj(name,data,pos=(0,0,0),g=None):
 o=B.objects.new(name,data);(g or s.collection).objects.link(o);o.location=pos;return o
def coll(name,parent=None):
 c=B.collections.new(name);(parent or s.collection).children.link(c);return c
def material(name,rough=.72,metal=0,emit=0):
 a=B.materials.new(name);a.use_nodes=True
 a.cycles.emission_sampling='NONE'
 n=a.node_tree.nodes;l=a.node_tree.links
 bs=n.get('Principled BSDF');v=n.new('ShaderNodeVertexColor');v.layer_name='Tinte';v.location=(-470,156)
 l.new(v.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 if emit:
  l.new(v.outputs[0],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=emit
 return a
mats=[material('Algodón y pelo',.75,0,.15),material('Latón',.283,.58,.118),material('Esmalte',.199,.217,.105),material('Destellos',.31,0,2.1),material('Fibras',.93,0,.34)]
mats.extend([material('Aleación',.27,.73,.019),material('Carcasa',.26,.37,.086),material('Pulso',.21,.09,2.54),material('Empuñadura',.63,.054,.01),material('Bisel',.24,.67,.17)])
def build(i):
 global cur
 name=names[i];cur=coll('%02d   %s    /    %s'%(i+1,name,jobs[i]))
 begin();base(i);look(i);upgrade(i);equipar(i)
 arm=B.armatures.new(name);rig=obj(name,arm,g=cur)
 bpy.context.view_layer.objects.active=rig;rig.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
 for b,(h,p,t)in bones.items():
  eb=arm.edit_bones.new(b);eb.head=h;eb.tail=t
  if p:eb.parent=arm.edit_bones[p]
 bpy.ops.object.mode_set(mode='OBJECT');rig.select_set(False);arm.display_type='STICK';arm.show_names=False
 if os.getenv("TASK") in ["master","group"]:
  arm.display_type='OCTAHEDRAL';rig.show_in_front=True
  cat={}
  for k in arm.bones:
   grp,col=next(((grp,col)for prefix,grp,col in [
    (("Fibra",),"09 · Guías finas","THEME03"),
    (("Falange","Pulgar"),"08 · Dedos","THEME09"),
    (("Mejilla","Fleco","Patilla","Barba","Melena"),"04 · Pelaje","THEME03"),
    (("Cola","Pompón","Lucero","Lazo","Capa","Oreja"),"05 · Secundarios","THEME04"),
    (("Ojo","Ceja"),"06 · Rostro","THEME09"),
    (("Equipo","Culata","Cargador","Cerrojo","Boca","Bolsa","Botella","Sutura"),"07 · Equipo","THEME06"),
    (("Apoyo","Pierna","Rodilla","Bota","Punta"),"03 · Piernas","THEME02"),
    (("Puño","Brazo","Clavicula","Antebrazo","Mano","Dedos"),"02 · Brazos","THEME01")] if k.name.startswith(prefix)),("01 · Centro","THEME07"))
   if grp not in cat:cat[grp]=arm.collections.new(grp)
   cat[grp].assign(k);k.color.palette=col
  rig['Arma']=arma[i];rig['Uso']='Selecciona un hueso en modo Pose. Alt + R restaura la rotación local.'
 triangles=0
 for key,(points,faces,colors,joints,kinds) in parts.items():
  m=B.meshes.new(name+'  |  '+key);m.from_pydata(points,[],faces);m.update()
  slots=sorted(set(kinds))
  for j in slots:m.materials.append(mats[j])
  if len(slots)>1:m.polygons.foreach_set('material_index',np.array([slots.index(j)for j in kinds],'i'))
  m.polygons.foreach_set('use_smooth',np.ones(len(faces),bool))
  att=m.color_attributes.new(name='Tinte',type='FLOAT_COLOR',domain='POINT')
  a=np.ones((len(points),4),'f');a[:,:3]=np.array(colors,'f');att.data.foreach_set('color',a.ravel())
  ob=obj(m.name,m,g=cur);ob.parent=rig
  weights={}
  for idx,v in enumerate(joints):
   for b,w in ([(v,1)] if isinstance(v,str) else v):
    key=(b,round(w*100))
    if key[1]:weights.setdefault(key,[]).append(idx)
  for b in sorted({u[0]for u in weights}):
   assert b in bones,b
   vg=ob.vertex_groups.new(name=b)
   for (n,w),ids_ in weights.items():
    if b==n:vg.add(ids_,w*.01,'REPLACE')
  mod=ob.modifiers.new('Movimiento','ARMATURE');mod.object=rig
  triangles+=sum(len(p)-2 for p in faces)
 print(name,'partes',len(parts),'huesos',len(bones),'triángulos',triangles,flush=True)
 return rig
def camera():
 a=B.cameras.new('Óptica');o=obj('Retratos',a);s.camera=o;return o
def point(o,v):o.rotation_euler=(V(v)-o.location).to_track_quat('-Z','Y').to_euler()
def config():
 s.render.engine='CYCLES';s.cycles.samples=int(os.getenv('S','6'));s.cycles.use_denoising=False
 s.cycles.max_bounces=1;s.cycles.diffuse_bounces=0;s.cycles.glossy_bounces=1;s.cycles.sample_clamp_indirect=2
 s.cycles.use_adaptive_sampling=False;s.cycles.use_light_tree=True
 s.render.resolution_x=int(os.getenv('W','480'));s.render.resolution_y=int(os.getenv('H','520'));s.render.resolution_percentage=100
 s.render.image_settings.file_format='PNG';s.render.use_persistent_data=True
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.world=B.worlds.new('Luz ambiental');s.world.color=(.59,.68,.86);s.world.cycles.sampling_method='NONE'
def light(name,pos,energy,size,col,aim=(0,0,1)):
 a=B.lights.new(name,'AREA');a.energy=energy;a.shape='DISK';a.size=size;a.color=rgb(col)
 o=obj(name,a,pos);point(o,aim);return o
def studio():
 light('Ventana',(-3,-4,6),528,4,'ffe5c3')
 light('Relleno',(4,-3.2,3),218,3,'c8eaff')
 light('Contra',(1,3,4.4),620,3,'ffe1bc')

for file in ["Anatomia","Equipo","Pelaje","Movimiento","Dinamica","Metal","Forja","Articular","TomasArsenal","Enlace","Marcha","Invocar","Estudio"]:exec(Path(file+".py").read_text())
