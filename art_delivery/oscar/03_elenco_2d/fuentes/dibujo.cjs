const invader=require('./invasores.cjs')
const equip=require('./oficios.cjs')
const poses=require('./acciones.cjs')
const effect=require('./efectos.cjs')
// Rig de píxeles. Las coordenadas representan una celda de 64 × 64.
const ink=0x2d1c29, cream=0xffeac0, gold=0xffbf4b, leather=0x935034
const magic={hoja:0xa8e74c,fuego:0xff6524,hielo:0x8ceafa,viento:0x53f2ae,
  mana:0x64e2dd,agua:0x46c5ff,luz:0xffdc53,cura:0x69ed99,rayo:0xffde4e,
  roca:0xce9460,cristal:0xf987be,sombra:0xb376ff,barro:0xbe7f45}
function tint(c,amount){
  return [16,8,0].reduce((v,b)=>v+(Math.max(0,Math.min(255,((c>>b)&255)+amount))<<b),0)
}
module.exports=function draw(actor,stage,clip,i){
  const {kind,fur,tool,element,boss,enemy}=actor
  const cloth=tint(actor.cloth,[0,0,18,-12,-32][stage])
  const is=(...names)=>names.includes(kind)
  const cast=(...names)=>names.includes(tool)
  const glow=magic[element], shade=tint(fur,-48), light=tint(fur,32)
  const trim=stage>=3||boss?gold:tint(cloth,53)
  const pixels=new Uint32Array(4096)
  function dot(x,y,color){
    if(x<1||x>62||y<1||y>62) throw Error([actor.id,stage,clip,i,x,y].join(' '))
    pixels[y*64+x]=color
  }
  function oval(x,y,w,h,c){
    for(let j=-h;j<=h;j++){
      const span=Math.round(w*Math.sqrt(1-j*j/((h+.18)**2)))
      for(let k=-span;k<=span;k++) dot(x+k,y+j,c)
    }
  }
  function line(x,y,u,v,c,r=0){
    const length=Math.max(1,Math.abs(u-x),Math.abs(v-y))
    for(let j=0;j<=length;j++){
      oval(Math.round(x+(u-x)*j/length),Math.round(y+(v-y)*j/length),r,r,c)
    }
  }
  function ball(x,y,w,h,c){
    oval(x,y,w+1,h+1,ink)
    oval(x,y,w,h,tint(c,-42))
    oval(x,y-1,w,Math.max(1,h-1),c)
    if(w>3)line(x-w+2,y-h+1,x-1,y-h+1,tint(c,30))
  }
  function rod(x,y,u,v,c,r=1){
    line(x,y,u,v,ink,r+1)
    line(x,y,u,v,c,r)
  }
  function gem(x,y,c,r=3){
    for(let j=-r;j<=r;j++){
      const width=r-Math.abs(j)
      line(x-width-1,y+j,x+width+1,y+j,ink)
      line(x-width,y+j,x+width,y+j,j>0?tint(c,-50):c)
    }
    dot(x,y-1,cream)
  }
  const walking=clip==='walk', acting=clip==='attack', blink=clip==='idle'&&i===1
  const key=acting?i:0
  const [swing,rise,wristX,wristY]=key?poses[actor.id][key-1]:[0,0,41,42]
  const strike=key===4, active=key===3||strike
  const flying=is('moth')
  const sliding=is('eel','snail')
  const sprint=cast('dash')
  const stride=boss||is('turtle')?2:sprint?5:3
  const step=walking&&!flying&&!sliding?Math.round(stride*Math.sin(i*Math.PI/4)):0
  const breath=clip==='idle'?[0,1,0,-1,-1,0][i]:0
  const gait=flying?[0,-2,-3,-2,0,1,2,1]:sliding?[0,0,1,1,0,0,-1,-1]:
    sprint?[0,-1,-3,-1,0,-1,-3,-1]:boss?[1,0,-1,0,1,0,-1,0]:[0,-1,-2,-1,0,-1,-2,-1]
  const bob=walking?gait[i]:breath+rise
  const x=28+swing+(walking?Math.round((sliding?2:1)*Math.sin(i*Math.PI/4)):0), y=26+bob-(boss?2:0)+(cast('shell')&&active?5:0)
  const airborne=is('bird','heron','moth','owl')
  const heavy=is('golem','bison','demon','shade','croc')
  const size=heavy?14:11
  const flutter=walking?(flying?gait[i]:step):acting?swing:[1,-2,0,1,2,1][i]
  // Tail and back silhouettes
  if(is('red','coati','fox','raccoon','lizard','newt','otter','eel','croc')){
    rod(x-6,y+20,x-16,y+20,shade,3)
    rod(x-16,y+20,x-19,y+11,fur,3)
    rod(x-19,y+11,x-17,y+7,is('fox','red')?cream:light,2)
    if(is('red','coati','raccoon')) for(const n of [12,16])line(x-21,y+n,x-16,y+n-1,ink,1)
  }
  if(airborne)for(const side of [-1,1]){
    const reach=x+side*19
    for(let j=0;j<3;j++)rod(x+side*6,y+13,reach-side*j*2,y+3+5*j+flutter*2,tint(cloth,65-j*24),2)
  }
  if(is('snail','turtle','armadillo','hedgehog')){
    const shell=is('snail')?gold:is('hedgehog')?0x673b32:shade
    ball(x-10,y+13,10,12,shell)
    for(let j=0;j<4;j++)rod(x-17+j,y+6+j*4,x-11+j,y+4+j*4,tint(shell,28))
  }
  if(!airborne)ball(28,48,9,4,leather)
  for(const side of [-1,1]){
    const foot=28+side*7+side*step
    const ground=55-(flying?bob*-1:0)-(is('bison')&&side===1&&acting?[0,2,5,7,0,0][key]:0)-(walking&&side*step>0?2:0)-(airborne?3:0)
    rod(28+side*6,47,foot,ground,shade,2)
    ball(foot,ground,4,2,shade)
    line(foot+1,ground+1,foot+1,ground+2,ink)
  }
  if(sliding){
    rod(x-11,54,x+11,54,shade,3)
    for(let j=0;j<4;j++)oval(x-9+6*j,54+Math.round(Math.sin(i+j)),3,2,fur)
  }
  ball(x,y+15,size,10,cloth)
  line(x-8,y+19,x+8,y+19,ink,2)
  line(x-8,y+19,x+8,y+19,leather,1)
  gem(x+3,y+19,trim,2)
  // Species-specific head, ears and markings
  function head(cx,cy,r){
    ball(cx,cy,r,r-2,fur)
    ball(cx+Math.floor(r/2),cy+2,r-3,4,light)
    oval(cx+r-1,cy,2,1,ink)
    oval(cx+1,cy-2,1,2,ink)
  }
  if(is('hydra')){
    for(const side of [-1,1]){
      rod(x+side*6,y+16,x+side*16,y-7+side*flutter,shade,3)
      head(x+side*16,y-7+side*flutter,7)
    }
  }

  if(is('sheep','bison','hedgehog'))for(let j=0;j<8;j++)
    ball(x+Math.round(11*Math.cos(j*.785)),y+Math.round(9*Math.sin(j*.785)),4,4,is('sheep')?cream:shade)
  if(is('lizard','newt','croc','eel'))for(let j=0;j<5;j++)gem(x-12+j*4,y-5-(j%3),is('croc')?shade:cloth,4)
  for(const s of [-1,1]){
    const ear=x+s*8
    if(is('fox','red','lynx','raccoon','hare','badger','owl','coati')){
      const length=is('hare')?18:is('fox')?15:11
      const tip=ear+s*(is('hare')?2:5)
      for(let j=0;j<5;j++)line(ear-4+j*2,y-5,tip,y-length,ink,1)
      for(let j=-3;j<=3;j++)line(ear+j,y-5,tip,y-length+2,fur)
      line(ear,y-5,tip-s,y-length+4,0xad5b48,1)
      if(is('lynx'))line(tip,y-length,tip+s*2,y-length-3,ink,1)
    }else if(is('bison','demon')){
      rod(ear,y-4,ear+s*8,y-7,cream,2)
      rod(ear+s*8,y-7,ear+s*9,y-13,cream)
    }else if(is('axolotl')){
      for(const n of [-1,0,1])rod(ear,y-1,ear+s*9,y+n*6,0xed577b)
    }else if(is('snail','moth')){
      rod(ear,y-4,ear+s*4,y-14,shade,0)
      ball(ear+s*4,y-14,2,2,trim)
    }else if(is('capy','otter','panda','armadillo','sheep')){
      ball(ear,y-8,3,3,is('panda')?ink:fur)
      oval(ear,y-9,1,1,shade)
    }
  }
  ball(x,y,size+1,10,fur)
  if(is('golem','demon','shade')){
    for(let j=-8;j<=8;j+=8)rod(x+j,y-8,x+j,y-4,shade,3)
    line(x-10,y-1,x+10,y-1,ink,3)
    gem(x,y-6,glow,2)
  }
  if(is('sheep'))for(let n=-2;n<=2;n++)ball(x+n*4,y-7,3,3,cream)
  if(is('raccoon','badger','red','panda','owl')){
    for(const offset of [-4,7])oval(x+offset,y-1,5,5,is('owl','red')?cream:ink)
    if(!is('owl'))line(x+1,y-7,x+1,y+2,cream,1)
  }
  const beak=is('bird','heron','duck','owl')
  if(beak){
    rod(x+6,y+3,x+(is('owl')?10:is('duck')?16:19),y+3,gold,is('duck')?2:1)
  }else if(!is('golem','demon','shade')){
    const long=is('coati','croc','capy','bison','otter')
    const nose=x+(long?8:5)
    ball(nose,y+4,long?7:5,4,is('capy','croc','bison')?tint(fur,-22):cream)
    oval(nose+2,y+2,2,1,ink)
    if(active && cast('roar'))ball(nose+2,y+6,3,3,0xb03946)
    else line(nose,y+6,nose+3,y+6,ink)
  }
  const eye=is('golem','shade','demon')?glow:ink
  for(const ex of [-3,8]){
    if(blink)line(x+ex-2,y-2,x+ex+1,y-2,ink)
    else{
      oval(x+ex,y-2,2,2,eye)
      dot(x+ex+1,y-3,0xfff9df)
    }
    if(enemy)line(x+ex-2,y-5,x+ex+1,y-4,ink)
  }
  line(x-8,y+2,x-6,y+2,enemy?shade:0xe27a56,1)
  // Stage-specific dress and insignia
  rod(x-9,y+8,x+5,y+11,cloth,2)
  const dress=enemy?invader:equip
  const weapon=dress({actor,stage,x,y,flutter,cloth,glow,ink,cream,gold,leather,
    ball,line,rod,oval,gem,dot,tint,key})
  // Weapon position follows the wrist, from anticipation to release.
  const smash=cast('hammer','club','fist','stomp','shield')
  const throwItem=cast('fruit','fire','bottle','shard','fan','jar')
  const rest=clip==='idle'?[0,0,1,1,0,-1][i]:0
  const handX=wristX+rest+(stage>=3&&key===2?-2:0)
  const handY=wristY+(stage===4&&key===3?-2:0)+(acting?0:bob)+(walking?-step:0)
  const tipX=Math.max(cast('hammer','club','paddle')?37:44, handX+[2,-1,-3,2,6,4][key])
  const tipY=handY-((smash||cast('paddle'))&&strike?0:11)
  rod(x+4,y+14,handX,handY,cloth,2)
  if(enemy){
    weapon(handX,handY,tipX,tipY,key)
  }else if(cast('star','spiral','chime','bell','fork','lamp','leaf','spear','paddle','hammer','club','banner','crystal','compass','sling')){
    rod(handX-1,handY+6,tipX,tipY,leather)
    if(cast('hammer','club','paddle')){
      rod(tipX-4,tipY,tipX+4,tipY,cast('paddle')?leather:0x8e92a3,3)
      gem(tipX,tipY,glow,2)
    }else if(cast('banner')){
      for(let n=0;n<9;n++)line(tipX+1,tipY+n,tipX+8,tipY+n+flutter,n===0?gold:cloth)
    }else if(cast('bell','chime','lamp')){
      ball(tipX,tipY,3,4,cast('lamp')?glow:gold)
      rod(tipX-4,tipY+3,tipX+4,tipY+3,gold,0)
      if(stage>=3||cast('chime'))rod(tipX-4,tipY-4,tipX+4,tipY-4,trim,0)
      if(cast('lamp')&&stage>=2)for(const dx of [-2,2])line(tipX+dx,tipY-3,tipX+dx,tipY+2,leather)
      if(cast('chime'))for(const dx of [-5,5])gem(tipX+dx,tipY-1,gold,2)
    }else if(cast('leaf','fork','sling')){
      for(const side of [-1,1])rod(tipX,tipY+3,tipX+side*4,tipY-3,cast('sling')?leather:glow)
    }else{
      if(cast('star','compass','spiral'))ball(tipX,tipY,5,5,trim)
      gem(tipX,tipY,glow,4)
      if(cast('star')&&stage>=3)for(const s of [-1,1])line(tipX-4,tipY-4*s,tipX+4,tipY+4*s,cream)
      if(cast('compass'))line(tipX-3,tipY+3,tipX+3,tipY-3,ink)
      if(cast('spear'))line(tipX,tipY,tipX+2,tipY-7,gold,1)
    }
  }else if(cast('crossbow')){
    rod(handX-7,handY,handX+7,handY,leather)
    rod(handX+3,handY-7,handX+3,handY+7,trim)
    if(key<4)line(handX-2,handY-1,handX+11,handY-1,cream)
  }else if(cast('mail')){
    for(let n=0;n<8;n++)line(handX-5,handY-7+n,handX+5,handY-7+n,n===0?ink:cream)
    gem(handX,handY-4,0xd84935,2)
  }else if(cast('shield','fist','shell')){
    ball(handX,handY-3,6,7,shade)
    gem(handX,handY-3,trim,3)
  }else if(!cast('roar','dash','stomp')&&!(throwItem&&strike)){
    ball(handX,handY-6,4,4,glow)
    if(cast('jar','bottle'))rod(handX-2,handY-11,handX+2,handY-11,leather)
    if(cast('fire','fruit'))gem(handX+1,handY-11,cast('fire')?gold:0x89bd44,2)
    if(cast('fan'))for(let dx=-1;dx<=1;dx++)rod(handX,handY-5,handX+dx*5,handY-12,cloth)
  }
  if(!enemy)weapon(handX,handY,tipX,tipY,key)
  ball(handX,handY,3,2,fur)
  rod(x-8,y+12,x-4+swing,y+17-rest,cloth,2)
  ball(x-4+swing,y+17-rest,3,2,fur)
  // Un pulso de luz en el foco y un gesto breve de la pata libre.
  if(!enemy&&clip==='idle'&&i>=3){
    const pulse=i===4?2:1
    if(cast('star','spiral','lamp','crystal','compass','fork','leaf','bell','chime')){
      line(tipX+2-pulse,tipY-3,tipX+2+pulse,tipY-3,cream)
      line(tipX+2,tipY-3-pulse,tipX+2,tipY-3+pulse,cream)
    }else if(cast('fruit','shard','fire','spark','jar','bottle','prism')){
      gem(handX+4,handY-10-pulse,glow,pulse)
    }else if(cast('fist','shield','hammer','club','spear','crossbow')){
      line(handX-3,handY-4,handX-3+pulse,handY-4-pulse,cream)
    }
  }
  effect({id:actor.id,k:key,stage,x,y,hx:handX,hy:handY,tx:tipX,ty:tipY,glow,ink,cream,gold,ball,oval,line,gem,dot,pixels})
  return pixels
}
