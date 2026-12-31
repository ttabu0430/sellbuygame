using UnityEngine;

// 중반 사건: 5일차부터 아침마다 35% 확률로 하나 (일주일에 두세 번). 같은 사건은 연달아 안 나옴. 도둑은 다른 사건의 절반보다 드묾
// - 축제: 그날 하루 사러 온 손님이 20% 더 비싸게 삼
// - 도둑: 밤사이 가방의 싼 물건 하나 또는 돈 일부를 훔쳐 감. 신뢰가 60 이상이면 경비가, 자물쇠가 있으면 자물쇠가 막아 줌
// - 귀한 손님: 오후 1시(NobleFrom)가 지난 뒤 첫 손님(인물·전당·진열품 손님 말고)이 귀족으로 와서 비싼 물건을 시세의 180~220%에 삼. 없으면 구해 달라고 의뢰 (NobleOrders)
// - 상단 도착: 그날 하루 팔러 온 손님이 20% 싸게 팔고, 팔러 오는 모험가가 두 배로 자주 옴
// 상태는 GameManager.eventDay / eventKind / eventUsed (저장됨)
public static class DayEvents
{
    public const int None = 0, Festival = 1, Thief = 2, Noble = 3, Caravan = 4;
    public const int FromDay = 5;
    public const float Chance = 0.35f;
    public const int MaxGap = 7; // 이만큼 날이 지나도록 아무 일도 없었으면 반드시 생김 (도둑 말고)
    const float ThiefSkip = 0.6f; // 도둑이 뽑혀도 이 확률로 다른 사건으로 바꿈 (특별한 날이 잦아져도 도둑은 예전만큼만)
    public const float FestivalMul = 1.2f;
    public const float CaravanMul = 0.8f;
    public const int GuardTrust = 60;
    public const int NobleFromDay = 12; // 귀한 손님은 이날부터 (금화 10짜리는 10일, 금화 14짜리는 14일부터 나옴: CustomerTypes.PriceSteps)
    public const int NobleMinPrice = 100; // 귀한 손님이 찾는 물건: 시세 100 G 이상

    public const int NobleFrom = 13 * 60; // 귀한 손님이 오는 시각 (오전엔 비싼 물건을 구해 둘 시간)

    static bool Today(GameManager gm, int kind) => gm.eventKind == kind && gm.eventDay == gm.day;
    public static bool IsFestival(GameManager gm) => Today(gm, Festival);
    public static bool IsCaravan(GameManager gm) => Today(gm, Caravan);
    public static bool NobleWaiting(GameManager gm) => Today(gm, Noble) && gm.eventUsed == 0;

    // HUD 맨 윗줄에 붙일 오늘의 사건 (없으면 빈 문자열)
    public static string HudTag(GameManager gm) =>
        IsFestival(gm) ? "축제 날" : IsCaravan(gm) ? "상단 도착" : NobleWaiting(gm) ? "귀한 손님 오는 날" : "";

    // 잠자고 일어난 아침 (GameManager.Sleep). 생긴 일을 알리는 글을 돌려줌 (없으면 null)
    public static string OnMorning(GameManager gm)
    {
        bool due = gm.day - gm.eventDay >= MaxGap; // 너무 오래 조용했으면 꼭 (첫 사건은 늦어도 7일)
        if (gm.day < FromDay || !due && Random.value >= Chance) return null;
        int kind;
        do kind = Random.Range(Festival, Caravan + 1); while (kind == gm.eventKind || (kind == Noble && gm.day < NobleFromDay) || (kind == Thief && (due || Random.value < ThiefSkip))); // 지난 사건 말고 셋 중 하나
        gm.eventDay = gm.day;
        gm.eventKind = kind;
        gm.eventUsed = 0;
        switch (kind)
        {
            case Festival: return "오늘은 마을 축제 날이에요! 손님들이 물건을 20% 더 비싸게 사 가요";
            case Noble: return $"오늘 오후에 귀한 손님이 가게에 들른대요! 시세 {Money.T(NobleMinPrice)} 넘는 물건을 2배쯤에 사 가요";
            case Caravan: return "상단이 마을에 도착했어요! 오늘은 물건을 팔러 오는 손님이 많고, 20% 싸게 팔아요";
            default: return Steal(gm);
        }
    }

