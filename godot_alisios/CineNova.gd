extends "res://Recorrido.gd"
func secuencia():
 var arr=JSON.parse_string(FileAccess.get_file_as_string(raiz+"/pistas.json"))
 var ahora=-1
 for r in arr:
  var id=int(r[0]);var t=float(r[1])
  if ahora!=id:
   lugar(id,[5,0,3,2,1,4,6][id]);actor.arma=-1;actor.sel=-1
   var sitios=[Vector2(323,1043),Vector2(323,1043),Vector2(-713,-776),Vector2(-1003,259),Vector2(1247,29),Vector2(-1003,259),Vector2(497,408)]
   actor.p=sitios[id]-Vector2(6. if id>=3 else 0.,0.)
   c.fortificar(sitios[id])
   plano(90+id,"magia",c.PODER[id]);ahora=id
  var tiempo=r[11]
  while c.tick<floori(tiempo):c.paso([Vector2.ZERO,frente,"canalizar" if c.tick<240 else "",false,false])
  var sub=tiempo-floor(tiempo)
  fx.subpaso=sub
  fx.vista=Vector3(r[4],r[5],r[6]).normalized()
  fx.crear_br(c,j)
  var ini=f.get_position()
  f.store_buffer(fx.v.to_byte_array());f.store_buffer(fx.c.to_byte_array())
  var hero=[]
  for h in c.jugadores:
   var fase=clampf(h.f+sub/40.,0.,1.) if h.clip==10 and h.canal==0 else h.f
   hero.append([h.p.x,c.altura(h),h.p.y,atan2(h.dir.x,h.dir.y),h.clip,fase,h.hp if h.vivo else 0.,h.esc,h.rx,h.objetivo,h.enCasa,h.arma,h.flight,h.muerte,h.mochila,h.air,h.vel,h.lateral,h.pasos,h.postura])
  var d0=c.tablero();d0.skin=0
  texto.store_line("[]")
  cortes.append([tomas.size(),j,camara,titulo,esc,0.])
  tomas.append([hero,c.radio,ini,fx.v.size(),d0])
