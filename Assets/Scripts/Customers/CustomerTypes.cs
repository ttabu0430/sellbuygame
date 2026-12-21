using System.Collections.Generic;
using UnityEngine;

// 손님 종류 정의: 등장 빈도, 이름, 색, 가져오는/원하는 물건, 흥정 성격
// 사는 손님은 강화 단계를 미리 몰라서 "검"처럼 무기 이름으로만 찾음. 강화한 무기를 내밀면 그때 알아보고 강화 시세대로 값을 부름 (Customer.PayFor)
// 손님은 모험가(초보·숙련·베테랑) · 농부 · 도적 · 귀족 4종. 사기꾼·전당 손님·경비병은 코드만 남기고 안 나옴
public static class CustomerTypes
{
    public const float PawnFakeChance = 0.15f; // 전당 손님이 가짜를 맡길 확률 (가짜는 안 찾으러 옴)
    public const float WeaponBuyerChance = 0.35f; // 초보 모험가가 사러 올 때 +1 무기를 찾을 확률의 절반 (나머지는 여행용품)

    // 숙련 모험가 예약 주문
    public const float OrderChance = 0.25f;                   // 마법북을 찾는 숙련 모험가가 예약 주문을 할 확률
    public const int OrderDaysMin = 2, OrderDaysMax = 4;     // 며칠 뒤 찾으러 오는지
    public const float OrderPriceMin = 1.8f, OrderPriceMax = 2.2f; // 주문한 책을 사 갈 때 시세 대비 값

    public class Def
    {
        public string type;
        public int weight;     // 등장 빈도 (클수록 자주)
        public Color color;
        public string[] names;
    }

    public static readonly List<Def> All = new List<Def>
    {
        new Def { type = "모험가", weight = 8, color = new Color(0.45f, 0.6f, 0.35f), names = new[] { "모험가 핀", "모험가 미아", "모험가 토비", "모험가 브람", "모험가 세라", "모험가 가렌" } },
        new Def { type = "농부",   weight = 5, color = new Color(0.4f, 0.55f, 0.25f), names = new[] { "농부 리네", "농부 바질", "농부 할멈 모라" } },
        new Def { type = "도적",   weight = 3, color = new Color(0.2f, 0.2f, 0.22f),  names = new[] { "도적 시엘", "도적 칼", "도적 쥐눈이" } },
        new Def { type = "귀족",   weight = 4, color = new Color(0.7f, 0.2f, 0.5f),   names = new[] { "귀족 엘리스", "백작 바론", "자작 오스카" } },
        // 지금은 안 나옴 (weight 0): 다시 넣을지 고민 중 (Docs/todo.md 24번). 코드는 남겨 둠
        // 사기꾼은 평범한 모험가처럼 보이는 이름과 색을 씀
        new Def { type = "사기꾼",    weight = 0, color = new Color(0.5f, 0.6f, 0.38f),  names = new[] { "모험가 카이", "모험가 로렌", "떠돌이 상인 벤" } },
        new Def { type = "전당 손님", weight = 0, color = new Color(0.65f, 0.55f, 0.45f), names = new[] { "농부 한스", "주민 마르타", "대장장이 볼크", "어부 톰" } },
        new Def { type = "경비병",    weight = 0, color = new Color(0.25f, 0.35f, 0.6f),  names = new[] { "경비병 로크", "경비대장 하겐" } },
    };

    // 모험가 실력: 0 초보 / 1 숙련 / 2 베테랑 (이름 앞에 붙음). 나오는 비율 50 / 35 / 15%
    // 가짜를 가져오는 손님(사기꾼·전당 손님)이 나오는가. 안 나오면 조수에게 '진짜인지 물어보기'도 없음
    public static bool FakeCustomersOn => All.Exists(d => (d.type == "사기꾼" || d.type == "전당 손님") && d.weight > 0);

    public static readonly string[] Ranks = { "초보", "숙련", "베테랑" };
    static int RollRank() { float r = Random.value; return r < 0.5f ? 0 : r < 0.85f ? 1 : 2; }

