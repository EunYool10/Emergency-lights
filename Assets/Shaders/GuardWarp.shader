Shader "Changbyeon/Guard Warp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Guard", 2D) = "white" {}
        _WeightsA ("Head, side hair, back hair", 2D) = "black" {}
        _WeightsB ("Bangs, front lock, breath", 2D) = "black" {}
        _Eyelids ("Eyelid frames", 2D) = "black" {}
        _Gaze ("Gaze mask", 2D) = "black" {}
        _Pose ("Head angle, yaw, breath", Vector) = (0,0,0,0)
        _Hair ("Side, back, lock, bangs", Vector) = (0,0,0,0)
        _Eyes ("Lid frame, gaze x, gaze y", Vector) = (0,0,0,0)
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
            sampler2D _MainTex, _WeightsA, _WeightsB, _Eyelids, _Gaze;
            float4 _Pose, _Hair, _Eyes;

            static const float2 Size = float2(768, 997);
            static const float2 Pivot = float2(520, 530);
            static const float2 Face = float2(420, 370);
            static const float2 EyeOrigin = float2(270, 270);
            static const float2 EyeSize = float2(300, 160);

            float2 toUV(float2 p) { return float2(p.x / Size.x, 1 - p.y / Size.y); }

            // 그림 위의 점 p가 지금 자세에서 얼마나 옮겨지는지 (픽셀, 아래쪽이 +)
            float2 offsetAt(float2 p)
            {
                float2 uv = saturate(toUV(p));
                float3 a = tex2D(_WeightsA, uv).rgb;
                float3 b = tex2D(_WeightsB, uv).rgb;
                float2 r = p - Pivot;
                float s, c;
                sincos(_Pose.x, s, c);
                float2 d = (float2(c * r.x - s * r.y, s * r.x + c * r.y) - r) * a.r;
                float2 f = (p - Face) / float2(190, 210);
                d.x -= _Pose.y * a.r * (0.35 + 0.65 * exp(-dot(f, f)));
                d.y -= _Pose.z * max(b.b, a.r * 0.45);
                d.x += a.g * _Hair.x + a.b * _Hair.y + b.g * _Hair.z + b.r * _Hair.w;
                return d;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = float2(i.uv.x, 1 - i.uv.y) * Size;
                float2 q = p - offsetAt(p);
                q = p - offsetAt(q);

                float2 e = (q - EyeOrigin) / EyeSize;
                bool inEyes = all(e > 0) && all(e < 1);
                if (inEyes && _Eyes.x < 0.5)
                    q -= _Eyes.yz * tex2Dlod(_Gaze, float4(e.x, 1 - e.y, 0, 0)).r;

                fixed4 col = tex2Dlod(_MainTex, float4(toUV(q), 0, 0));
                if (inEyes && _Eyes.x > 0.5)
                {
                    float top = _Eyes.x > 1.5 ? 0.0 : 0.5;
                    fixed4 lid = tex2Dlod(_Eyelids, float4(e.x, top + (1 - e.y) * 0.5, 0, 0));
                    col.rgb = lerp(col.rgb, lid.rgb, lid.a);
                }
                if (any(q < 0) || any(q > Size)) col.a = 0;
                return col * i.color;
            }
            ENDCG
        }
    }
}
