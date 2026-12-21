using UnityEngine;
using UnityEngine.SceneManagement;

// 타이틀 화면: 새 게임 / 이어하기 / 환경설정 / 종료
// 환경설정은 아직 빈 화면 (항목을 정하면 여기에 넣음)
public class TitleScreen : MonoBehaviour
{
    public string gameTitle = "제목 미정";
    public string subtitle = "모험가들의 전리품이 모이는 곳";
    public string gameScene = "Game";

    public static bool SkipTutorial; // 새 게임을 튜토리얼 없이 시작 (SaveSystem이 새 게임을 만들 때 읽고 끔)
    bool choosingNew;                // 새 게임: 튜토리얼을 할지 고르는 중
    bool settings;                   // 환경설정 화면

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        UIScale.Apply(); // 1920×1080 기준으로 그리고 화면 크기에 맞춤
        float cx = UIScale.W / 2f;

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.45f);
        var subStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
        subStyle.normal.textColor = new Color(0.85f, 0.8f, 0.7f);
        var button = new GUIStyle(GUI.skin.button) { fontSize = 28 };

        float top = UIScale.H * 0.22f;
        GUI.Label(new Rect(0, top, UIScale.W, 90), gameTitle, titleStyle);
        GUI.Label(new Rect(0, top + 90, UIScale.W, 40), subtitle, subStyle);

        const float w = 280, h = 60, gap = 18;
        float y = UIScale.H * 0.5f;

        if (choosingNew)
        {
            // 새 게임: 튜토리얼과 함께 / 없이 / 뒤로
            const float cw = 360;
            if (GUI.Button(new Rect(cx - cw / 2, y, cw, h), "튜토리얼과 함께 시작", button)) StartNew(false);
            if (GUI.Button(new Rect(cx - cw / 2, y + (h + gap), cw, h), "튜토리얼 없이 시작", button)) StartNew(true);
            if (GUI.Button(new Rect(cx - cw / 2, y + (h + gap) * 2, cw, h), "뒤로", button)) choosingNew = false;
            UIScale.Reset();
            return;
        }

        if (settings)
        {
            // 환경설정 (빈 틀)
            var head = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            head.normal.textColor = new Color(1f, 0.85f, 0.45f);
            GUI.Box(new Rect(cx - 300, y - 40, 600, 330), "");
            GUI.Label(new Rect(cx - 300, y - 20, 600, 50), "환경설정", head);
            GUI.Label(new Rect(cx - 300, y + 60, 600, 40), "아직 설정할 항목이 없어요", subStyle);
            if (GUI.Button(new Rect(cx - w / 2, y + 200, w, h), "뒤로", button)) settings = false;
            UIScale.Reset();
            return;
        }

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "새 게임", button)) choosingNew = true;

        GUI.enabled = SaveSystem.HasSave; // 저장 기록이 없으면 비활성
        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap), w, h), "이어하기", button))
        {
            SaveSystem.ContinueLatest(); // 가장 최근에 저장된 칸 (자동 저장 또는 직접 저장)
            SceneManager.LoadScene(gameScene);
        }
        GUI.enabled = true;

        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap) * 2, w, h), "환경설정", button)) settings = true;

        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap) * 3, w, h), "종료", button))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        UIScale.Reset();
    }

    void StartNew(bool skipTutorial)
    {
        SkipTutorial = skipTutorial;
        SaveSystem.Delete();
        SceneManager.LoadScene(gameScene);
    }
}
