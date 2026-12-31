shader_type spatial;
render_mode cull_disabled, unshaded;
uniform float detalle=1.0;
uniform sampler2D exposicion : filter_linear_mipmap, repeat_disable;
uniform sampler2D veta : filter_linear_mipmap, repeat_enable;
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
 ALBEDO=clamp(col,.009,.95);
}
