Shader "Changbyeon/Stage Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _Strength ("Noise, scanline, flicker", Vector) = (0.02,0.07,0.03,0)
        _Band ("Band progress, strength", Vector) = (1,0,0,0)
        _Seed ("Seed", Float) = 0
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
            float4 _Strength, _Band;
            float _Seed;

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * float2(1672, 941);
                float grain = hash21(floor(p * 0.75) + _Seed * 13.7);
                float streak = step(0.9975, hash21(float2(floor(p.y * 0.5), _Seed))) *
                    smoothstep(0.45, 1, hash21(float2(floor(p.x / 9), _Seed + floor(p.y * 0.5))));
                float scan = 0.5 + 0.5 * sin(p.y * 2.0943951);
                float dark = _Strength.y * scan + _Strength.z * hash11(_Seed + 2);
                float y = 1 - _Band.x * 1.2;
                float band = smoothstep(0.05, 0, abs(i.uv.y - y)) * _Band.y;
                float light = grain * grain * _Strength.x * 0.35 + streak * _Strength.x * 1.5
                    + band * (0.15 + 0.5 * hash21(float2(floor(p.x / 5), floor(p.y / 2) + _Seed)));
                return float4(light * float3(0.9, 0.85, 1.1), dark);
            }
            ENDCG
        }
    }
}
