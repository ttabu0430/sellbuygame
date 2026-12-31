using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// 칸 인벤토리 창 (12×8칸) + 가게 재고 창 (가판대, 12×8칸)
// - 가게 영업 중(TradePanel)·모루 화면에는 오른쪽 아래에 항상 열려 있음. 가판대는 그 위에 같이 보임
// - 영업 중엔 카운터 손님이 원하는 물건에 테두리를 쳐 줌 (가방·가판대 모두)
// - 일반 상점 주인을 바라볼 때는 오른쪽 아래에 작게 자동 표시 (보기 전용, 가방만)
// - Tab·I로 크게 열면 (가게 안이면 가판대도 왼쪽에): 끌어서 옮기기(가방↔가판대도), 우클릭 = 정리 팝업 (위로 정리·아래로 정리 각각 큰 것부터·작은 것부터, 물건 위면 돌리기도), 끄는 중엔 R = 90도 돌리기
public class InventoryWindow : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // 영업 화면·모루 화면처럼 다른 패널 옆에 붙어서 항상 열려 있는 상태
    public static bool Docked => TradePanel.IsOpen || AnvilPanel.IsOpen;

    // 창 밖에 아이템을 놓았을 때 부를 함수 (아이템, 화면 좌표). true면 받아 감 (예: 모루에 올리기)
    public static System.Func<Item, Vector2, bool> DropOutside;
    // 물건을 그냥 클릭했을 때 부를 함수 (영업 화면: 카운터에 올리기)
    public static System.Action<Item> Clicked;
    public static bool Dragging { get; private set; }
    public static Rect PanelRect { get; private set; } // 마지막으로 그린 인벤토리 창 영역 (1920×1080 기준)
    public static Rect ShelfRect { get; private set; } // 마지막으로 그린 가판대 창 영역 (안 그렸으면 비어 있음)
    public static bool Over(Vector2 gui) => PanelRect.Contains(gui) || ShelfRect.Contains(gui);

    // 고르기: 진열대·상점·도매처럼 물건 하나를 골라 쓰는 곳에서 부름. 인벤토리가 열리고, 클릭한 물건으로 그 일을 함
    // (손에 드는 기능은 없음. 고를 수 없는 물건은 흐리게)
    public static string PickTitle { get; private set; }
    static System.Predicate<Item> pickFilter;
    static System.Action<Item> pickDone;
    static bool pickOpened; // 고르려고 인벤토리를 열었음 (고르거나 취소하면 닫음)
    public static bool Picking => pickDone != null;
    static bool CanPick(Item it) => pickFilter == null || pickFilter(it);

    public static void Pick(string title, System.Predicate<Item> filter, System.Action<Item> done)
    {
        var w = FindAnyObjectByType<InventoryWindow>();
        if (w == null) return;
        pickOpened = !Docked && !IsOpen;
        if (pickOpened) w.SetOpen(true);
        PickTitle = title; pickFilter = filter; pickDone = done;
    }

    public static void CancelPick()
    {
        bool close = pickOpened;
        PickTitle = null; pickFilter = null; pickDone = null; pickOpened = false;
        if (close) { var w = FindAnyObjectByType<InventoryWindow>(); if (w != null) w.SetOpen(false); }
    }

    static readonly Color WantColor = new Color(0.35f, 1f, 0.45f); // 손님이 원하는 물건 테두리
    static readonly Color CounterColor = new Color(1f, 0.85f, 0.3f); // 지금 카운터에 올린 물건 테두리

    // 창 하나 (가방 또는 가판대)
    struct View { public List<Item> list; public Rect panel, grid; public float cell; }

    Item dragging;
    List<Item> dragFrom;
    bool dragRotated;
    Vector2 dragOffset;   // 아이템 왼쪽 위에서 마우스까지 거리 (원래 창의 칸 크기 기준 비율)
    Vector2 pressPos;

    // 오른쪽 클릭 메뉴
    static bool menuOpen;
    Vector2 menuPos;
    List<Item> menuList;
    Item menuItem;
    public static bool MenuOpen => menuOpen;
    public static void CloseMenu() => menuOpen = false;
    SellCounter counter;

    void OnDestroy() => IsOpen = false;

    void Update()
    {
        if (PauseMenu.IsOpen || TravelMenu.IsOpen || FirstDaysGuide.Talking) return;
        if (Keys.Bag.Down && !Docked && !Blocked) SetOpen(!IsOpen); // Tab·I로 열고 닫음. 영업·모루 화면에선 항상 열려 있음
        if ((Docked || IsOpen) && dragging != null && Keys.Turn.Down) dragRotated = !dragRotated;
    }

    // 오프닝 중이거나 이 창들이 떠 있으면 Tab·I가 안 먹음
    static bool Blocked => OpeningCutscene.Playing || WeeklyBill.IsOpen || EvolutionGuide.IsOpen;

    public void SetOpen(bool open)
    {
        IsOpen = open;
        menuOpen = false;
        if (!open && Picking) { PickTitle = null; pickFilter = null; pickDone = null; pickOpened = false; } // 창을 닫으면 고르기도 취소
        if (open && GameManager.Instance != null) GameManager.Instance.stats.openedBag = true; // 처음 할 일
        dragging = null;
        bool cursor = open || PanelStation.Current != null || Blocked; // 다른 창이 아직 마우스를 쓰고 있으면 잠그지 않음
        Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = cursor;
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
        if (gm == null || PauseMenu.IsOpen || TravelMenu.IsOpen || Reputation.IsOpen || (TradePanel.IsOpen && PanelStation.Current != null)) return; // 평판 창과 자리가 겹쳐서 그동안 숨김. 영업 중에 메모장을 펴도 숨김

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
            // 영업 중엔 두 창의 크기가 똑같음 (손님이 잘 보이게 칸을 조금 작게)
            float cell = TradePanel.IsOpen ? 31 : 34;
            float pw = GameManager.GridW * cell + pad * 2, ph = GameManager.GridH * cell + top + bottom;
            var bagPanel = new Rect(sw - pw - 20, sh - ph - 20, pw, ph);
            views.Add(MakeView(gm.bag, bagPanel, cell, pad, top));
            float spw = GameManager.ShelfW * cell + pad * 2, sph = TradePanel.IsOpen ? ph : GameManager.ShelfH * cell + top + 36;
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
            if (Picking && interactive) DrawPickTitle(views);
            if (interactive)
            {
                PanelRect = views[0].panel;
                if (views.Count > 1) { ShelfRect = views[1].panel; FirstDaysGuide.Mark("shelf", views[1].panel); } // 튜토리얼 화살표
                if (!FirstDaysGuide.Talking) HandleInput(gm, views); // 조수가 말하는 동안엔 못 만짐
                DrawFooter(gm, views);
                if (menuOpen) DrawMenu(gm);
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
        int cap = g.x * g.y; // 칸 수는 거의 찼을 때(80% 이상)만 주황으로
        title.richText = true;
        GUI.Label(new Rect(v.panel.x + v.grid.x - v.panel.x, v.panel.y + 6, v.panel.width, 44),
            (isShelf ? "가판대" : "인벤토리") + (used >= cap * 0.8f ? $"  <color=#ffb060>거의 참 {used}/{cap}칸</color>" : ""), title);
        if (isShelf && want != null)
        {
            var sub = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = WantColor } };
            GUI.Label(new Rect(v.grid.x, v.grid.yMax + 6, v.grid.width, 24), "초록 테두리 = 손님이 찾는 물건", sub);
            if (TradePanel.OnCounter != null)
                GUI.Label(new Rect(v.grid.x, v.grid.yMax + 32, v.grid.width, 24), "노란 테두리 = 카운터에 올린 물건", new GUIStyle(sub) { normal = { textColor = CounterColor } });
        }

        // 빈 칸
        GUI.color = new Color(1, 1, 1, 0.12f);
        float line = Mathf.Max(1, 0.55f / UIScale.S); // 화면이 작아도 칸 사이 선이 1픽셀은 넘게 (몇 줄만 사라지지 않게)
        for (int y = 0; y < g.y; y++)
            for (int x = 0; x < g.x; x++)
                GUI.DrawTexture(new Rect(v.grid.x + x * v.cell + line, v.grid.y + y * v.cell + line, v.cell - line * 2, v.cell - line * 2), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var nameStyle = NameStyle(v.cell);
        foreach (var it in v.list)
        {
            if (it == dragging) continue;
            var ir = new Rect(v.grid.x + it.x * v.cell, v.grid.y + it.y * v.cell, it.W * v.cell, it.H * v.cell);
            DrawItem(it, ir, nameStyle, Picking && interactive && !CanPick(it) ? 0.3f : 1f);
            if (want != null && want.Accepts(it)) Border(ir, it == TradePanel.OnCounter ? CounterColor : WantColor, 3);
            if (interactive) FirstDaysGuide.MarkItem(it, ir); // 튜토리얼 화살표
        }
    }

    static GUIStyle NameStyle(float cell) => new GUIStyle(GUI.skin.label)
    {
        fontSize = (int)Mathf.Clamp(cell * 0.55f, 12, 28), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, // 칸엔 강화 단계·개수만 크게 (이름·시세는 마우스를 올리면 아래에)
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
            DrawItem(dragging, new Rect(tl.x, tl.y, w * cell, h * cell), NameStyle(cell), 0.8f);

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                if (Vector2.Distance(mouse, pressPos) < 4)
                {
                    // 그냥 클릭: 고르는 중이면 그 물건으로 일을 함 (평소엔 아무 일 없음)
                    if (Picking && CanPick(dragging))
                    {
                        var done = pickDone; var picked = dragging; bool close = pickOpened;
                        PickTitle = null; pickFilter = null; pickDone = null; pickOpened = false;
                        dragging = null; dragFrom = null;
                        if (close) SetOpen(false);
                        done(picked);
                        e.Use();
                        return;
                    }
                    if (Picking) gm.ShowMessage("이 물건은 고를 수 없어요");
                    else Clicked?.Invoke(dragging);
                }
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

        if (menuOpen) return; // 오른쪽 클릭 메뉴가 떠 있으면 메뉴만 (DrawMenu)
        int at = ViewAt(views, mouse);
        // 오른쪽 클릭이나 더 넣은 키: 창 위 어디서든 메뉴 (정리하기, 물건 위면 돌리기도)
        if (at >= 0 && (e.type == EventType.MouseDown && e.button == 1 || e.type == EventType.Repaint && Keys.Sort.Down))
        {
            var mv = views[at];
            menuOpen = true;
            menuPos = mouse;
            menuList = mv.list;
            menuItem = mv.grid.Contains(mouse) ? gm.ItemAt((int)((mouse.x - mv.grid.x) / mv.cell), (int)((mouse.y - mv.grid.y) / mv.cell), null, mv.list) : null;
            if (e.isMouse) e.Use();
            return;
        }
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
            ? $"{hover.Name} · 시세 {Traits.Price(hover.SellPrice)} · " + (hover.quality != 0 ? GoodsQuality.Clue(hover) : hover.Made ? $"칼날에 '{hover.maker}'라고 새겨져 있어요" : $"{hover.W}×{hover.H}칸")
            : "";
        float gw = bagView.grid.width;
        while (info.fontSize > 11 && info.CalcSize(new GUIContent(line)).x > gw) info.fontSize--; // 근거 글이 길면 글자를 줄임
        GUI.Label(new Rect(bagView.grid.x, bagView.grid.yMax + 8, gw, 24), line, info);
        string help = Picking ? "클릭해서 고르기 · Esc 취소"
            : AnvilPanel.IsOpen ? "모루 위에 끌어 놓기=강화 · 우클릭=정리 · R 돌리기"
            : TradePanel.IsOpen ? "클릭=올리기 · 손님에게 끌기=판매 · 우클릭=정리"
                                : "끌어서 옮기기 · 우클릭=정리 · R 돌리기 · Tab 닫기";
        var helpStyle = new GUIStyle(info) { fontSize = 16 };
        while (helpStyle.fontSize > 11 && helpStyle.CalcSize(new GUIContent(help)).x > gw) helpStyle.fontSize--; // 창이 좁으면 글자를 줄여 다 보이게
        GUI.Label(new Rect(bagView.grid.x, bagView.grid.yMax + 34, gw, 24), help, helpStyle);
    }

    // 오른쪽 클릭 팝업: [위로 정리] 큰 것부터·작은 것부터 / [아래로 정리] 큰 것부터·작은 것부터 (+ 물건 위였으면 돌리기). 메뉴 밖을 누르면 닫힘
    void DrawMenu(GameManager gm)
    {
        var e = Event.current;
        string listName = menuList == gm.shelf ? "가판대" : "인벤토리";
        bool canRotate = menuItem != null && menuList.Contains(menuItem);
        bool canEngrave = canRotate && FakeSale.CanEngrave(menuItem, gm) && (!TradePanel.IsOpen || CustomerManager.Instance.Current == null); // 손님 앞에서는 안 됨
        bool canMark = canRotate && CustomerTypes.BadGoodsOn(gm) && CustomerTypes.CanBeFake(menuItem) && !menuItem.appraised && CustomerManager.Instance.Current?.asking == null; // 진짜든 가품이든 똑같이 나옴
        bool canRepair = canRotate && Traits.CanRepair(menuItem) && (!TradePanel.IsOpen || CustomerManager.Instance.Current == null);
        const float w = 220, h = 40, head = 30;
        float total = 4 + (head + h * 2) * 2 + (canRotate ? h + 6 : 0) + (canMark ? h : 0) + (canEngrave ? h : 0) + (canRepair ? h : 0) + 4;
        var r = new Rect(Mathf.Min(menuPos.x, UIScale.W - w - 4), Mathf.Min(menuPos.y, UIScale.H - total - 4), w, total);

        GUI.color = new Color(0, 0, 0, 0.92f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        Border(r, new Color(1, 1, 1, 0.3f), 1);
        var headStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = WantColor } };
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        float y = r.y + 4;
        foreach (bool down in new[] { false, true })
        {
            string dir = down ? "아래로 정리" : "위로 정리";
            GUI.Label(new Rect(r.x + 12, y, w - 16, head), dir, headStyle);
            y += head;
            foreach (bool big in new[] { true, false })
            {
                string size = big ? "큰 것부터" : "작은 것부터";
                if (GUI.Button(new Rect(r.x + 16, y, w - 24, h - 4), size, btn))
                {
                    menuOpen = false;
                    gm.ShowMessage(gm.SortItems(menuList, down, big) ? $"{Josa.Eul(listName)} 정리했어요 ({dir} · {size})"
                                                                     : $"{Josa.Eul(listName)} 정리할 자리가 모자라요");
                }
                y += h;
            }
        }
        if (canRotate)
        {
            y += 6;
            if (GUI.Button(new Rect(r.x + 4, y, w - 8, h - 4), $"{menuItem.Name} 돌리기", btn))
            {
                menuOpen = false;
                if (gm.Fits(menuItem, menuItem.x, menuItem.y, !menuItem.rotated, menuItem, menuList)) menuItem.rotated = !menuItem.rotated;
                else gm.ShowMessage("돌릴 자리가 없어요");
            }
            y += h;
        }
        if (canMark)
        {
            if (GUI.Button(new Rect(r.x + 4, y, w - 8, h - 4), menuItem.suspect ? "가품 표시 지우기" : "가품으로 표시하기", btn)) { menuOpen = false; menuItem.suspect = !menuItem.suspect; }
            y += h;
        }
        if (canRepair)
        {
            if (GUI.Button(new Rect(r.x + 4, y, w - 8, h - 4), $"수선하기 ({Money.T(Traits.CostOf(menuItem))})", btn)) { menuOpen = false; Traits.Repair(menuItem, gm); }
            y += h;
        }
        if (canEngrave && GUI.Button(new Rect(r.x + 4, y, w - 8, h - 4), "이름 고쳐 새기기", btn))
        {
            menuOpen = false;
            if (IsOpen) SetOpen(false);
            EngraveBench.Open(menuItem);
        }
        if (menuOpen && e.type == EventType.MouseDown && !r.Contains(e.mousePosition)) { menuOpen = false; e.Use(); }
    }

    // 고르는 중: 창들 바로 위에 무엇을 고르는지 띄움
    static void DrawPickTitle(List<View> views)
    {
        float top = float.MaxValue, left = float.MaxValue, right = 0;
        foreach (var v in views) { top = Mathf.Min(top, v.panel.y); left = Mathf.Min(left, v.panel.x); right = Mathf.Max(right, v.panel.xMax); }
        var r = new Rect(left, top - 44, right - left, 38);
        GUI.color = new Color(0, 0, 0, 0.85f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = WantColor;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(r, PickTitle, new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter });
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

    static void DrawItem(Item it, Rect r, GUIStyle style, float alpha)
    {
        var icon = ItemVisual.IconOf(it); // 모델이 없는 물건은 아직 색칠한 네모
        var c = icon != null ? ItemVisual.IconBack : it.recipe.color * 0.75f;
        c.a = alpha;
        GUI.color = new Color(0.15f, 0.15f, 0.15f, alpha);
        GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Texture2D.whiteTexture);
        GUI.color = Color.white;
        // 그림과 칸의 긴 쪽이 다르면 돌려 놓은 물건
        if (icon != null) ItemVisual.DrawIcon(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), icon, alpha,
            icon.width > icon.height ? r.height > r.width + 1 : icon.height > icon.width && r.width > r.height + 1);
        string mark = it.hiddenLevel ? "+?" : it.level > 0 ? $"+{it.level}" : it.recipe.type == ItemType.Material && it.count > 1 ? $"×{it.count}" : it.quality > 0 ? "▲" : it.quality < 0 ? "▼" : "";
        if (it.quality != 0) style = new GUIStyle(style) { normal = { textColor = it.quality > 0 ? new Color(0.55f, 1f, 0.55f) : new Color(1f, 0.5f, 0.45f) } };
        if (mark == "") return;
        var lr = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
        if (icon != null)
        {
            // 그림을 가리지 않게 오른쪽 아래에, 어두운 테두리를 둘러 또렷하게
            style = new GUIStyle(style) { alignment = TextAnchor.LowerRight, padding = new RectOffset(0, 1, 0, 0), margin = new RectOffset() };
            var edge = new GUIStyle(style) { normal = { textColor = new Color(0, 0, 0, 0.9f) } };
            foreach (var d in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                GUI.Label(new Rect(lr.position + d, lr.size), mark, edge);
        }
        GUI.Label(lr, mark, style);
    }
}
