shader_type spatial;
render_mode cull_disabled, unshaded;
uniform float detalle=1.0;
uniform sampler2D exposicion : filter_linear_mipmap, repeat_disable;
uniform sampler2D veta : filter_linear_mipmap, repeat_enable;
uniform sampler2D atlas : filter_linear_mipmap, repeat_enable;
varying vec3 sitio;
void vertex(){sitio=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
void fragment(){
 vec2 p=sitio.xz;
 vec3 col=COLOR.rgb;
 float sol=texture(exposicion,p*.00025+.5).r;
 float parches=texture(veta,p*.025).r-.5;
 float grano=texture(veta,p*.267).r-.5;
 float nieve=smoothstep(.39,.86,col.b)*smoothstep(.28,.64,col.g);
 float hierba=smoothstep(.025,.14,col.g-col.r)*(1.-nieve);
 float fuerte=clamp((sol-.19)*2.4,0.,1.);
 vec3 dia=mix(vec3(.44,.57,.79),vec3(1.09,1.04,.91),fuerte);
 col=mix(col,vec3(.62,.82,.98),nieve*.41);
 col*=mix(vec3(1.),mix(vec3(.56,.92,.88),vec3(1.28,1.12,.62),.5+parches),hierba);
 col*=dia*clamp(1.+(sol-.56)*.81+parches*.51+grano*.32,.38,1.36);
 if(detalle>.5)col*=.91+.18*texture(veta,p*1.61).r;
 vec2 local_p=p-vec2(786.,-504.);
 float peso=1.-smoothstep(38.,54.,length(local_p));
 if(peso>0.){
  vec2 campo=texture(atlas,local_p/112.+.5).rg;
  vec2 brizna=texture(atlas,p*.147).ba;
  float senda=smoothstep(.435,.58,campo.r+(brizna.r-.5)*.32);
  vec3 verde=mix(vec3(.18,.44,.19),vec3(.78,.84,.29),clamp(.49+parches*1.31+grano*.52+(brizna.r-.5)*1.27,0.,1.));
  vec3 arena=mix(vec3(.74,.53,.31),vec3(1.,.893,.616),clamp(.64+grano*.61+brizna.g-.5,0.,1.));
  arena+=.093*smoothstep(.68,.85,brizna.r);
  vec3 luz=mix(vec3(.42,.55,.68),vec3(1.03,1.,.96),campo.g);
  col=mix(col,mix(verde,arena,senda)*luz,peso);
 }
 ALBEDO=clamp(col,.009,.95);
}
