Shader "Capy/FoliageWind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _WindSpeed ("Wind Speed", Float) = 1.85
        _WindStrength ("Wind Strength (px)", Float) = 10.0
        _PhaseOffset ("Phase Offset", Float) = 0.0
        _AnchorTop ("Anchor Top (1=hanging, 0=rooted bottom)", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
            half _WindSpeed;
            half _WindStrength;
            half _PhaseOffset;
            half _AnchorTop;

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
                half flex = lerp(v.uv.y, 1.0h - v.uv.y, _AnchorTop);
                flex = flex * flex;
                half t = _Time.y * _WindSpeed + _PhaseOffset;
                half gust = sin(t) * 0.72h + sin(t * 2.31h + 1.4h) * 0.28h;
                float4 pos = v.vertex;
                pos.x += gust * _WindStrength * flex;
                pos.y += cos(t * 1.45h) * (_WindStrength * 0.18h) * flex;
                o.pos = UnityObjectToClipPos(pos);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv) * i.color;
                return tex;
            }
            ENDCG
        }
    }
}
