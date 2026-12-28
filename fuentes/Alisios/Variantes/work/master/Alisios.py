# ALA AZUL  |  guardián de la tormenta
# Generador completo • Blender 4.3.2 • Python, bpy y NumPy incluidos con Blender
# Uso externo: blender -b --factory-startup -P Alisios.py
# Se puede regenerar la escena sin sonido o adjuntar la mezcla estéreo de la entrega.
# Para evitar cambios accidentales, este texto no se ejecuta al abrir el .blend.
import bpy, bmesh, math, os, sys, random, wave
import numpy as np
from math import sin, cos, pi, atan2, sqrt, radians, exp, floor
from mathutils import Vector as V, Matrix as M, Quaternion as Q
from pathlib import Path
D=Path(os.environ.get('OUT', os.getcwd())).resolve()
if not bpy.app.background:raise RuntimeError('Usa un proceso nuevo con blender -b --factory-startup -P Alisios.py')
if (D/'Alisios.blend').exists():
    import tempfile
    D=Path(tempfile.mkdtemp(prefix='AlaAzul_',dir=D))
D.mkdir(exist_ok=True,parents=True)
FPS=24; LENGTH=60; N=FPS*LENGTH
random.seed(113)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name='Ala Azul  |  Tormenta de plumas'
sc.render.engine='CYCLES'
cy=sc.cycles
cy.samples=3; cy.preview_samples=8
cy.use_light_tree=False;cy.max_bounces=0;cy.diffuse_bounces=0;cy.min_light_bounces=5;cy.min_transparent_bounces=0; cy.use_denoising=False; cy.use_adaptive_sampling=False
cy.use_preview_denoising=False
cy.pixel_filter_type='BLACKMAN_HARRIS'; cy.filter_width=1.42
sc.render.use_persistent_data=True
sc.render.resolution_x=1280; sc.render.resolution_y=720
sc.render.resolution_percentage=100
sc.view_settings.view_transform='Standard'
sc.render.fps=FPS; sc.frame_start=1; sc.frame_end=N
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.image_settings.compression=5
sc.render.filepath='//fotogramas/ave_'
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
def group(name,parent=None):
    g=bpy.data.collections.new(name); (parent or sc.collection).children.link(g); return g
main=group('01   AVE    /    piezas articuladas')
rig=group('00   Controles',main)
armor=group('01   Torso y armadura',main)
head=group('02   Cabeza, corona y gola',main)
leg=group('03   Patas y garras',main)
tail=group('04   Cola',main)
wings=[group('05   Ala  ·  '+s,main) for s in ('R','L')]
magic=group('02   TORMENTA    /    piezas animadas')
darts=group('01   Plumas de rayo',magic)
halo=group('02   Aureola',magic)
fx=group('03   Descarga e impactos',magic)
stage=group('03   SET    /    cámara, cielo y suelo')
def put(ob,grp,p=None,pos=(0,0,0)):
    grp.objects.link(ob); ob.parent=p; ob.location=pos; return ob
def ctrl(name,pos=(0,0,0),p=None,g=None):
    ob=put(bpy.data.objects.new(name,None),g or rig,p,pos)
    ob.empty_display_type='PLAIN_AXES'; ob.empty_display_size=5; return ob
def color(h):
    if isinstance(h,str):
        return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))
    return h[:3]
def gain(c,s): return tuple(x*s for x in color(c))
def mix(a,b,t):return tuple(x*(1-t)+y*t for x,y in zip(color(a),color(b)))
def sat(t):return min(1,max(0,t))
def smooth(t): t=sat(t);return t*t*(3-2*t)
def ramp(seq,t):
    t=sat(t)*(len(seq)-1); i=min(len(seq)-2,int(t))
    return mix(seq[i],seq[i+1],t-i)
def matsetup(name,display):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color(display),1)
    m.node_tree.nodes.clear(); m.cycles.emission_sampling='NONE';return m
def bind(tree,node,i,src):
    if isinstance(src,bpy.types.NodeSocket):tree.links.new(src,node.inputs[i])
    else:node.inputs[i].default_value=src
def nd(tree,typ,slots={},x=0,y=0,**kw):
    n=tree.nodes.new(typ);n.location=(x,y)
    for a,b in kw.items():setattr(n,a,b)
    for i,a in slots.items():bind(tree,n,i,a)
    return n
def Mth(tr,mode,a,b,x=0,y=0):
    return nd(tr,'ShaderNodeMath',{0:a,1:b},x,y,operation=mode).outputs[0]
def paint(tag,base,lit=.27):
    mat=matsetup(tag,base); tr=mat.node_tree
    c=nd(tr,'ShaderNodeVertexColor',{},-700,280,layer_name='Esmalte').outputs[0]
    if lit:
        v=nd(tr,'ShaderNodeNewGeometry',{},-990,-100).outputs['Normal']
        dl=nd(tr,'ShaderNodeVectorMath',{0:v,1:(-.4,-.55,.73)},-760,-100,operation='DOT_PRODUCT').outputs[1]
        f=nd(tr,'ShaderNodeMath',{0:dl,1:lit,2:1-.36*lit},-520,-100,operation='MULTIPLY_ADD').outputs[0]
        c=nd(tr,'ShaderNodeVectorMath',{0:c,'Scale':f},-270,200,operation='SCALE').outputs[0]
    em=nd(tr,'ShaderNodeEmission',{0:c},-25,200)
    nd(tr,'ShaderNodeOutputMaterial',{0:em.outputs[0]},210,200)
    return mat,em.inputs[1]
G,_=paint('01  Oro cincelado','ffc454',.3)
B,_=paint('02  Plumaje índigo','3434a1',.38)
U,_=paint('03  Cuarzo azul','565ce5',.33)
E,pulse=paint('04  Corazón de rayo','32f4ff',0)
F,charge=paint('05  Remeras de tormenta','233bed',.08)
L,_=paint('06  Plasma','42efff',0)
R,_=paint('07  Brillo de arista','fff5a6',0)
gold=['371324','773611','c77a2a','f7bf47','ffe58a','fff8bc','fffef0']
ind=['07041c','110937','18144d','2f278a','4944c3','6b72f0','a0ccff']
dark=['050317','080421','0d0c34','181448','242063','383388','666bc4']
mid=['07072c','0e0b48','20206f','38389b','5850ce','8b82fa','bdcfff']
ice=['14095a','211583','3332bf','494cfa','726aff','a999ff','c4eeff']
def obj(name,group,parent,verts,faces,base,cfunc,pos=(0,0,0),fix=True):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces)
    if fix:
        bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
    me.update()
    me.materials.append(base)
    ob=put(bpy.data.objects.new(name,me),group,parent,pos)
    ob.visible_diffuse=False;ob.visible_glossy=False
    if cfunc:
        att=me.color_attributes.new(name='Esmalte',type='FLOAT_COLOR',domain='CORNER')
        data=[]
        for face in me.polygons:
            for j in face.vertices:
                cc=cfunc(face,j) if callable(cfunc) else color(cfunc)
                data.extend((*cc,1))
        att.data.foreach_set('color',np.array(data,dtype='f'))
    return ob
# Joyas facetadas y plumas esculpidas. Todas las coordenadas se expresan en cm.
def shade(pal,face,bright=0):
    a,b,c=face.normal
    v=.306+.39*c+.12*abs(a)-.09*b-.086*a+.04*sin(face.index*84.3)+bright
    if pal==gold:
        v=.22+.375*c+.12*abs(a)-.195*b-.081*a+.024*cos(face.index*18.4)+bright*.78
        if c>.47 and b<-.31:v+=.075
    return ramp(pal,v)
