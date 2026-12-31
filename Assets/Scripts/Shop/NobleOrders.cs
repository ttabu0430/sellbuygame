using UnityEngine;

// 귀족의 의뢰: 찾는 보물이 가게에 없으면 하나를 콕 집어 구해 달라고 부탁함
// - 보통 귀족: 보물을 찾으러 왔을 때만 (무기·먹을거리는 그냥 감). 시세의 150~180%
// - 귀한 손님 (DayEvents): 시세 금화 10 이상인 보물. 시세의 180~220%
// - 받을지 말지는 직접 고름. 한 번에 MaxOpen개까지. 받은 의뢰는 메모장(MemoPad)에 적힘
// - 기한(DaysMin~DaysMax일) 동안 팔러 오는 손님이 그 물건을 가져올 확률이 오름 (MaybeOffer)
// - 약속한 날 오후에 다시 와서 부탁할 때 말한 값에 삼. 못 구했으면 신뢰 -SellCounter.OrderFailTrust
// 목록은 CustomerManager.orders (noble = true)에 같이 있고 저장됨
public static class NobleOrders
{
    public const int MaxOpen = 3, DaysMin = 5, DaysMax = 7;
    const float OfferChance = 0.15f; // 팔러 온 손님(농부·사기꾼 말고) 한 명이 부탁받은 물건을 가져올 확률 (기한 안에 열에 여덟아홉은 한 번 나옴)
    static readonly string[] Names = { "대공 레오폴드", "후작 발렌틴", "공작 부인 이사벨라", "변경백 로데릭" };

    static System.Collections.Generic.List<ItemOrder> Open => CustomerManager.Instance.orders.FindAll(o => o.noble);
    public static bool ComesNow(ItemOrder o, GameManager gm) => o.dueDay <= gm.day && gm.clock >= DayEvents.NobleFrom;

    // 귀한 손님 이름. 의뢰하고 돌아간 사람은 약속한 날에만 다시 옴
    public static string PickName()
    {
        var free = System.Array.FindAll(Names, n => !Open.Exists(o => o.owner.Contains(n)));
        return $"귀한 손님 ({free[Random.Range(0, free.Length)]})";
    }

    static bool Have(GameManager gm, ItemRecipe r) => gm.AnyOwned(i => i.recipe == r && !i.KnownFake) || DisplayStand.All.Exists(s => s.item != null && s.item.recipe == r);

    // 부탁받은 물건인가 (모르고 다른 손님에게 팔지 않게 거래 창에 알림: SellCounter.Describe)
    public static bool Promised(Item item) => item != null && !item.KnownFake && Open.Exists(o => o.Matches(item));

    // 귀족이 들어올 때 (CustomerManager.Spawn, 사건을 적용한 뒤)
    public static void MaybeAsk(Customer c, GameManager gm)
    {
        if (c.typeName != "귀족" || c.role != CustomerRole.Buyer || c.pickup || c.display != null || !string.IsNullOrEmpty(c.character) || !FirstDaysGuide.BasicsOver(gm)) return;
        var open = Open;
        if (open.Count >= MaxOpen || gm.AnyOwned(i => c.Accepts(i) && !i.KnownFake) || open.Exists(o => o.owner == c.displayName)) return;
        int max = Mathf.Min(CustomerTypes.MaxPrice(gm), Mathf.Max(140, gm.gold)); // 가진 돈으로 살 만한 것
        var pool = gm.treasures.FindAll(t => t.group != "훈장" && t.sellPrice <= max && c.wants(new Item(t)) && !Have(gm, t) && !open.Exists(o => o.weapon == t.name));
        if (pool.Count == 0) return;
        c.role = CustomerRole.Order;
        c.order = new ItemOrder { noble = true, weapon = pool[Random.Range(0, pool.Count)].name, owner = c.displayName, dueDay = gm.day + Random.Range(DaysMin, DaysMax + 1), priceFactor = c.displayName.StartsWith("귀한 손님") ? c.priceFactor : Random.Range(1.5f, 1.8f) };
        c.pitch = $"{Josa.Eul(c.order.Name)} 찾고 있소. 구해 주시면 며칠 뒤 다시 오겠소";
    }

    // 팔러 온 손님의 물건에 부탁받은 물건을 섞음 (CustomerTypes.Setup). 이미 구한 것은 뺌
    public static void MaybeOffer(Customer c, GameManager gm)
    {
        if (CustomerManager.Instance == null || c.unaware || c.typeName == "농부" || c.typeName == "사기꾼") return;
        foreach (var o in Open)
        {
            var r = o.Recipe(gm);
            if (r == null || Have(gm, r) || c.offer.recipe == r || c.more.Exists(l => l.item.recipe == r) || Random.value >= OfferChance) continue;
            var item = new Item(r);
            int ask = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(c.askLo, c.askHi)));
            if (c.more.Count >= 2) c.more.RemoveAt(c.more.Count - 1); // 한 번에 3개까지
            c.more.Add(new Customer.Lot { item = item, ask = ask, min = Mathf.Max(1, Mathf.RoundToInt(ask * Random.Range(c.minLo, c.minHi))) });
            return;
        }
    }

    // 약속한 날 아침 알림
    public static string MorningNote(GameManager gm)
    {
        if (CustomerManager.Instance == null) return null;
        var due = Open.FindAll(o => o.dueDay <= gm.day);
        return due.Count == 0 ? null : $"오늘 오후에 {Josa.Eul(string.Join(", ", due.ConvertAll(o => o.Name)))} 찾으러 부탁한 손님이 와요";
    }
}
