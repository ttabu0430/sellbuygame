// 배경·가구·인물용 카툰 칠: 빛과 그늘이 두 단계로 나뉘고 색이 선명함
// 윤곽선은 아이템(ItemToon)에만 있음 → 물건이 배경에서 눈에 띄게
Shader "Custom/WorldToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("텍스처", 2D) = "white" {}
        [MainColor] _BaseColor ("색", Color) = (1,1,1,1)
        _Cutoff ("알파 잘라내기", Range(0,1)) = 0
        _Saturation ("채도", Range(0,2)) = 1.2
        _Shade ("그늘 색", Color) = (0.78,0.76,0.86,1)
        _Bright ("전체 밝기", Range(0,2)) = 1.2
        [Toggle(_PLASTER)] _Plaster ("회벽 질감 (실내 벽)", Float) = 0
        [NoScaleOffset] _PlasterMap ("회벽 그림 (회색 = 그대로)", 2D) = "gray" {}
        _PlasterSize ("그림 한 장의 크기 (m)", Float) = 8
        _PlasterPower ("질감 세기", Range(0,3)) = 1
        _LowTint ("벽 아래쪽 색", Color) = (1,1,1,1)
        _LowHeight ("벽 아래쪽 높이 (m)", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_PlasterMap); SAMPLER(sampler_PlasterMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Shade;
            half _Cutoff, _Saturation, _Bright, _PlasterPower;
            half4 _LowTint;
            float _PlasterSize, _LowHeight;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            return o;
        }
        // 시간에 따른 바깥 색 (SkyTime.cs). 1에서 뺀 값이라 안 정해 주면 그대로. 가게 안과 다른 장소(z 32m 너머)는 안 바뀜
        float4 _OutsideDim;
        half3 OutsideTint(float3 p)
        {
            float3 q = max(float3(-4.05, -9, -5.7) - p, p - float3(6, 3.1, 9.65)); // 가게 상자 밖이면 양수
            return 1 - _OutsideDim.rgb * smoothstep(0, 0.6, max(q.x, max(q.y, q.z))) * step(p.z, 32);
        }
        void ClipAlpha(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff); }
        ENDHLSL

        Pass
        {
            Name "WorldToon"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma shader_feature_local_fragment _PLASTER
            half4 frag(Varyings i, half face : VFACE) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                half3 n = normalize(i.normalWS) * (face > 0 ? 1 : -1);
                half3 c = max(0, lerp(dot(tex.rgb, half3(0.3,0.59,0.11)).xxx, tex.rgb, _Saturation));

                #if defined(_PLASTER)
                // 벽이 어느 쪽을 보든 세계 좌표로 입혀서, 벽마다 늘어나거나 끊기지 않음
                float3 p = i.positionWS / _PlasterSize; half3 an = abs(n);
                float2 wuv = an.x > 0.6 ? p.zy + 0.37 : an.z > 0.6 ? p.xy : p.xz + 0.61;
                half wall = SAMPLE_TEXTURE2D(_PlasterMap, sampler_PlasterMap, wuv).r * 2 - 1;
                c *= 1 + wall * _PlasterPower;
                c *= lerp(_LowTint.rgb, 1, max(step(_LowHeight, i.positionWS.y), step(0.6, an.y)));
                #endif

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half lit = smoothstep(0.02, 0.10, dot(n, sun.direction)) * smoothstep(0.35, 0.65, sun.shadowAttenuation);
                half3 light = sun.color * lit * 0.55;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                half3 lamps = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                    lamps += l.color * (l.distanceAttenuation * smoothstep(-0.05, 0.35, dot(n, l.direction)) * smoothstep(0.2, 0.8, l.shadowAttenuation));
                LIGHT_LOOP_END
                #endif
                light += 0.62 * (1 - exp(-lamps * 3.5));

                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = lerp(1, SampleAmbientOcclusion(inputData.normalizedScreenSpaceUV), 0.7);
                #endif
                half up = 0.94 + 0.06 * n.y; // 윗면이 살짝 더 밝아 모양이 읽힘
                return half4(c * (_Shade.rgb * up * ao + light) * _Bright * OutsideTint(i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            Varyings vert(Attributes v)
            {
                Varyings o = Vert(v);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - o.positionWS);
                #else
                float3 dir = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, dir)));
                return o;
            }
            half4 frag(Varyings i) : SV_Target { ClipAlpha(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half frag(Varyings i) : SV_Target { ClipAlpha(i.uv); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i, half face : VFACE) : SV_Target { ClipAlpha(i.uv); return half4(normalize(i.normalWS) * (face > 0 ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
