using UnityEngine;

// 튜토리얼 화면 (FirstDaysGuide가 만들어 붙임). 다른 화면보다 위에 그림
// - 조수가 말하는 동안: 화면을 살짝 어둡게, 아래쪽 대화 상자. 클릭하면 다음 말 (다른 버튼은 눌리지 않음)
// - 다 읽은 뒤: 지금 할 일 한 줄 + 눌러야 할 곳을 가리키는 화살표
public class TutorialOverlay : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.85f, 0.45f);

    void OnGUI()
    {
        var gm = GameManager.Instance;
        bool done = gm != null && FirstDaysGuide.Done(gm); // 끝난 뒤에도 조수의 따로 할 말(Say)·한마디(React)는 그림
        if (gm == null || OpeningCutscene.Playing || PauseMenu.IsOpen || WeeklyBill.IsOpen) return;
        bool react = !FirstDaysGuide.Talking && Time.unscaledTime < FirstDaysGuide.ReactUntil && PanelStation.Current == null; // 정산 창·메모장의 버튼을 가리지 않게
        if (done && !FirstDaysGuide.Talking && !react) return;
        GUI.depth = -100; // 맨 위

        UIScale.Apply();
        float sw = UIScale.W, sh = UIScale.H;
        if (react) DrawReaction(sw, sh);
        if (done && !FirstDaysGuide.Talking) { UIScale.Reset(); return; }

        if (FirstDaysGuide.Talking)
        {
            var spot = FirstDaysGuide.LookAt is Bounds b ? ScreenBox(b, sw, sh) : null;
            Dim(spot, sw, sh);
            if (spot != null) DrawSpot(spot.Value);
            if (FirstDaysGuide.ExtraArrow == null && !done && !FirstDaysGuide.ExtraTalk) DrawArrow(gm, sw, sh);
            DrawTalk(gm, sw, sh);
            if (FirstDaysGuide.ExtraArrow != null) DrawUiArrow(FirstDaysGuide.ExtraArrow, sw); // 따로 하는 말이 버튼을 가리킬 때 (대화 상자에 가리지 않게 나중에 그림)
            // 대화 중엔 클릭이 다른 화면으로 가지 않게 여기서 받음
            var e = Event.current;
            if (e.type == EventType.MouseDown) { FirstDaysGuide.NextPage(); e.Use(); }
            else if (e.type == EventType.MouseUp || e.type == EventType.MouseDrag) e.Use();
        }
        else if ((FirstDaysGuide.Introduced(gm) || FirstDaysGuide.WaitingNext(gm) || FirstDaysGuide.FlawOn) &&(!TravelMenu.IsOpen || FirstDaysGuide.CurrentTarget(gm).ui != null))
        {
            if (PanelStation.Current == null && !TravelMenu.IsOpen && FirstDaysGuide.Goal(gm) != "" && (!TradePanel.Inspecting || FirstDaysGuide.Looking)) DrawGoal(gm, sw, sh);
            if (!FirstDaysGuide.ExtraTalk || !FirstDaysGuide.Talking) DrawArrow(gm, sw, sh);
        }
        UIScale.Reset();
    }

    // 어둡게 깔기. spot이 있으면 그 자리만 밝게 남김
    static void Dim(Rect? spot, float sw, float sh)
    {
        GUI.color = new Color(0, 0, 0, spot != null ? 0.55f : 0.35f);
        var r = spot ?? new Rect(0, 0, 0, 0);
        float s = UIScale.S;
        r = Rect.MinMaxRect(Mathf.Round(r.x * s) / s, Mathf.Round(r.y * s) / s, Mathf.Round(r.xMax * s) / s, Mathf.Round(r.yMax * s) / s); // 이음매에 밝은 줄이 안 생기게
        if (spot == null) GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture);
        else
        {
            GUI.DrawTexture(new Rect(0, 0, sw, r.y), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, r.yMax, sw, sh - r.yMax), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, r.y, r.x, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax, r.y, sw - r.xMax, r.height), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
    }

    // 가게 안 물건이 화면에서 차지하는 자리 (화면 뒤쪽이거나 밖이면 null)
    static Rect? ScreenBox(Bounds b, float sw, float sh)
    {
        var cam = Camera.main;
        if (cam == null) return null;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, s = UIScale.S;
        for (int i = 0; i < 8; i++)
        {
            var p = cam.WorldToScreenPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
            if (p.z <= 0) return null;
            x0 = Mathf.Min(x0, p.x / s); x1 = Mathf.Max(x1, p.x / s); y0 = Mathf.Min(y0, (Screen.height - p.y) / s); y1 = Mathf.Max(y1, (Screen.height - p.y) / s);
        }
        var r = Rect.MinMaxRect(Mathf.Max(0, x0 - 10), Mathf.Max(0, y0 - 10), Mathf.Min(sw, x1 + 10), Mathf.Min(sh, y1 + 10));
        return r.width > 0 && r.height > 0 ? r : (Rect?)null;
    }

    // 밝게 남긴 자리의 금색 테두리와 화살표
    static void DrawSpot(Rect r)
    {
        float t = 4;
        GUI.color = new Color(Gold.r, Gold.g, Gold.b, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f));
        GUI.DrawTexture(new Rect(r.x - t, r.y - t, r.width + t * 2, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x - t, r.yMax, r.width + t * 2, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x - t, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        Glyph("▼", new Vector2(r.center.x, r.y - 36 + Mathf.Sin(Time.unscaledTime * 6f) * 8f), 0, new GUIStyle(GUI.skin.label) { fontSize = 52, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
    }

    // 조수의 한마디: 게임을 멈추지 않는 작은 말 (아래 가운데, 할 일 한 줄보다 위)
    void DrawReaction(float sw, float sh)
    {
        var name = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
        var text = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        var (lx, lw) = Lane(sw, 640);
        float w = lw, h = 50;
        var box = new Rect(lx, sh - 210, w, h);
        GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.85f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;
        float nw = name.CalcSize(new GUIContent(FirstDaysGuide.AssistantName)).x;
        GUI.Label(new Rect(box.x + 18, box.y + 12, nw + 4, 28), FirstDaysGuide.AssistantName, name);
        GUI.Label(new Rect(box.x + 30 + nw, box.y + 10, w - nw - 40, 32), FirstDaysGuide.ReactText, text);
    }

    // 손님 대사는 손님 머리 위 말풍선으로 (조수·내레이션만 대화 상자)
    void DrawTalk(GameManager gm, float sw, float sh)
    {
        var guest = FirstDaysGuide.TalkGuest;
        if (guest != null)
        {
            int p = FirstDaysGuide.TalkPage + 1, n = FirstDaysGuide.TalkPages(gm);
            SpeechBubble.Draw(guest.HeadPos, FirstDaysGuide.TalkText(gm), $"{p} / {n} · 클릭 · Space로 {(p < n ? "다음" : "닫기")} ▶");
            return;
        }
        TalkBox(FirstDaysGuide.TalkSpeaker(gm), FirstDaysGuide.TalkText(gm), FirstDaysGuide.TalkPage + 1, FirstDaysGuide.TalkPages(gm), sw, sh);
    }

    // 아래쪽 대화 상자 (오프닝 OpeningCutscene도 같이 씀). name이 비면 이름 없이 (내레이션)
    public static void TalkBox(string speaker, string body, int p, int n, float sw, float sh)
    {
        var name = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Gold } };
        var text = new GUIStyle(GUI.skin.label) { fontSize = 26, wordWrap = true, richText = true };
        var hint = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.LowerRight, normal = { textColor = new Color(1, 1, 1, 0.6f) } };

        var (lx, w) = Lane(sw, Mathf.Min(1200, sw - 80));
        float h = 210;
        var box = new Rect(lx, sh - h - 60, w, h);
        GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.92f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Gold;
        GUI.DrawTexture(new Rect(box.x, box.y, box.width, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (!string.IsNullOrEmpty(speaker)) GUI.Label(new Rect(box.x + 28, box.y + 14, 400, 30), speaker, name);
        GUI.Label(new Rect(box.x + 28, box.y + 52, box.width - 56, box.height - 90), body, text);
        GUI.Label(new Rect(box.x, box.y, box.width - 24, box.height - 12),
            n > 0 ? $"{p} / {n}   ·   클릭 · Space로 {(p < n ? "다음" : "닫기")} ▶" : "클릭 · Space로 다음 ▶", hint);
    }

    // 아래 가운데 상자가 놓일 가로 자리: 영업·모루 화면에서는 왼쪽 패널과 오른쪽 가판대·인벤토리 사이 (창을 가리지 않게)
    static (float x, float w) Lane(float sw, float maxW)
    {
        float left = 40, right = sw - 40;
        bool docked = (TradePanel.IsOpen || AnvilPanel.IsOpen) && !OpeningCutscene.Playing && InventoryWindow.PanelRect.width > 0;
        if (docked)
        {
            left = (TradePanel.IsOpen ? 20 + TradePanel.Width : AnvilPanel.PanelRight) + 20;
            right = InventoryWindow.PanelRect.x - 20;
            if (InventoryWindow.ShelfRect.width > 0) right = Mathf.Min(right, InventoryWindow.ShelfRect.x - 20);
        }
        float w = Mathf.Min(maxW, right - left);
        return (left + (right - left - w) / 2, w);
    }

    // 지금 할 일 한 줄 (어느 화면에서나 위쪽 가운데. 손님 머리 위엔 이름만 떠서 겹치지 않음)
    void DrawGoal(GameManager gm, float sw, float sh)
    {
        var head = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, normal = { textColor = Gold } };
        var line = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperCenter, wordWrap = true };
        // 아래 가운데 (위쪽은 손님 머리 위 이름과 겹쳐서). 조수의 한마디(sh-210)보다 아래
        var (x, w) = Lane(sw, 620);
        const float h = 70;
        float y = sh - 140;
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
        GUI.DrawTexture(new Rect(x, y, w, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y + 6, w, 22), $"{FirstDaysGuide.AssistantName}의 안내" + (FirstDaysGuide.FlawOn ? "" : $" {FirstDaysGuide.ShownNumber(gm)} / {FirstDaysGuide.ShownCount}"), head);
        GUI.Label(new Rect(x + 12, y + 30, w - 24, h - 30), FirstDaysGuide.Goal(gm), line);
    }

    // 화살표: 화면의 버튼·아이템이면 그 옆에, 세상 속 물건이면 그 위에 (화면 밖이면 가장자리에서 그쪽을 가리킴)
    void DrawArrow(GameManager gm, float sw, float sh)
    {
        var t = FirstDaysGuide.CurrentTarget(gm);
        float bob = Mathf.Sin(Time.unscaledTime * 6f) * 8f;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 52, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        if (t.ui != null) { DrawUiArrow(t.ui, sw); return; }
        if (t.world == null || TradePanel.IsOpen || InventoryWindow.IsOpen || PanelStation.Current != null) return;
        var cam = Camera.main;
        if (cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(t.world.Value + Vector3.up * 0.75f); // 더 높으면 카운터 너머 손님의 이름을, 더 낮으면 조준점과 [E] 안내를 가림
        float s = UIScale.S;
        var p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        const float m = 70;
        bool onScreen = sp.z > 0 && p.x > m && p.x < sw - m && p.y > m && p.y < sh - m;
        if (onScreen) { Glyph("▼", new Vector2(p.x, p.y - 30 + bob), 0, style); return; }

        // 화면 밖: 가운데에서 그쪽 방향으로, 가장자리에 화살표
        var c = new Vector2(sw / 2, sh / 2);
        var dir = p - c;
        if (sp.z < 0) dir = -dir; // 뒤쪽
        if (dir.sqrMagnitude < 1) dir = Vector2.down;
        dir.Normalize();
        float k = Mathf.Min((sw / 2 - m) / Mathf.Max(Mathf.Abs(dir.x), 0.001f), (sh / 2 - m) / Mathf.Max(Mathf.Abs(dir.y), 0.001f));
        var at = c + dir * (k + bob * 0.5f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f; // ▲가 dir을 향하게
        Glyph("▲", at, angle, style);
    }

    // 화면의 버튼·아이템 옆 화살표
    static void DrawUiArrow(string id, float sw)
    {
        if (!FirstDaysGuide.TryGetMark(id, out var r)) return;
        float bob = Mathf.Sin(Time.unscaledTime * 6f) * 8f;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 52, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        if (r.center.x < sw / 2 && id != "good" && id != "offer") Glyph("◀", new Vector2(r.xMax + 36 + bob, r.center.y), 0, style); // 왼쪽 패널 버튼: 오른쪽에서 가리킴
        else Glyph("▼", new Vector2(r.center.x, r.y - 34 + bob), 0, style);                        // 그 밖: 위에서 가리킴
    }

    static void Glyph(string g, Vector2 at, float angle, GUIStyle style)
    {
        var keep = GUI.matrix;
        // 크기 맞춤(UIScale) 행렬 안에서 at을 중심으로 돌림 (RotateAroundPivot은 확대된 화면에서 중심이 어긋남)
        if (angle != 0) GUI.matrix = keep * Matrix4x4.TRS(at, Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
        var r = new Rect(at.x - 40, at.y - 40, 80, 80);
        var shadow = new GUIStyle(style) { normal = { textColor = new Color(0, 0, 0, 0.7f) } };
        GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), g, shadow);
        GUI.Label(r, g, new GUIStyle(style) { normal = { textColor = Gold } });
        GUI.matrix = keep;
    }
}
