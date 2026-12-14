using UnityEngine;
using UnityEngine.SceneManagement;

// 타이틀 화면: 새 게임 / 게임 시작(이어하기) / 종료
public class TitleScreen : MonoBehaviour
{
    public string gameTitle = "전당포";
    public string subtitle = "모험가들의 전리품이 모이는 곳";
    public string gameScene = "SampleScene";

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

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "새 게임", button))
        {
            SaveSystem.Delete();
            SceneManager.LoadScene(gameScene);
        }

        GUI.enabled = SaveSystem.HasSave; // 저장 기록이 없으면 비활성
        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap), w, h), "게임 시작", button))
        {
            SaveSystem.ContinueLatest(); // 가장 최근에 저장된 칸 (자동 저장 또는 직접 저장)
            SceneManager.LoadScene(gameScene);
        }
        GUI.enabled = true;

        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap) * 2, w, h), "종료", button))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        UIScale.Reset();
    }
}
