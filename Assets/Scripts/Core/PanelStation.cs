using UnityEngine;

// E로 열어 화면 가운데 창에서 하는 시설 (도박장 주사위, 경매대, 격투장 내기 창구)의 공통 부분
// 창이 열려 있으면 플레이어 조작이 멈추고, Esc나 '닫기'로 닫음
public abstract class PanelStation : Interactable
{
    public static PanelStation Current { get; private set; }

    public abstract string Title { get; }
    protected string note = "";        // 창 아래쪽 결과 메시지
    public string NoteText => note;
    protected Color noteColor = Color.white;

    public override void Interact()
    {
        if (!CanOpen(out string why)) { GameManager.Instance.ShowMessage(why); return; }
        Current = this;
        note = "";
        OnOpen();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (Current != this) return;
        Current = null;
        if (TradePanel.IsOpen) return; // 영업 중에는 마우스를 계속 씀
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    protected virtual bool CanOpen(out string why) { why = null; return true; }
    protected virtual void OnOpen() { }
    protected abstract void DrawBody(float x, float y, float w);

    protected void Note(string text, bool good) { note = text; noteColor = good ? new Color(0.6f, 1f, 0.6f) : new Color(1f, 0.6f, 0.6f); }

    void OnDisable() { if (Current == this) Current = null; }

    // 공통 글꼴
    protected GUIStyle Label(int size, bool bold = false, TextAnchor a = TextAnchor.UpperLeft) =>
        new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = a, wordWrap = true, richText = true };
    protected GUIStyle Button(int size = 20) => new GUIStyle(GUI.skin.button) { fontSize = size, wordWrap = true, richText = true };

    public const float PanelW = 820, PanelH = 720;

    void OnGUI()
    {
        if (Current != this || PauseMenu.IsOpen) return;
        GUI.depth = -1; // 손님 말풍선·HUD보다 위
        var gm = GameManager.Instance;
        UIScale.Apply();
        var box = new Rect((UIScale.W - PanelW) / 2, (UIScale.H - PanelH) / 2, PanelW, PanelH);
        GUI.color = new Color(0.06f, 0.05f, 0.05f, 1f); // 불투명: 뒤쪽 벽 글씨가 비치지 않게
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        float x = box.x + 28, w = PanelW - 56, y = box.y + 20;
        GUI.Label(new Rect(x, y, w, 44), Title, Label(32, true));
        GUI.Label(new Rect(x, y + 6, w, 30), $"가진 돈 {Money.T(gm.gold)}", Label(22, false, TextAnchor.UpperRight));
        y += 60;

        DrawBody(x, y, w);

        if (!string.IsNullOrEmpty(note))
        {
            var ns = Label(22, false, TextAnchor.MiddleCenter);
            ns.normal.textColor = noteColor;
            GUI.Label(new Rect(x, box.yMax - 150, w, 70), note, ns);
        }
        if (GUI.Button(new Rect(box.center.x - 110, box.yMax - 70, 220, 50), "닫기 (Esc)", Button(22))) Close();
        UIScale.Reset();
    }
}
