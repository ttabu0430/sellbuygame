// 시간에 따른 바깥 색 (SkyTime.cs). WorldToon과 WorldReal이 같이 씀
// 1에서 뺀 값이라 안 정해 주면 그대로. 가게 안과 다른 장소(z 32m 너머)는 안 바뀜
#ifndef OUTSIDE_TINT
#define OUTSIDE_TINT
float4 _OutsideDim;
half3 OutsideTint(float3 p)
{
    float3 q = max(float3(-4.05, -9, -5.7) - p, p - float3(6, 3.1, 9.65)); // 가게 상자 밖이면 양수
    return 1 - _OutsideDim.rgb * smoothstep(0, 0.6, max(q.x, max(q.y, q.z))) * step(p.z, 32);
}
#endif
