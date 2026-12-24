using UnityEngine;

// 첫 목표: 첫 임대료 날(10월 23일)까지 매일 작은 목표 하나를 왼쪽 위에 보여 줌
// 2일: 오늘 50 G 남기기 / 3일: 무기를 만들어 팔기 (무기를 뺀 동안은 없음) / 4~22일: 첫 임대료 모으기
// 이루면 한 번 알려 줌 (보상 없음. 첫 임대료 목표는 여러 날 이어지므로 게임에서 한 번만). 1일은 튜토리얼이 할 일을 알려 주므로 없음
public static class DailyGoals
{
    public const int DayProfitGoal = 50; // 2일 목표: 하루에 남길 돈
    static int doneDay;                  // 목표를 이뤘다고 알린 날

    // 첫 임대료 날 낼 돈 (임대료 + 밀린 빚. 세금은 달마다 따로 냄)
    static int FirstBill(GameManager gm) => WeeklyBill.RentFor(WeeklyBill.FirstPayDay) + gm.debt;

    // 오늘 목표 글과 이뤘는지 (없으면 null)
    static (string text, bool done)? Goal(GameManager gm)
    {
        if (gm.day < 2 || gm.day >= WeeklyBill.FirstPayDay) return null;
        if (gm.day == 2)
        {
            int net = gm.dayStartGold >= 0 ? gm.gold - gm.dayStartGold : 0;
            return ($"오늘 {Money.T(DayProfitGoal)} 남기기 (지금 {(net >= 0 ? "+" : "")}{Money.T(net)})", net >= DayProfitGoal);
        }
        if (gm.day == 3 && Features.Weapons)
        {
            bool crafted = gm.stats.crafted > gm.dayCraftBase, sold = gm.dayWeaponSold > 0;
            return ($"무기를 만들어 팔기 (만들기 {(crafted ? "완료" : "아직")} · 무기 팔기 {(sold ? "완료" : "아직")})", crafted && sold);
        }
        int need = FirstBill(gm);
        return ($"{Calendar.DateString(WeeklyBill.FirstPayDay)} 첫 임대료 준비: {Money.T(need)} 모으기 (지금 {Money.T(gm.gold)})", gm.gold >= need);
    }

    public static void ResetDay() => doneDay = 0; // 새 게임·불러오기 때 (SaveSystem.Load)

    // 매 프레임: 목표를 이루면 그날 한 번 알려 줌
    public static void Tick(GameManager gm)
    {
        if (doneDay == gm.day) return;
        var g = Goal(gm);
        if (g == null || !g.Value.done) return;
        doneDay = gm.day;
        if (gm.day >= 4)
        {
            if (gm.stats.rentGoalTold) return;
            gm.stats.rentGoalTold = true;
        }
        gm.ShowMessage(gm.day >= 4 ? "오늘 목표 달성! 첫 임대료를 모았어요" : "오늘 목표 달성!", 4f);
    }

    // 1920×1080 기준 (평판 변화 글 아래)
    public static void Draw(GameManager gm, GUIStyle style)
    {
        var g = Goal(gm);
        if (g == null) return;
        var s = new GUIStyle(style) { richText = true };
        string mark = g.Value.done ? "<color=#9f9>[달성]</color>" : "<color=#ffd966>[오늘 목표]</color>";
        GUI.Label(new Rect(20, 145, 1100, 30), $"{mark} {g.Value.text}", s);
    }
}