    static string Steal(GameManager gm)
    {
        if (gm.trust >= GuardTrust) return "밤사이 도둑이 들었지만 경비가 쫓아냈어요 (신뢰 덕분)";
        if (gm.locks > 0)
        {
            gm.locks--;
            return "밤사이 도둑이 들었지만 자물쇠가 막아 줬어요 (자물쇠는 부서졌어요)";
        }
        string tip = $"\n<size=18>신뢰가 {GuardTrust} 이상이거나 자물쇠(일반 상점)가 있으면 막을 수 있어요</size>";
        if (!Features.Travel) tip = $"\n<size=18>신뢰가 {GuardTrust} 이상이면 막을 수 있어요</size>"; // 자물쇠를 살 곳이 없음
        // 싼 물건 하나, 가방이 비었거나 반반 확률로 돈 일부
        Item pick = null;
        foreach (var it in gm.AllOwned(_ => true)) // 가방·가판대
            if (it.SellPrice > 0 && (pick == null || it.SellPrice < pick.SellPrice)) pick = it;
        if (pick != null && (gm.gold <= 0 || Random.value < 0.5f))
        {
            gm.RemoveItem(pick);
            return $"밤사이 도둑이 들어 {Josa.Eul(pick.Name)} 훔쳐 갔어요{tip}";
        }
        int lost = Mathf.Min(150, Mathf.RoundToInt(gm.gold * 0.1f));
        if (lost <= 0) return "밤사이 도둑이 들었지만 훔쳐 갈 게 없었어요";
        gm.gold -= lost;
        return $"밤사이 도둑이 들어 {Money.Say(lost)}를 훔쳐 갔어요{tip}";
    }

    // 손님 종류 고르는 무게 (CustomerManager.Weight): 상단 도착 날엔 물건을 팔러 오는 모험가가 두 배로 자주 옴
    public const float CaravanSellerMul = 2f;
    public static float WeightMul(GameManager gm, string type) =>
        IsCaravan(gm) && type == "모험가" ? CaravanSellerMul : 1f;

    // 손님이 들어올 때 (CustomerManager.Spawn)
    public static void ApplyToCustomer(Customer c, GameManager gm)
    {
        if (NobleWaiting(gm) && gm.clock >= NobleFrom && !c.pickup && string.IsNullOrEmpty(c.character) && c.display == null && c.ticket == null
            && (c.role == CustomerRole.Buyer || c.role == CustomerRole.Seller))
        {
            gm.eventUsed = 1;
            c.role = CustomerRole.Buyer;
            c.offer = null;
            c.remark = ""; // 원래 손님의 한마디("쉿, 출처는 묻지 마쇼")가 남지 않게
            c.typeName = "귀족";
            c.displayName = NobleOrders.PickName();
            c.wantText = $"값비싼 물건 (시세 {Money.T(NobleMinPrice)} 이상)";
            c.wants = i => i.SellPrice >= NobleMinPrice && !i.Contraband;
            c.priceFactor = Random.Range(1.8f, 2.2f);
            c.maxFactor = c.priceFactor * 1.1f;
            c.walkOffBase = 0.3f; c.walkOffStep = 0.3f;
            return;
        }
        if (IsFestival(gm) && c.role == CustomerRole.Buyer)
        {
            c.priceFactor *= FestivalMul;
            c.maxFactor *= FestivalMul;
        }
        if (IsCaravan(gm) && c.role == CustomerRole.Seller)
        {
            c.askPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * CaravanMul));
            c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.minPrice * CaravanMul));
            foreach (var l in c.more) { l.ask = Mathf.Max(1, Mathf.RoundToInt(l.ask * CaravanMul)); l.min = Mathf.Max(1, Mathf.RoundToInt(l.min * CaravanMul)); }
        }
    }
}
