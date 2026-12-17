// Revisión numérica independiente del cliente. Ejecutar con node tools/economia_heroes.cjs.
const fs=require('node:fs'), assert=require('node:assert/strict')
process.chdir(__dirname+'/..')
const read=p=>fs.readFileSync('unity_project/Assets/_Project/'+p,'utf8')
const data=name=>read('Scripts/Data/'+name+'.cs')
const rules=data('JourneyProgress'), costs=data('PlayerProgression')
const catalog=JSON.parse(read('Resources/CapyData/units_catalog.json')).units
const actors=JSON.parse(read('Resources/Flight/Oscar/Elenco.json')).actors
const roster=[...rules.matchAll(/\("([a-z_]+)", (\d+)\)/g)].map(([,id,n])=>[id,Number(n)])
assert.deepEqual(roster.map(x=>x[0]).sort(),catalog.map(u=>u.unit_id).sort())
const tiers={Common:'Básico',Rare:'Raro',Epic:'Épico',Legendary:'Legendario',Mythic:'Mítico'}
const f=Math.fround
function round(x){
 const i=Math.floor(x)
 return x-i===.5?i+i%2:Math.round(x)
}
function cases(text,name){
 const block=text.split(' '+name+'(')[1].split('};')[0]
 return Object.fromEntries([...block.matchAll(/"?(\w+)"? => ([0-9.]+)/g)].map(([,k,v])=>[k,+v]))
}
const scale=cases(costs,'RarityResourceScale'),evo=cases(costs,'RarityEvolutionScale')
const adoption=cases(rules,'AdoptionCost'),pieces=cases(rules,'AdoptionFragments'),price=cases(costs,'ShardGold')
const levels=cases(costs,'EvolutionRequiredLevel')
const materials=['Gold','Fragment','Fruit','Essence'].map(k=>cases(costs,'Evolution'+k+'Cost'))
const val=(o,key)=>o[key]??o._
const add=(a,b)=>a.map((n,i)=>n+b[i])
function upgrade(l,r){
 if(l===1)return [50,2,0,0,0]
 const x=Math.max(0,l-15),m=val(scale,r)
 return [Math.ceil((50*1.11**(Math.min(l,15)-1)+x*(23+.65*x))*Math.round(m*100)/100),
 Math.max(2,round(f(f(2+f((l-1)/6))*f(m)))),Math.max(2,round(f(f(1.5+f(l*f(.32)))*f(m)))),0,0]
}
function evolve(s,r){
 const q=f(val(evo,r))
 return [...materials.map(m=>round(f(m[s]*q))),s===3?round(f(3*q)):0]
}
const rows=[],totals=[],late=[],order=[],access=[]
for(const [r,label] of Object.entries(tiers)){
 access.push([label,val(pieces,r),val(adoption,r),val(price,r),...upgrade(2,r).slice(0,3)])
 let total=[0,0,0,0,0], prev=0, stage=0
 for(let l=1;l<=100;l++){
   if(l===levels[stage]){
     const cost=evolve(stage,r)
     total=add(total,cost)
     rows.push([label,['II','III','IV','V'][stage],l,...cost])
     stage++
   }
   if(l===14)totals.push([label,...total])
   if(l===100)break
   const u=upgrade(l,r)
   assert(u[0]>prev && (l<=2||u[0]<=prev*1.16),r+' '+l)
   assert(u[1]>=2 && (l===1||u[2]>0))
   total=add(total,u);prev=u[0]
 }
 assert.equal(stage,4)
 late.push([label,...total])
}
const table=rows=>rows.map(row=>'| '+row.join(' | ')+' |').join('\n')
for(const [id,n] of roster.sort((a,b)=>a[1]-b[1])){
 const a=actors.find(a=>a.id===id),u=catalog.find(u=>u.unit_id===id)
 assert(a && tiers[u.rarity] && n>=1 && n<=40)
 const task=rules.split('private static string ActivityHint')[1].match(new RegExp('"'+id+'" => "([^"]+)"'))
 order.push([Math.ceil(n/8)+'-'+String((n-1)%8+1).padStart(2,'0'),a.name,tiers[u.rarity],task?.[1]||'—'])
}
assert.equal(order.filter(row=>row[0]==='1-01').length,1)
const checkpoints=[]
let gold=0,food=0,shards=0,ess=0
for(let n=1;n<=320;n++){
 const end=n%8===0
 gold+=n===1?180:100+Math.min(n-1,25)*25+Math.min(280,Math.max(0,n-40))*10+(end?440:0)
 food+=4+Math.max(0,Math.min(22,Math.floor((n-40)/12)))+(end?18:0)
 shards+=n<=4?1:n<=16?2:n<=32?3:4+Math.max(0,Math.min(4,Math.floor((n-40)/60)))
 ess+=end?Math.min(5,1+Math.ceil(n/8)):n%4===0?Math.min(5,Math.ceil(n/8)):0
 if([4,8,16,24,32,40,80,160,320].includes(n))checkpoints.push([n,roster.filter(([,s])=>s<=n+1).length,gold,shards,food,ess])
}
const report=[
'# Obtención y mejora de héroes','',
'El Arquero inicia la campaña. Los 28 defensores se pueden conseguir sin gastar gemas. La fase indica cuándo el héroe queda disponible como máximo, aunque se puede conseguir antes por logros, fragmentos o adopción. En Castillos, Brasa, Escarcha y Céfiro se eligen libremente y suben de nivel durante la partida. Capi guía el tutorial.','',
'## Desbloqueos de campaña','',
'| Al llegar a | Héroe | Rareza | Otra vía |','|---|---|---|---|',table(order),'',
'## Obtención y primeras mejoras','',
'Los fragmentos que alcanzan el umbral desbloquean la carta y quedan disponibles para mejorarla. La adopción con gemas es opcional. En Equipo → Santuario se puede elegir un héroe desbloqueado y comprar sus fragmentos con oro. La primera subida cuesta 50 de oro y 2 fragmentos para cualquier rareza, sin fruta.','',
'| Rareza | Fragmentos para descubrir | Adopción en gemas | Oro por fragmento | Oro 2→3 | Fragmentos 2→3 | Frutas 2→3 |','|---|---:|---:|---:|---:|---:|---:|',table(access),'',
'Las tiradas mantienen su precio de 100 gemas o 900 por diez. Cada tirada da 3 fragmentos de un héroe. Las probabilidades base son 65 % básico, 25 % raro, 8,5 % épico y 1,5 % legendario. Si pasan 29 tiradas sin legendario, la siguiente da fragmentos legendarios. Los míticos se consiguen fuera del sorteo.','',
'## Evoluciones','',
'Cada fila indica lo que se gasta al pasar a esa etapa. El Fénec requiere además 2, 6, 12 y 20 victorias acumuladas con él desplegado.','',
'| Rareza | Destino | Nivel mínimo | Oro | Fragmentos | Frutas | Esencias | Néctar |','|---|---|---:|---:|---:|---:|---:|---:|',table(rows),'',
'### Total por héroe hasta nivel 14 y etapa V','',
'| Rareza | Oro | Fragmentos | Frutas | Esencias | Néctar |','|---|---:|---:|---:|---:|---:|',table(totals),'',
'### Total por héroe hasta nivel 100 y etapa V','',
'| Rareza | Oro | Fragmentos | Frutas | Esencias | Néctar |','|---|---:|---:|---:|---:|---:|',table(late),'',
'Los totales incluyen todas las mejoras y evoluciones desde nivel 1. Se contabiliza el néctar por separado. Fabricar una unidad requiere 15 frutas y 120 de oro, o 96 de oro con la bonificación de forja. La compra opcional de fragmentos y el entrenamiento se calculan aparte.','',
'## Recompensas acumuladas de primeras victorias','',
'El oro y las frutas incluyen los premios de final de región. Los fragmentos corresponden a un héroe que estuvo en la formación en todas esas victorias. Se excluyen los premios por oleada, fragmentos destacados, torneos, objetivos secundarios y otras actividades. La colección cuenta únicamente la vía de acceso por fase.','',
'| Fases superadas | Héroes por fase | Oro | Fragmentos por integrante | Frutas | Esencias |','|---:|---:|---:|---:|---:|---:|',table(checkpoints),'',
'Las tres primeras victorias diarias en fases repetidas aportan un fragmento por integrante. Las repeticiones posteriores conservan el premio reducido del juego. Los héroes de la formación reciben fragmentos aunque no aparezcan durante la invocación.','',
'Proyección externa con el catálogo y las reglas de coste. Para regenerarla se usa **node tools/economia_heroes.cjs**. Las cifras no miden horas reales de juego. [Balance de combate](BALANCE_DE_COMBATE.md).',''
].join('\n')
fs.writeFileSync('docs/ECONOMIA_DE_HEROES.md',report)
console.log(table(totals),table(checkpoints))
