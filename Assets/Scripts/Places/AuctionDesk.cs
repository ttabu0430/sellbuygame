using System.Collections.Generic;
using UnityEngine;

// 경매장: 매일 귀한 물건 3점이 경매에 나옴
// - 입찰하면 값이 10%씩 오르고, 경쟁자가 따라 올릴지 정함 (경쟁자마다 속으로 정한 최대 금액이 있음)
// - 경쟁자가 포기하면 낙찰: 그 값을 내고 물건을 가방에 받음
// - 포기하면 경쟁자가 가져감. 한 물건은 하루에 한 번만 경매
// 감정가는 시세. 감정가보다 싸게 낙찰받으면 가게에서 남길 수 있음
// 출품: 내가 만든 진화 무기를 하루 1점 맡겨 팔 수 있음 (DrawConsign)
public class AuctionDesk : PanelStation
{
    public override string Title => "경매장";
    public override string GetPrompt() => "[E] 경매 참가";

    class Lot
    {
        public Item item;
        public int price;      // 지금 최고가
        public int rivalMax;   // 경쟁자가 낼 수 있는 최대
        public string rival;
        public bool mine;      // 지금 최고가가 내 입찰인가
        public int state;      // 0 진행 중, 1 낙찰, 2 놓침
        public readonly List<(int price, bool mine)> log = new List<(int, bool)>(); // 부른 값 기록
        public float answerAt; // 0이 아니면 경쟁자가 고민 중 (이 시각에 답함)
    }

    static readonly string[] Rivals = { "수집가 오웬", "백작 바론", "상인 길드장 모라", "가면 쓴 신사", "마법사 실비아", "자작 오스카" };

    readonly List<Lot> lots = new List<Lot>();
    int lotsDay = -1;

    protected override void OnOpen()
    {
        var gm = GameManager.Instance;
        if (lotsDay != gm.day) MakeLots(gm);
    }

    void MakeLots(GameManager gm)
    {
        lotsDay = gm.day;
        lots.Clear();
        for (int i = 0; i < 3; i++)
        {
            Item it;
            float r = Random.value;
            // 영웅 전리품 35%, 전설 전리품 10%, 귀한 석상·사치품 20%, 상급 마법북 15%, +3~6 무기 20%
            if (r < 0.35f) it = MonsterLoot.Pick(gm, 3, 3);
            else if (r < 0.45f) it = MonsterLoot.Pick(gm, 4, 4);
            else if (r < 0.65f) { var pool = gm.treasures.FindAll(t => t.tier >= 1); it = new Item(pool[Random.Range(0, pool.Count)]); }
            else if (r < 0.8f) { var pool = gm.books.FindAll(b => b.tier == 2); it = new Item(pool[Random.Range(0, pool.Count)]); }
            else it = new Item(gm.weapons[Random.Range(0, gm.weapons.Count)], Random.Range(3, 7));
            int value = it.SellPrice;
            lots.Add(new Lot
            {
                item = it,
                price = Mathf.Max(5, Mathf.RoundToInt(value * 0.5f)),
                rivalMax = Mathf.RoundToInt(value * Random.Range(0.85f, 1.5f)), // 돈 균형: 0.7~1.4에서 올림
                rival = Rivals[Random.Range(0, Rivals.Length)],
            });
        }
    }

    public void NewDay() => lotsDay = -1;

    static int Step(int price) => Mathf.Max(1, Mathf.RoundToInt(price * 0.1f));

