// Prueba unitaria del cálculo de posiciones y la secuencia de sucesos, sin navegador.
const fs=require('node:fs'),assert=require('node:assert/strict')
const input=fs.readFileSync('salida/Alisios_Eclipse_60.html','utf8').split('<script>')[1].split('</script>')[0]
const model={},commands=[]
const drawOps=new Proxy({},{get(o,k){return (...args)=>{for(const v of args)if(typeof v==='number')assert(Number.isFinite(v));if(k==='arc')assert(args[2]>=0)}}})
const getElementById=id=>model[id]??={width:1300,clientWidth:355,style:{setProperty(){}},getContext:()=>drawOps}
const tests=`
pic.onload()
assert.equal(+$('live').textContent,60)
for(let i=0;i<60;i++){
 position(i*15)
 choose(i,i%2===0?1:7)
 assert.equal(space.length,60)
 assert.equal(+document.getElementById('squad').value,i>>2)
}
for(let e of events){
 goto(e)
 assert.equal(follow,e[1])
 assert(!describe(e).includes("undefined"))
}
for(let i=0;i<F.length;i++){
 position(F[i][0])
 assert.equal(+$('live').textContent,F[i][4].filter(x=>x[4]).length)
}
position(0);$('filter').onchange({target:{value:"rescate"}})
$('next').onclick()
assert($("recap").innerHTML.includes('reanimó'))
$('jump').onclick()
assert.equal($("win").hidden,false)
assert.equal(+$("squads").textContent,1)
assert.equal(+document.getElementById('squad').value,G[0]>>2)
console.log('OK · Prueba unitaria de datos, 60 dorsales,',events.length,'sucesos,',F.length,'muestras, filtro de rescate y resultado final. Sin interfaz gráfica.')
`
new Function('assert','document','window','Image',input+'\n'+tests)(assert,{getElementById},{},class {naturalWidth=1024})
