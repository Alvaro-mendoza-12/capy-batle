shader_type canvas_item;
render_mode unshaded, blend_disabled;
uniform sampler2D escena : hint_screen_texture, repeat_disable, filter_linear;
uniform vec3 tono = vec3(.08,.71,1.);
uniform vec2 centro = vec2(.50,.5);
uniform float fuerza = 0.;
uniform float impacto = 0.;
uniform float radio = 0.;
uniform float ocaso = 0.;
uniform float instante = 0.;
uniform float calidad = 0.;
void fragment(){
 vec2 uv=SCREEN_UV;
 vec2 delta=uv-centro;
 vec2 p=delta*vec2(SCREEN_PIXEL_SIZE.y/SCREEN_PIXEL_SIZE.x,1.);
 float r=length(p);
 float edge=length((uv-.5)*vec2(1.23,1.));
 float wave=1.-smoothstep(.0,.055,abs(r-radio));
 vec2 co=uv-delta*(.011*wave*impacto);
 vec3 sharp=texture(escena,co).rgb;
 vec3 base=sharp;
 if(calidad>1.5){
  vec2 paso=SCREEN_PIXEL_SIZE*4.;
  vec3 borroso=(texture(escena,co+paso).rgb+texture(escena,co-paso).rgb+
    texture(escena,co+vec2(-paso.x,paso.y)).rgb+texture(escena,co+vec2(paso.x,-paso.y)).rgb)*.25;
  float luz=smoothstep(.65,.96,max(max(borroso.r,borroso.g),borroso.b));
  base+=borroso*luz*.21*fuerza;
 }
 float exterior=smoothstep(.28,.81,edge);
 base*=mix(vec3(1.),vec3(.52,.59,.73),fuerza*exterior);
 float theta=atan(p.y,p.x+.00001);
 float rayos=pow(.5+.5*cos(theta*148.+sin(theta*42.)*3.9+instante*2.),19.);
 base+=tono*(.22*rayos*exterior+.16*wave+.114*exp(-r*r*12.))*impacto;
 if(ocaso>.5){
  float sol=smoothstep(1.06,1.84,instante)*(1.-smoothstep(2.26,2.91,instante));
  float eje=exp(-r*r*3.2);
  float rim=1.-smoothstep(.52,.82,edge);
  base=base*mix(vec3(1.),vec3(.91,.715,.83),fuerza*.54);
  base+=vec3(.22,.072,.012)*sol*(eje+.41*rim);
  if(calidad>1.5){
   vec3 velo=vec3(0.);
   for(int i=0;i<6;i++){
    float a=1.047198*float(i);
    vec3 q0=texture(escena,co+vec2(cos(a),sin(a))*SCREEN_PIXEL_SIZE*10.).rgb;
    velo+=q0*smoothstep(.82,.99,max(q0.r,q0.b));
   }
   base+=velo*.037*fuerza;
  }
 }
 COLOR=vec4(base,1.);
}