    // 종류에 맞게 손님 설정. rank: 모험가 실력을 정할 때 (-1이면 무작위)
    public static void Setup(Customer c, string type, GameManager gm, int rank = -1)
    {
        c.typeName = type;
        switch (type)
        {
            case "모험가":
            {
                // 이름 앞의 실력을 떼고 다시 붙임 (같은 손님을 다시 설정할 때 겹치지 않게). 인물(루나)은 숙련처럼 거래
                string name = c.displayName ?? "";
                foreach (var r in Ranks) if (name.StartsWith(r + " ")) name = name.Substring(r.Length + 1);
                bool plain = name.StartsWith("모험가");
                c.rank = rank >= 0 ? rank : plain ? RollRank() : 1;
                c.displayName = plain ? $"{Ranks[c.rank]} {name}" : name;
                if (c.rank == 0) Novice(c, gm);
                else if (c.rank == 1) Skilled(c, gm);
                else Veteran(c, gm);
                break;
            }

            case "농부": // 도구·생활용품·옷을 사 가거나, 기른 음식을 싸게 팖. 많이 깎으려 하지만 화는 잘 안 냄
            {
                if (Random.value < 0.55f)
                {
                    var need = GoodsNamed(gm, "도끼", "낫", "바늘과 실", "무쇠 냄비", "양초 묶음", "가죽 장화", "양털 담요").recipe;
                    Buyer(c, need.name, i => i.recipe == need, 1.1f, 1.4f, 1.05f, 1.2f, 0.05f, 0.1f);
                    break;
                }
                Seller(c, GoodsNamed(gm, "호밀빵", "치즈 덩이", "포도주 병", "소금 주머니"), 0.5f, 0.8f, 0.6f, 0.8f, 0.05f, 0.1f);
                break;
            }

            case "도적": // 훔친 보물·무기·마법북·생필품을 헐값에 팔거나, 일에 쓸 물건을 사 감
            {
                if (Random.value < 0.35f)
                {
                    var need = GoodsNamed(gm, "밧줄", "등불", "여행용 망토", "가죽 장화").recipe;
                    Buyer(c, need.name, i => i.recipe == need, 1.2f, 1.5f, 1.05f, 1.2f, 0.2f, 0.25f);
                    break;
                }
                float r = Random.value;
                var item = r < 0.35f ? Treasure(gm, null, 0, 2) : r < 0.6f ? Weapon(gm, 0, 3)
                         : r < 0.8f ? Book(gm) : Goods(gm);
                item.stolen = true;
                Seller(c, item, 0.3f, 0.6f, 0.7f, 0.9f, 0.2f, 0.25f);
                c.remark = "(쉿, 출처는 묻지 마쇼)";
                break;
            }

            case "귀족": // 사러만 옴: 보물·무기·마법북·포도주. 비싸게 사 가지만 자존심이 세서 흥정에 쉽게 떠남
            {
                float r = Random.value;
                if (r < 0.35f)
                {
                    var want = gm.treasures[Random.Range(0, gm.treasures.Count)];
                    Buyer(c, want.name, i => i.recipe == want, 1.4f, 1.9f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                else if (r < 0.6f)
                {
                    Buyer(c, "아무 무기", i => i.recipe.type == ItemType.Weapon, 1.3f, 1.8f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                else if (r < 0.8f)
                {
                    var b = gm.books[Random.Range(0, gm.books.Count)];
                    Buyer(c, b.name, i => i.recipe == b, 1.3f, 1.8f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                else
                {
                    var wine = GoodsNamed(gm, "포도주 병").recipe;
                    Buyer(c, wine.name, i => i.recipe == wine, 1.5f, 2.0f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                break;
            }

            // ---- 아래는 지금 안 나오는 손님 (weight 0) ----
            case "사기꾼": // 귀한 석상·보석, 비싼 무기, 마법북처럼 보이는 가짜
            {
                float r = Random.value;
                var item = r < 0.4f ? Treasure(gm, null, 1, 2) : r < 0.7f ? Weapon(gm, 2, 4) : Book(gm);
                item.fake = true;
                Seller(c, item, 0.4f, 0.7f, 0.6f, 0.85f, 0.15f, 0.2f);
                if (Random.value < 0.7f) c.remark = "(급처분!)";
                break;
            }

            case "전당 손님": // 집안의 사치품(가보), 무기, 마법북을 맡기고 돈을 빌림
            {
                float r = Random.value;
                var item = r < 0.35f ? Treasure(gm, "사치품", 0, 2) : r < 0.7f ? Weapon(gm, 0, 3) : Book(gm);
                item.fake = Random.value < PawnFakeChance; // 가끔 가짜를 맡기고 안 찾으러 옴 (감정해 보기 전엔 모름)
                c.role = CustomerRole.Pawn;
                c.offer = item;
                c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(0.6f, 1.0f))); // 빌려 달라는 돈 (시세의 60~100%: 안 찾아가면 남는 게 적어서 흥정이 중요)
                c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(0.7f, 0.9f)));
                c.walkOffBase = 0.15f; c.walkOffStep = 0.2f;
                break;
            }

            case "경비병":
                c.role = CustomerRole.Guard;
                break;
        }
    }

    // 초보 모험가: 무기·여행용품을 사 가거나, 쓰던 생필품·+0 무기를 싸게 팖. 순함
    static void Novice(Customer c, GameManager gm)
    {
        if (Random.value < 0.5f)
        {
            if (Random.value < WeaponBuyerChance * 2)
            {
                Buyer(c, "아무 무기", i => i.recipe.type == ItemType.Weapon, 1.0f, 1.25f, 1.1f, 1.35f, 0.1f, 0.15f);
                c.remark = "(첫 모험 준비 중)";
            }
            else
            {
                var need = GoodsNamed(gm, "밧줄", "부싯돌", "등불", "여행용 망토").recipe;
                Buyer(c, need.name, i => i.recipe == need, 1.1f, 1.4f, 1.1f, 1.3f, 0.1f, 0.15f);
            }
            return;
        }
        var item = Random.value < 0.7f ? Goods(gm) : Weapon(gm, 0, 0);
        Seller(c, item, 0.5f, 0.9f, 0.6f, 0.85f, 0.1f, 0.15f);
    }

    // 숙련 모험가: 검·활·창 중 하나나 마법북을 사 가거나 (가끔 예약 주문), 무기·마법북·가끔 보물을 제값 근처에 팖
    static void Skilled(Customer c, GameManager gm)
    {
        if (Random.value < 0.5f)
        {
            if (Random.value < 0.5f)
            {
                var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
                Buyer(c, w.name, i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name, 1.1f, 1.4f, 1.1f, 1.3f, 0.25f, 0.25f);
                return;
            }
            var b = gm.books[Random.Range(0, gm.books.Count)];
            var cm = CustomerManager.Instance;
            if (cm != null && cm.orders.Count < CustomerManager.MaxOrders && Random.value < OrderChance)
            {
                // 예약 주문: 며칠 뒤 이 책을 비싸게 사러 옴
                c.role = CustomerRole.Order;
                c.order = new BookOrder
                {
                    book = b.name,
                    dueDay = gm.day + Random.Range(OrderDaysMin, OrderDaysMax + 1),
                    priceFactor = Random.Range(OrderPriceMin, OrderPriceMax),
                };
                return;
            }
            Buyer(c, b.name, i => i.recipe == b, 1.45f, 1.9f, 1.1f, 1.5f, 0.1f, 0.2f);
            return;
        }
        float r = Random.value;
        var item = r < 0.5f ? Weapon(gm, 1, 3) : r < 0.85f ? Book(gm) : Treasure(gm, null, 0, 1);
        Seller(c, item, 0.85f, 1.05f, 0.85f, 0.97f, 0.3f, 0.3f);
    }

    // 베테랑 모험가: 검·활·창 중 하나를 비싸게 사 가거나, 보물·높은 무기를 팖. 흥정하면 쉽게 떠남
    static void Veteran(Customer c, GameManager gm)
    {
        if (Random.value < 0.6f)
        {
            var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
            Buyer(c, w.name, i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name, 1.5f, 2.0f, 1.05f, 1.2f, 0.4f, 0.3f);
            c.remark = "(장비 바꾸는 중)";
            return;
        }
        var item = Random.value < 0.6f ? Treasure(gm, null, 0, 2) : Weapon(gm, 3, 5);
        Seller(c, item, 0.9f, 1.1f, 0.9f, 1.0f, 0.4f, 0.3f);
    }



    static void Seller(Customer c, Item item, float askMin, float askMax, float minMin, float minMax, float walkBase, float walkStep)
    {
        c.role = CustomerRole.Seller;
        c.offer = item;
        c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(askMin, askMax)));
        c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(minMin, minMax)));
        c.walkOffBase = walkBase; c.walkOffStep = walkStep;
    }

