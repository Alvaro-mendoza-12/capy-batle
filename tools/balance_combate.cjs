// Proyección numérica del catálogo. No ejecuta el motor ni estima victorias.
const fs = require('node:fs')
const assert = require('node:assert/strict')
process.chdir(__dirname + '/..')
const base = 'unity_project/Assets/_Project/'
const read = p => fs.readFileSync(base + p, 'utf8')
const units = JSON.parse(read('Resources/CapyData/units_catalog.json')).units
const actors = JSON.parse(read('Resources/Flight/Oscar/Elenco.json')).actors
const wave = read('Scripts/Combat/WaveSpawnerAndPath.cs')
const stages = read('Scripts/Data/CampaignStageCatalog.cs')
const levels = read('Scripts/Data/PlayerProgression.cs')
const points = [...wave.split('HpCurve =')[1].split('};')[0].matchAll(/\((\d+), (\d+)f\)/g)].map(m=>[+m[1],+m[2]])
const spec = [...stages.matchAll(/CampaignBossArchetype\.\w+, [\d.]+f, ([\d.]+)f,/g)].map(m=>+m[1])
const evo = [1,...[...levels.split('EvolutionPowerMultiplier(int stage)')[1].split('};')[0].matchAll(/\d => (1\.\d+)f/g)].map(m=>+m[1])]
assert.equal(spec.length,40)
assert.equal(evo.length,5)
assert.equal(new Set(units.map(u=>u.unit_id)).size,28)
const fmt=(x,d=1)=>x.toFixed(d).replace('.',',')
const rarity={Common:'Básico',Rare:'Raro',Epic:'Épico',Legendary:'Legendario',Mythic:'Mítico'}
const table=[]
for(const a of actors){
 const u=units.find(u=>u.unit_id===a.id)
 if(!u)continue
 assert(rarity[u.rarity] && u.base_health>0 && u.attack_interval>0 && u.base_damage>0 && u.attack_range>0,a.id)
 const dps=u.base_damage/u.attack_interval
 const damage=evo.map((mult,i)=>dps*mult*(1+.08*Math.max(0,i-1)))
 for(let i=1;i<damage.length;i++)assert(damage[i]>damage[i-1],a.id)
 if(u.chain_bounces)assert(u.chain_damage_falloff>0 && u.chain_damage_falloff<1)
 if(u.stun_every_n_hits)assert(u.stun_duration<u.attack_interval*u.stun_every_n_hits)
 table.push('| '+[a.name,rarity[u.rarity],u.base_health,u.base_damage,fmt(u.attack_interval,2),fmt(u.attack_range),...damage.map(x=>fmt(x))].join(' | ')+' |')
}
assert.equal(table.length,28)
function opening(s){
 let i=points.findIndex(([n])=>n>=s)
 if(i===0)return points[0][1]
 const [a,b]=points[i-1], [c,d]=points[i]
 return b+(d-b)*(s-a)/(c-a)
}
// Mirrors JourneyRules and PortraitMatch.SpawnEnemy without storms.
function hp(s,w,boss){
 const base=opening(s)*1.18**Math.min(3,w-1)*1.085**Math.max(0,w-4)
 const biome=s<=40?spec[s-1]:1.65+Math.min(.6,(s-40)*.02)
 const pressure=s<=2||s===12?1:1+Math.min(.4,(s-1)*(boss?.012:.009))+Math.min(.12,Math.max(0,w-2)*.015)
 const lanes=s===12?(boss?.46:.52):s>8&&s%8===4?(boss?.60:.66):1
 return base*biome*pressure*lanes*(boss?4:1)*([1,.8,.88,.95][s]??1)
}
const rows=[]
for(let s=1;s<=320;s++){
 if(s>1)assert(opening(s)>opening(s-1))
 const local=(s-1)%8+1
 const count=s<=8?s+2:s===12?5:local===8?10:5+Math.floor(local/2)
 for(let w=2;w<=count;w++)assert(hp(s,w,false)>hp(s,w-1,false))
 if([1,2,3,4,8,9,12,16,20,24,28,32,40,64,100,150,240,320].includes(s))
   rows.push('| '+[s,s>8&&local===4?2:1,count,Math.round(opening(s)),Math.round(hp(s,1,false)),Math.round(hp(s,count,false)),Math.round(hp(s,count,true))].join(' | ')+' |')
}
const encounter=read('Scripts/Core/PortraitMatch.Encounter.cs')
const tactics=read('Scripts/Core/PortraitMatch.Tactics.cs')
function stat(field,kind){
 const body=tactics.split('float '+field+' = view.Kind switch')[1].split('};')[0]
 const line=body.split('\n').find(line=>line.includes('EnemyKind.'+kind+' ')||line.includes('_ =>'))
 return parseFloat(line.split('=>')[1])
}
const enemies=[]
for(const a of actors.filter(a=>a.walkMs)){
 const id=a.id.slice(6)
 if(['GlacierFox','FernGecko','DuneArmadillo'].includes(id))continue
 const boss=['QueenStride','ObsidianColossus','VenomHydra','MagmaEmperor','EclipseSovereign'].includes(id)
 const kind=boss?'Queen':({Guard:'Elite',Moth:'Flyer'}[id]||id)
 const values=kind==='Bandit'?[1,1]:encounter.split('EnemyKind.'+kind+' => (')[1].split(')')[0].split(',').map(parseFloat)
 const reach=boss?(id==='EclipseSovereign'?3.6:3.15):stat('reach',kind)
 const power=stat('power',kind)
 assert(values[0]>0&&values[1]>0&&reach>0&&power>0,id)
 enemies.push('| '+[a.name,fmt(values[0]*(boss?4:1),2),fmt(values[1],2),fmt(power),fmt(reach,2)].join(' | ')+' |')
}
assert.equal(enemies.length,16)
const report=`# Balance de combate

## Campaña

Se compara cada forma al mismo nivel y rango para aislar el efecto de evolucionar. La vida, el daño por impacto, el intervalo en segundos y el alcance corresponden al nivel 1 de la forma inicial. Las cinco columnas finales son daño directo por segundo contra un objetivo neutro. El cálculo excluye pasivas condicionales, quemaduras, rebotes, pausas de apoyo, entrenamiento y bonificaciones de equipo.

| Guardián | Rareza | Vida | Daño | Intervalo | Alcance | DPS I | DPS II | DPS III | DPS IV | DPS V |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
${table.join('\n')}

Las etapas II, III y IV se habilitan desde los niveles 3, 6 y 9. La etapa ancestral V requiere nivel 14 y conserva el vestuario IV. Los multiplicadores de daño son ${evo.map(x=>'×'+fmt(x,2)).join(' · ')}. La vida adicional por etapa es 0, 18, 36, 54 y 90. La cadencia gana 8 %, 16 % y 24 % desde III, y el alcance aumenta en 0,45 desde IV. El tablero garantiza que cada defensor pueda cubrir al menos una parte de la ruta.

### Decisiones por función

- El Arquero gana en disparos ordinarios. Frente a jefes, el Coatí alcanza 38,5 DPS y el Arquero 37,4 antes de aplicar pasivas.
- La Valquiria triplica el daño por debajo del 30 % de vida. El Lince lo duplica desde el 45 %. Frente a un blanco de gran vida, sin exceso de daño en el último golpe, promedian aproximadamente 48,5 y 47,2 DPS.
- Los tanques intercambian alcance por vida y control. El Panda de Piedra aturde durante 1,15 s cada tres golpes. El Bisonte cubre un área mayor cada cinco golpes.
- Las auras vecinas tienen rendimientos decrecientes a partir del 45 % combinado. El máximo teórico de esa contribución es 80 %. Los apoyos míticos reducen su recarga al evolucionar. La curación de la Oveja tiene un límite proporcional a la vida del aliado.

Consulta las [habilidades individuales](ROLES_Y_HABILIDADES.md) y el [bestiario](BESTIARIO.md).

## Dificultad

La base corresponde a la primera oleada antes de aplicar modificadores. Las siguientes columnas proyectan la vida de un bandido según el número de rutas y la del jefe antes de escudos y fases. Se excluyen tormentas, escoltas, curación y resistencia. La entrada de cada bioma reduce la duración del encuentro para presentar sus mecánicas.

| Fase | Rutas | Oleadas | Vida base | Bandido inicial | Bandido final | Jefe final |
|---:|---:|---:|---:|---:|---:|
${rows.join('\n')}

El crecimiento de vida por oleada pasa del 18 % al 8,5 % tras la cuarta. La fase 12 introduce las dos torres con un descuento de vida específico. Las fases de dos carriles reparten el fuego entre rutas. El límite de refuerzos adicionales por oleada de campaña es diez. El Chamán de Ceniza aparece desde la fase 25 y el Acosador del Vacío desde la 33.

Los jefes admiten hasta 38 % de ralentización. Después de un aturdimiento de héroe disponen de 0,7 s de recuperación. El Pulso y la rotura de escudos siguen interrumpiendo al jefe durante ese intervalo. La Reina reduce el daño un 10 % antes de soltar el barro en encuentros avanzados. El Coloso empieza con escudo del 22 %. La Hidra recupera 3 % cada 4,5 s si no se interrumpe. El Emperador tiene barreras del 24 % y 13 %, y el Soberano del 26 % y 16 %.

### Amenazas por función

Vida y velocidad son múltiplos del bandido de la misma oleada, antes de escudos y habilidades. El golpe base se ajusta por fase, elemento y entrenamiento de guardia. Los contraataques tienen 3,2 s de recarga para la tropa y 2,55 s para jefes. El Zorro Glaciar, el Geco de Helecho y el Armadillo de Duna heredan los valores de bandido o explorador según la aparición.

| Enemigo | Vida × | Velocidad × | Golpe | Alcance |
|---|---:|---:|---:|---:|
${enemies.join('\n')}

## Castillos del Cielo

Los tres magos comienzan con 100 de vida y ganan 8 por nivel hasta 132. La rareza de colección no da una ventaja inicial en la arena. Brasa conserva 20 de daño cada 0,49 s. Escarcha hace 17 cada 0,49 s y ralentiza. Céfiro hace 13 cada 0,36 s y sus proyectiles recorren hasta 837 unidades frente a 767 de sus rivales. Son valores nominales antes del ajuste de daño de jugador o bot y del paso de simulación.

## Alcance de la revisión

Proyección aritmética con el catálogo local y las fórmulas de campaña. Para regenerar desde la raíz del proyecto se utiliza **node tools/balance_combate.cjs**. Las comprobaciones cubren los datos de las 28 unidades, la progresión de las cinco etapas y la curva base de 320 fases. No miden victorias ni sustituyen la ejecución en Unity.
`
fs.writeFileSync('docs/BALANCE_DE_COMBATE.md',report)
console.log(rows.join('\n'))
