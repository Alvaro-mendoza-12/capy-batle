shader_type spatial;
render_mode unshaded, cull_disabled;
uniform sampler2D atlas : filter_linear_mipmap, repeat_enable;
uniform bool piedra=false;
varying vec3 sitio;
varying float nivel;
void vertex() {
 sitio=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 nivel=VERTEX.z;
 if(!piedra){
  VERTEX.x+=COLOR.a*(.058*sin(dot(sitio.xz,vec2(.61,.42))+TIME*1.73)+.023*sin(sitio.y*3.4+TIME*3.3));
 }
}
void fragment() {
 vec3 col=COLOR.rgb;
 if(piedra){
  vec3 n=normalize(cross(dFdx(sitio),dFdy(sitio)));
  if(dot(n,CAMERA_POSITION_WORLD-sitio)<0.) n=-n;
  vec3 pesos=pow(abs(n),vec3(4.));
  pesos/=max(.001,dot(pesos,vec3(1.)));
  vec3 uvw=sitio*vec3(.117,.29,.126);
  uvw.y+=.064*sin(sitio.z*.77+sitio.x*.95)+.019*sin(sitio.x*3.5+sitio.z*2.44);
  vec2 veta=pesos.x*texture(atlas,uvw.zy).ba+pesos.y*texture(atlas,uvw.xz).ba+pesos.z*texture(atlas,uvw.xy).ba;
  float luz=smoothstep(-.59,.96,dot(n,vec3(-.48,.8,-.36))+.26*(veta.y-.48));
  float bandas=sin(uvw.y*19.+veta.y*2.);
  luz=.72*luz+.28*smoothstep(.28,.72,veta.x)+.084*bandas;
  float musgo=smoothstep(.32,.59,n.y+(veta.x-.5)*1.58+.21*bandas+.29*smoothstep(.6,1.,nivel))*smoothstep(.02,.31,nivel);
  vec3 piedra_base=mix(vec3(.23,.28,.38),vec3(.78,.74,.6),luz);
  vec3 liquen=mix(vec3(.13,.31,.2),vec3(.64,.78,.23),veta.x);
  col=mix(piedra_base,liquen,musgo)*(.40+1.18*veta.y);
  col*=mix(.44,1.,smoothstep(-.07,.42,nivel));
 }else{
  vec2 p=vec2(.78*sitio.x+sitio.z,sitio.y+.45*sitio.z);
  if(COLOR.a>.5){
   float hoja=texture(atlas,p*.126).b*.62+texture(atlas,sitio.xz*.18).b*.38;
   col=col*(.61+.63*hoja)+vec3(.213,.186,.051)*smoothstep(.49,.7,hoja);
   col*=mix(.83,1.04,smoothstep(3.,6.4,nivel));
  }else{
   float corteza=texture(atlas,p*vec2(.22,.021)).a;
   col*=(.34+1.13*corteza)*mix(.49,1.05,smoothstep(-.18,1.51,nivel));
  }
 }
 float d=distance(CAMERA_POSITION_WORLD,sitio);
 ALBEDO=mix(clamp(col,vec3(.005),vec3(1.)),vec3(.63,.79,.87),.42*smoothstep(12.,76.,d));
}
