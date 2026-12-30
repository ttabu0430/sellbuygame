// 금색 체스 말 전용: 실사 칠(WorldReal) 위에 유리 같은 투명막. 가게 안에는 비칠 만한 밝은 것이 없어 창문 모양 빛을 셰이더 안에서 만들어 비춤
Shader "Custom/ChessGlass"
{
    Properties
    {
        [MainTexture] _BaseMap ("색", 2D) = "white" {}
        [MainColor] _BaseColor ("색 곱하기", Color) = (1,1,1,1)
        [NoScaleOffset] [Normal] _BumpMap ("요철", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap ("금속(R) 그늘(G) 광택(A)", 2D) = "white" {}
        _Cutoff ("알파 잘라내기", Range(0,1)) = 0
        [Toggle(_TALL_LIGHT)] _TallLight ("곧은 기둥에 세로로 긴 빛 (퀸)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("안 그릴 면", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ChessGlass"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _TALL_LIGHT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
            CBUFFER_START(UnityPerMaterial) // WorldReal과 같은 순서 (그림자·깊이 패스를 같이 씀)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 tangentWS : TEXCOORD2; float3 positionWS : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            // dir 쪽에 있는 네모난 빛 (half 크기 size, bars면 창살이 있음)
            half Window(float3 r, float3 dir, float2 size, half bars)
            {
                dir = normalize(dir);
                float d = dot(r, dir);
                if (d < 0.05) return 0;
                float3 x = normalize(cross(float3(0, 1, 0), dir)), y = cross(dir, x);
                float2 p = float2(dot(r, x), dot(r, y)) / d, a = abs(p), w = fwidth(p) + 0.04;
                half2 box = 1 - smoothstep(size - w, size + w, a);
                half2 bar = lerp(1, smoothstep(0.03, 0.03 + w, a), bars);
                return box.x * box.y * bar.x * bar.y;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, i.uv);
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv));
                half3 side = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(bump.x * i.tangentWS.xyz + bump.y * side + bump.z * i.normalWS);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = 1;

                SurfaceData s = (SurfaceData)0;
                s.albedo = tex.rgb; s.alpha = 1;
                s.metallic = mask.r; s.occlusion = mask.g; s.smoothness = max(mask.a, 0.8);
                half3 c = UniversalFragmentPBR(d, s).rgb;

                // 유리막: 요철을 조금만 따라가 매끈하게 비침
                half3 n = normalize(lerp(normalize(i.normalWS), d.normalWS, 0.5));
                half nv = saturate(dot(n, d.viewDirectionWS));
                float3 r = reflect(-d.viewDirectionWS, n);
                half light = Window(r, float3(-0.75, 0.75, -0.45), float2(0.34, 0.5), 1) * 1.0
                           + Window(r, float3(0.9, 0.5, -0.35), float2(0.12, 0.6), 0) * 0.7
                           + Window(r, float3(0.35, 0.7, 0.8), float2(0.5, 0.18), 0) * 0.6;
                #if _TALL_LIGHT // 곧은 기둥은 위에서 내려다보면 늘 아래쪽을 비춰서 위의 창문이 안 비침: 눈높이 아래에 세로로 긴 빛을 하나만 은은하게 둠 (여러 줄은 과했음)
                float3 low = float3(r.x, r.y + 0.25, r.z);
                float high = TransformWorldToObject(i.positionWS).y;
                half shaft = smoothstep(0.050, 0.053, high) * (1 - smoothstep(0.088, 0.091, high)); // 퀸 모델의 기둥 높이 (왕관과 받침까지 하얘지지 않게)
                light += shaft * Window(low, float3(-0.85, 0, -0.5), float2(0.13, 0.75), 0) * 0.5;
                light = min(light, 1);
                #endif
                half edge = pow(1 - nv, 4);
                half open = lerp(0.35, 1, mask.g); // 파인 곳은 덜 비침
                c *= 0.9;
                c += light * open * (0.75 + edge) * lerp(half3(1, 1, 1), tex.rgb * 1.6, 0.25);
                c += edge * open * 0.35 * half3(1, 0.93, 0.8); // 유리 가장자리의 밝은 테
                return half4(c, 1);
            }
            ENDHLSL
        }
        UsePass "Custom/WorldReal/SHADOWCASTER"
        UsePass "Custom/WorldReal/DEPTHONLY"
        UsePass "Custom/WorldReal/DEPTHNORMALS"
    }
}
