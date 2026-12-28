"""Ajuste final del alcance durante la recarga, idéntico en Blender y glTF."""
def anticipo(u):
 t=min(1.,max(0.,min(u,1.-u)/.105))
 return .066+.014*t*t*(3.-2.*t)
def es_recarga(n):
 return n in ('Recarga','Disparo','Apuntar','CarreraArmada','Cambio') or n.startswith(('Carga','Tiro'))
def normalizar(modelos):
 from Revisar import read,acc
 from pathlib import Path
 import os,numpy as np
 for ruta in ([Path('modelos/Lila.glb')] if os.getenv('SOLO_LILA') else sorted(Path('modelos').glob('*.glb'))):
  d,b=read(ruta.stem);raw=ruta.read_bytes();b=bytearray(b)
  salidas=set()
  for a in d['animations']:
   if not es_recarga(a['name']):continue
   for ch in a['channels']:
    t=ch['target']
    if t['path']!='translation' or not d['nodes'][t['node']]['name'].startswith('Clavicula.'):continue
    ix=a['samplers'][ch['sampler']]['output'];assert ix not in salidas
    salidas.add(ix)
    puntos=acc(d,b,ix)
    assert np.abs(puntos[:,2]).max()<.0001,'La corrección ya está aplicada'
    puntos[:,2]+=[anticipo(i/(len(puntos)-1)) for i in range(len(puntos))]
  assert len(salidas)==70
  path=Path(modelos)/ruta.name
  dst=path.with_suffix('.tmp');dst.write_bytes(raw[:len(raw)-len(b)]+b)
  os.replace(dst,path)
  print(path,len(salidas))
if __name__=='__main__':
 import sys
 normalizar(sys.argv[1] if len(sys.argv)>1 else 'modelos')
