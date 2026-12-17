using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// 칸 인벤토리 창 (16×10칸) + 가게 재고 창 (가판대, 10×6칸)
// - 가게 영업 중(TradePanel)·모루 화면에는 오른쪽 아래에 항상 열려 있음. 가판대는 그 위에 같이 보임
// - 영업 중엔 카운터 손님이 원하는 물건에 테두리를 쳐 줌 (가방·가판대 모두)
// - 일반 상점 주인을 바라볼 때는 오른쪽 아래에 작게 자동 표시 (보기 전용, 가방만)
// - Tab·I로 크게 열면 (가게 안이면 가판대도 왼쪽에): 클릭 = 손에 들기, 끌어서 옮기기(가방↔가판대도), 우클릭(끄는 중엔 R) = 90도 돌리기
public class InventoryWindow : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // 영업 화면·모루 화면처럼 다른 패널 옆에 붙어서 항상 열려 있는 상태
    public static bool Docked => TradePanel.IsOpen || AnvilPanel.IsOpen;

    // 창 밖에 아이템을 놓았을 때 부를 함수 (아이템, 화면 좌표). true면 받아 감 (예: 모루에 올리기)
    public static System.Func<Item, Vector2, bool> DropOutside;
    public static bool Dragging { get; private set; }
    public static Rect PanelRect { get; private set; } // 마지막으로 그린 인벤토리 창 영역 (1920×1080 기준)
    public static Rect ShelfRect { get; private set; } // 마지막으로 그린 가판대 창 영역 (안 그렸으면 비어 있음)
    public static bool Over(Vector2 gui) => PanelRect.Contains(gui) || ShelfRect.Contains(gui);

    static readonly Color WantColor = new Color(0.35f, 1f, 0.45f); // 손님이 원하는 물건 테두리

    // 창 하나 (가방 또는 가판대)
    struct View { public List<Item> list; public Rect panel, grid; public float cell; }

    Item dragging;
    List<Item> dragFrom;
    bool dragRotated;
    Vector2 dragOffset;   // 아이템 왼쪽 위에서 마우스까지 거리 (원래 창의 칸 크기 기준 비율)
    Vector2 pressPos;
    SellCounter counter;

    void OnDestroy() => IsOpen = false;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || PauseMenu.IsOpen || TravelMenu.IsOpen || FirstDaysGuide.Talking) return;
        if ((kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame) && !Docked) SetOpen(!IsOpen); // Tab·I로 열고 닫음. 영업·모루 화면에선 항상 열려 있음
        if ((Docked || IsOpen) && dragging != null && kb.rKey.wasPressedThisFrame) dragRotated = !dragRotated;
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

    static bool InShop => TravelMenu.Instance == null || TravelMenu.Instance.current == "가게";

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
        ShelfRect = Rect.zero;
        const float pad = 20, top = 50, bottom = 70;
        var views = new List<View>();
        bool interactive = true;
        if (Docked)
        {
            // 영업·모루 화면: 화면 오른쪽 아래에 고정, 가판대는 그 위. 가운데(손님 얼굴, 모루)는 가리지 않음
            const float cell = 34;
            float pw = GameManager.GridW * cell + pad * 2, ph = GameManager.GridH * cell + top + bottom;
            var bagPanel = new Rect(sw - pw - 20, sh - ph - 20, pw, ph);
            views.Add(MakeView(gm.bag, bagPanel, cell, pad, top));
            float spw = GameManager.ShelfW * cell + pad * 2, sph = GameManager.ShelfH * cell + top + 36;
            views.Add(MakeView(gm.shelf, new Rect(sw - spw - 20, bagPanel.y - sph - 10, spw, sph), cell, pad, top));
        }
        else if (IsOpen)
        {
            bool shelf = InShop; // 가게 안에서만 가판대도 같이 (다른 장소엔 가판대가 없음)
            int cols = GameManager.GridW + (shelf ? GameManager.ShelfW : 0);
            float cell = Mathf.Floor(Mathf.Min(60, (sw * 0.9f - 100) / cols, (sh * 0.8f - top - bottom) / GameManager.GridH));
            float bw = GameManager.GridW * cell + pad * 2, bh = GameManager.GridH * cell + top + bottom;
            float sww = shelf ? GameManager.ShelfW * cell + pad * 2 + 20 : 0;
            float x0 = (sw - bw - sww) / 2, y0 = (sh - bh) / 2;
            if (shelf) views.Add(MakeView(gm.shelf, new Rect(x0, y0, GameManager.ShelfW * cell + pad * 2, GameManager.ShelfH * cell + top + 36), cell, pad, top));
            views.Insert(0, MakeView(gm.bag, new Rect(x0 + sww, y0, bw, bh), cell, pad, top));
        }
        else if (Trading)
        {
            // 상점 주인을 바라볼 때: 오른쪽 아래에 작게 (보기 전용)
            const float cell = 22, p = 10, t = 30;
            float gw = GameManager.GridW * cell, gh = GameManager.GridH * cell;
            views.Add(MakeView(gm.bag, new Rect(sw - gw - p * 2 - 20, sh - gh - t - p - 70, gw + p * 2, gh + t + p), cell, p, t));
            interactive = false;
        }

        if (views.Count > 0)
        {
            // 카운터 손님이 원하는 물건 (영업 중, 사는 손님일 때)
            Customer want = null;
            if (TradePanel.IsOpen)
            {
                if (counter == null) counter = FindAnyObjectByType<SellCounter>();
                var c = counter != null ? counter.Ready() : null;
                if (c != null && c.role == CustomerRole.Buyer) want = c;
            }
            foreach (var v in views) DrawView(gm, v, interactive, want);
            if (interactive)
            {
                PanelRect = views[0].panel;
                if (views.Count > 1) { ShelfRect = views[1].panel; FirstDaysGuide.Mark("shelf", views[1].panel); } // 튜토리얼 화살표
                if (!FirstDaysGuide.Talking) HandleInput(gm, views); // 조수가 말하는 동안엔 못 만짐
                DrawFooter(gm, views);
            }
        }
        Dragging = dragging != null;
        UIScale.Reset();
    }

    View MakeView(List<Item> list, Rect panel, float cell, float pad, float top)
    {
        var g = GameManager.Instance.GridOf(list);
        return new View { list = list, panel = panel, cell = cell, grid = new Rect(panel.x + pad, panel.y + top, g.x * cell, g.y * cell) };
    }

    void DrawView(GameManager gm, View v, bool interactive, Customer want)
    {
        var g = gm.GridOf(v.list);
        bool isShelf = v.list == gm.shelf;

        GUI.color = new Color(0, 0, 0, interactive ? 0.85f : 0.7f);
        GUI.DrawTexture(v.panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = interactive ? 24 : 16, fontStyle = FontStyle.Bold };
        int used = 0; foreach (var it in v.list) used += it.W * it.H;
        GUI.Label(new Rect(v.panel.x + v.grid.x - v.panel.x, v.panel.y + 6, v.panel.width, 44),
            $"{(isShelf ? "가판대" : "인벤토리")}  {used}/{g.x * g.y}칸", title);
        if (isShelf && want != null)
        {
            var sub = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = WantColor } };
            GUI.Label(new Rect(v.grid.x, v.grid.yMax + 6, v.grid.width, 24), "테두리 = 손님이 찾는 물건", sub);
        }

        // 빈 칸
        GUI.color = new Color(1, 1, 1, 0.12f);
        for (int y = 0; y < g.y; y++)
            for (int x = 0; x < g.x; x++)
                GUI.DrawTexture(new Rect(v.grid.x + x * v.cell + 1, v.grid.y + y * v.cell + 1, v.cell - 2, v.cell - 2), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var nameStyle = NameStyle(v.cell);
        foreach (var it in v.list)
        {
            if (it == dragging) continue;
            var ir = new Rect(v.grid.x + it.x * v.cell, v.grid.y + it.y * v.cell, it.W * v.cell, it.H * v.cell);
            DrawItem(it, ir, it == gm.heldItem, nameStyle, 1f);
            if (want != null && want.Accepts(it)) Border(ir, WantColor, 3);
            if (interactive) FirstDaysGuide.MarkItem(it, ir); // 튜토리얼 화살표
        }
    }

    static GUIStyle NameStyle(float cell) => new GUIStyle(GUI.skin.label)
    {
        fontSize = (int)Mathf.Clamp(cell * 0.3f, 8, 15), wordWrap = true, alignment = TextAnchor.MiddleCenter,
        normal = { textColor = Color.white }
    };

    // 마우스 아래 칸의 (창, 칸 x, 칸 y). 창 밖이면 창 번호 -1
    static int ViewAt(List<View> views, Vector2 mouse)
    {
        for (int i = 0; i < views.Count; i++) if (views[i].panel.Contains(mouse)) return i;
        return -1;
    }

    void HandleInput(GameManager gm, List<View> views)
    {
        var e = Event.current;
        Vector2 mouse = e.mousePosition;

        if (dragging != null)
        {
            // 끌고 있는 아이템: 창 안이면 놓일 자리를 초록/빨강으로 미리 보여 줌 (가방↔가판대 옮기기도)
            int w = dragRotated ? dragging.recipe.Size.y : dragging.recipe.Size.x;
            int h = dragRotated ? dragging.recipe.Size.x : dragging.recipe.Size.y;
            int vi = ViewAt(views, mouse);
            float cell = vi >= 0 ? views[vi].cell : views[0].cell;
            Vector2 tl = mouse - dragOffset * cell;
            int cx = 0, cy = 0; bool ok = false;
            if (vi >= 0)
            {
                var v = views[vi];
                cx = Mathf.RoundToInt((tl.x - v.grid.x) / v.cell); cy = Mathf.RoundToInt((tl.y - v.grid.y) / v.cell);
                ok = gm.Fits(dragging, cx, cy, dragRotated, dragging, v.list);
                GUI.color = ok ? new Color(0.3f, 1f, 0.3f, 0.35f) : new Color(1f, 0.3f, 0.3f, 0.35f);
                GUI.DrawTexture(new Rect(v.grid.x + cx * v.cell, v.grid.y + cy * v.cell, w * v.cell, h * v.cell), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            DrawItem(dragging, new Rect(tl.x, tl.y, w * cell, h * cell), dragging == gm.heldItem, NameStyle(cell), 0.8f);

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                if (Vector2.Distance(mouse, pressPos) < 4) gm.Select(dragging);       // 그냥 클릭 = 손에 들기
                else if (vi >= 0 && views[vi].list == dragFrom)
                {
                    if (ok) { dragging.x = cx; dragging.y = cy; dragging.rotated = dragRotated; }
                }
                else if (vi >= 0)
                {
                    // 다른 창으로 옮기기 (가방 ↔ 가판대). 그 자리에 안 맞으면 빈 자리로
                    if (!gm.MoveTo(dragging, views[vi].list, cx, cy, dragRotated))
                        gm.ShowMessage(views[vi].list == gm.shelf ? "가판대에 자리가 없어요" : "인벤토리에 자리가 없어요");
                }
                else if (DropOutside != null && Mouse.current != null)
                    DropOutside(dragging, Mouse.current.position.ReadValue());          // 창 밖에 놓기 (예: 모루)
                dragging = null;
                dragFrom = null;
                e.Use();
            }
            return;
        }

        int at = ViewAt(views, mouse);
        if (at < 0 || !views[at].grid.Contains(mouse)) return;
        var view = views[at];
        int gx = (int)((mouse.x - view.grid.x) / view.cell), gy = (int)((mouse.y - view.grid.y) / view.cell);
        var it = gm.ItemAt(gx, gy, null, view.list);
        if (it == null) return;
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            dragging = it;
            dragFrom = view.list;
            dragRotated = it.rotated;
            dragOffset = (mouse - new Vector2(view.grid.x + it.x * view.cell, view.grid.y + it.y * view.cell)) / view.cell;
            pressPos = mouse;
            e.Use();
        }
        else if (e.type == EventType.MouseDown && e.button == 1)
        {
            if (gm.Fits(it, it.x, it.y, !it.rotated, it, view.list)) it.rotated = !it.rotated;
            else gm.ShowMessage("돌릴 자리가 없어요");
            e.Use();
        }
    }

    // 인벤토리 창 아래: 마우스를 올린 아이템 정보 + 조작 안내
    void DrawFooter(GameManager gm, List<View> views)
    {
        var bagView = views[0];
        Vector2 mouse = Event.current.mousePosition;
        Item hover = dragging;
        if (hover == null)
        {
            int at = ViewAt(views, mouse);
            if (at >= 0 && views[at].grid.Contains(mouse))
                hover = gm.ItemAt((int)((mouse.x - views[at].grid.x) / views[at].cell), (int)((mouse.y - views[at].grid.y) / views[at].cell), null, views[at].list);
        }
        var info = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
        string line = hover != null
            ? $"{hover.Name} · 시세 {hover.SellPrice} G · {hover.W}×{hover.H}칸"
            : $"손에 든 것: {(gm.heldItem != null ? gm.heldItem.Name : "없음")}";
        float gw = bagView.grid.width;
        GUI.Label(new Rect(bagView.grid.x, bagView.grid.yMax + 8, gw, 24), line, info);
        GUI.Label(new Rect(bagView.grid.x, bagView.grid.yMax + 34, gw, 24),
            AnvilPanel.IsOpen ? "무기를 끌어서 모루 위에 놓기 · 끌어서 옮기기 · 우클릭/R 돌리기"
            : TradePanel.IsOpen ? "클릭 들기 · 손님에게 끌어 놓기=판매 · 우클릭/R 돌리기"
                                : "클릭 손에 들기 · 끌어서 옮기기 · 우클릭/R 돌리기 · Tab 닫기", info);
    }

    static void Border(Rect r, Color c, float t)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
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
