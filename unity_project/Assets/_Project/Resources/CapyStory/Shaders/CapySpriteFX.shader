Shader "Capy/SpriteFX"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashAmount ("Hit Flash", Range(0, 1)) = 0
        _FlashColor ("Flash Color", Color) = (1, 0.96, 0.88, 1)
        _RimColor ("Rim Glow", Color) = (1, 0.86, 0.45, 0)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0
        _Desaturate ("Desaturate", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            half _FlashAmount;
            fixed4 _FlashColor;
            fixed4 _RimColor;
            half _RimStrength;
            half _Desaturate;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                if (_Desaturate > 0.001)
                {
                    half luma = dot(c.rgb, half3(0.299, 0.587, 0.114));
                    c.rgb = lerp(c.rgb, half3(luma * 0.88, luma * 0.92, luma * 1.05), _Desaturate);
                }
                if (_RimStrength > 0.001 && c.a > 0.08)
                {
                    float2 stepUv = _MainTex_TexelSize.xy * 2.0;
                    half nAlpha = tex2D(_MainTex, i.uv + float2(stepUv.x, 0)).a
                                * tex2D(_MainTex, i.uv - float2(stepUv.x, 0)).a
                                * tex2D(_MainTex, i.uv + float2(0, stepUv.y)).a
                                * tex2D(_MainTex, i.uv - float2(0, stepUv.y)).a;
                    half edgeMask = saturate((1.0 - nAlpha) * _RimStrength);
                    c.rgb = lerp(c.rgb, _RimColor.rgb, edgeMask * _RimColor.a);
                }
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _FlashAmount);
                return c;
            }
            ENDCG
        }
    }
}
