extends SceneTree
var c=preload("res://Partida.gd").new()
var a
func paso(q="",n=1):
 for j in n:
  c.paso([Vector2.ZERO,Vector2.RIGHT,q if j==0 else "",false,false])
  assert(a.slots.size()==2)
  if a.sel<0:assert(a.arma==-1 and a.carga==0 and a.balas==0)
  else:assert(a.slots[a.sel]==[a.arma,a.carga,a.balas])
func _initialize():
 c.empezar(0,0,true);a=c.jugadores[0]
 paso("disparo",21)
 assert(a.carga==11)
 paso("recargar",16);assert(a.acto=="recargar")
 paso("slot1",11)
 assert(a.sel==1 and a.arma==7 and a.slots[0]==[0,11,120])
 assert(c.eventos.any(func(e):return e[2]=="interrumpir"))
 paso("disparo",16);assert(a.carga==9)
 paso("libre0",12)
 var copia=a.slots.duplicate(true)
 assert(a.sel<0 and copia==[[0,11,120],[7,9,120]])
 paso("recargar");assert(a.acto=="")
 assert(not c.recibir(a,[14,16,8]) and copia==a.slots)
 var rival=c.jugadores[1];rival.vivo=true;rival.p=a.p+Vector2.RIGHT*1.6
 rival.esc=0.;rival.imm=0.;c.activos=2
 for clip in [28,29]:
  var vida=rival.hp
  c.iniciar(a,"disparo",Vector2.RIGHT);assert(a.ataque==clip)
  while a.acto!="":c.resolver(a,1./24.)
  assert(rival.hp<vida and copia==a.slots)
 rival.vivo=false;c.activos=1
 paso("slot1",12)
 assert(c.recibir(a,[14,16,8]) and a.arma==14)
 assert(c.cambios.size()==1 and c.cambios[0][7]==[7,9,120] and a.slots[0]==copia[0])
 assert(c.cerca(a)==c.cambios[0])
 paso("abrir",18)
 assert(a.slots==copia and c.saqueados.has("X0") and c.cambios[1][7]==[14,16,8])
 print("OK · Interrupción, dos puñetazos con daño, sustitución y recuperación con munición intacta")
 for w in 15:
  assert(c.elegir_practica(a,w))
  var carga=c.MAG[w];var n=3 if w==12 else 1
  paso("disparo",31);assert(a.carga==carga-n)
  paso("recargar",c.CAT.REC[w]+3)
  assert(a.carga==carga and a.balas==120-n)
  paso("disparo",31);paso("recargar",floori(.44*c.CAT.REC[w]));paso("libre0",14)
  assert(a.slots[a.reciente]==[w,carga-n,120-n])
  print(c.NOM[w]," · tiro, consumo de ",n,", recarga y cancelación sin duplicar munición")
 c.empezar(0,0,true);a=c.jugadores[0];a.slots=[[-1,0,0],[-1,0,0]];a.sel=-1;a.arma=-1;a.carga=0;a.balas=0
 assert(not c.cambiar(a,0) and not c.cambiar(a,1))
 var wlist={}
 for o in c.suministros.todas:
  if o[4]!=0:continue
  wlist[o[3]]=wlist.get(o[3],0)+1
 assert(wlist.size()==15)
 print("OK · Distribución de modelos en el suelo ",wlist)
 assert(c.recibir(a,[1,3,1]));assert(c.recibir(a,[2,5,8]))
 assert(c.recibir(a,[1,3,12]));assert(a.sel==1 and a.slots==[[1,3,16],[2,5,8]])
 print("OK · Ranuras vacías, entrega de la segunda arma y aprovechamiento de duplicados")
 c.empezar(0,0,true);a=c.jugadores[0];assert(c.elegir_practica(a,12))
 paso("disparo",4);paso("slot1")
 assert(a.arma==12 and a.pendiente==1)
 paso("",21)
 assert(a.sel==1 and a.arma==7 and a.slots[0][1]==c.MAG[12]-3)
 paso("libre0",2);paso("slot0",21)
 assert(a.arma==12 and a.sel==0 and a.pendiente==-2)
 print("OK · Entrada durante la ráfaga triple y doble cambio rápido")
 quit()
