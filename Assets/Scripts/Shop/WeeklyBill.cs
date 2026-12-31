using System.Collections.Generic;
using UnityEngine;

// 정산 (클래스 이름은 예전 이름 WeeklyBill 그대로): 아침(잠에서 깬 직후)에 냄
// - 임대료: 10월 23일(월)부터 3주마다 월요일 (10/23 · 11/13 · 12/4 · 12/25). 늘 같은 금액 (Rent). 장사 형편에 따라 오르내리게 했다가 이상해서 고정함
// - 세금: 매달 마지막 날 아침 (10/31 · 11/30 · 12/31). 지난 세금 뒤로 가게 카운터에서 번 돈(판 값 - 들인 돈)의 20% (gm.weekSales: 이름만 예전 그대로)
//   매출의 10%였는데, 조금 남기고 파는 가게는 번 돈의 절반 넘게 세금으로 나가서 바꿈
//   암시장·일반 상점에서 판 돈은 안 들어감
// - 첫 임대료 전에는 안내만 함 (둘째 날 아침 · 첫 임대료 전날)
// - 못 낸 돈은 빚으로 쌓이고 정산 때마다 이자가 붙음 (한 번에 MaxInterest까지). 밀린 빚은 남은 돈의 절반까지만 갚음. seizeAfter번 연속 못 내면 가방·진열대의 가장 비싼 물건을 압류
public class WeeklyBill : MonoBehaviour
{
    public static WeeklyBill Instance { get; private set; }

    public const int Rent = 400;                 // 임대료 (늘 같음)
    public static int MaxInterest = 30;           // 정산 한 번에 붙는 이자의 한계 (큰 빚이 끝없이 불어나지 않게)
    public const int RentEvery = 21;              // 임대료 간격 (3주)
    public const int FirstPayDay = 23;            // 첫 임대료 (23일차 = 10월 23일 월요일)
    public const float taxRate = 0.2f;    // 세금: 번 돈의 비율
    public const int Seed = 100;                  // 장사 밑천: 정산 때 이만큼(금화 10)은 남겨 둠. 모자란 돈은 빚으로 (돈이 0이면 물건을 못 사서 빚만 늘었음)
    [Range(0, 1)] public float debtInterest = 0.1f; // 빚 이자 (정산 때마다)
    public int seizeAfter = 2;                    // 몇 번 연속 못 내면 압류하는지
    public const float GraceRatio = 0.2f;         // 못 낸 돈이 이번 청구액(임대료+세금)의 이 비율 이하면 밀린 걸로 안 셈

    string report;                                // 아침에 보여 줄 정산 결과 (null이면 안 보임)
    public static bool IsOpen => Instance != null && Instance.report != null;

    void Awake() => Instance = this;

    public static bool IsMonday(int day) => Calendar.ToDate(day).weekday == 1;
    public static bool IsRentDay(int day) => day >= FirstPayDay && (day - FirstPayDay) % RentEvery == 0;
    public static bool IsTaxDay(int day) => Calendar.ToDate(day + 1).date == 1; // 달의 마지막 날
    public static int NextRentDay(int day) { int d = Mathf.Max(day, FirstPayDay); while (!IsRentDay(d)) d++; return d; }   // day 당일 포함
    public static int NextTaxDay(int day) { int d = day; while (!IsTaxDay(d)) d++; return d; }

    public int TaxNow(GameManager gm) => Mathf.RoundToInt(Mathf.Max(0, gm.weekSales) * taxRate * Characters.TaxMul(gm)); // 지금까지 번 돈의 세금 (왕녀 효과: 10% 할인)

    static Bounds? DayOnCalendar(int day) { var cal = FindAnyObjectByType<Calendar>(); return cal == null ? (Bounds?)null : cal.DayBounds(day); } // 조수가 가리킬 달력 칸

