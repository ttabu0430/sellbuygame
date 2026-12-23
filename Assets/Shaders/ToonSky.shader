// 하늘색 그라데이션 + 밑이 평평한 뭉게구름 (천천히 흘러감) + 밤의 별과 달
// 시간에 따른 색은 SkyTime.cs가 바꿔 줌. 재질에 적힌 색은 한낮
Shader "Custom/ToonSky"
{
    Properties
    {
        _Top ("위쪽", Color) = (0.22,0.56,0.98,1)
        _Bottom ("지평선", Color) = (0.78,0.95,1,1)
        [HDR] _Cloud ("구름", Color) = (1.6,1.6,1.6,1)
        [HDR] _CloudShade ("구름 그늘", Color) = (1.05,1.12,1.25,1)
        _Drift ("구름 빠르기 (도/초)", Float) = 0.7
        _Night ("밤 (별·달)", Range(0,1)) = 0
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
            float _Drift, _Night;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }
            float H(float x) { return frac(sin(x * 91.17) * 4375.85); }

            // 구름 한 겹: 하늘을 n칸으로 나눠 칸마다 하나씩. 크기·높이는 칸마다 다름
            half3 Clouds(half3 c, float az, float el, float n, float seed, float2 size, float2 height, float fade)
            {
                float W = 360 / n, cell = floor(az / W);
                for (int k = -1; k <= 1; k++)
                {
                    float id = fmod(cell + k + n, n) + seed, s = lerp(size.x, size.y, H(id + 3));
                    float2 q = float2(az - (cell + k + 0.3 + 0.4 * H(id)) * W, el - lerp(height.x, height.y, H(id + 7))) / s;
                    if (H(id + 11) > 0.5) q.x = -q.x; // 절반은 좌우를 뒤집어 모양이 덜 되풀이되게
                    float r = min(min(length(q - float2(0, 0.35)) - 0.95, length(q - float2(1.15, 0.05)) - 0.65), min(length(q - float2(-1.2, 0)) - 0.6, length(q - float2(0.6, 0.55)) - 0.7));
                    r = min(r, length(q - float2(1.9, -0.15)) - lerp(0.1, 0.42, H(id + 13)));
                    float aa = fwidth(el) / s + 0.004;
                    float in0 = smoothstep(aa, -aa, r) * smoothstep(-0.45 - aa, -0.45 + aa, q.y);
                    c = lerp(c, lerp(_CloudShade.rgb, _Cloud.rgb, smoothstep(-0.16 - aa, -0.16 + aa, q.y)), in0 * fade);
                }
                return c;
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float el = asin(clamp(d.y, -1, 1)) * 57.3, az = atan2(d.x, d.z) * 57.3 + 180;
                half3 c = lerp(_Bottom.rgb, _Top.rgb, smoothstep(-2, 55, el));

                if (_Night > 0.01)
                {
                    // 별: 하늘을 3도 칸으로 나눠 몇 칸에만 하나씩
                    float row = floor(el / 3); // 줄마다 폭을 한 번만 맞춰서 별이 비스듬히 늘어나지 않음
                    float2 g = float2(az * max(0.2, cos((row + 0.5) * 3 / 57.3)), el) / 3, f = frac(g) - 0.5; float id = floor(g.x) * 37 + row * 113;
                    float star = length(f - (float2(H(id), H(id + 5)) - 0.5) * 0.7), aa = fwidth(el) / 3 + 0.002, size = lerp(0.02, 0.05, H(id + 9));
                    c += smoothstep(size + aa, size - aa, star) * step(0.62, H(id + 2)) * smoothstep(2, 14, el) * _Night * half3(0.75, 0.8, 0.95);
                    // 달: 가게 창 너머(동쪽)로 떠오름
                    float2 m = float2((az - 256) * cos(el / 57.3), el - lerp(-6, 17, _Night));
                    float e = fwidth(el), moon = smoothstep(e, -e, length(m) - 2.6), mark = smoothstep(e, -e, min(length(m - float2(0.8, 0.7)) - 0.7, length(m + float2(0.9, 0.6)) - 0.5));
                    c += half3(0.25, 0.3, 0.5) * 0.25 * _Night * smoothstep(9, 2.6, length(m)); // 달무리
                    c = lerp(c, lerp(half3(1.0, 0.94, 0.74), half3(0.8, 0.74, 0.58), mark), moon * smoothstep(0, 0.3, _Night));
                }

                // 멀리 작은 구름은 느리게, 가까운 큰 구름은 빠르게 흘러 깊이가 느껴짐
                float far = fmod(az + _Time.y * _Drift * 0.4, 360), near = fmod(az + _Time.y * _Drift, 360);
                c = Clouds(c, far, el, 20, 40, float2(1.1, 2.0), float2(7, 15), 0.6);
                c = Clouds(c, near, el, 15, 0, float2(2.4, 4.4), float2(13, 30), 1);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
