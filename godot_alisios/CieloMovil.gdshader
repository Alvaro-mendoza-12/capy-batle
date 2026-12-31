shader_type sky;
uniform sampler2D veta : filter_linear_mipmap, repeat_enable;
void sky(){
 vec3 r=EYEDIR;
 vec2 p=r.xz*vec2(.28,.41)/(.16+max(0.,r.y));
 float n=textureLod(veta,p,1.).r+.39*textureLod(veta,2.6*p,1.).r;
 vec3 a=mix(vec3(.74,.876,.978),vec3(.043,.388,.814),smoothstep(-.13,.61,r.y));
 vec3 cloud=mix(vec3(.65,.79,.94),vec3(1.,.99,.949),smoothstep(.76,1.03,n));
 float sol=max(0.,dot(r,normalize(vec3(-.48,.8,-.36))));
 COLOR=mix(a,cloud,smoothstep(.705,.85,n)*smoothstep(.018,.24,r.y))+.21*pow(sol,12.)+.46*smoothstep(.998,.9994,sol);
}
