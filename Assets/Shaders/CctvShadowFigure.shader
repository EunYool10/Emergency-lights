Shader "Changbyeon/CCTV Shadow Figure"
{
    Properties
    {
        _Color ("Body", Color) = (0.018, 0.015, 0.028, 1)
        _Haze ("Haze", Color) = (0.10, 0.09, 0.15, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" }
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vertFigure
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color, _Haze;
            struct v2f { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
            v2f vertFigure(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.depth = -UnityObjectToViewPos(vertex).z;
                return o;
            }
            // 멀수록 복도의 뿌연 빛에 조금 묻힙니다.
            fixed4 frag(v2f i) : SV_Target { return lerp(_Color, _Haze, saturate((i.depth - 1) / 11)); }
            ENDCG
        }
    }
}
