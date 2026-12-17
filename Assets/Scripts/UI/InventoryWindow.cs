using UnityEngine;
using UnityEngine.InputSystem;

// 칸 인벤토리 창 (16×10칸)
// - 가게 영업 중(TradePanel)에는 거래 패널 옆에 항상 열려 있음
// - 일반 상점 주인을 바라볼 때는 오른쪽 아래에 작게 자동 표시 (보기 전용)
// - Tab으로 크게 열면: 클릭 = 손에 들기, 끌어서 옮기기, 우클릭(끄는 중엔 R) = 90도 돌리기
public class InventoryWindow : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // 영업 화면·모루 화면처럼 다른 패널 옆에 붙어서 항상 열려 있는 상태
    public static bool Docked => TradePanel.IsOpen || AnvilPanel.IsOpen;

    // 창 밖에 아이템을 놓았을 때 부를 함수 (아이템, 화면 좌표). true면 받아 감 (예: 모루에 올리기)
    public static System.Func<Item, Vector2, bool> DropOutside;
    public static bool Dragging { get; private set; }
    public static Rect PanelRect { get; private set; } // 마지막으로 그린 창 영역 (1920×1080 기준)

    Item dragging;
    bool dragRotated;
    Vector2 dragOffset;   // 아이템 왼쪽 위에서 마우스까지 거리 (픽셀)
    Vector2 pressPos;

    void OnDestroy() => IsOpen = false;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || PauseMenu.IsOpen || TravelMenu.IsOpen || FirstDaysGuide.Talking) return;
        if ((kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame) && !Docked) SetOpen(!IsOpen); // Tab·I로 열고 닫음. 영업·모루 화면에선 항상 열려 있음
        if (Docked && dragging != null && kb.rKey.wasPressedThisFrame) dragRotated = !dragRotated;
        if (IsOpen && dragging != null && kb.rKey.wasPressedThisFrame) dragRotated = !dragRotated;
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        if (open && GameManager.Instance != null) GameManager.Instance.stats.openedBag = true; // 처음 할 일
        dragging = null;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
    }

    static bool Trading =>
        PlayerController.Target is SellCounter || PlayerController.Target is GeneralStore;

    void LateUpdate()
    {
        // 일시정지 메뉴를 닫으면 커서가 잠기므로, 창이 열려 있으면 다시 풀어 줌
        if ((IsOpen || Docked) && !PauseMenu.IsOpen && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void OnGUI()
    {
        GUI.depth = 0; // 튜토리얼 대화(TutorialOverlay)보다 아래
        var gm = GameManager.Instance;
        if (gm == null || PauseMenu.IsOpen || TravelMenu.IsOpen) return;

        UIScale.Apply(); // 1920×1080 기준 좌표로 그림
        float sw = UIScale.W, sh = UIScale.H;

        PanelRect = Rect.zero;
        const float pad = 20, top = 50, bottom = 70;
        if (Docked)
        {
            // 영업·모루 화면: 화면 오른쪽 아래에 고정. 가운데(손님 얼굴, 모루)는 가리지 않음
            const float cell = 34;
            float gw = GameManager.GridW * cell, gh = GameManager.GridH * cell;
            float pw = gw + pad * 2, ph = gh + top + bottom;
            DrawWindow(gm, cell, true, new Rect(sw - pw - 20, sh - ph - 20, pw, ph), pad, top);
        }
        else if (IsOpen)
        {
            float cell = Mathf.Floor(Mathf.Min(60, sw * 0.85f / GameManager.GridW, (sh * 0.8f - top - bottom) / GameManager.GridH));
            float gw = GameManager.GridW * cell, gh = GameManager.GridH * cell;
            DrawWindow(gm, cell, true, new Rect((sw - gw) / 2 - pad, (sh - gh) / 2 - top, gw + pad * 2, gh + top + bottom), pad, top);
        }
        else if (Trading)
        {
            // 상점 주인을 바라볼 때: 오른쪽 아래에 작게 (보기 전용)
            const float cell = 22, p = 10, t = 30;
            float gw = GameManager.GridW * cell, gh = GameManager.GridH * cell;
            DrawWindow(gm, cell, false, new Rect(sw - gw - p * 2 - 20, sh - gh - t - p - 70, gw + p * 2, gh + t + p), p, t);
        }
        Dragging = dragging != null;
        UIScale.Reset();
    }

    void DrawWindow(GameManager gm, float cell, bool interactive, Rect panel, float pad, float top)
    {
        float gw = GameManager.GridW * cell, gh = GameManager.GridH * cell;
        var grid = new Rect(panel.x + pad, panel.y + top, gw, gh);

        GUI.color = new Color(0, 0, 0, interactive ? 0.85f : 0.7f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = interactive ? 24 : 16, fontStyle = FontStyle.Bold };
        int used = 0; foreach (var it in gm.bag) used += it.W * it.H;
        GUI.Label(new Rect(panel.x + pad, panel.y + 6, gw, top - 6),
            $"인벤토리  {used}/{GameManager.GridW * GameManager.GridH}칸", title);

        // 빈 칸
        GUI.color = new Color(1, 1, 1, 0.12f);
        for (int y = 0; y < GameManager.GridH; y++)
            for (int x = 0; x < GameManager.GridW; x++)
                GUI.DrawTexture(new Rect(grid.x + x * cell + 1, grid.y + y * cell + 1, cell - 2, cell - 2), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var e = Event.current;
        Vector2 mouse = e.mousePosition;

        // 아이템
        var nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = (int)Mathf.Clamp(cell * 0.3f, 8, 15), wordWrap = true, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        foreach (var it in gm.bag)
        {
            if (it == dragging) continue;
            var ir = new Rect(grid.x + it.x * cell, grid.y + it.y * cell, it.W * cell, it.H * cell);
            DrawItem(it, ir, it == gm.heldItem, nameStyle, 1f);
            if (interactive) FirstDaysGuide.MarkItem(it, ir); // 튜토리얼 화살표
        }

        if (!interactive || FirstDaysGuide.Talking) return; // 조수가 말하는 동안엔 못 만짐
        PanelRect = panel;

        // 끌고 있는 아이템: 창 안이면 놓일 자리를 초록/빨강으로 미리 보여 줌
        if (dragging != null)
        {
            int w = dragRotated ? dragging.recipe.Size.y : dragging.recipe.Size.x;
            int h = dragRotated ? dragging.recipe.Size.x : dragging.recipe.Size.y;
            Vector2 tl = mouse - dragOffset;
            int cx = Mathf.RoundToInt((tl.x - grid.x) / cell), cy = Mathf.RoundToInt((tl.y - grid.y) / cell);
            bool inside = panel.Contains(mouse);
            bool ok = inside && gm.Fits(dragging, cx, cy, dragRotated, dragging);
            if (inside)
            {
                GUI.color = ok ? new Color(0.3f, 1f, 0.3f, 0.35f) : new Color(1f, 0.3f, 0.3f, 0.35f);
                GUI.DrawTexture(new Rect(grid.x + cx * cell, grid.y + cy * cell, w * cell, h * cell), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            DrawItem(dragging, new Rect(tl.x, tl.y, w * cell, h * cell), dragging == gm.heldItem, nameStyle, 0.8f);

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                if (Vector2.Distance(mouse, pressPos) < 4) gm.Select(dragging);       // 그냥 클릭 = 손에 들기
                else if (ok) { dragging.x = cx; dragging.y = cy; dragging.rotated = dragRotated; }
                else if (!inside && DropOutside != null && Mouse.current != null)
                    DropOutside(dragging, Mouse.current.position.ReadValue());          // 창 밖에 놓기 (예: 모루)
                dragging = null;
                e.Use();
            }
        }
        else if (e.type == EventType.MouseDown && grid.Contains(mouse))
        {
            int cx = (int)((mouse.x - grid.x) / cell), cy = (int)((mouse.y - grid.y) / cell);
            var it = gm.ItemAt(cx, cy);
            if (it != null && e.button == 0)
            {
                dragging = it;
                dragRotated = it.rotated;
                dragOffset = mouse - new Vector2(grid.x + it.x * cell, grid.y + it.y * cell);
                pressPos = mouse;
                e.Use();
            }
            else if (it != null && e.button == 1)
            {
                if (gm.Fits(it, it.x, it.y, !it.rotated, it)) it.rotated = !it.rotated;
                else gm.ShowMessage("돌릴 자리가 없어요");
                e.Use();
            }
        }

        // 마우스를 올린 아이템 정보
        var hover = dragging ?? (grid.Contains(mouse) ? gm.ItemAt((int)((mouse.x - grid.x) / cell), (int)((mouse.y - grid.y) / cell)) : null);
        var info = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
        string line = hover != null
            ? $"{hover.Name} · 시세 {hover.SellPrice} G · {hover.W}×{hover.H}칸"
            : $"손에 든 것: {(gm.heldItem != null ? gm.heldItem.Name : "없음")}";
        GUI.Label(new Rect(panel.x + pad, grid.yMax + 8, gw, 24), line, info);
        GUI.Label(new Rect(panel.x + pad, grid.yMax + 34, gw, 24),
            AnvilPanel.IsOpen ? "무기를 끌어서 모루 위에 놓기 · 끌어서 옮기기 · 우클릭/R 돌리기"
            : TradePanel.IsOpen ? "클릭 손에 들기(팔 물건 고르기) · 끌어서 옮기기 · 우클릭/R 돌리기"
                                : "클릭 손에 들기 · 끌어서 옮기기 · 우클릭/R 돌리기 · Tab 닫기", info);
    }

    static void DrawItem(Item it, Rect r, bool held, GUIStyle style, float alpha)
    {
        var c = it.recipe.color * 0.75f;
        c.a = alpha;
        GUI.color = held ? new Color(1f, 0.85f, 0.3f, alpha) : new Color(0.15f, 0.15f, 0.15f, alpha);
        GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), it.Name, style);
    }
}
