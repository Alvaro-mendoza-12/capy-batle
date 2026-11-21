Shader "Capy/Water2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mask / Noise", 2D) = "white" {}
        _Color ("Shallow Tint", Color) = (0.145, 0.945, 0.847, 0.78)
        _DeepColor ("Deep Tint", Color) = (0.09, 0.48, 0.65, 0.88)
        _FoamColor ("Foam Color", Color) = (0.91, 1.0, 0.98, 0.92)
        _FlowDir ("Flow XY (x=horiz, y=vert)", Vector) = (0.0, -0.55, 0.0, 0.0)
        _RippleScale ("Ripple Frequency", Float) = 14.0
        _IsWaterfall ("Waterfall Mode (0=pool, 1=fall)", Float) = 0.0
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
            fixed4 _Color;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            half4 _FlowDir;
            half _RippleScale;
            half _IsWaterfall;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half2 uv = i.uv;
                half t = _Time.y;
                half2 centered = uv * 2.0h - 1.0h;
                half dist = length(centered);
                half shapeMask = lerp(smoothstep(1.0h, 0.62h, dist),
                    smoothstep(0.0h, 0.16h, uv.x) * smoothstep(1.0h, 0.84h, uv.x) *
                    smoothstep(0.0h, 0.12h, uv.y) * smoothstep(1.0h, 0.88h, uv.y),
                    _IsWaterfall);

                half2 flowUv = uv + _FlowDir.xy * t;
                half waveA = sin(flowUv.y * _RippleScale + sin(flowUv.x * 9.0h + t * 1.9h) * 1.5h);
                half waveB = cos((uv.x * 11.0h - t * 2.2h) + sin(uv.y * 13.0h + t * 1.4h));
                half caustic = pow(saturate(0.5h + 0.28h * waveA + 0.24h * waveB), 4.0h);

                half streak = pow(saturate(sin(uv.x * 26.0h + sin(uv.y * 8.0h - t * 7.5h)) * 0.5h + 0.5h), 3.0h) *
                              saturate(0.55h + 0.45h * sin(uv.y * 22.0h + t * 9.0h));
                half edgeFoam = lerp(smoothstep(0.62h, 0.86h, dist) * (0.55h + 0.45h * sin(atan2(centered.y, centered.x) * 8.0h + t * 2.5h)),
                    smoothstep(0.24h, 0.0h, uv.y) * (0.65h + 0.35h * sin(uv.x * 32.0h + t * 11.0h)),
                    _IsWaterfall);

                fixed3 col = lerp(_DeepColor.rgb, _Color.rgb, saturate(0.35h + 0.45h * uv.y + caustic * 0.35h));
                half foamAmt = saturate(lerp(caustic * 0.55h + edgeFoam * 0.65h, streak * 0.72h + edgeFoam * 0.9h, _IsWaterfall));
                col = lerp(col, _FoamColor.rgb, foamAmt * 0.78h);

                fixed alpha = shapeMask * lerp(_Color.a, 0.92h, foamAmt) * i.color.a;
                return fixed4(col * i.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
