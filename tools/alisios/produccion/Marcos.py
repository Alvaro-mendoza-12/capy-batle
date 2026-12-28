"""Acondiciona el modelo de Cénit para las ventanas de planta baja. No cambia sus
coordenadas de instancia, dimensiones exteriores, pasillos, suelo ni distribución.
El ZIP de Umbral ya contiene el resultado de esta operación."""
import numpy as np
from Terreno import island,raw,n,d,acc
from pathlib import Path
archivo=bytearray(raw)
vista=memoryview(archivo)[28+n:]
total=0
for mesh in d['meshes']:
 if not mesh.get('name','').startswith("Casa_"):continue
 k,modelo=map(int,mesh["name"].split('_')[1:])
 casa=next(h for h in island["towns"][k]["homes"] if int(h["m"])==modelo)
 w,D=casa["w"],casa["d"]
 pr=mesh["primitives"][0]
 v=acc(d,vista,pr["attributes"]["POSITION"])
 x,y,z=v.T
 # Retirar el travesaño central lateral y unirlo al marco.
 marco=(abs(abs(x)-w)<.20)&(abs(y)<.05)&(z>1.239)&(z<2.54)
 if marco.sum()==0:
  assert total==0
  print("Huecos ya preparados");quit()
 assert marco.sum()>=16
 y[marco]+=1.205
 # Ajuste de dintel y alféizar. Las flores y sus jardineras bajan con el alféizar.
 for filtro,origen in [
     ((abs(abs(x)-w)<.31)&(abs(y)<1.41),[.13,1.306,2.49,3.025]),
     ((abs(x)>1.87)&(abs(abs(y)-D)<.72),[.13,1.164,2.52,3.03])]:
  objetos=filtro & (z>.13)&(z<3.02)
  z[objetos]=np.interp(z[objetos],origen,[.13,.755,2.915,3.025])
 # Ajustar la cara superior de las flores delante del hueco.
 u=(abs(y+D)<.71)&(y<(-D-.29))&(abs(x)>2.22)&(z>.28)&(z<1.47)
 z[u]=.22+(z[u]-.22)*.742
 # Los accesos deben estar despejados incluso en las variantes nevadas.
 assert np.isfinite(v).all()
 total+=1
print('Módulos de vivienda',total)
assert total==48
Path("isla/Villas.bin").write_bytes(archivo)
