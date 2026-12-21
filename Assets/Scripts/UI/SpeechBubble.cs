using UnityEngine;

// 손님 머리 위 말풍선 (IMGUI). UIScale.Apply() 한 뒤에 부름 (1920×1080 기준 좌표)
// Customer.OnGUI(손님의 말)와 TutorialOverlay(튜토리얼 중 손님 대사, 클릭으로 넘김)가 씀
public static class SpeechBubble
{
    const float MaxW = 620, Pad = 14;

    // world: 말풍선 꼬리가 가리킬 곳(손님 머리 위). hint가 있으면 아래에 작게 (예: 클릭으로 다음)
    public static void Draw(Vector3 world, string text, string hint)
    {
        var cam = Camera.main;
        if (cam == null || string.IsNullOrEmpty(text)) return;
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z <= 0) return; // 카메라 뒤
        float s = UIScale.S;
        float px = sp.x / s, py = (Screen.height - sp.y) / s; // 꼬리 끝 (GUI 좌표)

        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = true, normal = { textColor = new Color(0.12f, 0.1f, 0.08f) } };
        var small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.LowerRight, normal = { textColor = new Color(0.35f, 0.3f, 0.25f) } };
        var content = new GUIContent(text);
        float w = Mathf.Min(MaxW, style.CalcSize(content).x + 4);
        float h = style.CalcHeight(content, w);
        float hintH = string.IsNullOrEmpty(hint) ? 0 : 20;
        float bw = w + Pad * 2, bh = h + Pad * 2 + hintH;
        const float tail = 14;

        float bx = Mathf.Clamp(px - bw / 2, 10, UIScale.W - bw - 10);
        float by = Mathf.Clamp(py - bh - tail, 10, UIScale.H - bh - 10);

        var old = GUI.color;
        // 꼬리: 45도 돌린 작은 네모 (말풍선 아래 가운데에서 손님 쪽으로)
        float tx = Mathf.Clamp(px, bx + 20, bx + bw - 20);
        var m = GUI.matrix;
        var pivot = new Vector2(tx, by + bh); // 크기 맞춤 방식과 상관없이 GUI 좌표 기준으로 돌림
        GUI.matrix = m * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
        GUI.color = new Color(0.98f, 0.96f, 0.9f, 0.97f);
        GUI.DrawTexture(new Rect(tx - 10, by + bh - 10, 20, 20), Texture2D.whiteTexture);
        GUI.matrix = m;
        // 몸통
        GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(bx + Pad, by + Pad, w, h + 4), content, style);
        if (hintH > 0) GUI.Label(new Rect(bx, by + bh - hintH - 6, bw - 10, hintH), hint, small);
    }
}
