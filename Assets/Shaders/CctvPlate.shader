Shader "Changbyeon/CCTV Plate"
{
    Properties { _MainTex ("Corridor", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Background" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "StageUI.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb, 1); }
            ENDCG
        }
    }
}
