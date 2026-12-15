using UnityEngine;

// 처음 며칠 안내: 화면 왼쪽에 "처음 할 일" 목록을 보여 줌 (1~3일차, 다 하면 사라짐)
// 한 일은 RunStats와 게임 상태로 판단 (저장됨)
public static class FirstDaysGuide
{
    public const int LastDay = 3;

    static readonly (string text, System.Func<GameManager, bool> done)[] Steps =
    {
        ("Tab으로 가방 열어 가진 물건 보기 (검·활·화염 스크롤)", g => g.stats.openedBag),
        ("작업대에서 무기 만들기 (재료 창고의 재료를 씀)", g => g.stats.crafted > 0),
        ("카운터에서 E로 가게 열기 (아침 9시 ~ 저녁 6시)", g => g.stats.openedShop),
        ("손님과 사고팔기 (첫 손님들은 가진 물건을 찾아와요 · F 흥정)", g => g.stats.trades > 0),
        ("문으로 나가 일반 상점에서 재료 사기", g => g.stats.storeBuys > 0),
        ("모루에서 무기 강화해 보기 (비싸게 팔림 · +1부터 마력석이 듦)", g => g.stats.maxEnhance > 0),
        ("밤에 침대에서 자기 (밤 12시 전에)", g => g.day > 1),
    };

    public static bool Visible(GameManager gm)
    {
        if (gm.day > LastDay) return false;
        foreach (var s in Steps) if (!s.done(gm)) return true;
        return false;
    }

    // 1920×1080 기준 좌표로 그림 (UIScale.Apply 안에서 부름)
    public static void Draw(GameManager gm, float x, float y)
    {
        if (!Visible(gm)) return;
        var head = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.45f) } };
        var line = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        var done = new GUIStyle(line) { normal = { textColor = new Color(0.55f, 0.85f, 0.55f) } };

        float h = 34 + Steps.Length * 26 + 10;
        GUI.color = new Color(0, 0, 0, 0.45f);
        GUI.DrawTexture(new Rect(x - 8, y - 4, 520, h), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(x, y, 500, 30), "처음 할 일", head);
        y += 34;
        foreach (var s in Steps)
        {
            bool ok = s.done(gm);
            GUI.Label(new Rect(x, y, 510, 26), (ok ? "● " : "○ ") + s.text, ok ? done : line);
            y += 26;
        }
    }
}
