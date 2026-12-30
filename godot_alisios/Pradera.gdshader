shader_type spatial;
render_mode cull_disabled, unshaded;
uniform float limite=22.0;
uniform vec3 paso;
varying float altura;
void vertex(){
 vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 float r=distance(CAMERA_POSITION_WORLD,p);
 float factor_escala=1.-smoothstep(limite*.66,limite,r);
 float h=max(0.,VERTEX.y);
 altura=clamp(h*3.2,0.,1.);
 vec2 v=p.xz-paso.xz;
 float k=1.-smoothstep(.13,.71,length(v));
 vec2 soplo=vec2(.85,.35)*(.34*sin(dot(p.xz,vec2(.68,.37))+TIME*2.53)+.18*sin(p.z*.95-TIME*4.8));
 vec3 delta=vec3(0.);
 delta.xz=h*altura*factor_escala*(soplo+k*normalize(v+vec2(.0001))*.61);
 delta.y=-h*k*.40*factor_escala;
 VERTEX*=factor_escala;
 // Las matas solo llevan rotación y escala uniforme.
 VERTEX+=transpose(mat3(MODEL_MATRIX))*delta/max(.001,dot(MODEL_MATRIX[0].xyz,MODEL_MATRIX[0].xyz));
}
void fragment(){
 ALBEDO=COLOR.rgb*mix(.65,1.08,altura);
}
