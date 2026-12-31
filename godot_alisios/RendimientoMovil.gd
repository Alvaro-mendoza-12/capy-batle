extends RefCounted

# El mundo se dibuja en 3D. El HUD y los controles siguen a resolución nativa.
const ESCALAS=[.67,.56,.47]
var nivel=0
var tiempo=0.
var cuadros=0
var lentas=0
var buenas=0
var anterior=0

func reset():
 nivel=0
 tiempo=0.;cuadros=0;lentas=0;buenas=0;anterior=0

func ventana(segundos,limite):
 # No confundir el arranque, el retorno desde Android o la pausa con carga sostenida.
 if segundos<=0. or segundos>.75:
  tiempo=0.;cuadros=0;lentas=0;buenas=0
  return false
 tiempo+=segundos;cuadros+=1
 if tiempo<(.7 if nivel<2 and cuadros/tiempo<9. else 1.5):return false
 var fps=cuadros/tiempo
 tiempo=0.;cuadros=0
 var meta=mini(30,limite)
 lentas=lentas+1 if fps<meta*.80 else 0
 buenas=buenas+1 if fps>=meta*.965 else 0
 var nuevo=nivel
 if fps<9.:nuevo=ESCALAS.size()-1
 elif lentas>=2:nuevo=mini(nivel+1,ESCALAS.size()-1)
 elif buenas>=5:nuevo=maxi(0,nivel-1)
 if nuevo==nivel:return false
 nivel=nuevo;lentas=0;buenas=0
 return true

func ajustar(vista,hud):
 if not hud.movil or hud.calidad!=0:return
 var ahora=Time.get_ticks_usec()
 if anterior and ventana((ahora-anterior)*.000001,hud.limite):
  vista.scaling_3d_scale=ESCALAS[nivel]
 anterior=ahora
