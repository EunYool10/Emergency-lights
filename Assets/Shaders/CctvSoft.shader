// 바닥 그늘과 작은 표시등에 쓰는 둥근 점
Shader "Changbyeon/CCTV Soft Dot"
{
    Properties { _Color ("Color", Color) = (0,0,0,0.6) _Edge ("Softness", Range(0.05,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent-10" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "StageUI.cginc"
            float4 _Color;
            float _Edge;
            fixed4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv - 0.5) * 2;
                return fixed4(_Color.rgb, _Color.a * (1 - smoothstep(1 - _Edge, 1, r)));
            }
            ENDCG
        }
    }
}
