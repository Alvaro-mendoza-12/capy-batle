import bpy as b, numpy as np
from pathlib import Path
s=b.context.scene
fx=next(c for c in s.collection.children if 'Corona' in c.name)
assert len(fx.objects)==72 and len(b.data.objects['Lila'].pose.bones)==360
assert s.sequence_editor.sequences_all[0].sound.packed_file
print('OK ·',len(fx.objects),'mallas de energía, audio interno y 360 huesos')
for k in range(1,79):
 s.frame_set(k)
 obs=[o for o in fx.objects if not o.hide_render]
 assert len(obs)==int(k<=72),(k,len(obs))
 if obs:
  ob=obs[0]
  assert ob.name.endswith('%02d'%k)
  xyz=np.empty(3*len(ob.data.vertices),'f');ob.data.vertices.foreach_get('co',xyz);assert np.isfinite(xyz).all()
  if k>1:assert len(ob.data.vertices)>0
 for bone in b.data.objects['Lila'].pose.bones:assert np.isfinite(bone.matrix).all()
print('OK · visibilidad, mallas y poses finitas en 78 fotogramas',flush=True)
s.render.resolution_percentage=25;s.cycles.samples=5
for k in (12,21,34,54,66):
 s.frame_set(k);s.render.filepath=str(Path('prev/bl%d.png'%k).absolute());b.ops.render.render(write_still=True)
print('OK · cinco muestras de Cycles',flush=True)
