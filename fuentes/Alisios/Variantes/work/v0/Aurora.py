# ALA AZUL  |  guardián de la tormenta
# Generador completo • Blender 4.3.2 • Python, bpy y NumPy incluidos con Blender
# Uso externo: blender -b --factory-startup -P Aurora.py
# Se puede regenerar la escena sin sonido o adjuntar la mezcla estéreo de la entrega.
# Para evitar cambios accidentales, este texto no se ejecuta al abrir el .blend.
import bpy, bmesh, math, os, sys, random, wave
import numpy as np
from math import sin, cos, pi, atan2, sqrt, radians, exp, floor
from mathutils import Vector as V, Matrix as M, Quaternion as Q
from pathlib import Path
D=Path(os.environ.get('OUT', os.getcwd())).resolve()
if not bpy.app.background:raise RuntimeError('Usa un proceso nuevo con blender -b --factory-startup -P Aurora.py')
if (D/'Aurora.blend').exists():
    import tempfile
    D=Path(tempfile.mkdtemp(prefix='AlaAzul_',dir=D))
D.mkdir(exist_ok=True,parents=True)
FPS=30; LENGTH=24; N=FPS*LENGTH
random.seed(113)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name='Ala Azul  |  Tormenta de plumas'
sc.render.engine='CYCLES'
cy=sc.cycles
cy.samples=4; cy.preview_samples=8
cy.use_light_tree=False;cy.max_bounces=0;cy.diffuse_bounces=0;cy.min_light_bounces=0;cy.min_transparent_bounces=0; cy.use_denoising=False; cy.use_adaptive_sampling=False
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
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=.01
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

sun=bpy.data.lights.new('Sol','SUN');sun.energy=3.15;sun.angle=.018
sol=put(bpy.data.objects.new('Sol',sun),stage,None,(0,0,900));sol.rotation_euler=V((.54,.29,-1)).to_track_quat('-Z','Y').to_euler()
sc.use_nodes=True;tr=sc.node_tree;tr.nodes.clear()
rl=nd(tr,'CompositorNodeRLayers',{},-330,170)
gl=nd(tr,'CompositorNodeGlare',{0:rl.outputs['Image']},-50,170,glare_type='FOG_GLOW',quality='MEDIUM',threshold=1.17,size=7,mix=0)
nd(tr,'CompositorNodeComposite',{0:gl.outputs[0]},225,170)
camdata=bpy.data.cameras.new('Cinema');camdata.lens=34;camdata.clip_end=140000;camdata.clip_start=2
cam=put(bpy.data.objects.new('Cámara · vuelo',camdata),stage);sc.camera=cam
def look(ang,span,cz,pitch,px=0,py=0,roll=0):
    altura=span*.834-0.49*max(span-830,0)
    cz=cz*.901-5
    a=radians(ang);b=radians(pitch*.62-1.35); dist=altura*camdata.lens/36*16/9
    cam.location=(px+dist*sin(a)*cos(b),py-dist*cos(a)*cos(b),cz+dist*sin(b))
    cam.rotation_euler=(pi/2-b,radians(roll),a)
look(0,646,246,10.7)
for o,i,a in rocks:o.rotation_euler=(.3,(-.7 if a[0]>0 else .7) if i in (3,4) else .2,.45)

# COREOGRAFÍA / tiempos en fotogramas a 30 Hz
for f,label in [(1,'Guardia'),(14,'Despliegue'),(50,'Carga'),(61,'Ascenso de las plumas'),(100,'Corona'),(117,'Lluvia'),(164,'Cerco'),(188,'Retorno'),(216,'Rearme'),(241,'Mirada'),(263,'Salto'),(302,'Giro'),(348,'Impacto'),(389,'Guardia final')]:
    sc.timeline_markers.new(label,frame=f)
def kf(f,*seq):return K(f,seq)
for f in list(range(1,420,2))+[420]:
    # stance & vertical motion
    crouch=kf(f,(1,12),(5,20),(14,.6),(23,4),(45,2),(56,6),(69,3),(101,0),(112,.1),(121,31),(134,20),(160,23),(179,.3),(193,7),(210,0),(225,6),(242,2),(259,34),(269,0),(340,0),(349,2),(355,44),(366,17),(374,23),(397,1.5),(419,5))
    fly=kf(f,(264,0),(273,56),(283,138),(294,160),(307,144),(323,222),(334,230),(338,206),(350,0))
    turn=kf(f,(1,0),(252,0),(265,-18),(285,8),(292,-10),(320,372),(334,359),(361,360),(420,360))
    air=smooth(fly/85)
    x=air*(19*sin((f-266)/10))
    y=air*(29*sin((f-256)/14))
    loc(root,f,x,y,fly)
    eul(root,f,0,air*(8*sin(f*.145)),turn)
    loc(pel,f,0,crouch*.48,135-crouch)
    bow=kf(f,(1,10),(7,14),(17,-6),(46,0),(58,3),(96,-3),(113,-5),(121,11),(144,5),(164,8),(181,0),(202,1),(224,-1),(245,4),(259,17),(270,-9),(282,0),(295,13),(315,3),(331,-9),(340,18),(353,23),(367,5),(377,10),(398,0),(420,-2))
    upper=kf(f,(1,6),(14,1),(23,0),(50,0),(95,3),(122,0),(150,-6),(170,6),(190,3),(213,-2),(240,10),(260,-11),(275,0),(300,13),(319,-14),(330,2),(350,-6),(365,0),(420,1))
    eul(torso,f,bow+.9*sin(.19*f),1.5*sin(f*.083),upper)
    gaze=kf(f,(1,8),(6,5),(14,-28),(37,-28),(49,0),(56,7),(73,1),(85,0),(99,-20),(112,-24),(121,12),(133,-3),(148,5),(163,0),(180,-3),(192,1),(208,-8),(218,0),(232,-3),(242,6),(248,-2),(262,10),(270,-22),(285,4),(296,-16),(310,13),(323,4),(332,-19),(340,7),(353,10),(360,7),(370,-4),(378,6),(393,-9),(402,-1),(420,3))
    yaw=kf(f,(1,-2),(12,-8),(30,-8),(48,0),(71,-7),(84,14),(101,0),(117,0),(132,-15),(145,16),(160,-7),(180,-11),(191,11),(207,2),(220,-9),(232,19),(242,18),(250,-5),(262,0),(287,18),(304,-7),(330,3),(350,-4),(374,-11),(390,12),(406,0))
    eul(neck,f,gaze+.96*sin(f*.3),-yaw*.2+1.3*cos(f*.11),yaw+.8*sin(.2*f))
    eul(fan,f,min(36,crouch*.74+air*32)+4*sin(.15*f),sin(f*.127)*6,13*sin(f*.131)+air*16)
    # Piernas resueltas en el plano sagital para que las puntas no resbalen.
    for s,hip,knee,ank,toe in legs:
        l1=sqrt(44**2+8**2);l2=sqrt(64**2+10**2)
        dy=2-crouch*.48;dz=108-crouch
        a0=atan2(dy,dz)
        dif=math.acos((dy*dy+dz*dz-l1*l1-l2*l2)/(2*l1*l2))
        a1=a0-atan2(l2*sin(dif),l1+l2*cos(dif))
        aa=a1-atan2(-8,44)
        bb=a1+dif-atan2(10,64)
        aa=aa*(1-air)+air*radians(-28+s*21+9*cos(f*.22))
        bb=bb*(1-air)+air*radians(36+s*13+9*sin(f*.19))
        key(hip,'rotation_euler',f,(aa,0,0))
        key(knee,'rotation_euler',f,(bb-aa,0,0))
        key(ank,'rotation_euler',f,(-bb+air*radians(24),0,0))
        eul(toe,f,air*21,0,s*(3+8*air))
    # El codo inicia el batido. El carpo le sigue con retraso y recoge las remeras.
    def stroke(t):
        return kf(t,(1,-19),(5,-24),(14,9),(22,3),(38,4),(52,-3),(63,3),(83,6),(91,2),(103,15),(113,20),(120,-32),(130,-24),(153,-25),(167,-22),(178,4),(189,-2),(200,4),(211,-4),(224,5),(241,-5),(254,-17),(264,24),(273,-30),(286,32),(296,-12),(307,4),(320,30),(328,23),(340,-30),(346,18),(354,-10),(365,-8),(375,-13),(391,11),(402,1),(420,-2))
    tuck=kf(f,(1,56),(5,54),(17,0),(45,0),(98,4),(118,10),(122,7),(165,3),(182,0),(212,0),(225,11),(241,53),(260,62),(265,12),(277,6),(286,2),(296,34),(303,58),(315,6),(330,0),(340,43),(346,1),(355,20),(378,36),(392,0),(420,0))
    for s,arm,wrist in bones:
        a=stroke(f)+sin(f*.25+s*.23)*.83
        b=stroke(f-2.3)
        eul(arm,f,tuck*.14,-s*a,s*(tuck*.73+3*sin(.15*f)))
        eul(wrist,f,-tuck*.23,-s*(b*.42+(b-a)*.38-tuck*.12-21*smooth((f-113)/9)*smooth((177-f)/12)),s*(tuck*.65+1.7*cos(.19*f)))
    eul(ring,f,-7+6*cos(f*.09),3.1*cos(f*.075)-upper*.15,6*sin(f*.073))
    loc(ring,f,0,32,131+3*cos(f*.14))
    for o,i,a in rocks:
        loc(o,f,a[0]+2.2*sin(f*.18+i),a[1]+3*cos(f*.17+i),a[2]+2.4*cos(f*.22+i))
        eul(o,f,15*sin(f*.09+i),(-1 if a[0]>0 else 1)*(34 if i in (3,4) else 10)+9*sin(f*.123+i),1.55*f+i*37)
    # Objetivo con seguimiento suave y un acercamiento para ver el casco
    az=kf(f,(1,-26),(17,-11),(35,-9),(54,0),(91,4),(119,-2),(170,15),(199,9),(217,-5),(244,25),(266,12),(293,-18),(335,6),(359,-10),(385,-22),(420,3))
    span=kf(f,(1,498),(14,688),(29,666),(46,651),(72,688),(105,620),(122,588),(164,652),(188,650),(207,687),(221,650),(241,355),(246,352),(265,755),(289,856),(304,869),(322,836),(344,705),(355,717),(383,659),(391,698),(420,643))
    cz=kf(f,(1,201),(15,255),(47,255),(73,305),(95,325),(115,291),(145,217),(164,203),(189,198),(213,230),(227,245),(242,247),(258,200),(271,257),(292,365),(324,398),(335,411),(350,200),(377,192),(394,229),(420,217))
    pitch=kf(f,(1,8),(45,8.1),(94,7),(115,8),(151,12.6),(175,11),(209,8),(242,6),(261,12),(288,4),(305,12),(328,2),(352,14),(385,9),(420,8))
    shake=4.4*exp(-abs(f-354)*.17)+2.2*exp(-abs(f-123)*.12)
    # Respira antes de la lluvia, seguimiento de las hojas y regreso al mirador.
    abrir=kf(f,(1,0),(49,0),(72,.93),(92,1),(111,1),(121,.87),(139,.44),(151,0),(212,0),(230,-.05),(240,-.12),(246,-.12),(263,0),(281,.31),(306,.28),(329,.22),(342,.13),(357,0))
    span+=abrir*296
    cz+=max(0,abrir)*43-160*min(abrir,0)
    cenit=kf(f,(264,0),(283,.59),(291,1),(314,1),(325,.61),(338,0))
    span+=289*cenit
    cz+=14*cenit
    look(az,span,cz+shake*cos(f*2.16),pitch,shake*sin(f*2.1),0,air*sin(f*.135)*2)
    key(cam,'location',f,cam.location.copy());key(cam,'rotation_euler',f,cam.rotation_euler.copy())
    for socket,value in [(pulse,1+8*sum(exp(-((f-k)/2.8)**2) for k in [30,57,104,119,177,190,214,244,268,317,345,353,390])+.24*sin(f*.21)),(charge,.93+.14*cos(f*.18)+.97*sum(exp(-((f-k)/3.2)**2) for k in [31,59,114,183,214,266,321,349,393]))]:
        socket.default_value=value;socket.keyframe_insert(data_path='default_value',frame=f)
