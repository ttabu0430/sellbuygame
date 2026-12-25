using UnityEngine;
using UnityEngine.SceneManagement;

// Esc 일시정지 메뉴: 계속하기 / 저장 / 불러오기 / 환경설정 / 타이틀로 / 종료
// 저장·불러오기 화면 맨 위 칸은 자동 저장 칸: 불러오기만 되고 직접 덮어쓸 수 없음
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public string titleScene = "Title";

    enum Page { Main, Save, Load, Settings }
    Page page;
    int confirmSlot = -1; // 확인 창을 띄운 칸 (-1이면 없음)
    string notice = "";
    SaveSystem.Data[] slots = new SaveSystem.Data[SaveSystem.ManualSlots + 1]; // 칸 내용 (화면을 열 때·저장할 때 읽음)

    void ReadSlots() { for (int i = 0; i < slots.Length; i++) slots[i] = SaveSystem.Peek(i); }

    void Awake() => SetOpen(false);

    void Update()
    {
        if (!Keys.Menu.Down || SettingsMenu.Busy) return;
        if (OpeningCutscene.Playing || OpeningCutscene.EndedFrame == Time.frameCount) return; // 오프닝 중 Esc는 건너뛰기 (OpeningCutscene)
        // 제작 안내서가 열려 있으면 Esc는 안내서만 닫음
        if (EvolutionGuide.IsOpen) { EvolutionGuide.Close(); return; }
        if (Achievements.IsOpen) { Achievements.Close(); return; }
        // 이동 메뉴가 열려 있으면 Esc는 이동 메뉴만 닫음
        if (TravelMenu.IsOpen) { TravelMenu.Instance.Close(); return; }
        // 인벤토리 오른쪽 클릭 메뉴가 떠 있으면 메뉴만 닫음
        if (InventoryWindow.MenuOpen) { InventoryWindow.CloseMenu(); return; }
        // 물건을 고르는 중이면 고르기만 취소 (영업 화면의 도매 처분 등)
        if (InventoryWindow.Picking) { InventoryWindow.CancelPick(); return; }
        // 인벤토리 창도 마찬가지
        if (InventoryWindow.IsOpen) { FindAnyObjectByType<InventoryWindow>().SetOpen(false); return; }
        // 모루 창: 무기가 올려져 있으면 회수 → 한 번 더 누르면 모루 닫기 → 그다음에 일시정지 메뉴
        if (!IsOpen && AnvilPanel.IsOpen && AnvilPanel.Instance != null) { AnvilPanel.Instance.Back(); return; }
        // 시설 창(주사위·경매·격투장)도 마찬가지
        if (!IsOpen && PanelStation.Current != null) { PanelStation.Current.Close(); return; }
        // 저장·불러오기·환경설정 화면에서는 한 단계씩 뒤로
        if (IsOpen && confirmSlot >= 0) { confirmSlot = -1; return; }
        if (IsOpen && page != Page.Main) { page = Page.Main; return; }
        SetOpen(!IsOpen);
    }
    void OnDestroy() { IsOpen = false; Time.timeScale = 1f; }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        page = Page.Main;
        confirmSlot = -1;
        notice = "";
        Time.timeScale = open ? 0f : 1f;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    void OnGUI()
    {
        GUI.depth = -10; // HUD보다 위에 그리기
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button > 1) e.Use(); // GUI 버튼은 휠·옆 버튼으로도 눌림: 키로 넣은 마우스 버튼이 창의 버튼까지 누르지 않게
        if (!IsOpen) return;

        // 반투명 배경
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        UIScale.Apply();
        if (page == Page.Main) DrawMain();
        else if (page == Page.Settings) { if (SettingsMenu.Draw()) page = Page.Main; }
        else DrawSlots(page == Page.Save);
        UIScale.Reset();
    }

    void DrawMain()
    {
        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 48, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
        float cx = UIScale.W / 2f, y = UIScale.H * 0.3f;
        const float w = 280, h = 56, gap = 16;

        GUI.Label(new Rect(0, y - 90, UIScale.W, 70), "일시정지", titleStyle);

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "계속하기", button))
            SetOpen(false);
        y += h + gap;

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "저장", button)) { page = Page.Save; notice = ""; ReadSlots(); }
        y += h + gap;

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "불러오기", button)) { page = Page.Load; notice = ""; ReadSlots(); }
        y += h + gap;

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "환경설정", button)) page = Page.Settings;
        y += h + gap;

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "타이틀로", button))
        {
            SetOpen(false);
            if (GameManager.Instance != null) SaveSystem.Save(GameManager.Instance); // 장면이 사라지기 전에 자동 저장
            SceneManager.LoadScene(titleScene);
        }
        y += h + gap;

        if (GUI.Button(new Rect(cx - w / 2, y, w, h), "종료", button))
        {
            if (GameManager.Instance != null) SaveSystem.Save(GameManager.Instance);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    // 저장 칸 목록. 0번(자동 저장)은 맨 위에 고정, 저장 화면에서는 누를 수 없음
    void DrawSlots(bool saving)
    {
        var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var slotStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(24, 24, 8, 8), richText = true, wordWrap = true };
        var button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        var noteStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.7f, 1f, 0.7f) } };

        const float w = 640, h = 78, gap = 10;
        float cx = UIScale.W / 2f, x = cx - w / 2, y = UIScale.H * 0.14f;
        GUI.Label(new Rect(0, y, UIScale.W, 60), saving ? "저장" : "불러오기", titleStyle);
        y += 76;

        for (int slot = 0; slot <= SaveSystem.ManualSlots; slot++)
        {
            var d = slots[slot];
            bool auto = slot == 0;
            string head = auto ? "<b>자동 저장</b> <size=16>(10초마다 저장, 덮어쓰기 불가)</size>" : $"<b>{slot}번 칸</b>";
            string body = d == null ? "<size=18>비어 있음</size>"
                : $"<size=18>{Calendar.DateString(d.day)} {(d.night ? "밤" : "낮")} · {d.day}일차 · {Money.T(d.gold)}   <color=#bbbbbb>{d.savedAt}</color></size>";

            // 저장: 자동 칸은 못 누름 / 불러오기: 빈 칸은 못 누름
            // 확인 창이 떠 있으면 뒤의 칸은 모두 못 누름 (먼저 그린 버튼이 클릭을 가져가서 다른 칸에 저장됐음)
            GUI.enabled = confirmSlot < 0 && (saving ? !auto : d != null);
            if (auto) GUI.color = new Color(1f, 0.9f, 0.6f);
            if (GUI.Button(new Rect(x, y, w, h), $"{head}\n{body}", slotStyle))
            {
                // 빈 칸에 저장할 때만 바로 저장, 나머지(덮어쓰기·불러오기)는 확인
                if (saving && d == null) DoSave(slot);
                else confirmSlot = slot;
            }
            GUI.color = Color.white;
            GUI.enabled = true;
            y += h + gap;
        }

        y += 8;
        if (!string.IsNullOrEmpty(notice)) { GUI.Label(new Rect(0, y, UIScale.W, 30), notice, noteStyle); }
        y += 40;
        GUI.enabled = confirmSlot < 0;
        if (GUI.Button(new Rect(cx - 100, y, 200, 50), "뒤로 (Esc)", button)) { page = Page.Main; confirmSlot = -1; }
        GUI.enabled = true;

        if (confirmSlot >= 0) DrawConfirm(saving);
    }

    void DrawConfirm(bool saving)
    {
        const float w = 560, h = 220;
        var box = new Rect((UIScale.W - w) / 2, (UIScale.H - h) / 2, w, h);
        GUI.color = new Color(0, 0, 0, 0.92f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var text = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        string slotName = confirmSlot == 0 ? "자동 저장" : $"{confirmSlot}번 칸";
        string msg = saving
            ? $"{slotName}에 덮어쓸까요?\n원래 기록은 사라져요."
            : $"{slotName}을(를) 불러올까요?\n지금 진행 중인 내용 중 저장하지 않은 부분은 사라져요.";
        GUI.Label(new Rect(box.x + 20, box.y + 20, w - 40, 110), msg, text);

        float by = box.y + h - 70;
        if (GUI.Button(new Rect(box.x + 60, by, 200, 50), saving ? "덮어쓰기" : "불러오기", button))
        {
            int slot = confirmSlot;
            confirmSlot = -1;
            if (saving) DoSave(slot);
            else
            {
                SetOpen(false);
                SaveSystem.LoadSlotAndRestart(slot);
            }
        }
        if (GUI.Button(new Rect(box.x + w - 260, by, 200, 50), "취소", button)) confirmSlot = -1;
    }

    void DoSave(int slot)
    {
        bool ok = GameManager.Instance != null && SaveSystem.SaveToSlot(GameManager.Instance, slot);
        notice = ok ? $"{slot}번 칸에 저장했어요" : "저장하지 못했어요";
        ReadSlots();
    }
}
