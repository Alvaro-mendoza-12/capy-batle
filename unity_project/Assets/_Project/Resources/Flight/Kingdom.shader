Shader "Capy/Kingdom"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Color ("Pigment", Color) = (1,1,1,1)
        _Kind ("Layer", Float) = 0
    }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Color;
            float _Kind, _SkyTime;
            float4 _SkyHero;
            struct a { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; fixed4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v { float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 w:TEXCOORD1; float2 uv:TEXCOORD2; fixed4 c:COLOR; };
            v vert(a i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                v o;
                o.w=mul(unity_ObjectToWorld,i.p).xyz;
                o.c=i.c;
                if (_Kind==6)
                {
                    float breeze=sin(_SkyTime*2.8+i.p.x*1.4+i.p.z*.3)+.45*sin(_SkyTime*4.2+i.p.z);
                    i.p.x+=breeze*i.uv.y;
                    i.p.z+=i.uv.y*cos(_SkyTime*2+i.p.x);
                    o.w=mul(unity_ObjectToWorld,i.p).xyz;
                }
                o.p=UnityObjectToClipPos(i.p);
                o.n=UnityObjectToWorldNormal(i.n);
                o.uv=i.uv;
                return o;
            }
            float hash(float2 p) { return frac(52.982*frac(dot(floor(p),float2(.06711,.00584)))); }
            float noise(float2 p)
            {
                float2 f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),
                            lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);
            }
            fixed4 frag(v i):SV_Target
            {
                float3 ray=i.w-_WorldSpaceCameraPos;
                float d=length(ray);
                ray/=max(d,.01);
                float3 sun=normalize(float3(-.43,.7,-.53));
                float dusk=smoothstep(44,119,_SkyTime);
                float3 horizon=lerp(float3(.72,.87,1),float3(1,.61,.42),dusk);
                if (_Kind==4)
                {
                    float2 coord=ray.xz/(abs(ray.y)+.16)+_SkyTime*float2(.007,.001);
                    float mist=noise(coord*2)+.44*noise(coord*5)+.24*noise(coord*12+_SkyTime*.04);
                    float cloud=smoothstep(.8,1.2,mist)*smoothstep(.0,.17,abs(ray.y));
                    float3 sky=lerp(horizon,lerp(float3(.025,.38,.87),float3(.31,.18,.53),dusk),saturate(abs(ray.y)*2));
                    sky=lerp(sky,lerp(float3(.84,.89,.99),1,smoothstep(1,1.38,mist)),cloud);
                    float3 sunDir=normalize(lerp(sun,float3(-.58,.094,-.74),dusk));
                    float sunlight=saturate(dot(ray,sunDir));
                    sky+=float3(1,.75,.34)*(pow(sunlight,31)*.63+smoothstep(.9981,.9985,sunlight));
                    sky*=lerp(1,float3(1,.81,.72),cloud*dusk);
                    return fixed4(sky,1);
                }
                if (_Kind==2)
                {
                    float2 q=i.w.xz;
                    q.x+=_SkyTime*.55*sign(q.y);
                    float ripple=sin(q.y*19+sin(q.x*5+_SkyTime)+sin(q.y*4+_SkyTime));
                    float edge=abs(abs(q.y)-16);
                    float foam=smoothstep(1.18,1.36,edge+.07*ripple);
                    float3 surf=lerp(float3(.03,.48,.71),float3(.18,.84,.83),noise(q*float2(.56,2.9)));
                    surf+=.4*smoothstep(.9,1,ripple)*smoothstep(.37,.65,noise(q*2));
                    return fixed4(lerp(surf,1,foam),1);
                }
                if (_Kind==1 || _Kind==6)
                {
                    // Fade architecture between the lens and the player's shoulders.
                    float back=distance(_SkyHero.xyz,_WorldSpaceCameraPos)-d;
                    float fade=smoothstep(-.2,1.1,back);
                    clip(1.0-fade*.97-hash(i.p.xy));
                }
                if (_Kind==6)
                {
                    float shade=.91+.09*sin(i.w.x*3+i.w.z*5+_SkyTime);
                    return fixed4(lerp(i.c.rgb*shade,horizon,smoothstep(13,105,d)*.85),1);
                }
                float3 n=normalize(i.n);
                float3 c=_Color.rgb;
                if (_Kind==3)
                {
                    c*=tex2D(_MainTex,i.uv).rgb;
                    float2 tile=i.w.xz*float2(1.8,2.8);
                    tile.x+=.5*fmod(floor(tile.y),2);
                    float2 seam=abs(frac(tile)-.5);
                    float gap=smoothstep(.435,.5,max(seam.x,seam.y));
                    float path=1-smoothstep(.05,.21,c.g-c.r);
                    float grass=noise(i.w.xz*float2(33,26))-.5;
                    c*=.89+.17*noise(i.w.xz*.36)+.17*grass;
                    c*=1-.24*gap*path*(1-smoothstep(7,21,d));
                    c+=.055*noise(i.w.xz*6)*(1-path)*float3(.73,1,.07);
                    c*=lerp(1,float3(.83,.91,1.1),smoothstep(26,50,i.w.z));
                    c*=lerp(1,float3(1.14,.86,.79),smoothstep(26,50,-i.w.z));
                }
                else if (_Kind!=5)
                {
                    float ndl=dot(n,sun);
                    float edge=pow(1-saturate(dot(-ray,n)),3);
                    float lit=.63+.18*n.y+.13*smoothstep(-.18,.02,ndl)+.28*max(0,ndl);
                    c*=lerp(float3(.72,.85,1.18),float3(1.06,1.02,.92),saturate(lit))*lit;
                    if(_Kind==1)
                    {
                        float2 blocks=float2(abs(n.x)>.64?i.w.z:i.w.x,i.w.y)*float2(1.7,3.5);
                        blocks.x+=.5*fmod(floor(blocks.y),2);
                        float grout=smoothstep(.456,.50,max(abs(frac(blocks.x)-.5),abs(frac(blocks.y)-.5)));
                        float stone=smoothstep(.49,.74,_Color.r)*(1-smoothstep(.4,.9,abs(n.y)));
                        c*=1+stone*(noise(floor(blocks))*.102-.073-grout*.21)*(1-smoothstep(10,35,d));
                        c*=.9+.1*noise(i.w.xz*2+i.w.y);
                    }
                    else
                    {
                        c*=.96+.07*noise(float2(45*i.w.x+23*i.w.z,i.w.y*111));
                        c*=1-.32*smoothstep(.71,1,1-abs(dot(n,ray)));
                    }
                    c+=float3(.17,.15,.08)*edge*saturate(n.y+.4);
                }
                c*=lerp(1,float3(1.1,.78,.73),dusk);
                return fixed4(lerp(c,horizon,smoothstep(12,124,d)*.83),1);
            }
            ENDCG
        }
    }
}
