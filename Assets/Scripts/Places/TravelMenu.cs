using System.Collections.Generic;
using UnityEngine;

// 문을 열면 뜨는 이동 메뉴: 지금 있는 곳을 뺀 장소로 이동. 밤에만 여는 곳은 낮엔 버튼이 꺼짐
// 모든 장소가 같은 씬 안에 있어서 이동해도 인벤토리·손님·전당표가 그대로 유지됨
public class TravelMenu : MonoBehaviour
{
    [System.Serializable]
    public class Destination
    {
        public string name;
        public string description;
        public Transform point; // 도착 위치와 바라보는 방향
        public bool nightOnly;  // 밤에만 갈 수 있음 (도박장·암시장)
        public bool needRumor;  // 소문 손님에게 듣기 전에는 메뉴에 안 나옴 (도박장·경매장)
        public bool weekendOnly; // 토·일에만 갈 수 있음 (암시장)
    }

    // 주말에만 여는 곳(암시장)은 첫 주말(10월 7일 토)부터. 1일이 일요일이라 첫날 밤에 바로 열리지 않게
    public const int WeekendFromDay = 7;

    public static TravelMenu Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    public List<Destination> destinations = new List<Destination>();
    public string current = "가게";

    void Awake()
    {
        Instance = this;
        IsOpen = false;
    }

    void OnDestroy() => IsOpen = false;

    public void Open()
    {
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Go(Destination d)
    {
        // 오가는 데 20분. 밤 12시가 넘었어도 가게로 돌아가는 건 됨
        var gm = GameManager.Instance;
        if (gm != null && !gm.SpendTime(GameManager.TravelMinutes))
        {
            if (d.name != "가게") return;
            gm.clock = GameManager.Midnight;
        }
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && d.point != null) player.Teleport(d.point.position, d.point.rotation);
        current = d.name;
        Close();
        GameManager.Instance.ShowMessage($"{d.name}에 도착했어요");
    }

    // 잠긴 곳 설명: 무엇을 하는 곳인지 + 소문 손님이 오는 날
    static string LockedText(Destination d)
    {
        var cm = CustomerManager.Instance;
        var r = cm != null ? cm.rumors.Find(x => x.place == d.name) : null;
        string when = r != null ? $"{r.fromDay}일차부터 가게에 오는 소문 손님에게 들으면 열려요" : "소문을 들으면 열려요";
        return $"{d.description}\n{when}";
    }

    void OnGUI()
    {
        if (!IsOpen) return;
        GUI.depth = -5;
        UIScale.Apply();

        GUI.color = new Color(0, 0, 0, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, UIScale.W, UIScale.H), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var gm = GameManager.Instance;
        // 소문을 아직 못 들은 곳도 잠긴 채로 보여 줌 (어떤 곳인지, 언제쯤 열리는지)
        var others = destinations.FindAll(d => d.name != current);
        const float w = 560, rowH = 96, pad = 24;
        float h = 90 + others.Count * (rowH + 12) + 70;
        var panel = new Rect((UIScale.W - w) / 2, (UIScale.H - h) / 2, w, h);
        GUI.Box(panel, "");

        var title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(panel.x, panel.y + 18, w, 44), "어디로 갈까요?", title);
        var sub = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(panel.x, panel.y + 58, w, 24), $"현재 위치: {current} · {(GameManager.Instance != null && GameManager.Instance.night ? "밤" : "낮")}", sub);

        var btn = new GUIStyle(GUI.skin.button) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(20, 20, 8, 8), wordWrap = true, richText = true };
        float y = panel.y + 90;
        bool night = GameManager.Instance != null && GameManager.Instance.night;
        foreach (var d in others)
        {
            bool weekend = gm != null && Calendar.IsWeekend(gm.day);
            bool locked = d.needRumor && (gm == null || !gm.Knows(d.name));
            bool early = d.weekendOnly && gm != null && gm.day < WeekendFromDay;
            bool closed = locked || early || (d.nightOnly && !night) || (d.weekendOnly && !weekend);
            GUI.enabled = !closed;
            string desc = locked ? LockedText(d)
                        : early ? $"{d.description}\n첫 주말인 {Calendar.DateString(WeekendFromDay)}부터 주말 밤에 열려요"
                        : !closed ? d.description
                        : d.weekendOnly ? (d.nightOnly ? "주말(토·일) 밤에만 열려요" : "주말(토·일)에만 열려요")
                        : "밤에만 열려요";
            string head = locked || early ? $"{d.name}  <color=#f99><size=16>[잠김]</size></color>" : d.name;
            FirstDaysGuide.Mark("travel:" + d.name, new Rect(panel.x + pad, y, w - pad * 2, rowH)); // 튜토리얼 화살표
            if (GUI.Button(new Rect(panel.x + pad, y, w - pad * 2, rowH), $"{head}\n<size=15>{desc}</size>", btn))
                Go(d);
            GUI.enabled = true;
            y += rowH + 12;
        }

        var cancel = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        if (GUI.Button(new Rect(panel.x + w / 2 - 90, y + 6, 180, 44), "취소 (Esc)", cancel))
            Close();
        UIScale.Reset();
    }
}
