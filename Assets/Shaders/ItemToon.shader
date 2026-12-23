// 아이템용 카툰 칠: 빛과 그늘이 두 단계로 딱 나뉘고, 어두운 곳에서도 색이 묻히지 않게 바닥 밝기를 둠
// 윤곽선은 모델에 들어 있는 뒤집은 껍데기(1번 재질)가 그림
Shader "Custom/ItemToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("색표", 2D) = "white" {}
        [MainColor] _BaseColor ("색", Color) = (1,1,1,1)
        _Floor ("그늘 밝기", Range(0,1)) = 0.5
        _Max ("가장 밝을 때", Range(0.5,2)) = 1.05
        _Edge ("빛과 그늘의 경계", Range(0,1)) = 0.3
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "ItemToon"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Floor, _Max, _Edge;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half3 Step2(Light l, half3 n)
            {
                half lit = smoothstep(_Edge - 0.03, _Edge + 0.03, dot(n, l.direction));
                return l.color * (lit * l.distanceAttenuation * l.shadowAttenuation);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 sum = max(SampleSH(n), _Floor);
                sum += Step2(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), n);

                InputData inputData = (InputData)0; // 아래 LIGHT_LOOP가 이 이름을 씀
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    sum += Step2(GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1)), n);
                LIGHT_LOOP_END
                #endif

                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                return half4(c * min(sum, _Max), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
