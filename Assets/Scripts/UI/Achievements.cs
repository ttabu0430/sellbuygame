using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 업적과 진화 도감 보상. J 키로 창을 열고 닫음
// - 업적: 게임 전체 (장사·제작·강화·진화·평판·뒷골목·장소·길드·인물). 달성하면 작은 골드 보상
// - 도감 보상: 진화 도감 개수(10 · 25 · 50 …)와 분류 완성(1차 · 혼합 · 순혈 …)
//   보상은 강화·진화 확률 영구 보너스 + 명성 + 칭호. 칭호는 하나 골라 달 수 있음 (화면 위에 보임)
// - 1초마다 조건을 살펴 새로 달성한 것을 주고, 화면 위쪽에 알림을 띄움
// - 받은 것은 stats.achieved에 id로 저장 (보너스도 여기서 계산하므로 두 번 받지 않음)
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

    static bool AnyEvolved(GameManager g, System.Func<WeaponEvolution.Info, bool> f)
    {
        foreach (var n in g.evolveSeen) { var r = WeaponEvolution.Find(n); if (r != null && f(WeaponEvolution.InfoOf(r))) return true; }
        return false;
    }

    public static readonly List<Def> All = new List<Def>
    {
        // 장사
        A("trade1",   "첫 거래",         "카운터에서 손님과 처음 거래하기",          20,  g => g.stats.trades >= 1),
        A("trade50",  "단골 장사꾼",     "손님과 50번 거래하기",                     100, g => g.stats.trades >= 50),
        A("trade300", "거상",            "손님과 300번 거래하기",                    300, g => g.stats.trades >= 300),
        A("gold1k",   "첫 천 냥",        "골드 1,000 G 모으기",                      50,  g => g.gold >= 1000),
        A("gold5k",   "부자 전당포",     "골드 5,000 G 모으기",                      200, g => g.gold >= 5000),
        A("hero10",   "용사의 단골집",   "용사에게 10번 팔기",                       150, g => g.stats.heroSales >= 10),
        A("coll5",    "수집가의 친구",   "수집가에게 5번 팔기",                      100, g => g.stats.collectorSales >= 5),
        A("noble5",   "귀족 상대",       "귀족에게 5번 팔기",                        100, g => g.stats.nobleSales >= 5),
        A("royal",    "정직한 거래",     "변장한 왕족에게 흥정 없이 팔기",           100, g => g.stats.royalHonest >= 1),
        A("day28",    "한 달 버티기",    "28일째까지 가게 지키기",                   100, g => g.day >= 28),
        // 제작·강화
        A("craft1",   "첫 망치질",       "작업대에서 무기 처음 만들기",              20,  g => g.stats.crafted >= 1),
        A("craft50",  "공방 주인",       "무기 50개 만들기",                         150, g => g.stats.crafted >= 50),
        A("enh5",     "+5의 벽",         "무기를 +5까지 강화하기",                   100, g => g.stats.maxEnhance >= 5),
        A("enh7",     "+7 도박사",       "무기를 +7까지 강화하기",                   200, g => g.stats.maxEnhance >= 7),
        A("enh10",    "전설의 망치",     "무기를 +10까지 강화하기",                  300, g => g.stats.maxEnhance >= 10),
        A("sell5",    "고강화 상인",     "+5 이상 무기를 5번 팔기",                  100, g => g.stats.soldPlus5 >= 5),
        A("shatter1", "와장창",          "강화하다 무기를 처음 부수기 (위로금)",     20,  g => g.stats.shattered >= 1),
        A("shatter20","산산조각 장인",   "무기를 20번 부수기",                       100, g => g.stats.shattered >= 20),
        // 진화
        A("evo1",     "첫 진화",         "무기를 처음 진화시키기",                   30,  g => g.stats.evolved >= 1),
        A("evo20",    "진화 연구",       "진화에 20번 성공하기",                     150, g => g.stats.evolved >= 20),
        A("mutant",   "돌연변이",        "변이 무기 얻기",                           100, g => g.stats.mutated >= 1),
        A("combo",    "궁합",            "특수 조합 무기 만들기",                    100, g => AnyEvolved(g, i => i.combo)),
        A("pure",     "순혈",            "순혈 무기 만들기",                         200, g => AnyEvolved(g, i => i.pure && i.stage == 3)),
        A("sig",      "괴물의 이름",     "전설 고유 무기 만들기",                    200, g => AnyEvolved(g, i => i.signature)),
        // 평판
        A("trust60",  "믿을 만한 가게",  "신뢰 60 넘기기",                           100, g => g.trust >= 60),
        A("trust80",  "마을의 자랑",     "신뢰 80 넘기기",                           200, g => g.trust >= 80),
        A("fame60",   "이름난 상점",     "명성 60 넘기기",                           100, g => g.fame >= 60),
        A("fame80",   "왕국의 명점",     "명성 80 넘기기",                           200, g => g.fame >= 80),
        A("shady60",  "장물아비",        "뒷골목 60 넘기기",                         100, g => g.shady >= 60),
        // 뒷골목·장소
        A("smug5",    "밀수꾼",          "유통 금지 물건 5번 팔기",                  100, g => g.stats.contrabandSold >= 5),
        A("caught",   "걸렸다!",         "경비병에게 처음 적발되기 (위로금)",        20,  g => g.stats.contrabandCaught >= 1),
        A("auc1",     "첫 낙찰",         "경매에서 처음 낙찰받기",                   50,  g => g.stats.auctionWins >= 1),
        A("auc10",    "경매왕",          "경매에서 10번 낙찰받기",                   200, g => g.stats.auctionWins >= 10),
        A("con1",     "첫 출품",         "경매장에 내 진화 무기를 처음 출품하기",     50,  g => g.stats.auctionSold >= 1),
        A("con10",    "이름난 대장장이", "경매장에 진화 무기 10번 출품하기",         150, g => g.stats.auctionSold >= 10),
        A("arena5",   "격투장 단골",     "격투장 내기에서 5번 이기기",               100, g => g.stats.arenaWins >= 5),
        A("dice1k",   "주사위 대박",     "도박장에서 1,000 G 넘게 따기",             100, g => g.stats.casinoProfit >= 1000),
        // 길드
        A("guild10",  "길드 단골",       "길드 의뢰 10건 끝내기",                    100, g => g.guildDone >= 10),
        A("rank1",    "은빛 증표",       "길드 은 등급 되기",                        50,  g => g.guildRank >= 1),
        A("rank2",    "금빛 증표",       "길드 금 등급 되기",                        150, g => g.guildRank >= 2),
        A("rank3",    "미스릴 증표",     "길드 미스릴 등급 되기",                    300, g => g.guildRank >= 3),
        // 인물
        A("friend",   "특별한 사이",     "단골 인물 한 명과 특별한 사이 되기",       150, g => Characters.All.Exists(d => Characters.Has(g, d.id, 3))),
    };

    // ── 도감 보상 ──
    public class CodexReward
    {
        public string id, name, title;  // title: 받는 칭호 (없으면 null)
        public int count;               // 개수 보상: 모은 수. 분류 보상이면 0
        public string category;         // 분류 완성 보상: WeaponEvolution.Categories 중 하나
        public int evolve, strike, fame; // 진화 +%, 강화 +%, 명성
    }

    static CodexReward C(int count, int evolve, int strike, int fame, string title) =>
        new CodexReward { id = "codex" + count, name = $"도감 {count}종", count = count, evolve = evolve, strike = strike, fame = fame, title = title };
    static CodexReward K(string cat, int evolve, int strike, int fame, string title) =>
        new CodexReward { id = "cat_" + cat, name = $"{cat} 완성", category = cat, evolve = evolve, strike = strike, fame = fame, title = title };

    public static readonly List<CodexReward> Codex = new List<CodexReward>
    {
        C(10,   1, 0, 1,  "진화 입문자"),
        C(25,   0, 1, 2,  null),
        C(50,   1, 0, 3,  "진화 수집가"),
        C(100,  0, 1, 5,  null),
        C(200,  1, 0, 5,  "진화 연구가"),
        C(300,  0, 1, 8,  null),
        C(500,  2, 0, 10, "진화의 대가"),
        C(1026, 2, 2, 20, "만물의 대장장이"),
        K("1차",       1, 0, 3, "첫걸음 장인"),
        K("2차 상위",  0, 1, 3, "정통파 대장장이"),
        K("혼합",      1, 0, 5, "잡종 실험가"),
        K("특수 조합", 0, 1, 5, "조합의 귀재"),
        K("3차 전설",  1, 0, 5, "전설 제련사"),
        K("순혈",      0, 1, 5, "순혈주의자"),
        K("전설 고유", 1, 0, 8, "괴물 사냥꾼"),
        K("변이",      0, 1, 5, "변이 수집가"),
    };

    static bool Got(GameManager gm, string id) => gm.stats.achieved != null && gm.stats.achieved.Contains(id);

    // 받은 도감 보상으로 오른 확률 (%p)
    public static int EvolveBonus { get { var gm = GameManager.Instance; int s = 0; if (gm != null) foreach (var c in Codex) if (Got(gm, c.id)) s += c.evolve; return s; } }
    public static int StrikeBonus { get { var gm = GameManager.Instance; int s = 0; if (gm != null) foreach (var c in Codex) if (Got(gm, c.id)) s += c.strike; return s; } }

    // 도감 진행: 분류별 (모은 수, 전체 수)
    public static (int found, int total) CategoryProgress(GameManager gm, string cat)
    {
        var seen = new HashSet<string>(gm.evolveSeen);
        int f = 0, t = 0;
        foreach (var r in WeaponEvolution.All)
        {
            if (WeaponEvolution.Category(r) != cat) continue;
            t++;
            if (seen.Contains(r.name)) f++;
        }
        return (f, t);
    }

    static bool CodexDone(GameManager gm, CodexReward c)
    {
        if (c.count > 0) return gm.evolveSeen.Count >= Mathf.Min(c.count, WeaponEvolution.All.Count);
        var p = CategoryProgress(gm, c.category);
        return p.total > 0 && p.found >= p.total;
    }

    // ── 알림 ──
    readonly Queue<(string head, string body)> toasts = new Queue<(string, string)>();
    (string head, string body) current;
    float toastUntil;
    float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("Achievements");
        instance = go.AddComponent<Achievements>();
        DontDestroyOnLoad(go);
    }

    void OnDestroy() { IsOpen = false; }

    public static void Open() => Open(-1);

    // tabIndex: 0 업적, 1 도감 보상·칭호 (-1이면 마지막에 본 탭)
    public static void Open(int tabIndex)
    {
        if (instance != null && tabIndex >= 0) { instance.tab = tabIndex; instance.scroll = Vector2.zero; }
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

        var kb = Keyboard.current;
        if (kb != null && kb.jKey.wasPressedThisFrame)
        {
            if (IsOpen) Close();
            else if (!PauseMenu.IsOpen && !Ending.IsOpen && !TravelMenu.IsOpen && !WeeklyBill.IsOpen && PanelStation.Current == null && !TradePanel.IsOpen && !EvolutionGuide.IsOpen) Open();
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
            instance?.toasts.Enqueue(($"업적 달성! {a.name}", $"{a.desc} · +{a.gold} G"));
        }
        foreach (var c in Codex)
        {
            if (Got(gm, c.id) || !CodexDone(gm, c)) continue;
            gm.stats.achieved.Add(c.id);
            if (c.fame > 0) Reputation.Add(Reputation.Kind.Fame, c.fame, $"진화 도감 · {c.name}");
            if (c.title != null && string.IsNullOrEmpty(gm.stats.title)) gm.stats.title = c.title; // 첫 칭호는 바로 달아 줌
            instance?.toasts.Enqueue(($"도감 보상! {c.name}", RewardText(c)));
        }
    }

    public static string RewardText(CodexReward c)
    {
        var parts = new List<string>();
        if (c.evolve > 0) parts.Add($"진화 확률 +{c.evolve}%");
        if (c.strike > 0) parts.Add($"강화 확률 +{c.strike}%");
        if (c.fame > 0) parts.Add($"명성 +{c.fame}");
        if (c.title != null) parts.Add($"칭호 〈{c.title}〉");
        return string.Join(" · ", parts);
    }

    // ── 창 ──
    int tab; // 0 업적, 1 도감 보상·칭호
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
            var r = new Rect((UIScale.W - 640) / 2, 6, 640, 82); // 맨 위: 업적·안내서 창 제목을 가리지 않게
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
        int done = 0; foreach (var a in All) if (Got(gm, a.id)) done++;
        GUI.Label(new Rect(x, y, w, 44), "업적", S(32, true));
        GUI.Label(new Rect(x, y + 8, w, 30), $"업적 {done} / {All.Count}  ·  진화 도감 {gm.evolveSeen.Count} / {WeaponEvolution.All.Count}  ·  J 또는 Esc로 닫기", S(18, false, TextAnchor.UpperRight));
        y += 56;

        string[] tabs = { "업적", "도감 보상 · 칭호" };
        for (int i = 0; i < tabs.Length; i++)
        {
            GUI.color = tab == i ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + i * 230, y, 220, 44), tabs[i], new GUIStyle(GUI.skin.button) { fontSize = 20 })) { tab = i; scroll = Vector2.zero; }
        }
        GUI.color = Color.white;
        y += 56;

        if (tab == 1)
        {
            GUI.Label(new Rect(x, y, w, 28), $"지금 받는 보너스: 진화 확률 +{EvolveBonus}% · 강화 확률 +{StrikeBonus}%   ·   달고 있는 칭호: {(string.IsNullOrEmpty(gm.stats.title) ? "없음" : $"〈{gm.stats.title}〉")}", S(18));
            y += 34;
        }

        var view = new Rect(x, y, w, box.yMax - 84 - y);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 24, contentH));
        float cy = tab == 0 ? DrawAchievements(gm, w - 30) : DrawCodex(gm, w - 30);
        contentH = Mathf.Max(cy + 20, view.height);
        GUI.EndScrollView();

        if (GUI.Button(new Rect(box.center.x - 110, box.yMax - 66, 220, 48), "닫기", new GUIStyle(GUI.skin.button) { fontSize = 22 })) Close();
    }

    float DrawAchievements(GameManager gm, float w)
    {
        float y = 0;
        const int cols = 2;
        float cw = w / cols;
        for (int i = 0; i < All.Count; i++)
        {
            var a = All[i];
            bool got = Got(gm, a.id);
            var r = new Rect((i % cols) * cw, y + (i / cols) * 66, cw - 10, 60);
            GUI.color = got ? new Color(0.2f, 0.3f, 0.15f, 0.9f) : new Color(0.15f, 0.15f, 0.17f, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string head = got ? $"<color=#a6ff99>✓ {a.name}</color>" : $"<color=#bbbbbb>{a.name}</color>";
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 110, 28), head, S(19, true));
            GUI.Label(new Rect(r.xMax - 100, r.y + 4, 92, 28), $"<color=#ffd966>{a.gold} G</color>", S(17, false, TextAnchor.UpperRight));
            GUI.Label(new Rect(r.x + 10, r.y + 32, r.width - 20, 26), $"<color=#999999>{a.desc}</color>", S(15));
        }
        return y + ((All.Count + cols - 1) / cols) * 66;
    }

    float DrawCodex(GameManager gm, float w)
    {
        float y = 0;
        var bs = new GUIStyle(GUI.skin.button) { fontSize = 15 };
        foreach (var c in Codex)
        {
            bool got = Got(gm, c.id);
            string progress;
            if (c.count > 0) progress = $"{Mathf.Min(gm.evolveSeen.Count, c.count)} / {c.count}";
            else { var p = CategoryProgress(gm, c.category); progress = $"{p.found} / {p.total}"; }

            var r = new Rect(0, y, w, 58);
            GUI.color = got ? new Color(0.2f, 0.3f, 0.15f, 0.9f) : new Color(0.15f, 0.15f, 0.17f, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 10, r.y + 4, 360, 28), got ? $"<color=#a6ff99>✓ {c.name}</color>" : $"<color=#bbbbbb>{c.name}</color>", S(19, true));
            GUI.Label(new Rect(r.x + 10, r.y + 30, 360, 26), $"<color=#999999>{progress}</color>", S(15));
            GUI.Label(new Rect(r.x + 380, r.y + 4, w - 380 - 170, 52), RewardText(c), S(16));
            if (c.title != null && got)
            {
                bool wearing = gm.stats.title == c.title;
                GUI.enabled = !wearing;
                if (GUI.Button(new Rect(r.xMax - 160, r.y + 10, 150, 38), wearing ? "달고 있음" : "칭호 달기", bs)) gm.stats.title = c.title;
                GUI.enabled = true;
            }
            y += 64;
        }
        if (!string.IsNullOrEmpty(gm.stats.title) && GUI.Button(new Rect(0, y + 6, 200, 38), "칭호 떼기", bs)) gm.stats.title = "";
        return y + 50;
    }
}