# Las plumas viajan en espacio de mundo; horneamos sus recorridos con respecto a los huesos.
# Así siguen unidas a los carpos fuera del intervalo del ataque.
events=[]
for j,(s,i,o,r,h,par,bindpos) in enumerate(prim):
    idx=(8-i if s==-1 else i+9)
    deps=round(53+(8-i)*2.82+(0 if s<0 else 1))
    hit=124+(idx*13%18)*1.52
    ret=181+int(i*2.61)+(1 if s>0 else 0)
    angle=2*pi*(idx+.5)/18+pi+.195
    events.append((s,i,o,r,h,par,bindpos,deps,hit,ret,angle,idx))
for f in range(52,222):
    sc.frame_set(f)
    for s,i,o,r,h,par,bindpos,a,b,c,phi,idx in events:
        if f<a-1 or f>c+17:continue
        base=par.matrix_world
        baseQ=base.to_quaternion() @ Q((0,1,0),r)
        baseP=base@V(bindpos)
        rise=smooth((f-a)/16)
        drop=sat((f-b+9)/9)
        back=smooth((f-c)/15)
        # La nube de cuchillas gira y se detiene antes de la caída.
        theta=phi-.98*(1-smooth((f-69)/46))
        x=194*sin(theta); y=177*cos(theta)
        z=492+16*sin(phi*3+f*.118)+10*sin(2*phi)
        dst=V((x,y,z))
        at=V((238*sin(phi),218*cos(phi),h*.58+5))
        dst=dst.lerp(at,drop**1.78)
        if f>b:dst.z-=5*exp(-(f-b)*.39)*sin((f-b)*.85)
        dst.x+=sin(pi*back)*s*24
        dst.y-=sin(pi*back)*34
        dst.z+=sin(pi*back)*44
        t=rise*(1-back)
        here=baseP.lerp(dst,t)
        here.x+=s*sin(rise*pi)*(52+11*cos(phi))
        here.y+=sin(pi*rise)*22*cos(phi*2)
        here.z+=sin(rise*pi)*22
        # El nervio apunta hacia el suelo al concluir la trayectoria.
        q=Q((0,0,1),.32*sin(f*.075+phi)*(1-drop)+.62*sin(phi*4)+.18*cos(phi)+.12*drop)
        q=q@Q((0,1,0),pi+.116*cos(f*.13+phi*2)*(1-drop)+.134*sin(phi*4))
        if s<0:q.negate()
        ori=baseQ.slerp(q,t)
        o.rotation_mode='QUATERNION'
        key(o,'rotation_quaternion',f,(base.to_quaternion().inverted()@ori))
        key(o,'location',f,base.inverted()@here)
        scl(o,f,1-.11*t*drop)
for _,_,o,r,*_ in prim:
    # Asegurar el arco corto entre dos orientaciones equivalentes
    curves=sorted([fc for fc in o.animation_data.action.fcurves if fc.data_path=='rotation_quaternion'],key=lambda fc:fc.array_index)
    last=None
    for k in range(len(curves[0].keyframe_points)):
        q=Q([fc.keyframe_points[k].co[1] for fc in curves])
        if last and last.dot(q)<0:
            q.negate()
            for a,fc in zip(q,curves):fc.keyframe_points[k].co[1]=a
        last=q
    for fc in o.animation_data.action.fcurves:
        for pt in fc.keyframe_points:pt.interpolation='LINEAR'

# EFECTOS. Las chispas, aros y trazos son geometría real; todas las apariciones llevan claves.
def active(ob,start,finish):
    ob.visible_shadow=False
    for t,v in [(1,True),(start,False),(finish+1,True)]:
        if t==1 and start<=1:continue
        key(ob,'hide_render',t,v)
def star(name,g,p,at,r,z,colour,axis=(0,-1,0)):
    vs=[(0,-.24,0),(0,.24,0)]
    for j in range(8):
        angle=pi*j/4
        dim=.105 if j%2 else 1
        vs.append((r*dim*cos(angle),0,z*dim*sin(angle)))
    faces=[]
    for j in range(8):faces.extend([(0,j+2,(j+1)%8+2),(1,(j+1)%8+2,j+2)])
    return obj(name,g,p,vs,faces,L,colour,at)
def flare(t1,t2,ob,amp=1):
    active(ob,t1,t2)
    for f,k in [(t1-1,.00001),(t1,.2),(t1+(t2-t1)*.32,1),(t2,.03),(t2+1,.00001)]:
        scl(ob,f,k*amp)
def circle(name,p,center,r,thick,begin,end,col,distortion=0,g=fx):
    segs=102
    vs=[];ff=[]
    for i in range(segs+1):
        a=begin+(end-begin)*i/segs
        bump=distortion*(random.random()-.5)
        for j in [-1,1]:
            b=r+bump+j*.5*thick*(1 if end-begin>=pi*1.999 else sin(pi*i/segs)**.67)
            vs.append((cos(a)*b,sin(a)*b,0))
        if i:ff.append((2*i-2,2*i-1,2*i+1,2*i))
    o=obj(name,g,p,vs,ff,L,col,center,False);o.visible_shadow=False;return o
def shock(t1,t2,x,y,z,r,thick,col):
    ob=circle('Onda de impacto',None,(x,y,z),r,thick,0,2*pi,col)
    active(ob,t1,t2)
    for f,k in [(t1-1,.0001),(t1,.17),(t1+(t2-t1)*.56,.83),(t2,1),(t2+1,.00001)]:scl(ob,f,k)
    return ob
for t in [28,54,103,178,211,242,265,316,347,390]:
    flare(t-2,t+7,star('Reflejo del cristal',fx,torso,(0,-47.5,56),28,18,(2.65,4.2,8.5)))
    flare(t,t+6,star('Reflejo de la corona',fx,neck,(0,-39,22),14,8,(2.4,4,7)))
# Destellos breves en las aristas
for i,(g,a,t) in enumerate([(neck,(24,-12,43),18),(torso,(-47,-19,86),25),(neck,(-24,-13,36),50),(torso,(20,-27,49),94),(torso,(45,-20,87),165),(neck,(0,-21,48),235),(neck,(-17,-24,27),246),(torso,(-46,-20,87),253),(neck,(24,-13,39),333),(neck,(-23,-13,35),402),(torso,(43,-26,84),412)]):
    glint=star('Reflejo del oro',fx,g,a,8,13,(3.4,2.85,.77));glint.rotation_euler.y=.35*(-1)**i
    flare(t-2,t+5,glint)
def spark(pos,t,dt,dest,r,col=(.41,2.75,8)):
    s=star('Chispa',fx,None,pos,r*.62,r,col)
    flare(t,t+dt,s)
    eul(s,t,0,random.uniform(-20,20),0);eul(s,t+dt,0,random.uniform(-120,120),0)
    s.location=pos
    loc(s,t,*pos);loc(s,t+dt,*dest)
for s,i,o,r,h,par,bp,a,b,c,phi,idx in events:
    t=round(b)
    x=238*sin(phi);y=218*cos(phi)
    shock(t,t+6,x,y,1.05,29,2.25,(.13,1.32,3.6))
    for k in range(4):
        ang=random.uniform(0,2*pi)
        spark((x,y,2),t+random.randint(0,1),random.randint(6,12),(x+38*cos(ang),y+38*sin(ang),random.uniform(14,59)),random.uniform(2,5))
    if idx%2:
        spark((x,y,19),c,12,(x*.76,y*.78,190),5.8)
    # short aura streaks rising from the detachable feathers
    if i>1:
        for j in range(2):
            t=a+random.randint(5,8)
            spark((s*(145+i*10),8,249),t,random.randint(7,15),(s*random.uniform(111,244),random.uniform(-60,60),random.uniform(290,404)),random.uniform(2.8,5.5))
# Activación del círculo de invocación
magic_ring=ctrl('Círculo de invocación',(0,0,.91),g=fx)
for f,scal in [(1,.000001),(140,.000001),(149,.83),(154,1),(179,1),(190,.001),(191,.000001)]:scl(magic_ring,f,scal)
eul(magic_ring,143,0,0,0);eul(magic_ring,191,0,0,65)
for i in range(2):
    ob=circle('Sello exterior',magic_ring,(0,0,.08*i),230-i*16,1.83-i*.34,0,2*pi,(.02,.84,3.1));active(ob,143,191)
for i in range(12):
    t=i*2*pi/12
    o=circle('Sello · segmento',magic_ring,(0,0,.05),222,3.6,t+.065,t+pi/6-.065,(.037,1.14,4.3))
    active(o,143,191)
    x,y=cos(t)*222,sin(t)*222
    o=star('Sello · rombo',fx,magic_ring,(x,y,.3),11,15,(.31,2.36,5.5))
    o.rotation_euler=(pi/2,0,t)
    active(o,143,191)
# Preparación del salto y onda expansiva al caer
for pa in [(263,278,238,2.8),(267,282,314,1.25),(350,366,372,4.4),(353,371,318,2.3),(355,365,180,2.75)]:
    shock(pa[0],pa[1],0,0,1.1,pa[2],pa[3],(.12,2.12,5.4))
for t,num,maxh,maxr in [(263,24,203,174),(350,44,138,285)]:
    for i in range(num):
        a=2*pi*i/num+random.uniform(-.1,.1)
        dist=random.uniform(65,maxr)
        spark((cos(a)*48,sin(a)*48,3),t+random.randint(0,4),random.randint(8,22),(dist*cos(a),dist*sin(a),random.uniform(20,maxh)),random.uniform(2.3,6),(.28,1.95,4) if i%4 else (3.3,1.74,.56))
# Arco de estela alrededor del cuerpo durante el giro
for j in range(6):
    t=290+2*j
    ob=circle('Estela de giro',None,(0,0,266+23*j),194+12*j,3.1+1.7*(j%2),0,pi*1.34,(.07,1.84,5.7) if j%2 else (.23,.57,3.6))
    active(ob,t,t+20)
    eul(ob,t,14,-16,30+j*83);eul(ob,t+20,14,-16,433+j*83)
    scl(ob,t-1,.00001);scl(ob,t,.33);scl(ob,t+10,1);scl(ob,t+20,1.13);scl(ob,t+21,.00001)
    loc(ob,t,0,0,216+16*j);loc(ob,t+20,0,0,348+26*j)
# Rayos ramificados; hacia tierra en el descenso. Destello eléctrico final.
for j in range(8):
    side=(-1)**j
    start=346+j
    xx=side*random.uniform(142,285)
    yy=random.uniform(15,145)
    pts=arc_pts((xx*.45,yy,1075+random.uniform(-110,140)),(xx,yy,0),24,46)
    for k in range(3):
        path=pts
        if k:
            z=random.randint(9,18)
            v=V(pts[z])+V((random.uniform(-74,74),0,-random.uniform(100,200)))
            path=arc_pts(pts[z],v,9,21)
        path=[(*v,1-ii/(len(path)*1.14)) for ii,v in enumerate(path)]
        bolt=arcmesh('Relámpago',fx,None,path,3 if not k else 1.4,L,(.56,3.7,11))
        active(bolt,start,start+2)
        scl(bolt,start-1,.00001);scl(bolt,start,1);scl(bolt,start+2,1);scl(bolt,start+3,.00001)

# Espalda y garganta: superposición de escamas para las vistas en escorzo
for s in (-1,1):
    for j in range(3):
        scaleFeather(armor,torso,s,(4+6*j,-19,101),(5+8*j,-30+j*3,73+j*3),7.2,6,ind,(2,-3,2),-.04,'Gola baja')
        scaleFeather(armor,torso,s,(7+5*j,21,65),(7+10*j,19,10+6*j),10,7,mid,(6,5,1),.065,'Manto escapular')
        scaleFeather(armor,torso,s,(8+5*j,18,77),(20+9*j,24,32+6*j),9,8,ind,(2,6,0),.04,'Manto dorsal')
    rail('Arnés posterior',armor,torso,s,[(2,27,31,.1,.1),(14,27,40,3,3),(31,23,53,4,4),(38,10,60,.1,.1)],gold,.09)
