using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 진화 안내서: G 키(또는 모루 화면의 '진화 안내서' 버튼)로 여는 창
//  - 진화 루트: 무기 종류와 계열을 골라 1차 → 2차 → 3차로 무엇이 되는지, 어떤 촉매가 그 계열인지, 확률 규칙, 특성
//  - 도감: 진화 무기 1,026종을 분류별로. 만들어 본 무기는 밝게(✓), 아직 못 만든 무기는 흐리게
//  - 합성법: 작업대·연금술 항아리 제작, 합성대 합성, 진화 특수 조합 24쌍
public class EvolutionGuide : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static EvolutionGuide instance;

    enum Tab { Route, Codex, Recipes }
    Tab tab;
    int baseIndex;           // 0 검, 1 활, 2 창
    int family;              // 진화 루트에서 고른 계열
    int codexBase = -1;      // 도감 무기 종류 필터 (-1 전체)
    int codexCat;            // 도감 분류
    Vector2 scroll;
    float contentH = 1000;

    const float W = 1180, H = 900;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("EvolutionGuide");
        instance = go.AddComponent<EvolutionGuide>();
        DontDestroyOnLoad(go);
    }

    public static void Open() => Open(-1);

    // tabIndex: 0 진화 루트, 1 도감, 2 합성법 (-1이면 마지막에 본 탭)
    public static void Open(int tabIndex)
    {
        if (instance == null) Boot();
        if (tabIndex >= 0) { instance.tab = (Tab)tabIndex; instance.scroll = Vector2.zero; }
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Close()
    {
        IsOpen = false;
        // 모루·영업 화면 위에서 열었으면 그 화면이 계속 마우스를 씀
        if (!InventoryWindow.Docked && !InventoryWindow.IsOpen && PanelStation.Current == null)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void OnDestroy() { IsOpen = false; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || GameManager.Instance == null) return;
        if (!kb.gKey.wasPressedThisFrame) return;
        if (IsOpen) { Close(); return; }
        // 다른 창이 열려 있을 땐 G로 열지 않음 (모루 화면에서는 열 수 있음)
        if (PauseMenu.IsOpen || Ending.IsOpen || TravelMenu.IsOpen || WeeklyBill.IsOpen || PanelStation.Current != null || TradePanel.IsOpen || Achievements.IsOpen) return;
        Open();
    }

    // ── 그리기 도우미 ──
    static GUIStyle S(int size, bool bold = false, TextAnchor a = TextAnchor.UpperLeft) =>
        new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = a, wordWrap = true, richText = true };
    static readonly Color Found = new Color(0.65f, 1f, 0.65f), Unfound = new Color(0.55f, 0.55f, 0.6f), Head = new Color(1f, 0.85f, 0.45f);

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    static bool Seen(string name) => GameManager.Instance.evolveSeen.Contains(name);
    // 무기 이름: 만들어 봤으면 초록, 아니면 회색
    static string Wpn(string name) => $"<color=#{Hex(Seen(name) ? Found : Unfound)}>{name}{(Seen(name) ? " ✓" : "")}</color>";
    static string Fam(WeaponEvolution.Family f) => $"<color=#{Hex(Color.Lerp(f.color, Color.white, 0.35f))}>{f.name}</color>";

    float Line(float x, float y, float w, string text, int size = 18, bool bold = false)
    {
        var st = S(size, bold);
        float h = st.CalcHeight(new GUIContent(text), w);
        GUI.Label(new Rect(x, y, w, h), text, st);
        return y + h + 4;
    }

    float Header(float x, float y, float w, string text) =>
        Line(x, y + 8, w, $"<color=#{Hex(Head)}>{text}</color>", 22, true);

    void OnGUI()
    {
        if (!IsOpen || PauseMenu.IsOpen || GameManager.Instance == null) return;
        UIScale.Apply();
        GUI.depth = -10;
        var box = new Rect((UIScale.W - W) / 2, (UIScale.H - H) / 2, W, H);
        GUI.color = new Color(0.06f, 0.05f, 0.07f, 0.98f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float x = box.x + 28, w = W - 56, y = box.y + 18;
        GUI.Label(new Rect(x, y, w, 44), "진화 안내서", S(32, true));
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y + 8, w, 30), $"진화 도감 {gm.evolveSeen.Count} / {WeaponEvolution.All.Count}  ·  G 또는 Esc로 닫기", S(18, false, TextAnchor.UpperRight));
        y += 56;

        string[] tabs = { "진화 루트", "도감", "합성법" };
        for (int i = 0; i < tabs.Length; i++)
        {
            GUI.color = (int)tab == i ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + i * 190, y, 180, 44), tabs[i], new GUIStyle(GUI.skin.button) { fontSize = 20 })) { tab = (Tab)i; scroll = Vector2.zero; }
        }
        GUI.color = Color.white;
        y += 56;

        // 탭마다 위쪽 고르기 버튼
        if (tab == Tab.Route) y = RoutePickers(x, y, w);
        else if (tab == Tab.Codex) y = CodexPickers(x, y, w);

        var view = new Rect(x, y, w, box.yMax - 84 - y);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 24, contentH));
        float cy = 0, cw = w - 30;
        switch (tab)
        {
            case Tab.Route: cy = DrawRoute(0, cy, cw); break;
            case Tab.Codex: cy = DrawCodex(0, cy, cw); break;
            default: cy = DrawRecipes(0, cy, cw); break;
        }
        contentH = Mathf.Max(cy + 20, view.height);
        GUI.EndScrollView();

        if (GUI.Button(new Rect(box.center.x - 110, box.yMax - 66, 220, 48), "닫기", new GUIStyle(GUI.skin.button) { fontSize = 22 })) Close();
        UIScale.Reset();
    }

    // ── 진화 루트 ──
    float RoutePickers(float x, float y, float w)
    {
        var bs = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        for (int b = 0; b < 3; b++)
        {
            GUI.color = baseIndex == b ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + b * 100, y, 90, 38), WeaponEvolution.BaseNames[b], bs)) baseIndex = b;
        }
        y += 46;
        var fams = WeaponEvolution.Families;
        float bw = (w - 7 * 6) / 8;
        for (int i = 0; i < fams.Length; i++)
        {
            GUI.color = family == i ? new Color(1f, 0.9f, 0.5f) : Color.Lerp(fams[i].color, Color.white, 0.6f);
            if (GUI.Button(new Rect(x + (i % 8) * (bw + 6), y + (i / 8) * 42, bw, 36), fams[i].name, new GUIStyle(GUI.skin.button) { fontSize = 15 }))
            { family = i; scroll = Vector2.zero; }
        }
        GUI.color = Color.white;
        return y + 92;
    }

    static string CatalystText(WeaponEvolution.Family f)
    {
        var gm = GameManager.Instance;
        switch (f.name)
        {
            case "화염": case "얼음": case "번개": case "치유":
                return $"{f.name} 마법북 (초급 +0% · 중급 +12% · 상급 +24%), {f.name} 스크롤 (-20%)";
            case "장식":
                return "보물: 은 술잔·금 목걸이·보석 반지·석상 등 (등급마다 +10%)";
            case "저주":
                return "유통 금지 물건 (불길한 전리품 22종, +5% + 등급마다 +7%) · 저주 무기는 암시장에서만 팔림";
        }
        // 몬스터 분류: 예시 전리품 3개
        var ex = new List<string>();
        foreach (var tier in MonsterLootData.Tiers)
            foreach (var (loot, _, kind) in tier)
                if (kind == f.name && ex.Count < 3 && !MonsterLoot.Contraband.Contains(loot)) { ex.Add(loot); break; }
        return $"{f.name} 몬스터 전리품 (예: {string.Join(", ", ex)} …) · 일반 +0% ~ 전설 +28%";
    }

    float DrawRoute(float x, float y, float w)
    {
        var f = WeaponEvolution.Families[family];
        int b = baseIndex;
        string baseName = WeaponEvolution.BaseNames[b];
        var n = f.names[b];

        y = Header(x, y, w, $"{baseName} · {f.name} 계열 루트");
        y = Line(x, y, w, $"촉매: {CatalystText(f)}", 17);
        if (f.contraband) y = Line(x, y, w, "<color=#ff8080>저주 계열 무기는 유통 금지예요. 경비병에게 걸리면 압수돼요.</color>", 16);

        y = Header(x, y, w, "+3 · 1차 진화  (기본 60%)");
        y = Line(x + 20, y, w - 20, $"{baseName} + {Fam(f)} 촉매 → {Wpn(n[0])}");

        y = Header(x, y, w, "+6 · 2차 진화  (기본 45%, 실패하면 30% 확률로 단계 하락)");
        y = Line(x + 20, y, w - 20, $"{Wpn(n[0])} + {Fam(f)} → {Wpn(n[1])}  <size=15>(같은 계열: 상위 무기)</size>");
        foreach (var c in WeaponEvolution.ComboList)
        {
            if (c.a != f.name && c.b != f.name) continue;
            var other = System.Array.Find(WeaponEvolution.Families, q => q.name == (c.a == f.name ? c.b : c.a));
            y = Line(x + 20, y, w - 20, $"{Wpn(n[0])} + {Fam(other)} → {Wpn(WeaponEvolution.ComboName(c.root, b))}  <size=15>(특수 조합)</size>");
        }
        y = Line(x + 20, y, w - 20, $"{Wpn(n[0])} + 그 밖의 계열 → '꾸밈말 + {n[0]}'  <size=15>(혼합. 예: {Wpn($"{WeaponEvolution.Families[(family + 3) % 16].adj} {n[0]}")})</size>");
        y = Line(x + 20, y, w - 20, $"<size=15>다른 계열의 1차 무기에 {f.name} 촉매를 넣으면 '{f.adj} ○○' 혼합 무기가 돼요</size>");

        y = Header(x, y, w, "+9 · 3차 진화  (기본 30%, 실패하면 단계 하락·15% 파괴)");
        y = Line(x + 20, y, w - 20, $"아무 2차 무기 + {Fam(f)} → {Wpn(n[2])}");
        y = Line(x + 20, y, w - 20, $"1차부터 {f.name}만 넣어 온 {Wpn(n[1])} + {Fam(f)} → {Wpn("순혈 " + n[2])}  <size=15>(순혈: 더 비쌈)</size>");
        var sigs = new List<string>();
        foreach (var r in WeaponEvolution.All)
        {
            var i = WeaponEvolution.InfoOf(r);
            if (i.signature && i.family == f && i.baseIndex == b) sigs.Add(Wpn(r.name));
        }
        if (sigs.Count > 0)
            y = Line(x + 20, y, w - 20, $"아무 2차 무기 + {f.name} <b>전설</b> 전리품 → 그 몬스터의 고유 무기:\n{string.Join(" · ", sigs)}");

        y = Header(x, y, w, "변이 (진화 성공 중 4%, 완성형)");
        var ms = new List<string>();
        foreach (var m in WeaponEvolution.MutantNames(b)) ms.Add(Wpn(m));
        y = Line(x + 20, y, w - 20, string.Join(" · ", ms));

        y = Header(x, y, w, "확률 규칙");
        y = Line(x + 20, y, w - 20,
            "· 진화 확률 = 단계 기본값 + 촉매 등급 + 무기 특성 + 오늘의 길흉 + 도감 보상(J 업적 창) (최저 5%, 최고 90%)\n" +
            "· 실패하면 촉매는 사라져요. 가짜 촉매는 무조건 실패해요\n" +
            $"· 성공하면 {WeaponEvolution.GreatChance}% 대성공(+1단계 덤), {WeaponEvolution.TraitChance}% 확률로 특성이 붙거나 바뀜\n" +
            $"· 오늘의 길흉 (날마다 바뀜): 길 {Fam(WeaponEvolution.LuckyToday(GameManager.Instance.day))} +{WeaponEvolution.OmenBonus}% · 흉 {Fam(WeaponEvolution.UnluckyToday(GameManager.Instance.day))} -{WeaponEvolution.OmenBonus}%", 17);

        y = Header(x, y, w, "특성 (진화 성공 시 무작위, 이름 앞에 붙음)");
        foreach (var t in WeaponEvolution.Traits)
            y = Line(x + 20, y, w - 20, $"<b>{t.name}</b> — {t.desc}", 16);

        y = Header(x, y, w, "진화 무기 팔기 (진화 무기는 나만 만들 수 있어요)");
        y = Line(x + 20, y, w - 20,
            "· <b>손님</b>: 용사·기사 손님이 시세보다 비싸게 사 가요\n" +
            "· <b>경매장 (마을)</b>: '내 진화 무기 출품' 탭. 하루 1점, 수수료 10%. 1차도 시세의 약 1.5배, 3차·순혈·전설 고유·변이는 최대 2배\n" +
            $"· <b>암시장 (주말 밤)</b>: 시세 그대로, 저주·악마·언데드·변이 무기는 1.6배. 하루 {BlackMarketStall.EvolvedPerDay}개까지\n" +
            "· <color=#ff8080>저주 계열 무기는 유통 금지라 경매장에 못 내요. 암시장에만 팔 수 있어요</color>", 17);
        return y;
    }

    // ── 도감 ──
    float CodexPickers(float x, float y, float w)
    {
        var bs = new GUIStyle(GUI.skin.button) { fontSize = 17 };
        string[] bases = { "전체", "검", "활", "창" };
        for (int i = 0; i < 4; i++)
        {
            GUI.color = codexBase == i - 1 ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + i * 90, y, 82, 36), bases[i], bs)) { codexBase = i - 1; scroll = Vector2.zero; }
        }
        y += 44;
        var cats = WeaponEvolution.Categories;
        float bw = (w - 7 * 6) / 8;
        for (int i = 0; i < cats.Length; i++)
        {
            int found = 0, total = 0;
            foreach (var r in WeaponEvolution.All)
            {
                if (WeaponEvolution.Category(r) != cats[i] || !BaseOk(r)) continue;
                total++;
                if (Seen(r.name)) found++;
            }
            GUI.color = codexCat == i ? new Color(1f, 0.9f, 0.5f) : Color.white;
            if (GUI.Button(new Rect(x + i * (bw + 6), y, bw, 46), $"{cats[i]}\n<size=13>{found}/{total}</size>", new GUIStyle(GUI.skin.button) { fontSize = 15, richText = true }))
            { codexCat = i; scroll = Vector2.zero; }
        }
        GUI.color = Color.white;
        return y + 56;
    }

    bool BaseOk(ItemRecipe r) => codexBase < 0 || WeaponEvolution.InfoOf(r).baseIndex == codexBase;

    float DrawCodex(float x, float y, float w)
    {
        string cat = WeaponEvolution.Categories[codexCat];
        var list = WeaponEvolution.All.FindAll(r => WeaponEvolution.Category(r) == cat && BaseOk(r));
        y = Line(x, y, w, "<size=15>만들어 본 무기는 초록색 ✓. 기본 시세는 강화 +0 기준이에요 (+n이면 × (1 + n + n²÷3), +5면 약 14배)</size>");
        const int cols = 3;
        float cw = w / cols;
        for (int i = 0; i < list.Count; i++)
        {
            var r = list[i];
            var i2 = WeaponEvolution.InfoOf(r);
            string fam = i2.family != null ? i2.family.name : "변이";
            if (i2.combo) fam = $"{i2.first.name}+{i2.family.name}";
            else if (cat == "혼합") fam = $"{i2.first.name}→{i2.family.name}";
            string text = $"{Wpn(r.name)}\n<size=13><color=#999999>{fam} · {r.sellPrice} G{(r.contraband ? " · 유통 금지" : "")}</color></size>";
            GUI.Label(new Rect(x + (i % cols) * cw, y + (i / cols) * 50, cw - 8, 48), text, S(17));
        }
        return y + ((list.Count + cols - 1) / cols) * 50;
    }

    // ── 합성법 ──
    float DrawRecipes(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        y = Header(x, y, w, $"작업대 — 무기 제작 ({GameManager.CraftMinutes}분)");
        foreach (var r in gm.weapons) y = Line(x + 20, y, w - 20, $"{r.name} ← {r.CostText()}  <size=15>(시세 {r.sellPrice} G)</size>");

        y = Header(x, y, w, $"연금술 항아리 — 스크롤·초급 마법북 ({GameManager.BookMinutes}분)");
        foreach (var r in gm.scrolls) y = Line(x + 20, y, w - 20, $"{r.name} ← {r.CostText()}");
        foreach (var r in gm.books.FindAll(b => b.tier == 0)) y = Line(x + 20, y, w - 20, $"{r.name} ← {r.CostText()}");

        y = Header(x, y, w, $"합성대 — 같은 것 2개 → 다음 단계 ({GameManager.SynthMinutes}분, 같은 속성끼리)");
        foreach (var s in gm.scrolls)
        {
            var chain = new List<string> { s.name };
            for (var r = gm.NextBook(s); r != null; r = gm.NextBook(r)) chain.Add(r.name);
            y = Line(x + 20, y, w - 20, string.Join("  ×2 →  ", chain));
        }

        y = Header(x, y, w, "강화 모루 — 망치질 1번 비용 (무기 기본 시세 기준, 지금 단계별)");
        for (int lv = 0; lv < EnhanceAnvil.CostRate.Length; lv++)
            y = Line(x + 20, y, w - 20, $"+{lv} → +{lv + 1}:  시세의 {Mathf.RoundToInt(EnhanceAnvil.RateAt(lv) * 100)}%", 17);

        y = Header(x, y, w, "강화 모루 — 진화 특수 조합 (2차 진화, 두 계열 순서 상관없음)");
        y = Line(x + 20, y, w - 20, "<size=15>한 계열로 1차 진화한 무기에 다른 계열 촉매를 넣으면 조합 무기가 돼요</size>");
        foreach (var c in WeaponEvolution.ComboList)
        {
            var fa = System.Array.Find(WeaponEvolution.Families, q => q.name == c.a);
            var fb = System.Array.Find(WeaponEvolution.Families, q => q.name == c.b);
            y = Line(x + 20, y, w - 20, $"{Fam(fa)} + {Fam(fb)} → {Wpn(WeaponEvolution.ComboName(c.root, 0))} · {Wpn(WeaponEvolution.ComboName(c.root, 1))} · {Wpn(WeaponEvolution.ComboName(c.root, 2))}");
        }

        y = Header(x, y, w, "길드 해체 장인 — 전리품 → 재료 (일반·고급만)");
        y = Line(x + 20, y, w - 20, "야수·하늘·파충류·용·물·바다 → 가죽 / 식물·구조물 → 나무\n인간형·거인·벌레·갑각·언데드 → 철광석 / 요정·정령·악마·요괴 → 마력석");
        return y;
    }
}
