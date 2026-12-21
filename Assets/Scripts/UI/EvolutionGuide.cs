using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 제작 안내서: G 키(또는 모루 화면의 '제작 안내서' 버튼)로 여는 창
//  - 작업대·연금술 항아리 제작법, 강화 모루 망치질 비용
//  - 예전 합성 안내서(합성 루트·도감·특수 조합)는 합성 계열과 함께 지웠음. 코드 이름은 EvolutionGuide 그대로
public class EvolutionGuide : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static EvolutionGuide instance;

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

    public static void Open(int tabIndex)
    {
        if (instance == null) Boot();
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
    static readonly Color Head = new Color(1f, 0.85f, 0.45f);
    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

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
        GUI.Label(new Rect(x, y, w, 44), "제작 안내서", S(32, true));
        GUI.Label(new Rect(x, y + 8, w, 30), "G 또는 Esc로 닫기", S(18, false, TextAnchor.UpperRight));
        y += 56;

        var view = new Rect(x, y, w, box.yMax - 84 - y);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 24, contentH));
        float cy = 0, cw = w - 30;
        cy = DrawRecipes(0, cy, cw);
        contentH = Mathf.Max(cy + 20, view.height);
        GUI.EndScrollView();

        if (GUI.Button(new Rect(box.center.x - 110, box.yMax - 66, 220, 48), "닫기", new GUIStyle(GUI.skin.button) { fontSize = 22 })) Close();
        UIScale.Reset();
    }

    // ── 제작법 ──
    float DrawRecipes(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        y = Header(x, y, w, $"작업대 — 무기 제작 ({GameManager.CraftMinutes}분)");
        foreach (var r in gm.weapons) y = Line(x + 20, y, w - 20, $"{r.name} ← {r.CostText()}  <size=15>(시세 {r.sellPrice} G)</size>");

        y = Header(x, y, w, $"연금술 항아리 — 마법북 ({GameManager.BookMinutes}분)");
        foreach (var r in gm.books) y = Line(x + 20, y, w - 20, $"{r.name} ← {r.CostText()}");

        y = Header(x, y, w, "강화 모루 — 망치질 1번 비용 (무기 기본 시세 기준, 지금 단계별)");
        for (int lv = 0; lv < EnhanceAnvil.CostRate.Length; lv++)
            y = Line(x + 20, y, w - 20, $"+{lv} → +{lv + 1}:  시세의 {Mathf.RoundToInt(EnhanceAnvil.RateAt(lv) * 100)}%", 17);

        return y;
    }
}
