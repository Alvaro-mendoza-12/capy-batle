// Ejecutar con Node.js y FFmpeg desde la carpeta del lote.
const {execFileSync} = require('node:child_process')
const ffmpeg = args => execFileSync('ffmpeg', ['-loglevel','error','-y', ...args], {maxBuffer: 10000000})
const size = 64
const blank = () => Array.from({length:size}, () => Array(size).fill(0))
const ink = 0x301912
function readForm(left) {
  const data = ffmpeg(['-i','fuentes/formas.png','-vf',
    'crop=540:540:'+left+':80,scale=54:54:flags=neighbor','-pix_fmt','rgba','-f','rawvideo','-'])
  const pixels = blank()
  for (let y=0; y<54; y++) {
    for (let x=0; x<54; x++) {
      const offset = (y*54+x)*4
      if (data[offset+3] >= 128) pixels[y][x] = data.readUIntBE(offset,3)
    }
  }
  return pixels
}
function blit(target,source,dx,dy,include=()=>true) {
  source.forEach((row,y)=>row.forEach((color,x)=>{
    if(color && include(x,y)) target[y+dy][x+dx]=color
  }))
}
function line(canvas,color,...points) {
  for(let i=1; i<points.length; i++) {
    const [x,y]=points[i-1]
    const [endX,endY]=points[i]
    const steps=Math.max(1,Math.abs(endX-x),Math.abs(endY-y))
    for(let step=0;step<=steps;step++) {
      canvas[Math.round(y+(endY-y)*step/steps)][Math.round(x+(endX-x)*step/steps)] = color
    }
  }
}
function stamp(canvas,left,top,rows) {
  const palette={'#':ink,b:0x8c4825,o:0xc66c34,O:0xf2994a,w:0xe6ba82,W:0xffe7c3,
    g:0x858329,G:0xc7be4d,Y:0xf6dc71,a:0xc58942}
  rows.forEach((row,y)=>[...row].forEach((code,x)=>{
    if(palette[code]) canvas[top+y][left+x]=palette[code]
  }))
}
const forms=[10,548,1088,1628].map(readForm)
function pose({lift=0,draw=0,reach=0,flex=0,blink=false,release=false,lean=0},stage=1) {
  const base=forms[stage-1]
  const muzzle=[0,38,38,36,36][stage]
  const frame=blank()
  // Fixed feet, separate head, shirt and quiver.
  blit(frame,base,0,0,(x,y)=>y>=39 && x<=(stage===4 && y>=44?35:33))
  blit(frame,base,lean,0,(x,y)=>y<31 && x<=(y<24?muzzle:34))
  blit(frame,base,0,0,(x,y)=>y>=31 && y<=39 && x<14)
  for(let y=31;y<=39;y++) line(frame,0xffe5bc,[14,y],[33,y])
  stamp(frame,15,31,['wwwwwww###wwwwwww#','WWWWWWw#g#wwwwwwb#','WWWWWWww#wwwwwbbbw','WWWWWwwwwwwwbbbwww','WWWWwwwwwwbbbwwwww','wwwWWWWWbbbwwwwwWW','wwwwWWbbbwwwwWWWWW','wwwwwbbwwwwwwwwwww'])
  line(frame,ink,[33,31],[33,39])
  line(frame,0xb68053,[15,38],[31,38])
  line(frame,ink,[15,39],[32,39])
  if(stage>1){
    // Continue the cloak behind the drawing arm as it lifts.
    const cloth=[0,0,0x808135,0x4b5141,0x34422a][stage]
    for(let y=31;y<40;y++){
      line(frame,cloth,[13,y],[19,y])
      line(frame,ink,[19,y],[19,y])
      if(stage===4) frame[y][15]=0xe5a846
    }
    blit(frame,base,0,0,(x,y)=>y>=30 && y<=32 && x<30)
  }
  if(blink){
    const eye=stage>=3?20:22
    for(let y=13;y<=16;y++) line(frame,0xec944c,[eye,y],[eye+5,y])
    line(frame,ink,[eye,15],[eye+1,16],[eye+4,16],[eye+5,15])
  }
  const grip=42+reach
  const height=33-lift
  const nock=26-draw
  const upper=[grip-2-flex,height-15]
  const lower=[grip-5-flex,height+15]
  const stringX=release?grip-4:nock
  line(frame,ink,upper,[stringX,height],lower)
  // Keep the string behind the muzzle.
  blit(frame,base,lean,0,(x,y)=>x<=muzzle && y<24 && x>=(stage>1?28:25))
  // Bow limbs bend towards the archer during the draw.
  const limb=[upper,[grip+2,height-8],[grip,height+6],[grip-1,height+11],lower]
  for(const dx of [-2,-1,0,1,2]) {
    line(frame,[ink,0x77722c,0xc2b63c,0xe7d74d,ink][dx+2],...limb.map(([x,y])=>[x+dx,y]))
  }
  stamp(frame,upper[0]-2,upper[1]-4,['.####.','#GYYG#','#YG##.','#Gg#..'])
  stamp(frame,lower[0]-2,lower[1],['#Gg#.','#G#..','.##..'])
  stamp(frame,grip+3,height-10,['...###','..#YG#','.#Gg#.','####..'])
  stamp(frame,grip-1,height-8,['######','#YGGg#','######'])
  stamp(frame,grip,height+8,['...###','..#YG#','.#Gg#.','####..'])
  if(stage>=3){
    const wood=stage===3?'#bbb#':'#aoa#'
    stamp(frame,grip-2,height-5,['.#####','.#YYa#',wood,'#bYb#',wood,wood,wood,wood,wood,wood,'#bYb#',wood,'#YYa#','#####'])
  }
  // Forward sleeve and bow hand.
  for(let y=0;y<7;y++) line(frame,y===0||y===6?ink:0xffe5bc,[30,32+y],[grip-5,height+y])
  stamp(frame,grip-8,height,['.######.','#w#OOoo#','#W#OOob#','#W#OOob#','#w#Oob#.','.######.'])
  if(!release){
    for(let i=-1;i<=1;i++)line(frame,i===0?0xffbf50:ink,[nock,height+i],[nock+24,height+i])
    stamp(frame,nock+23,height-2,['##...','#W##.','#WWw#','#w##.','##...'])
  }
  // Rear paw follows the string, then recoils next to the cheek.
  const hand=release?nock-2:nock
  if(stage===2){
    stamp(frame,hand-11,height-1,['...######....','..#WWbobb##..','.#WWb#obbbb#.','#WWwb#obbobb#','#WWwb#obbbb#.','#wwbb#bbbb#..','.#########...'])
  }else{
  stamp(frame,hand-11,height-1,['...######....','..#WWWwww##..','.#WWw#OOOOo#.','#WWw#OOOOOob#','#WWw#OOOOob#.', '#wwb#OOoob#..','.#########...'])
  }
  const output=blank()
  blit(output,frame,6,5)
  return output
}
function clipsFor(stage){
  const idle=[{}, {blink:true,lift:1}]
  const attack=[
    {lift:1},{lift:3,draw:1,reach:1},
    {lift:4,draw:3,reach:2,flex:1},{lift:5,draw:4,reach:2,flex:2},
    {lift:5,draw:4,reach:3,release:true,lean:-1},
    {lift:2,draw:1,release:true}
  ]
  return {idle:idle.map(key=>pose(key,stage)),attack:attack.map(key=>pose(key,stage))}
}
const {idle,attack}=clipsFor(1)
function rgba(frames) {
  const data=Buffer.alloc(frames.length*size*size*4)
  let offset=0
  for(let y=0;y<size;y++) for(const frame of frames) for(const color of frame[y]){
    if(color) data.writeUInt32BE(color*256+255,offset)
    offset+=4
  }
  return data
}
function exportStrip(path,frames,scale=4) {
  const width=size*frames.length
  const data=rgba(frames)
  execFileSync('ffmpeg',['-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',width+'x64','-i','-',
    '-vf','scale=iw*'+scale+':ih*'+scale+':flags=neighbor','-frames:v','1',path],{input:data})
}
const sprites=forms.map((source,i)=>{
  const frame=blank()
  blit(frame,source,6,5)
  return i===0?idle[0]:frame
})
sprites.forEach((sprite,i)=>exportStrip('exportaciones/capi_archer'+(i?'_evo'+(i+1):'')+'.png',[sprite]))
exportStrip('exportaciones/capi_archer_idle.png',idle)
exportStrip('exportaciones/capi_archer_attack.png',attack)
exportStrip('vistas/formas.png',sprites)
exportStrip('vistas/disparo.png',attack,3)

