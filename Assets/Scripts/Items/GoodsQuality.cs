using System.Collections.Generic;
using UnityEngine;

// 음식·음료·재료·무기의 상태: 나쁨(-1) / 보통(0) / 좋음(+1). 상태에 따라 시세가 달라짐 (Item.SellPrice)
//  - 손님이 팔러 온 물건은 돌려 보며 흔적을 찾거나 조수에게 감정을 부탁하기 전에는 상태를 모름 (Item.qualityHidden). 사고 나면 드러남
//  - 손님도 상태를 알 수도, 모를 수도 있음 (Item.ownerKnows): 알면 그만큼 값을 올리거나 내려 부르고, 모르면 보통 물건 값으로 부름
//  - 살펴보기: 물건을 들고 돌려서 뒤나 밑의 흔적이 눈앞에 오면 알아냄 (TradePanel.Look). 앞에서는 셋 다 똑같이 보임
//  - 무기는 앞에서도 흔적이 보임. 살펴보기로 눈앞에 들어 보면 확실히 앎. 흔적의 종류와 근거(글)는 WeaponLooks
//  - 근거(글)는 물건마다 아래 표에 있음. 새 음식·재료를 넣으면 여기에도 한 줄 넣을 것 (없으면 상태가 안 붙음)
public static class GoodsQuality
{
    public const float GoodChance = 0.25f, BadChance = 0.25f; // 나머지는 보통
    public const float GoodMul = 1.5f, BadMul = 0.5f;         // 시세 배율
    public const float OwnerKnowsChance = 0.5f;               // 손님이 상태를 아는 확률
    public const int FromDay = 2;                             // 첫날 튜토리얼 손님은 보통 물건만

