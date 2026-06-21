Shader "Custom/ParallaxBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Range(0, 0.05)) = 0.0
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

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
                float4 color : COLOR;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _BlurSize;
            float4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float b = _BlurSize;
                
                fixed4 col = fixed4(0,0,0,0);
                
                // 9-tap Box/Gaussian-like blur
                col += tex2D(_MainTex, uv + float2(-b, -b)) * 0.0625;
                col += tex2D(_MainTex, uv + float2( 0, -b)) * 0.125;
                col += tex2D(_MainTex, uv + float2( b, -b)) * 0.0625;
                
                col += tex2D(_MainTex, uv + float2(-b,  0)) * 0.125;
                col += tex2D(_MainTex, uv + float2( 0,  0)) * 0.25;
                col += tex2D(_MainTex, uv + float2( b,  0)) * 0.125;
                
                col += tex2D(_MainTex, uv + float2(-b,  b)) * 0.0625;
                col += tex2D(_MainTex, uv + float2( 0,  b)) * 0.125;
                col += tex2D(_MainTex, uv + float2( b,  b)) * 0.0625;
                
                return col * i.color;
            }
            ENDCG
        }
    }
}
