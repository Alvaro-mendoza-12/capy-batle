extends SceneTree
const BR=preload("res://Partida.gd")
func _initialize():
 var d=BR.new();d.empezar()
 var paso=false;var a=[];var p=[];var trofeo=[];var eros=[]
 for k in 26500:
  d.paso()
  for b in d.jugadores:
   if d.reloj>25 and b.flight and b.paso>4 and b.p.distance_to(b.dest)>5 and b.p.distance_to(b.ini)>5 and d.altura(b)-d.suelo(b.p)<1.:eros.append(k)
  if d.fin>0:break
 var ataques=[]
 for e in d.eventos:
  if e[2]=="especial" and e[1] not in p:p.append(e[1]);a.append(e[0]/24.)
  if e[2] in ["baja","zona"]:trofeo.append(e[0]/24.)
  if e[2]=="arma" and e[1]==0:ataques.append(e[0])
 print("Poderes ",p," en ",a," bajas ",trofeo," fallos ",eros.size()," Tajo ",ataques)
 quit()
