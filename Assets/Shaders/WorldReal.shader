// 가게 건물과 마을의 벽·바닥·지붕·문·간판용 실사 칠: 색 + 요철 + 금속·그늘·광택 그림
// 아이템·가구는 URP Lit을 그대로 쓰고, 여기는 저녁이면 가게 밖만 어두워지는 기능이 더 있음 (OutsideTint.hlsl)
Shader "Custom/WorldReal"
{
    Properties
    {
        [MainTexture] _BaseMap ("색", 2D) = "white" {}
        [MainColor] _BaseColor ("색 곱하기", Color) = (1,1,1,1)
        [NoScaleOffset] [Normal] _BumpMap ("요철", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap ("금속(R) 그늘(G) 광택(A)", 2D) = "white" {}
        _Cutoff ("알파 잘라내기", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("안 그릴 면", Float) = 2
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
        TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
        CBUFFER_START(UnityPerMaterial)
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
        void ClipAlpha(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff); }
        ENDHLSL

        Pass
        {
            Name "WorldReal"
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
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, i.uv);
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv));
                half3 side = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(bump.x * i.tangentWS.xyz + bump.y * side + bump.z * i.normalWS) * (face > 0 ? 1 : -1);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = 1;

                SurfaceData s = (SurfaceData)0;
                s.albedo = tex.rgb; s.alpha = 1;
                s.metallic = mask.r; s.occlusion = mask.g; s.smoothness = mask.a;
                return half4(UniversalFragmentPBR(d, s).rgb * OutsideTint(i.positionWS), 1);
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
