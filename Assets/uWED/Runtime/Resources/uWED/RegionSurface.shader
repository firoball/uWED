// Textured region surface of the map view. UVs hold map view coordinates; _UvRowU and _UvRowV map
// them to texels, counted from the top left of the texture and wrapping at its size.
Shader "Hidden/uWED/RegionSurface"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _UvRowU;
            float4 _UvRowV;
            float _Brightness;
            float4 _TintColor;
            float _TintFactor;
            float _Alpha;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 texel : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = float3(v.uv, 1.0);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.texel = float2(dot(p, _UvRowU.xyz), dot(p, _UvRowV.xyz));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texel * _MainTex_TexelSize.xy;
                uv = frac(float2(uv.x, 1.0 - uv.y));

                float3 color = tex2D(_MainTex, uv).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                // The editor UI expects gamma encoded colors.
                color = LinearToGammaSpace(color);
            #endif
                color = saturate(color * max(_Brightness, 0.0));
                color = lerp(color, _TintColor.rgb, _TintFactor);
                return float4(color, _Alpha);
            }
            ENDCG
        }
    }
}