    static void Buyer(Customer c, string wantText, System.Func<Item, bool> wants, float fMin, float fMax, float maxMulMin, float maxMulMax, float walkBase, float walkStep)
    {
        c.role = CustomerRole.Buyer;
        c.wantText = wantText;
        c.wants = wants;
        c.priceFactor = Random.Range(fMin, fMax);
        c.maxFactor = c.priceFactor * Random.Range(maxMulMin, maxMulMax);
        c.walkOffBase = walkBase; c.walkOffStep = walkStep;
    }

    // 생필품 하나 (groups를 주면 그 분류 중에서만: 음식 / 생활용품 / 옷·천 / 도구)
    static Item Goods(GameManager gm, params string[] groups)
    {
        var pool = groups.Length == 0 ? gm.goods : gm.goods.FindAll(g => System.Array.IndexOf(groups, g.group) >= 0);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    // 이름으로 고른 생필품 중 하나
    static Item GoodsNamed(GameManager gm, params string[] names)
    {
        var pool = gm.goods.FindAll(g => System.Array.IndexOf(names, g.name) >= 0);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    static Item Weapon(GameManager gm, int minLv, int maxLv) =>
        new Item(gm.weapons[Random.Range(0, gm.weapons.Count)], Random.Range(minLv, maxLv + 1));

    // 전리품: group(석상/사치품, null이면 둘 다) 중 희귀도 minTier~maxTier
    static Item Treasure(GameManager gm, string group, int minTier, int maxTier)
    {
        var pool = gm.treasures.FindAll(t => (group == null || t.group == group) && t.tier >= minTier && t.tier <= maxTier);
        if (pool.Count == 0) pool = gm.treasures.FindAll(t => group == null || t.group == group); // 그 희귀도가 없으면 등급은 따지지 않음
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    // 마법북: 속성은 무작위
    static Item Book(GameManager gm) => new Item(gm.books[Random.Range(0, gm.books.Count)]);
}
