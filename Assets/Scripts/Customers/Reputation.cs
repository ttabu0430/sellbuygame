using System.Collections.Generic;
using UnityEngine;

// 가게 평판 3가지 (0~100). C 키로 평판 창을 열고 닫음
// - 신뢰: 마을 사람들이 이 가게를 믿는 정도. 정직한 값, 전당 약속, 이웃 돕기로 오르고 바가지·가짜·범죄로 떨어짐
//         30에서 시작
// - 명성: 모험가·귀족 사이에서 이름이 알려진 정도. 좋은 손님에게 좋은 물건을 팔수록 오름
// - 뒷골목: 암흑가에서의 평판. 장물·뇌물 같은 뒷거래로 오름 (높을수록 떳떳하지 못한 가게)
// 평판이 손님에 주는 효과: 신뢰 → 모험가·농부, 명성 → 귀족, 뒷골목 → 도적이 자주 옴 (CustomerMul)
public class Reputation : MonoBehaviour
{
    public static Reputation Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    public enum Kind { Trust, Fame, Shady }
    // 높아질수록 천천히 오름: 1점마다 이 확률로만 오름 (35~40일이면 끝까지 차서 남은 날에 오를 것이 없었음)
    static float GainChance(Kind k, int now)
    {
        if (k == Kind.Shady) return 1f;
        int slow = k == Kind.Trust ? 50 : 40; // 여기부터 절반, 20 위로는 4분의 1, 그 위(신뢰 85·명성 80)는 8분의 1
        return now < slow ? 1f : now < slow + 20 ? 0.5f : now < (k == Kind.Trust ? 85 : 80) ? 0.25f : 0.125f;
    }
    public static readonly string[] KindNames = { "신뢰", "명성", "뒷골목" };
    static readonly string[] KindDesc =
    {
        "마을 사람들이 믿는 정도 · 높을수록 모험가·농부가 자주 와요",
        "모험가·귀족 사이에 알려진 정도 · 높을수록 귀족이 자주 와요",
        "암흑가의 평판 · 높을수록 도적이 자주 와요 · 한 주 손 씻으면 내려가요",
    };
    static readonly string[][] Ranks =
    {
        new[] { "의심받는 가게", "낯선 가게", "괜찮은 가게", "믿을 만한 가게", "마을의 자랑" },
        new[] { "무명", "동네 가게", "알려진 상점", "이름난 상점", "왕국의 명점" },
        new[] { "깨끗함", "소문이 도는 가게", "뒷거래 상점", "장물아비", "암흑가의 손" },
    };
    static readonly Color[] KindColors = { new Color(0.45f, 0.8f, 0.45f), new Color(0.95f, 0.8f, 0.3f), new Color(0.7f, 0.45f, 0.85f) };

    bool open;
    readonly List<(string text, bool up)> log = new List<(string, bool)>(); // 최근 변화 (위가 최신)
    string flash; bool flashUp; float flashTime;                  // 화면 왼쪽 위에 잠깐 보이는 변화

    void Awake() => Instance = this;

    public static string Rank(Kind k, int value) => Ranks[(int)k][Mathf.Clamp(value / 20, 0, 4)];

    // 평판에 따른 손님 등장 배수 (평판 0 → 0.5배)
    // 신뢰 30(시작) → 1.1배, 100 → 2.5배 / 명성·뒷골목 20 → 1배, 100 → 3배 / 경비병은 뒷골목 100에서 2배
    public static float CustomerMul(GameManager gm, string type)
    {
        if (gm == null) return 1f;
        switch (type)
        {
            case "모험가": case "농부": return 0.5f + gm.trust / 50f;
            case "귀족": return 0.5f + gm.fame / 40f;
            case "도적": return (0.5f + gm.shady / 40f) * (Traits.Has(Trait.Forger) ? 2f : 1f);
            case "경비병": return (1f + gm.shady / 100f) * (Traits.Has(Trait.Forger) ? 1.5f : 1f);
        }
        return 1f;
    }

    // 평판 바꾸기. reason은 평판 창의 최근 기록에 남음
    public static void Add(Kind k, int amount, string reason)
    {
        var gm = GameManager.Instance;
        if (gm == null || amount == 0) return;
        if (amount < 0 && k == Kind.Trust && Traits.Has(Trait.Eye)) amount *= 2; // 정직한 감정사는 믿음을 잃을 때 두 배
        int before = gm.GetRep(k);
        if (amount > 0)
        {
            int up = 0;
            for (int i = 0; i < amount; i++) if (Random.value < GainChance(k, before + up)) up++;
            if ((amount = up) == 0) return;
        }
        int after = Mathf.Clamp(before + amount, 0, 100);
        gm.SetRep(k, after);
        if (k == Kind.Shady && amount > 0) gm.lastShadyDay = gm.day; // 뒷골목 일을 한 날 (한 주 조용하면 내려감)
        if (Instance == null) return;

        string text = $"{KindNames[(int)k]} {(amount > 0 ? "+" : "")}{amount}  ({reason})";
        Instance.log.Insert(0, (text, amount > 0));
        Instance.flashUp = amount > 0;
        if (Instance.log.Count > 8) Instance.log.RemoveAt(Instance.log.Count - 1);
        Instance.flash = Rank(k, before) != Rank(k, after) ? $"{text} → {Rank(k, after)}" : text;
        Instance.flashTime = Time.time + 3f;
    }

    // 매주 월요일 아침: 지난 7일 동안 뒷골목 일을 안 했으면 뒷골목 -5
    public static void WeeklyCalm(GameManager gm)
    {
        if (gm.shady > 0 && gm.day - gm.lastShadyDay >= 7)
            Add(Kind.Shady, -5, "한 주 동안 깨끗하게 장사했어요");
    }

