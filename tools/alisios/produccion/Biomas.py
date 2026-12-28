from Terreno import *
from scipy.ndimage import minimum_filter
m=np.zeros((801,801,3),np.float32)
for n in d["nodes"]:
 if n['name'].startswith('Relieve '):
  p=d['meshes'][n['mesh']]['primitives'][0]
  v=acc(d,b,p['attributes']['POSITION']);co=acc(d,b,p['attributes']['COLOR_0'])[:,:3]
  x,y=np.rint(v[:,:2]/5.+400).astype(int).T
  m[y,x]=co
r,g,b=m.transpose(2,0,1)
h=np.fromfile('isla/Cota.bin','f').reshape(801,801)
w=np.fromfile('isla/Nivel.bin','f').reshape(401,401)
agua=np.repeat(np.repeat(w,2,axis=0),2,axis=1)[:801,:801]
slope=np.hypot(*np.gradient(h,5.))
ex=(h>2.)&(h>agua+.05)&(slope<.43)&(g>b*1.22)&(g>r*1.17)
k=np.zeros(h.shape,np.uint8)
k[ex]=1;k[ex&(g<.25)]=2;k[ex&(r/g>.63)]=3
k[(b>.53)&(g>.58)&(h>105)]=4
print(np.bincount(k.ravel()))
for x,z in [(-1003,259),(-285,415),(-510,502),(375,1039),(400,1023),(390,1042),(300,990),(-710,-380),(540,165)]:
 i=round(400-z/5);j=round(400+x/5);print((x,z),np.round(m[i,j],2),h[i,j],agua[i,j],k[i,j],slope[i,j])
k.tofile('isla/Biomas.bin')
