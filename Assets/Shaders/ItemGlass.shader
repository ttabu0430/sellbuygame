// 아이템용 카툰 유리: 속이 비치는 단색 면 + 보는 각도가 비스듬한 가장자리는 더 진하게
// 안쪽 벽을 먼저 옅게 칠하고 그 위에 앞쪽 벽을 칠함. 앞쪽 벽은 깊이를 써서, 뒤에 그리는 윤곽선(Item_GlassOutline)이 병 속에 비치지 않게 함
Shader "Custom/ItemGlass"
{
    Properties
    {
        [MainTexture] _BaseMap ("색표", 2D) = "white" {}
        [MainColor] _BaseColor ("색", Color) = (1,1,1,1)
        _Alpha ("진하기", Range(0,1)) = 0.3
        _Rim ("가장자리 진하기", Range(0,1)) = 0.45
        _Shine ("흰 줄 진하기", Range(0,1)) = 0.85
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Alpha, _Rim, _Shine;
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

        half4 Glass(Varyings i, half amount)
        {
            half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
            half3 n = normalize(i.normalWS);
            half facing = abs(dot(n, normalize(GetWorldSpaceViewDir(i.positionWS))));
            half shine = step(0.93, min(c.r, min(c.g, c.b)));                // 색표의 흰색 = 비친 빛
            half rim = smoothstep(0.55, 0.15, facing) * _Rim;
            half light = saturate(max(dot(SampleSH(n), 0.333), 0.55) + 0.45 * step(0.3, dot(n, GetMainLight().direction)));
            return half4(c * lerp(light, 1, shine), lerp((_Alpha + rim) * amount, _Shine, shine));
        }
        ENDHLSL

        Pass // 안쪽 벽
        {
            Name "Back"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return Glass(i, 0.6); }
            ENDHLSL
        }
        Pass // 앞쪽 벽
        {
            Name "Front"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return Glass(i, 1); }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
