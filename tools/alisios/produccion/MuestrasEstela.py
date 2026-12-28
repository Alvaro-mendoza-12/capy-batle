import os
os.environ.update(ESTELA="1",UMBRAL="1",PARTIDA="1",CERCO="1",LIMPIO="1",W="1536",LP_NUM_THREADS="3",OMP_NUM_THREADS="2",OPENBLAS_NUM_THREADS="1")
from Rodaje import *
for k in [44,225,281,421,501]:
 for m in [0,1]:
  if m==0:os.environ['ANTES']='1'
  else:os.environ.pop('ANTES',None)
  a=frame(k)
  Image.fromarray(a[:,:,:3]).save(f'prev/par{k}_{m}.jpg',quality=93,optimize=True,subsampling=0)
