using System.Collections.Generic;
using UnityEngine;

// 업적. J 키로 창을 열고 닫음
// - 업적: 게임 전체 (장사·제작·강화·평판·뒷골목·장소·길드·인물). 달성하면 작은 골드 보상
// - 1초마다 조건을 살펴 새로 달성한 것을 주고, 화면 위쪽에 알림을 띄움
// - 받은 것은 stats.achieved에 id로 저장 (두 번 받지 않음)
// - 합성 도감 보상·칭호는 합성 계열과 함께 지웠음 (stats.title 저장 칸은 남아 있음)
public class Achievements : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static Achievements instance;

    // ── 업적 ──
    public class Def
    {
        public string id, name, desc;
        public int gold;
        public System.Func<GameManager, bool> when;
    }

    static Def A(string id, string name, string desc, int gold, System.Func<GameManager, bool> when) =>
        new Def { id = id, name = name, desc = desc, gold = gold, when = when };

    public static readonly List<Def> All = new List<Def>
    {
        // 장사
        A("trade1",   "첫 거래",         "카운터에서 손님과 처음 거래하기",          10,  g => g.stats.trades >= 1),
        A("trade50",  "단골 장사꾼",     "손님과 50번 거래하기",                     40,  g => g.stats.trades >= 50),
        A("trade300", "거상",            "손님과 300번 거래하기",                    100, g => g.stats.trades >= 300),
        A("gold1k",   "첫 금화 백 개",        "금화 100개 모으기",                      30,  g => g.gold >= 1000),
        A("gold5k",   "부자 전당포",     "금화 500개 모으기",                      70,  g => g.gold >= 5000),
        A("hero10",   "용사의 단골집",   "베테랑 모험가에게 10번 팔기",                       50,  g => g.stats.heroSales >= 10),
        A("coll5",    "수집가의 친구",   "수집가에게 5번 팔기",                      40,  g => g.stats.collectorSales >= 5),
        A("noble5",   "귀족 상대",       "귀족에게 5번 팔기",                        40,  g => g.stats.nobleSales >= 5),
        A("royal",    "정직한 거래",     "변장한 왕족에게 흥정 없이 팔기",           40,  g => g.stats.royalHonest >= 1),
        A("day28",    "한 달 버티기",    "28일째까지 가게 지키기",                   40,  g => g.day >= 28),
        A("chess",    "체스판의 주인",   "체스 말 6종류를 모두 모으기",             100, g => ChessShelf.Complete(g)),
        // 제작·강화
        A("craft1",   "첫 망치질",       "작업대에서 무기 처음 만들기",              10,  g => g.stats.crafted >= 1),
        A("craft50",  "공방 주인",       "무기 50개 만들기",                         50,  g => g.stats.crafted >= 50),
        A("enh5",     "+5의 벽",         "무기를 +5까지 강화하기",                   40,  g => g.stats.maxEnhance >= 5),
        A("enh7",     "+7 도박사",       "무기를 +7까지 강화하기",                   70,  g => g.stats.maxEnhance >= 7),
        A("enh10",    "전설의 망치",     "무기를 +10까지 강화하기",                  100, g => g.stats.maxEnhance >= 10),
        A("sell5",    "고강화 상인",     "+5 이상 무기를 5번 팔기",                  40,  g => g.stats.soldPlus5 >= 5),
        A("shatter1", "와장창",          "강화하다 무기를 처음 부수기 (위로금)",     10,  g => g.stats.shattered >= 1),
        A("shatter20","산산조각 장인",   "무기를 20번 부수기",                       40,  g => g.stats.shattered >= 20),
        // 평판
        A("trust60",  "믿을 만한 가게",  "신뢰 60 넘기기",                           40,  g => g.trust >= 60),
        A("trust80",  "마을의 자랑",     "신뢰 80 넘기기",                           70,  g => g.trust >= 80),
        A("fame60",   "이름난 상점",     "명성 60 넘기기",                           40,  g => g.fame >= 60),
        A("fame80",   "왕국의 명점",     "명성 80 넘기기",                           70,  g => g.fame >= 80),
        A("shady60",  "장물아비",        "뒷골목 60 넘기기",                         40,  g => g.shady >= 60),
        // 뒷골목·장소
        A("smug5",    "밀수꾼",          "유통 금지 물건 5번 팔기",                  40,  g => g.stats.contrabandSold >= 5),
        A("caught",   "걸렸다!",         "경비병에게 처음 적발되기 (위로금)",        10,  g => g.stats.contrabandCaught >= 1),
        A("auc1",     "첫 낙찰",         "경매에서 처음 낙찰받기",                   30,  g => g.stats.auctionWins >= 1),
        A("auc10",    "경매왕",          "경매에서 10번 낙찰받기",                   70,  g => g.stats.auctionWins >= 10),
        A("arena5",   "격투장 단골",     "격투장 내기에서 5번 이기기",               40,  g => g.stats.arenaWins >= 5),
        A("dice1k",   "주사위 대박",     "도박장에서 금화 100개 넘게 따기",             40,  g => g.stats.casinoProfit >= 1000),
        // 길드
        A("guild10",  "길드 단골",       "길드 의뢰 10건 끝내기",                    40,  g => g.guildDone >= 10),
        A("rank1",    "은빛 증표",       "길드 은 등급 되기",                        30,  g => g.guildRank >= 1),
        A("rank2",    "금빛 증표",       "길드 금 등급 되기",                        50,  g => g.guildRank >= 2),
        A("rank3",    "미스릴 증표",     "길드 미스릴 등급 되기",                    100, g => g.guildRank >= 3),
        // 인물
        A("friend",   "특별한 사이",     "단골 인물 한 명과 특별한 사이 되기",       50,  g => Characters.All.Exists(d => Characters.Has(g, d.id, 3))),
    };

    // 빼 둔 기능으로만 이룰 수 있는 업적은 창에서 숨김 (Features)
    static readonly string[] EnhanceIds = { "enh5", "enh7", "enh10", "shatter1", "shatter20", "sell5" };
    static readonly string[] WeaponIds = { "craft1", "craft50" };
    static readonly string[] TravelIds = { "smug5", "auc1", "auc10", "arena5", "dice1k", "guild10", "rank1", "rank2", "rank3" };
    static readonly List<Def> Shown = All.FindAll(a =>
        (Features.Enhance || System.Array.IndexOf(EnhanceIds, a.id) < 0) && (Features.Craft || System.Array.IndexOf(WeaponIds, a.id) < 0) && (Features.Travel || System.Array.IndexOf(TravelIds, a.id) < 0));

    static bool Got(GameManager gm, string id) => gm.stats.achieved != null && gm.stats.achieved.Contains(id);

    // ── 알림 ──
    readonly Queue<(string head, string body)> toasts = new Queue<(string, string)>();
    (string head, string body) current;
    float toastUntil;
    float nextCheck;
    GameManager shownFor; // 알림이 어느 게임의 것인지

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("Achievements");
        instance = go.AddComponent<Achievements>();
        DontDestroyOnLoad(go);
    }

    void OnDestroy() { IsOpen = false; }

    public static void Open()
    {
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Close()
    {
        IsOpen = false;
        if (!InventoryWindow.Docked && !InventoryWindow.IsOpen && PanelStation.Current == null && !EvolutionGuide.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (gm != shownFor) { shownFor = gm; toasts.Clear(); current = default; toastUntil = 0; } // 새 게임·불러오기: 지난 게임에서 밀린 알림은 버림

        if (Keys.Feats.Down)
        {
            if (IsOpen) Close();
            else if (!OpeningCutscene.Playing && !PauseMenu.IsOpen && !TravelMenu.IsOpen && !WeeklyBill.IsOpen && PanelStation.Current == null && !TradePanel.IsOpen && !EvolutionGuide.IsOpen) Open();
        }

        if (Time.unscaledTime >= nextCheck) { nextCheck = Time.unscaledTime + 1f; Check(gm); }
        if (Time.unscaledTime >= toastUntil && toasts.Count > 0) { current = toasts.Dequeue(); toastUntil = Time.unscaledTime + 4f; }
    }

    // 새로 달성한 업적·도감 보상 주기 (public: 시험용)
    public static void Check(GameManager gm)
    {
        if (gm.stats.achieved == null) gm.stats.achieved = new List<string>();
        foreach (var a in All)
        {
            if (Got(gm, a.id) || !a.when(gm)) continue;
            gm.stats.achieved.Add(a.id);
            gm.gold += a.gold;
            instance?.toasts.Enqueue(($"업적 달성! {a.name}", $"{a.desc} · +{Money.T(a.gold)}"));
        }
    }

    // ── 창 ──
    Vector2 scroll;
    float contentH = 1000;
    const float W = 1100, H = 860;

    static GUIStyle S(int size, bool bold = false, TextAnchor a = TextAnchor.UpperLeft) =>
        new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = a, wordWrap = true, richText = true };

    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null || PauseMenu.IsOpen) return;
        UIScale.Apply();
        GUI.depth = -20;

        if (IsOpen) DrawWindow(gm);

        // 달성 알림 (화면 위쪽 가운데, 창보다 위에)
        if (Time.unscaledTime < toastUntil && current.head != null)
        {
            var r = TradePanel.IsOpen ? new Rect(UIScale.W - 432, 6, 412, 82) // 거래 중: 가운데는 손님 말풍선 자리라 오른쪽 가판대 창 위에
                : new Rect((UIScale.W - 640) / 2, 6, 640, 82); // 맨 위: 업적·안내서 창 제목을 가리지 않게
            GUI.color = new Color(0.1f, 0.08f, 0.02f, 0.92f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y + 8, r.width, 36), $"<color=#ffd966>{current.head}</color>", S(26, true, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(r.x + 10, r.y + 46, r.width - 20, 32), current.body, S(18, false, TextAnchor.MiddleCenter));
        }

        UIScale.Reset();
    }

    void DrawWindow(GameManager gm)
    {
        var box = new Rect((UIScale.W - W) / 2, (UIScale.H - H) / 2, W, H);
        GUI.color = new Color(0.06f, 0.05f, 0.07f, 0.98f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float x = box.x + 28, w = W - 56, y = box.y + 18;
        int done = 0; foreach (var a in Shown) if (Got(gm, a.id)) done++;
        GUI.Label(new Rect(x, y, w, 44), "업적", S(32, true));
        GUI.Label(new Rect(x, y + 8, w, 30), $"업적 {done} / {Shown.Count}  ·  J 또는 Esc로 닫기", S(18, false, TextAnchor.UpperRight));
        y += 56;

        var view = new Rect(x, y, w, box.yMax - 84 - y);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 24, contentH));
        float cy = DrawAchievements(gm, w - 30);
        contentH = Mathf.Max(cy + 20, view.height);
        GUI.EndScrollView();

        if (GUI.Button(new Rect(box.center.x - 110, box.yMax - 66, 220, 48), "닫기", new GUIStyle(GUI.skin.button) { fontSize = 22 })) Close();
    }

    float DrawAchievements(GameManager gm, float w)
    {
        float y = 0;
        const int cols = 2;
        float cw = w / cols;
        for (int i = 0; i < Shown.Count; i++)
        {
            var a = Shown[i];
            bool got = Got(gm, a.id);
            var r = new Rect((i % cols) * cw, y + (i / cols) * 66, cw - 10, 60);
            GUI.color = got ? new Color(0.2f, 0.3f, 0.15f, 0.9f) : new Color(0.15f, 0.15f, 0.17f, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string head = got ? $"<color=#a6ff99>✓ {a.name}</color>" : $"<color=#bbbbbb>{a.name}</color>";
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 110, 28), head, S(19, true));
            GUI.Label(new Rect(r.xMax - 100, r.y + 4, 92, 28), $"<color=#ffd966>{Money.T(a.gold)}</color>", S(17, false, TextAnchor.UpperRight));
            GUI.Label(new Rect(r.x + 10, r.y + 32, r.width - 20, 26), $"<color=#999999>{a.desc}</color>", S(15));
        }
        return y + ((Shown.Count + cols - 1) / cols) * 66;
    }
}
