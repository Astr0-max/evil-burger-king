// White phosphor night vision look with a three-hole goggle mask.
// Used on a full screen RawImage that shows the camera RenderTexture.
Shader "Hidden/NVG/WhitePhosphor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Screen Texture", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Gain ("Gain (brightness)", Range(1, 25)) = 7
        _PhosphorColor ("Phosphor Color", Color) = (0.55, 0.82, 1, 1)
        _Glow ("Glow Strength", Range(0, 3)) = 1.1
        _Noise ("Noise", Range(0, 1)) = 0.1
        _Vignette ("Edge Vignette", Range(0, 1)) = 0.65
        _CenterRadius ("Center Hole Radius", Range(0.1, 1)) = 0.44
        _SideRadius ("Side Hole Radius", Range(0.1, 1)) = 0.4
        _SideOffset ("Side Hole Offset", Range(0.3, 1.5)) = 0.81
        _Aspect ("Screen Aspect", Float) = 1.777
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Opaque" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _Gain;
            float _Glow;
            float _Noise;
            float _Vignette;
            float _CenterRadius;
            float _SideRadius;
            float _SideOffset;
            float _Aspect;
            fixed4 _PhosphorColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float Lum(float3 c)
            {
                return dot(c, float3(0.299, 0.587, 0.114));
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            // how bright a pixel looks through the goggles (gain + lift so dark areas show)
            float Response(float l)
            {
                return saturate(pow(saturate(l * _Gain), 0.72));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 texel = _MainTex_TexelSize.xy;

                // scene brightness with gain
                float base = Response(Lum(tex2D(_MainTex, uv).rgb));

                // glow halo around bright spots (lamps, flashes)
                float halo = 0;
                for (int k = 0; k < 12; k++)
                {
                    float a = k * 0.5235988; // 30 degrees
                    float2 dir = float2(cos(a), sin(a));
                    float l1 = Lum(tex2D(_MainTex, uv + dir * texel * 5.0).rgb);
                    float l2 = Lum(tex2D(_MainTex, uv + dir * texel * 14.0).rgb);
                    float l3 = Lum(tex2D(_MainTex, uv + dir * texel * 30.0).rgb);
                    halo += Response(l1) * 0.5 + Response(l2) * 0.3 + Response(l3) * 0.2;
                }
                halo /= 12.0;

                float bright = saturate(base + halo * halo * _Glow);

                // grain, stronger in dark areas
                float g = Hash21(floor(uv * _ScreenParams.xy) + frac(_Time.y) * 91.7) - 0.5;
                bright = saturate(bright + g * _Noise * (1.0 - 0.6 * bright));

                // white phosphor ramp: dark blue-ish, pale blue mid, white hot spots
                float3 tint = _PhosphorColor.rgb;
                float3 darkCol = tint * 0.035;
                float3 midCol = tint * 0.92;
                float3 col = lerp(darkCol, midCol, saturate(bright));
                float whiteMix = smoothstep(0.55, 0.95, bright);
                col = lerp(col, float3(1.0, 1.0, 1.0), whiteMix * 0.75);

                // three hole goggle mask (center circle + 2 side circles cut by screen edge)
                float2 p = (uv - 0.5) * float2(_Aspect, 1.0);
                p.y -= 0.005;

                float dCenter = length(p) - _CenterRadius;
                float dLeft = length(p - float2(-_SideOffset, 0.0)) - _SideRadius;
                float dRight = length(p - float2(_SideOffset, 0.0)) - _SideRadius;
                float d = min(dCenter, min(dLeft, dRight));

                float mask = 1.0 - smoothstep(-0.007, 0.007, d);

                // darken near the rims of the holes
                float inner = saturate(-d / 0.14);
                float vig = lerp(1.0, 0.45 + 0.55 * smoothstep(0.0, 1.0, inner), _Vignette);

                col *= mask * vig;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
