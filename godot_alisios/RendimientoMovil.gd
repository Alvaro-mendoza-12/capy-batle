extends RefCounted

# El mundo se dibuja en 3D. El HUD y los controles siguen a resolución nativa.
const ESCALAS=[.67,.56,.47]
var nivel=0
var tiempo=0.
var cuadros=0
var lentas=0
var buenas=0
var anterior=0
var muestras=PackedInt64Array()
var total_us=0

# Sólo en memoria. La última cubeta agrupa intervalos desde un segundo.
enum {PUERTO, GLOBO, CAIDA, JUEGO, ESPECTADOR}
const FASES=["Puerto","Globo","Descenso","Partida","Espectador"]
var fases={}
var fase_previa=-1

func nueva_ronda():
 fases.clear()
 interrumpir()

func registrar(fase,us):
 if us<=0:return
 if not fases.has(fase):
  var hist=PackedInt32Array()
  hist.resize(1001)
  fases[fase]={n=0,us=0,pico=0,lentos=0,hist=hist}
 var f=fases[fase]
 f.n+=1;f.us+=us;f.pico=maxi(f.pico,us)
 if us>100000:f.lentos+=1
 f.hist[mini(1000,roundi(us*.001))]+=1

func resumen():
 var filas=[]
 for i in FASES.size():
  if not fases.has(i):
   filas.append([FASES[i],"—","—","—","—","—"])
   continue
  var f=fases[i]
  var faltan=ceili(f.n*.95)
  var ms=0
  for j in f.hist.size():
   faltan-=f.hist[j]
   if faltan<=0:
    ms=j
    break
  filas.append([FASES[i],"%.1f"%(f.us*.000001),"%.1f"%(1000000.*f.n/f.us),
   str(ms) if ms<1000 else "1000+",str(roundi(f.pico*.001)),str(f.lentos)])
 return filas

func interrumpir():
 fase_previa=-1
 anterior=0
 muestras.clear();total_us=0
 tiempo=0.;cuadros=0;lentas=0;buenas=0

func medir(us,hud):
 if us<=0:return
 muestras.append(us);total_us+=us
 if total_us<2000000 and muestras.size()<180:return
 muestras.sort()
 hud.p95_ms=roundi(muestras[ceili(muestras.size()*.95)-1]*.001)
 muestras.clear();total_us=0

func reset():
 nivel=0
 interrumpir()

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

func ajustar(vista,hud,fase=JUEGO):
 var adaptable=hud.movil and hud.calidad==0
 if not adaptable and not hud.medidor:
  anterior=0
  return
 var ahora=Time.get_ticks_usec()
 if fase_previa!=fase:
  interrumpir();hud.p95_ms=-1;fase_previa=fase
 if anterior and hud.medidor:
  medir(ahora-anterior,hud)
  registrar(fase,ahora-anterior)
 if anterior and adaptable and ventana((ahora-anterior)*.000001,hud.limite):
  vista.scaling_3d_scale=ESCALAS[nivel]
 anterior=ahora
