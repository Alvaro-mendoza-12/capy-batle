shader_type spatial;
render_mode cull_disabled;
uniform float detalle=1.;
varying vec3 sitio;
void vertex(){sitio=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 vec2 p=sitio.xz;
 float t=TIME*1.36;
 float onda=sin(p.x*1.26+p.y*1.96+t+sin(p.y*2.36+t*.78));
 float b=detalle<.5 ? .35*onda : sin(p.y*4.46-t*1.36+cos(p.x*.68+t));
 float destello=smoothstep(1.65,1.98,onda+b);
 vec3 turquesa=mix(vec3(.025,.34,.49),vec3(.13,.67,.71),.49+.18*onda+.17*b);
 ALBEDO=mix(turquesa,COLOR.rgb,.27)+vec3(.39,.57,.60)*destello;
 ROUGHNESS=.28;SPECULAR=.48;
}