    // 근거: 보통 / 좋음 / 나쁨. 좋음·나쁨은 모델의 뒤나 밑에 붙은 흔적과 짝이 맞아야 함 (Resources/Items의 <이름>Good, <이름>Bad)
    static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "호밀빵", new[] { "평범한 호밀빵이에요", "밑면이 노릇하게 잘 구워졌어요", "밑에 푸른 곰팡이가 피었어요" } },
        { "달걀", new[] { "흔히 보는 달걀이에요", "둥지 밑에 닭 털이 붙어 있어요. 갓 낳은 신선한 알이에요", "뒤쪽 알에 금이 가 있어요" } },
        { "사과", new[] { "시장에서 흔히 보는 사과예요", "뒤쪽에 이슬이 맺혀 있어요. 오늘 아침에 딴 거예요", "뒤쪽을 벌레가 파먹었어요" } },
        { "치즈 조각", new[] { "평범한 치즈예요", "밑에 치즈 장인의 도장이 찍혀 있어요", "밑에 푸른 곰팡이가 피었어요" } },
        { "치즈 덩이", new[] { "평범한 치즈 덩이예요", "뒤쪽에 하얀 결정이 맺혔어요. 오래 잘 숙성됐어요", "뒤쪽에 검은 곰팡이가 피었어요" } },
        { "말린 생선", new[] { "평범한 말린 생선이에요", "배에 굵은 소금이 고루 배어 있어요", "배를 좀벌레가 갉아 먹었어요" } },
        { "말린 고기", new[] { "평범한 육포예요", "밑에 향신료가 고루 박혀 있어요", "밑에 허연 곰팡이가 피었어요" } },
        { "훈제 고기", new[] { "평범한 훈제 고기예요", "뒤쪽에 참나무 잎이 붙어 있어요. 참나무로 훈제했어요", "뒤쪽이 초록빛으로 상해서 파리가 꼬여요" } },
        { "우유", new[] { "평범한 우유예요", "병 뒤로 진한 크림이 흘러 있어요. 오늘 아침에 짠 우유예요", "바닥에 덩어리가 엉겨 있어요. 상한 우유예요" } },
        { "사과주", new[] { "흔한 맛의 사과주예요", "뒤쪽에 고운 거품이 올라와요. 잘 익었어요", "뒤쪽에 곰팡이가 둥둥 떠 있어요" } },
        { "럼주", new[] { "선원들이 흔히 마시는 럼이에요", "병목 뒤까지 밀랍으로 단단히 봉해져 있어요", "병 뒤에 금이 가서 술이 새고 있어요" } },
        { "보드카", new[] { "평범한 보드카예요", "병 뒤에 성에가 꼈어요. 아주 맑고 독한 술이에요", "바닥에 찌꺼기가 가라앉아 있어요" } },
        { "와인", new[] { "평범한 와인이에요", "병 뒤에 거미줄이 쳐 있어요. 오래 잘 숙성됐어요", "바닥에 침전물이 가라앉아 있어요" } },
        { "고급 와인", new[] { "평범한 고급 와인이에요", "굽 밑에 양조장의 밀랍 봉인이 있어요", "마개가 새서 병 뒤로 술이 흘러내렸어요" } },
        { "소금", new[] { "흔히 쓰는 소금이에요", "뒤쪽에 크고 맑은 결정이 섞여 있어요", "뒤쪽에 모래가 섞여 있어요" } },
        { "소금 주머니", new[] { "흔한 소금 한 주머니예요", "자루 뒤에 하얀 소금 결정이 맺혔어요. 바싹 마른 좋은 소금이에요", "자루 뒤가 젖어서 소금이 녹고 있어요" } },
        { "밀가루", new[] { "보통 밀가루예요", "자루 뒤로 눈처럼 고운 가루가 묻어나요", "자루 뒤에 바구미가 기어다녀요" } },
        { "버터", new[] { "평범한 버터예요", "뒤쪽에 토끼풀이 붙어 있어요. 풀 먹인 소의 버터예요", "뒤쪽에 곰팡이가 피었어요" } },
        { "후추", new[] { "보통 후추예요", "종이 밑에 굵은 통후추가 붙어 있어요. 갓 빻은 후추예요", "종이 밑에 회색 재가 묻어 있어요. 재를 섞은 후추예요" } },
        { "후추통", new[] { "평범한 후추통이에요", "밑에 통후추가 꽉 들어찬 게 보여요", "밑이 갈라져서 후추가 새고 있어요" } },
        { "설탕", new[] { "보통 설탕이에요", "뒤쪽에 맑은 설탕 결정이 반짝여요", "뒤쪽에 개미가 꼬여 있어요" } },
        { "꿀", new[] { "평범한 들꽃 꿀이에요", "단지 밑에 벌집 조각이 붙어 있어요. 갓 뜬 꿀이에요", "단지 뒤에 파리가 붙어 있어요" } },
    };

    // 물에 넣어 볼 수 있는 물건 (WaterTest). 좋거나 나쁜 것의 InnerChance는 겉에 흔적이 없어서 물에 넣어야만 앎 (Item.inner)
    public const float InnerChance = 0.5f;
    public const int WaterMinutes = 10; // 한 번 넣어 보는 데 드는 시간
    static readonly Dictionary<string, string[]> Water = new Dictionary<string, string[]>
    {
        { "달걀", new[] { "물에 넣으니 가라앉지만 한쪽 끝이 들려요. 며칠 된 알이에요", "물에 넣으니 바로 가라앉아 누워요. 갓 낳은 신선한 알이에요", "물에 넣으니 둥둥 떠요. 속이 상한 알이에요" } },
        { "후추", new[] { "물에 넣으니 알갱이는 멀쩡하고 먼지가 조금 떠요", "물에 넣어도 알갱이가 멀쩡하고 물이 맑아요. 진짜 좋은 후추예요", "물에 넣으니 부서져서 물이 흐려져요. 가짜를 섞은 후추예요" } },
    };
    public static bool InWater(ItemRecipe r) => Has(r) && Water.ContainsKey(r.name);

    public static bool Has(ItemRecipe r) => r.type == ItemType.Weapon ? WeaponLooks.Has(r.name) : r.type == ItemType.Goods && Table.ContainsKey(r.name);
    public static float Mul(int quality) => quality > 0 ? GoodMul : quality < 0 ? BadMul : 1f;

    // 이 물건의 근거 한 줄
    public static string Clue(Item i) => i.recipe.type == ItemType.Weapon ? WeaponLooks.Clue(i) : (i.inner ? Water : Table).TryGetValue(i.recipe.name, out var c) ? c[i.quality > 0 ? 1 : i.quality < 0 ? 2 : 0] : "";

    // 흔적이 붙은 모델 이름 뒤에 붙는 말
    public static string ModelTag(Item i) => i.inner ? "" : i.quality > 0 ? "Good" : i.quality < 0 ? "Bad" : "";

    // 팔러 온 손님의 물건에 상태를 정하고, 손님이 상태를 알면 부르는 값에도 반영
    public static void Roll(Item i, ref int ask, ref int min, GameManager gm)
    {
        if (gm.day < FromDay || !Has(i.recipe)) return;
        float r = Random.value;
        i.quality = r < GoodChance ? 1 : r < GoodChance + BadChance ? -1 : 0;
        if (i.recipe.type == ItemType.Weapon) WeaponLooks.SetTrace(i, i.quality); // 생김새와 흔적도 여기서 정해짐
        i.inner = i.quality != 0 && InWater(i.recipe) && Random.value < InnerChance;
        i.qualityHidden = true;
        i.ownerKnows = Random.value < OwnerKnowsChance;
        if (!i.ownerKnows) return;
        ask = Mathf.Max(1, Mathf.RoundToInt(ask * Mul(i.quality)));
        min = Mathf.Max(1, Mathf.RoundToInt(min * Mul(i.quality)));
    }

    // 상태를 알아냈을 때 보여 줄 글: 근거 + 시세 변화 + 손님이 아는지
    public static string Found(Item i)
    {
        string from = Money.T(i.recipe.sellPrice), to = Money.T(i.SellPrice);
        if (i.quality > 0) return $"{Clue(i)}\n<color=#9f9><b>상태가 좋아요</b></color> (시세 {from} → {to})\n"
            + (i.ownerKnows ? "손님도 알고 값을 매겼어요" : "손님은 모르는 눈치예요. 싸게 살 기회예요!");
        if (i.quality < 0) return $"{Clue(i)}\n<color=#f99><b>상태가 나빠요</b></color> (시세 {from} → {to})\n"
            + (i.ownerKnows ? "손님도 알고 값을 낮춰 불렀어요" : "손님은 몰랐나 봐요. 이걸 짚으면 값을 더 깎을 수 있어요");
        return $"{Clue(i)}\n상태는 보통이에요 (시세 {from} 그대로)";
    }
}
