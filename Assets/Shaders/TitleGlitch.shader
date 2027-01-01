Shader "Changbyeon/Title Glitch"
{
    Properties
    {
        [PerRendererData] _MainTex ("Title", 2D) = "white" {}
        _Glitch ("RGB split px, tear px, noise, seed", Vector) = (0,0,0,0)
        _Visible ("Visible", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "StageUI.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Glitch;
            float _Visible;

            float4 title(float2 uv)
            {
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                c.a *= all(uv >= 0) && all(uv <= 1);
                return float4(c.rgb * c.a, c.a);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float px = _MainTex_TexelSize.x, seed = _Glitch.w;

                // 높이가 다른 몇 구간만 가로로 어긋납니다.
                float band = floor(uv.y * 19 + hash11(seed) * 5);
                float pick = hash21(float2(band, seed));
                float shift = step(0.72, pick) * (hash21(float2(seed, band)) - 0.5) * 2;
                uv.x += shift * _Glitch.y * px;

                float split = _Glitch.x * px;
                float4 r = title(uv + float2(split, 0)), g = title(uv), b = title(uv - float2(split, 0));
                float4 col = float4(r.r, g.g, b.b, max(g.a, max(r.a, b.a)));
                col *= _Visible;

                float2 edge = saturate(min(i.uv + 0.08, 1.08 - i.uv) * float2(8, 6));
                float row = floor(i.uv.y * 110);
                float streak = step(0.90, hash21(float2(row, seed + 3))) *
                    hash21(float2(floor(i.uv.x * 90 + row * 7), seed)) * edge.x * edge.y;
                col.rgb += streak * _Glitch.z * float3(0.42, 0.36, 0.55);
                return col;
            }
            ENDCG
        }
    }
}
