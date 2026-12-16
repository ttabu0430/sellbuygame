using UnityEngine;

// 첫 주 목표: 첫 임대료 날(9월 9일)까지 매일 작은 목표 하나를 손에 든 것 아래에 보여 줌
// 2일: 오늘 50 G 남기기 / 3일: 무기를 만들어 팔기 / 4~8일: 첫 임대료 모으기
// 이루면 한 번 알려 줌 (보상 없음). 1일은 튜토리얼이 할 일을 알려 주므로 없음
// 새 게임 시작 이야기(IntroText)도 여기 둠: 고향으로 돌아가는 모험가 시절 동료 드워프에게 가게를 인수인계받음,
// 드워프의 조수(고아)는 갈 곳이 없어 가게에서 같이 지냄
public static class DailyGoals
{
    public const int DayProfitGoal = 50; // 2일 목표: 하루에 남길 돈
    static int doneDay;                  // 목표를 이뤘다고 알린 날

    public static string IntroText() =>
        "<b>전당포</b>\n\n" +
        $"모험가 시절을 함께한 {FirstDaysGuide.DwarfName}가 고향으로 돌아가기로 해서\n이 전당포를 당신에게 인수인계해 주었어요.\n가끔 가게에 큰 문제가 없는지 봐 주러, 또 놀러 들른대요.\n\n" +
        $"가게에는 드워프의 어린 {FirstDaysGuide.AssistantName}가 남았어요.\n고아라서 갈 곳이 없어, 앞으로 가게에서 같이 지내기로 했어요.\n" +
        "\"가게 일은 제가 많이 알려 드릴게요.\n잘 부탁드려요, 사장님!\"\n\n" +
        "당신은 무기 보는 눈은 있지만, 만드는 건 처음이에요.\n\n" +
        $"{Calendar.DateString(WeeklyBill.FirstPayDay)}부터 매주 월요일 아침에\n임대료와 세금을 내야 해요.\n" +
        "11월 30일까지 가게를 지키고 키워 보세요.";

    // 첫 임대료 날 낼 돈 (임대료 + 이번 주 매출의 세금 추정)
    static int FirstBill(GameManager gm)
    {
        var bill = WeeklyBill.Instance;
        float rate = bill != null ? bill.taxRate : 0.1f;
        return WeeklyBill.RentFor(WeeklyBill.FirstPayDay) + Mathf.RoundToInt(gm.weekSales * rate * Characters.TaxMul(gm) * WeeklyBill.FirstWeekTaxMul) + gm.debt;
    }

    // 오늘 목표 글과 이뤘는지 (없으면 null)
    static (string text, bool done)? Goal(GameManager gm)
    {
        if (gm.day < 2 || gm.day >= WeeklyBill.FirstPayDay) return null;
        if (gm.day == 2)
        {
            int net = gm.dayStartGold >= 0 ? gm.gold - gm.dayStartGold : 0;
            return ($"오늘 {DayProfitGoal} G 남기기 (지금 {(net >= 0 ? "+" : "")}{net} G)", net >= DayProfitGoal);
        }
        if (gm.day == 3)
        {
            bool crafted = gm.stats.crafted > gm.dayCraftBase, sold = gm.dayWeaponSold > 0;
            return ($"무기를 만들어 팔기 (만들기 {(crafted ? "완료" : "아직")} · 무기 팔기 {(sold ? "완료" : "아직")})", crafted && sold);
        }
        int need = FirstBill(gm);
        return ($"{Calendar.DateString(WeeklyBill.FirstPayDay)} 첫 임대료 준비: {need} G 모으기 (지금 {gm.gold} G)", gm.gold >= need);
    }

    // 매 프레임: 목표를 이루면 그날 한 번 알려 줌
    public static void Tick(GameManager gm)
    {
        if (doneDay == gm.day) return;
        var g = Goal(gm);
        if (g == null || !g.Value.done) return;
        doneDay = gm.day;
        gm.ShowMessage(gm.day >= 4 ? "오늘 목표 달성! 첫 임대료를 모았어요" : "오늘 목표 달성!", 4f);
    }

    // 1920×1080 기준 (손에 든 것·평판 변화 글 아래)
    public static void Draw(GameManager gm, GUIStyle style)
    {
        var g = Goal(gm);
        if (g == null) return;
        var s = new GUIStyle(style) { richText = true };
        string mark = g.Value.done ? "<color=#9f9>[달성]</color>" : "<color=#ffd966>[오늘 목표]</color>";
        GUI.Label(new Rect(20, 145, 1100, 30), $"{mark} {g.Value.text}", s);
    }
}
