using UnityEngine;
using UnityEngine.SceneManagement;

// Esc 일시정지 메뉴: 계속하기 / 타이틀로 / 종료
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public string titleScene = "Title";

    void Awake() => SetOpen(false);

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        // 이동 메뉴가 열려 있으면 Esc는 이동 메뉴만 닫음
        if (TravelMenu.IsOpen) { TravelMenu.Instance.Close(); return; }
        // 인벤토리 창도 마찬가지
        if (InventoryWindow.IsOpen) { FindAnyObjectByType<InventoryWindow>().SetOpen(false); return; }
        SetOpen(!IsOpen);
    }
    void OnDestroy() { IsOpen = false; Time.timeScale = 1f; }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        Time.timeScale = open ? 0f : 1f;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    void OnGUI()
    {
        if (!IsOpen) return;
        GUI.depth = -10; // HUD보다 위에 그리기

        // 반투명 배경
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 48, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
        float cx = Screen.width / 2f, y = Screen.height * 0.35f;
        const float w = 260, h = 56, gap = 16;

        GUI.Label(new Rect(0, y - 90, Screen.width, 70), "일시정지", titleStyle);

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "계속하기", button))
            SetOpen(false);

        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap), w, h), "타이틀로", button))
        {
            SetOpen(false);
            SceneManager.LoadScene(titleScene); // GameManager가 사라질 때 자동 저장됨
        }

        if (GUI.Button(new Rect(cx - w / 2, y + (h + gap) * 2, w, h), "종료", button))
        {
            if (GameManager.Instance != null) SaveSystem.Save(GameManager.Instance);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
