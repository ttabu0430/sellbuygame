using UnityEngine;

// 계절: 10월 가을 · 11월 1~20일 늦가을 · 11월 21일(하순)~ 초겨울 · 12월~2월 겨울
// - 겨울(11월 21일부터)에만 효과:
//   · 겨울 시세: 옷감(담요·리넨·망토·장화·털가죽)·음식(빵·소금·치즈·포도주·훈제 고기·말린 생선)·양초·기름·장작의 시세가 단계별로 오름 (11월 21일 +10% · 12월 1일 +15% · 12월 16일 +20%. 손님 값·상점 값 모두, WinterMul)
//   · 모험가·농부·도적 일부가 겨울 물건을 사러 와서, 오른 시세보다 조금 더 쳐 줌
// - 11월 21일 아침에 조수가 한 번 알려 주고, 겨울 동안 화면 위쪽에 '초겨울 · 겨울 시세'가 보임
// - 지금은 Features.Season으로 꺼 둠: 1년 내내 시세·손님·대사가 같음
public static class Season
{
    // 겨울에 많이 찾는 물건 (GameManager.goods 이름)
    public static readonly string[] WinterGoods =
        { "양털 담요", "여행용 망토", "가죽 장화", "털가죽", "양초 묶음", "기름", "장작 묶음", "부싯돌", "소금 주머니", "치즈 덩이", "훈제 고기" };

    public const float WinterBuyerChance = 0.3f;              // 모험가·농부·도적이 겨울 물건을 사러 올 확률
    public const float WinterPayMin = 1.05f, WinterPayMax = 1.2f; // 겨울 물건을 사러 온 손님 값 (이미 오른 시세의 105~120%)

    // 겨울에 시세가 오르는 물건: 겨울용 옷감, 음식, 촛불, 기름, 땔감
    public static readonly string[] WinterPriceGoods =
        { "양털 담요", "리넨 천", "여행용 망토", "가죽 장화", "털가죽",
          "호밀빵", "소금 주머니", "치즈 덩이", "포도주 병", "훈제 고기", "말린 생선",
          "양초 묶음", "기름", "장작 묶음" };
    // 겨울 시세는 추워질수록 단계별로 오름: 11월 21일 +10% · 12월 1일 +15% · 12월 16일부터 +20%
    // (가을에 미리 사 둔 만큼만 이득. 겨울에 손님에게서 사는 값도 같이 올라서, 겨울에 사서 겨울에 팔면 남는 비율은 그대로)
    public const int WinterStartDate = 21;    // 11월 이 날부터 겨울 (11월 하순)

    // 이 물건의 오늘 시세 배율 (겨울이 아니거나 해당 없으면 1)
    public static float PriceMul(ItemRecipe r)
    {
        var gm = GameManager.Instance;
        if (r == null || gm == null || !IsWinter(gm.day)) return 1f;
        return System.Array.IndexOf(WinterPriceGoods, r.name) >= 0 ? WinterMul(gm.day) : 1f;
    }

    // 오늘의 겨울 시세 배율 (겨울이 아니면 1)
    public static float WinterMul(int day)
    {
        if (!IsWinter(day)) return 1f;
        var d = Calendar.ToDate(day);
        if (d.month == 11) return 1.10f;
        if (d.month == 12 && d.date < 16) return 1.15f;
        return 1.20f;
    }

    public static int Month(int day) => Calendar.ToDate(day).month;

    public static string Name(int day)
    {
        switch (Month(day))
        {
            case 9: return "늦여름";
            case 10: return "가을";
            case 11: return Calendar.ToDate(day).date >= WinterStartDate ? "초겨울" : "늦가을";
            case 12: case 1: case 2: return "겨울";
            case 3: case 4: case 5: return "봄";
            default: return "여름";
        }
    }

    public static bool IsWinter(int day) { if (!Features.Season) return false; var d = Calendar.ToDate(day); return (d.month == 11 && d.date >= WinterStartDate) || d.month == 12 || d.month == 1 || d.month == 2; }

    public static bool IsWinterGood(ItemRecipe r) => r != null && System.Array.IndexOf(WinterGoods, r.name) >= 0;

    // 화면 위쪽 표시 (겨울이 아니면 빈 문자열)
    public static string HudTag(GameManager gm) => IsWinter(gm.day) ? $"{Name(gm.day)} · 겨울 시세" : "";

    // 아침 알림: 겨울 첫날(11월 21일)에 한 번 (없으면 null)
    public static string OnMorning(GameManager gm)
    {
        var d = Calendar.ToDate(gm.day);
        if (Features.Season && d.month == 11 && d.date == WinterStartDate)
            return $"{FirstDaysGuide.AssistantName}: 날이 확 추워졌어요, 이제 겨울이에요!\n옷감·음식·양초·기름·장작 값이 오르기 시작했어요.\n더 추워지면 더 오를 거예요.\n겨울 물건을 찾는 손님도 늘 거예요.";
        return null;
    }
}