// Previews use 10 ms ticks. Alternate backgrounds for checking the silhouette.
const {writeFileSync} = require('node:fs')
function preview(name, sequence) {
  const frames = []
  for(const background of [0xffedcf,0x203449]){
    for(const [sprite,ticks] of sequence){
      const solid=sprite.map(row=>row.map(pixel=>pixel || background))
      frames.push(...Array(ticks).fill(rgba([solid])))
    }
  }
  execFileSync('ffmpeg',['-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','64x64','-framerate','100','-i','-',
    '-filter_complex','mpdecimate=hi=1:lo=1:frac=0,scale=320:320:flags=neighbor,split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=none',
    '-fps_mode','vfr','-loop','0','-final_delay',String(sequence.at(-1)[1]),'vistas/'+name+'.gif'],{input:Buffer.concat(frames)})
}
const shot=attack.map((sprite,i)=>[sprite,[7,6,7,6,12,12][i]])
preview('reposo',[[idle[0],306],[idle[1],14]])
preview('disparo',[[idle[0],45],...shot,[idle[0],25]])
preview('tutorial',[[idle[0],95],[idle[1],14],[idle[0],30],...shot,[idle[0],30],...shot,[idle[0],50]])
const manifest={
  personaje:'capi_archer',estado:'propuesta',celdaPx:[256,256],filas:1,
  origen:'superior_izquierdo',anclaPx:[116,232],escala:4,
  sprites:['capi_archer','capi_archer_evo2','capi_archer_evo3','capi_archer_evo4'],
  clips:[
    {id:'capi_archer_idle',columnas:2,bucle:true,secuencia:[0,1],duracionMs:[3060,140],eventos:[{cuadro:1,nombre:'parpadeo'}]},
    {id:'capi_archer_attack',columnas:6,bucle:false,secuencia:[0,1,2,3,4,5],duracionMs:[65,65,65,65,120,120],
      eventos:[{cuadro:0,nombre:'preparar'},{cuadro:3,nombre:'tension_maxima'},{cuadro:4,nombre:'soltar_flecha_externa'},{cuadro:5,nombre:'recuperar'}]}
  ]
}
const evolutions=[2,3,4].map(clipsFor)
const templates=manifest.clips.slice()
for(const [index,clips] of evolutions.entries()){
  const prefix=manifest.sprites[index+1]
  for(const [i,action] of ['idle','attack'].entries()){
    const id=prefix+'_'+action
    exportStrip('exportaciones/'+id+'.png',clips[action])
    manifest.clips.push({...templates[i],id})
  }
}

