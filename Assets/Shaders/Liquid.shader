// 병 속의 술과 우유: 뒤에 있는 것이 액체 색으로 물들어 비치고, 두꺼운 가운데는 진하고 얇은 가장자리는 맑음
// 유리 뒷면(2990) → 액체(3000) → 액체 위 흔적(3005) → 유리 앞면(3010) → 겉의 흔적(3020) 순서로 그림
Shader "Custom/Liquid"
{
    Properties
    {
        [MainColor] _Body ("속 색", Color) = (0.5,0.2,0.05,1)
        _Absorb ("비치는 빛을 먹는 정도 (빨강·초록·파랑)", Vector) = (0.5,2,5,0)
        _Cloud ("흐린 정도", Float) = 0.7
        _Bend ("휘어 보이는 정도", Range(0,0.1)) = 0.03
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Liquid"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "ClearLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Body;
                float4 _Absorb;
                float _Cloud, _Bend;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float thick = saturate(dot(n, v)); // 정면으로 볼수록 두꺼움

                half3 light, shine;
                ClearLight(i.positionWS, i.positionCS, n, v, 1, light, shine);

                half3 behind = SampleSceneColor(GetNormalizedScreenSpaceUV(i.positionCS) - TransformWorldToViewDir(n).xy * _Bend);
                half cloud = 1 - exp(-_Cloud * thick);
                return half4(behind * exp(-_Absorb.rgb * thick) * (1 - cloud) + _Body.rgb * light * cloud, 1);
            }
            ENDHLSL
        }
    }
}
