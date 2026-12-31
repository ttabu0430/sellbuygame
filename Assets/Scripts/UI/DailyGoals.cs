using UnityEngine;

// 오늘 목표 하나를 왼쪽 위에 보여 줌
// 2일: 진열대에 물건 올리기 / 3일: 물건 3개 팔기 (만들기를 켜면 무기를 만들어 팔기) / 4일부터: 다음 임대료 모으기 (첫 임대료 뒤에도 계속)
// 임대료를 이미 모아 둔 날에는 목표를 안 보여 줌 (하고 싶은 대로 장사하게. 작은 목표를 넣었다가 뺌)
// 이루면 한 번 알려 줌 (보상 없음. 임대료 목표는 여러 날 이어지므로 임대료마다 한 번만). 1일은 튜토리얼이 할 일을 알려 주므로 없음
public static class DailyGoals
{
    public const int DaySellGoal = 3; // 3일 목표 (진열대가 없으면 2일): 팔 물건 수 (남긴 돈으로 재면 물건을 사 둘수록 목표에서 멀어져서 바꿈)
    static int doneDay;                  // 목표를 이뤘다고 알린 날

    // 다음 임대료 날과 그날 낼 돈 (임대료 + 밀린 빚. 세금은 달마다 따로 냄)
    static int RentDay(GameManager gm) => WeeklyBill.NextRentDay(gm.day + 1);
    static int NextBill(GameManager gm) => WeeklyBill.Rent + gm.debt;

    // 아침에 다음 임대료가 모자란 날인가 (그날 다 모으면 밤까지 [달성]으로 둠)
    static bool RentMode(GameManager gm) => gm.dayStartGold < NextBill(gm);

    // 오늘 목표 글과 이뤘는지 (없으면 null)
    static (string text, bool done)? Goal(GameManager gm)
    {
        if (gm.day < 2) return null;
        bool stand = !Features.Craft && DisplayStand.All.Count > 0;
        if (gm.day == FirstDaysGuide.DisplayDay && stand) return ("진열대에 물건 올려 두기", gm.stats.displayed);
        if (gm.day == 2 || (gm.day == 3 && stand))
        {
            return ($"손님에게 물건 {DaySellGoal}개 팔기 (지금 {gm.daySold}개)", gm.daySold >= DaySellGoal);
        }
        if (gm.day == 3 && Features.Craft)
        {
            bool crafted = gm.stats.crafted > gm.dayCraftBase, sold = gm.dayWeaponSold > 0;
            return ($"무기를 만들어 팔기 (만들기 {(crafted ? "완료" : "아직")} · 무기 팔기 {(sold ? "완료" : "아직")})", crafted && sold);
        }
        if (!RentMode(gm)) return null;
        int need = NextBill(gm), rentDay = RentDay(gm);
        return ($"{Calendar.DateString(rentDay)} {(rentDay == WeeklyBill.FirstPayDay ? "첫 " : "")}임대료 준비: {Money.T(need)} 모으기 (지금 {Money.T(gm.gold)})", gm.gold >= need);
    }

    public static void ResetDay() => doneDay = 0; // 새 게임·불러오기 때 (SaveSystem.Load)

    // 매 프레임: 목표를 이루면 그날 한 번 알려 줌
    public static void Tick(GameManager gm)
    {
        if (doneDay == gm.day) return;
        var g = Goal(gm);
        if (g == null || !g.Value.done) return;
        doneDay = gm.day;
        bool rent = gm.day >= 4 && RentMode(gm);
        if (rent)
        {
            int rentDay = RentDay(gm);
            if (gm.stats.rentGoalDay >= rentDay) return;
            gm.stats.rentGoalDay = rentDay;
        }
        gm.ShowMessage(rent ? "오늘 목표 달성! 다음 임대료를 모았어요" : "오늘 목표 달성!", 4f);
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