// Each preview row uses the same key poses as the exported PNG strips.
const rows=evolutions.map(clip=>[...clip.idle,...clip.attack])
const contact=Buffer.concat(rows.map(rgba))
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','512x192','-i','-',
  '-vf','scale=1536:576:flags=neighbor','-frames:v','1','vistas/evoluciones.png'],{input:contact})
function transparentPreview(name,sequence){
  const frames=[]
  for(const [index,ticks] of sequence){
    const row=rgba(rows.map(row=>row[index]))
    frames.push(...Array(ticks).fill(row))
  }
  execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-s','192x64',
    '-framerate','100','-i','-','-filter_complex',
    'mpdecimate=hi=1:lo=1:frac=0,scale=768:256:flags=neighbor,split[a][b];[a]palettegen=reserve_transparent=1[p];[b][p]paletteuse=dither=none',
    '-fps_mode','vfr','-gifflags','-offsetting-transdiff','-loop','0','-final_delay',String(sequence.at(-1)[1]),
    'vistas/'+name+'.gif'],{input:Buffer.concat(frames)})
}
const drawCycle=[[2,7],[3,6],[4,7],[5,6],[6,12],[7,12]]
transparentPreview('reposo_evoluciones',[[0,306],[1,14]])
transparentPreview('disparo_evoluciones',[[0,50],...drawCycle])
transparentPreview('evoluciones',[[0,75],[1,14],[0,35],...drawCycle,[0,35],...drawCycle])
writeFileSync('manifiesto.json',JSON.stringify(manifest,null,2)+'\n')
