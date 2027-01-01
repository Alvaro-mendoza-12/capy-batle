shader_type spatial;
render_mode cull_disabled, unshaded;
uniform sampler2D veta : filter_linear_mipmap, repeat_enable;
uniform sampler2D exposicion : filter_linear_mipmap, repeat_disable;
uniform sampler2D acabados : filter_linear_mipmap, repeat_enable;
uniform float bosque=0.0;
uniform float piedra=0.0;
varying vec3 sitio;
varying float h;
void vertex(){
 sitio=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 h=VERTEX.z;
 // The trunk is anchored. Only the crown moves, by a few centimetres.
 if(bosque>.5 && piedra<.5){
  VERTEX.x+=.072*smoothstep(2.1,10.,h)*sin(TIME*1.32+sitio.z*.36+sitio.x*.18);
 }
}
void fragment(){
 vec3 n=normalize(cross(dFdx(sitio),dFdy(sitio)));
 if(dot(n,CAMERA_POSITION_WORLD-sitio)<0.) n=-n;
 float sol=dot(n,vec3(-.48,.80,-.36));
 float suave=smoothstep(-.43,.84,sol);
 float luz=clamp(.13+.86*suave+.13*n.y,0.,1.);
 vec2 veta_uv=vec2(sitio.x*.81+sitio.z*.54,sitio.y+sitio.z*.69-sitio.x*.19);
 float mancha=texture(veta,veta_uv*.127).r-.5;
 float detalle=texture(veta,veta_uv*.71).r-.5;
 vec3 c=COLOR.rgb;
 vec3 luz_dia=mix(vec3(.54,.64,.84),vec3(1.18,1.09,.91),luz);
 if(piedra>.5){
  float cara=smoothstep(.18,.91,n.y+mancha*.58);
  float frio=smoothstep(90.,139.,sitio.y);
  vec3 cima=mix(vec3(.31,.46,.205),vec3(.81,.90,.98),frio);
  float borde=smoothstep(-.08,.075,mancha+.16*detalle+.13*sin(sitio.y*3.8+veta_uv.x*.6));
  c=mix(vec3(.183,.219,.295),vec3(.365,.39,.462),.38+borde*.25+mancha*.47);
  c=mix(c,cima,cara*smoothstep(.06,.72,h));
  c*=smoothstep(-.45,.45,h)*.28+.72;
 }else if(bosque>.5){
  float verde=smoothstep(.0,.075,c.g-c.r);
  c=mix(c,c*vec3(.86,1.08,.97)+vec3(.036,.058,.026),verde);
  c*=.74+.38*smoothstep(1.,10.,h);
  float aire=1.-smoothstep(38.,65.,distance(CAMERA_POSITION_WORLD.xz,vec2(786.,-504.)));
  float lejos=smoothstep(18.,94.,distance(CAMERA_POSITION_WORLD,sitio));
  c=mix(c,mix(vec3(.28,.47,.28),vec3(.59,.78,.86),lejos),aire*(.45+.43*lejos));
 }else{
  // Una sola lectura reúne juntas de piedra, veta de madera y tejas.
  // Proyectar en el plano dominante para no estirar las fachadas verticales.
  vec3 cara_abs=abs(n);
  vec2 plano=cara_abs.y>max(cara_abs.x,cara_abs.z)?sitio.xz:
     (cara_abs.z>cara_abs.x?sitio.xy:sitio.zy);
  vec3 patron=texture(acabados,plano*.25).rgb;
  float madera=smoothstep(.018,.155,c.r-c.b)*(1.-smoothstep(.33,.74,c.r));
  float tejado=smoothstep(.24,.55,cara_abs.y)*(1.-smoothstep(.91,.98,cara_abs.y));
  float relieve=mix(mix(patron.r,patron.g,madera),patron.b,tejado);
  vec3 a_camara=CAMERA_POSITION_WORLD-sitio;
  float cerca=1.-smoothstep(320.,2100.,dot(a_camara,a_camara));
  c*=1.+(relieve-.50)*cerca*.82;
  float luz_suelo=texture(exposicion,sitio.xz*.00025+.5).r;
  float piso=smoothstep(.7,.95,n.y)*(1.-smoothstep(.06,.28,abs(h)));
  c*=mix(vec3(1.),mix(vec3(.49,.61,.78),vec3(1.),smoothstep(.26,.57,luz_suelo)),piso);
  c*=vec3(.94,.95,1.)-.095*smoothstep(.55,.95,c.r);
 }
 c*=luz_dia*(1.+mancha*.36+detalle*.23);
 ALBEDO=clamp(c,vec3(.012,.016,.027),vec3(.99,.957,.89));
}
