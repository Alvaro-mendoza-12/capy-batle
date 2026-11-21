Shader "Capy/RefugeMotion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Refuge", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;

            struct VertexInput { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Varyings Vertex(VertexInput v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float Ellipse(float2 p, float2 center, float2 extent)
            {
                return 1 - smoothstep(.55, 1, length((p - center) / extent));
            }

            fixed4 Fragment(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = float2(uv.x, 1 - uv.y);
                float t = _Time.y;
                float upper = Ellipse(p, float2(.912,.255), float2(.036,.034));
                float lower = Ellipse(p, float2(.887,.392), float2(.060,.054));
                float pipe = Ellipse(p, float2(.898,.545), float2(.020,.033));
                float pool = Ellipse(p, float2(.840,.574), float2(.147,.036));
                float fall = saturate(upper + lower + pipe);
                float flowers = saturate(Ellipse(p,float2(.750,.414),float2(.052,.028)) +
                    Ellipse(p,float2(.289,.496),float2(.049,.024)) +
                    Ellipse(p,float2(.877,.846),float2(.095,.055)) +
                    Ellipse(p,float2(.117,.065),float2(.064,.042)));
                float willow = saturate(Ellipse(p,float2(.256,.105),float2(.240,.135)) +
                    Ellipse(p,float2(.959,.090),float2(.120,.120)));
                float curtain = Ellipse(p, float2(.146,.423), float2(.094,.024)) * smoothstep(.406,.439,p.y);
                float lantern = saturate(Ellipse(p,float2(.634,.385),float2(.026,.031)) +
                    Ellipse(p,float2(.326,.429),float2(.026,.024)) +
                    Ellipse(p,float2(.539,.426),float2(.025,.028)) +
                    Ellipse(p,float2(.950,.615),float2(.040,.031)));

                float wind = sin(t*1.7 + p.x*13 + p.y*9);
                uv.x += wind * (.0056*willow + .0031*flowers + .0037*curtain + .002*lantern);
                uv.y += cos(t*1.1 + p.y*14) * (.0031*flowers + .0017*curtain);
                uv.y += fall * (.0044*sin(p.y*153 + t*8.8) + .0019*sin(p.x*132 - t*12));
                uv.x += pool * sin(p.y*169 + t*5.0) * .0071;
                fixed4 result = tex2D(_MainTex, uv) * i.color;
                float turquoise = smoothstep(-.055,.025,result.g-result.r) * smoothstep(.23,.53,result.g);
                float streak = pow(saturate(sin(p.y*243 - t*12 + sin(p.x*181)*1.8)), 6);
                float caustic = pow(saturate(sin(p.y*185 + p.x*29 - t*4.5)), 8);
                result.rgb = saturate(result.rgb + float3(.15,.24,.22) * turquoise * (fall*streak + pool*caustic*.62));
                result.rgb += lantern * (.038 + .030*sin(t*5.3 + p.x*70)) * float3(1,.60,.24);
                return result;
            }
            ENDCG
        }
    }
}
