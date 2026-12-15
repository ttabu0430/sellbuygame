using System.Collections.Generic;
using UnityEngine;

// 손님 종류 정의: 등장 빈도, 이름, 색, 가져오는/원하는 물건, 흥정 성격
// 팔러 오는 물건: 무기 / 재료 / 마법북 / 스크롤 / 석상·사치품 / 몬스터 전리품 / 약초(약초꾼) / 물약(연금술사) (유통 금지 전리품은 도적만 가져옴)
public static class CustomerTypes
{
    public const float PawnFakeChance = 0.15f; // 전당 손님이 가짜를 맡길 확률 (가짜는 안 찾으러 옴)
    public const float WeaponBuyerChance = 0.35f; // 초보·베테랑 모험가가 강화 무기를 사러 올 확률 (만든 무기 팔 곳)

    // 마법사: 날짜에 따라 찾는 마법북 단계 (10일까지 초급, 20일까지 중급까지, 그 뒤 상급까지)
    public static int BookTierFor(int day) => day <= 10 ? 0 : day <= 20 ? 1 : 2;
    // 마법사 예약 주문
    public const float OrderChance = 0.25f;                   // 마법북을 찾는 마법사가 예약 주문을 할 확률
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
        new Def { type = "초보 모험가",   weight = 10, color = new Color(0.45f, 0.7f, 0.4f),  names = new[] { "초보 모험가 핀", "초보 모험가 미아", "초보 모험가 토비" } },
        new Def { type = "베테랑 모험가", weight = 5,  color = new Color(0.3f, 0.45f, 0.25f), names = new[] { "베테랑 브람", "베테랑 세라", "베테랑 가렌" } },
        new Def { type = "도적",          weight = 6,  color = new Color(0.2f, 0.2f, 0.22f),  names = new[] { "도적 시엘", "도적 칼", "도적 쥐눈이" } },
        // 사기꾼은 평범한 모험가처럼 보이는 이름과 색을 씀
        new Def { type = "사기꾼",        weight = 3,  color = new Color(0.5f, 0.6f, 0.38f),  names = new[] { "모험가 카이", "모험가 로렌", "떠돌이 상인 벤" } },
        new Def { type = "용사",          weight = 3,  color = new Color(0.95f, 0.8f, 0.2f),  names = new[] { "용사 아르템", "용사 리아" } },
        new Def { type = "기사",          weight = 12, color = new Color(0.6f, 0.65f, 0.75f), names = new[] { "기사 에런", "기사 단테", "기사 모건" } },
        new Def { type = "마법사",        weight = 8,  color = new Color(0.4f, 0.3f, 0.8f),   names = new[] { "마법사 에드윈", "마법사 오린", "마법사 실비아" } },
        new Def { type = "약초꾼",        weight = 6,  color = new Color(0.4f, 0.55f, 0.25f), names = new[] { "약초꾼 리네", "약초꾼 바질", "약초꾼 할멈 모라" } },
        new Def { type = "연금술사",      weight = 5,  color = new Color(0.55f, 0.3f, 0.55f), names = new[] { "연금술사 파라켈", "연금술사 니콜", "연금술사 엘가" } },
        new Def { type = "수집가",        weight = 4,  color = new Color(0.6f, 0.4f, 0.2f),   names = new[] { "수집가 오웬", "수집가 로즈" } },
        new Def { type = "귀족",          weight = 5,  color = new Color(0.7f, 0.2f, 0.5f),   names = new[] { "귀족 엘리스", "백작 바론", "자작 오스카" } },
        new Def { type = "구두쇠 상인",   weight = 8,  color = new Color(0.55f, 0.5f, 0.35f), names = new[] { "구두쇠 상인 그림", "구두쇠 상인 페니" } },
        new Def { type = "전당 손님",     weight = 7,  color = new Color(0.65f, 0.55f, 0.45f), names = new[] { "농부 한스", "주민 마르타", "대장장이 볼크", "어부 톰" } },
        new Def { type = "경비병",        weight = 4,  color = new Color(0.25f, 0.35f, 0.6f), names = new[] { "경비병 로크", "경비대장 하겐" } },
        // 왕족은 허름한 차림으로 변장하고 옴
        new Def { type = "정체를 숨긴 왕족", weight = 2, color = new Color(0.5f, 0.45f, 0.4f), names = new[] { "수상한 여행자", "허름한 나그네" } },
        new Def { type = "거지",          weight = 3,  color = new Color(0.45f, 0.4f, 0.35f), names = new[] { "거지 노엘", "거지 할멈", "떠돌이 꼬마" } },
    };

    // 종류에 맞게 손님 설정
    public static void Setup(Customer c, string type, GameManager gm)
    {
        c.typeName = type;
        switch (type)
        {
            case "초보 모험가": // 흔한 재료, 낮은 무기, 스크롤·초급 마법북, 흔한 전리품을 싸게. 가끔 첫 장비로 쓸 강화 무기를 사러 옴
            {
                if (Random.value < WeaponBuyerChance)
                {
                    Buyer(c, "아무 무기 +1 이상", i => i.recipe.type == ItemType.Weapon && i.level >= 1, 1.0f, 1.25f, 1.1f, 1.35f, 0.15f, 0.2f);
                    c.remark = "(첫 모험 준비 중)";
                    break;
                }
                float r = Random.value;
                var item = r < 0.35f ? MonsterLoot.Pick(gm, 0, 0) // 일반 몬스터 전리품
                         : r < 0.55f ? Materials(gm, false, 2, 5) : r < 0.7f ? Weapon(gm, 0, 1)
                         : r < 0.82f ? Scroll(gm) : r < 0.92f ? Book(gm, 0, 0) : Treasure(gm, null, 0, 0);
                Seller(c, item, 0.5f, 0.9f, 0.6f, 0.85f, 0.1f, 0.15f);
                if (Random.value < 0.2f) c.remark = "(급처분!)"; // 사기꾼과 헷갈리게
                break;
            }

            case "베테랑 모험가": // 마력석, 높은 무기, 중·상급 마법북, 귀한 전리품을 제값에. 가끔 장비를 바꾸러 옴
            {
                if (Random.value < WeaponBuyerChance)
                {
                    var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
                    int lv = Random.Range(2, 5);
                    Buyer(c, $"{w.name} +{lv} 이상", i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name && i.level >= lv, 1.1f, 1.4f, 1.1f, 1.3f, 0.25f, 0.25f);
                    c.remark = "(장비 바꾸는 중)";
                    break;
                }
                float r = Random.value;
                var item = r < 0.35f ? MonsterLoot.Pick(gm, 1, 2) // 고급·희귀 몬스터 전리품
                         : r < 0.5f ? (Random.value < 0.5f ? Materials(gm, true, 1, 3) : Materials(gm, false, 5, 8))
                         : r < 0.7f ? Weapon(gm, 2, 4) : r < 0.85f ? Book(gm, 1, 2) : Treasure(gm, null, 1, 2);
                Seller(c, item, 0.85f, 1.05f, 0.85f, 0.97f, 0.4f, 0.3f); // 제값 근처 (흥정하면 조금 남음)
                break;
            }

            case "도적": // 훔친 사치품·무기·마법북을 헐값에 (재료는 출처를 따질 수 없어서 안 다룸)
            {
                float r = Random.value;
                var item = r < 0.35f ? Treasure(gm, "사치품", 0, 2) : r < 0.6f ? Weapon(gm, 0, 3)
                         : r < 0.8f ? Book(gm, 0, 1)
                         : Random.value < 0.4f ? MonsterLoot.Pick(gm, 1, 3, true) : MonsterLoot.Pick(gm, 0, 2); // 가끔 불길한 유통 금지 물건
                item.stolen = true;
                Seller(c, item, 0.3f, 0.6f, 0.7f, 0.9f, 0.2f, 0.25f);
                c.remark = "(쉿, 출처는 묻지 마쇼)";
                break;
            }

            case "사기꾼": // 귀한 석상·보석, 비싼 무기, 상급 마법북처럼 보이는 가짜
            {
                float r = Random.value;
                var item = r < 0.3f ? Treasure(gm, null, 1, 2) : r < 0.55f ? Weapon(gm, 2, 4)
                         : r < 0.75f ? Book(gm, 1, 2) : MonsterLoot.Pick(gm, 1, 3); // 가짜 몬스터 전리품
                item.fake = true;
                Seller(c, item, 0.4f, 0.7f, 0.6f, 0.85f, 0.15f, 0.2f);
                if (Random.value < 0.7f) c.remark = "(급처분!)";
                break;
            }

            case "용사":
            {
                if (Random.value < 0.25f) // 가끔 토벌한 괴물의 전리품을 팔러 옴 (영웅 80%, 전설 20%)
                {
                    var trophy = Random.value < 0.2f ? MonsterLoot.Pick(gm, 4, 4) : MonsterLoot.Pick(gm, 3, 3);
                    Seller(c, trophy, 0.9f, 1.2f, 0.85f, 0.95f, 0.3f, 0.25f);
                    c.remark = "(토벌 전리품)";
                    break;
                }
                if (Random.value < 0.2f) // 토벌 준비로 물약을 사 감
                {
                    int pt = Random.Range(0, 3);
                    Buyer(c, pt == 0 ? "물약" : $"{gm.potions[pt].name} 이상", i => i.recipe.type == ItemType.Potion && i.recipe.tier >= pt, 1.3f, 1.7f, 1.1f, 1.3f, 0.3f, 0.25f);
                    break;
                }
                int lv = Random.Range(3, 7);
                Buyer(c, $"무기 +{lv} 이상", i => i.recipe.type == ItemType.Weapon && i.level >= lv, 1.4f, 1.8f, 1.1f, 1.25f, 0.3f, 0.25f); // 돈 균형: 1.6~2.2배에서 내림
                break;
            }

            case "기사":
            {
                var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
                int lv = Random.Range(1, 4);
                Buyer(c, $"{w.name} +{lv} 이상", i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name && i.level >= lv, 1.0f, 1.35f, 1.05f, 1.25f, 0.2f, 0.25f); // 돈 균형: 1.1~1.5배에서 내림
                break;
            }

            case "마법사": // 특정 속성 스크롤, 마법 재료로 쓸 몬스터 전리품, 또는 특정 속성 마법북 일정 단계 이상
            {
                if (Random.value < 0.2f)
                {
                    Buyer(c, "몬스터 전리품 (고급 이상)", i => i.recipe.type == ItemType.Loot && i.recipe.tier >= 1 && !i.Contraband, 1.45f, 1.8f, 1.1f, 1.4f, 0.1f, 0.2f); // 돈 균형: 1.2~1.5배에서 올림 (장사 수입)
                    break;
                }
                if (Random.value < 0.25f)
                {
                    var s = gm.scrolls[Random.Range(0, gm.scrolls.Count)];
                    Buyer(c, s.name, i => i.recipe == s, 1.45f, 1.9f, 1.1f, 1.5f, 0.1f, 0.2f); // 돈 균형: 1.2~1.6배에서 올림
                    break;
                }
                int maxTier = BookTierFor(gm.day); // 초반엔 낮은 단계만 찾음
                var pool = gm.books.FindAll(x => x.tier <= maxTier);
                var b = pool[Random.Range(0, pool.Count)];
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
                    break;
                }
                string el = b.group;
                int tier = b.tier;
                string text = tier == 0 ? $"{el} 마법북" : tier == 2 ? b.name : $"{el} 마법북({GameManager.TierName(tier)} 이상)";
                Buyer(c, text, i => i.recipe.type == ItemType.Book && i.recipe.group == el && i.recipe.tier >= tier, 1.45f, 1.9f, 1.1f, 1.5f, 0.1f, 0.2f); // 돈 균형: 1.2~1.6배에서 올림
                break;
            }

            case "약초꾼": // 캐 온 약초를 싸게 팔거나, 약재로 쓸 흔한 몬스터 전리품(식물·벌레·야수)을 삼
            {
                if (Random.value < 0.5f)
                {
                    float r = Random.value;
                    var herb = gm.herbs[r < 0.6f ? 0 : r < 0.9f ? 1 : 2];
                    Seller(c, new Item(herb), 0.5f, 0.8f, 0.7f, 0.9f, 0.1f, 0.2f);
                    break;
                }
                Buyer(c, "약재 전리품 (식물·벌레·야수, 일반·고급)",
                      i => i.recipe.type == ItemType.Loot && i.recipe.tier <= 1 && !i.Contraband && HerbKinds.Contains(MonsterLoot.KindOf(i.recipe)),
                      1.3f, 1.7f, 1.1f, 1.4f, 0.1f, 0.2f);
                break;
            }

            case "연금술사": // 만든 물약을 팔거나, 약초·연금 재료 전리품(언데드·악마·정령·바다)을 삼
            {
                if (Random.value < 0.5f)
                {
                    float r = Random.value;
                    var potion = gm.potions[r < 0.6f ? 0 : r < 0.9f ? 1 : 2];
                    Seller(c, new Item(potion), 0.8f, 1.1f, 0.85f, 0.97f, 0.3f, 0.3f);
                    break;
                }
                if (Random.value < 0.4f)
                {
                    int tier = Random.value < 0.6f ? 0 : 1;
                    Buyer(c, tier == 0 ? "약초" : "약초 (은빛 이끼 이상)", i => i.recipe.type == ItemType.Herb && i.recipe.tier >= tier, 1.4f, 1.8f, 1.1f, 1.4f, 0.1f, 0.2f);
                    break;
                }
                Buyer(c, "연금 재료 전리품 (언데드·악마·정령·바다, 희귀까지)",
                      i => i.recipe.type == ItemType.Loot && i.recipe.tier <= 2 && !i.Contraband && AlchemyKinds.Contains(MonsterLoot.KindOf(i.recipe)),
                      1.3f, 1.8f, 1.1f, 1.4f, 0.1f, 0.2f);
                break;
            }

            case "수집가": // 귀한 몬스터 전리품, 석상, 상급 마법북, 고강화 무기를 아주 비싸게
            {
                float r = Random.value;
                if (r < 0.3f)
                    Buyer(c, "몬스터 전리품 (희귀 이상)", i => i.recipe.type == ItemType.Loot && i.recipe.tier >= 2 && !i.Contraband, 1.4f, 1.9f, 1.1f, 1.4f, 0.05f, 0.15f);
                else if (r < 0.55f)
                {
                    var statues = gm.treasures.FindAll(x => x.group == "석상");
                    var want = statues[Random.Range(0, statues.Count)];
                    Buyer(c, want.name, i => i.recipe == want, 1.5f, 2.0f, 1.1f, 1.4f, 0.05f, 0.15f);
                }
                else if (r < 0.8f)
                {
                    var tops = gm.books.FindAll(x => x.tier == 2);
                    var want = tops[Random.Range(0, tops.Count)];
                    Buyer(c, want.name, i => i.recipe == want, 1.5f, 2.0f, 1.1f, 1.4f, 0.05f, 0.15f);
                }
                else
                {
                    var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
                    int lv = Random.Range(4, 8);
                    Buyer(c, $"{w.name} +{lv} 이상", i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name && i.level >= lv, 1.5f, 2.0f, 1.1f, 1.4f, 0.05f, 0.15f);
                }
                break;
            }

            case "귀족": // 사치품이나 비싼 물건을 좋아하지만 자존심이 세서 흥정에 쉽게 떠남
                if (Random.value < 0.6f)
                    Buyer(c, "사치품", i => i.recipe.type == ItemType.Treasure && i.recipe.group == "사치품", 1.4f, 1.9f, 1.0f, 1.15f, 0.5f, 0.3f);
                else
                    Buyer(c, "값비싼 물건 (시세 50G 이상, 무기 말고)", i => i.SellPrice >= 50 && !i.Contraband && i.recipe.type != ItemType.Weapon, 1.3f, 1.8f, 1.0f, 1.15f, 0.5f, 0.3f);
                break;

            case "구두쇠 상인": // 처음엔 짜게 부르지만 흥정으로 많이 올릴 수 있음
                Buyer(c, "아무 물건 (강화 무기 말고)", i => !i.Contraband && (i.recipe.type != ItemType.Weapon || i.level == 0), 0.75f, 1.0f, 1.3f, 1.6f, 0.05f, 0.1f); // 유통 금지 물건은 암시장에서만. 강화 무기는 안 삼 (만든 무기를 끝없이 넘기는 길을 막음)
                break;

            case "정체를 숨긴 왕족": // 소박한 물건(무기, 초급 마법북)을 원함. 흥정 없이 팔면 정체를 밝히고 큰 사례
            {
                var pool = new List<ItemRecipe>(gm.weapons);
                pool.AddRange(gm.books.FindAll(x => x.tier == 0));
                pool.AddRange(gm.scrolls);
                pool.AddRange(gm.treasures.FindAll(x => x.tier == 0)); // 은 술잔, 작은 석상
                var want = pool[Random.Range(0, pool.Count)];
                Buyer(c, want.name, i => i.recipe == want, 0.8f, 1.0f, 1.1f, 1.3f, 0.2f, 0.25f);
                c.royal = true;
                break;
            }

            case "전당 손님": // 집안의 사치품(가보), 무기, 마법북을 맡기고 돈을 빌림
            {
                float r = Random.value;
                var item = r < 0.35f ? Treasure(gm, "사치품", 0, 2) : r < 0.7f ? Weapon(gm, 0, 3) : Book(gm, 0, 1);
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

            case "거지":
                c.role = CustomerRole.Beggar;
                c.beggarAsk = Random.Range(3, 8);
                break;
        }
    }

    static readonly HashSet<string> HerbKinds = new HashSet<string> { "식물·구조물", "벌레·갑각", "야수" };
    static readonly HashSet<string> AlchemyKinds = new HashSet<string> { "언데드", "악마·요괴", "요정·정령", "물·바다" };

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

    // 재료 묶음: rare면 마력석, 아니면 흔한 재료(철광석/나무/가죽) 중 하나
    static Item Materials(GameManager gm, bool rare, int min, int max)
    {
        var pool = gm.materialTypes.FindAll(m => (m.name == "마력석") == rare);
        return new Item(pool[Random.Range(0, pool.Count)]) { count = Random.Range(min, max + 1) };
    }

    static Item Weapon(GameManager gm, int minLv, int maxLv) =>
        new Item(gm.weapons[Random.Range(0, gm.weapons.Count)], Random.Range(minLv, maxLv + 1));

    // 전리품: group(석상/사치품, null이면 둘 다) 중 희귀도 minTier~maxTier
    static Item Treasure(GameManager gm, string group, int minTier, int maxTier)
    {
        var pool = gm.treasures.FindAll(t => (group == null || t.group == group) && t.tier >= minTier && t.tier <= maxTier);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    static Item Scroll(GameManager gm) => new Item(gm.scrolls[Random.Range(0, gm.scrolls.Count)]);

    // 마법북: 속성은 무작위, 단계는 minTier~maxTier
    static Item Book(GameManager gm, int minTier, int maxTier)
    {
        var pool = gm.books.FindAll(b => b.tier >= minTier && b.tier <= maxTier);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }
}
