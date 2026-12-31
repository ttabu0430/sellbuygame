using System.Collections.Generic;
using UnityEngine;

// 체스 말 모으기: 팔러 온 손님이 가끔 체스 말을 하나 섞어 가져옴 → 사서 가게 안 체스판에 올리면 그 종류의 금·은 말이 모두 채워짐 → 6종류를 다 모으면 32개로 완성
// - 아직 없는 말만 나옴 (팔아 버리면 그 말이 다시 나옴). 장물·가품·상태는 없음
// - 체스판: E로 가진 말을 모두 올림. 자리는 말마다 정해져 있음. 올린 말은 GameManager.chessPlaced에 저장되고, 손님이 사 가지 않음
// - 탁자와 판은 Resources/Furniture, 금 말은 Resources/Items (ItemVisual.Models), 상대편 은 말은 Resources/Furniture (이름 + Silver)
// GameManager.Start가 만듦
public class ChessShelf : Interactable
{
    public const string Group = "체스 말";
    public const float OfferChance = 0.12f; // 팔러 온 손님이 체스 말을 섞어 올 확률 (튜토리얼이 끝난 뒤부터)

    static readonly Vector3 Spot = new Vector3(1.5f, 0f, 3.83f); // 가게 안 북쪽 벽 앞 (Big을 바꾸면 벽에 닿지 않게 같이 옮기기)
    const float Big = 1.25f; // 탁자·판·말을 모델보다 얼마나 크게 놓을지
    const float TableTop = 0.64f * Big, BoardTop = 0.102f * Big, Square = 0.085f * Big; // 탁자 높이, 탁자 위 판의 높이, 한 칸 (모델 크기 × Big)

    // 말 6종류 (순서는 Files와 같게)
    public static List<ItemRecipe> Pieces() => new List<ItemRecipe>
    {
        P("체스 폰",     20, PrimitiveType.Sphere,   0.10f, 0.10f),
        P("체스 룩",     40, PrimitiveType.Cube,     0.10f, 0.15f),
        P("체스 나이트", 40, PrimitiveType.Capsule,  0.09f, 0.09f),
        P("체스 비숍",   40, PrimitiveType.Cylinder, 0.07f, 0.10f),
        P("체스 퀸",     60, PrimitiveType.Capsule,  0.10f, 0.12f),
        P("체스 킹",     80, PrimitiveType.Cylinder, 0.10f, 0.13f),
    };
    static ItemRecipe P(string name, int price, PrimitiveType shape, float w, float h) =>
        new ItemRecipe { name = name, type = ItemType.Treasure, group = Group, tier = 1, sellPrice = price, shape = shape, color = new Color(0.93f, 0.88f, 0.76f), modelScale = new Vector3(w, h, w) };

    // 이 말을 가졌는가 (체스판·가방·가판대·진열대)
    public static bool Has(GameManager gm, ItemRecipe r) =>
        gm.chessPlaced.Contains(r.name) || gm.AnyOwned(i => i.recipe == r) || DisplayStand.All.Exists(s => s.item != null && s.item.recipe == r);

