using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 손님이 가져온 물건들: 손님 바로 앞 창턱의 왼편에 작게 줄지어 놓임. 클릭하거나 내 쪽으로 끌어오면 그 물건이 가운데에 크게 놓임 (Customer.Take)
// 다른 물건을 가져오면 가운데 물건은 손님 쪽으로 돌아감. 가운데 물건을 클릭하면 눈앞으로 들어 돌려 봄 (TradePanel.Spin). TradePanel이 만들고, 큰 물건은 TradePanel.ShowOnCounter가 그림
public class CounterGoods : MonoBehaviour
{
    const float Small = 0.45f, SmallMax = 0.3f;           // 손님 쪽에 놓였을 때 크기 (긴 무기는 옆 물건과 겹치지 않게 이 길이까지)
    public static float SmallOf(float span) => Mathf.Min(Small, SmallMax / Mathf.Max(span, 0.01f));
    const float Away = 0.83f, Up = 0.07f;                 // 가운데에서 손님 쪽으로, 창턱 높이 (가판대보다 한 단 높음)
    const float Left = 0.53f, Apart = 0.34f;              // 첫 물건은 손님 몸 바로 왼쪽, 그다음은 왼쪽으로 하나씩
    public const float DragStart = 8f;                         // 이만큼(픽셀) 움직이면 클릭이 아니라 끌기

    class Piece { public Customer.Lot lot; public GameObject go; public Vector3 size; public float small; public Vector3 lift; public Rect screen; }
    readonly List<Piece> pieces = new List<Piece>();
    Customer owner;
    SellCounter counter;
    Piece held; bool dragging; Vector2 pressAt;  // 누르고 있는 물건

    public static Vector3 Top(SellCounter counter) => counter.transform.position + TradePanel.CounterSpot;

    Vector3 PlaceOf(Customer c, Customer.Lot l)
    {
        Vector3 top = Top(counter), f = CoinPay.Forward(top, c);
        return top + f * Away + Vector3.up * Up - Vector3.Cross(Vector3.up, f) * (Left + l.place * Apart);
    }

    // 가운데로 온 물건이 어디에서 왔는지 (큰 물건이 거기서부터 커지며 옴). 손님이 가져온 게 아니면 null
    public Vector3? ComesFrom(Item item)
    {
        var c = owner;
        if (c == null || c.taken == null || c.taken.item != item) return null;
        var from = dropFrom ?? PlaceOf(c, c.taken);
        dropFrom = null;
        return from;
    }
    Vector3? dropFrom; // 끌어다 놓은 자리

    public bool Holding => held != null; // 작은 물건을 누르고 있는가
    public static bool Blocked => !TradePanel.IsOpen || PauseMenu.IsOpen || TravelMenu.IsOpen || EvolutionGuide.IsOpen || Reputation.IsOpen || WeeklyBill.IsOpen || PanelStation.Current != null || FirstDaysGuide.Talking;

    // TradePanel.Update가 매 프레임 부름
    public void Tick(SellCounter sc, Customer c)
    {
        counter = sc;
        if (c != null && c.lots.Count == 0) c = null;
        if (!ReferenceEquals(owner, c)) { Clear(); owner = c; } // 이미 사라진 손님도 구별하게
        if (c == null) return;

        // 물건 목록 맞추기: 가운데로 간 것·거래한 것은 치우고, 돌아온 것은 다시 놓음
        for (int i = pieces.Count - 1; i >= 0; i--)
            if (!c.lots.Contains(pieces[i].lot) || pieces[i].lot == c.taken) { if (held == pieces[i]) held = null; Destroy(pieces[i].go); pieces.RemoveAt(i); }
        foreach (var l in c.lots)
            if (l != c.taken && !pieces.Exists(p => p.lot == l))
            {
                var go = ItemVisual.PlaceAt(l.item, PlaceOf(c, l), 285);
                var box = TradePanel.BoundsOf(go).size;
                var p = new Piece { lot = l, go = go, size = go.transform.localScale, small = SmallOf(Mathf.Max(box.x, box.y, box.z)) };
                pieces.Add(p);
                go.transform.localScale *= p.small;
                if (l.item.recipe.type == ItemType.Weapon || ItemVisual.Flat(l.item)) // 무기는 눕히면 가늘어 안 보이므로 앞면이 나를 보게 세워 놓음
                {
                    TradePanel.FaceMe(go.transform, l.item);
                    p.lift = Vector3.up * (go.transform.position.y - TradePanel.BoundsOf(go).min.y);
                    go.transform.position += p.lift;
                }
            }
        foreach (var p in pieces) p.screen = ScreenRect(p.go);

        var mouse = Mouse.current;
        var cam = Camera.main;
        if (mouse == null || cam == null || Blocked || TradePanel.Inspecting) { if (held != null) Release(); return; }
        Vector2 at = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame && !OverUi(at))
        {
            held = Under(at);
            pressAt = at; dragging = false;
        }
        if (held == null) return;
        if ((at - pressAt).magnitude > DragStart * Mathf.Max(1f, UIScale.S)) dragging = true;

        Vector3 top = Top(counter), f = CoinPay.Forward(top, c), hand = top;
        var ray = cam.ScreenPointToRay(at);
        bool hit = new Plane(Vector3.up, top + Vector3.up * 0.06f).Raycast(ray, out float d);
        if (hit) hand = ray.GetPoint(d);
        float near = hit ? Mathf.InverseLerp(Away * 0.9f, Away * 0.2f, Vector3.Dot(hand - top, f)) : 0f; // 0 = 손님 쪽, 1 = 내 쪽

