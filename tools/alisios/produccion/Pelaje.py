# Las hebras son geometría triangular con la raíz anclada a la superficie.
# El primer perfil conserva los mechones en el motor. El segundo añade la capa fina.
def unit(rows):
 return rows/np.maximum(.000001,np.linalg.norm(rows,axis=1,keepdims=True))
def groom(i):
 global parts
 rng=np.random.default_rng(4201+i)
 # Mechones largos que definen el contorno incluso desde la distancia.
 for g in [-1,1]:
  sf=side(g)
  group('34  Mechones'+sf,'Mejilla'+sf)
  for q in range(5):
   x=.489+q*.015;z=1.306+.072*q
   a=head((g*x,-.19,z+.089))
   b=head((g*(.645+q*.009),-.178,z+.044))
   c=head((g*(.703+.05*sin(q*1.6)+(.066 if i in (4,6) else 0)),-.071,z-.05+.049*q/3))
   col=mix(labio if i in (4,6)and q<3 else pelaje,claro if i!=6 else 'cbb595',.21+.069*q)
   curve([a,b,c],[.068,.083,.069,.042,.001],col,9,8,flat=.63,axis=(0,0,1))
  for j,v in enumerate(parts[part][0]):
   parts[part][3][j]=blend('Cabeza','Mejilla'+sf,smooth((abs(v[0])-.466)/.143))
  group('35  Patillas'+sf,'Patilla'+sf)
  for q in range(3):
   z=1.736-.089*q
   curve([head((.47*g,.128,z)),head((.594*g,.217,z)),head((.64*g,.299,z-.105))],[.076,.064,.003],mix(pelaje,claro,.38-q*.09),8,6)
  if i in [0,1,4,5]:
   group('36  Cresta','Fleco')
   for k in range(3):
    x=g*(.067+.103*k)
    curve([head((x,.079,2.025)),head((x,.048,2.207)),head((x+.118,.123,2.21-.03*k))],[.079,.088,.062,.002],mix(pelaje,claro,.55-.095*k),9,7,flat=.73,axis=(1,0,0))
 scale=float(os.getenv('FUR','1.0'))
 for key in list(parts):
  prefix=key[:2]
  if prefix not in ('01','04','05','24','34','35','36') and key not in ['21  Cola','22  Pompón']:continue
  vs,fs,cs,js,ms=parts[key];v=np.array(vs);colors=np.array(cs)
  # Muestreo por área. Excluye contornos, ojos, tinta, máscara, metal y mucosas.
  tri=np.array([(f[0],f[j],f[j+1])for f,m in zip(fs,ms)if m==0 for j in range(1,len(f)-1)])
  if not len(tri):continue
  q=v[tri];norm=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]);area=np.linalg.norm(norm,axis=1)/2
  coords=q.mean(1);x,y,z=coords.T
  keep=(area>.000006)&(colors[tri].mean(axis=(1,2))>.032)
  if prefix=='01':
   keep&=(y>-.538 if i<4 else y>-.492)
   keep&=~((abs(x)<.437)&(y<-.297)&(z<2.53))
   if i==6:keep&=~((y<-.218)&(z>2.187)&(z<2.5))
  area*=keep
  if area.sum()<.001:continue
  tuft=prefix in ('34','35','36','05');tail=prefix=='24'
  for dense in ([False,True] if scale>0 else [False]):
   n=int(area.sum()*(5300*scale if dense else (341 if tuft or tail else 177)))
   if n<3:continue
   if dense and scale>=.96 and prefix=='01':
    # Capa suave de transición de las sienes a la cara sin tapar pupilas ni hocico.
    area=np.linalg.norm(norm,axis=1)/2
    x,y,z=coords.T
    keep=(area>.000021)&(colors[tri].mean(axis=(1,2))>.045)&(y>-.51 if i<4 else y>-.469)
    if i==6:keep&=~((y<-.22)&(z>2.19)&(z<2.49))
    area*=keep
   idx=rng.choice(len(tri),n,p=area/area.sum())
   pick=tri[idx];no=unit(norm[idx])
   uv=rng.dirichlet([1.,1.,1.],n)
   p=(v[pick]*uv[:,:,None]).sum(1)
   clr=(colors[pick]*uv[:,:,None]).sum(1)
   a,b,h=p.T
   t=np.stack([a*.74,b*.73+.565,np.where(h>2.57,.124,-1.2)],1)
   if tail:t=np.stack([np.clip(1.34-a,0,1),b*-.03,np.where(a>1.009,1.,-.19)],1)
   if prefix=='01':t[h>2.55]=np.array([-.59,.91,.19])
   if prefix=='04':t=np.stack([.31*a,b*.23,np.ones(n)],1)
   if tuft:t=np.stack([np.sign(a)*.96,b*.2+.37,np.full(n,-.44 if prefix!='36' else .61)],1)
   d=unit(t-(t*no).sum(1,keepdims=True)*no+.48*no+rng.normal(0,.089,(n,3)))
   across=unit(np.cross(no+rng.normal(0,.46,(n,3)),d))
   length=(.024 if not tuft and not tail else (.046 if tail else .038))*rng.uniform(.69,1.23,(n,1))
   if dense and prefix=='01' and scale>=.96:
    mask=np.clip(np.maximum((abs(a)-.33)/.194,(h-2.432)/.208),0,1)
    mask=np.maximum(mask,np.clip((b+.41)/.17,0,1))
    length*=.18+.82*mask[:,None]
   if not dense:length*=1.15
   width=(.0024 if dense else .009)*rng.uniform(.64,1.15,(n,1))
   root=p-no*.0036
   middle=p+d*length*.46+no*.005
   end=p+d*length
   xyz=np.stack([root-across*width,root+across*width,middle-across*width*.63,middle+across*width*.63,end],axis=1)
   col=np.clip(clr[:,None,:]*rng.uniform(.89,1.18,(n,1,1))*np.array([.66,.66,1.06,1.06,1.31])[None,:,None],0,1)
   group('39  Pelusa fina' if dense else '38  Pelaje de juego','Cabeza',4)
   if part not in parts:parts[part]=[[],[],[],[],[]]
   pts,faces,tints,weights,kinds=parts[part]
   base=len(pts)
   pts.extend(xyz.reshape(-1,3).tolist());tints.extend(col.reshape(-1,3).tolist())
   faces.extend((np.arange(n)[:,None,None]*5+np.array([[0,1,2],[1,3,2],[2,3,4]])+base).reshape(-1,3).tolist())
   kinds.extend([4]*(n*3))
   for pos,j in zip(p,pick[range(n),uv.argmax(1)]):
    x,y,z=pos;sf=side(x)
    src=js[j]
    if tail:
     b0=tailWeight(V(pos));b1=tailWeight(V(pos)+V((.13,.013,.14)))
     weights.extend([b0,b0,b0,b0,b1]);continue
    target=src
    if prefix=='01':
     target='Melena' if y>.215 else ('Patilla'+sf if z>2.343 else 'Mejilla'+sf)
     if z>2.59:target='Fleco' if y<.01 else 'Melena'
    if key in ('21  Cola','22  Pompón')or prefix=='04':weights.extend([src]*5);continue
    if not isinstance(target,str):target=target[-1][0]
    if not isinstance(src,str):src=src[0][0]
    weights.extend([src,src,blend(src,target,.077),blend(src,target,.077),blend(src,target,.183)] if src!=target else [src]*5)