    // 팔러 온 손님의 물건에 체스 말을 섞음 (CustomerTypes.Setup)
    public static void MaybeOffer(Customer c, GameManager gm)
    {
        if (!FirstDaysGuide.BasicsOver(gm) || c.unaware || Random.value >= OfferChance) return;
        var missing = gm.chess.FindAll(r => !Has(gm, r) && r.sellPrice <= CustomerTypes.MaxPrice(gm));
        if (missing.Count == 0) return;
        var item = new Item(missing[Random.Range(0, missing.Count)]);
        int ask = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(c.askLo, c.askHi)));
        int min = Mathf.Max(1, Mathf.RoundToInt(ask * Random.Range(c.minLo, c.minHi)));
        if (c.more.Count >= 2) c.more.RemoveAt(c.more.Count - 1); // 한 번에 3개까지
        c.more.Add(new Customer.Lot { item = item, ask = ask, min = min });
    }

    public static void Make()
    {
        var go = new GameObject("ChessShelf");
        go.transform.position = Spot;
        Instantiate(Resources.Load<GameObject>("Furniture/ChessTable"), go.transform, false).transform.localScale = new Vector3(1.03f, 1, 1) * Big; // 살짝 가로로 넓어야 E 안내 글이 앞면에 붙음 (NearLabel.Spot)
        var board = Instantiate(Resources.Load<GameObject>("Furniture/ChessBoard"), go.transform, false).transform;
        board.localPosition = Vector3.up * TableTop;
        board.localScale = Vector3.one * Big;
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(0.95f * Big, TableTop + BoardTop, 0.92f * Big);
        box.center = Vector3.up * box.size.y / 2;
        go.AddComponent<ChessShelf>();
    }

    readonly List<string> shown = new List<string>();
    GameManager GM => GameManager.Instance;

    // 종류마다 설 칸 (Pieces 순서). 왼쪽부터 0~7. 폰만 둘째 줄이고 나머지는 맨 뒷줄
    static readonly int[][] Files = { new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new[] { 0, 7 }, new[] { 1, 6 }, new[] { 2, 5 }, new[] { 3 }, new[] { 4 } };
    const float PawnSize = 0.88f * Big, PieceSize = 1.01f * Big; // 판 위의 크기: 폰, 나머지 (아이템은 잘 보이게 이보다 큼)
    static Vector3 SlotOf(int file, int row) => Spot + new Vector3((file - 3.5f) * Square, TableTop + BoardTop, (row - 3.5f) * Square);

    void Start() => Refresh();

    // 저장된 목록대로 말을 놓음. 한 종류를 올리면 그 종류의 금 말(내 쪽)과 은 말(상대 쪽)이 모두 섬 → 6종류면 32개
    void Refresh()
    {
        for (int i = 0; i < GM.chess.Count; i++)
        {
            var r = GM.chess[i];
            if (!GM.chessPlaced.Contains(r.name) || shown.Contains(r.name)) continue;
            shown.Add(r.name);
            string file = ItemVisual.FileOf(new Item(r));
            float size = i == 0 ? PawnSize : PieceSize;
            foreach (int f in Files[i])
            {
                bool turn = r.name == "체스 나이트" && f < 4; // 나이트 둘은 가운데를 보게
                Put("Items/" + file, SlotOf(f, i == 0 ? 1 : 0), turn, size);
                Put("Furniture/" + file + "Silver", SlotOf(f, i == 0 ? 6 : 7), turn, size);
            }
        }
    }

    void Put(string path, Vector3 at, bool turn, float size)
    {
        var go = Instantiate(Resources.Load<GameObject>(path), at, Quaternion.Euler(0, turn ? 0 : 180, 0)); // 자식으로 두면 이름표 높이가 말 때문에 달라짐
        go.transform.localScale = Vector3.one * size;
        // 말 밑에 닿는 부드러운 그림자 (작은 말은 방 조명 그림자가 거의 안 보여 떠 보임)
        var b = go.GetComponent<Renderer>().bounds;
        var shade = Instantiate(Resources.Load<GameObject>("Furniture/ChessShadow"), at + new Vector3(0, 0.001f, 0.006f), Quaternion.Euler(90, 0, 0));
        shade.transform.localScale = Vector3.one * Mathf.Min(b.size.x, b.size.z) * 1.75f;
    }

    // 올릴 수 있는 말 (이미 올린 종류는 빼고, 같은 말이 둘이면 하나만)
    List<Item> Ready()
    {
        var l = new List<Item>();
        foreach (var r in GM.chess)
            if (!GM.chessPlaced.Contains(r.name) && GM.AllOwned(i => i.recipe == r) is var own && own.Count > 0) l.Add(own[0]);
        return l;
    }

    // 올릴 말이 있을 때만 글이 뜸 (체스판 이름이나 모은 수는 보여 주지 않음)
    public override string GetPrompt()
    {
        int n = Ready().Count;
        return n > 0 ? $"[E] 체스 말 {n}개 올리기" : "";
    }

    public override void Interact()
    {
        var ready = Ready();
        if (ready.Count == 0) return;
        foreach (var it in ready) { GM.RemoveItem(it); GM.chessPlaced.Add(it.recipe.name); }
        Refresh();
        int left = GM.chess.Count - GM.chessPlaced.Count;
        GM.ShowMessage($"체스 말 {ready.Count}개를 체스판에 올렸어요: {string.Join(", ", ready.ConvertAll(i => i.recipe.name))}" + (left > 0 ? $"\n같은 종류의 금 말과 은 말이 모두 채워졌어요 (남은 종류 {left}개)" : "\n체스 말을 모두 모아 판을 완성했어요!"), 4f);
        SaveSystem.Save(GM);
    }
}
