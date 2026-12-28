import bpy as b,numpy as np,os
from pathlib import Path
assert len(b.data.scenes)==7
frames=[48,40,47,52,51,53,54]
for idx,s in enumerate(sorted(b.data.scenes,key=lambda x:x.name)):
 b.context.window.scene=s;b.context.view_layer.update()
 fx=next(c for c in s.collection.children if c.name.startswith('02 '))
 rig=next(r for r in s.objects if r.type=='ARMATURE')
 assert len(fx.objects)==72 and len(rig.pose.bones)==360
 assert s.sequence_editor.sequences_all[0].sound.packed_file
 assert s.camera.animation_data and rig.animation_data
 for k in range(1,79):
  s.frame_set(k);b.context.view_layer.update()
  obs=[o for o in fx.objects if not o.hide_render]
  assert len(obs)==int(k<=72),(s.name,k,len(obs))
  if obs:
   ob=obs[0];assert ob.name.endswith('%02d'%k),(s.name,ob.name,k,fx.name)
   v=ob.data.vertices
   xyz=np.empty(3*len(v),'f');v.foreach_get('co',xyz)
   assert np.isfinite(xyz).all()
   assert 'Iris' in ob.data.color_attributes
   if k>1:assert len(v)>0
  assert np.isfinite(np.array([bone.matrix for bone in rig.pose.bones])).all()
 print('OK ·',s.name,'· 360 huesos, 78 poses, 72 mallas y sonido',flush=True)
 if os.getenv('PRUEBA_BLENDER'):
  s.render.resolution_percentage=18;s.cycles.samples=3
  s.frame_set(frames[idx]);s.render.filepath=str(Path('prev/escena%d.png'%idx).absolute())
  b.ops.render.render(write_still=True)
print('OK · 546 fotogramas de estudio',flush=True)