    protected override void DrawBody(float x, float y, float w)
    {
        string[] tabs = { "경매 참가", "내 진화 무기 출품" };
        for (int i = 0; i < 2; i++)
        {
            GUI.color = tab == i ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + i * 250, y, 240, 40), tabs[i], Button(19))) tab = i;
        }
        GUI.color = Color.white;
        y += 50;
        if (tab == 1) DrawConsign(x, y, w); else DrawLots(x, y, w);
    }

    void DrawLots(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 60), "입찰하면 값이 10%씩 올라요. 경쟁자가 포기하면 낙찰!\n감정가는 시세예요. 그보다 싸게 사면 가게에서 남길 수 있어요.", Label(18));
        y += 56;

        foreach (var lot in lots)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(x, y, w, 118), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 14, y + 8, w - 300, 30), $"<b>{lot.item.Name}</b>", Label(22));
            int hint = lot.state == 0 ? Characters.AuctionHint(gm, lot.rivalMax) : -1; // 클라라 효과
            GUI.Label(new Rect(x + 14, y + 40, w - 300, 26), $"감정가 {lot.item.SellPrice} G · 크기 {lot.item.recipe.Size.x}×{lot.item.recipe.Size.y}칸"
                + (hint > 0 ? $"  <color=#f9c>클라라: 약 {hint} G까지</color>" : ""), Label(17));
            string status = lot.state == 1 ? "<color=#9f9>낙찰받았어요</color>"
                          : lot.state == 2 ? $"<color=#f99>{lot.rival}에게 넘어갔어요</color>"
                          : lot.answerAt > 0 ? $"최고가 <b>{lot.price} G</b> (내 입찰) · <color=#ffd966>{lot.rival} 고민 중{new string('.', 1 + (int)(Time.unscaledTime * 3) % 3)}</color>"
                          : lot.mine ? $"최고가 <b>{lot.price} G</b> (내 입찰)"
                          : $"최고가 <b>{lot.price} G</b> ({lot.rival})";
            GUI.Label(new Rect(x + 14, y + 72, w - 300, 30), status, Label(19));
            if (lot.log.Count > 0) GUI.Label(new Rect(x + 14, y + 96, w - 300, 20), LogText(lot), Label(14));

            if (lot.state == 0)
            {
                int next = lot.price + Step(lot.price);
                GUI.enabled = gm.gold >= next && lot.answerAt == 0;
                if (GUI.Button(new Rect(x + w - 270, y + 14, 256, 50), $"{next} G 입찰", Button(20))) Bid(lot);
                GUI.enabled = lot.answerAt == 0;
                if (GUI.Button(new Rect(x + w - 270, y + 68, 256, 40), "포기", Button(18))) { lot.state = 2; Note($"{lot.item.Name}은(는) {lot.rival}에게 넘어갔어요", false); }
                GUI.enabled = true;
            }
            y += 120;
        }
        GUI.Label(new Rect(x, y, w, 26), $"지금까지 낙찰 {gm.stats.auctionWins}번", Label(17, false, TextAnchor.MiddleCenter));
    }

    void Bid(Lot lot)
    {
        var gm = GameManager.Instance;
        int bid = lot.price + Step(lot.price);
        if (gm.gold < bid) { Note("돈이 모자라요", false); return; }
        if (!gm.CanFit(lot.item)) { Note("인벤토리에 자리가 없어요 (Tab으로 정리)", false); return; }
        if (!gm.SpendTime(GameManager.GambleMinutes)) { Note("밤 12시가 넘었어요. 경매장도 문을 닫아요", false); return; }

        lot.price = bid;
        lot.mine = true;
        lot.log.Add((bid, true));
        lot.answerAt = Time.unscaledTime + AnswerDelay; // 경쟁자가 잠깐 고민한 뒤 답함 (Update → Answer)
        Note($"{bid} G를 불렀어요. {lot.rival}이(가) 고민해요...", true);
    }

    public const float AnswerDelay = 0.9f;
    void BidAt(int i) { if (i >= 0 && i < lots.Count) Bid(lots[i]); } // 번호로 입찰 (에디터 시험용, SendMessage)

    // 부른 값 기록: 최근 6개, 내 값은 초록색
    static string LogText(Lot lot)
    {
        var parts = new List<string>();
        for (int i = Mathf.Max(0, lot.log.Count - 6); i < lot.log.Count; i++)
            parts.Add(lot.log[i].mine ? $"<color=#9f9>나 {lot.log[i].price}</color>" : $"<color=#ccc>{lot.log[i].price}</color>");
        return "<color=#999>기록:</color> " + (lot.log.Count > 6 ? "… → " : "") + string.Join(" → ", parts);
    }

    void Answer(Lot lot)
    {
        var gm = GameManager.Instance;
        lot.answerAt = 0;
        int bid = lot.price;

        // 경쟁자: 최대 금액 안이면 대개 따라 올림
        int counter = bid + Step(bid);
        if (counter <= lot.rivalMax && Random.value < 0.85f)
        {
            lot.price = counter;
            lot.mine = false;
            lot.log.Add((counter, false));
            Tell($"{lot.rival}: {counter} G!", false);
            return;
        }

        // 낙찰 (고민하는 사이 돈이나 가방 자리가 없어졌으면 놓침)
        if (gm.gold < bid || !gm.CanFit(lot.item))
        {
            lot.state = 2;
            Tell($"돈이나 인벤토리 자리가 모자라 {lot.item.Name}은(는) {lot.rival}에게 넘어갔어요", false);
            return;
        }
        gm.gold -= bid;
        lot.item.cost = bid;
        gm.RecordBuy();
        gm.AddItem(lot.item);
        gm.stats.auctionWins++;
        lot.state = 1;
        Tell($"낙찰! {lot.item.Name}을(를) {bid} G에 샀어요 (감정가 {lot.item.SellPrice} G)", true);
    }

    // 창이 열려 있으면 창 안에, 닫혀 있으면 화면 가운데에 알림
    void Tell(string text, bool good)
    {
        Note(text, good);
        if (PanelStation.Current != this && GameManager.Instance != null) GameManager.Instance.ShowMessage("경매장: " + text, 4f);
    }

    // ── 내 진화 무기 출품 ──
    // 진화 무기는 나만 만들 수 있음. 하루 1점을 맡기면 경쟁자들이 입찰해 시세의 약 1.1~2배에 팔림
    // 단계가 높고 드문 무기(순혈·특수 조합·전설 고유·변이)일수록 비싸게. 수수료 10%, 5분
    public const float ConsignFee = 0.1f;
    [System.NonSerialized] public int tab; // 0 경매 참가, 1 출품
    Vector2 consignScroll;

    // 경매장 손님들이 탐내는 정도 (시세에 곱함)
    // 낙찰 배수: 1차도 평균 약 1.5배 (용사 손님과 비슷), 드문 무기는 최대 2배
    static float MinMul(float dm) => Mathf.Min(2f, 1.1f * dm);
    static float MaxMul(float dm) => Mathf.Min(2f, 1.7f * dm);
    public static float Demand(Item it)
    {
        var info = WeaponEvolution.InfoOf(it.recipe);
        if (info == null) return 1f;
        float d = info.stage >= 3 ? 1.35f : info.stage == 2 ? 1.15f : 1f;
        if (info.combo) d += 0.15f;
        if (info.pure && info.stage >= 3) d += 0.25f; // 순혈은 3차에서만
        if (info.signature) d += 0.35f;
        if (info.mutant) d += 0.3f;
        return d;
    }

    // 유통 금지(저주 계열)는 경매장이 안 받음 → 암시장으로
    static bool Evolved(Item it) => it.recipe.type == ItemType.Weapon && WeaponEvolution.InfoOf(it.recipe) != null && !it.Contraband;

    // 출품 연출: 경쟁자들이 하나씩 값을 부르는 모습 (돈은 연출이 끝날 때 들어옴)
    class Call { public string who; public int price; }
    readonly List<Call> calls = new List<Call>();
    float callsStart;
    static int callsGold;   // 연출이 끝나면 받을 돈 (수수료 뺀 값). 연출 중 저장하면 이 돈도 넣어서 저장
    public static int PendingGold => callsGold;
    string callsResult;     // 끝나면 보여 줄 결과
    public const float CallGap = 0.7f;
    bool CallsRunning => callsGold > 0;
    int CallsShown => Mathf.Min(calls.Count, 1 + (int)((Time.unscaledTime - callsStart) / CallGap));

    // 패널을 닫아도 연출 시간이 지나면 돈을 줌. 경쟁자 답도 여기서
    void Update()
    {
        if (CallsRunning && Time.unscaledTime - callsStart >= calls.Count * CallGap) FinishCalls();
        foreach (var lot in lots) if (lot.answerAt > 0 && Time.unscaledTime >= lot.answerAt) Answer(lot);
    }

    void FinishCalls()
    {
        if (!CallsRunning) return;
        if (GameManager.Instance == null) { callsGold = 0; return; } // 끌 때: 이미 저장에 넣어 둠
        GameManager.Instance.gold += callsGold;
        callsGold = 0;
        Tell(callsResult, true);
    }

    void DrawCalls(float x, float y, float w)
    {
        int shown = CallsShown;
        for (int i = 0; i < shown; i++)
        {
            var c = calls[i];
            bool last = i == calls.Count - 1;
            string line = last && !CallsRunning ? $"<color=#9f9><b>{c.who}: {c.price} G — 낙찰!</b></color>" : $"{c.who}: <b>{c.price} G</b>";
            GUI.Label(new Rect(x + 20, y + i * 30, w - 40, 30), line, Label(i == shown - 1 ? 21 : 18));
        }
        if (CallsRunning) GUI.Label(new Rect(x + 20, y + shown * 30, w - 40, 30), "<color=#aaa>" + new string('.', 1 + (int)(Time.unscaledTime * 3) % 3) + "</color>", Label(20));
    }

    void DrawConsign(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 56), "내가 진화시킨 무기를 맡기면 경쟁자들이 입찰해요. 드문 무기일수록 비싸게 팔려요.\n하루 1점 · 수수료 10% · 5분 · 유통 금지(저주 계열) 무기는 암시장으로", Label(17));
        y += 60;
        if (gm.consignDay == gm.day)
        {
            GUI.Label(new Rect(x, y, w, 30), CallsRunning ? "<color=#ffd966>경쟁자들이 값을 부르고 있어요...</color>" : "<color=#ffd966>오늘은 이미 출품했어요. 내일 다시 오세요.</color>", Label(19));
            if (calls.Count > 0) DrawCalls(x, y + 40, w);
            return;
        }

        var mine = gm.bag.FindAll(Evolved);
        if (mine.Count == 0) { GUI.Label(new Rect(x, y, w, 60), "인벤토리에 진화 무기가 없어요.\n<size=15>모루에서 +3 · +6 · +9 무기에 촉매를 넣어 진화시켜요.</size>", Label(18)); return; }

        var view = new Rect(x, y, w, 330);
        consignScroll = GUI.BeginScrollView(view, consignScroll, new Rect(0, 0, w - 20, mine.Count * 70));
        float sy = 0;
        foreach (var it in mine)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(0, sy, w - 20, 64), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float dm = Demand(it);
            int lo = Mathf.RoundToInt(it.SellPrice * MinMul(dm)), hi = Mathf.RoundToInt(it.SellPrice * MaxMul(dm));
            GUI.Label(new Rect(10, sy + 4, w - 220, 30), $"<b>{it.Name}</b>  <size=15>{WeaponEvolution.Category(it.recipe)}</size>", Label(18));
            GUI.Label(new Rect(10, sy + 34, w - 220, 26), $"시세 {it.SellPrice} G · 예상 낙찰 {lo}~{hi} G (수수료 빼기 전)", Label(15));
            if (GUI.Button(new Rect(w - 200, sy + 12, 170, 42), "출품", Button(19))) { Consign(it); break; }
            sy += 70;
        }
        GUI.EndScrollView();
    }

    void Consign(Item it)
    {
        var gm = GameManager.Instance;
        if (!gm.SpendTime(GameManager.GambleMinutes)) { Note("밤 12시가 넘었어요. 경매장도 문을 닫아요", false); return; }
        float dm = Demand(it);
        // 경쟁자 2~4명이 속으로 정한 최대 금액 중 가장 큰 값 근처에서 낙찰
        int bidders = Random.Range(2, 5);
        var names = new List<string>(Rivals);
        for (int i = 0; i < names.Count; i++) { int j = Random.Range(i, names.Count); (names[i], names[j]) = (names[j], names[i]); }
        names.RemoveRange(bidders, names.Count - bidders); // 서로 다른 경쟁자 bidders명
        float best = 0;
        for (int i = 0; i < bidders; i++) best = Mathf.Max(best, Random.Range(0.75f, 1.25f));
        float mul = Mathf.Clamp(best * 1.35f * dm, MinMul(dm), MaxMul(dm));
        int price = Mathf.RoundToInt(it.SellPrice * mul);
        int fee = Mathf.RoundToInt(price * ConsignFee);
        string winner = names[Random.Range(0, bidders)];

        // 부르는 값: 시세의 80%에서 낙찰가까지 차례로 오름. 같은 사람이 연달아 부르지 않음, 마지막은 낙찰자
        calls.Clear();
        int n = Mathf.Min(9, bidders * 2 + Random.Range(0, 3));
        int start = Mathf.RoundToInt(it.SellPrice * 0.8f);
        string prev = null;
        for (int i = 0; i < n; i++)
        {
            string who = winner;
            if (i < n - 1)
            {
                int tries = 0; // 2명뿐이면 조건을 못 맞출 수 있어 20번 뒤엔 그냥 씀
                do who = names[Random.Range(0, bidders)]; while ((who == prev || (i == n - 2 && who == winner)) && ++tries < 20);
            }
            int p = i == n - 1 ? price : Mathf.RoundToInt(Mathf.Lerp(start, price, (i + 1f) / n) * Random.Range(0.97f, 1f));
            if (calls.Count > 0 && i < n - 1) p = Mathf.Min(price - 1, Mathf.Max(p, calls[calls.Count - 1].price + 1));
            calls.Add(new Call { who = who, price = p });
            prev = who;
        }
        callsStart = Time.unscaledTime;
        callsGold = Mathf.Max(1, price - fee);
        callsResult = $"{winner}에게 {price} G에 낙찰! 수수료 {fee} G를 빼고 +{price - fee} G" + gm.RecordDeal(it, price - fee);

        gm.RemoveItem(it);
        gm.stats.auctionSold++;
        gm.consignDay = gm.day;
        Reputation.Add(Reputation.Kind.Fame, dm >= 1.5f ? 2 : 1, "경매장에 진화 무기를 출품했어요");
        Note("출품했어요! 경쟁자들이 값을 불러요", true);
    }

    // 연출 중에 게임을 끄거나 저장 칸을 바꿔도 돈을 잃지 않게
    void OnDisable() => FinishCalls();
    void OnApplicationQuit() => FinishCalls();
}
