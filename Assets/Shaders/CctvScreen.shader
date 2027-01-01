Shader "Changbyeon/CCTV Screen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Feed", 2D) = "black" {}
        _Mask ("Tube mask", 2D) = "white" {}
        _Signal ("Noise, tear, dim, flicker", Vector) = (0.1,0,0,1)
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "StageUI.cginc"
            sampler2D _MainTex, _Mask;
            float4 _Signal;
            float _Seed;

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float slice = floor(uv.y * 26 + hash11(_Seed) * 9);
                float cut = step(0.6, hash21(float2(slice, _Seed))) * (hash21(float2(_Seed, slice)) - 0.5) * 2;
                uv.x += cut * _Signal.y + (hash21(float2(floor(uv.y * 335), _Seed)) - 0.5) * 0.0022 * _Signal.w;

                // 오래된 카메라처럼 윤곽이 번집니다.
                float2 s = float2(1.25 / 415, 0.8 / 335);
                float3 c = tex2D(_MainTex, uv).rgb * 0.36;
                c += (tex2D(_MainTex, uv + float2(s.x, 0)).rgb + tex2D(_MainTex, uv - float2(s.x, 0)).rgb) * 0.19;
                c += (tex2D(_MainTex, uv + float2(0, s.y)).rgb + tex2D(_MainTex, uv - float2(0, s.y)).rgb) * 0.13;
                float grain = hash21(floor(uv * float2(415, 335)) + _Seed * 17.3) - 0.5;
                float light = dot(c, float3(0.3, 0.5, 0.2));
                c += grain * _Signal.x * (0.10 + light * 1.3) * float3(0.95, 0.9, 1.1);

                float scan = 0.5 + 0.5 * sin(i.uv.y * 335 * 2.0943951);
                c *= 0.93 + 0.10 * scan;
                float roll = frac(i.uv.y + _Seed * 0.0065);
                c *= 1 + _Signal.w * (0.07 * smoothstep(0.86, 0.93, roll) * smoothstep(1.0, 0.94, roll)
                    + 0.035 * (hash11(_Seed + 5) - 0.5));
                c *= 1 - _Signal.z;
                float2 v = i.uv - 0.5;
                c *= 1.04 - 0.5 * dot(v, v);
                return fixed4(max(c, 0), tex2D(_Mask, i.uv).a) * i.color;
            }
            ENDCG
        }
    }
}
