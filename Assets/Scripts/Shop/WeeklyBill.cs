using System.Collections.Generic;
using UnityEngine;

// 주간 정산: 매주 월요일 아침(잠에서 깬 직후) 가게 임대료 + 세금을 한 번에 냄
// - 임대료: 고정 금액
// - 세금: 지난주(월~일) 가게 카운터 매출의 일정 비율. 암시장·일반 상점에서 판 돈은 매출에 안 들어감
// - 첫 납부는 firstPayDay(9월 16일 월요일)부터. 그 전 월요일(9월 9일)에는 안내만 함
// - 못 낸 돈은 빚으로 쌓이고 매주 이자가 붙음. seizeAfter주 연속 못 내면 가방·진열대의 가장 비싼 물건을 압류
public class WeeklyBill : MonoBehaviour
{
    public static WeeklyBill Instance { get; private set; }

    public int rent = 100;                        // 주간 임대료
    [Range(0, 1)] public float taxRate = 0.1f;    // 세금: 매출의 비율
    [Range(0, 1)] public float debtInterest = 0.1f; // 빚 이자 (매주)
    public int firstPayDay = 16;                  // 첫 납부일 (16일차 = 9월 16일 월요일)
    public int seizeAfter = 2;                    // 몇 주 연속 못 내면 압류하는지

    string report;                                // 아침에 보여 줄 정산 결과 (null이면 안 보임)
    public static bool IsOpen => Instance != null && Instance.report != null;

    void Awake() => Instance = this;

    public static bool IsMonday(int day) => Calendar.ToDate(day).weekday == 1;

    // 잠에서 깬 직후 GameManager.Sleep이 부름
    public void OnMorning(GameManager gm)
    {
        if (!IsMonday(gm.day)) return;

        if (gm.day < firstPayDay)
        {
            if (gm.day + 7 >= firstPayDay)
                Show($"<b>알림</b>\n\n다음 주 월요일({Calendar.DateString(firstPayDay)})부터\n" +
                     $"매주 월요일 아침에 임대료와 세금을 걷습니다.\n\n" +
                     $"임대료 {rent} G + 세금 (지난주 가게 매출의 {Mathf.RoundToInt(taxRate * 100)}%)");
            gm.weekSales = 0; // 면제 기간 매출은 세금에 안 들어감
            return;
        }
        Settle(gm);
    }

    void Settle(GameManager gm)
    {
        var lines = new List<string> { "<b>주간 정산</b>", "" };

        // 1) 밀린 빚에 이자
        if (gm.debt > 0)
        {
            int interest = Mathf.CeilToInt(gm.debt * debtInterest);
            lines.Add($"밀린 빚 {gm.debt} G + 이자 {interest} G");
            gm.debt += interest;
        }

        // 2) 이번 주 청구
        int tax = Mathf.RoundToInt(gm.weekSales * taxRate * Characters.TaxMul(gm)); // 왕녀 효과: 10% 할인
        lines.Add($"임대료 {rent} G");
        lines.Add($"세금 {tax} G  (지난주 매출 {gm.weekSales} G의 {Mathf.RoundToInt(taxRate * 100)}%)");
        if (Characters.TaxMul(gm) < 1f) lines.Add("  (왕녀 덕분에 세금 10% 할인)");
        int total = gm.debt + rent + tax;
        lines.Add($"합계 {total} G");
        lines.Add("");

        // 3) 낼 수 있는 만큼 냄
        int paid = Mathf.Min(gm.gold, total);
        gm.gold -= paid;
        gm.debt = total - paid;
        gm.weekSales = 0;

        if (gm.debt == 0)
        {
            gm.missedWeeks = 0;
            lines.Add($"<color=#9f9>{paid} G를 모두 냈어요.</color>");
        }
        else
        {
            gm.missedWeeks++;
            lines.Add($"<color=#f99>{paid} G만 내고 {gm.debt} G가 빚으로 남았어요. (밀린 주 {gm.missedWeeks}번)</color>");
            if (gm.missedWeeks >= seizeAfter && Characters.PrincessBlocksSeize(gm))
                lines.Add("<color=#fc9>왕녀가 손을 써서 이번 압류를 막아 줬어요. (한 번뿐이에요)</color>");
            else if (gm.missedWeeks >= seizeAfter) lines.Add(Seize(gm));
            else lines.Add($"{seizeAfter}주 연속 밀리면 물건을 압류해요.");
        }
        Show(string.Join("\n", lines));
    }

    // 가방·진열대에서 가장 비싼 물건 하나를 가져가고 그 시세만큼 빚을 줄임
    string Seize(GameManager gm)
    {
        Item best = null; DisplayStand from = null;
        foreach (var it in gm.bag)
            if (best == null || it.SellPrice > best.SellPrice) { best = it; from = null; }
        foreach (var s in DisplayStand.All)
            if (s.item != null && !s.reserved && (best == null || s.item.SellPrice > best.SellPrice)) { best = s.item; from = s; }
        if (best == null) return "<color=#f99>압류할 물건이 없어요.</color>";

        int value = best.fake ? 1 : best.SellPrice;
        if (from != null) from.Clear(); else gm.RemoveItem(best);
        gm.debt = Mathf.Max(0, gm.debt - value);
        if (gm.debt == 0) gm.missedWeeks = 0;
        return $"<color=#f99>{best.Name}을(를) 압류당했어요. (빚 -{value} G, 남은 빚 {gm.debt} G)</color>";
    }

    void Show(string text)
    {
        report = text;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Close()
    {
        report = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnGUI()
    {
        if (report == null || PauseMenu.IsOpen || Ending.IsOpen) return;
        GUI.depth = -6;
        UIScale.Apply();
        const float w = 620, h = 440;
        var box = new Rect((UIScale.W - w) / 2, (UIScale.H - h) / 2, w, h);
        GUI.color = new Color(0, 0, 0, 0.88f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;
        var text = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
        GUI.Label(new Rect(box.x + 24, box.y + 24, w - 48, h - 110), report, text);
        if (GUI.Button(new Rect(box.x + w / 2 - 100, box.yMax - 74, 200, 52), "확인", new GUIStyle(GUI.skin.button) { fontSize = 22 }))
            Close();
        UIScale.Reset();
    }
}
