Shader "UI/Dif/CG Room"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [KeywordEnum(Title,Card,Strip,Background)] _Layer ("Layer", Float) = 0
        _Tint ("Effect color", Color) = (1,0.85,0.95,0.75)
        _Speed ("Cycles per second", Range(-1,1)) = 0.2
        _Sweep ("Sweep fraction", Range(0.1,1)) = 0.3
        _Width ("Shine width", Range(0.01,0.15)) = 0.055
        _Slant ("Shine slant", Range(-0.5,0.5)) = 0.15
        _Amplitude ("Background motion", Range(0,0.04)) = 0.014
        [HideInInspector] _ClipRect ("Clip", Vector) = (-32767,-32767,32767,32767)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _LAYER_TITLE _LAYER_CARD _LAYER_STRIP _LAYER_BACKGROUND
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            half4 _Tint;
            float4 _ClipRect;
            float _Speed, _Sweep, _Width, _Slant, _Amplitude;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                float2 screen : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.local = v.vertex.xy;
                o.screen = ComputeScreenPos(o.position).xy / o.position.w;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float phase = frac(_Time.y * _Speed);
                #if defined(_LAYER_STRIP)
                    // Match the original 1280 x 720 layout and 45-degree bars.
                    float2 p = (uv - float2(0.31505, 0.60714)) * float2(1280, 51.17);
                    p.x = (frac(p.x / 79.21 - phase + 0.5) - 0.5) * 79.21;
                    float2 d = abs(p);
                    float edge = max(abs(d.x - d.y) - 5.17, d.x + d.y - 28.0);
                    float coverage = 1.0 - smoothstep(-0.85, 0.85, edge);
                    half4 col = i.color;
                    col.rgb = lerp(col.rgb, _Tint.rgb, coverage * _Tint.a * smoothstep(0.27, 0.33, uv.x));
                #elif defined(_LAYER_BACKGROUND)
                    // Move the printed halftone in the lower gradient, pinning the edges.
                    float band = smoothstep(0, 0.14, uv.y) * (1.0 - smoothstep(0.32, 0.62, uv.y));
                    float wave = cos(6.2831853 * (uv.x * 1.65 - phase));
                    uv.y += band * wave * _Amplitude;
                    half4 col = tex2D(_MainTex, uv) * i.color;
                    col.rgb += col.rgb * _Tint.rgb * (_Tint.a * band * (0.5 + 0.5 * wave));
                #else
                    // One continuous sweep across the grid, local coordinates for the title.
                    #if defined(_LAYER_CARD)
                        float2 pos = i.screen;
                    #else
                        float2 pos = uv;
                    #endif
                    float margin = abs(_Slant) * 0.5 + _Width * 2.5;
                    float center = lerp(-margin, 1.0 + margin, saturate(phase / _Sweep));
                    float d = (pos.x - (pos.y - 0.5) * _Slant - center) / _Width;
                    float shine = 0.68 * (1.0 - smoothstep(0.18, 0.88, abs(d)))
                                + 0.32 * (1.0 - smoothstep(0.0, 2.4, abs(d)));
                    half4 col = tex2D(_MainTex, uv) * i.color;
                    col.rgb += (1.0 - col.rgb) * _Tint.rgb * (_Tint.a * shine);
                #endif
                #ifdef UNITY_UI_CLIP_RECT
                    col.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