    // 잠에서 깬 직후 GameManager.Sleep이 부름
    public void OnMorning(GameManager gm)
    {
        // 둘째 날 아침: 임대료·세금 내는 날 안내 (튜토리얼 중이면 조수가 대화 상자로)
        if (gm.day == 2)
        {
            if (!FirstDaysGuide.Done(gm))
            {
                FirstDaysGuide.SayLook(_ => DayOnCalendar(FirstPayDay), $"좋은 아침이에요, 사장님! 문 열기 전에 달력부터 볼까요?\n여기 {Calendar.StartMonth}월 {FirstPayDay}일이 첫 임대료 날이에요.\n그 뒤로도 3주마다 {Money.Say(Rent)}를 내요.");
                gm.stats.hintTax = true; // 세금과 빈 병 이야기는 셋째 날 아침에 (둘째 날에 설명이 몰려서 나눔)
                if (!gm.stats.hintDisplay && !gm.stats.displayed && DisplayStand.All.Count > 0) { gm.stats.hintDisplay = true; FirstDaysGuide.SayDisplay("그리고 오늘은 진열대를 써 볼까요?"); }
            }
            else
                Show($"<b>알림</b>\n\n임대료: {Calendar.DateString(FirstPayDay)}부터 3주마다 월요일 아침\n" +
                     $"한 번에 {Money.T(Rent)}\n\n" +
                     $"세금: 달마다 마지막 날 아침, 그달 가게에서 번 돈의 {Mathf.RoundToInt(taxRate * 100)}%");
        }
        // 셋째 날 아침: 세금과 빈 병 상자 (둘째 날 조수에게 안내를 받은 사람만)
        if (gm.day >= 3 && gm.stats.hintTax && !gm.Jailed)
        {
            gm.stats.hintTax = false;
            int taxDay = NextTaxDay(gm.day);
            FirstDaysGuide.SayLook(_ => DayOnCalendar(taxDay), $"참, 달마다 마지막 날엔 그달 번 돈의 {Mathf.RoundToInt(taxRate * 100)}%를 세금으로 내요.\n첫 세금은 {Calendar.StartMonth}월 {Calendar.ToDate(taxDay).date}일이니까 조금씩 모아 두면 걱정 없어요!");
            FirstDaysGuide.SayLook(_ => EmptyBottles.CrateBounds, $"달력 밑 상자는 손님이 두고 간 빈 병을 모으는 곳이에요.\n카운터에 빈 병이 보이면 주워 두세요.\n토요일마다 상인이 와서 한 병에 {Money.Say(EmptyBottles.PricePer)}씩 사 가요!");
        }
        // 첫 임대료 일주일 전 아침: 얼마나 모았는지 한 번 짚어 줌 (모자라면 준비할 시간이 있게)
        if (gm.day == FirstPayDay - 7 && !gm.Jailed)
        {
            int need = gm.debt + Rent;
            FirstDaysGuide.Say("벌써 첫 임대료 날이 일주일 앞이에요!\n" + (gm.gold >= need ? $"{Money.Say(need)}는 다 모으셨네요. 이대로만 하시면 돼요."
                : $"{Money.Say(need)} 가운데 지금 {Money.Say(gm.gold)}가 있어요.\n이제부턴 사는 것보다 파는 데 힘써 봐요. 진열대를 채워 두면 도움이 돼요."));
        }
        // 첫 임대료 전날 아침: 조수가 낼 돈과 가진 돈을 알려 줌 (튜토리얼이 끝났어도)
        if (gm.day == FirstPayDay - 1 && !gm.Jailed)
        {
            int need = gm.debt + Rent;
            FirstDaysGuide.Say("사장님, 내일 아침이 첫 임대료 날이에요!\n" + $"임대료 {Money.Say(Rent)}" + (gm.debt > 0 ? $"에 밀린 돈 {Money.Say(gm.debt)}까지 모두 {Money.Say(need)}" : "") + "가 필요해요.",
                gm.gold >= need + Seed ? $"지금 {Money.Say(gm.gold)}가 있으니까 충분해요!"
                : gm.gold >= need ? $"지금 {Money.Say(gm.gold)}가 있어요. 내일은 장사 밑천으로 {Money.Say(Seed)}를 남겨 두고 내요.\n조금 모자란 돈은 빚으로 달아 두면 돼요."
                : $"지금 {Money.Say(gm.gold)}라서, {Money.Say(need - gm.gold)}쯤 더 벌어야 해요.\n급하면 안 팔리는 물건을 도매로 넘기는 방법도 있어요. 오늘 힘내 봐요!");
        }
        bool rent = IsRentDay(gm.day), tax = IsTaxDay(gm.day);
        if (rent || tax) Settle(gm, rent, tax);
    }

