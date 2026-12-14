Shader "UI/Dif/Menu Logo Shine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Logo sprite", 2D) = "white" {}
        _ShineColor ("Shine tint", Color) = (1,0.92,0.98,0.9)
        _Duration ("Sweep seconds", Range(0.4,4)) = 1.35
        _Pause ("Pause seconds", Range(0,12)) = 4.5
        _Width ("Band width", Range(0.01,0.15)) = 0.054
        _Slant ("Horizontal tilt across height", Range(-0.6,0.6)) = 0.24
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
            float _Duration, _Pause, _Width, _Slant;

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
                half4 art = tex2D(_MainTex, i.uv);
                // Start after the title entrance and clear both corners before wrapping.
                float period = _Duration + _Pause;
                float t = saturate((frac(_Time.y / period) * period - _Pause) / _Duration);
                float margin = 0.5 * abs(_Slant) + 2.5 * _Width;
                float center = lerp(-margin, 1.0 + margin, t);
                float d = (i.uv.x - (i.uv.y - 0.5) * _Slant - center) / _Width;
                float core = 1.0 - smoothstep(0.18, 0.88, abs(d));
                float halo = 1.0 - smoothstep(0.0, 2.4, abs(d));
                float glint = 1.0 - smoothstep(0.0, 0.22, abs(d + 1.18));

                // Let the silver lettering catch more light than the dark outline.
                half reflectance = 0.14 + 0.86 * smoothstep(0.06, 0.43, art.g);
                half shine = (0.68 * core + 0.32 * halo + 0.26 * glint) * reflectance;
                art.rgb += (1.0 - art.rgb) * _ShineColor.rgb * (_ShineColor.a * shine);
                return art * i.color;
            }
            ENDCG
        }
    }
}
