extends SceneTree
class Medicion:
 extends Node
 var l
 var ini=0
 var congelado=0
 var pausa=0
 var congelar=0.
 var fin_puerto=0
 func _process(_dt):
  var t=Time.get_ticks_usec()
  if ini==0:
   ini=t
   l.marca_reloj=t
   l.isla_espera.restante=15.
   return
  if l.estado==l.ESPERA:
   if congelado==0 and l.isla_espera.restante<13.:
    l.comando("pausa")
    congelado=t
    congelar=l.isla_espera.restante
   elif l.pausa:
    assert(l.isla_espera.restante==congelar)
    if t-congelado>=1550000:
     l.comando("pausa")
     pausa=t-congelado
   return
  if not fin_puerto:
   fin_puerto=t
   print("Tiempo de pausa excluido ",pausa*.000001)
  if l.viaje.fase!=l.viaje.GLOBO:
   var puerto=(fin_puerto-ini-pausa)*.000001
   var globo=(t-fin_puerto)*.000001
   print("Puerto ",puerto," s. Globo ",globo," s. Total activo ",puerto+globo," s. P95 ",l.s.ui.p95_ms," ms")
   if absf(puerto-15.)>.22 or absf(globo-15.)>.22:
    get_tree().quit(1);return
   print("OK · reloj monotónico, pausa y muestra en el bucle normal a 5 FPS")
   get_tree().quit()
func _initialize():call_deferred("iniciar")
func iniciar():
 root.size=Vector2i(1536,686)
 var l=preload("res://Puerto.tscn").instantiate()
 root.add_child(l)
 l.s.ui.medidor=true
 Engine.max_fps=5
 var m=Medicion.new()
 m.l=l;m.process_priority=100
 root.add_child(m)