    // 돈도 팔 물건도 없는 아침이면 조수가 밑천을 빌려줌 (빚으로 달아 둠. HelpEvery일에 한 번). 이게 없으면 다시 장사할 길이 없었음
    public const int HelpBelow = 30, HelpEvery = 7;
    public static void HelpIfBroke(GameManager gm)
    {
        if (gm.stats.helpDay > 0 && gm.day - gm.stats.helpDay < HelpEvery) return;
        if (gm.gold + GoodsWorth(gm) >= HelpBelow) return;
        gm.stats.helpDay = gm.day;
        gm.gold += Seed;
        gm.debt += Seed;
        FirstDaysGuide.Say("사장님, 가게에 돈도 팔 물건도 거의 없네요...",
            $"제가 모아 둔 {Money.Say(Seed)}를 빌려드릴게요.\n빚에 같이 달아 둘 테니 나중에 갚아 주세요.",
            "우선 싼 생필품부터 사고팔면서\n조금씩 다시 모아 봐요!");
    }

    // 가진 물건을 모두 도매로 넘기면 받을 돈
    static int GoodsWorth(GameManager gm)
    {
        int worth = 0;
        foreach (var it in gm.AllOwned(i => !i.fake)) worth += it.SellPrice / 2;
        foreach (var s in DisplayStand.All) if (s.item != null && !s.item.fake) worth += s.item.SellPrice / 2;
        return worth;
    }

    // 정산 날 전에 미리 갚을 수 있는 돈 (장사 밑천 Seed는 남김)
    public static int CanRepay(GameManager gm) => Mathf.Clamp(gm.gold - Seed, 0, gm.debt);
    public static void Repay(GameManager gm, int amount)
    {
        amount = Mathf.Min(amount, CanRepay(gm));
        if (amount <= 0) return;
        gm.gold -= amount;
        gm.debt -= amount;
        gm.stats.repaidToday += amount;
        if (gm.debt == 0) gm.missedWeeks = 0;
    }

    void Settle(GameManager gm, bool rentDue, bool taxDue)
    {
        var lines = new List<string> { rentDue && taxDue ? "<b>임대료 · 세금 정산</b>" : rentDue ? "<b>임대료 정산</b>" : $"<b>{Calendar.ToDate(gm.day).month}월 세금 정산</b>", "" };

        // 1) 밀린 빚에 이자 (한 번에 MaxInterest까지만)
        if (gm.debt > 0)
        {
            int interest = Mathf.Min(MaxInterest, Mathf.CeilToInt(gm.debt * debtInterest));
            lines.Add($"밀린 빚 {Money.T(gm.debt)} + 이자 {Money.T(interest)}");
            gm.debt += interest;
        }

        // 2) 이번 청구
        int rent = rentDue ? Rent : 0;
        int tax = taxDue ? TaxNow(gm) : 0;
        if (rentDue) lines.Add($"임대료 {Money.T(rent)}");
        if (taxDue)
        {
            lines.Add($"세금 {Money.T(tax)}  (이번 달 번 돈 {Money.Say(Mathf.Max(0, gm.weekSales))}의 {Mathf.RoundToInt(taxRate * 100)}%)");
            if (Characters.TaxMul(gm) < 1f) lines.Add("  (왕녀 덕분에 세금 10% 할인)");
            gm.weekSales = 0;
        }
        int due = rent + tax;
        lines.Add($"합계 {Money.T(gm.debt + due)}");
        lines.Add("");

        // 3) 이번 청구부터 내고, 밀린 빚은 그러고 남은 돈의 절반까지만 갚음 (다 가져가면 물건을 못 사서 다시 일어설 수 없었음)
        int paidDue = Mathf.Clamp(gm.gold - Seed, 0, due);
        gm.gold -= paidDue;
        int paidDebt = Mathf.Clamp((gm.gold - Seed) / 2, 0, gm.debt);
        gm.gold -= paidDebt;
        int paid = paidDue + paidDebt, unpaid = due - paidDue;
        gm.debt += unpaid - paidDebt;
        bool missed = unpaid > Mathf.FloorToInt(due * GraceRatio);

        if (unpaid > 0 && gm.gold > 0) lines.Add($"장사 밑천 {Money.Say(gm.gold)}는 남겨 뒀어요.");
        if (!missed) gm.missedWeeks = 0;

        if (gm.debt == 0)
            lines.Add($"<color=#9f9>{Money.Say(paid)}를 모두 냈어요.</color>");
        else if (unpaid == 0)
            lines.Add($"<color=#9f9>이번 돈은 모두 냈어요.</color>\n<color=#fc9>{(paidDebt > 0 ? $"밀린 빚도 {Money.Say(paidDebt)}를 갚아서 " : "밀린 빚은 ")}{Money.Say(gm.debt)}가 남았어요.</color>");
        else if (!missed)
            // 조금 모자란 건 빚으로만 남기고 밀린 걸로 세지 않음
            lines.Add($"<color=#fc9>{Money.Say(paid)}를 내고 {Money.Say(gm.debt)}가 빚으로 남았어요.\n조금 모자란 정도라 밀린 걸로 세지 않아요.</color>");
        else
        {
            gm.missedWeeks++; // 이름만 예전 그대로: 연속으로 못 낸 정산 수
            lines.Add($"<color=#f99>{Money.Say(paid)}만 내고 {Money.Say(gm.debt)}가 빚으로 남았어요.\n(연속 {gm.missedWeeks}번 밀림)</color>");
            if (gm.missedWeeks >= seizeAfter && Characters.PrincessBlocksSeize(gm))
                lines.Add("<color=#fc9>왕녀가 손을 써서 이번 압류를 막아 줬어요. (한 번뿐이에요)</color>");
            else if (gm.missedWeeks >= seizeAfter) lines.Add(Seize(gm));
            else lines.Add($"{seizeAfter}번 연속 밀리면 물건을 압류해요.");
        }

        // 4) 다음 임대료 날
        if (rentDue)
        {
            var d = Calendar.ToDate(gm.day + RentEvery);
            lines.Add($"\n다음 임대료: {d.month}월 {d.date}일 {Money.T(Rent)}");
        }
        Show(string.Join("\n", lines));
    }

