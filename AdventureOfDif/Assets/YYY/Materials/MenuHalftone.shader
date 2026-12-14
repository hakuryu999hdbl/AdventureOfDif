Shader "UI/Dif/Menu Halftone"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original artwork", 2D) = "white" {}
        [Enum(Top,0,Right,1)] _Edge ("Edge", Float) = 0
        _Ink ("Ink", Color) = (0.118,0.118,0.118,1)
        _Spacing ("Dot spacing", Range(6,32)) = 14
        _Width ("Transition width", Range(30,240)) = 128
        _Offset ("Edge offset", Range(-100,100)) = 0
        _Travel ("Wave speed", Range(-500,500)) = 215
        _Drift ("Dot speed", Range(-80,80)) = 18
        _Length ("Wave length", Range(160,1200)) = 540
        _Pulse ("Radius variation", Range(0,0.6)) = 0.39
        _Phase ("Start phase", Range(0,1)) = 0
        [NoScaleOffset] _CrossTex ("Cross pattern", 2D) = "black" {}
        _CrossColor ("Cross tint", Color) = (0.17,0.17,0.17,1)
        _CrossSpacing ("Cross spacing", Range(40,140)) = 68
        _CrossSpeed ("Cross speed", Range(-120,120)) = 36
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _CrossTex;
            half4 _CrossColor;
            float _CrossSpacing, _CrossSpeed;
            half4 _Ink;
            float _Edge, _Spacing, _Width, _Offset, _Travel, _Drift, _Length, _Pulse, _Phase;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Match the two sprite silhouettes in top-left coordinates.
                // Measure the stretched rect so the dots stay round on wide screens.
                float2 uv = float2(i.uv.x, 1.0 - i.uv.y);
                float height = lerp(279.8172, 720.0, _Edge);
                float2 pixel = max(fwidth(uv), 0.000001);
                float2 size = height * float2(pixel.y / pixel.x, 1);
                float2 p = uv * size;
                float top = 0.64 - 0.43 * uv.x - 0.21 * smoothstep(0.47, 0.88, uv.x);
                float right = 0.82 - 0.66 * uv.y;
                // Positive distance points into the dark panel.
                float depth = lerp((top - uv.y) * size.y,
                                   (uv.x - right) * size.x * 0.82, _Edge) + _Offset;
                float2 direction = normalize(lerp(float2(1, -0.095), float2(-0.66 * size.x, size.y), _Edge));
                float along = dot(p, direction);

                // A slow moving diamond lattice carries a faster wave of expanding dots.
                float2 grid = (p - direction * (_Time.y * _Drift)) / _Spacing;
                grid = float2(grid.x + grid.y, grid.y - grid.x) * 0.70710678;
                float dist = length(frac(grid + 0.5) - 0.5);
                float wave = (along - _Time.y * _Travel) / _Length + _Phase;
                float pulse = 0.74 * cos(6.2831853 * wave)
                            + 0.26 * cos(6.2831853 * (2.4 * wave + 0.37));
                float band = depth / _Width;
                float radius = 0.36 + band + _Pulse * pulse;
                // Let the crest close even the diagonal gaps, then clear the trough.
                radius = 0.82 * smoothstep(0.04, 0.68, radius) - 0.05;
                float aa = max(0.006, 0.6 * pixel.y * height / _Spacing);
                float dots = 1.0 - smoothstep(radius - aa, radius + aa, dist);

                // Fade the ends of the top strip only.
                float fade = 1.0 - smoothstep(0.82, 1.0, uv.y);
                fade *= 1.0 - smoothstep(0.86, 0.99, uv.x);
                half4 result = half4(_Ink.rgb, dots * _Ink.a * lerp(fade, 1.0, _Edge));
                // The transition tile has two staggered rows. Scroll up-left
                // independently of the dots, fading into the solid side of the edge.
                if (_Edge > 0.5)
                {
                    float2 crossUV = (p + _Time.y * _CrossSpeed * 0.70710678) / (2.0 * _CrossSpacing);
                    half pattern = tex2D(_CrossTex, crossUV).r;
                    half mask = smoothstep(0.48, 1.18, band);
                    result.rgb = lerp(_Ink.rgb, _CrossColor.rgb, pattern * mask * _CrossColor.a);
                }
                return result * i.color;
            }
            ENDCG
        }
    }
}
