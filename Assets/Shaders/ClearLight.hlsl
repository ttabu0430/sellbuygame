// 유리(Glass)와 병 속 액체(Liquid)가 함께 쓰는 빛. soft = 고르게 퍼진 밝기, shine = 빛이 작고 또렷하게 맺히는 점
void ClearLight(float3 positionWS, float4 positionCS, float3 n, float3 v, float sharp, out half3 soft, out half3 shine)
{
    InputData inputData = (InputData)0; // LIGHT_LOOP_BEGIN이 이 이름을 씀
    inputData.positionWS = positionWS;
    inputData.normalWS = n;
    inputData.viewDirectionWS = v;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    Light sun = GetMainLight();
    soft = SampleSH(n) + sun.color * sun.distanceAttenuation * saturate(dot(n, sun.direction) * 0.5 + 0.5);
    shine = 0; // 해는 가게 안까지 안 들어오므로 등불만
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, positionWS);
        half3 power = l.color * l.distanceAttenuation;
        soft += power * saturate(dot(n, l.direction) * 0.5 + 0.5);
        shine += power * pow(saturate(dot(n, normalize(l.direction + v))), sharp);
    LIGHT_LOOP_END
    #endif
    soft /= 1 + 0.45 * soft;
}