        if (dragging) // 마우스를 따라오며 내 쪽으로 올수록 커짐
        {
            hand -= f * Mathf.Max(0, Vector3.Dot(hand - top, f) - Away); // 창밖으로는 안 나가게
            held.go.transform.position = hand + held.lift;
            held.go.transform.localScale = held.size * Mathf.Lerp(held.small, 1f, near);
        }
        if (!mouse.leftButton.wasReleasedThisFrame) return;
        if (!dragging) c.Take(held.lot);
        else if (near >= 0.5f && !OverUi(at)) { dropFrom = hand; c.Take(held.lot); }
        Release();
    }

    void Release()
    {
        if (held != null && held.go != null && owner != null)
        {
            held.go.transform.position = PlaceOf(owner, held.lot) + held.lift;
            held.go.transform.localScale = held.size * held.small;
        }
        held = null; dragging = false;
    }

    void Clear()
    {
        foreach (var p in pieces) Destroy(p.go);
        pieces.Clear();
        held = null; dragging = false; dropFrom = null;
    }

    public void Hide() { Clear(); owner = null; }

    // 마우스 아래 작은 물건 (겹치면 가운데가 가까운 것)
    Piece Under(Vector2 at)
    {
        Piece best = null; float bestD = float.MaxValue;
        foreach (var p in pieces)
        {
            if (!Grow(p.screen, 14).Contains(at)) continue;
            float d = (p.screen.center - at).sqrMagnitude;
            if (d < bestD) { best = p; bestD = d; }
        }
        return best;
    }

    // 화면의 그 자리가 물건 위인가 (창에 가린 곳은 빼고)
    public static bool On(GameObject go, Vector2 at) => go != null && !OverUi(at) && Grow(ScreenRect(go), 6).Contains(at);

    // 화면의 그 자리가 정말 물건 모양 위인가: 비스듬히 든 긴 검 옆의 빈 곳은 뺌 (모델마다 기울어진 상자로 재고, 잡기 쉽게 조금 넉넉하게)
    public static bool OnShape(GameObject go, Vector2 at)
    {
        var cam = Camera.main;
        if (go == null || cam == null || OverUi(at)) return false;
        var ray = cam.ScreenPointToRay(at);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var t = r.transform; var s = t.lossyScale; var b = r.localBounds;
            b.Expand(new Vector3(0.03f / Mathf.Max(Mathf.Abs(s.x), 1e-5f), 0.03f / Mathf.Max(Mathf.Abs(s.y), 1e-5f), 0.03f / Mathf.Max(Mathf.Abs(s.z), 1e-5f)));
            if (b.IntersectRay(new Ray(t.InverseTransformPoint(ray.origin), t.InverseTransformVector(ray.direction)))) return true;
        }
        return false;
    }

    static Rect Grow(Rect r, float m) => new Rect(r.x - m, r.y - m, r.width + m * 2, r.height + m * 2);

    // 왼쪽 거래 패널, 오른쪽 가판대·인벤토리 위
    public static bool OverUi(Vector2 screen)
    {
        var gui = new Vector2(screen.x, Screen.height - screen.y) / UIScale.S;
        return gui.x < 20 + TradePanel.Width || InventoryWindow.Over(gui);
    }

    // 물체가 화면에서 차지하는 사각형 (왼쪽 아래가 0,0)
    public static Rect ScreenRect(GameObject go)
    {
        var cam = Camera.main;
        if (cam == null || go == null) return default;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var s = cam.WorldToScreenPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (s.z <= 0) continue;
                x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
            }
        }
        return x1 < x0 ? default : Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // 작은 물건 위에 이름과 부르는 값
    void OnGUI()
    {
        if (owner == null || !TradePanel.IsOpen || PauseMenu.IsOpen || TravelMenu.IsOpen || pieces.Count == 0) return;
        GUI.depth = 1; // 거래 패널보다 뒤
        UIScale.Apply();
        var mouse = Mouse.current;
        Vector2 at = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
        var hover = held ?? (mouse != null && !Blocked && !OverUi(at) ? Under(at) : null);
        var tags = new List<Rect>();
        foreach (var p in pieces)
        {
            if (p == held && dragging) continue;
            DrawTag(p.screen, $"{p.lot.item.Name}\n<color=#ffd75e><b>{Money.T(p.lot.ask)}</b></color>", p == hover, tags);
            if (p == pieces[0]) FirstDaysGuide.Mark("good", tags[^1]); // 튜토리얼 화살표: 이름표 위에서 가리킴
        }
        UIScale.Reset();
    }

    // 카운터에 놓인 것 위의 이름표 (screen = 화면에서 차지하는 사각형. UIScale.Apply 뒤에 부름). others: 먼저 그린 이름표들. 겹치면 그 위로 비켜 그림
    public static void DrawTag(Rect screen, string text, bool hot, List<Rect> others = null)
    {
        if (screen.width <= 0) return;
        float s = UIScale.S;
        var body = new Rect(screen.x / s, UIScale.H - screen.yMax / s, screen.width / s, screen.height / s);
        var style = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = false };
        var size = style.CalcSize(new GUIContent(text));
        var tag = new Rect(body.center.x - size.x / 2 - 8, body.yMin - size.y - 6, size.x + 16, size.y + 2);
        tag.x = Mathf.Max(tag.x, 26 + TradePanel.Width); // 왼쪽 거래 창(20 + Width)에 가려지지 않게
        if (others != null)
        {
            foreach (var o in others) if (o.Overlaps(tag)) tag.y = o.y - tag.height - 2;
            others.Add(tag);
        }
        GUI.color = hot ? new Color(0.35f, 0.25f, 0.05f, 0.9f) : new Color(0, 0, 0, 0.65f);
        GUI.DrawTexture(tag, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(tag, text, style);
    }
}
