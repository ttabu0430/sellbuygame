// 맑은 하늘색 그라데이션 + 밑이 평평한 뭉게구름
Shader "Custom/ToonSky"
{
    Properties
    {
        _Top ("위쪽", Color) = (0.22,0.56,0.98,1)
        _Bottom ("지평선", Color) = (0.78,0.95,1,1)
        [HDR] _Cloud ("구름", Color) = (1.6,1.6,1.6,1)
        [HDR] _CloudShade ("구름 그늘", Color) = (1.05,1.12,1.25,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top, _Bottom, _Cloud, _CloudShade;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }
            float H(float x) { return frac(sin(x * 91.17) * 4375.85); }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float el = asin(clamp(d.y, -1, 1)) * 57.3, az = atan2(d.x, d.z) * 57.3 + 180;
                half3 c = lerp(_Bottom.rgb, _Top.rgb, smoothstep(-2, 55, el));
                const float W = 24; float cell = floor(az / W);
                for (int k = -1; k <= 1; k++)
                {
                    float id = fmod(cell + k + 15, 15), s = lerp(2.6, 4.6, H(id + 3));
                    float2 q = float2(az - (cell + k + 0.3 + 0.4 * H(id)) * W, el - lerp(15, 30, H(id + 7))) / s;
                    float r = min(min(length(q - float2(0, 0.35)) - 0.95, length(q - float2(1.15, 0.05)) - 0.65), min(length(q - float2(-1.2, 0)) - 0.6, length(q - float2(0.6, 0.55)) - 0.7));
                    float aa = fwidth(el) / s + 0.004;
                    float in0 = smoothstep(aa, -aa, r) * smoothstep(-0.45 - aa, -0.45 + aa, q.y);
                    c = lerp(c, lerp(_CloudShade.rgb, _Cloud.rgb, smoothstep(-0.16 - aa, -0.16 + aa, q.y)), in0);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
