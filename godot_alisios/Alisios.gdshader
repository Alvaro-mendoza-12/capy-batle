shader_type sky;
float azar(vec2 v){
 vec3 t=fract(vec3(v.xyx)*vec3(.1352,.1731,.163));
 t+=dot(t,t.zxy+27.61);
 return fract((t.x+t.z)*t.y);
}
float espuma(vec2 v){
 vec2 u=fract(v);u*=u*(3.-2.*u);v=floor(v);
 return mix(mix(azar(v),azar(v+vec2(1.,0.)),u.x),mix(azar(v+vec2(0.,1.)),azar(v+vec2(1.,1.)),u.x),u.y);
}
vec3 horizonte(vec3 r,vec3 dia){
 vec2 uv=r.xz*2.82/(.29+max(.0,r.y));
 vec2 p=uv*vec2(.72,1.2);
 float a=espuma(p)+espuma(2.23*p+3.2)*.43+espuma(5.5*p+.45)*.18+espuma(15.8*p)*.08;
 float k=smoothstep(.78,.98,a)*smoothstep(.005,.095,r.y)*(1.-smoothstep(.38,.97,r.y));
 vec3 bruma=mix(vec3(.68,.852,.98),vec3(1.,.995,.922),smoothstep(.94,1.09,a));
 vec3 col=mix(dia,bruma,k*.92);
 float sol=max(0.,dot(r,normalize(vec3(-.45,.56,.6))));
 return col+pow(sol,14.)*vec3(.31,.212,.075)+.54*smoothstep(.9990,.9996,sol);
}
void sky(){
 vec3 dia=mix(vec3(.751,.91,1.), vec3(.089,.475,.973),smoothstep(-.08,.47,EYEDIR.y));
 COLOR=horizonte(EYEDIR,dia);
}