rear=ctrl('Broche dorsal',(0,32,42),torso)
rear.rotation_euler.z=pi
jewel('Broche · oro',armor,rear,(0,0,0),13,19,5,G,gold,lit=.16)
jewel('Broche · esmalte',armor,rear,(0,-5,0),8.7,13,3,E)
for o in list(fx.objects):
    if o.type=='MESH':o.visible_shadow=False
sc.frame_set(49)

# VALLE DE LA AURORA   ·   Paisaje esculpido mediante vértices de color
random.seed(511)
isles=group('04   VALLE DE LA AURORA')
far=group('01   Cielo y alta montaña', isles)
val=group('02   Ribera, cascadas y colinas', isles)
plaza=group('03   Claros de piedra y flores',isles)
wind=group('04   Viento y ascuas',isles)
newfx=group('05   HABILIDADES')
storm=group('01   Ciclón de plasma',newfx)
enemy=group('02   Centinela de obsidiana',newfx)
strike=group('03   Bombardeo y lanza',newfx)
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
        ob.visible_shadow=shadow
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
    o=m.flush('Bóveda pintada 360°',cloudG,skyM)
    layer=o.data.uv_layers.new(name="Anillo")
    layer.data.foreach_set("uv",np.array([[(j+u)/n,v] for j in range(n) for u,v in ((0,0),(1,0),(1,1),(0,1))],dtype='f').ravel())
    eul(o,-120,0,0,-.54);eul(o,N,0,0,1.43)
mundo()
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
def rockies(level,dist):
    w=1620 if level==0 else 1110
    ang=np.linspace(-2.94,1.76,w,endpoint=True)[None,:];row=np.linspace(0,1,33)[:,None]
    v=ang+row*.049*fb(ang*6.5,level)+.021*row*rough(ang*16,3*row)
    ridge=rough(v*11+38*level,row*1.4)
    if level==0:
        ht=.078+.038*fb(v*8,0)+.017*ridge
        for a,j,r in [(-.211,.15,.124),(-.125,.094,.057),(.382,.183,.163),(.445,.136,.104),(.97,.193,.17),(-.79,.192,.097),(-.93,.142,.13),(-1.422,.112,.126),(-1.84,.159,.09),(-2.03,.192,.173),(-2.5,.12,.1)]:
            ht+=j*clip(1-abs(v-a)/r)**1.21
    else:
        ht=.044+.042*fb(v*7,21)+.018*ridge
        for a,j,r in [(-.334,.09,.105),(.109,.056,.122),(.422,.082,.121),(.854,.168,.165),(-.918,.093,.12),(-1.134,.145,.131),(-1.78,.127,.12),(-2.132,.129,.127),(-2.6,.12,.1)]:
            ht+=j*clip(1-abs(v-a)/r)**.71
    ht+=.012*fb(v*41,2.27*row)+.007*rough(v*111,row*8)
    z=ht*(.744-row*.56)-.081*row
    w1=rough(v*26,row*2.6)
    d=dist*(1-.28*row+.066*ridge+.033*w1+.017*rough(v*67,row*2.1)+.004*rough(v*160,row*6))
    xyz=np.stack((d*np.sin(ang),d*np.cos(ang),dist*z),axis=2)
    dx=xyz[:-1,1:]-xyz[:-1,:-1];dy=xyz[1:,:-1]-xyz[:-1,:-1]
    normals=np.cross(dx,dy);normals/=np.linalg.norm(normals,axis=2)[...,None]+1e-5
    nl=(normals@np.array([.68,.26,-.685]))*.84
    mix1=clip(.48+nl*.88)+.18*fb(v*54,4*row)[:-1,:-1]
    h=z[:-1,:-1]
    stone=blend('4979b1' if not level else '305c91','93c4dd' if not level else '8cc6ca',mix1)
    if not level:
        snow=blend('91c6ed','f5fcff',smoothn((mix1-.12)*1.4))
        stone=blend(stone,snow,smoothn((h+.018*w1[:-1,:-1]+.052*nl-.125)*57))
    else:
        stone=blend(stone,blend('418aac','6cbbb6',mix1),smoothn((.13-h)*11)*smoothn(2*nl+.46))
    stone=blend(stone,'bbeafb' if not level else '87d9ed',(1-.77*smoothn((h+.012)*7))*(.86 if not level else .74))
    grid('Cumbres nevadas' if not level else 'Montañas de jade',far,xyz,stone,P)
rockies(0,24100);rockies(1,13700)
print("Cordillera",flush=True)


# Suelo continuo del valle, lecho de la laguna y sombras de las nubes.
def sCurve(x):return .5+.5*np.tanh(x)
LAGO=-113.
def suelo(x,y):
    r=np.hypot(x,y);a=np.arctan2(x,y)
    borde=723+75*np.sin(a*5)+63*np.sin(a*7)+78*fb(x/209,y/209)
    pradera=rough(x/258,y/258)
    cercano=-6+pradera*29+9*fb(x/62,y/62)-204*smoothn((r-borde)/328)
    cercano=np.maximum(cercano,-13-200*smoothn((r-borde+161)/378))
    cercano=-8+(8+cercano)*smoothn((r-293)/142)
    riberas=3090+613*np.cos(a*6)+252*np.sin(11*a)+204*rough(x/767,y/767)
    valles=-144+smoothn((r-riberas+326)/1830)*(328+167*rough(x/883,y/939)+172*np.sin(a*8))
    valles+=39*rough(x/427,y/456)+11*rough(x/110,y/109)
    valles+=smoothn((r-4180)/3480)*(410+339*rough(x/1093,y/1390))
    valles-=520*smoothn((r-9340)/1150)
    valles-=152*smoothn((riberas-r)/911)
    return np.where(r<1330,cercano,valles)
def cota(x,y):return float(suelo(np.array(x,dtype=float),np.array(y,dtype=float)))
def textura(tag,display,S,contraste):
    material=matsetup(tag,display);tr=material.node_tree
    v=nd(tr,'ShaderNodeVertexColor',{},-670,360,layer_name='Esmalte').outputs[0]
    world=nd(tr,'ShaderNodeNewGeometry',{},-1240,-120).outputs[0]
    f=nd(tr,'ShaderNodeTexNoise',{'Vector':world,'Scale':S,'Detail':3.5,'Roughness':.61},-970,-70).outputs[0]
    f=nd(tr,'ShaderNodeMath',{0:f,1:contraste,2:1-.5*contraste},-680,-80,operation='MULTIPLY_ADD').outputs[0]
    col=nd(tr,'ShaderNodeVectorMath',{0:v,'Scale':f},-392,180,operation='SCALE').outputs[0]
    emit=nd(tr,'ShaderNodeEmission',{0:col},-126,106)
    nd(tr,'ShaderNodeOutputMaterial',{0:emit.outputs[0]},78,90)
    return material,emit.inputs[1]
pastel,flashpastel=textura('Praderas  ·  manchas de luz','90ce48',.034,.87)
roca,_=textura('Granito  ·  vetas finas','6d8098',.023,1.25)
def cerros():
    ang=np.linspace(-pi,pi,512,endpoint=False)[None,:]
    dist=np.concatenate([np.linspace(232,1100,67),np.linspace(1140,3520,48),np.linspace(3580,10700,69)])[:,None]
    x,y=dist*np.sin(ang),dist*np.cos(ang)
    h=suelo(x,y)
    light=clip(.58+(suelo(x+12,y+7)-suelo(x-12,y-7))*.039)
    manchas=rough(x*.00131,y*.00148)*.77+.42*rough(x*.007,y*.007)+.13*rough(x*.033,y*.033)
    v=clip(light*.41+.211*manchas+.27)
    tono=blend(blend('125757','449751',v*1.63),blend('87c741','e5df60',manchas*.54+.31),smoothn(v*1.68-.42))
    tono=blend(tono,'175562',smoothn(-.64*manchas+.09)*.78)
    tono=blend(tono,'b9d7be',smoothn((-79-h)*.029))
    tono=blend(tono,'2d9eb2',smoothn((-109-h)*.042))
    tono=blend(tono,'66b6da',smoothn((dist-631)/8104)*.82)
    tono=blend(tono,'a0dcf6',smoothn((dist-4830)/6050)*.76)
    grid('Senda florida y vegas del río',val,np.stack([x,y,h],axis=-1),tono,pastel,True)
cerros()
# La superficie refleja los objetos de esta misma escena con ondas animadas.
cy.max_bounces=1;cy.glossy_bounces=1
def agua():
    aqua=matsetup('Laguna  /  reflejo del valle y corriente','20cbcf');tr=aqua.node_tree
    source=nd(tr,'ShaderNodeNewGeometry',{},-1370,-50).outputs[0]
    t=nd(tr,'ShaderNodeVectorMath',{0:source,1:(.028,.032,.009)},-1150,0,operation='MULTIPLY').outputs[0]
    t=nd(tr,'ShaderNodeVectorMath',{0:t,1:(0,0,0)},-970,0,operation='ADD')
    for f in [-120,N]:
        t.inputs[1].default_value=(f*.017,f*.012,f*.02)
        t.inputs[1].keyframe_insert(data_path='default_value',frame=f)
    n=nd(tr,'ShaderNodeTexNoise',{'Vector':t.outputs[0],'Scale':.48,'Detail':1.4,'Roughness':.45},-765,-30)
    d=nd(tr,'ShaderNodeVectorMath',{0:n.outputs[1],1:(.5,.5,.5)},-520,30,operation='SUBTRACT').outputs[0]
    norm=nd(tr,'ShaderNodeVectorMath',{0:d,1:(.084,.084,.1),2:(0,0,1)},-306,17,operation='MULTIPLY_ADD').outputs[0]
    refl=nd(tr,'ShaderNodeBsdfAnisotropic',{'Color':(.125,.255,.31,1),'Roughness':.002,'Normal':norm},0,90).outputs[0]
    fac=nd(tr,'ShaderNodeMath',{0:n.outputs[0],1:2.5,2:-.69},-460,-312,operation='MULTIPLY_ADD',use_clamp=True).outputs[0]
    tone=nd(tr,'ShaderNodeMixRGB',{0:fac,1:(.008,.154,.263,1),2:(.01,.495,.472,1)},-157,-288).outputs[0]
    lum=nd(tr,'ShaderNodeEmission',{0:tone,1:.87},64,-192).outputs[0]
    s=nd(tr,'ShaderNodeAddShader',{0:lum,1:refl},322,48).outputs[0]
    nd(tr,'ShaderNodeOutputMaterial',{0:s},541,41)
    m.disk(0,0,LAGO,8600,8600,'16bacc',128)
    m.flush('Río vivo',val,aqua)
    for i in range(1760):
        ang=ran(-2.9,1.5)
        x,y,z=pol(ran(864,4600),ang,LAGO+.4+ran(0,.68));r=ran(2,32)
        dx,dy=r*cos(ang),-r*sin(ang)
        m.add([(x-dx,y-dy,z),(x+.034*dy,y+.05*dx,z),(x+dx,y+dy,z),(x-.052*dy,y-.039*dx,z)],choice(['adfffc','5ae8f6','9ef5ed',(1.52,1.58,1.75)]))
    o=m.flush('Puntos de sol sobre el agua',val,Glow)
    for f in range(-120,750,15):loc(o,f,7*sin(f*.057),4*cos(f*.07),0)
agua()
print('Agua y terreno',flush=True)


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
    if dist is None:
        dist=0 if hypot(x,y)<1450 else (1 if hypot(x,y)<3430 else (2 if hypot(x,y)<5360 else 3))
    k=(c,kind,dist)
    if k not in trees:
        o=tree(len(trees),* (c,dist,kind))
        trees[k]=o
    else:
        o=put(bpy.data.objects.new(('Arbusto' if kind else 'Roble')+'  /  '+str(c),trees[k].data),woods)
        o.visible_shadow=False
    o.rotation_euler.z=ran(-.36,.29)
    o.scale=(h/210,h/210,h*ran(.88,1.18)/210*(.65 if kind else 1))
    o.location=(x,y,z)
    return o
