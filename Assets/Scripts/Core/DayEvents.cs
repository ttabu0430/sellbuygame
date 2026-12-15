using UnityEngine;

// 중반 사건: 5일차부터 아침마다 15% 확률로 하나 (일주일에 한 번쯤). 같은 사건은 연달아 안 나옴
// - 축제: 그날 하루 사러 온 손님이 20% 더 비싸게 삼
// - 도둑: 밤사이 가방의 싼 물건 하나 또는 돈 일부를 훔쳐 감. 신뢰가 60 이상이면 경비가 막아 줌
// 상태는 GameManager.eventDay / eventKind (저장됨)
public static class DayEvents
{
    public const int None = 0, Festival = 1, Thief = 2;
    public const int FromDay = 5;
    public const float Chance = 0.15f;
    public const float FestivalMul = 1.2f;
    public const int GuardTrust = 60;

    public static bool IsFestival(GameManager gm) => gm.eventKind == Festival && gm.eventDay == gm.day;

    // 잠자고 일어난 아침 (GameManager.Sleep). 생긴 일을 알리는 글을 돌려줌 (없으면 null)
    public static string OnMorning(GameManager gm)
    {
        if (gm.day < FromDay || Random.value >= Chance) return null;
        int kind = gm.eventKind == Festival ? Thief : gm.eventKind == Thief ? Festival : Random.value < 0.5f ? Festival : Thief;
        gm.eventDay = gm.day;
        gm.eventKind = kind;
        return kind == Festival ? "오늘은 마을 축제 날이에요! 손님들이 물건을 20% 더 비싸게 사 가요" : Steal(gm);
    }

    static string Steal(GameManager gm)
    {
        if (gm.trust >= GuardTrust) return "밤사이 도둑이 들었지만 경비가 쫓아냈어요 (신뢰 덕분)";
        // 싼 물건 하나 (손에 든 것 말고), 가방이 비었거나 반반 확률로 돈 일부
        Item pick = null;
        foreach (var it in gm.bag)
            if (it != gm.heldItem && it.SellPrice > 0 && (pick == null || it.SellPrice < pick.SellPrice)) pick = it;
        if (pick != null && (gm.gold <= 0 || Random.value < 0.5f))
        {
            gm.RemoveItem(pick);
            return $"밤사이 도둑이 들어 {pick.Name}을(를) 훔쳐 갔어요\n<size=18>신뢰가 {GuardTrust} 이상이면 경비가 막아 줘요</size>";
        }
        int lost = Mathf.Min(150, Mathf.RoundToInt(gm.gold * 0.1f));
        if (lost <= 0) return "밤사이 도둑이 들었지만 훔쳐 갈 게 없었어요";
        gm.gold -= lost;
        return $"밤사이 도둑이 들어 {lost} G를 훔쳐 갔어요\n<size=18>신뢰가 {GuardTrust} 이상이면 경비가 막아 줘요</size>";
    }

    // 손님이 들어올 때 (CustomerManager.Spawn): 축제 날이면 사는 손님 값 올림
    public static void ApplyToCustomer(Customer c, GameManager gm)
    {
        if (!IsFestival(gm) || c.role != CustomerRole.Buyer) return;
        c.priceFactor *= FestivalMul;
        c.maxFactor *= FestivalMul;
    }
}
