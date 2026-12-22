using UnityEngine;

// 계절: 10월 가을 · 11월 초겨울 · 12월~1월 1일 겨울 (본편은 10월 1일 ~ 1월 1일)
// - 지금은 겨울(초겨울 포함)에만 효과: 모험가·농부·도적 일부가 겨울 물건을 사러 오고, 값을 더 쳐 줌
// - 11월 1일 아침에 조수가 한 번 알려 주고, 겨울 동안 화면 위쪽에 '초겨울 · 겨울 물건 잘 팔림'이 보임
public static class Season
{
    // 겨울에 많이 찾는 물건 (GameManager.goods 이름)
    public static readonly string[] WinterGoods =
        { "양털 담요", "여행용 망토", "가죽 장화", "양초 묶음", "등불", "부싯돌", "소금 주머니", "치즈 덩이" };

    public const float WinterBuyerChance = 0.3f;              // 모험가·농부·도적이 겨울 물건을 사러 올 확률
    public const float WinterPayMin = 1.3f, WinterPayMax = 1.6f; // 겨울 물건 값 (시세의 130~160%)

    public static int Month(int day) => Calendar.ToDate(day).month;

    public static string Name(int day)
    {
        switch (Month(day))
        {
            case 9: return "늦여름";
            case 10: return "가을";
            case 11: return "초겨울";
            case 12: case 1: case 2: return "겨울";
            case 3: case 4: case 5: return "봄";
            default: return "여름";
        }
    }

    public static bool IsWinter(int day) { int m = Month(day); return m == 11 || m == 12 || m == 1 || m == 2; }

    public static bool IsWinterGood(ItemRecipe r) => r != null && System.Array.IndexOf(WinterGoods, r.name) >= 0;

    // 화면 위쪽 표시 (겨울이 아니면 빈 문자열)
    public static string HudTag(GameManager gm) => IsWinter(gm.day) ? $"{Name(gm.day)} · 겨울 물건 잘 팔림" : "";

    // 아침 알림: 11월 1일에 한 번 (없으면 null)
    public static string OnMorning(GameManager gm)
    {
        var d = Calendar.ToDate(gm.day);
        if (d.month == 11 && d.date == 1)
            return $"{FirstDaysGuide.AssistantName}: 11월이에요, 날이 추워졌어요!\n담요·망토·장화·양초·등불·부싯돌·소금·치즈 같은\n겨울 물건을 찾는 손님이 늘고, 값도 더 쳐 줄 거예요.";
        return null;
    }
}
