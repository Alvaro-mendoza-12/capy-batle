// Efectos locales de preparación, emisión y disipación. El cliente gestiona los objetivos.
module.exports=function effect({id,k,stage,x,y,hx,hy,tx,ty,glow,ink,cream,gold,ball,oval,line,gem,dot,pixels}){
  if(k<2)return
  const hit=k===4, fade=k===5
  const radius=[0,0,3,6,10,13][k]
  const front=[0,0,43,48,54,58][k]
  const color=fade?cream:glow
  function arc(cx,cy,rx,ry,start=0,end=360,c=color){
    for(let a=start;a<=end;a+=4){
      const u=cx+Math.round(rx*Math.cos(a*Math.PI/180))
      const v=cy+Math.round(ry*Math.sin(a*Math.PI/180))
      if(u>0&&u<63&&v>0&&v<63)dot(u,v,c)
    }
  }
  function cross(u,v,r){
    line(u-r,v,u+r,v,color,1)
    line(u,v-r,u,v+r,color,1)
    dot(u,v,cream)
  }
  function flash(u,v,r){
    line(u-r,v,u+r,v,color)
    line(u,v-r,u,v+r,color)
    oval(u,v,1,1,cream)
  }
  function sparks(cx,cy,r,n){
    for(let j=0;j<n;j++){
      const angle=2*Math.PI*j/n+k*.25
      oval(cx+Math.round(Math.cos(angle)*r),cy+Math.round(Math.sin(angle)*r),1,1,j%2?color:gold)
    }
  }
  function wave(cy){
    for(let n=0;n<14;n++){
      const u=front-n,v=cy+Math.round(3*Math.sin((n-k)*.48))
      line(u,v,u,v+3,color)
      dot(u,v,cream)
    }
  }
  function ground(width){
    if(k>=4)arc(x,55,width,fade?5:3)
    else sparks(hx,hy,5,4)
  }
  function shield(u,v,r){
    line(u-r,v-r,u+r,v-r,color)
    for(const s of [-1,1]){
      line(u+s*r,v-r,u+s*r,v+2,color)
      line(u+s*r,v+2,u,v+r+3,color)
    }
    gem(u,v,cream,2)
  }
  function bolt(u,v){
    for(const [a,b,c,d] of [[-9,4,-3,-2],[-3,-2,-4,2],[-4,2,2,-5]])line(u+a,v+b,u+c,v+d,color,1)
    flash(u+2,v-5,2)
  }
  switch(id){
    case 'capi_pyro':
      if(k>=4){ball(front,fade?33:26,3,3,color);line(front-3,24,front-5,21,gold,1)}
      else sparks(hx,hy-6,6,5)
      break
    case 'capi_frost':
      arc(tx,ty,stage+3,stage+3)
      for(let n=0;n<6;n++){
        const a=n*Math.PI/3
        line(front,21,front+Math.round(4*Math.cos(a)),21+Math.round(4*Math.sin(a)),cream)
      }
      break
    case 'fenec':
      for(const s of [-1,1])gem(front-2,31+s*k,color,hit?3:2)
      break
    case 'liebre_artica':
      for(let n=0;n<3;n++)line(front-5-n,23+n*5,front,21+n*5,glow,1)
      break
    case 'coati':
      if(k<4)line(hx-6,hy,hx+3,hy-6,cream)
      else{line(front-7,hy,front,hy,cream);gem(front,hy,gold,1)}
      break
    case 'brasa':
      sparks(x,32,10+radius,8+stage*2)
      if(hit)arc(x,32,21,18)
      break
    case 'capi_wind_totem':
      for(const s of [-1,1]){
        const u=tx+s*8,v=ty-k
        oval(u,v,2,1,glow);line(u+1,v,u+1,v-5,cream)
      }
      arc(x,52,10+radius,4)
      break
    case 'capi_alchemist':
      for(let n=0;n<3;n++)ball(hx+n*4,hy-10-k-n*4,1+n%2,1+n%2,color)
      break
    case 'nutria_marina':wave(46);arc(front-5,44,5,6,180,330,cream);break
    case 'panda_rojo':
      for(let n=0;n<3;n++){
        const v=18+7*n
        line(front-5,v+3,front,v,glow,1);dot(front-1,v,cream)
      }
      arc(x,52,8+radius,3)
      break
    case 'mapache':
      for(let n=0;n<3;n++)gem(hx-8+n*5,hy-10-k-n*3,glow,2)
      break
    case 'iguana':
      for(let n=-2;n<=2;n++)line(hx,hy-4,front,hy-5+n*k,n%2?gold:glow,1)
      break
    case 'tortuga':arc(hx,hy-6,6,5);gem(hx,hy-12-k,color,3);break
    case 'erizo':
      if(hit||fade)sparks(52,27,fade?10:7,8)
      else ball(tx+6,ty-5,3,3,gold)
      break
    case 'cefiro':
      arc(x,33,21,22,85,270)
      for(let j=0;j<3;j++)line(5,31+j*6,16+j*2,29+j*6,glow)
      break
    case 'oveja_sanadora':
      arc(tx,ty,4+k,5+k,200,340,gold)
      cross(front-1,35-k*3,hit?4:2)
      if(stage>2)cross(13,29-k*2,2)
      break
    case 'capi_lightning':bolt(front,ty+2);if(hit)bolt(53,44);break
    case 'capi_seismic_golem':
      ground(15+k)
      if(k>=4)for(let j=0;j<3;j++)gem(41+j*7,52-j*k,glow,2)
      break
    case 'armadillo':arc(hx,hy,7+k,10,290,420);if(hit)flash(58,hy,3);break
    case 'colibri':
      for(let j=0;j<3;j++)flash(front-2*j,15+j*7,j===k%3?4:2)
      break
    case 'tejon':if(k>=4){bolt(55,52);bolt(43,55)}else sparks(tx,ty,6,5);break
    case 'bisonte':ground(12+radius);if(k>=4)for(let j=0;j<5;j++)oval(13+j*10,52-k,2,1,glow);break
    case 'buho_nival':gem(front,31,glow,3);arc(front-1,31,5,6,20,310,cream);break
    case 'capi_solar_valkyrie':arc(33,28,15+k*2,19,282,400);arc(33,28,14+k*2,18,282,400,cream);break
    case 'ajolote':wave(38);for(let n=0;n<3;n++)arc(front-4*n,28-k,2,4,85,230,cream);break
    case 'lince':bolt(front,hy-5);if(hit)flash(55,25,6);break
    case 'panda_gigante':ground(radius);if(k>=4)arc(x,54,radius+9,6);break
    case 'garza_cartografa':
      for(let j=0;j<k;j++)gem(36+j*5,51-j%2*3,glow,1)
      flash(front,47,3)
      break
    case 'salamandra_cristal':shield(51,32,3+k);arc(x,51,radius+8,4);break
    case 'mascot':if(k===3||hit)flash(hx+8,hy-9,3);break
    case 'enemy_Bandit':arc(37,34,17,14,310,410);if(hit)flash(55,49,3);break
    case 'enemy_Scout':for(let j=0;j<3;j++)line(4,32+j*6,9+radius,32+j*6,cream);break
    case 'enemy_Tank':shield(hx,hy-2,7+k);break
    case 'enemy_Moth':arc(x,32,12+radius,11,170,355);bolt(front,36);break
    case 'enemy_Slinger':
      if(k<4)arc(tx,ty,7,5,140,395)
      else ball(front,29,2,2,0x908078)
      break
    case 'enemy_Guard':arc(x,51,10+radius,6);cross(11,41-3*k,2);cross(51,40-3*k,2);break
    case 'enemy_AshShaman':shield(11,36-k,5);shield(54,38-k,5);break
    case 'enemy_VoidStalker':
      if(k===3||hit)for(let j=0;j<pixels.length;j++)if(pixels[j]&&j%3===0)pixels[j]=0
      arc(x,31,20,24,110,300);break
    case 'enemy_QueenStride':arc(39,30,radius+4,14,300,420);for(let j=0;j<3;j++)oval(39+7*j,51+j*2,3,1,glow);break
    case 'enemy_ObsidianColossus':
      ground(radius+10)
      if(k>=4)for(const u of [11,20,43,53])line(u,56,u+4,46,glow,1)
      break
    case 'enemy_VenomHydra':for(let j=0;j<5;j++)ball(10+10*j,18-k*2+j%2*3,1,1,color);break
    case 'enemy_MagmaEmperor':ground(17);for(let j=0;j<4;j++)gem(12+j*14,55-j%2*radius,glow,3);break
    case 'enemy_EclipseSovereign':arc(30,22,21,21,30,330);sparks(29,25,25-radius,9);break
    case 'enemy_Pato':for(let j=0;j<2;j++)arc(39,30,radius+j*5,10+j*3,305,415);break
    case 'enemy_Caracol':
      if(k===3||hit){ball(x+2,y+9,16,14,gold);line(x-15,y+20,x+19,y+20,ink,1);arc(x+2,y+10,10,8,0,275,ink)}
      break
    case 'enemy_Anguila':wave(51);arc(x,34,20,22,195,340);break
    case 'enemy_GlacierFox':for(let j=0;j<3;j++)gem(7+j*6,53-j*k,glow,2);break
    case 'enemy_FernGecko':for(let j=0;j<4;j++)line(8+j*4,47,5+j*4,42-k,glow,1);break
    case 'enemy_DuneArmadillo':for(let j=0;j<4;j++)oval(7+j*4,52-j%2*k,2,1,color);break
  }
}
