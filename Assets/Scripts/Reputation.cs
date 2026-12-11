using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 가게 평판 3가지 (0~100). C 키로 평판 창을 열고 닫음
// - 신뢰: 마을 사람들이 이 가게를 믿는 정도. 정직한 값, 전당 약속, 이웃 돕기로 오르고 바가지·가짜·범죄로 떨어짐
//         아버지가 쌓아 둔 신뢰가 조금 남아 있어서 30에서 시작
// - 명성: 모험가·귀족 사이에서 이름이 알려진 정도. 좋은 손님에게 좋은 물건을 팔수록 오름
// - 뒷골목: 암흑가에서의 평판. 장물·뇌물 같은 뒷거래로 오름 (높을수록 떳떳하지 못한 가게)
// 평판이 게임에 주는 효과(손님, 엔딩)는 아직 없음. 지금은 기록하고 보여 주기만 함
public class Reputation : MonoBehaviour
{
    public static Reputation Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    public enum Kind { Trust, Fame, Shady }
    public static readonly string[] KindNames = { "신뢰", "명성", "뒷골목" };
    static readonly string[] KindDesc =
    {
        "마을 사람들이 이 가게를 믿는 정도",
        "모험가와 귀족 사이에 알려진 정도",
        "암흑가에서의 평판 (높을수록 떳떳하지 못함)",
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

    // 평판 바꾸기. reason은 평판 창의 최근 기록에 남음
    public static void Add(Kind k, int amount, string reason)
    {
        var gm = GameManager.Instance;
        if (gm == null || amount == 0) return;
        int before = gm.GetRep(k);
        int after = Mathf.Clamp(before + amount, 0, 100);
        gm.SetRep(k, after);
        if (Instance == null) return;

        string text = $"{KindNames[(int)k]} {(amount > 0 ? "+" : "")}{amount}  ({reason})";
        Instance.log.Insert(0, (text, amount > 0));
        Instance.flashUp = amount > 0;
        if (Instance.log.Count > 8) Instance.log.RemoveAt(Instance.log.Count - 1);
        Instance.flash = Rank(k, before) != Rank(k, after) ? $"{text} → {Rank(k, after)}" : text;
        Instance.flashTime = Time.time + 3f;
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
        var kb = Keyboard.current;
        if (kb == null || PauseMenu.IsOpen) return;
        if (kb.cKey.wasPressedThisFrame) open = !open;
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

        var title = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        var name = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
        var small = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(0.8f, 0.8f, 0.8f) } };
        var logStyle = new GUIStyle(GUI.skin.label) { fontSize = 16 };

        float x = box.x + 24, y = box.y + 16, bw = w - 48;
        GUI.Label(new Rect(x, y, bw, 40), "가게 평판", title);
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
                GUI.Label(new Rect(x + 16, y, bw - 16, 20), "효과: " + string.Join(" · ", d.perks, 0, s.stage), new GUIStyle(small) { normal = { textColor = new Color(1f, 0.75f, 0.85f) } });
                y += 22;
            }
        }
        if (!anyone) { GUI.Label(new Rect(x, y, bw, 24), "아직 다시 찾아온 사람이 없어요", small); y += 26; }
        y += 14;

        GUI.Label(new Rect(x, y, bw, 28), "최근 변화", new GUIStyle(name) { fontSize = 18 });
        y += 30;
        if (log.Count == 0) GUI.Label(new Rect(x, y, bw, 24), "아직 없어요", small);
        foreach (var line in log)
        {
            logStyle.normal.textColor = line.up ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.6f, 0.6f);
            GUI.Label(new Rect(x, y, bw, 24), line.text, logStyle);
            y += 24;
        }
    }
}
