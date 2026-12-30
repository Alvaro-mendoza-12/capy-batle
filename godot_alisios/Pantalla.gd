extends RefCounted
# El mundo ocupa todo el viewport. La retícula y los menús se centran en
# coordenadas de diseño, sin deformar ni los círculos ni la zona táctil.
const BASE=Vector2(1280,720)
static func instalar(panel:Control):
 var al_cambiar=func():ajustar(panel)
 panel.get_viewport().size_changed.connect(al_cambiar)
 panel.tree_exiting.connect(func():panel.get_viewport().size_changed.disconnect(al_cambiar),CONNECT_ONE_SHOT)
 ajustar(panel)
static func ajustar(panel:Control):
 var tam=panel.get_viewport_rect().size
 if tam.x<1 or tam.y<1:return
 var seguro=Vector2.ZERO
 if OS.has_feature("android"):
  var area=DisplayServer.get_display_safe_area()
  var pantalla=DisplayServer.screen_get_size()
  if area.has_area() and pantalla.x>0 and pantalla.y>0:
   seguro=Vector2(area.position.max(pantalla-area.end))*tam/Vector2(pantalla)
   seguro=seguro.clamp(Vector2.ZERO,tam*.15)
 var disponible=tam-2.*seguro
 var factor=minf(disponible.x/BASE.x,disponible.y/BASE.y)
 panel.scale=Vector2.ONE*factor
 panel.position=(tam-BASE*factor)*.5
 panel.set_meta("margen",maxf(0.,(disponible.x/factor-BASE.x)*.5))
static func margen(panel:Control):
 return panel.get_meta("margen",0.)
