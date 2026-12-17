const fs=require('node:fs')
const zlib=require('node:zlib')
const {execFileSync}=require('node:child_process')
const draw=require('./dibujo.cjs')
process.chdir(__dirname+'/..')
const read=file=>fs.readFileSync(file,'utf8')
const save=(file,data)=>fs.writeFileSync(file,data)
const heroes=read('fuentes/elenco.md').split(/^### /m).slice(1)
const monsters=[...read('fuentes/bestiario.md').matchAll(/^\| \*\*([^*]+)/gm)].map(m=>m[1])
monsters.push('Zorro Glaciar','Geco de Helecho','Armadillo de Duna')
const enemyStories=read('fuentes/bestiario.md').split(/\r?\n/).filter(row=>row.startsWith('| **'))
  .map(row=>row.split('|')[2].trim().split(' Recupera un enemigo')[0])
enemyStories.push('Vive bajo las pasarelas nevadas del Valle Nevado.',
  'Se oculta entre los helechos de la Selva del Manantial.',
  'Recorre los pasos de arena con una carga ligera.')
const equipment={
  Bandit:'Saco de contrabando, cuerda de amarre y garrote con abrazadera de hierro.',
  Scout:'El pañuelo rojo se estira durante el esprint. Guarda los recibos del peaje en una bolsa al cinto.',
  Tank:'Las losas remachadas del caparazón acompañan al escudo de cantera.',
  Moth:'Los dibujos de las alas imitan los cristales de las torres. Una gola clara enmarca el foco de rayo.',
  Slinger:'Sombrero de carrizo, bolsa de piedras y honda de dos correas.',
  Guard:'Yelmo con penacho y estandarte de peaje con franjas rasgadas y cruz de auxilio.',
  AshShaman:'El brasero sostenido por cadenas alimenta los dos sellos de protección.',
  VoidStalker:'Manto dividido en jirones y foco de media luna que acompaña la fase espectral.',
  QueenStride:'La corona de juncos y la llave de los peajes recuerdan su dominio sobre los cruces.',
  ObsidianColossus:'El mandato de los canteros sigue grabado en el pecho. Las grietas del puño se iluminan al golpear.',
  VenomHydra:'Los tres cuellos se iluminan entre raíces y vainas de esporas al convocar al enjambre.',
  MagmaEmperor:'Una corona con respiraderos de horno, una coraza de escoria y una maza agrietada identifican al antiguo guardián.',
  EclipseSovereign:'El halo incompleto rodea el yelmo. El cetro conserva un fragmento de maná entre dos puntas.',
  Pato:'Gorra de barquero, aro de flotación y silbato de latón para imitar la señal del muelle.',
  Caracol:'La campana de bronce conserva su asa, el badajo y una cenefa de remaches.',
  Anguila:'Tubos de cobre a la espalda y una rueda de compuerta que anuncia su cambio de carril.',
  GlacierFox:'Una bufanda blanca deshilachada, botas de hielo y un gancho corto para las pendientes.',
  FernGecko:'Las hojas cubren la bandolera y el bastón de emboscada.',
  DuneArmadillo:'Lona cruda, cinta de viaje y una pequeña bolsa de provisiones junto al caparazón.'
}
const actors=read('fuentes/reparto.txt').trim().split(/\r?\n/).map((line,index)=>{
  const [id,kind,f,c,tool,element,...action]=line.split(' ')
  const sheet=heroes[index]
  const titles=sheet?[...sheet.matchAll(/^- \*\*[IV]+ · (.*?)\.\*\*/gm)].map(m=>m[1]):[monsters[index-heroes.length]]
  if(!titles[0]||sheet&&titles.length!==4)throw Error(id)
  return {id,kind,fur:parseInt(f,16),cloth:parseInt(c,16),tool,element,action:action.join(' '),
    enemy:!sheet,boss:index>=39&&index<=43,name:sheet?sheet.split(/ · |\r?\n/)[0]:titles[0],titles}
})
if(actors.length!==50) throw Error('Reparto incompleto')
function uint(n){
  const b=Buffer.alloc(4)
  b.writeUInt32BE(n)
  return b
}
function chunk(name,bytes){
  const data=Buffer.concat([Buffer.from(name),bytes])
  return Buffer.concat([uint(bytes.length),data,uint(zlib.crc32(data))])
}
function png(file,rows,scale){
  const width=rows[0].length*64*scale, height=rows.length*64*scale
  const raw=Buffer.alloc((width*4+1)*height)
  let cursor=0
  for(const frames of rows)for(let y=0;y<64*scale;y++){
    cursor++
    for(const frame of frames)for(let x=0;x<64;x++){
      const color=frame[Math.floor(y/scale)*64+x]
      for(let j=0;j<scale;j++){
        if(color)raw.writeUInt32BE(color*256+255,cursor)
        cursor+=4
      }
    }
  }
  const header=Buffer.concat([uint(width),uint(height),Buffer.from([8,6,0,0,0])])
  save(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
    chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]))
}
function archer(file,count){
  const data=execFileSync('ffmpeg',['-v','error','-i','fuentes/arquero/'+file,'-vf','scale=iw/4:64:flags=neighbor','-pix_fmt','rgba','-f','rawvideo','-'])
  return Array.from({length:count},(_,i)=>Uint32Array.from({length:4096},(_,p)=>{
    const offset=(Math.floor(p/64)*64*count+i*64+p%64)*4
    return data[offset+3]?data.readUIntBE(offset,3):0
  }))
}
// El arco del tutorial usa la suelta externa del cliente. La cola de la flecha
// y el plumaje del carcaj acompañan la respiración y el retroceso.
function archerClip(file,clip,n){
  const source=archer(file,clip==='idle'?2:6)
  return Array.from({length:6},(_,i)=>{
    const frame=source[clip==='idle'?(i===1?1:0):i].slice()
    // El primer carcaj se ata con cuerda. Los vigías llevan un cierre de hoja
    // y los arqueros de muralla usan un refuerzo de remaches en el hombro.
    const sew=(x,y,pattern,colors)=>{
      pattern.forEach((row,j)=>[...row].forEach((p,k)=>{
        if(colors[p])frame[(y+j)*64+x+k]=colors[p]
      }))
    }
    const thread={d:0x39201b,b:0x945427,g:0xffca68,w:0xffefd0,v:0x92bd37}
    if(n===0)sew(13,32,['ddgg','ggdd','ddgg'],thread)
    if(n===1)sew(23,32,['..ddg','ddvvg','dvgd.','.dd..'],thread)
    if(n===2)sew(15,32,['dggggd','gbbbbg','gwbbwg','dbbbbd','.dddd.'],thread)
    if(n===3)sew(14,45,['..ggg..','.gdddg.','gggdggg','g.g.g.g'],thread)
    const sway=clip==='idle'?[0,-1,0,1,2,1][i]:[0,0,-1,-2,2,1][i]
    const tipX=14+sway
    const tipY=n>=2?12:17
    const feather=n>=2?0xcd522e:0xffe5b4
    for(let j=0;j<7;j++){
      const x=tipX+Math.round(j*.5)
      const offset=(tipY+j)*64+x
      frame[offset-1]=0x522435
      frame[offset]=feather
      frame[offset+1]=j%2?0xffc170:feather
    }
    if(n===3){
      for(let j=0;j<9;j++){
        const offset=(45+j)*64+10+Math.floor(j/3)
        frame[offset]=0x583822
        frame[offset+1]=0xf3bd58
        frame[offset+2]=0x42522d
      }
    }
    return frame
  })
}
const manifest={celdaPx:[256,256],anclaPx:[116,232],origen:'superior_izquierdo',personajes:[]}
const rows=[]
const reels=[]
for(const actor of actors){
  const dir='exportaciones/'+actor.id
  fs.mkdirSync(dir,{recursive:true})
  const entry={...actor,forms:[]}
  manifest.personajes.push(entry)
  for(const [n,title] of actor.titles.entries()){
    const prefix=actor.id+(n?'_evo'+(n+1):'')
    const description=actor.enemy
      ? enemyStories[monsters.indexOf(title)]+' '+equipment[actor.id.slice(6)]
      : heroes[actors.indexOf(actor)].split('\n').filter(line=>/^- \*\*[IV]+ · /.test(line))[n].split('** ')[1].trim()
    const form={title,description,sprite:dir+'/'+prefix+'.png',clips:{}}
    entry.forms.push(form)
    const frames={}
    const archerUnit=actor.id==='capi_archer'
    for(const clip of actor.enemy?['idle','attack','walk']:['idle','attack']){
      const pace=actor.boss?145:actor.tool==='dash'?75:actor.kind==='snail'?175:actor.kind==='moth'?85:110
      const timing=clip==='idle'?[950,140,400,620,510,580]:clip==='walk'?Array(8).fill(pace):
        archerUnit?[65,65,65,65,120,120]:[87,86,87,87,86,87]
      const filename=prefix+'_'+clip+'.png'
      const strip=archerUnit?archerClip(filename,clip,n):timing.map((_,i)=>draw(actor,n+1,clip,i))
      frames[clip]=strip
      if(new Set(strip.map(frame=>zlib.crc32(frame))).size<2)throw Error(filename)
      png(dir+'/'+filename,[strip],4)
      form.clips[clip]={file:dir+'/'+filename,duracionMs:timing,columnas:timing.length,
        bucle:clip!=='attack',eventos:clip==='attack'?[{cuadro:4,nombre:actor.action}]:
        clip==='idle'?[{cuadro:1,nombre:'parpadeo'}]:[{cuadro:0,nombre:'paso'},{cuadro:4,nombre:'paso'}]}
    }
    png(form.sprite,[[frames.idle[0]]],4)
    const review=[...frames.idle,...frames.attack]
    if(frames.walk)review.push(...frames.walk)
    rows.push(review)
    if(n===0)reels.push(review)
  }
  png(dir+'/poses.png',rows.slice(-entry.forms.length),2)
}
fs.mkdirSync('vistas',{recursive:true})
function sheet(name,frames,columns){
  const grid=[]
  for(let i=0;i<frames.length;i+=columns){
    const row=frames.slice(i,i+columns)
    while(row.length<columns)row.push(new Uint32Array(4096))
    grid.push(row)
  }
  png('vistas/'+name+'.png',grid,3)
}
sheet('heroes',rows.slice(0,124).map(r=>r[0]),8)
sheet('enemigos',rows.slice(124).map(r=>r[0]),5)
sheet('seleccion',reels.map(r=>r[0]),10)
sheet('impacto',actors.map((a,i)=>rows[i<31?i*4+3:i+93][10]),10)
save('manifiesto.json',JSON.stringify(manifest,null,2))
save('galeria.html',read('fuentes/galeria.html').replace('/*REPARTO*/',JSON.stringify(manifest.personajes)))
function preview(name,groups,sequence){
  const frames=[]
  for(const group of groups)for(const index of sequence){
    const image=Buffer.alloc(group.length*4096*4)
    for(let y=0;y<64;y++)for(let j=0;j<group.length;j++)for(let x=0;x<64;x++){
      const color=group[j][index][y*64+x]
      if(color)image.writeUInt32BE(color*256+255,4*((y*group.length+j)*64+x))
    }
    frames.push(image)
  }
  execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',groups[0].length*64+'x64',
    '-framerate','10','-i','-','-filter_complex',
    'scale=iw*3:ih*3:flags=neighbor,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=none',
    '-gifflags','-offsetting-transdiff','-loop','0','vistas/'+name+'.gif'],{input:Buffer.concat(frames)})
}
preview('guardianes',[2,16,21,26,29].map(i=>rows.slice(i*4,i*4+4)),[0,1,2,3,4,5,6,7,8,9,10,11,0,0,0])
preview('jefes',[reels.slice(39,44)],[12,13,14,15,16,17,18,19,0,1,0,6,7,8,9,10,11,0])
const comparison=[]
for(let j=0;j<actors.length;j+=2){
  const row=[]
  for(const index of [j,j+1]){
    const poses=rows[index<31?index*4+3:index+93]
    row.push(...poses.slice(6,12).map(frame=>frame.map(c=>c||0xfae7c8)))
  }
  comparison.push(row)
}
png('vistas/acciones.png',comparison,1)
const costumes=rows.slice(0,124).map(r=>r[0].map(c=>c||0xfae7c8))
while(costumes.length%8)costumes.push(new Uint32Array(4096).fill(0xfae7c8))
const grid=[]
for(let j=0;j<costumes.length;j+=8)grid.push(costumes.slice(j,j+8))
png('vistas/revision.png',grid,2)
preview('acciones',[reels.slice(4,9),reels.slice(15,20),reels.slice(31,36),reels.slice(39,44)],
  [0,1,2,3,4,5,6,7,8,9,10,11,0,0,0])
const enemies=reels.slice(heroes.length)
const bestiary=enemies.map(poses=>[0,1,13,15,17,19,8,9,10,11].map(index=>
  poses[index].map(color=>color||0xffebd0)))
png('vistas/bestiario.png',bestiary,2)
png('vistas/muestra_bestiario.png',bestiary,1)
const foes=manifest.personajes.filter(a=>a.enemy)
save('bestiario.json',JSON.stringify({...manifest,personajes:foes},null,2))
save('bestiario.html',read('fuentes/galeria.html').replace('/*REPARTO*/',JSON.stringify(foes)))
const emptyPose=enemies[0].map(()=>new Uint32Array(4096))
const patrols=[enemies.slice(0,4),enemies.slice(4,8),enemies.slice(13,16).concat([emptyPose]),
  enemies.slice(16,19).concat([emptyPose])]
preview('incursiones',patrols,[0,0,1,2,3,4,5,12,13,14,15,16,17,18,19,6,7,8,9,10,11,0])
console.log(actors.length,rows.length)
