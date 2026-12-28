from pathlib import Path
import numpy as np,json
d=json.load(open("pruebas/fichas.json"))[3]
m=np.memmap('pruebas/Lila.bin','f','r',shape=(sum(d['frames']),d['j'],4,4))[sum(d['frames'][:10]):][:33]
def punto(b):
 i=d['bones'].index(b)
 return (np.r_[d['rest'][i],1]@m[:,i]*.54)[:,:3]
v=.81*punto('Dedos.I')+.19*punto('Mano.I')
print(v.round(2))
Path("isla/Palma.gd").write_text('extends RefCounted\n# Anclaje local de Lila obtenido de los huesos de Especial, 33 claves.\nconst CURVA=[\n'+',\n'.join(' Vector3(%.5f,%.5f,%.5f)'%tuple(q) for q in v)+'\n]\n')
with open("isla/Palma.gd","a") as f:
 for g in [1,-1]:
  i=d['bones'].index('Ojo.I' if g>0 else 'Ojo.D')
  a=(np.r_[np.array(d['rest'][i])+[g*.0295,-.002,.063],1.]@m[:,i]*.54)[:,:3]
  f.write('const '+('IZQ' if g==1 else 'DER')+'=[\n'+',\n'.join(' Vector3(%.5f,%.5f,%.5f)'%tuple(q) for q in a)+'\n]\n')