# Reparto por grupos, dejando el curso del río limpio.
pts=[]
for _ in range(241):
    a=ran(-2.815,1.34);d=ran(1960,7450)
    X,Y,_=pol(d,a,0);t=choice([0,0,0,2,1,4,1,3])
    for i in range(random.randint(4,13)):
        pts.append((X+ran(-361,361),Y+ran(-276,276),t if i%5 else choice([0,2,1]),ran(94,276)))
xs,ys,kinds,hgts=map(np.array,zip(*pts))
zs=suelo(xs,ys)
for x,y,z,h,c in zip(xs,ys,zs,hgts,kinds):
    if z<LAGO+9 or (850<x<1900 and 2610<y<4660):continue
    plant(x,y,z-11,h,int(c),dist=3 if hypot(x,y)>5100 else 2)
print("Arboledas",len(woods.objects),flush=True)
# Riscos: estratos verticales y lomas de musgo en los bordes.
def cliff(x,y,z,rx,ry,base,grass=True,n=10):
    a0=ran(-.27,.27)
    h=z-base
    u=ran(-.18,.19);v=ran(-.18,.17)
    vs=[];L=hypot(x,y)
    f=.02+.33*smooth((L-1700)/5700)
    for j in range(n):
        a=tau*j/n+a0+ran(-.1,.1)
        k=ran(.8,1.17)
        cap=z+ran(-.046,.046)*rx+cos(a)*.049*rx
        row=[]
        for w,b in [(1.53,0),(1.04,ran(.29,.66)),(.97,.864),(.88,.979),(.814,1),(.52,1.033)]:
            dx=k*rx*w*cos(a);dy=k*ry*w*sin(a)
            row.append((x+dx+rx*u*(1-b),y+dy+ry*v*(1-b),base+(cap-base)*b))
        vs.append(row)
    for i in range(n):
        row=vs[i];pr=vs[i-1]
        light=sat(.49-.56*cos(i*tau/n)-.28*sin(i*tau/n)+ran(-.23,.18))
        c1=mix('314665','8a8894',light);c2=mix('385584','b0abb0',light); c3=mix('536d95','ffe4bf',light)
        top=mix('317152','b6d83d',.19+light*.73) if grass else c3
        p=[gain(c1,.71),c1,c2,c3,top,top]
        for k in range(5):
            c=mix(p[k],'79c6ed',f);d=mix(p[k+1],'81c6e3',f)
            m.add([row[k],row[k+1],pr[k]],[c,d,gain(c,.85)])
            m.add([pr[k],pr[k+1],row[k+1]],[c,gain(d,ran(.73,.94)),d])
        m.add([row[-1],pr[-1],(x,y,z+rx*.11)],mix(top,'9dd5dc',f))
def penon(t,d,r,z):
    x,y,_=pol(d,t,0)
    cliff(x,y,z,r,r*.86,-208)
    for i in range(13):
        a=tau*i/13
        k=ran(.16,.453)*r
        X=x+cos(a)*r*.88;Y=y+sin(a)*r*.79
        h=ran(.23,1.01)*(z+112)-112
        cliff(X,Y,h,k,k*.89,-211)
        if i%2 and h>18:
            plant(X,Y,h+k*.058,ran(.57,.96)*k,choice([0,2,4]),dist=2)
        for j in range(2):
            b=ran(.18,.46)*k
            cliff(X+cos(a)*k*ran(.74,1.21),Y+sin(a)*k*ran(.66,1.07),h-ran(.02,.67)*(h+112),b,b,-168,False,6)
    for i in range(7):
        a=ran(.0,tau);w=ran(.2,.74)*r
        plant(x+w*sin(a),y+.8*w*cos(a),z+r*.056,ran(91,253),choice([0,0,2,1,4]),dist=2)
for args in [(-.64,3940,591,571),(-.57,3260,534,382),(.78,2930,573,364),(.63,4201,592,607),(-.938,4300,717,707),(.91,5280,854,936),(-1.32,3890,519,293),(-1.746,4730,717,578),(-2.05,3840,545,457),(-2.19,5250,987,832),(-2.45,3530,586,553),(.015,5270,472,267),(-.084,6430,729,517),(-1.44,6210,814,921),(.482,6210,681,649)]:
    penon(*args)
m.flush('Agujas de granito y cornisas',val,roca)


# Cataratas formadas por lenguas de agua desiguales, reflejos y espuma.
def caida(a,d,z,r):
    x,y,_=pol(d,a,z)
    cliff(x,y,z,r,r*.8,-198,True,13)
    t=V((cos(a),-sin(a),0));b=V((-sin(a),-cos(a),0))
    for s in [-1,1]:
        for k in range(4):
            v=V((x,y,0))+b*r*(.56-.296*k)+t*r*s*(.51+k*.14)
            h=z+ran(-.34,.24)*r
            cliff(v.x,v.y,h,r*.32,r*.35,-178,True)
            plant(v.x,v.y,h+8,ran(.25,.41)*r,choice([0,4,2]),dist=2)
    for k in range(22):
        v=V((x,y,0))+b*ran(-.64,.36)*r+t*ran(-.62,.69)*r
        plant(v.x,v.y,z+.064*r,ran(.22,.64)*r,0 if k%3 else 1,dist=2)
    m.flush('Desfiladero',val,roca)
    p=V((x,y,z+.069*r))
    def water(w,v):
        return p+t*r*w+b*r*(.31+.562*min(1,v*4.6)+.353*v+.095*v*v)+V((0,0,-(p.z-LAGO)*max((v-.128)/.872,0)**1.43))
    for pos,wd in [(-.302,.076),(-.17,.093),(-.036,.137),(.088,.106),(.261,.035)]:
        for k in range(6):
            l=pos+wd*(k/3-1);u=l+wd/3
            light=ran(.82,1.18)
            for j in range(14):
                v=j/14;v1=(j+1)/14
                def wc(h):
                    return gain(alpha(h,[(0,'3adbd2'),(.16,'f3ffef'),(.23,'abf5ff'),(.62,'48bbe2'),(.88,'94edfa'),(1,'ecffff')]),light)
                m.add([water(l,v),water(u,v),water(u,v1),water(l,v1)],[wc(v),wc(v),wc(v1),wc(v1)])
    m.flush('Salto del río',val,Dusk)
    for j in range(8):
        for i in range(15):
            t1=ran(-.33,.286);v=ran(.29,.868)
            if .207<t1<.226:continue
            w=ran(.001,.019)
            height=ran(.014,.069)
            m.add([water(t1,v)+b*16,water(t1+w,v)+b*16,water(t1+w,v+height)+b*16,water(t1,v+height)+b*16],['a1efff','cffcff','f1ffff','aef2ff'])
        o=m.flush('Hilos de agua',val,Glow)
        for f in range(-132+j*2,751,16):
            loc(o,f,0,0,11)
            loc(o,f+15,*(b*(r*.108)+V((0,0,-108))))
    for k in range(4):
        for i in range(19):
            h=ran(.018,.073)*r
            v=water(ran(-.446,.389),1)+b*ran(-.052,.135)*r
            nube(v,h*1.84,h*1.69,h,('2eb3d9','70e0f4','c0f3ff','fcffff'),-1)
            m.disk(v[0],v[1],LAGO+1.17+ran(0,2),h*3.2,h*2.76,choice(['7ae7fa','b1fafd','31ceda']))
        o=m.flush('Rocío',val,Glow)
        for f in range(-130,744,6):
            loc(o,f,2*cos(f*.28+k),0,3+7*sin(k*2+f*.29))
caida(-.402,2986,457,459)
caida(-1.803,2380,476,417)
caida(.824,3696,695,532)


# Al otro lado del río, un caserío en la colina y el molino.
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
    for k in range(-140,762,24):eul(velas,k,0,k*.437+21,0)
def villa(x,y,z,w):
    h=1.49*w;d=.746*w
    for s in [-1,1]:
        m.add([(x+s*w,y-d,z-60),(x+s*w,y+d,z-60),(x+s*w,y+d,z+h),(x+s*w,y-d,z+h)],'998982')
        m.add([(x-w,y+d*s,z-62),(x+w,y+d*s,z-62),(x+w,y+d*s,z+h),(x,y+d*s,z+h+w*.87),(x-w,y+d*s,z+h)],'f6dca7')
        m.add([(x+w*1.2*s,y-d*1.21,z+h-9),(x+w*1.2*s,y+d*1.22,z+h-9),(x,y+d*1.22,z+h+w),(x,y-d*1.21,z+h+w)],'dc5835' if s<0 else '783044')
        m.shaft(x+.56*w,y+.3*w,z+h,.93*w,w*.104,w*.114,'443249','755053',4)
    for k in [-1,0,1]:
        a=x+k*w*.66;y1=y-d-1
        m.add([(a-.124*w,y1,z),(a+.124*w,y1,z),(a+.124*w,y1,z+h*.72),(a-.124*w,y1,z+h*.72)],'384462')
def loma(x,y,z,r,ang,size):
    cliff(x,y,z,r,r,-228,True,17)
    for i in range(13):
        t=i*tau/13;rrr=ran(.148,.45)*r
        v=V(pol(r*.868,t,z-ran(.08,.24)*r))+V((x,y,0))
        cliff(v.x,v.y,v.z,rrr,rrr*.81,-189,True)
        for j in range(3):
            plant(v.x+ran(-1,1)*rrr*.59,v.y+ran(-1,1)*rrr*.49,v.z+.04*rrr,ran(.21,.53)*r,choice([1,0,4,2,3]),dist=2)
    m.flush('La colina del molino',homes,roca)
    molino(x,y,z+r*.085,size,ang)
    for i in [-.66,-.36,.344,.48,.62]:
        villa(x+r*i,y-r*ran(.116,.471),z+.067*r,ran(.057,.118)*r)
    m.flush('Tejados al sol',homes,Dusk)
loma(1382,3550,208,628,-.32,1.14)
loma(-3891,-752,203,584,-1.14,.96)
print('Molinos',flush=True)


# Hierbas de primer término y flores de cinco pétalos. Bordes dentados en la senda.
rnglocal=np.random.default_rng(1121)
def macizo():
    for i,(x,y,h,k) in enumerate([(-742,338,415,0),(713,454,373,2),(-745,-245,254,0),(-714,-483,212,4),(-881,775,299,1),(577,774,177,3),(-596,760,143,2),(-564,-778,156,3),(-161,-944,170,1)]):
        z=cota(x,y)
        if z<-124:
            z=-61;cliff(x,y,z,172,156,-225,True)
        plant(x,y,z-8,h,k,dist=0 if h>280 else 1)
    for k in range(70):
        a=ran(-pi,pi);r=ran(552,916)
        if abs(a)<.27 or (a<-1.1 and a>-1.99 and k%3):continue
        x,y,_=pol(r,a,0);z=cota(x,y)
        if z<LAGO-13:continue
        h=ran(.029,.108)*r
        cliff(x,y,z+h*.54,h*1.35,h,z-1.3*h,k%3==0,7)
        if k%2:
            plant(x+17,y-21,z-9,h*1.92,choice([0,2,1,1,3]),kind=1,dist=1)
    m.flush('Pizarras del talud',plaza,roca)
macizo()
def flor(x,y,z,h,hue):
    v=V((x,y,z));r=h*ran(.172,.367)
    a=ran(-1,1);u=V((x+a*h*.27,y+h*ran(-.14,.16),z+h))
    m.add([v-V((1,0,0)),u,v+V((1,0,0))],['294e36','d4e753','5e972e'])
    n=5;ph=ran(0,6)
    for j in range(n):
        t=tau*j/n+ph
        d=V((cos(t),sin(t)*.81,.338+.622*sin(t)))
        e=V((-sin(t),cos(t)*.76,cos(t)*.54))
        m.add([u,u+(d*.647+e*.423)*r,u+d*r,u+(d*.704-e*.422)*r],[hue[0],hue[1],hue[1],hue[1]])
    m.add([u+V((r*.293*cos(tau*j/5),r*.25*sin(tau*j/5),r*(.118+.213*sin(tau*j/5)))) for j in range(5)],hue[2])
