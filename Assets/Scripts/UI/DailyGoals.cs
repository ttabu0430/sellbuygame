using UnityEngine;

// 첫 주 목표: 첫 임대료 날(9월 9일)까지 매일 작은 목표 하나를 손에 든 것 아래에 보여 줌
// 2일: 오늘 50 G 남기기 / 3일: 무기를 만들어 팔기 / 4~8일: 첫 임대료 모으기
// 이루면 한 번 알려 줌 (보상 없음). 1일은 튜토리얼이 할 일을 알려 주므로 없음
public static class DailyGoals
{
    public const int DayProfitGoal = 50; // 2일 목표: 하루에 남길 돈
    static int doneDay;                  // 목표를 이뤘다고 알린 날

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
