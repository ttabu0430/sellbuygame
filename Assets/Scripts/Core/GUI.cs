using System.Text.RegularExpressions;
using UnityEngine;

// 실행 파일에서만 OnGUI 글자가 어둡고 밑이 잘리고 기본 버튼은 밝게 나와서(유니티 6000.4 + 선형 색 공간) 그리기 직전에 바로잡음. 유니티 안에서는 아무 일도 안 함
// 이름이 GUI라서 게임 코드의 GUI.Label·Button·Toolbar는 모두 여기를 거치고, 나머지는 UnityEngine.GUI 그대로임
// shortcut: 지금 유니티 버전에 맞춘 값. 유니티를 올린 뒤 실행 파일의 글자가 너무 밝으면 이 파일을 지울 것
public class GUI : UnityEngine.GUI
{
#if !UNITY_EDITOR
    public static new void Label(Rect r, string t, GUIStyle s) => UnityEngine.GUI.Label(r, Fix(t), Fix(s, 1));
    public static new void Label(Rect r, GUIContent c, GUIStyle s) => UnityEngine.GUI.Label(r, new GUIContent(c) { text = Fix(c.text) }, Fix(s, 1));
    public static new bool Button(Rect r, string t, GUIStyle s) => UnityEngine.GUI.Button(r, Fix(t), Fix(s, 4));
    public static new int Toolbar(Rect r, int on, string[] t, GUIStyle s) => UnityEngine.GUI.Toolbar(r, on, t, Fix(s, 8));

    static GUIStyleState State(GUIStyle s, int i) => i switch { 0 => s.normal, 1 => s.hover, 2 => s.active, 3 => s.focused, 4 => s.onNormal, 5 => s.onHover, 6 => s.onActive, _ => s.onFocused };

    // 글자색이 선형으로 한 번 더 바뀌므로 미리 반대로 바꿔 두고, 글자가 위아래 여백에서 잘리므로 자리와 상관없는 쪽 여백은 뺌
    static GUIStyle Fix(GUIStyle s, int states)
    {
        if (Event.current.type != EventType.Repaint) return s;
        s = new GUIStyle(s);
        Color tint = color * contentColor;
        for (int i = 0; i < states; i++)
        {
            var st = State(s, i); Color c = st.textColor, t = (c * tint).gamma;
            st.textColor = new Color(t.r / Mathf.Max(tint.r, 0.01f), t.g / Mathf.Max(tint.g, 0.01f), t.b / Mathf.Max(tint.b, 0.01f), c.a);
        }
        int row = (int)s.alignment / 3; // 0 위, 1 가운데, 2 아래
        s.padding = new RectOffset(s.padding.left, s.padding.right, row == 0 ? s.padding.top : 0, row == 2 ? s.padding.bottom : 0);
        return s;
    }

    static string Fix(string t) => t == null || !t.Contains("<color=#") ? t
        : Regex.Replace(t, "(?<=<color=)#\\w+", m => ColorUtility.TryParseHtmlString(m.Value, out var c) ? "#" + ColorUtility.ToHtmlStringRGBA(c.gamma) : m.Value);

    // 기본 스킨 그림은 실행 파일에서 16비트로 줄어 sRGB로 읽히지 않아 밝게 나옴 → 32비트 복사본으로 바꿈
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void FixSkin()
    {
        foreach (GUIStyle s in Resources.GetBuiltinResource<GUISkin>("GameSkin/GameSkin.guiskin"))
            for (int i = 0; i < 8; i++)
            {
                var st = State(s, i); var from = st.background;
                if (from == null) continue;
                var rt = RenderTexture.GetTemporary(from.width, from.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(from, rt);
                RenderTexture.active = rt;
                var to = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = from.filterMode, wrapMode = from.wrapMode };
                to.ReadPixels(new Rect(0, 0, to.width, to.height), 0, 0);
                to.Apply();
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                st.background = to;
            }
    }
#endif
}
