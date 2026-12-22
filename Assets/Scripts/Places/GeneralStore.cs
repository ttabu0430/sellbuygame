using System.Collections.Generic;
using UnityEngine;

// 일반 상점 주인: Q로 상품 고르기, E로 구매, F → 인벤토리에서 물건을 클릭해 팔기 (시세의 60%)
// 생필품·무기·마법북을 시세보다 비싸게 팜 (재료 묶음은 재료가 없어져서 안 나옴)
public class GeneralStore : Interactable
{
    public int bundleSize = 5;
    public float bundleDiscount = 0.8f;   // 재료 묶음은 시세의 80%
    public float productMarkup = 1.5f;    // 완제품은 시세의 150%
    public float buyBackRate = 0.6f;      // 내 물건은 시세의 60%에 사 줌

    public const int LockPrice = 80; // 자물쇠: 도둑을 한 번 막고 부서짐 (DayEvents). 하나까지
    class Goods { public ItemRecipe recipe; public int count; public int price; public bool isLock; }

    List<Goods> goods;
    int builtDay = -1; // 겨울 시세가 바뀌도록 날이 바뀌면 값 다시 매김
    int selected;

    void Build()
    {
        var gm = GameManager.Instance;
        goods = new List<Goods>();
        builtDay = gm.day;
        foreach (var m in gm.materialTypes)
            goods.Add(new Goods { recipe = m, count = bundleSize, price = Mathf.CeilToInt(m.sellPrice * bundleSize * bundleDiscount) });
        goods.Add(new Goods { isLock = true, count = 1, price = LockPrice });
        foreach (var g in gm.goods)
            goods.Add(new Goods { recipe = g, count = 1, price = Mathf.CeilToInt(g.sellPrice * Season.PriceMul(g) * productMarkup) });
        foreach (var w in gm.weapons)
            goods.Add(new Goods { recipe = w, count = 1, price = Mathf.CeilToInt(w.sellPrice * productMarkup) });
        foreach (var b in gm.books.FindAll(b => b.tier == 0))
            goods.Add(new Goods { recipe = b, count = 1, price = Mathf.CeilToInt(b.sellPrice * productMarkup) });
    }

    Goods Current
    {
        get { if (goods == null || builtDay != GameManager.Instance.day) Build(); return goods[selected]; }
    }

    string GoodsName(Goods g) => g.isLock ? (GameManager.Instance.locks > 0 ? "자물쇠 (이미 달려 있음)" : "자물쇠 (도둑을 한 번 막아 줌)") : g.recipe.type == ItemType.Material ? $"{g.recipe.name} ×{g.count}" : g.recipe.name;

    public override string GetPrompt()
    {
        string sell = GameManager.Instance.bag.Count > 0 ? $"   [F] 내 물건 팔기 (시세의 {UnityEngine.Mathf.RoundToInt(buyBackRate * 100)}%)" : "";
        return $"[E] {GoodsName(Current)} 사기 ({Current.price} G)   [Q] 다른 상품 ({selected + 1}/{goods.Count}){sell}";
    }

    public override void AltInteract()
    {
        if (goods == null) Build();
        selected = (selected + 1) % goods.Count;
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        var g = Current;
        if (gm.gold < g.price) { gm.ShowMessage("골드가 부족해요"); return; }
        if (g.isLock)
        {
            if (gm.locks > 0) { gm.ShowMessage("자물쇠는 이미 달려 있어요. 부서지면 다시 사세요"); return; }
            gm.locks = 1;
            gm.gold -= g.price;
            gm.ShowMessage($"자물쇠를 달았어요 (-{g.price} G). 도둑이 들면 한 번 막아 줘요", 3f);
            return;
        }

        if (g.recipe.type == ItemType.Material)
            gm.AddStock(g.recipe.name, g.count);
        else if (!gm.AddItem(new Item(g.recipe) { cost = g.price })) { gm.ShowMessage("인벤토리가 가득 찼어요"); return; }
        gm.RecordBuy(g.recipe.type == ItemType.Material); // 재료는 따로 셈

        gm.stats.storeBuys++;
        gm.gold -= g.price;
        gm.ShowMessage($"{GoodsName(g)} 구매 (-{g.price} G)");
    }

    // 상점 주인은 장물을 받지 않음. 가짜는 판 뒤에야 알아채고 1 G만 줌
    // (팔기 전에 값이나 말로 가짜인 게 드러나면 공짜 감정소가 되므로 겉으로는 똑같이 보여 줌)
    int SellValue(Item item) => Mathf.Max(1, Mathf.FloorToInt(item.SellPrice * buyBackRate));

    public override void Haggle()
    {
        var gm = GameManager.Instance;
        if (gm.bag.Count == 0) { gm.ShowMessage("팔 물건이 없어요"); return; }
        InventoryWindow.Pick($"상점에 팔 물건을 클릭하세요 (시세의 {Mathf.RoundToInt(buyBackRate * 100)}%)", null, SellTo);
    }

    void SellTo(Item item)
    {
        var gm = GameManager.Instance;
        if (item == null || !gm.Owns(item)) return;
        if (FirstDaysGuide.Reserved(item)) { gm.ShowMessage(FirstDaysGuide.ReservedText); return; }
        if (item.stolen) { gm.ShowMessage("\"장물은 안 받습니다. 암시장에나 가 보시죠.\""); return; }
        if (item.fake)
        {
            gm.RemoveItem(item);
            gm.gold += 1;
            gm.ShowMessage("\"어디 보자... 이거 가짜네요. 받긴 했으니 1 G만 드리죠.\" (+1 G)", 3f);
            return;
        }
        int price = SellValue(item);
        gm.RemoveItem(item);
        gm.gold += price;
        gm.ShowMessage($"{item.Name} 판매 (+{price} G){gm.RecordDeal(item, price)}", 3.5f);
    }
}
