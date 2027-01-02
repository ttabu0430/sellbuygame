// 3D 손님용 만화풍 칠: 납작한 색 + 두 단계 명암 + 진한 윤곽선 ("아주 매끈" 그림체). 색 그림에 먹선이 그려져 있음
Shader "Custom/CustomerToon"
{
    Properties
    {
        [MainTexture] _BaseMap ("색", 2D) = "white" {}
        _Shade ("어두운 색의 그늘", Color) = (0.70,0.60,0.62,1)
        _ShadeLight ("밝은 색(살·소매)의 그늘", Color) = (0.89,0.74,0.64,1)
        _Bright ("전체 밝기", Range(0,2)) = 1
        _Line ("윤곽선 색", Color) = (0.07,0.035,0.025,1)
        _Width ("윤곽선 굵기 (m)", Range(0,0.02)) = 0.0036
        [HideInInspector] _BaseColor ("색 곱하기", Color) = (1,1,1,1)
        [HideInInspector] _Cutoff ("알파 잘라내기", Float) = 0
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
            half4 _BaseColor, _Shade, _ShadeLight, _Line;
            half _Cutoff, _Bright;
            float _Width;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
        Varyings Make(Attributes v, float push)
        {
            Varyings o;
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz) + o.normalWS * push;
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "CustomerToon"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            Varyings vert(Attributes v) { return Make(v, 0); }
            half4 frag(Varyings i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 n = normalize(i.normalWS);
                // 빛은 늘 보는 쪽 왼쪽 위에서 오는 것으로 침: 그림처럼 누가 어디에 서도 얼굴이 밝고 오른쪽 아래가 그늘짐
                half3 eye = GetWorldSpaceNormalizeViewDir(i.positionWS), up = half3(0,1,0), left = normalize(cross(up, eye));
                half d = dot(n, normalize(eye * 0.75 + up * 0.55 + left * 0.55));
                half soft = max(fwidth(d), 0.004); // 경계는 또렷하되 계단지지 않게
                half3 shade = lerp(_Shade.rgb, _ShadeLight.rgb, smoothstep(0.3, 0.6, dot(c, half3(0.3, 0.59, 0.11))));
                half3 k = lerp(shade, 1, smoothstep(0.15 - soft, 0.15 + soft, d));
                return half4(c * k * _Bright * OutsideTint(i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Varyings vert(Attributes v)
            {
                float far = distance(TransformObjectToWorld(v.positionOS.xyz), GetCameraPositionWS());
                Varyings o = Make(v, _Width * clamp(far / 2.6, 0.4, 4)); // 멀어져도 선이 사라지지 않게
                float4 back = TransformWorldToHClip(o.positionWS - GetWorldSpaceNormalizeViewDir(o.positionWS) * 0.022); // 접힌 살을 뚫고 나오지 않게 깊이만 뒤로
                o.positionCS.z = back.z / back.w * o.positionCS.w;
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(_Line.rgb * OutsideTint(i.positionWS), 1); }
            ENDHLSL
        }
        UsePass "Custom/WorldToon/ShadowCaster"
        UsePass "Custom/WorldToon/DepthOnly"
        UsePass "Custom/WorldToon/DepthNormals"
    }
}
