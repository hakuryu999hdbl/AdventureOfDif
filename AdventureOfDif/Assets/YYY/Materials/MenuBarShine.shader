Shader "UI/Dif/Menu Bar Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("UnderBar sprite", 2D) = "white" {}
        _ShineColor ("Shine tint", Color) = (1,0.87,0.93,0.88)
        _Duration ("Sweep seconds", Range(0.4,4)) = 1.45
        _Pause ("Pause seconds", Range(0,5)) = 1.1
        _Length ("Peak length", Range(0.06,0.5)) = 0.26
        _Thickness ("Core thickness", Range(0.1,0.9)) = 0.46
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
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _ShineColor;
            float _Duration, _Pause, _Length, _Thickness;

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
                // Use the original alpha and pink chroma to exclude the black print.
                half4 art = tex2D(_MainTex, i.uv);
                half mask = smoothstep(0.60, 0.98, art.a) * smoothstep(0.36, 0.56, art.r - art.g);
                float x = i.uv.x;
                // Both edges of HomePage_04 in source pixels, measured from the top.
                float top = 44.0 - 43.0 * x;
                float bottom = max(56.0 - 22.0 * x, 42.5 + 10.0 * (x - 0.76));
                float y = ((1.0 - i.uv.y) * 183.0 - top) / (bottom - top);

                float period = _Duration + _Pause;
                float t = saturate(frac(_Time.y / period) * period / _Duration);
                float center = lerp(-0.09, 1.09, t);
                float stretch = 4.0 * t * (1.0 - t);
                float extent = 0.5 * _Length * stretch * stretch;
                float dx = x - center + (y - 0.5) * 0.009;
                float end = max(abs(dx) - extent, 0.0);
                float2 q = float2(end / 0.009, (y - 0.5) * 2.0 / _Thickness);
                float d = dot(q,q);
                float core = 1.0 - smoothstep(0.28, 1.3, d);
                float glow = exp2(-0.45 * d);
                float intensity = (0.65 * core + 0.35 * glow) * smoothstep(0.0, 0.3, stretch);
                return half4(_ShineColor.rgb, _ShineColor.a * mask * intensity) * i.color;
            }
            ENDCG
        }
    }
}