    // 가방·진열대에서 가장 비싼 물건 하나를 가져가고 그 시세만큼 빚을 줄임
    string Seize(GameManager gm)
    {
        Item best = null; DisplayStand from = null;
        foreach (var it in gm.AllOwned(_ => true)) // 가방·가판대
            if (best == null || it.SellPrice > best.SellPrice) { best = it; from = null; }
        foreach (var s in DisplayStand.All)
            if (s.item != null && !s.reserved && (best == null || s.item.SellPrice > best.SellPrice)) { best = s.item; from = s; }
        if (best == null) return "<color=#f99>압류할 물건이 없어요.</color>";

        int value = best.fake ? 1 : best.SellPrice;
        if (from != null) from.Clear(); else gm.RemoveItem(best);
        gm.debt = Mathf.Max(0, gm.debt - value);
        if (gm.debt == 0) gm.missedWeeks = 0;
        return $"<color=#f99>{Josa.Eul(best.Name)} 압류당했어요. (빚 -{Money.T(value)}, 남은 빚 {Money.T(gm.debt)})</color>";
    }

    public void Show(string text) // 가운데 알림 창 (시작 이야기도 이 창으로 보여 줌)
    {
        report = report == null ? text : report + "\n\n" + text; // 창이 떠 있는데 또 알릴 일이 생기면 아래에 이어 붙임 (감옥에 있는 동안 정산 날이 지난 경우)
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // 창이 떠 있는 동안은 커서를 풀어 둠 (일시정지 메뉴를 닫으면 커서가 잠겨서 '확인'을 못 눌렀음)
    void Update()
    {
        if (report != null && !PauseMenu.IsOpen && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void Close()
    {
        report = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnGUI()
    {
        if (report == null || PauseMenu.IsOpen) return;
        GUI.depth = -6;
        UIScale.Apply();
        var text = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
        const float w = 620;
        float h = Mathf.Max(440, text.CalcHeight(new GUIContent(report), w - 48) + 120); // 글이 길면 창도 길게
        var box = new Rect((UIScale.W - w) / 2, (UIScale.H - h) / 2, w, h);
        GUI.color = new Color(0, 0, 0, 0.88f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(box.x + 24, box.y + 24, w - 48, h - 110), report, text);
        if (GUI.Button(new Rect(box.x + w / 2 - 100, box.yMax - 74, 200, 52), "확인", new GUIStyle(GUI.skin.button) { fontSize = 22 }))
            Close();
        UIScale.Reset();
    }
}