    // 평판은 그대로 두고 최근 변화·알림에만 남김 (인물 호감도 등)
    public static void Note(string text, bool up)
    {
        if (Instance == null) return;
        Instance.log.Insert(0, (text, up));
        if (Instance.log.Count > 8) Instance.log.RemoveAt(Instance.log.Count - 1);
        Instance.flash = text; Instance.flashUp = up; Instance.flashTime = Time.time + 3f;
    }

    void Update()
    {
        if (PauseMenu.IsOpen) return;
        if (OpeningCutscene.Playing || WeeklyBill.IsOpen) return; // 오프닝·정산 위에는 안 열림
        if (Keys.Fame.Down && !InventoryWindow.Dragging) open = !open; // 끌던 물건이 손에 붙은 채 숨지 않게
    }

    void OnGUI()
    {
        if (PauseMenu.IsOpen) return;
        var gm = GameManager.Instance;
        if (gm == null) return;
        UIScale.Apply();

        // 잠깐 보이는 변화 알림 (골드·재료 줄 아래)
        if (!open && Time.time < flashTime && flash != null)
        {
            GUI.Label(new Rect(20, 112, 900, 30), flash,
                new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = flashUp ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.6f, 0.6f) } });
        }

        if (open) DrawPanel(gm);
        UIScale.Reset();
    }

    void DrawPanel(GameManager gm)
    {
        const float w = 560, h = 880;
        var box = new Rect(UIScale.W - w - 30, 120, w, h);
        GUI.color = new Color(0, 0, 0, 0.82f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, richText = true };
        var name = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
        var small = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.8f, 0.8f, 0.8f) } };
        var logStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };

        float x = box.x + 24, y = box.y + 16, bw = w - 48;
        GUI.Label(new Rect(x, y, bw, 40), "가게 평판" + (gm.trait == Trait.None ? "" : $"   <size=18>특성: {Traits.Name(gm.trait)}</size>"), title);
        GUI.Label(new Rect(x, y + 6, bw, 30), "C 닫기", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
        y += 50;

        for (int i = 0; i < 3; i++)
        {
            var k = (Kind)i;
            int v = gm.GetRep(k);
            GUI.Label(new Rect(x, y, bw, 30), $"{KindNames[i]}  <size=18>{Rank(k, v)}</size>", name);
            GUI.Label(new Rect(x, y, bw, 30), $"{v} / 100", new GUIStyle(name) { alignment = TextAnchor.UpperRight });
            y += 32;
            // 막대
            GUI.color = new Color(1, 1, 1, 0.15f);
            GUI.DrawTexture(new Rect(x, y, bw, 14), Texture2D.whiteTexture);
            GUI.color = KindColors[i];
            GUI.DrawTexture(new Rect(x, y, bw * v / 100f, 14), Texture2D.whiteTexture);
            GUI.color = Color.white;
            y += 18;
            GUI.Label(new Rect(x, y, bw, 24), KindDesc[i], small);
            y += 36;
        }

        // 다시 찾아오는 인물 (만난 사람만)
        GUI.Label(new Rect(x, y, bw, 28), "사람들", new GUIStyle(name) { fontSize = 18 });
        y += 30;
        bool anyone = false;
        foreach (var d in Characters.All)
        {
            var s = gm.people.Find(p => p.id == d.id);
            if (s == null || !s.met) continue;
            anyone = true;
            string state = s.gone ? "<color=#f99>다시 오지 않아요</color>" : $"{Characters.StageNames[s.stage]} · 호감 {s.affinity}";
            GUI.Label(new Rect(x, y, bw, 24), $"{d.displayName}   <size=15>{state}</size>", new GUIStyle(logStyle) { richText = true, normal = { textColor = Color.white } });
            GUI.color = new Color(1, 1, 1, 0.15f);
            GUI.DrawTexture(new Rect(x + bw - 160, y + 8, 160, 8), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.55f, 0.7f);
            GUI.DrawTexture(new Rect(x + bw - 160, y + 8, 160 * s.affinity / 100f, 8), Texture2D.whiteTexture);
            GUI.color = Color.white;
            y += 26;
            if (!s.gone && s.stage > 0)
            {
                // 열린 효과
                var perkStyle = new GUIStyle(small) { wordWrap = true, normal = { textColor = new Color(1f, 0.75f, 0.85f) } };
                string perkText = Characters.PerkText(d, s.stage);
                float ph = perkStyle.CalcHeight(new GUIContent(perkText), bw - 16);
                GUI.Label(new Rect(x + 16, y, bw - 16, ph), perkText, perkStyle);
                y += ph + 2;
            }
        }
        if (!anyone) { GUI.Label(new Rect(x, y, bw, 24), "아직 다시 찾아온 사람이 없어요", small); y += 26; }
        y += 14;

        GUI.Label(new Rect(x, y, bw, 28), "최근 변화", new GUIStyle(name) { fontSize = 18 });
        y += 30;
        if (log.Count == 0) GUI.Label(new Rect(x, y, bw, 24), "아직 없어요", small);
        foreach (var line in log)
        {
            if (y + 24 > box.yMax - 8) break; // 인물 효과 글이 길면 오래된 변화는 생략 (창 밖으로 안 넘치게)
            logStyle.normal.textColor = line.up ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.6f, 0.6f);
            GUI.Label(new Rect(x, y, bw, 24), line.text, logStyle);
            y += 24;
        }
    }
}
