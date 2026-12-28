extends RefCounted
# Entradas temporizadas, sujetas a los mismos alcances, enfriamientos y colisiones que los jugadores.
const PLAN=[
 [[45,1],[66,-1],[124,2],[174,-2],[226,-4],[242,3],[276,-1],[311,4],[345,-3],[380,-1],[401,1],[426,-1]],
 [[43,-1],[63,1],[93,-3],[118,2],[156,-2],[211,4],[230,-1],[250,3],[292,-1],[310,1],[354,-3],[378,1],[408,-1],[424,1]],
 [[28,1],[61,-4],[97,-1],[124,2],[167,-2],[221,3],[250,-3],[283,4],[317,1],[348,-1],[378,-1],[390,1],[423,-1]],
 [[34,1],[62,-1],[99,4],[116,-3],[143,2],[178,-2],[219,3],[239,-4],[276,-1],[298,1],[324,-4],[366,1],[383,-3],[424,2]]]
const BLOQUES=[[[0,68,90],[1,259,280]],[[1,68,83],[0,268,285]],[[1,24,51],[0,236,274]],[[0,52,88],[1,199,211],[1,289,327]]]
func entrada(c,m:int,j:int,k:int):
 var a=c.luchadores[j];var b=c.luchadores[1-j]
 var cmd=0
 for f in PLAN[m]:
  if f[0]==k and (f[1]<0)==(j==1):cmd=abs(f[1])
 var v=b.p-a.p;var u=v.normalized()
 var radio=1.71+.126*sin(k*.072)+(.25 if a.id in [3,4,5] else 0.)
 if k<13:radio=7.
 if m==2 and k<74:radio=3.76
 if k>=189 and k<214:radio=3.34
 if k>=303 and k<329 and m in [1,2]:radio=3.58
 var adelante=clampf((v.length()-radio)*2.5,-.87,1.)
 var lado=.0 if k<12 else .177*sin(k*.057+m*2.4)+.045
 var mov=u*adelante+Vector2(u.y,-u.x)*lado
 if cmd==4:mov=Vector2(-u.y,u.x)
 var proteger=false
 for f in BLOQUES[m]:
  if j==f[0] and k>=f[1] and k<=f[2]:proteger=true
 return [mov,cmd,proteger]
