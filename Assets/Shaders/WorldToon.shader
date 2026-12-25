// 손님과 단색 상자(다른 장소)용 카툰 칠: 빛과 그늘이 두 단계로 나뉘고 색이 선명함. 가게와 골목은 WorldReal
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
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "OutsideTint.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Shade;
            half _Cutoff, _Saturation, _Bright;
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
            half4 frag(Varyings i, half face : VFACE) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                half3 n = normalize(i.normalWS) * (face > 0 ? 1 : -1);
                half3 c = max(0, lerp(dot(tex.rgb, half3(0.3,0.59,0.11)).xxx, tex.rgb, _Saturation));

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
