using UnityEngine;

// 침대: 밤에 E를 누르면 오늘 하루 정산 화면이 뜨고, '잠자기'로 다음 날 아침(낮)으로 넘어감
// 정산: 오늘 번 돈(아침 돈과 비교), 판·산 물건 수, 가장 크게 남긴 거래, 다음 주간 정산까지 남은 날
public class Bed : PanelStation
{
    public override string Title => "오늘 하루 정산";

    public override string GetPrompt()
    {
        var gm = GameManager.Instance;
        return gm != null && gm.night ? "[E] 하루 정산 보고 잠자기" : "침대 (가게 영업을 마치고 밤에 잘 수 있어요)";
    }

    protected override bool CanOpen(out string why)
    {
        why = "아직 낮이에요. 영업을 마치면 잘 수 있어요";
        return GameManager.Instance.night;
    }

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        int net = gm.gold - gm.dayStartGold;
        string netText = net >= 0 ? $"<color=#9f9>+{net} G</color>" : $"<color=#f99>{net} G</color>";
        GUI.Label(new Rect(x, y, w, 30), Calendar.DateString(gm.day), Label(20));
        y += 40;

        Row(ref y, x, w, "오늘 번 돈", $"<b>{netText}</b>   <size=16><color=#aaa>(아침 {gm.dayStartGold} G → 지금 {gm.gold} G)</color></size>");
        Row(ref y, x, w, "어제와 비교", Compare(gm, net));
        Row(ref y, x, w, "판 물건", $"{gm.daySold}개");
        Row(ref y, x, w, "산 물건", $"{gm.dayBought}개" + (gm.dayMaterials > 0 ? $"   <size=16><color=#aaa>(재료는 따로 {gm.dayMaterials}번)</color></size>" : ""));
        Row(ref y, x, w, "가장 크게 남긴 거래", gm.bestDeal == "" ? "<color=#aaa>없음</color>"
            : $"{gm.bestDeal}  {(gm.bestProfit >= 0 ? $"<color=#9f9>+{gm.bestProfit} G</color>" : $"<color=#f99>{gm.bestProfit} G</color>")}");
        y += 10;
        Row(ref y, x, w, "다음 주간 정산", BillText(gm));
        if (DayEvents.HudTag(gm) != "") Row(ref y, x, w, "오늘의 사건", DayEvents.HudTag(gm));
        Row(ref y, x, w, "이번 주 가게 매출", $"{gm.weekSales} G   <size=16><color=#aaa>(월요일 세금은 이 매출로 매겨요)</color></size>");

        if (GUI.Button(new Rect(x + w / 2 - 150, y + 20, 300, 56), "잠자기 (다음 날 아침으로)", Button(22)))
        {
            Close();
            gm.Sleep();
        }
    }

    // 어제 번 돈과 비교 (첫날이나 옛 기록은 비교할 어제가 없음)
    static string Compare(GameManager gm, int net)
    {
        if (gm.yesterdayNet == int.MinValue) return "<color=#aaa>어제 기록이 없어요</color>";
        int diff = net - gm.yesterdayNet;
        string y = gm.yesterdayNet >= 0 ? $"+{gm.yesterdayNet}" : gm.yesterdayNet.ToString();
        string d = diff > 0 ? $"<color=#9f9>어제보다 {diff} G 더 벌었어요 ▲</color>"
                 : diff < 0 ? $"<color=#f99>어제보다 {-diff} G 덜 벌었어요 ▼</color>"
                 : "어제와 똑같아요";
        return $"{d}   <size=16><color=#aaa>(어제 {y} G)</color></size>";
    }

    void Row(ref float y, float x, float w, string label, string value)
    {
        GUI.Label(new Rect(x + 10, y, 240, 32), $"<color=#ccc>{label}</color>", Label(19));
        GUI.Label(new Rect(x + 250, y, w - 260, 32), value, Label(20));
        y += 38;
    }

    // 다음 월요일까지 며칠, 낼 돈 (임대료 + 이번 주 매출의 세금 + 밀린 빚)
    static string BillText(GameManager gm)
    {
        var bill = WeeklyBill.Instance;
        if (bill == null) return "-";
        int next = gm.day + 1;
        while (!WeeklyBill.IsMonday(next)) next++;
        int days = next - gm.day;
        string when = days == 1 ? "내일 아침" : $"{days}일 뒤 월요일";
        if (next < WeeklyBill.FirstPayDay) return $"{when} · 아직 면제 (첫 납부 {Calendar.DateString(WeeklyBill.FirstPayDay)})";
        int tax = Mathf.RoundToInt(gm.weekSales * bill.taxRate * (next < WeeklyBill.FirstPayDay + 7 ? WeeklyBill.FirstWeekTaxMul : 1f));
        return $"{when} · 임대료 {WeeklyBill.RentFor(next)} G + 세금 약 {tax} G" + (gm.debt > 0 ? $" + 밀린 돈 {gm.debt} G" : "");
    }
}
