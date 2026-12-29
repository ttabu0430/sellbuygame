using System.Collections.Generic;
using UnityEngine;

// 체스 말 모으기: 팔러 온 손님이 가끔 체스 말을 하나 섞어 가져옴 → 사서 가게 안 장식장에 올려 꾸밈 → 6종류를 다 모으면 업적 (Achievements의 chess)
// - 아직 없는 말만 나옴 (팔아 버리면 그 말이 다시 나옴). 장물·가품·상태는 없음
// - 장식장: E로 가진 말을 모두 올림. 자리는 말마다 정해져 있음. 올린 말은 GameManager.chessPlaced에 저장되고, 손님이 사 가지 않음
// - 장식장과 말은 아직 모델이 없어 임시 도형 (모델이 생기면 말은 ItemVisual.Models에 한 줄씩)
// GameManager.Start가 만듦
public class ChessShelf : Interactable
{
    public const string Group = "체스 말";
    public const float OfferChance = 0.12f; // 팔러 온 손님이 체스 말을 섞어 올 확률 (튜토리얼이 끝난 뒤부터)

    static readonly Vector3 Spot = new Vector3(1.5f, 0f, 4.2f); // 가게 안 북쪽 벽 앞
    const float Width = 1.7f, Height = 0.85f, Depth = 0.45f, Gap = 0.26f;

    // 말 6종류 (장식장에 놓이는 순서)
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

    // 이 말을 가졌는가 (장식장·가방·가판대·진열대)
    public static bool Has(GameManager gm, ItemRecipe r) =>
        gm.chessPlaced.Contains(r.name) || gm.AnyOwned(i => i.recipe == r) || DisplayStand.All.Exists(s => s.item != null && s.item.recipe == r);
    public static bool Complete(GameManager gm) => gm.chess.TrueForAll(r => Has(gm, r));

    // 팔러 온 손님의 물건에 체스 말을 섞음 (CustomerTypes.Setup)
    public static void MaybeOffer(Customer c, GameManager gm)
    {
        if (!FirstDaysGuide.BasicsOver(gm) || c.unaware || Random.value >= OfferChance) return;
        var missing = gm.chess.FindAll(r => !Has(gm, r));
        if (missing.Count == 0) return;
        var item = new Item(missing[Random.Range(0, missing.Count)]);
        int ask = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(c.askLo, c.askHi)));
        int min = Mathf.Max(1, Mathf.RoundToInt(ask * Random.Range(c.minLo, c.minHi)));
        if (c.more.Count >= 2) c.more.RemoveAt(c.more.Count - 1); // 한 번에 3개까지
        c.more.Add(new Customer.Lot { item = item, ask = ask, min = min });
    }

    public static void Make()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ChessShelf";
        go.transform.position = Spot + Vector3.up * (Height / 2);
        go.transform.localScale = new Vector3(Width, Height, Depth);
        Paint.Set(go, new Color(0.36f, 0.23f, 0.14f));
        var near = go.AddComponent<NearLabel>();
        near.label = "체스 장식장";
        near.height = 0.4f; // 올려 둔 말보다 위에
        go.AddComponent<ChessShelf>();
    }

    readonly Dictionary<string, GameObject> shown = new Dictionary<string, GameObject>();
    GameManager GM => GameManager.Instance;

    Vector3 SlotOf(int i) => Spot + new Vector3((i - (GM.chess.Count - 1) / 2f) * Gap, Height, 0);

    void Start()
    {
        for (int i = 0; i < GM.chess.Count; i++) // 말이 놓일 칸 (체스판처럼 밝고 어둡게)
        {
            var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tile.GetComponent<Collider>());
            tile.name = "ChessTile";
            tile.transform.position = SlotOf(i) + Vector3.up * 0.01f;
            tile.transform.localScale = new Vector3(Gap * 0.9f, 0.02f, Gap * 0.9f);
            tile.transform.SetParent(transform, true);
            Paint.Set(tile, i % 2 == 0 ? new Color(0.12f, 0.09f, 0.08f) : new Color(0.55f, 0.42f, 0.28f));
        }
        Refresh();
    }

    // 저장된 목록대로 말을 놓음
    void Refresh()
    {
        for (int i = 0; i < GM.chess.Count; i++)
        {
            var r = GM.chess[i];
            if (!GM.chessPlaced.Contains(r.name) || shown.ContainsKey(r.name)) continue;
            var go = shown[r.name] = ItemVisual.PlaceAt(new Item(r), Vector3.zero, 180);
            go.transform.position = SlotOf(i) + Vector3.up * 0.02f;
            if (ItemVisual.FileOf(new Item(r)) == null) go.transform.rotation = Quaternion.identity; // 임시 도형은 눕혀 놓으므로 똑바로 세움
            var rend = go.GetComponentInChildren<Renderer>();
            if (rend != null) go.transform.position += Vector3.up * (SlotOf(i).y + 0.02f - rend.bounds.min.y); // 바닥이 칸에 닿게
        }
    }

    // 올릴 수 있는 말 (이미 올린 종류는 빼고, 같은 말이 둘이면 하나만)
    List<Item> Ready()
    {
        var l = new List<Item>();
        foreach (var r in GM.chess)
            if (!GM.chessPlaced.Contains(r.name) && GM.AllOwned(i => i.recipe == r) is var own && own.Count > 0) l.Add(own[0]);
        return l;
    }

    public override string GetPrompt()
    {
        int n = Ready().Count, placed = GM.chessPlaced.Count, all = GM.chess.Count;
        return n > 0 ? $"[E] 체스 말 {n}개 올리기 ({placed}/{all})"
             : placed >= all ? "체스 장식장 (모두 모았어요!)"
             : $"체스 장식장 {placed}/{all} (팔러 온 손님이 가끔 체스 말을 가져와요)";
    }

    public override void Interact()
    {
        var ready = Ready();
        if (ready.Count == 0) return;
        foreach (var it in ready) { GM.RemoveItem(it); GM.chessPlaced.Add(it.recipe.name); }
        Refresh();
        int left = GM.chess.Count - GM.chessPlaced.Count;
        GM.ShowMessage($"체스 말 {ready.Count}개를 장식장에 올렸어요: {string.Join(", ", ready.ConvertAll(i => i.recipe.name))}" + (left > 0 ? $" (남은 말 {left}개)" : "\n체스 말을 모두 모았어요!"), 4f);
        SaveSystem.Save(GM);
    }
}
