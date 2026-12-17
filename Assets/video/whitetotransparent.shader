Shader "Custom/WhiteToTransparent"
{
    Properties
    {
        _MainTex ("Render Texture", 2D) = "white" {}
        _Threshold ("White Threshold", Range(0.0, 1.0)) = 0.92
        _Smoothness ("Edge Smoothness", Range(0.001, 0.5)) = 0.08
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }
        LOD 100

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Threshold;
            float _Smoothness;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);

                // Calcule à quel point le pixel est proche du blanc pur (1, 1, 1)
                // min(r, min(g, b)) est élevé uniquement si R, G et B sont tous proches de 1
                float whiteness = min(col.r, min(col.g, col.b));

                // 0 = blanc (transparent), 1 = non-blanc (opaque)
                float alpha = 1.0 - smoothstep(_Threshold - _Smoothness, _Threshold, whiteness);

                col.a *= alpha;
                return col;
            }
            ENDCG
        }
    }
}