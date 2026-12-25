using UnityEngine;

// 침대: 밤에 E를 누르면 오늘 하루 정산 화면이 뜨고, '잠자기'로 다음 날 아침(낮)으로 넘어감
// 정산: 오늘 번 돈(아침 돈과 비교), 판·산 물건 수, 가장 크게 남긴 거래, 다음 주간 정산까지 남은 날
public class Bed : PanelStation
{
    // 침실을 뺐을 때: 카운터에서 바로 하루 정산을 엶 (SellCounter가 부름)
    public static void OpenHere()
    {
        var go = GameManager.Instance.gameObject;
        var bed = go.GetComponent<Bed>();
        if (bed == null) bed = go.AddComponent<Bed>();
        bed.Interact();
    }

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
        string netText = net >= 0 ? $"<color=#9f9>+{Money.T(net)}</color>" : $"<color=#f99>{Money.T(net)}</color>";
        GUI.Label(new Rect(x, y, w, 30), Calendar.DateString(gm.day), Label(20));
        y += 40;

        Row(ref y, x, w, "오늘 번 돈", $"<b>{netText}</b>   <size=16><color=#aaa>(아침 {Money.T(gm.dayStartGold)} → 지금 {Money.T(gm.gold)})</color></size>");
        Row(ref y, x, w, "어제와 비교", Compare(gm, net));
        Row(ref y, x, w, "판 물건", $"{gm.daySold}개");
        Row(ref y, x, w, "산 물건", $"{gm.dayBought}개" + (gm.dayMaterials > 0 ? $"   <size=16><color=#aaa>(재료는 따로 {gm.dayMaterials}번)</color></size>" : ""));
        Row(ref y, x, w, "가장 크게 남긴 거래", gm.bestDeal == "" ? "<color=#aaa>없음</color>"
            : $"{gm.bestDeal}  {(gm.bestProfit >= 0 ? $"<color=#9f9>+{Money.T(gm.bestProfit)}</color>" : $"<color=#f99>{Money.T(gm.bestProfit)}</color>")}");
        y += 10;
        Row(ref y, x, w, "다음 임대료", RentText(gm));
        Row(ref y, x, w, "다음 세금", TaxText(gm));
        if (DayEvents.HudTag(gm) != "") Row(ref y, x, w, "오늘의 사건", DayEvents.HudTag(gm));
        Row(ref y, x, w, "이번 달 가게 매출", $"{Money.T(gm.weekSales)}   <size=16><color=#aaa>(월말 세금은 이 매출로 매겨요)</color></size>");

        if (GUI.Button(new Rect(x + w / 2 - 150, y + 20, 300, 56), Features.Bedroom ? "잠자기 (다음 날 아침으로)" : "다음 날로 넘어가기", Button(22)))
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
        string y = (gm.yesterdayNet >= 0 ? "+" : "") + Money.T(gm.yesterdayNet);
        string d = diff > 0 ? $"<color=#9f9>어제보다 {Money.T(diff)} 더 벌었어요 ▲</color>"
                 : diff < 0 ? $"<color=#f99>어제보다 {Money.T(-diff)} 덜 벌었어요 ▼</color>"
                 : "어제와 똑같아요";
        return $"{d}   <size=16><color=#aaa>(어제 {y})</color></size>";
    }

    void Row(ref float y, float x, float w, string label, string value)
    {
        GUI.Label(new Rect(x + 10, y, 240, 32), $"<color=#ccc>{label}</color>", Label(19));
        GUI.Label(new Rect(x + 200, y, w - 210, 32), value, Label(20)); // 금액이 세 자리여도 한 줄에 들어가게
        y += 38;
    }

    // 다음 임대료: 언제, 얼마 (밀린 빚은 다음 정산에 같이 냄)
    static string RentText(GameManager gm)
    {
        int next = WeeklyBill.NextRentDay(gm.day + 1);
        return $"{When(gm, next)} · {Money.T(WeeklyBill.RentFor(next))}" + (gm.debt > 0 ? $" + 밀린 돈 {Money.T(gm.debt)}" : "");
    }

    // 다음 세금: 언제, 지금까지 매출로 치면 얼마
    static string TaxText(GameManager gm)
    {
        var bill = WeeklyBill.Instance;
        if (bill == null) return "-";
        return $"{When(gm, WeeklyBill.NextTaxDay(gm.day + 1))} · 지금까지 매출로 약 {Money.T(bill.TaxNow(gm))}";
    }

    static string When(GameManager gm, int day)
    {
        var d = Calendar.ToDate(day);
        int days = day - gm.day;
        return days == 1 ? "내일 아침" : $"{d.month}월 {d.date}일 ({days}일 뒤)";
    }
}