def prado():
    colores=[('ffd982','fff9ee','ffac26'),('d2d7ff','fcffff','ffc400'),('dd613c','ffbb14','d34d11'),('5745cf','bf96ff','f9dbfd'),('8454b4','ed9ce3','fffdad'),('4d56d9','8db8ff','d9fbfd')]
    pts=[]
    for i in range(780):
        ang=ran(-pi,pi)
        x,y,_=pol(ran(322,858),ang,0)
        hue=choice([0,0,0,1,1,1,2,3,3,5,5])
        for j in range(24):
            pts.append((x+ran(-64,64),y+ran(-58,58),hue,j<3 and i%4!=0))
    xs,ys,cs,has=map(np.array,zip(*pts))
    zs=suelo(xs,ys);rs=np.hypot(xs,ys)
    v=rough(xs*.006,ys*.006)+.33*fb(xs*.065,ys*.065)
    for g in range(5):
        for i in range(g,len(zs),5):
            x,y,z,r=xs[i],ys[i],zs[i],rs[i]
            if z<-82 or r<319+18*sin(atan2(x,y)*6) or (r<445 and z<-6 and ran(0,1)<.59):continue
            z=max(z,-1.62) if r<447 else z-1.41
            if r<355 and z<-.2:continue
            l=v[i];h=ran(6,23)*(1+.23*l)
            c1=mix('0d4a43','639327',sat(.61+.375*l));c2=mix('37a453','e1ed45',sat(.48+.38*l))
            for j in range(4):
                ht=h*ran(.58,1.222);w=ran(1.8,4.31)
                dx=ran(-13,18);dy=ran(-12,15);xx=x+dx*.36;yy=y+dy*.33
                m.add([(xx-w,yy-.51*w,z),(xx+w,yy+.51*w,z),(x+dx,y+dy,z+ht)],[c1,c1,gain(c2,ran(.68,1.42))])
            if has[i]:flor(x,y,z,ran(12,26.6),colores[cs[i]])
        o=m.flush('Anémonas, margaritas y briznas  •  '+str(g+1),plaza,Dusk)
        # Los tallos siguen clavados al suelo mientras las puntas se desplazan.
        basekey=o.shape_key_add(name='Reposo',from_mix=False)
        q=o.shape_key_add(name='Brisa',from_mix=False)
        coords=np.empty(len(q.data)*3,'f');q.data.foreach_get('co',coords)
        coords=coords.reshape(-1,3)
        ends=np.array([(k.loop_start+k.loop_total-1) for k in o.data.polygons if k.loop_total==3],dtype='i')
        coords[ends,0]+=3.2+1.25*np.sin(coords[ends,1]*.09)
        coords[ends,1]+=2.08
        q.data.foreach_set('co',coords.ravel())
        for f in range(-135,751,6):
            q.value=sat(.48+.28*sin(f*.146+g*.765)+.21*sin(f*.062+g*.46)+.46*gauss((f-353)/8))
            q.keyframe_insert('value',frame=f)
prado()
# Pétalos llevados por el viento
for k in range(11):
    for i in range(23):
        t=ran(-pi,pi);p=V(pol(ran(288,883),t,ran(7,464)))
        u=ran(-pi,pi);s1=ran(.98,3.84);v=V((s1*sin(u),s1*cos(u),s1*.66))
        b=V((s1*cos(u)*.4,-s1*sin(u)*.62,.33*s1))
        co=choice(['fff898','f99b18','fffdf8','fffad4','c6e639','fba375'])
        m.add([p-v,p+b,p+v,p-b],[gain(co,.75),co,gain(co,1.55),co])
    o=m.flush('Semillas viajeras',wind,Glow)
    for f in range(-130,737,11):
        loc(o,f,98*sin(.016*f+k),32*cos(.04*f+.23*k),37*sin(.052*f+k))
        eul(o,f,0,0,.06*k+(-.119+.028*k)*f-23*smooth((f-264)/83))
print('Prado',flush=True)

# Mirador: losas individuales, incrustaciones y hierbas en la orilla
m.disk(0,0,-1.2,450,450,"253449",96)
# Suelo: brillo azul de las descargas y sombras de las patas
rockM=matsetup('Piedra azul  /  luz reflejada','395379')
tr=rockM.node_tree
stone=nd(tr,'ShaderNodeVertexColor',{},-600,100,layer_name='Esmalte').outputs[0]
sh=nd(tr,'ShaderNodeBsdfDiffuse',{0:stone},0,170).outputs[0]
amb=nd(tr,'ShaderNodeEmission',{0:stone,1:.36},0,-80);floorlight=amb.inputs[1]
nd(tr,'ShaderNodeOutputMaterial',{0:nd(tr,'ShaderNodeAddShader',{0:sh,1:amb.outputs[0]},210,145).outputs[0]},440,160)
for b,(r1,r2,n) in enumerate([(0,76,8),(76,161,12),(161,242,16),(242,289,24),(289,368,32),(368,450,40)]):
    for j in range(n):
        t=(j+b*.5)*tau/n;v=t+tau/n
        solc=mix('415574','8193a6',ran(.25,.84))
        for k in range(5):
            a=t+.004+(v-t-.008)*k/5;b1=t+.004+(v-t-.008)*(k+1)/5
            m.add([pol(r1+.64,a,0),pol(r1+.64,b1,0),pol(r2-.64,b1,0),pol(r2-.64,a,0)],[solc,solc,gain(solc,.85),gain(solc,.85)])
m.flush('Seis gradas / sombra de las alas',plaza,rockM,shadow=True)
for r,w in [(69,1.35),(75,2),(151,1),(156,2),(244,2),(247,1.45),(282,2),(288,1.5),(367,2),(426,3),(431,1.5)]:
    m.loop(r,.21,w,'ae8657' if w>1.8 else '6f737e')
for j in range(16):
    t=j*tau/16
    def facet(p,q,w,z,col):
        m.add([pol(p,t,z),pol((p+q)/2,t+w,z),pol(q,t,z),pol((p+q)/2,t-w,z)],col)
    facet(73,242,.099,.12,'273354')
    facet(74,215,.064,.16,'5a5871')
    facet(77,201,.054,.18,'283b5f')
    facet(79,141,.04,.23,'b38554')
    facet(210,237,.028,.21,'9e7659')
    facet(251,279,.051,.21,'d19555')
    facet(253,277,.035,.25,'375079')
    facet(296,358,.042,.22,'777383')
    for s in (-1,1):
        m.strip(pol(265,t+s*.06,.17),pol(265,t+s*.156,.17),2,'9a836c')
        m.strip(pol(265,t+s*.156,.17),pol(275,t+s*.186,.17),2,'9a836c')
m.flush('Astrolabio  /  latón antiguo',plaza,pattern)
for k in range(16):
    t=k*tau/16
    m.add([pol(255,t,.32),pol(265,t+.029,.32),pol(275,t,.32),pol(265,t-.029,.32)],'4aaac6')
m.flush('Nácar tallado',plaza,Frost)
# Faroles de la senda
# Cambios de luz activados por las habilidades
bursts=[(18,.26),(57,.39),(104,.37),(124,.66),(134,.55),(144,.79),(162,.36),(192,.32),(212,.51),(242,.3),(266,.58),(288,.39),(323,.55),(349,1),(355,.64),(393,.43),(442,.39),(471,.55),(488,.77),(505,.65),(522,.71),(542,.6),(571,.57),(582,.94),(598,.79),(609,1),(615,.65),(663,.4),(697,.35)]
def force(f):return sum(a*gauss((t-f)/4.3) for t,a in bursts)
for f in range(1,N+2,2):
    e=force(f)
    for socket,val in [(flashsky,1+.18*e),(flashland,1+.5*e),(flashgold,.84+.95*e),(floorlight,.34+1.64*e)]:
        socket.default_value=val;socket.keyframe_insert(data_path='default_value',frame=f)
    sun.energy=2.36-.72*e;sun.keyframe_insert(data_path='energy',frame=f)
random.seed(8101)

# Ataques conectados a las posiciones de las plumas.
icearc=(.12,3.3,11.8)
azure=(.01,.68,5.5)
white=(1.95,6.2,13)
violet=(1.15,.29,4.7)
hot=(4.1,1.52,.28)
def gate(o,start,end):
    active(o,start,end)
    for t,v in [(1,True),(start,False),(end+1,True)]:key(o,'hide_viewport',t,v)
    return o
def jag(A,B,amp,ns=24):
    a=V(A);b=V(B);ax=(b-a).normalized()
    x=ax.orthogonal().normalized();y=x.cross(ax)
    uu=ran(0,6);vv=ran(0,6)
    return [a.lerp(b,t)+(x*(sin(uu+10*t)+.6*cos(t*27)+ran(-.76,.76))+y*(cos(12*t+vv)+.65*sin(t*32)+ran(-.8,.8)))*amp*(sin(t*pi)**.42) for t in [i/ns for i in range(ns+1)]]