def loft(name,g,p,rings,pal=ind,n=9,off=0,bright=0,material=None):
    vv=[];ff=[]
    for i,(x,y,z,rx,ry) in enumerate(rings):
        for j in range(n):
            a=2*pi*j/n+off
            vv.append((x+rx*sin(a),y-ry*cos(a),z))
            if i:
                k=(j+1)%n+(i-1)*n;h=j+(i-1)*n; ff.append((h,k,k+n,h+n))
    ff+=[tuple(reversed(range(n))),tuple(range(len(vv)-n,len(vv)))]
    return obj(name,g,p,vv,ff,material or (G if pal==gold else B),lambda f,j:shade(pal,f,bright+.09*(j//n/(len(rings)-1)-.5)))
def ribbon(name,g,p,path,pal=gold,light=0,mat=None,axis=(0,-1,0),custom=None):
    # sweep through an arbitrary 3D path with a raised ridge, bevelled on both sides
    pts=[V(a[:3]) for a in path];verts=[];faces=[];n=8
    for i,a in enumerate(pts):
        T=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        W=T.cross(V(axis)).normalized()
        if W.length<.1:W=T.cross(V((1,0,0))).normalized()
        H=W.cross(T).normalized()
        w,h=path[i][3:5]
        for j,(u,v) in enumerate([(0,1),(.76,.48),(1,.02),(.77,-.59),(0,-.86),(-.77,-.59),(-1,.02),(-.76,.48)]):
            verts.append(a+W*(w*u)+H*(h*v))
            if i:
                q=(i-1)*n+(j+1)%n;k=q-(j+1)%n+j
                faces.append((k,k+n,q+n,q))
    faces+=[tuple(range(n)),tuple(reversed(range(len(verts)-n,len(verts))))]
    def col(f,j):
        t=j//n/(len(path)-1)
        if custom:return custom(t,j%n,f)
        hi=[.145,.05,-.095,-.07,0,-.07,-.095,.05][j%n]
        return shade(pal,f,light+hi+(.09*(t-.55) if pal==gold else .31*(t-.5)))
    return obj(name,g,p,verts,faces,mat or (G if pal==gold else B),col)
def winglet(name,g,p,a,b,w,d,pal=ind,bend=(0,0,0),light=0,axis=(0,-1,0)):
    path=[]
    for t,s in [(0,.18),(.26,.82),(.49,1),( .74,.555),(1,.003)]:
        c=V(a).lerp(V(b),t)+V(bend)*sin(t*pi)
        path.append((*c,w*s,d*s))
    return ribbon(name,g,p,path,pal,light,axis=axis)
def jewel(name,g,p,c,w,h,deep,mat=G,pal=gold,slant=0,tw=0,lit=0):
    vs=[];fs=[]
    for r,y in [(1,0),(.7,-deep*.69),(.21,-deep),(.78,.75*deep)]:
        for dx,dz in [(0,1),(1,slant),(0,-1),(-1,slant)]:
            vs.append((c[0]+r*(w*dx*cos(tw)-h*dz*sin(tw)),c[1]+y,c[2]+r*(h*dz*cos(tw)+w*dx*sin(tw))))
    for z,z2 in [(0,4),(4,8),(12,0)]:
        for j in range(4): k=(j+1)%4;fs.append((z+j,z+k,z2+k,z2+j))
    fs+=[(8,9,10,11),(12,13,14,15)]
    def col(f,j):
        if mat==E:
            return [(.005,.43,1.48),(.006,.88,1.28),(.03,1.13,1.54),(.01,.3,.8)][j//4]
        return shade(pal,f,lit+(.12 if j//4==1 else 0))
    return obj(name,g,p,vs,fs,mat,col)
def orb(name,g,p,center,radii,pal=ice,n=6,bright=0):
    a=loft(name,g,p,[(0,0,z*radii[2],radii[0]*r,radii[1]*r) for z,r in [(-1,.41),(-.36,1),(.48,.88),(1,.55)]],pal,n,.32,bright,U)
    a.location=center;return a
def sp(a,s):return (a[0]*s,*a[1:])
def pathS(path,s):return [sp(a,s) for a in path]
def rail(name,g,p,s,path,pal=gold,light=0):
    return ribbon(name,g,p,pathS(path,s),pal,light)
def scaleFeather(g,p,s,a,b,w,d,pal=ind,bend=(0,0,0),light=0,name='Pluma'):
    return winglet(name,g,p,sp(a,s),sp(b,s),w,d,pal,sp(bend,s),light)
def key(o,att,f,x):
    setattr(o,att,x);o.keyframe_insert(data_path=att,frame=f)
def scl(o,f,x):key(o,'scale',f,(x,x,x))
def eul(o,f,x,y,z):key(o,'rotation_euler',f,tuple(map(radians,(x,y,z))))
def loc(o,f,x,y,z):key(o,'location',f,(x,y,z))
def K(t,seq):
    if t<=seq[0][0]:return seq[0][1]
    for ((a,v),(b,w)) in zip(seq,seq[1:]):
        if t<=b:return v+(w-v)*smooth((t-a)/(b-a))
    return seq[-1][1]
root=ctrl('01 · Centro de vuelo')
pel=ctrl('02 · Cadera',(0,0,135),root)
torso=ctrl('03 · Esternón',(0,0,18),pel)
neck=ctrl('04 · Nuca',(0,-6,110),torso)
fan=ctrl('05 · Abanico caudal',(0,12,20),pel)
# El torso tiene su origen en Z=153. Los discos de la pechera se montan sobre la malla central.
loft('Peto interior',armor,torso,[(0,1,-15,16,13),(0,2,9,23,16),(0,1,37,29,21),(0,-1,62,41,26),(0,1,76,33,21),(0,-2,102,17,16)],dark,12)
loft('Faja de obsidiana',armor,pel,[(0,1,-18,16,14),(0,0,1,25,18),(0,0,24,23,16)],dark,10)
for s in [-1,1]:
    # overlapping scales from pelvis to collar
    for h in range(3):
        scaleFeather(armor,torso,s,(18,1,50+8*h),(35+6*h,5+h*2,17+14*h),10,9,ind,(3,-4,4),-.06)
    for j in range(4):
        x=6+7*j
        scaleFeather(armor,torso,s,(x*.77,-15+2*j,52),(x*1.24,-19+2*j,6+j*5),9,6,mid,(4,-3,1),.025)
        scaleFeather(armor,torso,s,(x,-16+2*j,65),(x*1.45,-20+2*j,23+j*3),10,6,ind,(4,-4,0),.03)
    for h in range(2):
        rail('Borde del fajín',armor,torso,s,[(h*10,-21+h, -18+h*.7,1,1),(11+6*h,-19,-5,3.8,3.6),(25+4*h,-10,13,3.7,3.8),(28,2,14,1,1)],gold,-.05)
winglet('Escama · vientre',armor,torso,(0,-16,34),(0,-23,-8),13,7,mid,(0,-2,0),.16)
winglet('Escama · pecho',armor,torso,(0,-23,59),(0,-25,16),15,7,mid,(0,-2,0),.21)
winglet('Penacho · faja',armor,pel,(0,-11,14),(0,-18,-42),9,7,dark,(0,-2,0),.01)
# Gold shoulder guards, engraved spirals and swept collar
for s in [-1,1]:
    rail('Clavícula · sombra',armor,torso,s,[(8,-21,52,5,6),(30,-17,60,11,10),(49,-8,71,10,9),(56,6,76,3,3)],dark)
    rail('Cuerno del pectoral',armor,torso,s,[(8,-32,62,2,2),(25,-28,65,5,5),(39,-24,72,5.5,6),(48,-18,83,5.4,5),(48,-12,93,3.2,3),(45,-8,104,.15,.15)],gold,.04)
    rail('Contrafilo',armor,torso,s,[(14,-31,69,.2,.2),(27,-26,74,2,2),(35,-23,80,3,2),(39,-20,91,.2,.2)])
    rail('Quilla',armor,torso,s,[(0,-32,24,.7,1),(10,-29,36,4,4),(20,-28,47,4,4),(32,-23,52,.12,.12)],gold,.07)
    jewel('Hombrera',armor,torso,(47*s,-17,61),18,13,6,G,gold,0,.13*s)
    jewel('Grabado',armor,torso,(47*s,-22,61),10,7,3,B,dark,0,.13*s)
    rail('Greca de oro',armor,torso,s,[(38,-26,60,1.5,1),(47,-26,55,2,2),(62,-23,65,2.3,1.8),(48,-26,68,2.1,2),(43,-27,63,2,2),(49,-27,61,1.5,1.3),(51,-27,64,.1,.1)],gold,.1)
jewel('Pectoral · obsidiana',armor,torso,(0,-28,56),25,32,7,B,dark)
jewel('Pectoral · oro',armor,torso,(0,-33,56),21,30,7,G,gold,lit=.13)
jewel('Pectoral · bisel',armor,torso,(0,-39,56),16.8,23,3,G,gold,lit=.21)
jewel('Pectoral · fulgor',armor,torso,(0,-41.3,56),13.4,18.6,4,E)

# CABEZA. Pico superior en dos planos, máscara con visera y corona triple
loft('Cuello',head,torso,[(0,0,64,26,18),(0,-4,88,24,21),(0,-7,117,16,17)],dark)
loft('Cráneo',head,neck,[(0,-6,-6,12,15),(0,-5,6,20,20),(0,-3,19,22,23),(0,0,32,16,19),(0,2,40,7,8)],ind,10)
# Layers of ruff point up toward the back and down toward the beak.
for j in range(3):
    for k in range(12):
        a=(k+(j%2)*.48)*2*pi/12
        q=cos(a);u=sin(a)
        h=-40+14*j+max(-q,0)*24+(13+j*7)*abs(u)+6*cos(4*k)
        b=34+j*2+5*cos(k*11)
        winglet('Gola · nivel '+str(j+1),head,neck,(u*14,-11*q,8+9*j),(u*(b+9),-q*b,h),9.3-j*.43,6.6,ind if j!=1 else mid,(u*1,-q*1,6),-.145+j*.016,(u,-q,.05))
for s in (-1,1):
    for j in range(4):
        scaleFeather(head,neck,s,(9,1,12-j*3),(28+j*6,10,41-j*12),7.7,7,mid,(4,-3,1),.02,'Cresta lateral')
        scaleFeather(head,neck,s,(3+j*3,-27,6-j*1.2),(4+j*8,-43+j*1.5,-35+4*j),6,5,ind,(2,-6,3),-.065,'Barba')
    scaleFeather(head,neck,s,(3,-4,11),(13,9,50),6,8,ice,(3,-2,3),.02,'Cresta')
    scaleFeather(head,neck,s,(6,-18,21),(24,-18,-5),6,4,dark,(1,-4,4),-.08,'Antifaz')
    rail('Órbita oscura',head,neck,s,[(3,-27,11,.25,.5),(11,-25,13,6,4),(20,-19,20,6,4),(24,-11,26,.2,.1)],dark,-.16)
    jewel('Cerco negro',head,neck,(12.9*s,-29,15.7),10,5.4,2.0,B,dark,0,.83*s,-.23)
    jewel('Ojo · aurora',head,neck,(12.5*s,-30.7,15.7),7.7,3.35,1.64,E,ice,0,.83*s)
    rail('Mejilla de oro',head,neck,s,[(1,-33,5,1,1),(11,-34,7,1.95,2),(20,-29,13,1.95,2),(25,-12,22,.1,.1)],gold,.19)
    rail('Ceja',head,neck,s,[(5,-33,12,.15,.3),(11,-30,22,2,3),(20,-22,27,4,5),(31,-8,33,.15,.1)],gold,.02)
    rail('Corona · asta',head,neck,s,[(8,-24,20,1,1),(18,-18,25,4.2,4.2),(24,-13,34,5,5),(25,-8,45,3.5,3),(23,1,64,.14,.15)],gold,.03)
    rail('Corona · punta menor',head,neck,s,[(17,-17,23,.15,.15),(19,-16,31,2.1,2.2),(15,-14,45,.18,.1)],gold,.13)
winglet('Cresta superior',head,neck,(0,0,20),(0,14,56),7,8,mid)
winglet('Gorguera',head,neck,(0,-26,0),(0,-42,-35),7,5,mid,(0,-4,0),.06)
rail('Pico · mandíbula',head,neck,1,[(0,-22,9,7,6),(0,-32,-1,7,6),(0,-41,-15,.2,.1)],gold,-.14)
rail('Pico · gancho',head,neck,1,[(0,-21,16,5,7),(0,-34,9,8.4,8),(0,-42,3,6.9,6.6),(0,-45,-6,4.1,4),(0,-44,-18,.18,.2)],gold,.06)
rail('Corona · lanza',head,neck,1,[(0,-31,23,5,6),(0,-24,42,3,5),(0,-21,54,4.4,5),(0,-17,72,.12,.1)],gold,.15)
jewel('Diadema de oro',head,neck,(0,-30,22),11,18,6,G,gold,lit=.2)
jewel('Diadema de luz',head,neck,(0,-35,21.5),6,10,3,E)
# PATAS articuladas. Los talones se mueven libremente durante el salto.
legs=[]
for s in [-1,1]:
    side='L' if s<0 else 'R'
    hip=ctrl('Muslo · '+side,(s*20,0,0),pel)
    knee=ctrl('Rodilla · '+side,(s*10,-8,-44),hip)
    ankle=ctrl('Tobillo · '+side,(s*10,10,-64),knee)
    toe=ctrl('Garras · '+side,(0,-4,-14),ankle)
    legs.append((s,hip,knee,ankle,toe))
    loft('Calzón de plumas',leg,hip,pathS([(11,-8,-54,8,10),(10,-7,-43,16,16),(6,-4,-21,16.4,18),(2,0,-4,15,17),(0,2,10,10,11)],s),dark,9,.21,-.03)
    for i in range(3):
        scaleFeather(leg,hip,s,(7,3,-1-i*9),(26+i*2,9,-19-15*i),6,6,dark,(4,0,1),-.03)
    loft('Tibia',leg,knee,pathS([(9,10,-71,7,8),(8,10,-44,6.5,9),(6,6,-22,11,12),(1,0,-6,12,14),(0,0,3,10,10)],s),dark,8,0,.1)
    jewel('Rodillera · gema solar',leg,knee,(0,-15,2),14.7,20.3,10,G,gold,.09,0,.035)
    for q in [-1,1]:
        rail('Greba · bisel',leg,knee,q,[(7*s*q,-6,-47,.45,1),(6*s*q+4,-6,-38,4,4),(5*s*q+11,1,-27,4,4),(4*s*q+9,9,-24,1,1)],gold,.08)
    loft('Pulsera',leg,ankle,[(0,0,-9,10,10),(0,0,-3,14,13),(0,0,2,11,11),(0,0,4,8,9)],gold,8,pi/8,.04)
    jewel('Punta de la pulsera',leg,ankle,(0,-10,0),7,6,4,G,gold,lit=.18)
    loft('Tarso',leg,ankle,[(0,-4,-24,12,13),(0,-5,-18,16,17),(0,0,-6,9,11)],dark,8,0,.065)
    for k in [-1,0,1,2]:
        out=1 if k==2 else k*.77
        front=1 if k==2 else -1
        span=35 if k==0 else (32 if k!=2 else 30)
        def claw(t,h,R,H):
            return (s*(out*t*span+(.085 if k==0 else .03)*t*span),front*(1-abs(out)*.29)*span*t,h,R,H)
        path=[claw(.14,-6,4,4),claw(.44,-2,7.8,7.5),claw(.69,1,7.3,6.6),claw(.98,-4,5,5.9),claw(1.06,-12.75,.12,.14)]
        ribbon('Garra curva',leg,toe,path,gold,.1,axis=(0,0,1))
# Las remeras tienen dos caras, color por vértice y nervios eléctricos bifurcados
def electric(name,g,p,start,end,width,depth,curve,ax=(0,-1,0)):
    A=V(start);B1=V(end)
    T=(B1-A).normalized();W=T.cross(V(ax)).normalized();H=W.cross(T).normalized()
    vv=[];ff=[];cl=[]
    nx=40;ny=48
    for k in range(2):
        for j in range(ny+1):
            t=j/ny
            ratio=np.interp(t,[0,.24,.41,.56,.81,1],[.018,.72,1,.94,.54,.002])
            c=A.lerp(B1,t)+V(curve)*(1-abs(2*t-1))*.75+V(curve)*sin(pi*t)*.25
            vein=np.interp(t,[0,.28,.36,.49,.56,.7,.78,1],[0,.12,-.055,.08,-.074,.04,-.09,0])
            power=1 if k==0 else .69
            for i in range(nx+1):
                u=(i-nx/2)/(nx/2);h=1-abs(u)*.78-max(0,abs(u)-.78)
                vv.append(c+W*(width*ratio*u)+H*(h*depth*ratio*(1-2*k)))
                tone=ramp(['060329','100965','1015b0','122bf8','066dff','13d5ff'],t)
                bright=.34+.66*h+(.12 if u<0 else -.21)+.13*(t>.47)
                base=gain(tone,bright)
                d=abs(u-vein)*ratio
                for a,b,ss in [(.49,.21,-1),(.60,.36,1),(.76,.575,-1)]:
                    v=(a-t)/(a-b)
                    if 0<=v<=1:
                        v0=np.interp(a,[.49,.6,.76],[.08,-.04,-.06])
                        d=min(d,abs(u-v0-ss*(.855*v+.054*sin(v*5.5)))*ratio+.058*v)
                edge=abs(u)**11*(.25+.9*t)*smooth((t-.24)*2)
                profile=smooth((t-.15)/.22)*(1-.76*smooth((t-.8)/.25))
                energy=(1.48*exp(-d*d/.0028)+.36*exp(-d*d/.033)+.14*edge)*profile
                cl.append(tuple((x+y*energy+z*edge)*power for x,y,z in zip(base,(.015,.77,2.1),(.012,.25,.38))))
                if i and j:
                    b=len(vv)-1
                    ff.append((b-nx-2,b-nx-1,b,b-1) if k==0 else (b-1,b,b-nx-1,b-nx-2))
    return obj(name,g,p,vv,ff,F,lambda f,j:cl[j],fix=False)
for i in range(-3,4):
    start=(i*3,0,0);end=(i*15,60+abs(i)*3,-141+abs(i)*11)
    electric('Caudal eléctrica',tail,fan,start,end,15-abs(i)*1.29,7,(i*1.5,12,2))
    winglet('Caudal índigo',tail,fan,(i*3,-9,0),(i*16,66+abs(i)*8,-122+abs(i)*11),8,6,ind,(i*2,-4,3))

# ALAS. Las coordenadas en la pose de reposo son absolutas para facilitar el dibujo.
bones=[];prim=[]
for s,wg in zip([-1,1],wings):
    side='R' if s<0 else 'L'
    arm=ctrl('Húmero · '+side,(s*38,3,66),torso)
    wrist=ctrl('Carpo · '+side,(s*49,6,30),arm)
    bones.append((s,arm,wrist))
    def local(a,outer):
        dx,dy,dz=(87,9,249) if outer else (38,3,219)
        return (s*(a[0]-dx),a[1]-dy,a[2]-dz,*a[3:])
    def bar(name,coords,outer=True,pal=gold,l=0):
        return ribbon(name,wg,wrist if outer else arm,[local(q,outer) for q in coords],pal,l)
    bar('Hueso de ala',[(30,3,216,10,9),(62,9,228,12,10),(93,11,244,9,9),(97,11,252,3,3)],False,dark)
    bar('Hueso de ala',[(80,9,231,6,5),(111,18,258,17,12),(130,16,288,14,10),(146,12,299,3,3)],True,dark)
    bar('Brazo de oro',[(33,2,214,3,3),(47,-4,220,9,8),(76,-4,232,6.6,7),(88,-4,234,8,9),(90,-1,250,7,7),(99,-1,257,.2,.3)],False,gold,.085)
    bar('Remate · rayo',[(73,-3,258,.2,.3),(92,-5,250,7,6),(126,-4,263,7,7),(116,-3,287,7,7),(130,0,297,4,5),(149,5,304,.1,.15)])
    bar('Espolón · áureo',[(108,-3,257,.35,.25),(120,-6,261,4,4),(141,-5,261,.07,.15)],True,gold,-.17)
    bar('Hoz del carpo',[(76,-6,285,.1,.1),(98,-6,296,5,6),(125,-6,304,7,8),(146,-5,303,6,6),(177,3,298,.1,.1)],True,gold,.1)
    bar('Escama de la hoz',[(102,-5,288,.2,.2),(130,-9,294,4.4,5),(155,0,296,.1,.1)])
    # Plumas coberteras: capas índigo con bordes claros
    tips=[(40,214,75,184,10,0),(55,221,104,183,10,4),(63,219,128,197,11,6),(79,230,146,204,13,4),(89,237,167,221,12,6),(106,246,177,231,12,16),(111,249,186,247,14,16),(123,265,196,255,11,10),(124,271,223,262,15,16),(124,280,227,284,13,10),(131,293,233,278,11,6)]
    for i,(a,h,b,z,w,d) in enumerate(tips):
        outer=i>=4
        y=(1 if i%2==0 else 9)
        start=local((a,y,h),outer);end=local((b,d,z),outer)
        winglet('Cobertera %02d'%(i+1),wg,wrist if outer else arm,start,end,w,w*.74,ind if i%2==0 else dark,(s*4,-6,6),-.085 if i%2 else -.015)
    for i,(x,z,x2,z2) in enumerate([(51,219,90,200),(75,225,113,201),(91,239,139,220),(118,281,190,278)]):
        winglet('Cobertera superior',wg,wrist if i>=2 else arm,local((x,-2,z),i>=2),local((x2,-2,z2),i>=2),7.8,6,mid,(s*3,-6,6),-.02)
    design=[
        (37,219,84,153,11,7,5),(44,219,105,150,12,10,7),
        (51,219,144,145,15,13,8),(69,212,181,136,21,18,13),
        (100,221,226,115,25,20,16),(134,220,297,91,32,22,23),
        (131,247,283,162,25,24,17),(131,265,250,200,19,19,12),
        (148,281,301,237,21,12,12)]
    for i,(u,z,x,end,w,y,curve) in enumerate(design):
        par=arm if i<3 else wrist
        a=V(local((u,y,z),i>=3)); b=V(local((x,y+10,end),i>=3)); d=b-a
        holder=ctrl('Remera %02d · '%(i+1)+side,(a+b)/2,par,darts)
        r=atan2(d.x,d.z)
        holder.rotation_euler.y=r
        h=d.length/2
        fe= electric('Filo eléctrico · '+side+str(i+1),darts,holder,(0,-5,-h),(0,5,h),w,w*.36,(-s*curve*.94,-4,0))
        prim.append((s,i,holder,r,h,par,tuple(holder.location)))
# AUREOLA, corona de fragmentos facetados. Arcos con formas interpoladas.
ring=ctrl('Halo · eje',(0,32,131),torso)
def arcmesh(name,g,p,pts,w,mat=L,col=(.03,1.4,3.3),steps=5):
    vv=[]; ff=[]
    for i,pt in enumerate(pts):
        a=V(pt[:3])
        t=(V(pts[min(i+1,len(pts)-1)][:3])-V(pts[max(0,i-1)][:3])).normalized()
        x=t.orthogonal().normalized();y=t.cross(x)
        for j in range(steps):
            rad=w*(pt[3] if len(pt)==4 else 1)
            v=a+(x*cos(2*pi*j/steps)+y*sin(2*pi*j/steps))*rad; vv.append(v)
            if i:
                r=(i-1)*steps;h=r+j;k=r+(j+1)%steps;ff.append((h,k,k+steps,h+steps))
    return obj(name,g,p,vv,ff,mat,col,fix=False)
def arc_pts(a,b,count,amp):
    return [tuple(V(a).lerp(V(b),j/count)+V((random.uniform(-1,1),random.uniform(-1,1),random.uniform(-1,1)))*amp*sin(j/count*pi)) for j in range(count+1)]
def unstable(o,n,w,jump,amount):
    o.shape_key_add(name='Base')
    for k in range(n):
        sk=o.shape_key_add(name='Variación '+str(k+1))
        for j in range(0,len(sk.data),w):
            off=V([random.uniform(-amount,amount) for i in range(3)])
            for i in range(w):sk.data[j+i].co+=off
        for t in range(1+k*jump,N+jump*n,jump*n):
            for a,b in [(t-jump,0),(t,1),(t+jump,0)]:sk.value=b;sk.keyframe_insert(data_path='value',frame=a)
cores=[(0,0,-56),(46,0,-43),(68,0,-4),(44,0,44),(-44,0,44),(-68,0,-4),(-46,0,-43)]
rocks=[]
for i,a in enumerate(cores):
    rock=orb('Geoda',halo,ring,a,(11.5,10,17.5) if i in (2,3,4,5) else (7.5,8,8.5),ice,6,.014)
    rocks.append((rock,i,a))
    pts=arc_pts(a,cores[(i+1)%len(cores)],10,2.4)
    o=arcmesh('Arco voltaico',halo,ring,pts,1.72,E,(.01,1.66,7.5))
    unstable(o,4,5,2,2.1)
for s in (-1,1):
    for a in pathS([(77,1,23,6.3),(82,-1,-24,3),(61,4,-37,6.4)],s):
        ob=orb('Satélite',halo,ring,a[:3],(a[3]*.91,a[3],a[3]*1.34),ice)
        rocks.append((ob,len(rocks),a[:3]))

sun=bpy.data.lights.new('Sol','SUN');sun.energy=2.37;sun.angle=.002
sol=put(bpy.data.objects.new('Sol',sun),stage,None,(0,0,900));sol.rotation_euler=V((.79,.43,-.9)).to_track_quat('-Z','Y').to_euler()
sc.use_nodes=True;tr=sc.node_tree;tr.nodes.clear()
rl=nd(tr,'CompositorNodeRLayers',{},-330,170)
gl=nd(tr,'CompositorNodeGlare',{0:rl.outputs['Image']},-50,170,glare_type='FOG_GLOW',quality="LOW",threshold=1.17,size=7,mix=0)
nd(tr,'CompositorNodeComposite',{0:gl.outputs[0]},225,170)
camdata=bpy.data.cameras.new('Cinema');camdata.lens=34;camdata.clip_end=140000;camdata.clip_start=.055
cam=put(bpy.data.objects.new('Cámara · vuelo',camdata),stage);sc.camera=cam
# ISLA DE LOS ALISIOS   ·   Paisaje esculpido mediante vértices de color
random.seed(511)
isles=group('04   ISLA DE LOS ALISIOS')
far=group('01   Cielo y alta montaña', isles)
val=group('02   Ribera, cascadas y colinas', isles)
plaza=group('03   Claros de piedra y flores',isles)
wind=group('04   Viento y ascuas',isles)
P,flashsky=paint('08  Cerros distantes','82bfdc',0)
Dusk,flashland=paint('09  Laderas soleadas','67994a',0)
Glow,_=paint('10  Lumbre','fcb777',0)
Frost,_=paint('11  Hielo','9cb9db',0)
pattern,flashgold=paint('12  Incrustaciones','987961',0)
tau=2*pi
ran=random.uniform
def pol(rad,a,z):return (rad*sin(a),rad*cos(a),z)
class Paint:
    def __init__(self):self.v=[];self.f=[];self.c=[]
    def add(self,vs,col):
        i=len(self.v);self.v.extend(vs);self.f.append(tuple(range(i,i+len(vs))))
        self.c.extend(col if isinstance(col,list) else [col]*len(vs))
    def flush(self,tag,g,ma=P,p=None,shadow=False,pos=(0,0,0)):
        ob=obj(tag,g,p,self.v,self.f,ma,None,pos,False)
        att=ob.data.color_attributes.new(name='Esmalte',type='FLOAT_COLOR',domain='CORNER')
        att.data.foreach_set('color',np.array([(*color(t),1.) for t in self.c],dtype='f').reshape(-1))
        ob.visible_shadow=shadow or ma in (Dusk,P);ob.visible_glossy=True
        self.__init__()
        return ob
    def disk(self,x,y,z,rx,ry,c,n=9):
        self.add([(x+rx*cos(tau*k/n),y+ry*sin(tau*k/n),z) for k in range(n)],c)
    def strip(self,p1,p2,w,c):
        a,b=V(p1),V(p2);d=(b-a).cross(V((0,0,1))).normalized()*w*.5
        self.add([a+d,b+d,b-d,a-d],c)
    def loop(self,r,z,w,c,l=0,h=tau,n=160):
        for j in range(n):
            a=l+(h-l)*j/n;b=l+(h-l)*(j+1)/n
            self.add([pol(r-w/2,a,z),pol(r+w/2,a,z),pol(r+w/2,b,z),pol(r-w/2,b,z)],c)
    def pin(self,x,y,z,h,rad,cc,uu,n=6,off=.35):
        for j in range(n):
            a=j*tau/n+off;b=a+tau/n
            self.add([(x+rad*cos(a),y+rad*sin(a),z),(x+rad*cos(b),y+rad*sin(b),z),(x,y,z+h)],[gain(cc,1+.24*cos(a)),gain(cc,1+.24*cos(a)),uu])
    def shaft(self,x,y,z,h,r,rt,lo,hi,n=8):
        for j in range(n):
            a=(j+.5)*tau/n;b=a+tau/n
            f=.86+.24*cos(a+.63)
            self.add([(x+r*cos(a),y+r*sin(a),z),(x+r*cos(b),y+r*sin(b),z),(x+rt*cos(b),y+rt*sin(b),z+h),(x+rt*cos(a),y+rt*sin(a),z+h)],[gain(lo,f),gain(lo,f),gain(hi,f),gain(hi,f)])
def alpha(t,stops):
    for (a,c),(b,d) in zip(stops,stops[1:]):
        if t<b:return mix(c,d,sat((t-a)/(b-a)))
    return color(stops[-1][1])
def gauss(t):return exp(-t*t)
m=Paint()

# Cielo panorámico. Pincel procedural de cúmulos a distintas distancias.
from functools import lru_cache
from math import hypot
from random import choice
oldcolor=color
@lru_cache(maxsize=1024)
def colhex(h):return oldcolor(h)
def color(h):return colhex(h) if isinstance(h,str) else (h if len(h)==3 else h[:3])
cloudG=group('05   Nubes y golondrinas',isles)
woods=group('06   Arboledas',isles)
homes=group('07   Molinos de brisa',isles)
def firmamento():
    rng=np.random.default_rng(905)
    n=8192;H=948
    buf=rng.random((1024,1024),dtype='f')
    def ease(t):
        t=np.clip(t,0,1);return t*t*(3-2*t)
    def noise(x,y):
        i=np.floor(x).astype('i');j=np.floor(y).astype('i')
        u=ease(x-i);v=ease(y-j)
        a=(i+1)%1024;b=(j+1)%1024;i%=1024;j%=1024
        return ((buf[i,j]*(1-u)+buf[a,j]*u)*(1-v)+(buf[i,b]*(1-u)+buf[a,b]*u)*v)-.5
    def layer(a,b,t):return a+(np.array(b)-a)*t[...,None]
    sky=np.ones((H,n,4),dtype='f')
    # Un borde de luz en cada banco, entrecortado con ruido a cinco escalas.
    banks=[]
    for a in np.arange(-3.22,3.34,.55):
        b=rng.uniform(.016,.058)
        for i in range(10):
            u=rng.uniform(-.171,.171)
            r=rng.uniform(.031,.096)*(1-.46*abs(u)/.18)
            h=rng.uniform(.18,1.11)*r+.012
            banks.append((a+u,b+rng.uniform(-.027,.026)+h*.35,r,h))
    for a,b,h in [(-.42,.084,.048),(.256,.072,.064),(.56,.15,.088),(-1.25,.12,.095),(-1.9,.134,.083)]:
        for i in range(10):
            u=rng.uniform(-.094,.094)
            banks.append((a+u,b+rng.uniform(-.012,.04)-abs(u)*.35,rng.uniform(.031,.068),rng.uniform(.52,1.14)*h*(1-abs(u)*5)))
    for start in range(0,n,256):
        x=((np.arange(256)[None,:]+start+.5)/n-.5)*tau
        y=(np.arange(H)[:,None]+.5)/H*.727-.085
        a=noise(28*x,33*y);b=noise(75*x,84*y);c=noise(166*x,201*y)
        d=noise(345*x,410*y);e=noise(558*x,696*y)
        lo=noise(8*x,11*y)
        value=np.full((H,256),-5.)
        for k,l,rx,ry in banks:
            if abs(k-x.mean())>.21+rx*1.5:continue
            u=(x-k)/rx;v=(y-l)/ry
            value=np.maximum(value,(1-u*u-v*v)*min(rx,ry)*.53)
        value+=.023*a+.011*b+.006*c+.003*d+.0019*e
        light=np.clip((value[::1]-np.roll(value,(-12,0),(0,1)))*28+.36,0,1)
        glow=np.exp(-((x+.55)**2+(y-.32)**2)*12)
        clouds=ease(1320*value+.18)
        white=ease(.03+light*1.17+(y-.084)*3.3+lo*.29)
        tip=np.clip(1-value*178,0,1)*.54
        style=layer(np.array([120,179,230]),[221,242,255],white)
        style=layer(style,[255,253,240],ease((white-.6)*2.7+tip))
        skygrad=layer(np.array([229,249,251]),[79,190,248],ease((y+.042)*6.6))
        skygrad=layer(skygrad,[22,102,208],ease((y-.025)*2.86))
        skygrad=layer(skygrad,[20,100,190],ease(y*1.04))
        skygrad=layer(skygrad,[203,252,255],.44*glow)
        pts=noise(29*x,(y-x*.19)*88)+.47*b+.22*c+.12*d
        streaks=np.maximum(0,np.minimum((pts+lo*.58-.273)*2.2,1))*ease((y-.107)*8)
        skygrad=layer(skygrad,[244,255,255],streaks*.82)
        fg=layer(skygrad,style,clouds*.955)
        fg=layer(fg,[255,255,240],glow*.26)
        sky[:,start:start+256,:3]=np.clip(fg/255.,0,1)
    return sky
def mundo():
    import time
    tmp=os.getenv('SKY_CACHE')
    if tmp and Path(tmp).exists():pixels=np.load(tmp)
    else:
        pixels=firmamento()
        if tmp:np.save(tmp,pixels)
    h,w=pixels.shape[:2]
    img=bpy.data.images.new('Azul ultramar  •  cúmulos',w,h,alpha=False,float_buffer=False)
    img.colorspace_settings.name='sRGB'
    img.pixels.foreach_set(pixels.ravel());img.update();img.pack()
    skyM=matsetup('Azul ultramar  /  cielo de verano','72bcff')
    tree=skyM.node_tree
    tex=nd(tree,'ShaderNodeTexImage',{},-580,0,image=img)
    em=nd(tree,'ShaderNodeEmission',{0:tex.outputs[0]},-235,0)
    nd(tree,'ShaderNodeOutputMaterial',{0:em.outputs[0]},0,0)
    n=384
    for j in range(n):
        t=j/n;u=(j+1)/n
        m.add([pol(100000,(a-.5)*tau,z*100000) for a,z in [(t,-.085),(u,-.085),(u,.642),(t,.642)]],['d4edf8','d4edf8','1475cd','1475cd'])
    global skyMglobal
    skyMglobal=skyM
    o=m.flush('Bóveda pintada 360°',cloudG,skyM)
    layer=o.data.uv_layers.new(name="Anillo")
    layer.data.foreach_set("uv",np.array([[(j+u)/n,v] for j in range(n) for u,v in ((0,0),(1,0),(1,1),(0,1))],dtype='f').ravel())
    eul(o,-120,0,0,-.54);eul(o,N,0,0,4.3)
mundo()
skycap=Paint();skycap.disk(0,0,64000,101000,101000,'1767c9',128);skycap.flush('Cénit',cloudG,Glow)
sc.world=bpy.data.worlds.new('Horizonte');sc.world.color=(0,0,0);sc.world.cycles.sampling_method='NONE'
sun.cycles.use_multiple_importance_sampling=False
root.scale=(.012,)*3
print("Cielo listo",flush=True)


# Relieve, color de pendiente y perspectiva aérea
def grid(tag,group,xyz,tints,mat,closed=False):
    H,W=xyz.shape[:2]
    ij=np.arange(W*H,dtype='i').reshape(H,W)
    if closed:ij=np.concatenate((ij,ij[:,:1]),axis=1)
    faces=np.stack((ij[:-1,:-1],ij[:-1,1:],ij[1:,1:],ij[1:,:-1]),axis=-1).reshape((-1,4))
    mesh=bpy.data.meshes.new(tag)
    mesh.vertices.add(W*H);mesh.vertices.foreach_set('co',np.asarray(xyz,dtype='f').ravel())
    mesh.loops.add(faces.size);mesh.loops.foreach_set('vertex_index',faces.ravel())
    mesh.polygons.add(len(faces));mesh.polygons.foreach_set('loop_start',np.arange(len(faces),dtype='i')*4)
    mesh.update(calc_edges=True);mesh.materials.append(mat)
    ob=put(bpy.data.objects.new(tag,mesh),group)
    c=mesh.color_attributes.new(name='Esmalte',type='FLOAT_COLOR',domain='CORNER')
    if tints.shape[:2]==(H,W):cols=tints.reshape(-1,3)[faces]
    else:cols=np.repeat(tints.reshape(-1,1,3),4,axis=1)
    rgb=np.ones((len(faces),4,4),'f');rgb[:,:,:3]=cols
    c.data.foreach_set('color',rgb.ravel())
    ob.visible_shadow=False
    return ob
def clip(x):return np.clip(x,0.,1.)
def smoothn(x):
    x=clip(x);return x*x*(3-2*x)
def blend(c1,c2,u):
    if isinstance(c1,str):c1=np.array(color(c1))
    if isinstance(c2,str):c2=np.array(color(c2))
    return c1+(c2-c1)*clip(u)[...,None]
rr=np.random.default_rng(1888)
arr=rr.random((512,512))
def fb(x,y):
    i=np.floor(x).astype('i');j=np.floor(y).astype('i')
    u=smoothn(x-i);v=smoothn(y-j)
    a=(i+1)%512;b=(j+1)%512;i%=512;j%=512
    return ((arr[i,j]*(1-u)+arr[a,j]*u)*(1-v)+(arr[i,b]*(1-u)+arr[a,b]*u)*v)*2-1
def rough(x,y):
    return fb(x,y)+.488*fb(x*2.42-y*.66,y*2.43+x*.67)+.23*fb(x*5.92,y*5.92)+.128*fb(x*13.6,y*13.6)
# Cuenca hidrográfica. Las alturas se miden respecto al océano.
import os
def cauce(y):return 50+122*np.sin(y/258)+63*np.sin(y/92)+32*np.sin(y/59+1.7)
def arroyo(x):return 140+110*np.cos(x/234)+59*np.cos(x/86)+35*np.sin(x/47)
def brazo(x):return 177+116*np.sin(x/215)+46*np.sin(x/51+1.9)
def d2(x,y,x0,y0):return np.hypot(x-x0,y-y0)
def cuenca(x,y):
    a=np.arctan2(y,x)
    f=rough(x/240+9,y/240)
    orilla=(1630+119*np.sin(3*a+1.1)+114*np.cos(6*a+.8)+93*np.sin(10*a-.47)+58*np.sin(17*a-2)+
            42*np.cos(24*a-2)+86*f+21*rough(x/69,y/69)-np.hypot(x,y))
    orilla=np.minimum(orilla,1938-np.maximum(abs(x),abs(y))+25*f)
    for xx,yy,r in [(-1510,-1100,112),(1440,-1160,155),(1490,1115,156),(-1425,1155,89),(834,-1630,104),(-1670,-916,75),(-1823,130,86)]:
        orilla=np.maximum(orilla,r-d2(x,y,xx,yy)+38*f)
    pr=rough(x/315-4,y/315)
    q=rough(x/69,y/70)
    costa=orilla*.225
    # Los lagos son mesetas de nivel y los tributarios tienen pendiente aguas abajo.
    z1=np.maximum(0,y-500)*.061+clip((y+1130)/620)*10
    z2=10+np.clip(-x-480,0,420)*.028
    z3=10+np.clip(x-425,0,370)*.038
    d1=np.hypot(x-cauce(y),np.maximum(0,y-952))-43-7*q-10*np.sin(y/93)-np.maximum(-y-1010,0)*.24
    d2w=np.hypot(y-arroyo(x),np.maximum(0,np.maximum(x+175,-1190-x)))-33-8*q
    d3=np.hypot(y-brazo(x),np.maximum(0,np.maximum(-x+150,x-1040)))-30-6*q
    ld=np.hypot((x+23)*.907,y-82)-358-41*f-21*q
    ld=np.maximum(ld,90-np.hypot(x+27,y-67)+7*q)
    d1=np.minimum(d1,ld)
    d3=np.minimum(d3,np.hypot(x-1030,(y-98)*.77)-166-24*f-9*q)
    d2w=np.minimum(d2w,np.hypot(x+1120,(y-150)*1.1)-129-24*f-7*q)
    rio=np.minimum(np.minimum(d1,d2w),d3)
    nivel=np.where(rio==d1,z1,np.where(rio==d3,z3,z2))
    nivel*=smoothn((orilla-5)/132)*smoothn((280-rio)/137)
    valle=48+pr*24+6*q+5*fb(x/33,y/33)
    crestas=0
    for i,(xx,yy,r,h) in enumerate([(-875,936,528,271),(-603,1209,371,395),(-333,1196,424,402),(-138,1310,334,351),(244,1185,547,310),(605,1043,461,421),(1100,841,389,225),(1370,527,323,210),(-1312,609,340,164),(-1324,-436,306,186),(-1041,-843,300,159),(905,-754,438,229),(1352,-423,330,146),(442,-1250,291,143),(-513,-1020,292,66),(-490,-355,213,80)]):
        dx=x-xx;dy=y-yy
        e=np.hypot(dx+.19*dy,dy*1.08)
        crestas=crestas+h*clip(1-e/r+f*.098+q*.044)**1.42
    rel=valle+crestas
    tierra=np.maximum(9+rel*.26,rel)
    # Bajíos       |     cortes de caliza     |     valles glaciares
    tierra=nivel+(tierra-nivel)*smoothn(rio/173)+np.minimum(rio*.20,17)*smoothn(1-rio/169)
    tierra=tierra*smoothn(orilla/241)+np.minimum(costa,28)*(1-smoothn(orilla/241))
    tierra=np.where((rio>2)&(orilla>2),np.maximum(tierra,nivel+np.minimum(7,.175*np.minimum(rio,orilla))),tierra)
    dep=np.minimum(rio,orilla)
    tierra=np.where(dep<0,np.minimum(tierra,nivel+.183*dep-.06),tierra)
    tierra=np.maximum(-39,np.minimum(tierra,nivel+np.maximum(dep,0)*2.8))
    return tierra,nivel,dep,pr,q,orilla
eje=np.linspace(-2000,2000,801)
X,Y=np.meshgrid(eje,eje)
Z,H,shore,pr,q,coast=cuenca(X,Y)
def at(buf,x,y):
    u=max(0,min(799.9999,400+x*.2));v=max(0,min(799.9999,400+y*.2))
    i=int(u);j=int(v);a=u-i;b=v-j
    return float(buf[j,i]+(buf[j,i+1]-buf[j,i])*a+(buf[j+1,i]-buf[j,i])*b+(buf[j+1,i+1]-buf[j+1,i]-buf[j,i+1]+buf[j,i])*a*b)
def alt(x,y):return at(Z,x,y)
pueblos=[
 ('Faro del Alba',-540,-1440),('Puerto Brisa',360,-1030),('Cantera Azul',1140,-615),('Juncal',1300,17),
 ('Bosque de Ámbar',923,475),('El Observatorio',422,784),('Paso de Nieve',-189,1012),('Bastión Boreal',-750,762),
 ('Pinar del Eco',-1235,433),('Caleta de Jade',-1080,-165),('Arcos del Sur',-884,-904),('Los Molinos',-510,-502),
 ('Corona del Lago',-27,67),('Viñas del Este',534,-346),('Saltos de Seda',-452,446)]
if 'bpy' not in globals():
    print(np.min(Z),Z.max(),np.mean(Z>=H))
    for i,(nm,x,y) in enumerate(pueblos):
        print(i+1,nm,round(alt(x,y)),int(at(shore,x,y)),int(at(coast,x,y)),int(at(H,x,y)))
    np.savez('work/geo',Z=Z,H=H,shore=shore)

# Red de caminos con coste por pendiente, pasos elevados sobre los cauces.
import heapq
Puntos=[(x,y) for n,x,y in pueblos]
pasos=[((-98,-720),(38,-720)),((-108,-485),(62,-485)),((-453,65),(-89,65)),((25,65),(410,65)),((82,635),(241,635)),((-780,-70),(-780,67)),((665,146),(665,276))]
for ab in pasos:Puntos.extend(ab)
for i,(x,y) in enumerate(Puntos):
    radius=[32,46,52,39,64,47,36,58,46,59,50,57,39,56,57][i] if i<15 else 14
    d=d2(X,Y,x,y);height=alt(x,y) if i<15 else at(H,x,y)+5
    if i==12:height=22
    if i==7:height-=17
    k=smoothn((radius*1.75-d)/(.85*radius))*smoothn(shore/22)
    Z+=k*(height-Z)
arcos=[(0,10),(0,15),(1,16),(1,13),(1,2),(2,3),(2,13),(3,13),(3,4),(4,5),(4,28),(5,22),(5,23),(6,24),(6,7),(7,8),(7,14),(8,14),(8,26),(9,25),(14,26),(9,10),(9,11),(10,11),(11,15),(11,17),(11,19),(11,25),(12,20),(13,18),(13,22),(13,27),(14,23),(28,24)]
# Conservar las conexiones que corresponden a una misma ribera.
arcos.remove((5,22));arcos.remove((5,23));arcos.remove((6,24))
arcos.extend([(5,24),(6,23),(5,28),(3,27),(12,21)])
def trazar(a,b):
    n=400
    def ind(p):return int(round(p[0]*.1))+200,int(round(p[1]*.1))+200
    x,y=ind(a);u,v=ind(b)
    todo=[(0,0,x,y)]; seen={};costs={(x,y):0}
    while todo:
        _,cost,x,y=heapq.heappop(todo)
        if cost>costs[x,y]:continue
        if (x,y)==(u,v):break
        h=Z[y*2,x*2]
        for dx,dy in ((1,0),(0,1),(-1,0),(0,-1),(-1,1),(1,-1),(1,1),(-1,-1)):
            k=x+dx;j=y+dy
            if k<0 or j<0 or k>n or j>n or shore[j*2,k*2]<8:continue
            ds=14.142 if dx*dy else 10
            t=cost+ds+1.57*(Z[j*2,k*2]-h)**2+max(0,19-shore[j*2,k*2])*.87
            if t<costs.get((k,j),1e9):
                seen[k,j]=(x,y);costs[k,j]=t
                heapq.heappush(todo,(t+10*hypot(u-k,v-j),t,k,j))
    if (u,v) not in seen:return None
    route=[b];k,j=u,v
    while (k,j) in seen:
        k,j=seen[k,j];route.append((k*10-2000,j*10-2000))
    route[-1]=a
    r=np.array(route[::-1],float)
    for _ in range(6):r[1:-1]=.25*r[:-2]+.5*r[1:-1]+.25*r[2:]
    if len(r)*10>d2(*a,*b)*2.15:return None
    return r
rutas=[]
for aa,bb in arcos:
    path=trazar(Puntos[aa],Puntos[bb])
    if path is not None:rutas.append((aa,bb,path))
    else:print('desvío',aa,bb,flush=True)
camino=np.full_like(Z,1e4)
peso=np.zeros_like(Z);meta=np.zeros_like(Z)
for a0,b0,path in rutas:
    ht=np.array([alt(x,y) for x,y in path])
    for _ in range(40):ht[1:-1]=.25*ht[:-2]+.5*ht[1:-1]+.25*ht[2:]
    for (x,y),(x1,y1),z,z1 in zip(path,path[1:],ht,ht[1:]):
        i=int(x/5)+400;j=int(y/5)+400
        idx=np.s_[j-7:j+8,i-7:i+8]
        dx=x1-x;dy=y1-y
        t=clip(((X[idx]-x)*dx+(Y[idx]-y)*dy)/(dx*dx+dy*dy+.0001))
        d=d2(X[idx],Y[idx],x+t*dx,y+t*dy)
        camino[idx]=np.minimum(camino[idx],d)
        w=np.exp(-d*d/64)
        meta[idx]+=(z*(1-t)+t*z1)*w;peso[idx]+=w
Z+=(meta/np.maximum(peso,1e-9)-Z)*smoothn((24-camino)/15)*smoothn(shore/8)
# Margen llana de tierra fina en la laguna.
Z+=smoothn((19-d2(X,Y,-239,-202))/8)*(10.17+.064*(-202-Y)-Z)
dy,dx=np.gradient(Z,5)
slope=np.hypot(dx,dy)
if 'bpy' not in globals():
    print('Rutas',len(rutas))
    for i,(p1,p2) in enumerate(pasos):print(i,p1,p2,[(round(at(shore,*p)),round(alt(*p),1),round(at(H,*p),1))for p in (p1,p2)])
    for a,b,p in rutas:
        al=[alt(x,y) for x,y in p];ma=max(abs(np.diff(al))/np.linalg.norm(np.diff(p,axis=0),axis=1))
        if ma>.5:print(a,b,round(ma,2))

# Relajar los taludes bajo la calzada y perfilar los accesos de cada puente.
for _ in range(37):
    mean=.25*(np.roll(Z,1,0)+np.roll(Z,-1,0)+np.roll(Z,1,1)+np.roll(Z,-1,1))
    Z+=.62*(mean-Z)*smoothn((28-camino)/19)*smoothn(shore/13)
# Margen llana de tierra fina en la laguna.
Z+=smoothn((19-d2(X,Y,-239,-202))/8)*(10.17+.064*(-202-Y)-Z)
dy,dx=np.gradient(Z,5)
slope=np.hypot(dx,dy)
# Dirección artística. Niebla por distancia, sombra solar y frentes.
def animated(input,seq):
    for f,r in seq:
        input.default_value=r;input.keyframe_insert('default_value',frame=f)
def climate(vals):return list(zip((1,673,769,840,960,961,1128,1129,1296,1440),vals))
lluvia=climate([0,0,.46,1,.93,.25,.2,0,0,0])
humedad=climate([0,0,.23,.85,1,.73,.7,.39,.18,.09])
atmos=[(1,.000035),(120,.00006),(121,.00059),(240,.00056),(241,.00037),(384,.00053),(385,.00037),(528,.00034),(529,.00028),(672,.00031),(673,.00042),(960,.00126),(961,.00102),(1128,.00096),(1129,.000248),(1344,.00032),(1345,.00012),(1440,.00005)]
for f,r in lluvia:
    sun.energy=1.94*(1-.83*r);sun.keyframe_insert('energy',frame=f)
skyem=next(t for t in skyMglobal.node_tree.nodes if t.type=='EMISSION')
skytr=skyMglobal.node_tree
tex=next(t for t in skytr.nodes if t.type=='TEX_IMAGE')
skyhue=nd(skytr,'ShaderNodeHueSaturation',{'Color':tex.outputs[0]},-371,120)
animated(skyhue.inputs['Saturation'],[(f,1.07-.85*t)for f,t in lluvia])
animated(skyhue.inputs['Value'],[(f,1.06-.65*t)for f,t in lluvia])
bind(skytr,skyem,0,skyhue.outputs[0])
def mez(t,u,c,d,x,y):
    return nd(t,'ShaderNodeMixRGB',{0:u,1:c,2:d},x,y).outputs[0]
def mult(t,c,d,x,y):return nd(t,'ShaderNodeVectorMath',{0:c,1:d},x,y,operation='MULTIPLY').outputs[0]
def valnode(t,title,seq,x,y):
    v=nd(t,'ShaderNodeValue',{},x,y);v.name=v.label=title
    animated(v.outputs[0],seq);return v.outputs[0]
def mist(t):
    depth=nd(t,'ShaderNodeCameraData',{},-675,-660).outputs['View Distance']
    f=valnode(t,'Bruma',atmos,-686,-810)
    amt=Mth(t,'MULTIPLY',depth,f,-453,-561)
    return Mth(t,'DIVIDE',amt,Mth(t,'ADD',amt,1,-230,-620),-21,-563)
def matland(name,base,texture=0,lit=True,rain=False):
    mat=matsetup(name,base);t=mat.node_tree
    col=nd(t,'ShaderNodeVertexColor',{},-1346,355,layer_name='Esmalte').outputs[0]
    if texture:
        pt=nd(t,'ShaderNodeNewGeometry',{},-1830,40).outputs[0]
        n=nd(t,'ShaderNodeTexNoise',{'Vector':pt,'Scale':texture,'Detail':3.2,'Roughness':.69},-1572,4).outputs[0]
        val=nd(t,'ShaderNodeMath',{0:n,1:1.33,2:.34},-1228,18,operation='MULTIPLY_ADD').outputs[0]
        col=nd(t,'ShaderNodeVectorMath',{0:col,'Scale':val},-981,210,operation='SCALE').outputs[0]
    amt=mist(t)
    if rain:
        water=valnode(t,'Saturación del suelo',humedad,-1207,-276)
        dirt=nd(t,'ShaderNodeAttribute',{},-1169,-520,attribute_name='Arcilla').outputs['Fac']
        wet=Mth(t,'MULTIPLY',water,dirt,-897,-287)
        mud=mez(t,wet,col,mult(t,col,(.45,.225,.148),-818,380),-493,312)
        puddle=nd(t,'ShaderNodeMath',{0:n,1:8,2:-4.43},-838,-32,operation='MULTIPLY_ADD',use_clamp=True).outputs[0]
        col=mez(t,Mth(t,'MULTIPLY',wet,puddle,-607,-127),mud,(.184,.272,.316,1),-278,244)
    rainV=valnode(t,'Lluvia',lluvia,-455,-376)
    tint=mez(t,rainV,(.41,.685,.95,1),(.177,.276,.405,1),42,-350)
    light=mult(t,col,(.516,.551,.66) if lit else (1.,1.,1.),-41,351)
    ambient=mez(t,amt,mult(t,light,mez(t,rainV,(1,1,1,1),(.44,.64,.81,1),-190,-206),128,401),tint,355,320)
    out=nd(t,'ShaderNodeEmission',{0:ambient},584,318).outputs[0]
    if lit:
        direct=mez(t,amt,col,(0,0,0,1),337,48)
        diffuse=nd(t,'ShaderNodeBsdfDiffuse',{0:direct},576,30).outputs[0]
        out=nd(t,'ShaderNodeAddShader',{0:out,1:diffuse},801,190).outputs[0]
    nd(t,'ShaderNodeOutputMaterial',{0:out},1020,184)
    return mat
Dusk=matland('Follaje · sombra de nube','5e9e45',0)
P=matland('Pintura bajo el sol','ffd49a')
pastel=matland('Suelo · seco, barro y charcos','8ada4c',.62,True,True)
roca=matland('Roca tallada','78788b',.42)
def suelo_isla():
    luz=clip(.47+.58*dx+.27*dy)
    pigment=rough(X/118,Y/118)+.48*q+.225*rough(X/20,Y/20)
    verde=blend(blend('14544d','4d9e48',.49+.52*pigment),blend('8cc135','dedf54',.36+.53*pigment),.45+.44*pr+.32*luz)
    otono=smoothn((590-d2(X,Y,1050,490))/330+.26*pr)
    verde=blend(verde,blend('bc7135','ffca51',.55+pigment*.46),otono*.78)
    alpine=smoothn((Y-578)/446+.25*q)*smoothn((Z-56)/136+.25*pr)
    verde=blend(verde,blend('165560','538577',.54+pigment*.35),alpine)
    gd=blend('373863','a6a3b2',.29+.55*luz+.22*q)
    gd=blend(gd,'536594',.48*alpine)
    tint=blend(verde,gd,smoothn((slope-.38)/.53+q*.31))
    tint=blend(tint,blend('efbc71','ffeca2',.52+.45*q),smoothn((7-(Z-H))/5+.35*q))
    tint=blend(tint,'39b5ba',smoothn((1-(Z-H))/4))
    ruta=smoothn((8.6-camino+.96*q)/5.4)
    tint=blend(tint,blend('b78d58','f1d089',.62+q*.42),ruta)
    nieve=smoothn((Z-175)/69+(Y-958)/225+.6*q+.68*pr-.68*np.maximum(0,slope-1))
    nieve=np.maximum(nieve,smoothn((169-d2(X,Y,-189,1012))/94+.21*q))
    hielo=blend(blend('4f74b3','a2c7eb',.28+luz*.62+.2*q),blend('cfe9ff','fffefe',luz),clip(1.45-slope*.84+.23*q))
    tint=blend(tint,hielo,nieve)
    barro=smoothn((15-d2(X,Y,-239,-201))/8)
    tint=blend(tint,blend("998055","dbb677",q*.42+.59),barro)
    ruta=np.maximum(ruta,barro)
    ob=grid('Isla • 4 × 4 kilómetros',val,np.stack((X,Y,Z),axis=-1),tint,pastel)
    ob.visible_shadow=True
    me=ob.data
    ca=me.attributes.new('Arcilla','FLOAT','POINT')
    ca.data.foreach_set('value',np.array(clip(ruta+.8*smoothn((4.7-(Z-H))/2)+.2)*(1-nieve),'f').ravel())
    me.polygons.foreach_set('use_smooth',np.array((slope[:-1,:-1]<.72),dtype=bool).ravel())
    return ob
land=suelo_isla()
cy.max_bounces=1;cy.glossy_bounces=1
cy.light_sampling_threshold=0;cy.sample_clamp_direct=4;cy.sample_clamp_indirect=2;sun.cycles.max_bounces=0

def agua():
    aqua=matsetup('Laguna  /  reflejo del valle y corriente','20cbcf');tr=aqua.node_tree
    source=nd(tr,'ShaderNodeNewGeometry',{},-1370,-50).outputs[0]
    t=nd(tr,'ShaderNodeVectorMath',{0:source,1:(.83,1.72,.014)},-1150,0,operation='MULTIPLY').outputs[0]
    t=nd(tr,'ShaderNodeVectorMath',{0:t,1:(0,0,0)},-970,0,operation='ADD')
    for f in [-120,N]:
        t.inputs[1].default_value=(f*.026,f*.014,f*.043)
        t.inputs[1].keyframe_insert(data_path='default_value',frame=f)
    n=nd(tr,'ShaderNodeTexNoise',{'Vector':t.outputs[0],'Scale':.48,'Detail':1.4,'Roughness':.45},-765,-30)
    d=nd(tr,'ShaderNodeVectorMath',{0:n.outputs[1],1:(.5,.5,.5)},-520,30,operation='SUBTRACT').outputs[0]
    alej=nd(tr,"ShaderNodeCameraData",{},-1020,-342).outputs["View Distance"]
    lejos=nd(tr,"ShaderNodeMath",{0:alej,1:.00152,2:-.19},-829,-337,operation="MULTIPLY_ADD",use_clamp=True).outputs[0]
    d=mez(tr,lejos,d,(0,0,0,1),-495,-69)
    norm=nd(tr,'ShaderNodeVectorMath',{0:d,1:(.082,.082,.04),2:(0,0,1)},-306,17,operation='MULTIPLY_ADD').outputs[0]
    dirv=nd(tr,'ShaderNodeNewGeometry',{},-718,-670).outputs['Incoming']
    fld=nd(tr,'ShaderNodeSeparateXYZ',{0:dirv},-493,-702).outputs[2]
    fac=nd(tr,'ShaderNodeMath',{0:fld,1:-.59,2:.59},-215,-706,operation='MULTIPLY_ADD',use_clamp=True).outputs[0]
    glossy=mez(tr,fac,(.011,.027,.06,1),(.68,.76,.87,1),29,-619)
    refl=nd(tr,'ShaderNodeBsdfAnisotropic',{'Color':glossy,'Roughness':.002,'Normal':norm},300,90).outputs[0]
    c=nd(tr,'ShaderNodeVertexColor',{},-771,392,layer_name='Esmalte').outputs[0]
    conv=nd(tr,'ShaderNodeMath',{0:n.outputs[0],1:1.23,2:.385},-519,492,operation='MULTIPLY_ADD').outputs[0]
    conv=mez(tr,lejos,conv,(1,1,1,1),-400,620)
    c=nd(tr,'ShaderNodeVectorMath',{0:c,'Scale':conv},-261,481,operation='SCALE').outputs[0]
    amt=valnode(tr,'Nubes de agua',lluvia,-362,800)
    c=mult(tr,c,mez(tr,amt,(1,1,1,1),(.34,.38,.51,1),-117,786),95,531)
    lum=nd(tr,'ShaderNodeEmission',{0:c,1:.787},325,370).outputs[0]
    s=nd(tr,'ShaderNodeAddShader',{0:lum,1:refl},593,143).outputs[0]
    nd(tr,'ShaderNodeOutputMaterial',{0:s},844,141)
    turq=blend('115b96','0777b2',clip((shore+480)/378+.091*pr))
    turq=blend(turq,'01b9be',smoothn((shore+172)/154+.11*q))
    turq=blend(turq,'60e7cf',smoothn((shore+54)/57+.19*q))
    turq=blend(turq,'dcfff6',.83*smoothn((4-abs(shore))/4))
    turq=blend(turq,blend('067eb8','19c1bc',.36+.39*pr),.89*smoothn((coast-79)/152)*smoothn(-shore/37))
    turq=blend(turq,'115b96',smoothn((-shore-129)/133))
    o=grid('Costas, afluentes y lagunas',val,np.stack((X,Y,H),axis=-1)[::2,::2],turq[::2,::2],aqua)
    o.visible_glossy=False
    m.disk(0,0,-.2,80000,80000,'115b96',96)
    m.flush('Mar hasta el horizonte',val,aqua)
agua()
print('LISTO: mar y suelo',flush=True)
def vista(f,p,target,l=26,bank=0):
    cam.location=p
    cam.rotation_euler=((V(target)-V(p)).to_track_quat('-Z','Y')@Q((0,0,1),radians(bank))).to_euler()
    camdata.lens=l
    for k in ('rotation_euler','location'):cam.keyframe_insert(k,frame=f)
    camdata.keyframe_insert('lens',frame=f)

# Fustes inclinados, ramas y copas con masas de sombra y pinceladas de hojas.
def palo(a,b,r,s,osc,claro,n=6):
    a=V(a);b=V(b)
    axis=(b-a).normalized()
    side=axis.cross(V((.03,1,.05))).normalized()
    top=axis.cross(side)
    def d(i):return side*cos(i*tau/n)+top*sin(i*tau/n)
    for i in range(n):
        p=d(i);q=d(i+1);t=.44-.46*p.x-.19*p.y
        c=mix(osc,claro,sat(t))
        m.add([a+r*p,a+r*q,b+s*q,b+s*p],[gain(c,.78),gain(c,.78),c,c])
def hoja(p,r,u,c):
    x,y,z=p
    a=V((r*cos(u),r*sin(u),r*ran(-.88,.88)))
    b=V((-a.y*.42,a.x*.42,r*ran(.14,.62)))
    m.add([p-a,p+b,p+a,p-b],[gain(c,.78),gain(c,1.14),c,gain(c,.86)])
def nube(p,rx,ry,rz,cols,detail):
    p=V(p);size=V((rx,ry,rz));n=8 if detail else 6
    rows=[]
    def value(v):
        f=sat(.337+.35*v.z-.28*v.x-.19*v.y+.106*p.z/220)
        c=ramp(cols,smooth(f))
        return gain(c,ran(.81,1.14))
    for j,z in enumerate([-.94,-.42,.36,.88] if detail else [-.86,.098,.85]):
        row=[]
        for i in range(n):
            a=tau*(i+j*.41)/n
            r=sqrt(1-z*z)*ran(.85,1.23)
            t=V((r*cos(a),r*sin(a),z+ran(-.19,.19)))
            row.append((p+t*size,value(t)))
        if rows:
            for k in range(n):
                for seg in ((rows[-1][k-1],row[k-1],row[k]),(rows[-1][k],rows[-1][k-1],row[k])):
                    m.add([v[0] for v in seg],[v[1] for v in seg])
        rows.append(row)
    for r in [rows[0],rows[-1]]:m.add([v[0] for v in r],[v[1] for v in r])
    if detail>=0:
        for k in range((57 if detail==1 else 109) if detail else 18):
            a=ran(-pi,pi);z=ran(-.81,1);r=sqrt(1-z*z)
            v=V((r*sin(a),r*cos(a),z))
            center=p+v*size*ran(.89,1.16)
            c=gain(value(v),ran(.68,1.32))
            length=rx*ran(.061,.235)
            hoja(center,length,ran(-pi,pi),c)
            if k%2:
                hoja(center+V((.33,.1,.24))*length,length*.74,a,choice((c,gain(c,1.19))))
paletas=[
('0a3548','125458','227e54','61b342','bddd47'),
('153759','166468','168369','36b978','a3e17a'),
('28324a','326747','71a43a','aad82d','f4ed66'),
('44334a','835035','d8892e','feb82d','ffed72'),
('152e45','185763','238774','68b87b','c4d983')]
def tree(id,c,dist,kind):
    nearness=2 if dist==0 else (1 if dist==1 else 0)
    col=[mix(k,'7bcbeb',[0,.029,.062,.238][dist]) for k in paletas[c]]
    trunk=mix('271c34','6dbada',[0,.081,.074,.22][dist])
    bark=mix('7c593d','86cceb',[0,.063,.23,.45][dist])
    v=V((ran(-20,20),ran(-11,11),88))
    j=V((v.x*.17-7,v.y*.3,47))
    if kind!=1:
        palo((0,0,-25),j,10.1,6.3,trunk,bark)
        palo(j,v,6.5,5.4,trunk,bark)
        if dist==0:
            for t in range(6):palo((26*sin(t*1.05),26*cos(t*1.05),-4),(0,0,18),2.5,6,trunk,bark,4)
    else:v=V((0,0,-13))
    n=[8,6,4,3][dist]
    for i in range(n+1):
        a=tau*i/n+.12
        r=ran(35,66) if i<n else 0
        u=v+V((r*cos(a),r*sin(a),ran(21,67) if i<n else 86))
        b=v*.86+V((r*.63*cos(a),r*.66*sin(a),ran(8,22)))
        if kind!=1:
            palo(v*.89,b,3.9,2.81,trunk,bark,4)
            palo(b,u,3.26,1.33,trunk,bark,4)
        w=ran(34,52) if i<n else 62
        nube(u,w,w*ran(.78,1.28),w*ran(.64,.93),col,nearness)
        if dist<2:
            for k in range(3 if not dist else 1):
                p=V((cos(a+k*2)*w*.72,sin(a+k*2)*w*.81,w*ran(-.29,.68)))
                nube(u+p,w*.49,w*.53,w*.41,col,nearness)
    return m.flush('Roble silvestre  '+str(id),woods,Dusk)
trees={}
def plant(x,y,z,h,c,kind=0,dist=None):
    global m
    if dist is None:
        dist=0 if hypot(x,y)<1450 else (1 if hypot(x,y)<3430 else (2 if hypot(x,y)<5360 else 3))
    k=(c,kind,dist)
    if k not in trees:
        piedras=m
        m=Paint()
        o=tree(len(trees),* (c,dist,kind))
        trees[k]=o
        m=piedras
    else:
        o=put(bpy.data.objects.new(('Arbusto' if kind else 'Roble')+'  /  '+str(c),trees[k].data),woods)
        o.visible_shadow=True
    o.rotation_euler.z=ran(-.36,.29)
    o.scale=(h/210,h/210,h*ran(.88,1.18)/210*(.65 if kind else 1))
    o.location=(x,y,z)
    o.visible_glossy=True;return o
def molino(x,y,z,f,a):
    p=ctrl('Cerro del molino',(x,y,z),g=homes);p.scale=(f,)*3;p.rotation_euler.z=a
    for h,s,r,rt,c1,c2 in [
        (-70,120,112,105,'464663','757684'),(48,10,111,110,'574450','b87335'),
        (56,255,103,76,'e0bd91','fff6d9'),(167,8,100,99,'733d35','96604b'),
        (289,17,91,96,'342b4a','6c4b4c'),(306,8,96,90,'d5833f','ffe7a1'),
        (314,82,76,71,'966040','ffdfb0'),(393,16,102,111,'482341','7f3d3f'),
        (405,70,113,50,'933348','c54531'),(471,69,53,18,'ce4826','ee8548'),
        (535,39,19,2,'61384a','efac44')]:
        m.shaft(0,0,h,s,r,rt,c1,c2,14)
    for j in range(10):
        t=j*tau/10
        for h in [85,204,335]:
            for w,c in [(.127,'856154'),(.087,'253956')]:
                m.add([pol(108-v*.089+(2 if w==.087 else 0),t+o,v) for o,v in [(-w,h),(-w,h+42),(0,h+53),(w,h+42),(w,h)]],c)
        palo(pol(104,t,10),pol(79,t,294),6,5,'3e2f38','bd7b52',4)
    palo((0,0,351),(0,-152,351),22,18,'3e2e45','e6a357')
    m.flush('Molino de cal y terracota',homes,Dusk,p)
    velas=ctrl('Eje de las aspas',(0,-143,351),p,homes)
    for j in range(4):
        a=j*pi/2
        def blade(u,v,d=0):return (u*cos(a)-v*sin(a),d,v*cos(a)+u*sin(a))
        palo(blade(0,0),blade(0,263),9,6,'443544','875042')
        palo(blade(53,105),blade(57,252),4,3,'734334','b07a4e')
        for i in range(10):
            h=94+i*16
            m.add([blade(3,h,2),blade(53,h,8),blade(57,h+15,11),blade(4,h+15,2)],['fce8b5','fff7d7','ffe5ad','fffade'] if i not in (1,8) else 'bb4a31')
            palo(blade(-9,h),blade(61,h),2,2,'8a4d32','b78457',4)
    palo((0,-19,0),(0,12,0),20,20,'6a4132','f79a4b')
    m.flush('Velas de lino',homes,P,velas)
    for k in range(-140,N+40,12):eul(velas,k,0,k*.89+21+8*sin(k*.021),0)
# Atlas del bosque. Los puntos son editables en modo Edición y mantienen
# escala, variedad y posición al cambiar el modelo de un espécimen.
def estancias(prototipo,coords,g,name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([p[:3] for p in coords],[],[]);mesh.update()
    a=mesh.attributes.new('Porte','FLOAT','POINT')
    a.data.foreach_set('value',np.array([p[3] for p in coords],'f'))
    o=put(bpy.data.objects.new(name,mesh),g)
    prototipo.hide_render=True;prototipo.hide_set(True)
    tr=bpy.data.node_groups.new(name,'GeometryNodeTree')
    tr.interface.new_socket(name="Geometry",in_out="INPUT",socket_type="NodeSocketGeometry")
    tr.interface.new_socket(name="Geometry",in_out="OUTPUT",socket_type="NodeSocketGeometry")
    pts=nd(tr,'NodeGroupInput',{},-650,280)
    pref=nd(tr,'GeometryNodeObjectInfo',{'Object':prototipo},-686,99)
    a=nd(tr,'GeometryNodeInputNamedAttribute',{'Name':'Porte'},-637,-182,data_type='FLOAT')
    rot=nd(tr,'ShaderNodeCombineXYZ',{2:Mth(tr,'MULTIPLY',a.outputs[0],13.4,-404,-99)},-222,-105)
    inst=nd(tr,'GeometryNodeInstanceOnPoints',{'Points':pts.outputs[0],'Instance':pref.outputs['Geometry'],'Scale':a.outputs[0],'Rotation':rot.outputs[0]},55,164)
    nd(tr,'NodeGroupOutput',{0:inst.outputs[0]},287,117)
    o.modifiers.new('Bosque','NODES').node_group=tr
    return o
def abeto(nieve):
    palo((0,0,-31),(0,0,173),8,2.5,'332842','765140')
    for j in range(6):
        z=33+j*25;r=49-j*6
        for i in range(9):
            a=i*tau/9+j*.91
            def dt(t,l,b):return (l*r*cos(t),l*r*sin(t),z+b)
            p=dt(a,ran(.9,1.3),ran(-9,6))
            l=dt(a-.57,.68,8);d=dt(a+.57,.68,8)
            base='102b45' if not nieve else '1e3c66'
            luz=choice(['2c7a6a','105f57','67ad72']) if not nieve else '99b9e2'
            m.add([p,d,(0,0,z+65),l],[base,luz,luz,base])
            if nieve:
                m.add([(p[0]*.93,p[1]*.93,p[2]+5),V(d)+V((0,0,3)),(0,0,z+67),V(l)+V((0,0,3))],['71a0d7','c8e2ff','ffffff','eef5ff'])
    return m.flush('Pícea blanca' if nieve else 'Cedro',woods,Dusk)
def piedra():
    n=choice((6,7,8));off=ran(0,6);flag=random.random()
    vals=[ran(.72,1.21)for i in range(n)]
    for j,(z,w) in enumerate(((-.45,1),(.39,.95),(.76,.67),(.89,.4))):
        row=[]
        for i in range(n):
            a=i*tau/n+off+j*.12; r=w*vals[i]
            row.append((cos(a)*r+z*.19,sin(a)*r*.77,z+ran(-.135,.135)))
        if j:
            for i in range(n):
                c=gain(['38375a','535672','78778c','9b97a1'][j],ran(.62,1.16))
                hi='99b835' if j==3 and flag<.65 else gain(c,1.18)
                m.add([prev[i-1],prev[i],row[i],row[i-1]],[gain(c,.65),gain(c,.65),hi,hi])
        prev=row
    m.add(row,'adce44' if flag<.65 else '8b8ca0')
    return m.flush('Pizarras',val,roca,shadow=True)
bosques=[[] for k in range(10)]
rng=np.random.default_rng(187)
def monte():
    random.seed(639)
    aa,bb=np.nonzero((shore>7)&(camino>10)&(Z<305)&(slope<1.6))
    t=rng.choice(len(aa),73000,replace=False)
    x=X[aa[t],bb[t]]+rng.uniform(-2.5,2.5,len(t))
    y=Y[aa[t],bb[t]]+rng.uniform(-2.5,2.5,len(t))
    dens=rough(x/183,y/185)+.42*rough(x/64,y/63)
    dens+=.83*clip((540-d2(x,y,982,417))/260)+1.1*clip((621-d2(x,y,-1150,313))/461)
    dens-=.46*clip((498-d2(x,y,-540,-521))/346)
    usado=set()
    for i,(u,v) in enumerate(zip(x,y)):
        cell=(int((u+2048)/12),int((v+2048)/12))
        if any(hypot(u-a,v-b)<r for a,b,r in [(-238,-200,28),(-189,1012,56),(-511,-568,44),(-196,420,51),(830,461,30)]):continue
        if cell in usado or min(hypot(u-a,v-b) for a,b in Puntos)<59:continue
        z=alt(u,v);s=at(slope,u,v)
        if s>.75 or random.random()<.105:
            if random.random()<.775:continue
            h=ran(2.4,8.2)*(1+min(1.22,s*s));
            if z>210 or s>1.22:continue
            k=choice((7,8,9));z-=h*.12
        else:
            if random.random()>.128+sat(dens[i]*.66+.076)*.94:continue
            h=ran(9.1,22.4)/210
            if v>644 and z>150+ran(-34,52):k=6
            elif v>532 and random.random()<.65 or u<-960 and v>150:k=5
            elif u>620 and v>190:k=choice([0,2,3,3,3,3])
            else:k=choice([0,0,0,0,1,1,2,4,4,3] if v<100 else [1,1,0,4,4])
        usado.add(cell);bosques[k].append((u,v,z,h))
    for k,pts in enumerate(bosques):
        ob=tree(k,k,2,0) if k<5 else abeto(k==6) if k<7 else piedra()
        estancias(ob,pts,woods if k<7 else val,'Rodales %02d   •   %d ejemplares'%(k+1,len(pts)))
monte()
print('LISTO dosel',list(map(len,bosques)),flush=True)

# Carpintería y arquitectura playera
random.seed(315)
def caja(x,y,z,w,d,h,c,t=None):
    v=[(x+i*w*.5,y+j*d*.5,z) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    b=[(p,q,z+h) for p,q,_ in v]
    m.add(b,t or gain(c,1.07))
    for i in range(4):
        u=gain(c,.71 if i%2 else 1)
        m.add([v[i-1],v[i],b[i],b[i-1]],u)
    m.add(v[::-1],gain(c,.56))
def casa(x,y,z,w,roof,ang,tag):
    h=w*1.45;d=w*.77
    madera='683d42';yeso='ffebbd'
    caja(0,0,-w*1.5,w*1.99,d*2,w*1.69,'655969')
    caja(0,0,w*.17,w*2,d*2,h-w*.17,yeso)
    for s in [-1,1]:
        m.add([(-w,s*d,h),(w,s*d,h),(0,s*d,h+w*.93)],yeso)
        def techo(r,u):return (s*r*w,d*u,h+w*(1.03-.98*r+.29*max(0,r-.83)))
        for i in range(8):
            a=i*.158;b=a+.158
            m.add([techo(a,-1.297),techo(b,-1.297),techo(b,1.297),techo(a,1.297)],[gain(roof,v*(1 if s<0 else .69)) for v in [1,.894,.85,1.05]])
        for j in [-1,1]:
            palo(techo(0,j*1.29),techo(1.22,j*1.29),w*.048,w*.047,madera,'ffe09a',5)
            caja(w*s,d*j,0,w*.09,w*.09,h,madera)
        for i in [-1,0,1]:
            x1=i*w*.68
            caja(x1,s*d,0,.05*w,.09*w,h*1.93 if i==0 else h*1.22,madera)
            for j in [0,1]:
                p=s*d*1.043
                if not i and not j:
                    caja(0,p,0,.43*w,.084*w,.68*w,'432839')
                    caja(.045*w,p*1.045,.054*w,.323*w,.084*w,.58*w,'905043')
                    continue
                caja(x1,p,w*(.32+.6*j),w*.312,w*.056,w*.39,'56383c')
                caja(x1,p*1.054,w*(.34+.6*j),w*.224,w*.056,w*.322,'ffb751' if j else '394361')
                caja(x1,p*1.094,w*(.34+.6*j),w*.02,w*.044,w*.322,madera)
        for j in [0,.77,1.41]:
            caja(0,s*d,j*w,w*2.11,w*.116,.078*w,madera)
            caja(s*w,0,j*w,.09*w,d*2.11,.078*w,madera)
        for j in [-1,1]:
            caja(s*w*1.02,d*j*.54,w*.92,w*.082,w*.35,w*.43,'313550')
    palo((0,-d*1.43,h+w*1.062),(0,d*1.43,h+w*1.062),w*.056,w*.061,'733e40','ffc074',6)
    caja(w*.51,d*.4,h+w*.35,w*.289,w*.28,w*.76,'9d7160')
    caja(w*.51,d*.4,h+w*1.05,w*.349,w*.31,w*.12,'504055')
    o=m.flush(tag,homes,Dusk,pos=(x,y,z-.24));o.rotation_euler.z=ang
def torre(x,y,z,w,num):
    h=4.96*w
    c=['fbf1c6','a6a4b6','fff3ce','ccceb9'][num%4]
    roof=['bc3541','284066','11919d','6c3965'][num%4]
    for t,th,r,rt,col in [(-1.9,2.44,1.05,1.13,'4d536d'),(.54,.22,1.16,1.12,'c69360'),(.76,3.44,1,.724,c),(2.1,.49,.94,.91,roof),(4.17,.32,.88,1.05,'5b4246'),(4.45,.14,1.16,1.16,'dfa357'),(4.57,1,.651,.631,'ffcd69'),(5.54,.14,1,1.01,'494264'),(5.66,.77,1,.37,roof),(6.4,.566,.37,.12,roof),(6.96,.75,.067,.032,'ffd069')]:
        m.shaft(0,0,t*w,th*w,w*r,w*rt,col,gain(col,1.18),16)
    for i in range(12):
        a=tau*i/12
        palo(pol(.732*w,a,4.5*w),pol(.731*w,a,5.58*w),w*.045,w*.045,'593c48','895c48')
        palo(pol(1.065*w,a,4.5*w),pol(1.065*w,a,4.89*w),w*.036,w*.026,'493549','b69368')
        palo(pol(1.065*w,a,4.88*w),pol(1.065*w,a+tau/12,4.88*w),.029*w,.029*w,'4c3150','ffbf66')
        for v in [1.08,2.97]:
            r=(1.09-.078*v)*w
            m.add([pol(r-u*.077*w,a+t,w*(v+u)) for t,u in [(-.106,0),(-.1,.4),(0,.56),(.1,.4),(.102,0)]],'303455')
    m.flush('Torre de guardia',homes,Dusk,pos=(x,y,z))
    if not num:
        for j in range(10):m.pin(0,0,5*w,.72*w,w*.55,(2.,1.,.35),(4.,2.,.5))
        m.flush('Linterna del faro',homes,Glow,pos=(x,y,z))
def acueducto(a,b):
    p=V((*a,alt(*a)));q=V((*b,alt(*b)));length=(p-q).length
    n=round(length/24)
    def eje(t):return p.lerp(q,t)+V((0,0,2.9*sin(pi*t)+.29))
    def v(t,d,z=0):return eje(t)+(q-p).cross(V((0,0,1))).normalized()*d+V((0,0,z))
    for i in range(n):
        u=i/n;t=(i+1)/n
        for k in range(8):
            j=(i+k/8)/n;l=j+1/(8*n)
            m.add([v(j,-5.4),v(j,5.4),v(l,5.4),v(l,-5.4)],gain('dca564',ran(.7,1.04)))
        for s in [-1,1]:
            d=4.92*s
            for k in range(2):
                j=u+k/(2*n)
                palo(v(j,d,-.4),v(j,d,1.94),.36,.259,'442b42','d76a37',6)
                m.pin(*v(j,d,1.92),.47,.35,'ce762e','ffda90')
            for r in (.59,1.49):palo(v(u,d,r),v(t,d,r),.146,.146,'882f36','d85529',4)
            p0=v(u,d,-.32);p1=v(t,d,-.32)
            palo(p0,p1,.67,.7,'393b52','87482e',5)
            if 0<i<n:
                m.shaft(p0.x,p0.y,p0.z-44,43.8,1.64,1.16,'44334a','a99083')
                m.shaft(p0.x,p0.y,p0.z-3,3.03,1.13,2.28,'a78272','ebc097')
            for k in range(8):
                j=(i+k/8)/n;l=(i+(k+1)/8)/n
                p2=v(j,d,-10+8.43*sin(pi*k/8)**.51)
                p3=v(l,d,-10+8.43*sin(pi*(k+1)/8)**.51)
                m.add([v(j,d),v(l,d),p3,p2],['a89990','c3b19a','756782','6f6071'])
                palo(p2,p3,.31,.31,'78677c','d3b697',4)
        if 0<i<n and i%3==0:
            d=3.67*(-1 if i%2 else 1)
            pos=v(u,d,.01)
            caja(*pos,1.8,1.91,1.33,'814938')
            caja(*(pos+V((0,0,1.28))),1.9,1.95,.156,'e8ac59')
    m.flush('Puente del estuario  •  %d m'%length,homes,Dusk)
for a,b in pasos:acueducto(a,b)
techos=['d65433','bd3940','c5523e','315685','247178','423c65','e5782f']
ocupados=[]
def encima_puente(x,y,radio=0):
    for (a,b),(u,v) in pasos:
        t=sat(((x-a)*(u-a)+(y-b)*(v-b))/((u-a)**2+(v-b)**2))
        if hypot(x-a-(u-a)*t,y-b-(v-b)*t)<radio+8:return True
    return False
def poblado(i):
    nombre,x,y=pueblos[i]
    z=alt(x,y);r=34
    if i in (11,13):
        molino(x,y,z,.058 if i==11 else .049,-.31)
    elif i in (2,6,8,10,12):
        for j in range(12):
            a=tau*j/12;u=x+17*cos(a);v=y+17*sin(a)
            if i==12 and abs(v-65)<7:continue
            h=ran(7,18)
            m.shaft(u,v,alt(u,v)-3,h+3,2.42,1.52,'605675','b1b1bd')
            m.shaft(u,v,alt(u,v)+h,1.08,2.11,2.42,'bca173','ffe37b')
            if j%3:m.pin(u,v,alt(u,v)+h+1,6,1.72,'386c9b','68f4fe')
        m.flush('Menhires de '+nombre,homes,roca,shadow=True)
        if i in (6,12):torre(x,y,z,6.4,1 if i==6 else 2)
    else:torre(x,y,z,7.6 if i==0 else 5.9,i)
    ocupados.append((x,y,9))
    count=0
    for j in range(169):
        
        az=j*2.39996323; radius=ran(22,91)
        u=x+cos(az)*radius;v=y+sin(az)*radius
        w=ran(3.6,6.45)
        if encima_puente(u,v,w*1.56):continue
        if i==11 and v<y-8 and abs(u-x)<32:continue
        if i==6 and v<y-6:continue
        if at(camino,u,v)<w+6 or at(shore,u,v)<14 or at(slope,u,v)>.328 or any(hypot(u-a,v-b)<(r+w)*1.44 for a,b,r in ocupados):continue
        ocupados.append((u,v,w))
        casa(u,v,alt(u,v),w,techos[choice([0,1,2,6]) if i in (0,1,11,13,14,10)else choice([3,4,5,1])],ran(-.52,.51)+choice([0,0,1.57]),nombre)
        count+=1
        if count>=(4 if i in (0,2,6,8,10,12) else 14 if i in (1,5,7,9) else 9):break
for i in range(len(pueblos)):poblado(i)
for x,y,a in [(-579,-458,.42),(-422,-488,-.81),(-813,-988,.68),(616,-316,-.29),(1181,-26,.83)]:
    molino(x,y,alt(x,y),.042,a)
print('LISTO poblados',len(ocupados),flush=True)

random.seed(316)
def flor(x,y,z,h,hue):
    v=V((x,y,z));r=h*ran(.172,.367)
    a=ran(-1,1);u=V((x+a*h*.27,y+h*ran(-.14,.16),z+h))
    m.add([v-V((.009,0,0)),u,v+V((.009,0,0))],['294e36','d4e753','5e972e'])
    n=5;ph=ran(0,6)
    for j in range(n):
        t=tau*j/n+ph
        d=V((cos(t),sin(t)*.81,.338+.622*sin(t)))
        e=V((-sin(t),cos(t)*.76,cos(t)*.54))
        m.add([u,u+(d*.647+e*.423)*r,u+d*r,u+(d*.704-e*.422)*r],[hue[0],hue[1],hue[1],hue[1]])
    m.add([u+V((r*.293*cos(tau*j/5),r*.25*sin(tau*j/5),r*(.118+.213*sin(tau*j/5)))) for j in range(5)],hue[2])
# Prados. Cada grupo tiene una fase de brisa distinta. Escala en metros.
petalos=[('ffb347','fffdf8','ff9d16'),('d0e6ff','ffffff','ffa613'),('ff5221','ffc232','d98320'),('5623bb','c198ff','ffdbfa'),('da5c65','ffcaee','ffeaa4'),('3d59c4','9cc2ff','ebf9fc')]
def brisa(o,phase,ampl,base=0,arbol=False):
    o.shape_key_add(name='Reposo',from_mix=False)
    q=o.shape_key_add(name='Ráfaga',from_mix=False)
    co=np.empty(len(q.data)*3,'f');q.data.foreach_get('co',co)
    co=co.reshape(-1,3)
    w=np.maximum(0,co[:,2]-base)
    w=w/200 if arbol else clip(w*3.5)
    wave=w*w*ampl*(.64+.32*np.sin(co[:,1]*(.042 if arbol else 1.07))+.26*np.cos(co[:,0]*(.08 if arbol else .73)))
    co[:,0]+=wave;co[:,1]+=.42*wave
    q.data.foreach_set('co',co.ravel());q.slider_min=-1.
    for f in range(0,N+9,7):
        q.value=(.6*sin(f*.091+phase)+.4*sin(f*.174+phase*.64))*(.77+.23*sin(f*.028))
        q.keyframe_insert('value',frame=f)
def prado(x0,y0,w,d,n,k):
    for g in range(4):
        for j in range(n//4):
            x=ran(-w,w);y=ran(-d,d)
            u=x0+x;v=y0+y;z=alt(u,v)
            if z<at(H,u,v)+.031 or at(slope,u,v)>.59 or (k!=1 and at(camino,u,v)<4.4):continue
            if k==1 and abs(x)<2.4 and y>-6:continue
            t=sin(u*.85+cos(v))*.22+cos(v*1.6-u*.51)*.244+.51
            c1=mix('195841','7aa31c',sat(t));c2=mix('72bc38','f6f363',sat(.28+t*.76))
            if k==1:c1=mix('426545','c1802d',t);c2=mix('d5ac42','fff3a8',t)
            if k==2:c1=mix('732937','b57327',t);c2=mix('e85e2e','ffca47',t)
            h=ran(.13,.378)*(1+.39*t)
            if k==1:h*=1.73
            for i in range(5):
                a=i*tau/5;dx=ran(.1,.48)*cos(a);dy=ran(.1,.4)*sin(a)
                ht=h*ran(.44,1.28);l=ran(.018,.057)
                p=(x+dx*.26,y+dy*.26,z-.069)
                e=V((l*cos(a+1.3),l*sin(a+1.3),0))
                m.add([V(p)-e,V(p)+e,(x+dx+.074,y+dy,z+ht)],[c1,c1,gain(c2,ran(.82,1.27))])
            if k!=1 and j%4==0:
                c=choice([0,0,0,0,1,1,5,3,3,5,5] if t<.73 else [0,1,3,3,3,4,2])
                flor(x,y,z-.027,h*1.27,petalos[c])
            if k==1 and j%6==0:
                palo((x,y,z-.045),(x+.124,y,z+h),.011,.005,'67582c','ffd560',3)
                for j in range(8):
                    a=tau*j/7
                    m.add([(x+.122,y-.023,z+h),(x+.21+.12*sin(a),y+.088*cos(a),z+h+.18),(x+.12,y+.023,z+h+.32)],['aa7032','ffc455','fff6a2'])
        o=m.flush('Ribera · carrizos' if k==1 else 'Hierbas del monte · '+str(g),plaza,Dusk,pos=(x0,y0,0))
        brisa(o,g*1.17,.125 if k==0 else .24,alt(x0,y0)-.3)
prado(-511,-563,15,13,8200,0)
prado(-239,-204,8,5.8,1150,1)
prado(835,458,14,15,3480,2)
prado(-552,-1441,12,11,1600,0)
# Ejemplares de primer plano
for a,b,h,c in [(-522,-554,15,0),(-530,-532,22,2),(-492,-544,19,1),(-486,-536,12,2),(-527,-557,14,0),(-539,-526,12,3),(-500,-529,11,4),(-566,-1449,17,0),(-512,-1442,11,2),(-251,-205,13,2),(-230,-203,12.4,0),(-224,-206,14,1),(-245,-209,12.1,4)]:
    plant(a,b,alt(a,b),h,c,dist=0)
for i in range(167):
    x=ran(799,871);y=ran(431,519)
    if abs(x-835)<4.6 or at(slope,x,y)>.6 or at(camino,x,y)<5:continue
    plant(x,y,alt(x,y),ran(6.6,25),choice((0,2,3,3,3,3)),dist=0 if i<25 else 1)
for i in range(132):
    a=ran(0,tau);r=ran(24,67)
    x=-189+r*cos(a);y=1012+r*sin(a)
    if abs(x+189)<12 and y<1012:continue
    if at(slope,x,y)>.85 or at(camino,x,y)<6:continue
    oo=put(bpy.data.objects.new('Pino de la garganta',next(b for b in woods.objects if b.name.startswith('Pícea')).data),woods)
    oo.location=(x,y,alt(x,y));oo.scale=(ran(.05,.122),)*3
    oo.rotation_euler.z=a
for (c,k,d),o in trees.items():
    if d<2:brisa(o,c*.52,5.4,0,True)
# Hierbas de campo en macizos instanciados.
for i in range(126):
    a=ran(-pi,pi);r=ran(.1,2.5)
    x=r*sin(a);y=r*cos(a)
    c=choice(['c6e848','81d03c','8ad048','fbfaaf'])
    h=ran(.26,.66)
    m.add([(x-.098,y,-.22),(x+.093,y,-.19),(x+ran(-.47,.46),y+.12,h)],['31602e','538f1a',c])
    if i%8==0:flor(x,y,0,h+.12,petalos[choice([0,0,1,5])])
proto=m.flush('Macizo de ladera',plaza,Dusk)
j,i=np.nonzero((shore>7)&(slope<.24)&(camino>7)&(Z<128)&(Y<812)&(d2(X,Y,-239,-202)>15))
s=rng.choice(len(j),min(len(j),18100),replace=False)
estancias(proto,[(X[y,x],Y[y,x],Z[y,x]-.06,ran(.73,1.48)) for y,x in zip(j[s],i[s])],plaza,'Flores silvestres')
print('LISTO prados',flush=True)

# Saltos de agua en la cabecera del lago.
def garganta():
    x,y,z=-192,423,62
    for j in range(44):
        x1=x+ran(-59,60)
        y1=y+ran(-8,51)+.16*(x1-x)
        if abs(x1-x)<24 and y1<y+13:continue
        h=z+ran(-24,16)
        r=ran(11,23)
        for n in range(4):
            base=h-62+n*15
            m.shaft(x1,y1,base,16,r*(1.13-n*.088),r*(1.055-n*.081),'30375b','898699',8)
        m.shaft(x1,y1,h-2,2.6,r*.94,r*.86,'34524d','96c93f',8)
        m.disk(x1,y1,h+.57,r*.86,r*.86,'a2c54d',8)
        if j%5:plant(x1,y1,h+.43,ran(9,22),choice([0,1,2,4]),dist=1)
    m.shaft(x,y,z-61,61,33,22,'364564','a6abac',12)
    m.disk(x,y,z+.013,22,22,"50c8bf",12)
    m.flush('Salientes de basalto',val,roca,shadow=True)
    def fall(u,t):return (x+u+sin(u*1.5+t*4)*.16,y-18-15*(1-exp(-9*t))-8*t,z+.61-52.73*t**1.65)
    for u0,u1 in [(-18,-11),(-10.7,-9.1),(-8.8,5),(5.4,10.6),(11,12.5),(15.1,18.8)]:
        for k in range(7):
            v=u0+(u1-u0)*k/7;w=v+(u1-u0)/7
            f=ran(.75,1.31)
            def b(t):
                return gain(alpha(t,[(0,'30e4c6'),(.13,'ddffff'),(.32,'77d6fe'),(.64,'31aadb'),(.89,'adeffe'),(1,'fdffff')]),f)
            for i in range(21):
                j=i/21;l=(i+1)/21
                m.add([fall(v,j),fall(w,j),fall(w,l),fall(v,l)],[b(j),b(j),b(l),b(l)])
    m.flush('Catarata del lago',val,Glow)
    for j in range(6):
        for k in range(25):
            u=ran(-17,17);t=ran(.26,.848);w=ran(.046,.32);h=ran(.019,.083)
            m.add([fall(u,t),fall(u+w,t),fall(u+w,t+h),fall(u,t+h)],['cfffff','f4ffff','9decff','8ef6ff'])
        ob=m.flush('Agua en caída libre',wind,Glow)
        for f in range(0,N+30,21):
            a=f+j*3
            loc(ob,a,0,-.49,1.2);loc(ob,a+20,0,-2.24,-8.41)
    for j in range(4):
        for k in range(27):
            p=V(fall(ran(-21.,21.),1))+V((0,ran(-6,1.15),.22));r=ran(.83,3.88)
            nube(p,r*1.68,r*1.26,r,('249ac6','55c8f5','c2f8ff','ffffff'),-1)
            m.disk(p.x,p.y-2,10.1,r*2.6,r*1.76,'a3f3ff')
        ob=m.flush('Espuma del salto',wind,Glow)
        for f in range(0,N+6,6):loc(ob,f,.46*sin(f*.12),sin(f*.15+j),.47*sin(f*.29+j))
garganta()

# Vida del lago. El salto balístico gira en la dirección de la velocidad.
fauna=group('08   Peces, aves e insectos',isles)
frente=group('09   Lluvia · ondas · ventisca',isles)
def periodo(o,a,b):
    for f,v in ((a-1,True),(a,False),(b,False),(b+1,True)):
        key(o,'hide_render',f,v)
        key(o,'hide_viewport',f,v)
def ondas(x,y,z,r,col,arcs=25):
    for j in range(arcs):
        a=tau*j/arcs;b=tau*(j+1)/arcs
        m.add([(x+r*s*cos(t),y+r*s*sin(t),z) for s,t in [(1,a),(1,b),(.93,b),(.93,a)]],col)
def carpas():
    for j,(f0,x,y,sign,w) in enumerate([(466,-239.33,-194.6,1,.83),(481,-238.6,-193.7,-1,.74),(496,-239.15,-195.92,1,.59),(835,-239,-194.25,-1,.68)]):
        # Cuerpo fusiforme, opérculos, rayos de la cola y aletas.
        for i,(a,r) in enumerate([(-.41,.023),(-.24,.076),(-.1,.128),(.11,.14),(.26,.107),(.34,.064),(.38,.01)]):
            row=[V((a,r*.62*sin(tau*k/10),r*cos(tau*k/10))) for k in range(10)]
            if i:
                for k in range(10):
                    h=cos(tau*(k-.5)/10)
                    c=mix('fff4a1','f37815',sat(.56+.65*h))
                    if i in (2,4) and h>-.56:c='fe4719'
                    if i==3:c='fefade'
                    m.add([old[k-1],old[k],row[k],row[k-1]],c)
            old=row
        for s in [-1,1]:
            m.add([(-.32,0,0),(-.59,.03,s*.179),(-.51,0,0)],['ce4c1a','ffc32e','f85c11'])
            m.add([(.13,s*.058,0),(-.06,s*.2,-.136),(-.13,s*.063,-.03)],['d6410f','ffb333','e86b12'])
            nube((.257,s*.062,.025),.024,.018,.023,['120e21','23253d','ffdd64'],-1)
        m.add([(-.154,0,.069),(-.216,0,.22),(.083,0,.115)],'fb7527')
        o=m.flush('Carpa de fuego',fauna,P)
        o.scale=(w,)*3
        for f in range(f0-4,f0+25):
            t=(f-f0)/24
            loc(o,f,x+sign*(t-.4)*3.36,y+t*.85,10+3.89*t-4.905*t*t)
            eul(o,f,11*sin(t*13),-math.degrees(atan2(3.89-9.81*t,3.36)),14 if sign==1 else 166)
        periodo(o,f0-4,f0+24)
        for off in [0,19]:
            t=off/24
            for k in range(2):ondas(0,0,0,.82-k*.175,'c8faff')
            for k in range(16):
                a=k*tau/16
                m.pin(.5*cos(a),.5*sin(a),0,ran(.19,.59),.029,'49c7dd','c8ffff',4)
            oo=m.flush('Estela de la carpa',fauna,Glow,pos=(x+sign*(t-.4)*3.36,y+t*.85,10.012))
            for f,s,h in [(0,.1,.21),(4,.46,.89),(15,1.22,.01),(22,1.62,.01)]:
                key(oo,'scale',f+off+f0,(s,s,h))
            periodo(oo,off+f0,off+f0+21)
carpas()
def golondrinas():
    for i in range(17):
        p=ctrl('Bando · vencejo',g=fauna)
        nube((0,0,0),.73,.213,.224,['142137','272446','ffedd5'],-1)
        for s in [-1,1]:m.add([(-.45,0,0),(-1.12,s*.28,0),(-.45,s*.17,.176)],'142337')
        m.pin(.51,0,.03,.17,.17,'753821','ff9667',4)
        m.flush('Pecho blanco',fauna,Dusk,p)
        for s in [-1,1]:
            m.add([(0,s*.1,0),(.22,1.21*s,.42),(-.39,s*2.36,.46),(-.55,s*.9,.166),(-.43,0,0)],['e2fbff','253559','122440','244462','cedaf4'])
            o=m.flush('Ala en hoz',fauna,Dusk,p)
            for f in range(0,N+6,3):eul(o,f,s*28*sin(f*.39+i*3.66),0,0)
        t=ran(-1,1);b=ran(-8,7)
        if i<6:
            a=(-552+21*t,-1493+b,58+b);f0=159
        elif i<12:
            a=(-182+35*t,343+b,47+9*t);f0=420
        else:a=(65+48*t,32+b,54-16*t);f0=648
        for f in range(0,N+16,12):
            u=(f-f0)*.007
            pos=V(a)+V((81*sin(u),54*(1-cos(u)),6.2*sin(2*u+t)))
            loc(p,f,*pos);eul(p,f,9*sin(2*u),-7*cos(2*u+t),math.degrees(u))
golondrinas()
for j in range(27):
    x,y,z=choice([(-238.7,-197.,10.69),(-240,-203.55,11.07),(-509,-555,45.)])
    t=ran(0,6.28)
    a=x+ran(-1.73,1.73);b=y+ran(-.6,.6)
    nube((0,0,0),.013,.0045,.0048,('1a2440','39273a','76542c'),-1)
    for s in [-1,1]:
        m.add([(0,0,0),(-.023,.013*s,.015),(-.019,.004*s,.02)],'f7ffe3')
        for k in range(3):palo((.006*k,0,0),(.005*(k-1),.008*s,-.009),.0007,.00038,'342325','453539',3)
    o=m.flush('Mosquito de ribera',fauna,Dusk)
    for f in range(397,847,3):
        loc(o,f,a+.3*sin(f*.064+t)+.074*sin(f*.127),b+.292*cos(f*.093+t),z+.22*sin(f*.115+t))
        eul(o,f,16*sin(f*.72),4*cos(f*.41),f*6.8)
    periodo(o,450,768)

# Clima. A cada contacto le corresponden un trazo descendente y una onda creciente.
def precipitacion():
    for j in range(14):
        for k in range(163):
            x=ran(-11,11);y=ran(-3,13);z=ran(0,6)
            w=ran(.0023,.0054);h=ran(.12,.37)
            m.add([(x-w,y,z),(x+w,y,z),(x-.154*h,y,z+h)],['87adca','7697af','bcdbf1'])
        ob=m.flush('Lluvia inclinada',frente,Glow)
        a=697+j*7
        periodo(ob,a,960)
        for f in range(a,964,12):
            loc(ob,f,-239,-203,13.32);loc(ob,f+11,-238.49,-203.25,10.04)
    for j in range(19):
        # Cada malla contiene un conjunto de contactos de la misma fase.
        a=694+j*4
        for k in range(32):
            x=ran(-6,6);y=ran(0,8.8);r=ran(.069,.214)
            ondas(x,y,0,r,'b7f6ff',19)
        o=m.flush('Anillos · grupo %02d'%j,frente,Glow,pos=(-239,-198.4,10.008))
        basekey=o.shape_key_add(name='Extensión')
        sk=o.shape_key_add(name='Contacto')
        co=np.empty(len(sk.data)*3,'f');sk.data.foreach_get('co',co)
        co=co.reshape(-1,19*4,3)
        centros=co.mean(axis=1)[:,None,:]
        prev=co.copy()
        sk.data.foreach_set('co',(.06*co+.94*centros).ravel())
        for c in centros[:,0]:
            x,y,z=c
            m.add([(x-.0041,y,.001),(x+.0041,y,.001),(x-.034,y,.225)],'a6c6df')
        gota=m.flush('Gotas de contacto',frente,Glow)
        for k,c in enumerate(centros[:,0]):
            x,y,z=c
            for v in [-1,1]:m.add([(x-.01,y,0),(x+.01,y,0),(x+v*.032,y,ran(.023,.081))],'d2ffff')
        salp=m.flush('Coronas',frente,Glow)
        for ob in (o,gota,salp):periodo(ob,a,960)
        for f in range(a,980,19):
            for k,u in [(0,1),(6,.46),(13,.13),(18,0)]:
                sk.value=u;sk.keyframe_insert('value',frame=f+k)
            loc(gota,f-6,-239.32,-198.4,12.09);loc(gota,f,-239,-198.4,10.0)
            loc(gota,f+1,-239,-198.4,9.4);loc(gota,f+12,-239,-198.4,9.4)
            for i,z in [(0,.18),(2,1),(5,.001),(17,.001)]:key(salp,'scale',f+i,(1,1,z))
    # Depresiones que se llenan de agua y retienen la humedad.
    for j,(x,y,r) in enumerate([(-239.72,-204.36,.81),(-238.56,-202.43,.69),(-240.38,-201.62,.83),(-237.12,-204.18,.38),(-240.18,-203.28,.28)]):
        n=34
        pts=[ran(.68,1.25) for k in range(n)]
        for _ in range(2):pts=[.5*pts[k]+.25*(pts[k-1]+pts[(k+1)%n]) for k in range(n)]
        for k in range(n):
            a=k*tau/n;b=a+tau/n
            v=pts[k]*r;w=pts[(k+1)%n]*r
            for sca,c in [(1,'563d32'),(.922,'6991a2'),(.758,'41647e')]:
                m.add([(0,0,.012*(1-sca)),(cos(a)*v*sca,sin(a)*v*.62*sca,.012*(1-sca)),(cos(b)*w*sca,sin(b)*w*.62*sca,.012*(1-sca))],c)
        ob=m.flush('Barro y reflejos',frente,Dusk,pos=(x,y,alt(x,y)+.014))
        ob.rotation_euler.x=-math.atan(.064)
        for f,r0 in [(1,.0001),(726+j*4,.0001),(792+j*4,.7),(872,1.),(987,.92),(1250,.59),(1440,.29)]:scl(ob,f,r0)
        for k in range(3):
            ondas(0,0,0,r*.29,'b7cee1',18)
            o=m.flush('Ondas en el barro',frente,Glow,pos=(x+ran(-.17,.17)*r,y+ran(-.16,.16)*r,alt(x,y)+.031))
            o.rotation_euler.x=-math.atan(.064)
            for f in range(751+k*7,980,22):
                scl(o,f,.001);scl(o,f+17,.93);scl(o,f+19,.001)
            periodo(o,767+j*3,960)
precipitacion()
def nevada():
    for i in range(10):
        for j in range(526):
            x=ran(-39,39);y=ran(-12,92);z=ran(-18,42)
            r=ran(.025,.152)*(1 if y<24 else 1.58)
            m.add([(x+r*cos(a*tau/5),y,z+r*sin(a*tau/5)) for a in range(5)],choice(['ddedff','ffffff',(1.47,1.68,1.71)]))
        o=m.flush('Copos · corriente %02d'%(i+1),frente,Glow)
        for f in range(960,1035,3):
            t=f-960;loc(o,f,-197+sin(i+t*.123)*1.16+t*.09,939+.067*t,164-t*(.067+.017*i))
        periodo(o,961,1032)
    for i in range(9):
        for j in range(320):
            x=ran(-67,67);y=ran(2,95);z=ran(-51,66);r=ran(.056,.196)
            m.add([(x+r*cos(a*tau/5),y,z+r*sin(a*tau/5)) for a in range(5)],'e5f4ff')
        o=m.flush('Nieve alta',frente,Glow)
        for f in range(1033,1132,4):
            t=f-1033;u=t/95
            loc(o,f,-1178+443*u+sin(i+t*.075)*3.4,374+130*u+t*.11,283+91*u-t*(.113+.014*i))
        periodo(o,1033,1128)
nevada()
def polen():
    for j,(x,y,z,a,b) in enumerate([(-512,-554,45,205,292),(833,465,54,529,600)]):
        for k in range(5):
            for i in range(58):
                p=V((ran(-14,14),ran(-18,18),ran(-8,8)));r=ran(.014,.086)
                hoja(p,r,ran(-3.1,3.1),choice(['ffa82c','f74e1a','ffdd63'] if j else ['ffe684','fffdf0','fbc6e3']))
            o=m.flush('Hojas y pétalos',wind,Glow)
            for f in range(a,b+6,4):
                t=f-a;loc(o,f,x-4+.106*t+1.22*sin(t*.077+k),y+1.11*sin(t*.13+k),z+.91*sin(t*.112+k)-t*.032)
                eul(o,f,0,4*sin(t*.085+k),t*.51)
            periodo(o,a,b)
polen()

# Rampas naturales de la pared rocosa, juncos, cantos rodados y guijarros.
random.seed(921)
def riscos():
    for s in [-1,1]:
        for i in range(18):
            x=-192+s*ran(21.8,69);y=ran(379,408)
            z=alt(x,y)
            h=ran(3,13)+.57*(y-376)
            r=ran(6,13)
            rock=next(o for o in val.objects if o.name.startswith('Pizarras'))
            oo=put(bpy.data.objects.new('Caliza',rock.data),val)
            oo.location=(x,y,z-1.2);oo.scale=(r,r,h);oo.rotation_euler.z=i*2.33
            if i%3:plant(x,y,z+.45*h,ran(6,13),choice([0,2,1]),kind=1,dist=1)
        for i in range(22):
            x=-192+s*ran(25,68);y=ran(407,421)
            z=ran(14,39)
            if i%3:plant(x,y,alt(x,y),ran(7.2,14.7),choice([0,0,2,1]),kind=1,dist=2)
    for i in range(54):
        x=ran(-578,-442);y=ran(-462,-404);z=alt(x,y)
        if at(camino,x,y)<6:continue
        plant(x,y,z,ran(6,15),choice([0,1,2,2,0]),kind=1 if i%3 else 0,dist=1)
    for j in range(465):
        x=ran(-246,-232);y=ran(-208,-198)
        z=alt(x,y)
        if z<9.9:continue
        w=ran(.009,.081)
        if abs(x+239)>2.66:w*=ran(1.1,3.55)
        tint=choice(['a87e57','d2ad76','b1946b','8a664e','775749'])
        m.pin(x,y,z-.011,w*.64,w,tint,gain(tint,1.43),6)
        if j%4==0 and abs(x+239.7)>1.57:
            for k in range(5):
                m.add([(x-.014,y,z-.01),(x+.014,y,z-.01),(x+ran(-.14,.14),y+ran(-.05,.05),z+ran(.04,.24))],['6b572f','6a741f','bbbe34'])
    m.flush('Guijarros y brotes',val,Dusk)
    for j in range(115):
        a=ran(-pi,pi);r=ran(48,88)
        x=-27+r*cos(a);y=67+r*sin(a)
        if at(shore,x,y)<0 or encima_puente(x,y,3) or at(camino,x,y)<8:continue
        if any(hypot(x-u,y-v)<1.7*w for u,v,w in ocupados):continue
        plant(x,y,alt(x,y),ran(3.1,9),choice([0,0,1,2,4]),kind=1 if j%2 else 0,dist=1)
riscos()
# MOVIMIENTO DE CÁMARA     ·     24 fotogramas/s
tomas=[(1,'La isla de los Alisios'),(121,'Faro del Alba'),(205,'Los Molinos'),(293,'Bajo las alas'),(385,'Saltos de Seda'),(457,'Carpas del lago'),(529,'Bosque de Ámbar'),(601,'Corona del Lago'),(673,'Se acerca el frente'),(817,'Lluvia sobre el agua'),(961,'Paso de Nieve'),(1033,'Bastión Boreal'),(1129,'La guardiana'),(1249,'Tonel sobre el estuario'),(1345,'Las cuatro costas')]
def toma(f):
    i=sum(f>=k for k,n in tomas)-1
    a=tomas[i][0]
    b=tomas[i+1][0]-1 if i+1<len(tomas) else N
    return i,(f-a)/(b-a)
def interp(a,b,t):
    return V(a).lerp(V(b),t)
def av(f):
    i,t=toma(f);q=sin(pi*t);p=cos(pi*t)
    if i==0:return (interp((-812,-2900,3910),(130,-2340,1650),t),(0,0,19+53*t),23.5+4*t,-2+2*t)
    if i==1:return (interp((-661,-1577,67),(-480,-1531,54),t),(-540,-1439,42),30+2*t,q*3)
    if i==2:return ((-515+9*t,-571+12*t,alt(-515+9*t,-571+12*t)+1.15+3.8*t*t),(-513+8*t,-510,53+5*t),22+2*t,0)
    if i==3:return ((-643+192*t,-613+18*t,93+15*p),(-572+134*t,-501,alt(-572+134*t,-501)+19),28,4*p)
    if i==4:return ((-255+121*t,241+47*t,51-19*t),(-204,414,39),28+6*t,3*p)
    if i==5:return ((-239.9+1.62*t,-199.84+1.2*t,10.72+.36*t),(-239,-194,10.37),34,0)
    if i==6:return ((834+1.1*q,447+23*t,alt(834+1.1*q,447+23*t)+1.45+.6*t),(836,502,58+8*t),23,2*p)
    if i==7:return ((232-99*t,-62+76*t,31+26*t),(-20,69,33),27+9*t,-2*p)
    if i==8:return ((-240.13+1.32*t,-206.82+1.65*t,11.51-.19*t),(-238,-190,9.16-.79*t),25+7*t,0)
    if i==9:return ((-239.88+1.56*t,-199.58+.54*t,10.84+.092*t),(-239,-196.45,10.17+.52*t),34,-1*p)
    if i==10:return ((-219+25*t,920+22*t,168+3*t),(-189,1012,161),26,0)
    if i==11:return ((-1178+443*t,371+130*t,280+91*t),(-695+198*t,930,288+89*t),26,-4*p)
    if i==12:return ((486-510*t,-775+348*t,216-97*t),(-124-120*t,-86+245*t,124),27,6*p)
    if i==13:return ((116-137*t,-705+380*t,101+25*q),(17,42,63+66*t),24,6*sin(t*tau))
    return ((-346+514*t,-1350-1730*t,770+2174*t),(0,90,114),24,3*(t-1))
for f,n in tomas:sc.timeline_markers.new(n,frame=f)
for f in range(1,N+1):vista(f,*av(f))

# El ave tiene su propio origen y se puede ocultar por colección.
for ob in list(halo.objects):
    halo.objects.unlink(ob);armor.objects.link(ob)
mover=ctrl('Trayectoria mundial',g=rig)
banco=ctrl('Alabeo y piruetas',p=mover,g=rig)
root.parent=banco
root.scale=(.012,)*3;root.location=(0,0,-2.02)
def vuelo(f):
    i,t=toma(f);p,target,l,b=av(f)
    p=V(p);axis=(V(target)-p).normalized()
    right=axis.cross(V((0,0,1))).normalized()
    up=right.cross(axis).normalized()
    if i==3:
        d=16+35*(t-.38)**2
        cx=-.38+.76*t;cz=.04+.091*sin(t*tau)
        face=right*.89+axis*.12
        roll=22*sin(t*tau)
    elif i==12:
        d=16-5*sin(pi*t)+2*t;cx=.13*cos(pi*t);cz=-.025+.068*sin(t*tau)
        face=-axis+.44*right*cos(pi*t);roll=-23*cos(pi*2*t)+7
    elif i==13:
        d=12+2*cos(2*tau*t)+8*t**4;cx=.082*sin(t*tau);cz=.06*sin(t*tau*1.5)
        face=axis-.135*right*cos(t*tau);roll=360*smooth((t-.182)/.54)-10*sin(t*tau)
    elif i==14:
        d=17+368*t*t;cx=.08*sin(t*tau);cz=.068+.058*sin(t*tau)
        face=axis;roll=10*sin(t*tau)
    else:return (0,0,-450),0,0,0
    pt=p+axis*d+(right*cx+up*cz)*d*36/l
    return pt,math.degrees(atan2(face.x,-face.y)),roll,-math.degrees(atan2(face.z,hypot(face.x,face.y)))
for f in range(1,N+1):
    p,heading,bank,climb=vuelo(f)
    if p[2]<0 and f not in (1,292,385,1128):continue
    loc(mover,f,*p);eul(mover,f,climb,0,heading)
    eul(banco,f,0,bank,0)
    ph=f*.277+.86*sin(f*.087);flap=sin(ph)
    stroke=flap*(14+11*sin(f*.067))+7
    for s,arm,wrist in bones:
        eul(arm,f,2,-s*(stroke+s*1.8*sin(f*.221)),s*(8+3.1*cos(ph)))
        eul(wrist,f,-4,-s*(.49*stroke-12*cos(ph)),s*(4+6*cos(ph-.64)))
    eul(torso,f,17+2*sin(ph),3*cos(f*.097),2.2*cos(f*.13))
    eul(neck,f,-22+1.43*sin(ph),0,7.1*sin(f*.123))
    eul(fan,f,38+9*cos(ph),6*sin(f*.089),6*sin(f*.12))
    for s,hip,knee,ank,toe in legs:
        eul(hip,f,5+s*9+5*sin(ph),s*3,0)
        eul(knee,f,57+s*8+4*cos(ph),0,0)
        eul(ank,f,-23+6*cos(ph),0,0)
        eul(toe,f,16,0,s*8)
    eul(ring,f,-7+8*cos(f*.08),4.1*cos(f*.081),6*sin(f*.073))
    if f%3==0:
        for o,k,a in rocks:eul(o,f,12*cos(.08*f+k),4,1.37*f+k*28)
    pulse.default_value=1.29+.53*sin(f*.184)
    pulse.keyframe_insert('default_value',frame=f)

# Cartografía ortográfica y elementos de prueba para diseño de juego.
dc=bpy.data.cameras.new('Cenital | 1 m por píxel');dc.type='ORTHO';dc.ortho_scale=4000;dc.clip_end=14000
top=put(bpy.data.objects.new('Mapa · norte arriba',dc),stage,None,(0,0,970))
top.rotation_euler=(0,0,0)
top['Ancho en metros']=4000

# Ingeniería del mapa. Datos sin depender de motores o extensiones externas.
import csv,io,struct,zlib
controles=group('05   BATTLE ROYALE · posiciones de prueba')
def guardar(nombre,filas):
    s=io.StringIO()
    csv.writer(s,lineterminator='\n').writerows(filas)
    txt=bpy.data.texts.new(nombre);txt.write(s.getvalue());txt.use_fake_user=True
    if os.getenv('EXPORTAR'):
        p=Path(os.getenv('EXPORTAR'));p.mkdir(exist_ok=True,parents=True)
        (p/nombre).write_text(s.getvalue(),encoding='utf-8-sig')
def puntos():
    recogidos=[]
    cajas=[]
    objetos=ocupados[:]+[(x,y,5) for x,y in [(-579,-458),(-422,-488),(-813,-988),(616,-316),(1181,-26)]]
    for k,ps in enumerate(bosques):
        objetos.extend([(x,y,r*70 if k<7 else r)for x,y,z,r in ps])
    for ob in woods.objects:
        if ob.type=='MESH' and not ob.hide_render and ob.location.length>1:objetos.append((*ob.location[:2],ob.scale.x*65))
    for g in (homes,val):
        for ob in g.objects:
            if 'Menhires' in ob.name or 'Salientes' in ob.name:
                objetos.extend([(p.co.x,p.co.y,2.6) for p in list(ob.data.vertices)[::6]])
    filas=[('sector','zona','tipo','id','este_m','norte_m','altura_m','pendiente_grados')]
    random.seed(365)
    for i,(nm,x0,y0) in enumerate(pueblos):
        cercanos=[(x,y,r)for x,y,r in objetos if hypot(x0-x,y0-y)<189]
        for j in range(10):
            for intento in range(7300):
                a=ran(0,tau);r=ran(11,74 if i==12 else (94 if intento<1000 else 146))
                x=round((x0+cos(a)*r)/5)*5;y=round((y0+sin(a)*r)/5)*5
                z=alt(x,y)
                if at(shore,x,y)<9 or z-at(H,x,y)<1.3 or at(slope,x,y)>.32:continue
                if any(hypot(x-u,y-v)<r*1.22+1.7 for u,v,r in cercanos):continue
                if any(hypot(x-u,y-v)<7.8 for u,v in recogidos):continue
                if encima_puente(x,y,2):continue
                if j>=4 and at(camino,x,y)<(5.6 if intento<1200 else 3.48):continue
                if x0==-510 and abs(x+510)<20 and y<-513:continue
                break
            else:raise RuntimeError('Espacio insuficiente para '+nm)
            recogidos.append((x,y))
            role='Aterrizaje' if j<4 else 'Suministros'
            id='%02d.%02d'%(i+1,j+1)
            p=ctrl(id+'  '+role+'  ·  '+nm,(x,y,z),g=controles)
            p.empty_display_type='CIRCLE';p.empty_display_size=1.7
            p['Rol']=role;p['Sector']=i+1
            if j>=4:cajas.append((x,y,z))
            filas.append((i+1,nm,role,id,x,y,round(z,3),round(math.degrees(math.atan(at(slope,x,y))),2)))
    guardar('Puntos.csv',filas)
    for x,y,z in cajas:
        caja(x,y,z-.19,1.61,1.07,.97,'4a4154')
        caja(x,y,z+.73,1.77,1.17,.29,'1c7181')
        for b in [-1,1]:caja(x+b*.556,y,z-.11,.156,1.18,1.21,'e5a34d')
        caja(x,y-.58,z+.519,.21,.15,.24,'fff087')
    m.flush('Cofres · 90 propuestas de botín',homes,Dusk)
puntos()
def rutas_csv():
    nodos=[('id','zona','este_m','norte_m','altura_m')]
    for i,(x,y) in enumerate(Puntos):
        nodos.append((i+1,pueblos[i][0] if i<len(pueblos) else 'Acceso '+str(i-14),x,y,round(alt(x,y),3)))
    guardar('Lugares.csv',nodos)
    edges=[('tramo','tipo','origen','destino','muestra','este_m','norte_m','altura_m')]
    for i,(a,b,path) in enumerate(rutas):
        for n,(x,y) in enumerate(path):
            edges.append((i+1,'Senda',a+1,b+1,n,round(x,2),round(y,2),round(alt(x,y),3)))
    for j,(p,q0) in enumerate(pasos):
        for n,t in enumerate(np.linspace(0,1,51)):
            a=interp((*p,alt(*p)),(*q0,alt(*q0)),t)
            edges.append((j+1+len(rutas),'Puente',16+j*2,17+j*2,n,round(a.x,2),round(a.y,2),round(a.z+2.9*sin(pi*t)+.29,3)))
    guardar('Vias.csv',edges)
rutas_csv()
# Altura de referencia a 16 bits lineales, sin transformaciones de color.
def altura16():
    def chunk(code,data):
        return struct.pack('>I',len(data))+code+data+struct.pack('>I',zlib.crc32(code+data))
    png=b'\x89PNG\r\n\x1a\n'
    png+=chunk(b'IHDR',struct.pack('>2I5B',801,801,16,0,0,0,0))
    filas=np.rint(clip((Z[::-1]+50.)/750)*65535).astype('>u2')
    png+=chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in filas),8))
    (Path(os.getenv('EXPORTAR'))/'Altura_16.png').write_bytes(png+chunk(b'IEND',b''))
if os.getenv('EXPORTAR'):altura16()
print('LISTO cartografía',len(rutas),len(pasos),flush=True)



# ENTREGA    ·    edición independiente, con mezcla empaquetada opcional.
# Si el .blend está junto al código se conserva la mezcla original al regenerar.
from tempfile import TemporaryDirectory
src=Path(__file__).resolve()
sc.name='Isla de los Alisios'
with TemporaryDirectory(prefix='AlaAzul_Mezcla_') as tmp:
    wav=Path(os.environ.get('MIX',str(src.with_suffix('.wav')))).resolve()
    original=src.with_suffix('.blend')
    if not wav.is_file() and original.is_file():
        with bpy.data.libraries.load(str(original),link=False) as (data_from,data_to):
            data_to.sounds=data_from.sounds[:1]
        if data_to.sounds and data_to.sounds[0]:
            old=data_to.sounds[0]
            if old.packed_file is not None:
                wav=Path(tmp)/'Alisios.wav'
                wav.write_bytes(old.packed_file.data)
            bpy.data.sounds.remove(old)
    if wav.is_file():
        seq=sc.sequence_editor_create()
        audio=seq.sequences.new_sound('Alisios · mezcla estéreo',str(wav),1,1)
        audio.sound.name='Alisios · música y ambiente'
        bpy.ops.file.pack_all()
        assert audio.sound.packed_file is not None
        audio.sound.filepath='//Alisios.wav'
        print('Audio empaquetado',audio.sound.packed_file.size,flush=True)
    else:
        print('Se construyó la versión visual sin pista de audio.',flush=True)

sc.render.use_sequencer=True
sc.render.use_compositing=True
def video_settings(sc):
    sc.render.image_settings.file_format='FFMPEG'
    ff=sc.render.ffmpeg
    ff.format='MPEG4';ff.codec='H264';ff.constant_rate_factor='PERC_LOSSLESS'
    ff.ffmpeg_preset='GOOD'
    ff.audio_codec='AAC';ff.audio_bitrate=256;ff.audio_mixrate=48000;ff.audio_channels='STEREO'
    ff.gopsize=15
    sc.render.use_file_extension=True
video_settings(sc)
sc.render.filepath='//Salida/Alisios'
sc.frame_set(1186)
sc.sync_mode='AUDIO_SYNC'
sc.render.use_overwrite=True
sc.render.use_persistent_data=True
sc.render.image_settings.color_mode='RGB'
sc['Autoría']='Isla original de fantasía. Modelado y animación mediante código en Blender.'
sc['Notas']='Abre el texto 00 · Guía de edición para localizar los controles y el código.'
for screen in bpy.data.screens:
    for area in screen.areas:
        spc=area.spaces.active
        if area.type=='VIEW_3D':
            if screen.name.startswith('Layout'):
                spc.overlay.show_overlays=False
                spc.region_3d.view_perspective='CAMERA'
                spc.region_3d.view_camera_zoom=5
                spc.region_3d.view_camera_offset=(0,0)
                spc.shading.type='SOLID';spc.shading.light='FLAT'
                spc.shading.color_type='VERTEX'
                spc.shading.show_object_outline=False
                spc.shading.background_type='VIEWPORT'
                spc.shading.background_color=(.018,.031,.098)
                spc.clip_end=200000
                spc.region_3d.view_distance=676
                spc.region_3d.view_location=(0,0,208)
            else:
                spc.region_3d.view_location=(0,0,210)
                spc.region_3d.view_distance=731
                spc.clip_end=200000
                spc.shading.color_type='VERTEX'
        if area.type=='DOPESHEET_EDITOR' and screen.name.startswith('Layout'):
            spc.show_region_ui=False
for ob in sc.objects:
    if ob.type=='MESH' and ob.data.color_attributes:
        ob.data.color_attributes.active_color_index=0
camdata.passepartout_alpha=.97
guide=bpy.data.texts.new('00 · Guía de edición')
sc['Fotogramas']=N
sc['Cartografía']='4000 × 4000 m | centro (0,0) | norte +Y'
sc['Diseño de juego']='15 sectores, 7 puentes, 60 posiciones de prueba y 90 suministros'
guide.write("""ALISIOS    /    Atlas de una isla de fantasía
Blender 4.3.2     •     1 unidad = 1 metro     •     24 fps

REPRODUCCIÓN
La película va de 1 a 1440. El proyecto abre en el vuelo final. Pulsa
Mayús + Flecha izquierda para volver al inicio, luego Espacio. Los
marcadores de la línea de tiempo separan las tomas. En equipos lentos
el visor omite cuadros para conservar el ritmo. F12 muestra el aspecto
con luz, neblina, charcos y reflejos de Cycles. El modo sólido sirve para
editar y no reproduce los materiales finales.

MAPA Y PERSONAJE
El terreno va de −2000 a 2000 en los ejes X e Y. El océano de horizonte
se prolonga fuera de este marco. El norte corresponde a +Y. Para la vista
en planta usa la cámara Mapa · norte arriba y resolución cuadrada 4000.
La colección 01 contiene la guardiana completa. Ocúltala en el visor
y en el render para usar solo el paisaje. El control Trayectoria mundial
define la posición. Alabeo y piruetas anima el giro. Los controles bajo
Centro de vuelo articulan brazos, puntas, cuello, cola y garras.
La colección 04 contiene la isla. Los puntos de Rodales son instancias
de especies editables en nodos de geometría. Los cuadros clave de la
brisa y las aspas se editan en el editor de gráficas. Las mallas del
agua se separan del relieve. El suelo cambia mediante la máscara Arcilla
y el valor Saturación del suelo. Los grupos de precipitación son locales.
No hay simulación meteorológica global ni de fluidos en tiempo real.
El audio estéreo está empaquetado en el secuenciador.

DISEÑO DE PARTIDA
La colección 05 contiene ubicaciones para 15 grupos de cuatro y 90 cofres.
En el editor de texto, Lugares.csv, Puntos.csv y Vias.csv conservan los
nodos y las polilíneas. La malla mide 801 por 801 vértices cada 5 metros.
Los objetos pequeños usan su propia geometría. Hace falta integrar el
motor del juego, definir colisiones, navegación, red y probar el equilibrio.

CÓDIGO
El texto Alisios.py construye toda la escena desde una sesión nueva.
Si el .blend se encuentra junto al script, se reutiliza su audio. Si no
está presente, se puede proporcionar Alisios.wav o crear la escena muda.
Usa el comando siguiente desde una carpeta vacía.
    blender -b --factory-startup -P Alisios.py
La variable de entorno EXPORTAR recibe un directorio opcional para el
relieve lineal de 16 bits y los tres CSV.

TOMAS
"""+'\n'.join('%04d   %s'%(f,n) for f,n in tomas))
guide.use_fake_user=True
script=bpy.data.texts.new('Alisios.py')
script.write(src.read_text(encoding='utf8'))
script.use_fake_user=True
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='TEXT_EDITOR':area.spaces.active.text=guide
guide.cursor_set(0,character=0);script.cursor_set(0,character=0)
sc.frame_set(1186)
for g in [darts,fx,halo,magic]:
    if not len(g.objects) and not len(g.children):bpy.data.collections.remove(g)
bpy.context.preferences.filepaths.save_version=0
print('LISTO',len(sc.objects),'objetos',len(bpy.data.actions),'acciones',flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(D/'Alisios.blend'),compress=True)

