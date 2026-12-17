const fs=require('node:fs'), z=require('node:zlib'), crypto=require('node:crypto')
process.chdir(__dirname+'/..')
const root='../../../unity_project/Assets/_Project/Resources/', folder='Flight/Oscar'
const target=root+folder
fs.mkdirSync(target,{recursive:true})
function meta(path,template){
 const file=root+path+'.meta'
 const guid=fs.existsSync(file)?fs.readFileSync(file,'utf8').match(/guid: (\w+)/)[1]:
   crypto.createHash('md5').update('capy/'+path).digest('hex')
 fs.writeFileSync(file,fs.readFileSync(root+template+'.meta','utf8').replace(/guid: \w+/,'guid: '+guid)
 .replace(/[ \t]+(?=\r?$)/gm,'').replace(/overridden: 1/g,'overridden: 0').replace(/filterMode: \d/g,'filterMode: 0').replace(/textureCompression: \d/g,'textureCompression: 0'))
}
meta(folder,'Flight')
function int(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(tag,data){
 const body=Buffer.concat([Buffer.from(tag),data])
 return Buffer.concat([int(data.length),body,int(z.crc32(body))])
}
const files=new Set()
function exportStrip(file,key,count){
 const b=fs.readFileSync(file), w=count*64
 if(b.readUInt32BE(16)!==w*4||b.readUInt32BE(20)!==256||b[25]!==6)throw Error(file)
 const raw=z.inflateSync(b.subarray(41,41+b.readUInt32BE(33)))
 const pixels=Buffer.alloc((w*4+1)*64)
 for(let y=0;y<256;y++){
   let i=y*(16*w+1)
   if(raw[i++]!==0)throw Error(file)
   for(let x=0;x<w*4;x++,i+=4){
     const j=(y>>2)*(4*w+1)+1+(x>>2)*4
     if(!(x%4||y%4))pixels.writeUInt32BE(raw.readUInt32BE(i),j)
     else if(raw.readUInt32BE(i)!==pixels.readUInt32BE(j))throw Error('Escala '+file)
   }
 }
 if(files.has(key))throw Error(key)
 files.add(key)
 const header=Buffer.concat([int(w),int(64),b.subarray(24,29)])
 fs.writeFileSync(target+'/'+key+'.png',Buffer.concat([b.subarray(0,8),chunk('IHDR',header),
   chunk('IDAT',z.deflateSync(pixels)),chunk('IEND',Buffer.alloc(0))]))
 meta(folder+'/'+key+'.png','CapyV2/Anims/capi_archer_idle.png')
}
const actors=JSON.parse(fs.readFileSync('manifiesto.json')).personajes
for(const a of actors) a.forms.forEach((f,i)=>{
 const stem=a.id+(i?'_evo'+(i+1):'')
 exportStrip(f.sprite,stem,1)
 for(const [clip,c] of Object.entries(f.clips))exportStrip(c.file,stem+'_'+clip,c.columnas)
})
const index=actors.map(a=>({id:a.id,name:a.name,action:a.action,titles:a.forms.map(f=>f.title),
 walkMs:a.forms[0].clips.walk?.duracionMs[0]||0}))
fs.writeFileSync(target+'/Elenco.json',JSON.stringify({actors:index},null,2)+'\n')
meta(folder+'/Elenco.json','CapyData/units_catalog.json')
console.log(files.size,'texturas')
