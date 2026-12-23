// 3D 글자(TextMesh)용 셰이더. 기본 글꼴 셰이더는 깊이 검사를 안 해서 벽 너머 글자가 보이므로,
// 깊이 검사(ZTest LEqual)를 켜서 벽에 가려지게 함
Shader "Custom/Text3D"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Color ("Text Color", Color) = (1,1,1,1)
        _Shadow ("글자 그림자 (손님 이름표만)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Lighting Off
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        // 그림자: 화면에서 오른쪽 아래로 조금 밀어 어둡게 먼저 그림 (밝은 하늘·구름 앞에서도 읽히게)
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            float _Shadow;
            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.pos.xy += float2(_ScreenParams.y / _ScreenParams.x, -_ProjectionParams.x) * 0.005 * o.pos.w;
                if (_Shadow < 0.01) o.pos = float4(2, 2, 2, 1); // 안 쓰면 화면 밖으로
                o.uv = uv;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(0.1, 0.07, 0.05, tex2D(_MainTex, i.uv).a * _Shadow); }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = i.color;
                c.a *= tex2D(_MainTex, i.uv).a;
                return c;
            }
            ENDCG
        }
    }
}
