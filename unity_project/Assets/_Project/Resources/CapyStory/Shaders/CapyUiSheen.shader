Shader "Capy/UiSheen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SheenColor ("Sheen Color", Color) = (1, 0.95, 0.72, 0.45)
        _SheenSpeed ("Sheen Speed", Range(0, 4)) = 0.75
        _SheenWidth ("Sheen Width", Range(0.04, 0.6)) = 0.16
        _SheenIntensity ("Sheen Intensity", Range(0, 1.5)) = 0.65
        _ReducedMotion ("Reduced Motion", Range(0, 1)) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _SheenColor;
            half _SheenSpeed;
            half _SheenWidth;
            half _SheenIntensity;
            half _ReducedMotion;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.texcoord) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif

                if (_ReducedMotion < 0.5 && _SheenIntensity > 0.001 && c.a > 0.05)
                {
                    float phase = frac(_Time.y * _SheenSpeed) * 2.4 - 0.7;
                    float diag = i.texcoord.x + i.texcoord.y * 0.45;
                    float dist = abs(diag - phase);
                    float band = smoothstep(_SheenWidth, 0.0, dist);
                    c.rgb += _SheenColor.rgb * (band * _SheenColor.a * _SheenIntensity * c.a);
                }
                return c;
            }
            ENDCG
        }
    }
}
