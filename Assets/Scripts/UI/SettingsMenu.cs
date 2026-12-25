using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

// 환경설정: 그래픽 / 음량 / 키 설정. 일시정지 메뉴와 타이틀이 같이 씀 (UIScale을 켠 뒤에 부름)
// 그래픽과 음량은 아직 빈 화면 (항목을 정하면 여기에 넣음)
public static class SettingsMenu
{
    static readonly string[] Tabs = { "그래픽", "음량", "키 설정" };
    static int tab = 2;      // 처음에는 내용이 있는 키 설정
    static Keys.Act waiting; // 빈칸을 클릭해서 넣을 키를 기다리는 동작
    static int caught = -9;  // 키를 받은 프레임
    static int drawn = -9;   // 마지막으로 그린 프레임
    static string notice = "";

    // 키를 기다리거나 막 받은 참 (취소하려고 누른 Esc로 메뉴까지 닫히지 않게)
    public static bool Busy => waiting != null || caught == Time.frameCount;

    // '뒤로'를 누르면 true
    public static bool Draw()
    {
        if (Time.frameCount > drawn + 1) notice = ""; // 새로 열었으면 지난번 알림은 지움
        drawn = Time.frameCount;
        var e = Event.current;
        if (e.type == EventType.MouseDown && (waiting != null || Time.frameCount <= caught + 2)) e.Use(); // 키로 넣으려고 누른 마우스 버튼이 화면의 버튼까지 누르지 않게

        const float w = 940, rowH = 36;
        float panelH = rowH * (Keys.All.Length + 1) + 24, x = (UIScale.W - w) / 2, y = (UIScale.H - panelH - 236) / 2;
        var gold = new Color(1f, 0.85f, 0.45f);
        var title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var note = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        var tabStyle = new GUIStyle(GUI.skin.button) { fontSize = 24 };
        tabStyle.onNormal.textColor = tabStyle.onHover.textColor = tabStyle.onActive.textColor = gold;

        GUI.Label(new Rect(x, y, w, 60), "환경설정", title);
        int was = tab;
        tab = GUI.Toolbar(new Rect(x, y + 72, w, 50), tab, Tabs, tabStyle);
        if (tab != was) notice = "";

        var panel = new Rect(x, y + 130, w, panelH);
        GUI.color = new Color(0.06f, 0.05f, 0.07f, 0.98f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (tab == 2) DrawKeys(panel, rowH, gold);
        else GUI.Label(panel, "아직 설정할 항목이 없어요", note);

        if (tab == 2)
            GUI.Label(new Rect(x, panel.yMax + 8, w, 34), waiting != null ? $"'{waiting.name}'에 넣을 키나 마우스 버튼을 누르세요 (Esc 취소)"
                : notice != "" ? notice : "빈칸을 클릭하고 키나 마우스 버튼을 누르면, 그 키로도 같은 동작을 해요", note);
        return GUI.Button(new Rect(x + w / 2 - 100, panel.yMax + 52, 200, 50), "뒤로 (Esc)", new GUIStyle(GUI.skin.button) { fontSize = 22 });
    }

    // 키 효과 / 설정된 키 / 빈칸 (더 넣은 키). 채운 칸은 다시 클릭해서 바꾸거나 '지우기'로 비움
    static void DrawKeys(Rect panel, float rowH, Color gold)
    {
        var name = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleLeft };
        var set = new GUIStyle(name) { alignment = TextAnchor.MiddleCenter };
        var head = new GUIStyle(set) { fontStyle = FontStyle.Bold, normal = { textColor = gold } };
        var dim = new GUIStyle(set) { fontSize = 16, normal = { textColor = new Color(0.6f, 0.6f, 0.6f) } };
        var slot = new GUIStyle(GUI.skin.button) { fontSize = 17 };
        var clear = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        float x = panel.x + 28, y = panel.y + 12;

        GUI.Label(new Rect(x, y, 430, rowH), "키 효과", new GUIStyle(head) { alignment = TextAnchor.MiddleLeft });
        GUI.Label(new Rect(x + 430, y, 200, rowH), "설정된 키", head);
        GUI.Label(new Rect(x + 640, y, 180, rowH), "추가 키", head);
        foreach (var a in Keys.All)
        {
            y += rowH;
            GUI.color = new Color(1, 1, 1, 0.12f);
            GUI.DrawTexture(new Rect(x, y, panel.width - 56, 1), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, 430, rowH), a.name, name);
            GUI.Label(new Rect(x + 430, y, 200, rowH), a.set, set);
            var box = new Rect(x + 640, y + 3, 180, rowH - 5);
            if (!a.CanAdd) { GUI.Label(box, "바꿀 수 없음", dim); continue; }

            string added = Keys.Label(a.Added);
            if (GUI.Button(box, waiting == a ? "키를 누르세요" : added, slot))
            {
                waiting = a; notice = "";
                InputSystem.onAnyButtonPress.Where(c => c.device is Keyboard || c.device is Mouse).CallOnce(Catch);
            }
            if (added != "" && waiting != a && GUI.Button(new Rect(box.xMax + 6, box.y, 58, box.height), "지우기", clear))
            {
                a.Added = "";
                notice = $"{added}: '{a.name}'에서 뺐어요";
            }
        }
    }

    static void Catch(InputControl c)
    {
        var a = waiting;
        waiting = null; caught = Time.frameCount;
        string key = (c.device is Mouse ? "<Mouse>/" : "<Keyboard>/") + c.name;
        if (key == "<Keyboard>/escape") return;
        var clash = a.Clash(key);
        if (clash == null) a.Added = key;
        notice = clash == null ? $"{Keys.Label(key)}: '{a.name}'에 넣었어요" : $"{Keys.Label(key)}: 이미 '{clash.name}'에 쓰는 키예요";
    }
}
