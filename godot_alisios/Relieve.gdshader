shader_type spatial;
render_mode cull_disabled, specular_disabled;
uniform float detalle=1.;
varying vec3 sitio;
void vertex(){sitio=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
float hash21(vec2 p){vec3 p3=fract(vec3(p.xyx)*.1031);p3+=dot(p3,p3.yzx+33.33);return fract((p3.x+p3.y)*p3.z);}
float nube(vec2 p){vec2 i=floor(p);vec2 u=fract(p);u=u*u*(3.-2.*u);return mix(mix(hash21(i),hash21(i+vec2(1,0)),u.x),mix(hash21(i+vec2(0,1)),hash21(i+vec2(1)),u.x),u.y);}
void fragment(){
 vec2 p=sitio.xz;
 float d=length(CAMERA_POSITION_WORLD-sitio);
 vec3 col=COLOR.rgb;
 float mancha=detalle<.5 ? 0. : nube(p*.48)+.46*nube(p*1.76)-.73;
 float grano=(detalle>.5&&d<46.)?(nube(p*11.)-.5)*.149:0.;
 float hierba=smoothstep(.01,.14,col.g-col.r);
 float nieve=smoothstep(.49,.83,col.b);
 col*=1.+mancha*.23+grano;
 col*=mix(vec3(1.),mix(vec3(.60,.94,.93),vec3(1.14,1.19,.74),detalle<.5 ? .5 : nube(p*.17)),hierba);
 col=mix(col,vec3(.64,.81,1.)*(.88+.19*mancha),.28*nieve);
 ALBEDO=col;ROUGHNESS=.93;
}
