shader_type spatial;
render_mode cull_disabled, unshaded;
uniform float detalle=1.0;
uniform sampler2D veta : filter_linear_mipmap, repeat_enable;
varying vec3 sitio;
void vertex(){sitio=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
 vec2 p=sitio.xz;
 vec2 t=vec2(.019,.011)*TIME;
 float a=texture(veta,p*vec2(.042,.151)+t).r;
 float b=texture(veta,p.yx*vec2(.153,.056)-t).r;
 float borde=pow(1.-abs(normalize(CAMERA_POSITION_WORLD-sitio).y),3.);
 vec3 c=mix(vec3(.014,.296,.519),vec3(.041,.752,.758),.24+.65*a);
 vec3 reflejo=mix(c,vec3(.53,.80,.92),.62*borde);
 ALBEDO=mix(reflejo,COLOR.rgb,.18)+vec3(.54,.64,.62)*smoothstep(1.46,1.68,a+b);
}
