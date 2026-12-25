// 맑은 유리와 물: 정면은 투명하고, 비스듬히 보이는 가장자리에만 주변이 비침
// 비친 만큼 뒤가 가려지므로(더하지 않고 바꿈) 테두리가 하얗게 타지 않음
Shader "Custom/Glass"
{
    Properties
    {
        [MainColor] _BaseColor ("유리 색 (알파 = 진한 정도)", Color) = (0.92,0.97,1,0.02)
        _Edge ("가장자리에 비치는 정도", Range(0,1)) = 0.6
        _Shine ("등불이 맺히는 밝기", Range(0,4)) = 1.5
        _Bend ("뒤가 휘어 보이는 정도 (병 뒷면에만)", Range(0,0.1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("안 그릴 면", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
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
                half4 _BaseColor;
                half _Edge, _Shine;
                float _Bend;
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
            half4 frag(Varyings i, half face : VFACE) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.normalWS) * (face > 0 ? 1 : -1);
                half3 soft, shine;
                ClearLight(i.positionWS, i.positionCS, n, v, 500, soft, shine);
                float front = saturate(dot(n, v));
                half edge = (0.04 + 0.96 * pow(1 - front, 5)) * _Edge;
                half tint = 1 - pow(saturate(1 - _BaseColor.a), 1 / max(front, 0.15)); // 비스듬할수록 유리를 길게 지나 색이 짙어짐
                half3 around = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap, reflect(-v, n), 1), _GlossyEnvironmentCubeMap_HDR);
                half clear = (1 - edge) * (1 - tint);
                half3 c = around * edge + _BaseColor.rgb * soft * tint * (1 - edge) + shine * _Shine;
                if (_Bend <= 0) return half4(c, 1 - clear);
                half3 behind = SampleSceneColor(GetNormalizedScreenSpaceUV(i.positionCS) - TransformWorldToViewDir(n).xy * _Bend);
                return half4(c + behind * clear, 1);
            }
            ENDHLSL
        }
    }
}
