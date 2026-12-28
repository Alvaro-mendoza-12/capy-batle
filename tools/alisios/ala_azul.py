"""blender -b --disable-autoexec -P tools/alisios/ala_azul.py -- fuentes/Alisios godot_alisios/AlaAzul.bin"""
import bpy, sys, struct
import numpy as np
from pathlib import Path
from mathutils import Matrix, Vector
source, target=map(Path,sys.argv[sys.argv.index('--')+1:])
def abrir(name,frame):
    bpy.ops.wm.open_mainfile(filepath=str((source/name).resolve()),load_ui=False,use_scripts=False)
    s=bpy.context.scene
    s.frame_set(frame)
    return s
s=abrir('AlaAzul.blend',49)
root='01 · Centro de vuelo'
groups={}
rest={}
for col in bpy.data.collections:
    if col.name.startswith(('03   SET','03   Descarga','00   Controles')): continue
    for ob in col.objects:
        if ob.type!='MESH' or ob.parent is None:continue
        bone=ob.parent
        groups.setdefault(bone.name,[]).append(ob)
        if bone.name.startswith('Remera'):
            rest[bone.name]=(bone.parent.name,bone.matrix_local.copy())
bones=sorted(groups,key=lambda name:(name.startswith('Remera'),name))
assert len(rest)==18 and all(b in rest for b in bones[-18:])
ring=bpy.data.objects['Broche dorsal']
rest[ring.name]=(ring.parent.name,ring.matrix_local.copy())
out=open(target,'wb')
out.write(struct.pack('<4sIII',b'ALA1',len(bones),120,169))
def write(a,fmt):
    x=np.asarray(a,dtype=fmt)
    assert np.isfinite(x).all()
    out.write(x.tobytes())
def mesh(parts):
    pos=[];col=[];idx=[];cache={}
    def vertex(x,c):
        key=(tuple(x),tuple(c))
        if key not in cache:
            cache[key]=len(pos)
            pos.append([x.x*.022,x.z*.022,x.y*.022])
            col.append([*c[:3],1.])
        return cache[key]
    for ob in parts:
        m=ob.data
        a=m.color_attributes['Esmalte'].data
        v=[ob.matrix_local @ p.co for p in m.vertices]
        if len(v)==2*41*49:
            # The electrical feathers are regular grids. Retain the edges and the vein.
            colors={loop.vertex_index:a[loop.index].color[:] for loop in m.loops}
            for side in [0,1]:
                grid=[]
                for y in range(0,49,2):
                    row=[]
                    for x in [0,3,7,11,14,16,18,19,20,21,22,24,26,29,33,37,40]:
                        k=side*41*49+y*41+x
                        row.append(vertex(v[k],colors[k]))
                    if grid:
                        for i in range(1,len(row)):
                            q=[grid[i-1],grid[i],row[i],grid[i-1],row[i],row[i-1]]
                            idx.extend(q if side==0 else reversed(q))
                    grid=row
        else:
            m.calc_loop_triangles()
            for f in m.loop_triangles:
                for i in f.loops:idx.append(vertex(v[m.loops[i].vertex_index],a[i].color[:]))
    out.write(struct.pack('<II',len(pos),len(idx)))
    write(pos,'<f4')
    c=np.array(col)
    c[:,:3]=np.where(c[:,:3]<.0031308,12.92*c[:,:3],1.055*np.power(np.maximum(c[:,:3],0),1/2.4)-.055)
    write(np.clip(c,0,1),'<f4')
    write(idx,'<i4')
    return len(idx)//3
print('ARTICULACIONES',len(bones),'TRIANGULOS',sum(mesh(groups[name]) for name in bones))
flip=Matrix(((1,0,0),(0,0,1),(0,1,0)))
def pose(s,frame,flying):
    s.frame_set(frame)
    inverse=bpy.data.objects[root].matrix_world.inverted()
    values=[]
    for name in bones:
        if flying and name in rest:
            parent,offset=rest[name]
            mat=bpy.data.objects[parent].matrix_world @ offset
        else:mat=bpy.data.objects[name].matrix_world
        m=inverse@mat
        v=flip@m.translation*.022-Vector((0,3.96,0))
        basis=flip@m.to_3x3()@flip
        values.append([*v,*basis.col[0],*basis.col[1],*basis.col[2]])
    return values
attack=[pose(s,f,False) for f in range(50,219)]
s=abrir('Guardiana.blend',1129)
write([pose(s,f,True) for f in range(1129,1249)],'<f4')
write(attack,'<f4')
out.close()
print('OK',target,target.stat().st_size)
