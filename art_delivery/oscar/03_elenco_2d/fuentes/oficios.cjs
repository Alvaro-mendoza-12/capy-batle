// Equipo por oficio. Se dibuja el traje sobre el cuerpo y el instrumento sobre su empuñadura.
const iron=0x8193a3, silver=0xd7ecf3, brass=0xe5a74c, copper=0xc36b38
const leaf=0x77ad43, straw=0xe6bd72, blue=0x3684aa, red=0xba4141
module.exports=function equip({actor,stage,x,y,flutter,cloth,glow,ink,cream,gold,leather,
  ball,line,rod,oval,gem,dot,tint}){
  const second=stage>=2, third=stage>=3, master=stage===4
  const back=x-14
  function panel(cx,cy,w,h,color,border=ink){
    for(let j=-h;j<=h;j++){
      line(cx-w,cy+j,cx+w,cy+j,border)
      if(Math.abs(j)<h)line(cx-w+1,cy+j,cx+w-1,cy+j,j>h-3?tint(color,-33):color)
    }
  }
  function arc(cx,cy,w,h,color,start=0,end=360){
    for(let a=start;a<=end;a+=4){
      const angle=a*Math.PI/180
      dot(cx+Math.round(w*Math.cos(angle)),cy+Math.round(h*Math.sin(angle)),color)
    }
  }
  function scarf(c,long=7){
    const end=back-long
    rod(x-8,y+8,end,y+7+flutter,c,1)
    rod(x-9,y+8,x+6,y+11,c,2)
    line(x-6,y+7,x+4,y+9,tint(c,42))
    ball(x-6,y+10,2,2,c)
  }
  function mantle(c,length,hem){
    const edge=back-4-Math.round(flutter/2)
    for(let n=0;n<10;n++){
      const bottom=y+length-Math.abs(n-5)
      line(x-8+n,y+8,edge+n,bottom,ink,1)
      line(x-8+n,y+8,edge+n,bottom,tint(c,(n%4)*10-20))
      line(edge+n,bottom-2,edge+n,bottom-1,hem)
    }
  }
  function apron(c,depth){
    panel(x+1,y+17,6,depth,c)
    line(x-5,y+11,x+2,y+15,straw)
    line(x+2,y+15,x+7,y+11,straw)
    line(x-3,y+17+depth-2,x+5,y+17+depth-2,cream)
  }
  function pouch(cx,cy,c){
    ball(cx,cy,4,4,c)
    rod(cx-3,cy-3,cx+3,cy-3,tint(c,34),0)
    dot(cx,cy,gold)
  }
  function bottle(cx,cy,c){
    ball(cx,cy,3,4,c)
    rod(cx-1,cy-5,cx+1,cy-5,leather,0)
    line(cx-2,cy-2,cx-2,cy,silver)
  }
  function plume(cx,cy,c){
    rod(cx,cy,cx-5,cy-6,c,1)
    line(cx-2,cy-1,cx-6,cy-7,cream)
  }
  function emblem(cx,cy,c){
    line(cx-2,cy,cx+2,cy,c,1)
    line(cx,cy-2,cx,cy+2,c,1)
  }
  function sprig(cx,cy){
    rod(cx,cy,cx-2,cy-8,leather,0)
    for(const s of [-1,1])rod(cx-2,cy-5,cx-2+s*4,cy-8+s,leaf,1)
  }
  function goggles(c){
    rod(x-10,y-8,x+9,y-8,leather)
    for(const d of [-4,4]){
      ball(x+d,y-9,3,3,c)
      line(x+d-1,y-10,x+d,y-11,cream)
    }
  }
  function pennant(cx,cy,c){
    rod(cx,cy,cx,cy+14,leather,0)
    for(let j=0;j<7;j++)line(cx-1,cy+j,cx-8+Math.abs(j-3),cy+j+flutter,c)
    gem(cx-4,cy+3,gold,1)
  }
  function badge(cx,cy,c){
    panel(cx,cy,3,3,c)
    line(cx-2,cy-1,cx,cy+1,cream)
    line(cx,cy+1,cx+2,cy-1,cream)
  }
  // Las funciones devueltas reciben la posición de la pata y del extremo del arma.
  switch(actor.id){
    case 'capi_pyro':
      apron(master?0x78352a:0xc56735,master?8:6)
      pouch(back,y+17,leather)
      for(let n=0;n<3;n++)oval(back-3+n*3,y+13-n%2,1,1,gold)
      if(second){rod(back-4,y+10,back+2,y+10,0xe18e5e);for(let j=0;j<4;j++)panel(x-8+j*5,y+19,2,1,0xd48a54)}
      if(third){
        rod(back-4,y+8,back+4,y+8,copper,2)
        rod(back,y+7,back-3,y+1,straw)
        rod(x-9,y-8,x+8,y-9,red)
      }
      if(master)for(let j=0;j<3;j++)line(x-3,y+18+j*2,x+5,y+18+j*2,brass)
      return (u,v,a,b,k)=>{if(k!==4)line(u-2,v-7,u,v-8,gold)}
    case 'capi_frost':
      mantle(blue,master?27:22,silver)
      if(second){
        arc(back,y+12,5,6,ink)
        arc(back,y+12,4,5,cream)
        rod(back-5,y+9,back-5,y+14,silver,0)
        for(const dx of [-7,7])rod(28+dx-2,54,28+dx+2,54,silver,0)
      }
      if(third)for(const d of [-1,1])rod(x+d*6,y+10,x+d*12,y+4,0x87d6ed,2)
      if(master)plume(x-8,y-6,silver)
      return (u,v,a,b)=>{
        gem(a,b,glow,4)
        if(third)for(const d of [-1,1])line(a-5,b-d*5,a+5,b+d*5,cream)
        if(master){arc(a,b,7,7,ink);arc(a,b,6,6,silver)}
      }
    case 'fenec':
      if(second){scarf(0xc45936);rod(x-7,y+9,back-5,y+3,0xea7042,1)}
      if(third)for(const dx of [-3,3]){
        panel(back+dx,y+14,3,5,copper)
        gem(back+dx,y+9,glow,2)
      }
      if(master){arc(back,y+11,7,9,brass,180,360);gem(back,y+2,gold,2)}
      return (u,v,a,b,k)=>{
        rod(u-4,v-3,u+4,v-3,copper)
        if(second&&k!==4)for(let j=-1;j<=1;j++)dot(u+j*2,v-5,ink)
      }
    case 'liebre_artica':
      panel(back+2,y+16,2,6,blue)
      if(second)for(const d of [-7,7]){rod(28+d-3,53,28+d+3,53,0x64cddf);rod(28+d-3,53,28+d-6,50,blue,0)}
      if(third)for(let j=-1;j<=1;j++)rod(back+1,y+12,back+j*5,y+2+Math.abs(j),glow)
      if(master){
        mantle(0x487bb5,22,silver)
        for(let j=0;j<3;j++)panel(back-3+j*3,y+18,1,2,straw)
      }
      return (u,v,a,b,k)=>{if(k!==4)for(let n=0;n<stage;n++)line(u-2,v-4,u+n*2,v-11,cream)}
    case 'coati':
      pouch(back,y+16,straw)
      if(second)rod(x-9,y+9,x+6,y+18,leather)
      if(third){
        ball(back,y+10,4,4,leather)
        rod(back-3,y+10,back+3,y+10,brass,0)
      }
      if(master){
        ball(x,y-10,8,4,straw)
        rod(x-13,y-8,x+12,y-8,straw)
        sprig(x-6,y-9)
      }
      return (u,v)=>{if(second)rod(u-6,v+1,u+1,v+1,leather)
        if(third){ball(u-6,v+1,3,3,copper);rod(u-8,v+1,u-4,v+1,brass,0)}
        if(master)for(let j=0;j<3;j++)dot(u-6+2*j,v+1,cream)}
    case 'brasa':
      mantle(0xb73c29,20,gold)
      gem(x,y+10,glow,3)
      if(third)rod(x-10,y+4,x-4,y+10,leather,2)
      if(master){
        ball(x,y-10,7,4,0x903020)
        rod(x-10,y-8,x+9,y-8,copper)
        gem(x,y-11,glow,2)
      }
      return (u,v,a,b)=>{
        ball(a,b,4,5,glow)
        if(second){arc(a,b,6,6,copper);for(const d of [-3,3])line(a+d,b-4,a+d,b+4,leather)}
        if(master){
          panel(a,b,6,5,copper)
          for(const d of [-3,0,3])line(a+d,b-3,a+d,b+2,gold)
          rod(a-6,b-5,a+6,b-5,brass)
        }
      }
    case 'capi_wind_totem':
      scarf(0x78bf74)
      if(second)rod(x-9,y-8,x+6,y-8,cloth)
      if(third)for(let j=0;j<3;j++)rod(back,y+8+j*3,back-6,y+10+j*4+flutter,[red,gold,blue][j],0)
      if(master)plume(x-6,y-8,leaf)
      return (u,v,a,b)=>{
        rod(a-5,b-4,a+5,b-4,leather)
        for(const dx of [-4,4])ball(a+dx,b,2,dx===4&&second?3:2,gold)
        if(master)for(const d of [-1,1])rod(a,b-9,a+d*7,b-4,copper)
      }
    case 'capi_alchemist':
      apron(0x603654,6)
      for(const j of [-3,3])bottle(back+j,y+14,j>0?glow:0xc597ed)
      if(second){rod(back-6,y+15,back+6,y+15,straw,0);arc(back,y+13,7,8,copper,160,360)}
      if(third)for(let j=0;j<3;j++)arc(back,y+1+j*3,5,2,copper)
      if(master){goggles(glow);rod(back-5,y-4,back-5,y+10,silver,0);dot(back-5,y-2,red)}
      return (u,v)=>{if(second)line(u-3,v-4,u+3,v-4,straw)}
    case 'nutria_marina':
      for(let j=0;j<3;j++)ball(x-11+j*4,y+10+j,2,2,straw)
      if(second){scarf(0x398bbc,5);rod(x-9,y-7,x+5,y-9,blue)}
      if(third)for(let j=0;j<3;j++)ball(back+j*4,y+18,2,2,[red,cream,blue][j])
      if(master){
        ball(x,y-11,9,4,0x284c73)
        rod(x-5,y-8,x+12,y-8,cream)
        gem(x+2,y-12,brass,2)
      }
      return (u,v,a,b)=>{
        rod(a,b-4,a+3,b+3,leather,second?3:1)
        if(master)for(const dx of [-1,1])line(a+dx,b-3,a+dx+3,b+2,glow)
      }
    case 'panda_rojo':
      sprig(back,y+13)
      if(second){
        rod(x-12,y+6,x-8,y-7,cloth,2)
        rod(x-8,y-7,x+6,y-9,cloth,2)
      }
      if(third)mantle(0x517736,23,leaf)
      if(master)sprig(x-6,y-7)
      return (u,v,a,b)=>{
        if(third)for(let j=-2;j<=2;j++)rod(a,b,a+3*j,b-7+Math.abs(j),j%2?leaf:glow)
        if(master)for(let j=0;j<3;j++)line(a-1,b+3+j*2,a-6,b+4+j*2,[red,cream,gold][j])
      }
    case 'mapache':
      panel(back,y+16,4,3,leather)
      if(second){pouch(back-1,y+10,leaf);sprig(back,y+9)}
      if(third)for(let j=0;j<3;j++){
        panel(back-2,y+2+j*6,5,3,copper)
        dot(back-2,y+2+j*6,gold)
      }
      if(master){ball(x-2,y-10,8,3,cloth);sprig(x-6,y-10)}
      return (u,v)=>{if(second)sprig(u,v-5)}
    case 'iguana':
      apron(0x984333,6)
      if(second){rod(x-12,y+8,x-9,y+14,copper,2);ball(back-2,y+10,4,5,0xd46e49)}
      if(third)for(let j=0;j<5;j++)gem(x-9+j*4,y-9-j%2*3,0xfa6449,3)
      if(master)for(let j=0;j<3;j++)ball(back,y+6+j*5,4,3,red)
      return (u,v)=>{
        for(let j=-stage;j<=stage;j++)rod(u,v-3,u+j*2,v-13+Math.abs(j),j%2?red:copper,1)
      }
    case 'tortuga':
      bottle(back,y+10,blue)
      if(second){arc(back,y+10,5,5,straw);rod(back-3,y+12,back-7,y+12,brass)}
      if(third){bottle(back-4,y+1,blue);rod(back-5,y+4,back,y+8,copper,0)}
      if(master){scarf(0x79c7c6);for(let j=0;j<3;j++)line(back-2,y+8+j*2,back,y+8+j*2,cream)}
      return (u,v)=>{if(second)rod(u+2,v-7,u+6,v-7,brass)}
    case 'erizo':
      for(let j=0;j<4;j++)rod(back,y+j*4,back-6,y-5+j*4,0x794430)
      if(second)scarf(0xc58e36)
      if(third)mantle(0x253963,24,gold)
      if(master){ball(x,y-12,6,4,cloth);rod(x-8,y-9,x+9,y-9,leather)}
      return (u,v,a,b)=>{
        if(second)for(const d of [-2,2])line(a+d,b-4,a+d,b+3,ink)
        if(third)ball(a,b,2,2,cream)
        if(master){arc(a,b-2,6,6,brass,180,360);for(const d of [-6,6])rod(a+d,b-2,a+d,b+5,brass,0)}
      }
    case 'cefiro':
      for(const j of [0,5])rod(x-7,y+9,back-7,y+8+j+flutter,cloth,master?2:1)
      if(second){rod(x+1,y+10,x+3,y+13,brass);rod(x-9,y+6,back-5,y+1,glow,1)}
      if(third)plume(x-7,y-7,glow)
      if(master)plume(x-3,y-9,cream)
      return (u,v,a,b)=>{
        if(third)arc(a,b,7,4,leather)
        if(master)arc(a,b,4,7,leaf)
        for(let j=0;j<32;j++)dot(a+Math.round(j*.14*Math.cos(j*.3)),b+Math.round(j*.14*Math.sin(j*.3)),cream)
      }
    case 'oveja_sanadora':
      if(second){pouch(back,y+16,leather);rod(back-4,y+10,back+3,y+10,cream,2);arc(back-4,y+10,2,2,leather);emblem(back,y+16,cream)}
      if(third){mantle(0x3d76b7,26,cream);emblem(x-6,y+9,cream)}
      if(master){rod(x-9,y-7,x+7,y-9,cream);emblem(x,y-9,0x359882)}
      return (u,v,a,b)=>{
        if(master){
          arc(a,b,6,7,silver,175,365)
          for(const d of [-6,6])line(a+d,b,a+d,b+4,silver)
        }
        ball(a,b+4,1,1,gold)
      }
    case 'capi_lightning':
      ball(x-10,y+10,5,4,brass)
      if(second){arc(x-6,y+10,10,7,copper);arc(x-6,y+10,11,8,brass)}
      if(third){
        ball(x,y-10,10,5,iron)
        for(const d of [-1,1])rod(x+7*d,y-11,x+10*d,y-18,brass)
        rod(x-10,y-7,x+10,y-7,silver)
      }
      if(master){badge(x+2,y+12,blue);mantle(0x354777,26,gold)}
      return (u,v,a,b)=>{if(second)line(u,v-2,a+1,b+2,copper);if(master)gem(a,b-2,glow,2)}
    case 'capi_seismic_golem':
      for(const d of [-1,1]){
        panel(x+d*11,y+11,4,4,iron)
        if(second){rod(x+d*11-3,y+9,x+d*11+3,y+9,leaf,0);rod(x+d*14,y+11,x+d*18,y+7,iron,2)}
        if(master){badge(x+d*15,y+8,0x526067);rod(x+d*18,y+5,x+d*18,y-1,iron,1)}
      }
      if(third)for(let j=0;j<3;j++)panel(x-8+j*8,y-10,3,3,0x657275)
      return (u,v)=>{if(third)for(let j=0;j<3;j++)panel(u-4+j*4,v-6,1,2,silver)}
    case 'armadillo':
      rod(x-10,y+9,x+4,y+19,leather)
      if(second)for(let j=0;j<3;j++)ball(back,y+4+j*5,1,1,silver)
      if(third)panel(back-2,y+9,4,8,iron)
      if(master)for(let j=0;j<3;j++)rod(back-5+j*3,y-4,back-5+j*3,y+11,iron,1)
      return (u,v)=>{
        if(third)panel(u,v-4,6,7,iron)
        if(master)rod(u-7,v-4,u+7,v-4,brass)
        if(second)for(const d of [-4,4])dot(u+d,v-6,cream)
      }
    case 'colibri':
      gem(x+2,y+11,glow,3)
      if(second)for(const j of [-1,1]){rod(back,y+15,back-6,y+16+j*3,brass,0);ball(back-6,y+16+j*3,2,2,silver)}
      if(third)for(const j of [-1,1])rod(back,y+16,back+j*6,y+9,gold,0)
      if(master)for(let j=0;j<4;j++)gem(back-2+j*3,y+9-j*3,[red,glow,blue,leaf][j],2)
      return (u,v)=>{gem(u,v-6,glow,stage+1);if(third)arc(u,v-6,6,6,brass)}
    case 'tejon':
      apron(0x573b3b,8)
      if(second){rod(x-10,y+9,x-7,y+13,copper,2);rod(back-1,y+16,back-1,y+7,iron)}
      if(third)goggles(0x6293ad)
      if(master){plume(x-9,y-8,red);panel(back,y+15,3,6,iron)}
      return (u,v,a,b)=>{
        if(second)arc(a,b,6,5,brass)
        if(third)panel(a,b,4,3,iron)
        if(master)line(a-2,b-1,a,b+1,gold)
      }
    case 'bisonte':
      mantle(0x963c31,third?26:19,straw)
      if(second)for(const d of [-7,7])rod(28+d-3,53,28+d+3,53,straw)
      if(third)for(let j=0;j<4;j++)rod(back-3+j*4,y+16,back-4+j*4,y+23,red)
      if(master){badge(back,y+15,brass);for(const d of [-1,1])rod(x+d*16,y-8,x+d*17,y-13,gold)}
      return (u,v)=>{if(second)rod(u-3,v-3,u+2,v-3,master?brass:leather)}
    case 'buho_nival':
      if(second)scarf(silver,4)
      if(third){
        rod(x-12,y+5,x-8,y-7,0x536493,2)
        rod(x-8,y-7,x+7,y-8,0x536493,2)
      }
      if(master)for(const d of [-1,1])plume(x+d*7,y-7,cream)
      return (u,v)=>{
        rod(u,v-4,u,v-12,glow)
        if(master){arc(u,v-9,5,6,silver);line(u-4,v-9,u+4,v-9,iron)}
      }
    case 'capi_solar_valkyrie':
      mantle(0xc44b33,25,gold)
      for(const d of [-1,1])rod(x+d*6,y+10,x+d*11,y+5,brass)
      if(third)pennant(back,y-5,red)
      if(master)for(let j=-2;j<=2;j++)rod(x+j*4,y-8,x+j*5,y-16+Math.abs(j)*2,gold)
      return (u,v,a,b)=>{
        if(second)for(const d of [-1,1])rod(a,b+1,a+d*5,b-4,brass)
        if(third)pennant(a,b+2,red)
      }
    case 'ajolote':
      if(second)scarf(0x58bdbc,4)
      if(third)mantle(0x26878c,21,cream)
      if(master)for(let j=0;j<3;j++)arc(back,y+10-j*4,3,3,silver,120,300)
      return (u,v)=>{
        ball(u,v-5,5,3,copper)
        rod(u-5,v-7,u+5,v-7,glow)
        if(second)for(const d of [-5,5])line(u+d,v-8,u+d,v-5,cream)
        if(master)for(let n=-3;n<=3;n+=2)dot(u+n,v-4,gold)
      }
    case 'lince':
      if(second){rod(x-11,y+9,x-6,y+13,silver,2);rod(back,y+10,back-4,y+6,iron,1)}
      if(third){mantle(0x655b76,21,iron);gem(x-7,y+10,silver,2)}
      if(master)for(let n=0;n<3;n++)gem(back,y+8+n*4,glow,2)
      return (u,v)=>{if(second)for(let n=0;n<(master?4:2);n++)gem(u-6+n*2,v-3,glow,1)}
    case 'panda_gigante':
      apron(0x67543b,6)
      if(second){rod(back,y+6,back,y+20,straw,0);gem(back,y+21,iron,3)}
      if(third)for(let n=0;n<3;n++)panel(x-10+n*2,y+10+n*2,2,2,iron)
      if(master){rod(x-10,y-8,x+8,y-9,straw);rod(x-9,y-8,back-5,y-4,straw)}
      return (u,v,a,b)=>{
        panel(a,b,second?7:5,3,0x858477)
        if(master)for(let j=-4;j<=4;j+=4)line(a+j,b-1,a+j+1,b+1,cream)
      }
    case 'garza_cartografa':
      rod(back,y+17,back+6,y+6,cream,2)
      if(second){rod(x-9,y+9,x+5,y+18,leather);rod(back-3,y+4,back-1,y+19,straw)}
      if(third){
        panel(back,y+12,5,7,cream)
        for(let n=0;n<9;n++)dot(back-3+n%3*3,y+8+Math.floor(n/3)*3,red)
      }
      if(master){ball(x-4,y-11,8,3,cloth);plume(x-8,y-12,cream)}
      return (u,v,a,b)=>{
        if(second)for(const d of [-1,1])rod(a,b-3,a+d*5,b+6,brass,0)
        if(master)arc(a,b,7,7,cream)
      }
    case 'salamandra_cristal':
      for(let j=0;j<stage+1;j++)gem(back,y+16-j*5,glow,2)
      if(second)for(let j=0;j<3;j++)rod(x-8+j*5,y-8,x-7+j*5,y-13,glow,1)
      if(master)for(let j=-2;j<=2;j++)gem(x+j*4,y-13+Math.abs(j)*2,0xa75589,3)
      return (u,v,a,b)=>{
        if(third)arc(a,b,6,7,iron,140,410)
        if(master)for(const d of [-6,6])panel(a+d,b+3,1,4,iron)
      }
    case 'mascot':
      scarf(0xe4a731)
      if(third)mantle(0x427476,25,straw)
      rod(x-7,y+9,x+5,y+18,leather)
      pouch(back,y+14,leather)
      panel(back,y+11,4,2,cream)
      if(second){gem(back,y+12,red,2);rod(back-3,y+15,back-5,y+20,red,0)}
      if(master)sprig(x-7,y+12)
      return (u,v)=>{if(third)line(u-4,v-6,u+3,v-2,brass)}
    default:throw Error(actor.id)
  }
}
