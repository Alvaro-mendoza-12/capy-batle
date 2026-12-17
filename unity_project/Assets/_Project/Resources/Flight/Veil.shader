Shader "Capy/Veil"
{
    Properties { _Color("Tint",Color)=(1,1,1,1) _Storm("Storm",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Storm, _SkyTime, _SkyBase;
            struct v { float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float cap:TEXCOORD2; };
            v vert(appdata_base i)
            {
                v o; o.p=UnityObjectToClipPos(i.vertex); o.uv=i.texcoord;
                o.cap=abs(i.normal.y);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;return o;
            }
            fixed4 frag(v i):SV_Target
            {
                if (_Storm<.5) return fixed4(_Color.rgb,_Color.a*(1-smoothstep(.09,.5,length(i.uv-.5))));
                clip(.5-i.cap);
                i.w.y-=_SkyBase;
                float phase=sin(29*i.w.y-_SkyTime*5+sin(4*i.w.x+i.w.z));
                float crest=pow(saturate(phase),10);
                float bands=.6+.4*sin(i.w.x*1.4+i.w.z+_SkyTime*3);
                return fixed4(lerp(_Color.rgb,float3(.13,.98,1),saturate(crest+1-smoothstep(.08,.28,i.w.y))),
                    (.21+.1*bands+.21*crest+.6*(1-smoothstep(0,.32,i.w.y)))*(1-smoothstep(2,8,i.w.y)));
            }
            ENDCG
        }
    }
}
