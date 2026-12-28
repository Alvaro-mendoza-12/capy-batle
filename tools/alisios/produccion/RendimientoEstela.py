"""Comparar dos ejecuciones en orden inverso por versión y perfil."""
from pathlib import Path
import numpy as np, json
raiz=Path("validacion")
registro={v:[json.loads((raiz/f'{v}{i}.json').read_text()) for i in [1,2]] for v in ['Cerco','Estela']}
cero=registro['Cerco'][0]['perfiles'][0]['log']
lineas=['ALISIOS    /    ESTELA','Comparativa local con Cerco en Godot 4.8, Linux x86_64','',
'Se midió la escena Royale sin ventana ni renderizado por GPU. La cámara de observador se fijó sobre el piloto inicial de la ronda urbana con semilla 1. Se ejecutó primero Cerco y después Estela. En la segunda repetición se invirtió el orden.',
'','Cada pasada avanza 270 pasos de simulación, ejecuta otros 240 con actualización visual y omite los 12 primeros de estos últimos para el cálculo de las medias. Son 456 mediciones por versión y perfil. Los tiempos se obtuvieron con el reloj del motor dentro del programa. Incluyen la simulación, la preparación de poses y de efectos y la actualización de interfaz. Excluyen la espera entre cuadros y el dibujo del dispositivo. No representan FPS ni una garantía de rendimiento en Android.',
'','Los 12 controles de estado por pasada coinciden con la referencia en las posiciones, salud, escudos, armas, carga, acciones, número de eventos, piloto y supervivientes de los siete personajes. Son comprobaciones periódicas del tramo medido.','']
for v,r in registro.items():
 for q in r:
  for p in q['perfiles']:
   assert p['log']==cero and len(p['tiempos'])==228
 lineas.append(f"{v}   ·   {r[0]['total']} nodos en Isla   ·   {r[0]['formas']} formas CollisionShape3D en Isla   ·   preparación inicial media {np.mean([q['inicio'] for q in r])/1e6:.2f} s")
lineas+=['','Los nodos se contaron en el subárbol Isla al iniciar. La pradera que se crea al desplazarse vive fuera de ese subárbol. La lógica de colisión del combate utiliza sus propios datos y se comprueba por separado en ProbarTiro y ProbarVentanas.','']
for i,n in enumerate(['Ligero','Alto']):
 lineas.append(n.upper())
 coste=[];geo=[]
 for v,r in registro.items():
  z=np.array([q['perfiles'][i]['tiempos'] for q in r]); t=z[:,:,:2].sum(2)/1e3
  coste.append(t.mean());geo.append(z[:,:,2].mean())
  lineas.append(f"{v}   ·   media {t.mean():.3f} ms   ·   mediana {np.median(t):.3f} ms   ·   percentil 95 {np.percentile(t,95):.3f} ms   ·   vértices de efectos por paso {geo[-1]:.0f}")
  lineas.append("Medias de las dos pasadas en ms   "+" / ".join(f"{x:.3f}" for x in t.mean(1)))
 lineas.append(f"Variación de Estela frente a Cerco   ·   tiempo medio {100*(coste[1]/coste[0]-1):+.1f} %   ·   vértices de efectos {100*(geo[1]/geo[0]-1):+.1f} %")
 lineas.append('')
lineas+=["Estos valores dependen de la carga del equipo y del número de efectos activos. El recuento de vértices sólo incluye los efectos generados por Vortice. No mide la geometría de la hierba, los personajes ni el resto de la escena.","","Para repetirlo utiliza el archivo isla/MedirEstela.gd en cada versión. Desde cada carpeta isla, ejecuta godot --headless --script MedirEstela.gd -- /ruta/absoluta/al/archivo.json. Repite en orden inverso y conserva los cuatro archivos como Cerco1.json, Cerco2.json, Estela1.json y Estela2.json dentro de validacion. Ejecuta python3 RendimientoEstela.py desde la carpeta principal."]
print('\n'.join(lineas))
(raiz/"Rendimiento.txt").write_text("\n".join(lineas)+"\n")
