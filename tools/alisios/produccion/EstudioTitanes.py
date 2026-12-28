# Se ejecuta dentro de Blender después de cargar todos los módulos de personajes.
exec(Path("CamaraEstudio.py").read_text())
titulos=['Marea celeste','Sol de obsidiana','Catedral de hielo','Corona del ocaso','Loto del alba','Fénix carmesí','Rey del abismo']
colores=['22d6ff','ff5e08','84dbff','ff3968','a7ff4d','ff557c','179fff']
secundarios=['7bf5ff','ffc33f','7c95ff','ff8430','ffa69b','ffad36','00fff0']
golpes=[.548,.428,.579,.463,.564,.59,.51]
escenas=[]
with open('assets/poderes.bin','rb') as stream:
 for IDX in range(7):
  if IDX:
   s=B.scenes.new(names[IDX])
   bpy.context.window.scene=s;bpy.context.view_layer.update()
   config()
  rig=build(IDX)
  act=clip(rig,IDX,10)
  exec(Path("PlanoBlender.py").read_text(),dict(globals()))
  s.render.filepath="//"+names[IDX]+"_"
  s.frame_set(12);bpy.context.view_layer.update()
  escenas.append(s)
 assert not stream.read(1)
bpy.context.window.scene=escenas[3]
txt=B.texts.new('Guía de edición')
txt.write("""ALISIOS   /   CÉNIT
La carga está condensada en los primeros 18 fotogramas del estudio. En el juego, mantén la estrella o Q hasta 10 s.
Elige el personaje en la lista de escenas de la parte superior derecha.
Cada escena dura 78 fotogramas a 24 fps. La acción del personaje controla las articulaciones, las guías del pelaje y la caída. Los efectos ocupan 72 mallas sucesivas. En cada fotograma solo se muestra la que corresponde.
Para editar un efecto, selecciona su malla en la colección 02. El atributo Iris controla el color y la transparencia de las caras. Ajusta la emisión en el material Luz elemental para cambiar el brillo. Los destellos están orientados hacia la cámara de su escena.
F12 muestra el resultado en el estudio con luz, color y resplandor. La isla, el combate y el montaje en exteriores se encuentran en el proyecto Godot y sus scripts.
""")
for ar in bpy.context.screen.areas:
 if ar.type=='VIEW_3D':
  ar.spaces.active.region_3d.view_perspective='CAMERA'
  ar.spaces.active.overlay.show_overlays=False
  ar.spaces.active.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('salida/Cenit.blend').absolute()),compress=True)
print('OK · siete escenas completas',flush=True)
