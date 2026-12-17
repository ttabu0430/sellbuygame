using System.Collections.Generic;
using UnityEngine;

// 몬스터 전리품 (MonsterLootData의 423종 → 아이템 설계도)
// - 등급: 0 일반, 1 고급, 2 희귀, 3 영웅, 4 전설
// - 값·크기·모양·색은 이름으로 정해짐 (매번 같음)
// - 얻는 곳: 일반·고급·희귀는 손님이 팔러 옴, 영웅은 경매장, 전설은 경매장 + 가끔 용사가 팔러 옴
// - 불길한 물건 22개는 유통 금지: 암시장에서 사고팔고, 도적이 가끔 싸게 가져옴. 일반 손님은 안 삼. 경비병에게 걸리면 압수 + 큰 벌금
public static class MonsterLoot
{
    public static readonly string[] TierNames = { "일반", "고급", "희귀", "영웅", "전설" };

    // 유통 금지 (불길한 물건)
    public static readonly HashSet<string> Contraband = new HashSet<string>
    {
        // 고급
        "저주받은 인형", "사교 경전", "역병 고름", "마녀의 손톱",
        // 희귀
        "응고된 마혈", "그림자 정수", "이단 성배", "꿰맨 살가죽", "밴시의 눈물", "저승 사슬", "아스왕의 혀", "호문쿨루스 플라스크", "저주 지팡이",
        // 영웅
        "사령 마도서", "뱀파이어의 눈물", "피 성배", "저주받은 금화", "흡혈 검 조각",
        // 전설
        "피로 쓴 계약서", "영혼 그릇", "사신의 낫 조각", "바포메트 뿔",
    };

    static readonly Vector2Int[] PriceRange = { new(6, 14), new(18, 40), new(45, 100), new(130, 300), new(450, 1000) };
    static readonly Vector2Int[][] Sizes =
    {
        new[] { new Vector2Int(1, 1), new Vector2Int(1, 1), new Vector2Int(1, 1), new Vector2Int(1, 2) },
        new[] { new Vector2Int(1, 1), new Vector2Int(1, 2), new Vector2Int(1, 2), new Vector2Int(2, 2) },
        new[] { new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(2, 2), new Vector2Int(1, 3) },
        new[] { new Vector2Int(2, 2), new Vector2Int(2, 2), new Vector2Int(2, 3), new Vector2Int(1, 3) },
        new[] { new Vector2Int(2, 2), new Vector2Int(2, 3), new Vector2Int(3, 3), new Vector2Int(2, 3) },
    };
    static readonly Color[] TierColors =
    {
        new Color(0.6f, 0.55f, 0.45f), new Color(0.4f, 0.75f, 0.4f), new Color(0.35f, 0.55f, 0.95f),
        new Color(0.7f, 0.4f, 0.9f), new Color(1f, 0.8f, 0.25f),
    };
    static readonly PrimitiveType[] Shapes = { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder };

    // 이름으로 정해지는 수 (실행할 때마다 같음)
    static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (char ch in s) { h ^= ch; h *= 16777619; }
        return h;
    }

    public static List<ItemRecipe> Make()
    {
        var list = new List<ItemRecipe>();
        for (int tier = 0; tier < MonsterLootData.Tiers.Length; tier++)
        {
            foreach (var (loot, monster, kind) in MonsterLootData.Tiers[tier])
            {
                uint h = Hash(loot);
                bool banned = Contraband.Contains(loot);
                var pr = PriceRange[tier];
                int price = pr.x + (int)(h % (uint)(pr.y - pr.x + 1));
                if (banned) price = Mathf.RoundToInt(price * 1.5f); // 위험한 만큼 비쌈
                if (price >= 45) price = Mathf.RoundToInt(price / 5f) * 5;
                var size = Sizes[tier][(h >> 8) % 4];
                var color = banned ? new Color(0.35f, 0.05f, 0.08f)
                                   : Color.Lerp(TierColors[tier], new Color(((h >> 4) & 255) / 255f, ((h >> 12) & 255) / 255f, ((h >> 20) & 255) / 255f), 0.25f);
                float s = 0.07f + 0.03f * Mathf.Max(size.x, size.y); // 진열대·모루 위 모양 크기 (0.10 ~ 0.16)
                list.Add(new ItemRecipe
                {
                    name = loot,
                    type = ItemType.Loot,
                    group = monster, // 어느 몬스터에게서 나왔나
                    tier = tier,
                    sellPrice = price,
                    size = size,
                    shape = Shapes[(h >> 16) % 4],
                    color = color,
                    modelScale = new Vector3(s, s * (size.y >= size.x ? 1.2f : 0.8f), s),
                    contraband = banned,
                });
            }
        }
        return list;
    }

    // 전리품의 몬스터 분류 (야수, 언데드, 식물·구조물 …). 전리품이 아니면 null
    static Dictionary<string, string> kinds;
    public static string KindOf(ItemRecipe r)
    {
        if (r == null || r.type != ItemType.Loot) return null;
        if (kinds == null)
        {
            kinds = new Dictionary<string, string>();
            foreach (var tier in MonsterLootData.Tiers) foreach (var (loot, _, kind) in tier) kinds[loot] = kind;
        }
        return kinds.TryGetValue(r.name, out var k) ? k : null;
    }

    // 등급의 전리품 하나 (유통 금지는 기본으로 뺌)
    public static Item Pick(GameManager gm, int minTier, int maxTier, bool contraband = false)
    {
        var pool = gm.loot.FindAll(r => r.tier >= minTier && r.tier <= maxTier && r.contraband == contraband);
        return pool.Count == 0 ? null : new Item(pool[Random.Range(0, pool.Count)]);
    }
}
