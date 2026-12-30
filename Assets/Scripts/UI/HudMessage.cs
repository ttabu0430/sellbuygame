using UnityEngine;

// 화면 알림 글 (GameManager.ShowMessage). 인벤토리 같은 창 뒤에 가려지지 않게 따로 창들 위에 그림
// - 보통: 화면 가운데 조준점 아래
// - 가운데에 창이 열려 있으면: 어두운 띠를 깔고 인벤토리 창 바로 아래 (하루 정산 같은 시설 창이면 그 창 바로 위, 다른 창이면 위쪽 할 일 안내 바로 아래)
// - 영업·모루 화면은 그 패널 안에 알림이 나오므로 여기선 안 그림
// GameManager가 같은 오브젝트에 붙임
public class HudMessage : MonoBehaviour
{
    void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null || OpeningCutscene.Playing || PauseMenu.IsOpen || TradePanel.IsOpen || AnvilPanel.IsOpen || FirstDaysGuide.LookAt != null) return; // 조수가 물건을 가리킬 땐 안 가리게
        string msg = gm.Message;
        if (string.IsNullOrEmpty(msg)) return;
        GUI.depth = -3; // 인벤토리·시설 창(0)보다 위, 일시정지 메뉴(-10)보다 아래

        UIScale.Apply();
        float sw = UIScale.W, sh = UIScale.H;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperCenter, wordWrap = true };
        bool windowOpen = InventoryWindow.IsOpen || PanelStation.Current != null || TravelMenu.IsOpen || Reputation.IsOpen || WeeklyBill.IsOpen || EvolutionGuide.IsOpen;
        if (windowOpen)
        {
            float w = Reputation.IsOpen ? Mathf.Min(900, sw - 1200) : 900; // 평판 창(오른쪽 590)은 안 가리게
            float h = style.CalcHeight(new GUIContent(msg), w - 40) + 16;
            // 인벤토리 창이면 그 창 바로 아래 (창 제목을 가리지 않게), 다른 창이면 위쪽 할 일 안내 바로 아래
            float y = 150;
            if (InventoryWindow.IsOpen && InventoryWindow.PanelRect.width > 0)
                y = Mathf.Min(Mathf.Max(InventoryWindow.PanelRect.yMax, InventoryWindow.ShelfRect.yMax) + 16, sh - 60 - h);
            else if (PanelStation.Current != null)
                y = (sh - PanelStation.PanelH) / 2 - h - 8; // 창 제목을 가리지 않게
            var r = new Rect((sw - w) / 2, y, w, h);
            GUI.color = new Color(0, 0, 0, 0.75f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 20, r.y + 8, w - 40, h), msg, style);
        }
        else GUI.Label(new Rect(0, sh / 2 + 65, sw, 90), msg, style); // 두세 줄 메시지도 보이게 (위에서부터)
        UIScale.Reset();
    }
}