def bolt(g,parent,a,b,start,end,width,c=icearc,amp=10,n=24,branches=0):
    pts=jag(a,b,amp,n)
    for j in range(branches+1):
        if j:
            at=random.randint(n//5,n*4//5)
            dest=pts[at]+(pts[-1]-pts[0])*ran(.13,.48)+V([ran(-3,3)*amp for i in range(3)])
            path=jag(pts[at],dest,.64*amp,9)
        else:path=pts
        vv=[(*p,((1-i/(len(path)-1))**.72 if j else .62+.45*sin(pi*i/(len(path)-1)))*ran(.75,1.27)) for i,p in enumerate(path)]
        o=arcmesh('Canal ionizado',g,parent,vv,width*(.51 if j else 1),L,c,5)
        gate(o,start,end)
def ring3(g,p,center,r,w,c,t,u,angle1=0,angle2=tau):
    return gate(circle('Anillo de inducción',p,center,r,w,angle1,angle2,c,0,g),t,u)
def fountain(g,p,A,t,amount,travel,r,cols=(icearc,white,hot)):
    for j in range(amount):
        a=ran(0,tau);b=ran(-1,1);v=V((cos(a),sin(a),b)).normalized()
        d=ran(.47,1.38)*r;dur=ran(.72,1.31)*travel
        ob=arcmesh('Astilla de luz',g,p,[(0,0,-d*.33,.01),(0,0,0,1),(0,0,d*.05,.01)],ran(.64,2.26),L,random.choice(cols),4)
        ob.rotation_euler=v.to_track_quat('Z','Y').to_euler()
        t0=t+random.randint(0,4)
        gate(ob,t0,int(t0+dur))
        for u,k in [(0,.08),(.23,1),(.55,.75),(1,.001)]:
            loc(ob,t0+u*dur,*(V(A)+v*d*(1-(1-u)**1.72)-V((0,0,u*u*r*.21))))
            scl(ob,t0+u*dur,k)
# Enlace bifurcado entre las plumas alquímicas, antes de la caída
for j in range(24):
    t=78+j*2
    a=j%9
    phi=(a+.5)*tau/18+pi+.195-.98*(1-smooth((t-69)/46))
    b=phi+tau/18
    if t<117:
        for k in (0,pi):
            bolt(storm,None,pol(188,phi+k,497),pol(188,b+k,484),t,t+3,2.2,white,10,12,1)
# Rayos de las cuchillas al tocar el sello
for s,i,o,r,h,par,bp,a,b,c,phi,idx in events:
    if idx%2:continue
    f=int(b)
    x,y=238*sin(phi),218*cos(phi)
    for j in range(3):
        v=(x*1.32,y*1.26,ran(9,34)) if j else (x*.9,y*.88,ran(232,365))
        bolt(storm,None,(x,y,4),v,f+j*2,f+2+j*2,2.94 if j==0 else 1.7,icearc,14,21,2)
    to=phi+tau/9
    for j in range(4):
        t=152+j*8+idx%6
        bolt(storm,None,(x,y,62+ran(-20,30)),(238*sin(to),218*cos(to),71),t,t+4,1.71,white if j%2 else azure,8,15,1)
# Escudo geométrico alrededor del guardián
def aegis():
    p=ctrl('Égida · despliegue',(0,0,166),g=storm)
    for f,k in [(218,.001),(225,.72),(233,1.04),(239,.97),(249,1.01),(259,.09),(260,.001)]:scl(p,f,k*.916)
    for f in range(219,263,3):eul(p,f,-6*sin(.12*f),12*cos(f*.15),7*(f-220))
    for s in [-1,1]:
        for j in range(3):
            q=ring3(storm,p,(0,0,0),186+j*8,1.6+1.6*(j==0),[icearc,azure,violet][j],219,260,j*.24+pi*(s==1),j*.24+pi*(s==1)+2.07)
            q.rotation_euler=(1.16,.14,0)
    for j in range(6):
        a=tau*j/6
        xc=186*cos(a);yc=186*sin(a)
        q=ctrl('Rombo del escudo',(xc,yc,0),p,storm)
        q.rotation_euler.z=a+pi*.5
        for s in [-1,1]:
            pts=[(0,0,s*69),(21,0,s*31),(34,0,0),(-34,0,0),(-21,0,s*31),(0,0,s*69)]
            for offset in [0,3]:
                ob=arcmesh('Lámina hexagonal',storm,q,pts[offset:offset+3],1.75,L,icearc)
                gate(ob,219,260)
            gate(arcmesh('Bisagra del escudo',storm,q,[(0,0,s*19,.01),(0,0,0,1)],6,L,white),219,260)
        for t in range(226+j,255,6):
            bolt(storm,p,(xc,yc,0),(186*cos(a+tau/6),186*sin(a+tau/6),0),t,t+2,1.38,azure,9,15,1)
aegis()

# Vórtice ascensional. Las corrientes giran alrededor del ave y se estrechan hacia la base.
def funnel(name,center,t0,top,release,tf,rad,height,n,twirl,color1,color2):
    p=ctrl(name,center,g=storm)
    for f in range(t0-1,tf+3):
        a=smooth((f-t0)/(top-t0));b=smooth((tf-f)/(tf-release))
        r=.0001+min(a**.66,b**1.25)*(1+.043*sin(.37*f))
        key(p,'scale',f,(r,r,.0001+min(a,b**.5)))
        eul(p,f,0,0,(f-t0)*twirl)
    def helix(t,ph,wobble=0):
        a=ph+t*tau*2.42+.14*sin(t*tau)
        r=rad*(.138+.895*t**.76+.044*sin(t*15+ph)+wobble)
        return V((r*cos(a)+rad*.086*sin(t*6.1),r*sin(a),t*height))
    for i in range(n):
        ph=i*tau/n
        for j in range(4):
            low=[.025,.302,.616,.829][j]+ran(-.018,.032)
            end=min(low+ran(.16,.27),1.065)
            wid=[6,10,8,12][j]*(1 if i%2==0 else .6)
            for k in range(2):
                path=[]
                for l in range(49):
                    u=l/48;t=low+(end-low)*u
                    v=helix(t,ph-.07*k,.026*k)
                    w=.001+sin(pi*u)**1.35
                    path.append((*v,w))
                o=arcmesh('Filo del ciclón',storm,p,path,wid*(.27 if k else .71),L,(color1 if i%2==0 else color2) if not k else white)
                gate(o,t0,tf)
        path=[]
        for l in range(109):
            t=l/108
            pt=helix(t,ph-.41,.076)+V([ran(-1,1)*rad*.043 for a in range(3)])
            path.append((*pt,ran(.32,1.21)))
        o=arcmesh('Centella helicoidal',storm,p,path,2.08,L,icearc if i%2 else violet)
        gate(o,t0,tf)
        for j in range(12):
            t=ran(.03,.99)
            pt=helix(t,ph+ran(-.45,.45),ran(.08,.18))
            shard=arcmesh('Dardo en órbita',storm,p,[(*pt,.1),(*pt.lerp(helix(t+.008,ph,.18),.21),1),(*helix(t+.012,ph,.16),.08)],ran(1.04,3.23),L,hot if j%3==0 else white)
            gate(shard,t0,tf)
    return p
funnel('Ojo de la tempestad',(0,0,2),264,293,319,344,333,680,2,12.3,azure,(.01,1.26,5.4))
for i in range(3):
    p=ctrl('Anillo de presión',(0,0,6+i*22),g=storm)
    for f,v in [(261,.0001),(279,.69),(311,1),(337,.11),(341,.0001)]:
        eul(p,f,0,0,(f-261)*(6+i))
        scl(p,f,v)
    for j in range(4):
        a=tau*j/4
        ring3(storm,p,(0,0,0),301-36*i,6.5-i,icearc,263,340,a,a+1.13)
for j in range(22):
    t=275+j*3
    s=(-1)**j
    a=(s*ran(180,310),ran(52,141),ran(361,624))
    b=(s*ran(80,210),ran(-65,72),2)
    bolt(storm,None,a,b,t,t+2,2.1,icearc,24,29,2)
for i in range(13):
    a=tau*i/13
    f=349+i%4
    bolt(storm,None,pol(68,a,8),pol(370,a+.5,10),f,f+7,2.69,white,14,23,2)
fountain(storm,None,(0,0,63),350,42,19,330)

# SEGUNDO ACTO    ·    Guardián del Paso
for f,tag in [(220,'Égida rúnica'),(286,'Remolino de plasma'),(426,'Órbitas gemelas'),(467,'Desafío de obsidiana'),(485,'Salva de tres esferas'),(546,'Sello de la lanza'),(580,'Relámpago sostenido'),(609,'Fractura del centinela'),(665,'Regreso al mirador')]:
    sc.timeline_markers.new(tag,frame=f)
def gun(f):
    return sum(gauss((f-t)/3.6) for t in (485,502,519))
def recoil(f):
    return sum(gauss((f-t)/4.3) for t in (489,506,523))
def recoil2(f):
    return sum(gauss((f-t)/3) for t in (496,513,530,610))
def move(f):
    return kf(f,(420,0),(443,0),(456,74),(469,125),(477,114),(490,153),(508,125),(523,146),(540,98),(561,164),(575,133),(586,146),(605,150),(620,198),(635,139),(653,0))
def form(t):
    return kf(t,(420,-2),(428,-7),(436,-14),(448,36),(459,-24),(471,29),(481,6),(490,-12),(497,16),(508,-7),(515,16),(525,-10),(534,11),(542,-18),(554,24),(563,31),(574,10),(582,-24),(592,-9),(601,6),(611,-2),(621,29),(635,-21),(647,22),(655,-18),(665,4),(676,-10),(689,3),(701,8),(720,-3))
def point(f):
    return (14*sin(f*.112)*smooth(move(f)/90),kf(f,(420,0),(448,0),(470,33),(479,6),(536,3),(560,36),(574,10),(581,-25),(597,-16),(613,-19),(620,27),(650,0))+14*recoil(f),move(f))
def shoot(f):
    x,y,z=point(f)
    return V((x,y-127,z+194+.8*sin(f*.3)))
def target(f):
    return V((5*sin(f*.16),-612-23*recoil2(f),kf(f,(456,-81),(482,303),(507,353),(531,291),(556,345),(593,312),(608,338))+8*sin(f*.18)))
def look2(f):
    a=kf(f,(420,3),(435,-11),(452,4),(468,55),(488,72),(512,97),(531,92),(555,33),(565,28),(586,78),(608,98),(622,107),(637,79),(661,29),(687,-16),(720,2))
    width=kf(f,(420,643),(433,708),(450,824),(470,1026),(483,1062),(495,1048),(508,952),(522,1021),(533,1062),(549,748),(562,757),(576,828),(585,1088),(601,1041),(610,999),(617,1121),(628,914),(644,663),(659,640),(677,464),(690,651),(702,698),(720,638))
    z=kf(f,(420,217),(436,212),(448,244),(466,303),(480,338),(497,331),(511,337),(534,292),(554,346),(566,356),(580,326),(604,311),(621,394),(633,326),(654,177),(672,220),(690,222),(720,213))
    pitch2=kf(f,(420,8),(438,4),(454,1),(481,11),(512,3),(533,7),(551,2),(567,4),(587,12),(607,4),(629,2),(652,12),(678,4),(720,7))
    y=kf(f,(420,0),(450,0),(470,-124),(482,-272),(495,-275),(507,-280),(523,-277),(530,-269),(547,-12),(561,-21),(573,-155),(586,-260),(605,-279),(618,-241),(637,-56),(658,0))
    r=kf(f,(420,0),(455,-3),(486,4),(512,-4),(534,0),(553,4),(571,0),(584,-5),(610,4),(627,-5),(661,0))
    shake=3.6*recoil(f)+4.2*recoil2(f)+7.3*gauss((f-613)/5)+2.7*gauss((f-656)/4)
    width+=kf(f,(420,0),(438,0),(450,47),(458,22),(476,0),(532,0),(555,81),(567,126),(577,38),(585,0))
    z+=kf(f,(420,0),(438,23),(450,36),(458,16),(476,0))
    y-=kf(f,(530,0),(549,21),(562,27),(576,0))
    look(a,width,z+shake*sin(f*1.94),pitch2,shake*.4*sin(f*2.8),y,r)
    key(cam,'location',f,cam.location.copy());key(cam,'rotation_euler',f,cam.rotation_euler.copy())
for f in range(422,N+1,2):
    crouch=kf(f,(420,5),(428,9),(438,39),(448,0),(650,0),(654,18),(657,41),(668,5),(678,15),(695,3),(706,1),(720,5))
    air=smooth(move(f)/70)
    loc(root,f,*point(f))
    eul(root,f,0,air*7*sin(f*.15),360+kf(f,(420,0),(441,0),(455,-9),(473,6),(481,0),(527,0),(548,-14),(560,8),(575,0),(616,0),(625,29),(645,355),(654,360)))
    loc(pel,f,0,crouch*.48,135-crouch)
    bow=kf(f,(420,-2),(433,8),(438,17),(450,-11),(467,2),(480,0),(528,-4),(542,17),(560,-12),(575,-7),(583,17),(595,9),(606,13),(615,-18),(627,5),(641,14),(649,0),(656,23),(668,-3),(677,7),(697,-5),(720,0))+gun(f)*13-recoil(f)*8
    upper=kf(f,(420,1),(434,9),(451,-9),(470,6),(487,13),(504,-11),(520,12),(538,-14),(561,1),(580,0),(609,2),(621,1),(631,-19),(650,6),(665,9),(684,-6),(706,1),(720,0))
    eul(torso,f,bow+.9*sin(.19*f),1.5*sin(f*.083),upper)
    gaze=kf(f,(420,3),(432,-8),(444,6),(454,-24),(465,2),(478,7),(530,0),(540,11),(556,-20),(567,-12),(578,-1),(602,3),(618,-13),(632,11),(650,-10),(656,9),(669,-12),(678,9),(698,-16),(712,1),(720,0))
    yaw=kf(f,(420,0),(429,-18),(441,20),(450,5),(475,0),(529,3),(547,-15),(568,0),(615,2),(642,15),(659,9),(667,-14),(677,8),(691,-8),(713,0))
    eul(neck,f,gaze+.9*sin(f*.3)-gun(f)*3,-yaw*.19+sin(.11*f),yaw+.8*sin(f*.2))
    eul(fan,f,min(36,crouch*.74+air*32)+4*sin(.15*f),sin(f*.127)*6,13*sin(f*.131)+air*16)

    # Piernas resueltas en el plano sagital para que las puntas no resbalen.
    for s,hip,knee,ank,toe in legs:
        l1=sqrt(44**2+8**2);l2=sqrt(64**2+10**2)
        dy=2-crouch*.48;dz=108-crouch
        a0=atan2(dy,dz)
        dif=math.acos((dy*dy+dz*dz-l1*l1-l2*l2)/(2*l1*l2))
        a1=a0-atan2(l2*sin(dif),l1+l2*cos(dif))
        aa=a1-atan2(-8,44)
        bb=a1+dif-atan2(10,64)
        aa=aa*(1-air)+air*radians(-28+s*21+9*cos(f*.22))
        bb=bb*(1-air)+air*radians(36+s*13+9*sin(f*.19))
        key(hip,'rotation_euler',f,(aa,0,0))
        key(knee,'rotation_euler',f,(bb-aa,0,0))
        key(ank,'rotation_euler',f,(-bb+air*radians(24),0,0))
        eul(toe,f,air*21,0,s*(3+8*air))
    tuck=kf(f,(420,0),(437,47),(448,3),(464,21),(478,8),(525,18),(541,43),(556,1),(565,13),(579,6),(603,14),(618,2),(631,48),(641,34),(649,3),(658,21),(674,49),(685,22),(692,1),(720,0))
    for s,arm,wrist in bones:
        a=form(f)+sin(f*.25+s*.23)*.83+s*5*sin(f*.15)*air
        b=form(f-2.7)
        eul(arm,f,tuck*.14,-s*a,s*(tuck*.73+3*sin(.15*f)-24*gun(f)+15*recoil(f)))
        eul(wrist,f,-tuck*.23,-s*(b*.42+(b-a)*.38-tuck*.12),s*(tuck*.65+1.7*cos(.19*f)-11*gun(f)))
    eul(ring,f,-7+6*cos(f*.09),3.1*cos(f*.075)-upper*.15,6*sin(f*.073))
    loc(ring,f,0,32,131+3*cos(f*.14))
    for o,i,a in rocks:
        loc(o,f,a[0]+2.2*sin(f*.18+i),a[1]+3*cos(f*.17+i),a[2]+2.4*cos(f*.22+i))
        eul(o,f,15*sin(f*.09+i),(-1 if a[0]>0 else 1)*(34 if i in (3,4) else 10)+9*sin(f*.123+i),1.55*f+i*37)
    look2(f)
    for socket,value in [(pulse,1+7*force(f)+1.2*gun(f)+.24*sin(f*.21)),(charge,.93+.14*cos(f*.18)+1.32*force(f)+.66*gun(f))]:
        socket.default_value=value;socket.keyframe_insert(data_path='default_value',frame=f)
# Torbellinos opuestos
for s in (-1,1):
    funnel('Remolino de flanco',(s*226,-70,0),421,444,454,470,113,473,1,15*s,icearc,violet)
    shock(436,456,226*s,-70,1.6,150,5,azure)
for j in (448,653,658):
    shock(j,j+19,0,0,2,351,6,icearc)
    fountain(storm,None,(0,0,23),j,19,18,190)
for f in [448,481,502,519,556,578,595,608,645,672,694,713]:
    flare(f-3,f+6,star('Corazón',fx,torso,(0,-47,56),41,23,white))
    flare(f,f+7,star('Corona',fx,neck,(0,-39,22),15,10,hot))

# Centinela  /  cristal invertido con contrapesos y un iris incandescente
red=['1d0d28','401333','821546','d02354','ff5a46','ffb44e','fff5b0']
ember=(5.3,.092,.03)
p=ctrl('Centinela · suspensión',g=enemy)
eye=ctrl('Giro del núcleo',p=p,g=enemy)
for f in range(455,616):
    loc(p,f,*target(f))
    eul(p,f,-9+6*sin(f*.2),0,19+6*sin(f*.11))
    eul(eye,f,0,0,(f-450)*3.5)
    scl(p,f,.00001+smooth((f-456)/20)*smooth((614-f)/6)*(1+.131*recoil2(f)+.05*sin(f*.21)))
loft('Piedra carmesí',enemy,eye,[(0,0,z,r,r) for z,r in [(-101,.3),(-32,48),(7,59),(30,54),(104,.2)]],red,8,.236,.11,G)
for j in range(8):
    a=tau*j/8+.236
    if j%2:
        ob=arcmesh('Fisura',enemy,eye,[(r*cos(a),r*sin(a),z,w) for z,r,w in [(-101,.2,.08),(-32,50,1),(7,61,.72),(30,55,.55),(105,.4,.13)]],3.8,L,(5.5,.49,.06))
    ob=ctrl('Fragmento lunar',p=eye,g=enemy)
    ob.rotation_euler.z=a
    for s in [-1,1]:
        winglet('Espolón',enemy,ob,(0,-65,1),(0,-42,s*103),14,9,red if j%2 else dark,(0,-19,0),.046)
        winglet('Muesca',enemy,ob,(0,-81,0),(0,-69,s*67),4,4,gold,(0,-6,0))
    jewel('Contrapeso',enemy,ob,(0,-76,0),17,28,12,G,gold)
for j in range(2):
    for k in range(4):
        o=circle('Anillo roto',p,(0,0,0),107+j*12,4+j,tau*k/4+.18,tau*(k+1)/4,ember if j else hot,0,enemy)
        for f in range(453,617,4):eul(o,f,82+12*cos(.1*f),-12+j*19,65+(f-477)*(j*2-1)*.41)
for ob in list(enemy.objects):
    if ob.type=='MESH':gate(ob,456,614)
def blastcenter(parent,g,r,c):
    for j in range(2):
        m.pin(0,0,0,r*(1-2*j),r,c,white,9)
    return m.flush('Núcleo astral',g,Glow,parent)
def ball(g,t,u,r,a,b,tag):
    q=ctrl(tag,g=g)
    blastcenter(q,g,r,white)
    for j in range(3):
        for k in range(2):
            o=ring3(g,q,(0,0,0),r*(1.4+j*.28),3.76-j*.48,icearc if j!=1 else violet,t,u,k*pi+.3,(k+1)*pi)
            o.rotation_euler=(j*1.24,j*.69,k*.13)
    for f in range(t,u+1):
        eul(q,f,(f-t)*13,12*(f-t),16*(f-t))
        loc(q,f,*a(f))
        scl(q,f,max(.00001,b(f)))
    scl(q,t-1,.00001);scl(q,u+1,.00001)
    return q
for j in range(3):
    t=485+17*j;hit=t+11
    last=target(hit)
    start=shoot(t)+V((0,-5,0))
    def pos(f):
        e=shoot(f)
        if f<t:
            h=smooth((t-f)/21)
            return e+V(([-119,121,5][j]*h,38*h,[42,50,164][j]*h))
        k=sat((f-t)/11)
        return start.lerp(last,k)+V((0,0,[85,-74,21][j]*sin(k*pi)))
    ball(strike,t-28,hit+1,19.2,pos,lambda f:smooth((f-t+28)/15)*(1+.16*cos(.73*f)), 'Proyectil '+str(j+1))
    for f in range(t-12,t+1,2):
        bolt(strike,None,shoot(f)+V((0,81,0)),pos(f),f,f+1,2.63,icearc,6,12)
    for f in range(t+1,hit+1):
        bolt(strike,None,pos(max(t,f-5)),pos(f),f,f,3.5,icearc,9,20,2)
        for s in [-1,1]:
            path=[]
            for i in range(23):
                v=i/22; ang=v*tau*1.2+s*1.5+f*.6
                d=pos(max(t,f-4+v*4))+V((cos(ang),0,sin(ang)))*sin(v*pi)*21
                path.append((*d,.01+v))
            gate(arcmesh('Doble estela',strike,None,path,3.33,L,white if s<0 else azure),f,f)
    fountain(strike,None,last,hit,19,12,158,(white,hot,ember))
    ob=star('Impacto rojo',strike,None,last+V((64,0,0)),107,133,(11,3,.2));ob.rotation_euler.z=1.51;flare(hit-2,hit+5,ob)
    for k in range(2):
        o=ring3(strike,None,last,140-k*17,5.12,hot if k else white,hit-1,hit+9)
        o.rotation_euler=(.04,.12,0) if k else (pi/2,0,0)
        for f in range(hit-1,hit+10):scl(o,f,.002+smooth((f-hit+1)/10))

# Puerta del trueno: roseta tallada con dos anillos en contrarrotación
def delta(f):return smooth((f-535)/24)*smooth((619-f)/13)
def mouth(f):return shoot(f)+V((0,-27,3))
def dance(f):return .95+.073*sin(f*.43)+.19*gauss((f-577)/3)
for side in [-1,1]:
    g=ctrl('Glifo de ruptura',g=strike)
    for f in range(535,620,2):
        loc(g,f,*mouth(f))
        eul(g,f,0,side*(f-535)*(2.9 if side==1 else 4.77),0)
        scl(g,f,.00001+delta(f)*dance(f))
    r=117 if side>0 else 75
    for i in range(3):
        o=ring3(strike,g,(0,0,0),r-i*5,[2.4,.92,1.27][i],(icearc,white,violet)[i],535,619)
        o.rotation_euler.x=pi/2
    for j in range(8):
        t=j*tau/8
        pts=[(sin(t+h)*k,0,cos(t+h)*k,w) for h,k,w in [(-.34,r*.85,.08),(-.115,r*.97,.65),(0,1.24*r,1.3),(.115,r*.97,.65),(.34,r*.85,.08)]]
        gate(arcmesh('Flor del rayo',strike,g,pts,3.1,L,white if side==1 else icearc),535,619)
        ob=star('Estrella del sello',strike,g,(sin(t)*r,0,cos(t)*r),7,21,icearc);ob.rotation_euler.y=t
        gate(ob,535,619)
ball(strike,538,618,26,mouth,lambda f:delta(f)*dance(f),'Sol de tormenta')
for f in range(547,608,2):
    for s in (-1,1):
        x,y,z=point(f)
        v=(s*ran(87,186),y-3,z+ran(138,274))
        bolt(strike,None,v,mouth(f),f,f+1,2.1,icearc,16,17,1)
for j in range(9):
    t=547+j*3
    a=tau*j/9
    b=mouth(t)
    bolt(strike,None,b+V((sin(a),-.61,cos(a)))*189,b,t,t+2,1.9,white,17,20,1)
# Lanza: se propaga desde el sello hasta el cristal en cinco fotogramas
laser=ctrl('Lanza de tormenta',g=strike)
for f in range(577,616):
    a=mouth(f);b=target(f)
    d=b-a
    e=smooth((f-577)/5)*smooth((615-f)/5)
    loc(laser,f,*a)
    key(laser,'rotation_euler',f,d.to_track_quat('Z','Y').to_euler())
    width=(1+.12*sin(.81*f)+.44*gauss((f-605)/6))*(e+.00001)
    key(laser,'scale',f,(width,width,d.length*(.00001+smooth((f-577)/5))/460))
core=arcmesh('Corazón de la lanza',strike,laser,[(0,0,0,1.9),(0,0,64,.92),(0,0,397,.69),(0,0,460,1.65)],13,L,(3.65,6.21,14),12);gate(core,578,614)
twist=ctrl('Espiral de confinamiento',p=laser,g=strike)
for f in range(577,615,2):eul(twist,f,0,0,(f-577)*28)
for j in range(3):
    pts=[]
    for i in range(68):
        a=i/67;phi=a*13.8+tau*j/3
        r=16+28*sin(pi*a)**.44
        pts.append((r*sin(phi),r*cos(phi),460*a,.2+sin(pi*a)**.56))
    o=arcmesh('Vaina espiral',strike,twist,pts,3.3,L,[white,azure,icearc][j]);gate(o,578,614)
for t in range(578,613,2):
    for j in range(2):
        a=j*pi+t*.37
        bolt(strike,laser,(43*sin(a),43*cos(a),0),(0,0,460),t,t+1,2.35,icearc if j==1 else violet,29,31,2)
    if t%4==2:
        o=ring3(strike,laser,(0,0,0),51,5,white,t,min(t+7,613))
        loc(o,t,0,0,0);loc(o,t+7,0,0,459)
        scl(o,t,.63);scl(o,t+7,1.5)
for t in [584,591,598,605,610]:
    fountain(strike,None,target(t),t,10,10,147,(icearc,hot,white))
    a=star('Detonación',strike,None,target(t)+V((82,0,0)),123,194,white)
    a.rotation_euler=(0,ran(-.63,.6),1.7)
    flare(t-2,t+6,a)
for j in range(4):
    t=608+j*2
    o=ring3(strike,None,target(610),269,10-j*2,white if j%2==0 else hot,t,t+12)
    o.rotation_euler=(1.36,.8*j,.31*j)
    for f in range(t,t+13):scl(o,f,.03+1-(1-(f-t)/12)**2.6)
fountain(strike,None,target(610),609,66,20,404,(hot,ember,white,icearc))
for j in range(43):
    a=ran(0,tau);b=ran(-1,1);r=ran(145,450)
    v=V((cos(a),sin(a),b)).normalized()*r
    pos=target(609)+v*.099
    o=orb('Esquirla de obsidiana',strike,None,pos,(ran(4,13),ran(5,11),ran(10,26)),red if j%3 else gold,5,.07)
    t=608+random.randint(0,4);dt=random.randint(17,36);gate(o,t,t+dt)
    for i in range(6):
        u=i/5;f=t+u*dt
        loc(o,f,*(pos+v*(u*1.48-.48*u*u)-V((0,0,284*u*u))))
        eul(o,f,j*48+u*420,671*u,120*j+u*173)
        scl(o,f,max(.002,1-u*u))
for s in [-1,1]:
    for j in range(6):
        t=626+j*2; o=circle('Estela de retorno',None,(0,0,309),197+16*j,5.3,tau*(s+1)/4,tau*(s+1)/4+2.61,icearc if j%2==1 else violet,0,strike)
        gate(o,t,t+11)
        eul(o,t,9,-11,t*38);eul(o,t+11,9,-11,t*38+236)
        loc(o,t,0,0,466-j*28);loc(o,t+11,0,0,236-j*17)
        scl(o,t,.16);scl(o,t+4,1);scl(o,t+11,.08)


# La sombra de tormenta recorre el valle, dejando al ave a contraluz.
def tormenta():
    for mat in [P,Dusk,roca,pastel,Glow,bpy.data.materials['Azul ultramar  /  cielo de verano'],bpy.data.materials['Laguna  /  reflejo del valle y corriente']]:
        tree=mat.node_tree
        for node in list(tree.nodes):
            if node.type not in ('EMISSION','BSDF_ANISOTROPIC','BSDF_GLOSSY'):continue
            socket=node.inputs[0]
            op=nd(tree,'ShaderNodeMixRGB',{0:0.,2:(.155,.244,.529,1)},node.location.x-205,node.location.y+190,blend_type='MULTIPLY')
            if socket.is_linked:bind(tree,op,1,socket.links[0].from_socket)
            else:op.inputs[1].default_value=socket.default_value
            bind(tree,node,0,op.outputs[0])
            for f in range(1,724,3):
                p=kf(f,(1,0),(23,0),(57,.33),(95,.68),(115,.89),(158,.73),(184,.51),(207,.1),(220,.29),(246,.53),(263,.4),(286,.69),(334,.91),(358,.82),(381,.19),(402,0),(424,.18),(454,.57),(476,.32),(521,.51),(544,.46),(574,.94),(597,.74),(608,.91),(623,.46),(663,.14),(684,0))
                op.inputs[0].default_value=sat(p-.27*force(f))
                op.inputs[0].keyframe_insert('default_value',frame=f)
tormenta()
# Acercamiento sobre la laguna antes del ataque. La cabeza sigue el viento.
sc.frame_set(1)
p0=cam.location.copy();r0=cam.rotation_euler.copy()
joints=[neck,fan,torso,ring]+[q for s,arm,wrist in bones for q in (arm,wrist)]
rest={j:j.rotation_euler.copy() for j in joints}
def prep(q,f,a,b,c):
    base=rest[q];key(q,'rotation_euler',f,tuple(x+radians(y) for x,y in zip(base,(a,b,c))))
for f in range(-119,1,2):
    t=(f+119)/120
    u=.27*t+.73*smooth(t)
    p=V((-1191,-2120,765)).lerp(p0,u)+V((133,-31,11))*sin(t*pi)
    r=V((radians(82.6),radians(-2.2),radians(-10.5))).lerp(V(r0),smooth(t))
    r.x-=radians(4.03*sin(t*pi));r.z+=radians(.86*sin(2*t*pi))
    key(cam,'location',f,p);key(cam,'rotation_euler',f,r)
    e=1-smooth((f+27)/27)
    prep(neck,f,e*(6+11*cos(t*8.4)),2*sin(t*8.7)*e,e*(-11+27*cos(t*6.23)))
    prep(fan,f,e*6*sin(t*17),e*2.4,-7*e*cos(t*9))
    prep(torso,f,e*(2.9*sin(t*12)-2),0,3*e*cos(t*9.4))
    prep(ring,f,6*e*sin(t*7),0,e*21*cos(t*6))
    for s,arm,wrist in bones:
        prep(arm,f,e*1.2,-s*e*(6+6*sin(t*8.2)),s*e*(3.3*cos(t*12.8)-3))
        prep(wrist,f,e*2,s*5*e*sin(9*t),s*7*e*cos(7*t))
# Trasladar toda la coreografía, también las claves de forma y de materiales.
def desplaza():
    for act in bpy.data.actions:
        for curve in act.fcurves:
            pts=curve.keyframe_points
            temp=np.empty(len(pts)*2,dtype='f')
            for field in ['co','handle_left','handle_right']:
                pts.foreach_get(field,temp);temp[::2]+=120;pts.foreach_set(field,temp)
            curve.update()
    for mark in sc.timeline_markers:mark.frame+=120
    sc.timeline_markers.new('Sobre el valle',frame=1)
    sc.frame_start=1;sc.frame_end=N+120
    sc.frame_set(171)
desplaza()

# Caída de luz suave en las esquinas del objetivo, antes del resplandor.
def objetivo():
    tr=sc.node_tree
    ny,nx=180,320
    Y,X=np.mgrid[-1:1:ny*1j,-1:1:nx*1j]
    t=clip((X*X+Y*Y)*.54)**1.25
    pix=np.ones((ny,nx,4),'f')
    pix[:,:,:3]-=t[:,:,None]*np.array([.196,.161,.109])
    ima=bpy.data.images.new('Cristal óptico  /  caída radial',width=nx,height=ny,alpha=False,float_buffer=False)
    ima.pixels.foreach_set(pix.ravel());ima.update();ima.pack()
    nodo=nd(tr,'CompositorNodeImage',{},-991,-273,image=ima)
    scale=nd(tr,'CompositorNodeScale',{0:nodo.outputs[0]},-768,-204,space='RENDER_SIZE',frame_method='STRETCH')
    rl.location=(-896,288)
    grade=nd(tr,'CompositorNodeMixRGB',{0:.84,1:rl.outputs[0],2:scale.outputs[0]},-334,195,blend_type='MULTIPLY')
    bind(tr,gl,0,grade.outputs[0])
objetivo()

# ENTREGA    ·    edición independiente, con mezcla empaquetada opcional.
# Si el .blend está junto al código se conserva la mezcla original al regenerar.
from tempfile import TemporaryDirectory
src=Path(__file__).resolve()
sc.name='Ala Azul  |  Valle de la Aurora'
with TemporaryDirectory(prefix='AlaAzul_Mezcla_') as tmp:
    wav=Path(os.environ.get('MIX',str(src.with_suffix('.wav')))).resolve()
    original=src.with_suffix('.blend')
    if not wav.is_file() and original.is_file():
        with bpy.data.libraries.load(str(original),link=False) as (data_from,data_to):
            data_to.sounds=data_from.sounds[:1]
        if data_to.sounds and data_to.sounds[0]:
            old=data_to.sounds[0]
            if old.packed_file is not None:
                wav=Path(tmp)/'Aurora.wav'
                wav.write_bytes(old.packed_file.data)
            bpy.data.sounds.remove(old)
    if wav.is_file():
        seq=sc.sequence_editor_create()
        audio=seq.sequences.new_sound('Aurora · mezcla estéreo',str(wav),1,1)
        audio.sound.name='Aurora · música y efectos'
        bpy.ops.file.pack_all()
        assert audio.sound.packed_file is not None
        audio.sound.filepath='//Aurora.wav'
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
sc.render.filepath='//Salida/Aurora'
sc.frame_set(171)
sc.sync_mode='AUDIO_SYNC'
sc.render.use_overwrite=True
sc.render.use_persistent_data=True
sc.render.image_settings.color_mode='RGB'
sc['Autoría']='Reconstrucción tridimensional a partir de la referencia de video aportada. Modelado y animación mediante código en Blender.'
sc['Secuencia']='1–120  Valle   |   121–336  Plumas y relámpagos   |   337–540  Escudo y ciclón   |   541–840  Duelo'
sc['Notas']='Abre el texto 00 · Guía de edición para localizar los controles y el código.'
for label in sc.timeline_markers:
    if label.frame==509:label.name='Pausa en el mirador'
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
guide.write("""ALA AZUL   /   AURORA
Valle de la Aurora     •     Blender 4.3.2
28 s     •     30 fps     •     1280 × 720     •     Cycles

REPRODUCCIÓN
El archivo abre en el fotograma 171, con las alas extendidas. Mayús + Flecha
izquierda vuelve al inicio. La barra espaciadora reproduce la animación.
F12 muestra un fotograma con los brillos y la luz definitivos. La vista sólida
usa el color de las mallas para facilitar la edición. Ctrl + F12 renderiza
el video y la mezcla a la carpeta Salida junto al proyecto.
La reproducción en tiempo real dependerá del equipo. Para ver el movimiento
a velocidad completa, usa el MP4 incluido en la entrega.

MAPA DE LA ESCENA
01   Ave. Activa las superposiciones con Mayús + Alt + Z para ver los ejes
     de control. El cuerpo, la cabeza, las alas, las garras y la cola se
     animan por piezas rígidas articuladas. Selecciona un control y ajusta
     sus claves en el editor de curvas. Tab permite editar las mallas.
02   Tormenta. Las 18 plumas de rayo tienen trayectorias individuales en
     el espacio local de las alas. La aureola usa claves de forma.
03   Cámara, cielo y escenario base.
04   Valle de la Aurora. Praderas, bosques, cascadas y molinos.
05   Habilidades. Los controles Égida y Ojo de la tempestad gobiernan
     el escudo y el gran ciclón. Aquí están también el centinela, los
     proyectiles, el haz y los fragmentos. La visibilidad de los efectos
     cambia en sus fotogramas de entrada y salida.

MARCADORES
  1–120     Entrada sobre el valle
121–236     Despliegue y corona de plumas
237–336     Descargas encadenadas y recuperación del plumaje
337–382     Escudo giratorio
383–465     Remolino ascendente
466–540     Golpe contra el sello del mirador
541–604     Vórtices gemelos y llegada del centinela
605–665     Tres disparos curvos
666–728     Carga y lanza de relámpagos
729–840     Fractura, giro, aterrizaje y reposo

CÓDIGO Y SONIDO
El modelo y los efectos se construyen en 3D mediante Python. El video de
referencia sirvió como guía visual. El archivo entregado incluye una mezcla
estéreo de música y efectos hechos con Sound, editable como pista de audio
en el secuenciador. Puedes silenciarla, desplazarla o cambiar su volumen.
No es necesario ejecutar ningún script para abrir el proyecto o editarlo.

Para reconstruir la escena en un proceso nuevo, ejecuta desde una carpeta
de trabajo vacía el comando que aparece debajo. Guarda Aurora.py junto
al .blend entregado para que también se recupere su pista de audio. El
script por sí solo crea todos los elementos visuales. Si prefieres otra
mezcla, coloca Aurora.wav junto al código antes de ejecutarlo.

    blender -b --factory-startup -P Aurora.py
""")
guide.use_fake_user=True
script=bpy.data.texts.new('Aurora.py')
script.write(src.read_text(encoding='utf8'))
script.use_fake_user=True
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='TEXT_EDITOR':
            area.spaces.active.text=guide
guide.cursor_set(0,character=0)
script.cursor_set(0,character=0)
sc.frame_set(171)
bpy.context.preferences.filepaths.save_version=0
print('ESCENA',len(sc.objects),'OBJETOS',len(bpy.data.actions),'ACCIONES',flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(D/'Aurora.blend'),compress=True)

