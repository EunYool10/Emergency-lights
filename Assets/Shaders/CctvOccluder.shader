// 보이지 않지만 뒤에 있는 것을 가리는 벽
Shader "Changbyeon/CCTV Occluder"
{
    SubShader
    {
        Tags { "Queue"="Geometry-10" }
        Cull Off ZWrite On ColorMask 0
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "StageUI.cginc"
            fixed4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }
}
