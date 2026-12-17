// Cada traje se compone sobre el torso. El arma sigue la muñeca en la segunda pasada.
const bronze=0xc98338, straw=0xe5c17d, steel=0x8ea0ae, stone=0x666078
const reed=0x8fab42, ember=0xfc582c, plum=0x663886, aqua=0x63dada
module.exports=function invader({actor,x,y,flutter,cloth,glow,ink,cream,gold,leather,
  ball,line,rod,oval,gem,dot,tint,key}){
  const back=x-14
  const casting=key===3||key===4
  function plate(cx,cy,w,h,c){
    for(let j=-h;j<=h;j++){
      const edge=w-(Math.abs(j)===h?1:0)
      line(cx-edge,cy+j,cx+edge,cy+j,ink)
      if(Math.abs(j)<h)line(cx-edge+1,cy+j,cx+edge-1,cy+j,
        j===1-h?tint(c,42):j===h-1?tint(c,-35):c)
    }
  }
  function ring(cx,cy,w,h,c,from=0,to=360){
    for(let a=from;a<=to;a+=3){
      const rad=a*Math.PI/180
      dot(cx+Math.round(w*Math.cos(rad)),cy+Math.round(h*Math.sin(rad)),c)
    }
  }
  function scarf(c,frayed){
    for(let j=0;j<4;j++){
      const end=x-22+(frayed?j%2*3:0)
      rod(x-7,y+9+j,end,y+4+j+flutter,c,0)
    }
    rod(x-9,y+8,x+5,y+11,c,2)
    line(x-8,y+7,x+5,y+10,tint(c,30))
  }
  function strap(c){
    rod(x-8,y+9,x+6,y+19,c,1)
    gem(x+1,y+15,bronze,1)
  }
  function leaves(cx,cy){
    rod(cx,cy,cx-3,cy-9,reed,0)
    for(let j=0;j<3;j++)for(const d of [-1,1])
      rod(cx-j,cy-2*j,cx-j+d*(5-j),cy-3-j*2,d<0?0x43834c:reed,0)
  }
  function satchel(cx,cy,c){
    ball(cx,cy,4,4,c)
    rod(cx-4,cy-2,cx+4,cy-2,tint(c,28),0)
    dot(cx,cy,gold)
  }
  function fissure(cx,cy,c){
    line(cx-2,cy-4,cx+1,cy-1,c)
    line(cx+1,cy-1,cx-1,cy+1,c)
    line(cx-1,cy+1,cx+2,cy+4,c)
  }
  switch(actor.id){
    case 'enemy_Bandit':
      rod(x-9,y-7,x+9,y-8,cloth,1)
      rod(x-9,y-7,back-4,y-4+flutter,cloth)
      strap(leather)
      ball(back,y+12,6,8,0xb67646)
      rod(back-4,y+4,back+1,y,straw,2)
      rod(back-4,y+5,back+2,y+6,leather,0)
      ring(x-6,y+19,4,4,straw)
      line(x-9,y+18,x-12,y+24,straw)
      return (u,v,a,b)=>{
        rod(u,v,a,b,leather)
        rod(a,b,a+3,b-5,0xad6536,3)
        rod(a-2,b-1,a+4,b+1,steel,0)
      }
    case 'enemy_Scout':
      scarf(0xe34336,false)
      satchel(back,y+15,leather)
      plate(back,y+12,3,2,straw)
      for(const d of [-7,7])line(28+d-2,52,28+d+2,52,straw)
      return (u,v)=>{
        rod(u-4,v-2,u,v-3,leather)
        line(u-4,v-2,u-1,v-3,gold)
      }
    case 'enemy_Tank':
      for(let j=0;j<3;j++){
        const cx=back-1+j,cy=y+4+j*6
        plate(cx,cy,6,4,stone)
        for(const d of [-4,4])dot(cx+d,cy,cream)
      }
      rod(x-9,y+9,x+3,y+14,leather,2)
      plate(x-7,y+10,4,3,steel)
      return (u,v)=>{
        plate(u+5,v-3,6,10,stone)
        for(const j of [-8,-2,4])rod(u+1,v+j,u+9,v+j,steel,0)
        gem(u+6,v-4,glow,2)
      }
    case 'enemy_Moth':
      for(const d of [-1,1]){
        const cx=x+d*17,cy=y+3+flutter*2
        ball(cx,cy,6,9,plum)
        oval(cx,cy-2,5,5,0xbc84de)
        gem(cx,cy-2,glow,3)
        for(let j=0;j<3;j++)dot(cx+d*(j-1)*2,cy+5-j%2,cream)
      }
      for(let j=0;j<5;j++)oval(x-8+j*3,y+9+j%2,2,2,cream)
      gem(x+2,y+11,glow,2)
      return (u,v)=>{if(casting)gem(u+3,v-4,glow,3)}
    case 'enemy_Slinger':
      strap(0x5e773b)
      ball(x-1,y-10,8,4,straw)
      rod(x-13,y-8,x+12,y-8,straw)
      leaves(x-6,y-10)
      satchel(back,y+15,leather)
      for(let j=0;j<3;j++)oval(back-3+j*3,y+12-j%2,1,1,steel)
      return (u,v,a,b)=>{
        const end=a+(casting?4:1)
        rod(u,v,end,b-1,leather,0)
        line(u+1,v,end+3,b,straw)
        rod(end-1,b-1,end+3,b,leather)
        if(key<4)ball(end+1,b-2,2,2,steel)
      }
    case 'enemy_Guard':
      ball(x-2,y-10,8,4,steel)
      rod(x-10,y-7,x+9,y-7,bronze)
      rod(x-3,y-14,x-9,y-18,cloth,2)
      plate(x-9,y+9,5,3,bronze)
      strap(cream)
      return (u,v,a,b)=>{
        const top=b-16
        rod(u,v+6,a,top,leather)
        gem(a,top,gold,2)
        for(let j=0;j<11;j++){
          const width=10-(j%4===2?3:0)
          line(a+1,top+j+3,a+width,top+j+3+flutter,j===5?cream:cloth)
        }
        line(a+4,top+5,a+4,top+11,cream,1)
      }
    case 'enemy_AshShaman':
      for(let n=-1;n<=1;n++)gem(x+n*6,y-10+Math.abs(n)*2,ember,3)
      for(let n=-2;n<=2;n++)ball(x+n*4,y+10-Math.abs(n),1,2,n%2?bronze:stone)
      plate(back,y+10,4,5,ink)
      fissure(back,y+10,ember)
      return (u,v,a,b)=>{
        rod(u,v,a,b,bronze)
        const cx=a+Math.round(flutter/2)
        for(const d of [-1,1])line(a,b-2,cx+d*4,b+6,cream)
        ball(cx,b+6,5,3,stone)
        rod(cx-4,b+5,cx+4,b+5,bronze,0)
        for(let j=-1;j<=1;j++)gem(cx+j*3,b+3-Math.abs(j)-Number(casting),j?ember:gold,1)
      }
    case 'enemy_VoidStalker':
      for(let j=0;j<3;j++)rod(x-8,y+8,back-6+j*4,y+19+j%2*4,plum,2)
      rod(x-11,y+4,x-3,y+10,ink,2)
      gem(x-6,y+9,glow,2)
      for(const d of [-1,1])rod(x+d*7,y-8,x+d*13,y-14,plum)
      return (u,v,a,b)=>{
        rod(u,v,a,b,ink)
        ring(a,b,6,6,glow,40,310)
        gem(a,b,glow,3)
      }
    case 'enemy_QueenStride':
      ball(x+11,y+4,9,4,actor.fur)
      line(x+5,y+5,x+19,y+5,ink)
      if(casting)oval(x+12,y+5,6,2,0x792940)
      for(const d of [8,12,16])line(x+d,y+5,x+d,y+6,cream)
      for(let j=-2;j<=2;j++){
        const cx=x+j*5,cy=y-17+Math.abs(j)*2
        rod(x+j*4,y-8,cx,cy,reed,0)
        rod(cx,cy,cx,cy-2,leather,1)
      }
      rod(x-11,y-8,x+10,y-8,gold)
      gem(x,y-8,0x52d7bb,2)
      for(let j=0;j<3;j++)ball(back+j*4,y+10+j*3,4,3,0x79503b)
      return (u,v)=>{
        rod(u,v,u+8,v-4,bronze)
        ring(u+8,v-7,3,3,gold)
        line(u+2,v-3,u+5,v,bronze,1)
      }
    case 'enemy_ObsidianColossus':
      for(const d of [-1,1]){
        plate(x+d*14,y+8,6,7,0x373049)
        fissure(x+d*14,y+8,glow)
      }
      plate(x+1,y+14,5,5,0x322b45)
      for(const d of [-1,1])line(x+1,y+17,x+1+d*3,y+12,aqua)
      return (u,v)=>{
        plate(u+2,v-3,7,7,0x392f50)
        fissure(u+3,v-4,casting?cream:glow)
        for(let j=-1;j<=1;j++)plate(u+2+j*4,v-8,2,2,stone)
      }
    case 'enemy_VenomHydra':
      for(const d of [-1,1]){
        const cx=x+d*16,cy=y-2+d*flutter
        for(let j=0;j<3;j++)oval(cx-d*j,cy+j*3,2,1,casting?glow:reed)
        leaves(x+d*16,y+21)
      }
      for(let j=-2;j<=2;j++)ball(x+j*4,y+10-j%2,1,2,casting?glow:reed)
      return (u,v)=>{for(let j=0;j<3;j++)ball(u+3*j,v-4-j%2*3,1,1,glow)}
    case 'enemy_MagmaEmperor':
      plate(x,y-10,11,4,0x512839)
      for(let j=-2;j<=2;j++)line(x+j*4,y-12,x+j*4,y-9,casting?gold:ember,1)
      rod(x-11,y-7,x+11,y-7,bronze)
      for(let j=0;j<3;j++)rod(back+j,y+7+j*4,x-5,y+10+j*4,0x582637,2)
      fissure(x-9,y+12,glow)
      return (u,v,a,b)=>{
        rod(u,v,a,b,bronze)
        plate(a,b,7,5,0x572d39)
        rod(a-7,b-4,a+7,b-4,bronze,0)
        fissure(a,b,casting?gold:ember)
      }
    case 'enemy_EclipseSovereign':
      for(const r of [17,18])ring(x,y,r,r,r===18?ink:glow,40,323)
      ball(x,y-10,9,5,0x342743)
      for(const d of [-1,1])rod(x+d*9,y-8,x+d*12,y+3,ink,1)
      gem(x,y-8,glow,3)
      for(let j=0;j<4;j++)rod(back+j*2,y+7,back-5+j*3,y+21-j%2*4,plum,1)
      return (u,v,a,b)=>{
        rod(u,v+6,a,b,ink)
        ring(a,b-2,6,6,glow,65,308)
        gem(a,b-2,aqua,3)
      }
    case 'enemy_Pato':
      ball(x-4,y-10,7,4,0x315974)
      rod(x-3,y-8,x+9,y-8,cream)
      scarf(0x348ba3,false)
      ring(x,y+16,9,5,cream)
      return (u,v)=>{rod(u+1,v-3,u+5,v-6,bronze);ball(u+1,v-3,2,2,gold)}
    case 'enemy_Caracol':
      ball(back,y+12,9,10,bronze)
      ring(back,y+1,3,3,gold)
      rod(back-9,y+19,back+8,y+19,gold,1)
      ball(back,y+22,2,2,leather)
      for(let j=-1;j<=1;j++)gem(back+j*5,y+12,gold,1)
      return (u,v)=>{if(!casting)rod(u,v,u+3,v-4,leather,0)}
    case 'enemy_Anguila':
      for(let j=-2;j<=2;j++)gem(x+j*4,y-10+Math.abs(j),aqua,3)
      for(let j=0;j<3;j++)rod(back+j*3,y+12,back+j*3-1,y+2-j*2,bronze,1)
      strap(0x294d59)
      return (u,v)=>{
        ring(u+3,v-4,5,5,bronze)
        for(const d of [-1,1])line(u-1,v-4+d*4,u+7,v-4-d*4,gold)
      }
    case 'enemy_GlacierFox':
      scarf(0xeafaff,true)
      gem(x-7,y+9,glow,2)
      for(const d of [-7,7])rod(28+d-2,52,28+d+2,52,0xa5d3e8)
      return (u,v)=>{rod(u,v,u+4,v-6,0xa5d3e8);rod(u+4,v-6,u+7,v-5,cream,0)}
    case 'enemy_FernGecko':
      strap(leather)
      leaves(back,y+12)
      leaves(x-6,y-7)
      return (u,v,a,b)=>{
        rod(u,v,a,b,leather)
        leaves(a,b+3)
        rod(a-2,b+2,a+2,b+1,straw,0)
      }
    case 'enemy_DuneArmadillo':
      for(let j=0;j<9;j++)line(back-6+j,y+5-j%2,back-7+j,y+17-j%3,j%4?straw:cream)
      rod(back-6,y+6,back+3,y+4,leather,0)
      rod(x-9,y-8,x+8,y-9,straw,1)
      satchel(back,y+17,leather)
      return (u,v)=>{rod(u-3,v-1,u+2,v-3,straw);dot(u,v-2,ink)}
    default:throw Error(actor.id)
  }
}
