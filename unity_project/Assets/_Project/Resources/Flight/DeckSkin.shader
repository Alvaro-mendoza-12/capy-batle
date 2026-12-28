Shader "Capy/AlisiosDeck"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct InputDeck { float4 p:POSITION; float3 n:NORMAL; half4 c:COLOR; };
            struct PixelDeck { float4 pos:SV_POSITION; half3 n:TEXCOORD0; half3 c:COLOR; };
            PixelDeck vert(InputDeck v) {
                PixelDeck o;
                o.pos=UnityObjectToClipPos(v.p);
                o.n=UnityObjectToWorldNormal(v.n);
                o.c=v.c.rgb;
                return o;
            }
            half4 frag(PixelDeck i):SV_Target {
                half3 n=normalize(i.n);
                half l=dot(n,normalize(half3(.48,.86,.5)));
                half edge=pow(1-saturate(abs(n.z)),3);
                half3 sun=lerp(half3(.52,.63,.85),half3(1.16,1.09,.98),smoothstep(-.14,.04,l));
                half3 color=i.c*(sun+.17*saturate(l));
                color+=edge*(.04+.16*saturate(n.y+.3))*half3(.45,1,1);
                #if defined(UNITY_COLORSPACE_GAMMA)
                color=LinearToGammaSpace(color);
                #endif
                return half4(color,1);
            }
            ENDCG
        }
    }
}
