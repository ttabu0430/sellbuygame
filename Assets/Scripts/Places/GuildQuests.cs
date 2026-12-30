using System.Collections.Generic;
using UnityEngine;

// 길드 의뢰 (접수원이 관리)
// - 게시판: 매일 새 의뢰 4개가 올라옴 (받지 않은 의뢰는 다음 날 사라짐)
// - 받은 의뢰는 3개까지. 기한 안에 물건을 가져가면 골드 + 명성
// - 기한을 넘기면 의뢰가 사라지고 신뢰 -2
// - 종류: 무기 납품(검 +2 1자루 등), 전리품 납품(일반 전리품 아무거나 4개 등), 재료 납품(철광석 15개 등)
public static class GuildQuests
{
    public const int BaseAccepted = 3, BoardSize = 4, FailTrust = -2;
    public static int MaxAccepted => BaseAccepted + GuildMaster.ExtraQuestSlots; // 길드 은 등급부터 +1

    public enum Kind { Weapon, Loot, Material }

    [System.Serializable]
    public class Quest
    {
        public Kind kind;
        public string target;   // 무기 이름 / 재료 이름 (전리품은 비움)
        public int tier;        // 전리품 등급 (0 일반, 1 고급)
        public int minLevel;    // 무기 최소 강화 단계
        public int count;
        public int dueDay;      // 이 날 밤까지 납품
        public int reward, fame;
        public bool accepted;
        public bool special;    // 길드장 특별 의뢰 (받을 수 있는 개수에 안 셈)

        public string Title => kind switch
        {
            Kind.Weapon => $"{target}{(minLevel > 0 ? $" +{minLevel} 이상" : "")} {count}{(target == "방패" || target == "화살통" ? "개" : "자루")}",
            Kind.Loot => $"{MonsterLoot.TierNames[tier]} 전리품 아무거나 {count}개",
            _ => $"{target} {count}개",
        };
    }

    // 하루에 한 번 게시판을 새로 채움 (접수원 창을 열 때)
    public static void RefreshBoard(GameManager gm)
    {
        if (gm.questsDay == gm.day) return;
        gm.questsDay = gm.day;
        gm.quests.RemoveAll(q => !q.accepted);
        for (int i = 0; i < BoardSize; i++) gm.quests.Add(Make(gm));
    }

    static Quest Make(GameManager gm)
    {
        float r = Random.value;
        var q = new Quest { dueDay = gm.day + Random.Range(3, 7) };
        if (r < 0.4f || gm.loot.Count == 0 || gm.materialTypes.Count == 0) // 전리품·재료가 없으면 무기 의뢰만 (없는 물건 의뢰가 나오지 않게)
        {
            // 무기: 날이 갈수록 높은 단계를 찾음 (처음 2주는 +2까지)
            var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
            int maxLevel = gm.day < 15 ? 2 : gm.day < 40 ? 4 : 5;
            q.kind = Kind.Weapon; q.target = w.name;
            q.minLevel = Random.Range(0, maxLevel + 1);
            q.count = q.minLevel >= 3 ? 1 : Random.Range(1, 3);
            q.reward = Round5(w.sellPrice * (1 + q.minLevel * q.minLevel) * q.count * 1.1f); // 강화 비용을 빼면 손님에게 파는 것보다 조금 나은 정도
            q.fame = 1 + q.minLevel / 2;
        }
        else if (r < 0.75f)
        {
            // 전리품: 흔한 것(일반 70%, 고급 30%)을 몇 개 모아 오기. 유통 금지는 안 받음
            q.kind = Kind.Loot;
            q.tier = Random.value < 0.7f ? 0 : 1;
            q.count = q.tier == 0 ? Random.Range(3, 6) : Random.Range(2, 4);
            int each = q.tier == 0 ? 12 : 36; // 등급 평균 시세의 약 1.2배
            q.reward = Round5(each * q.count);
            q.fame = 1;
        }
        else
        {
            // 재료
            var m = gm.materialTypes[Random.Range(0, gm.materialTypes.Count)];
            q.kind = Kind.Material; q.target = m.name;
            q.count = m.sellPrice >= 10 ? Random.Range(2, 6) : Random.Range(8, 21);
            q.reward = Round5(m.sellPrice * q.count * 1.0f); // 시세 그대로 (상점 묶음은 80%라 사서 넘기면 조금만 남음)
            q.fame = 1;
        }
        return q;
    }

    static int Round5(float v) => Mathf.Max(5, Mathf.RoundToInt(v / 5f) * 5);

    // 납품에 쓸 물건 (가방에서 고름. 싼 것부터)
    public static List<Item> Matching(GameManager gm, Quest q)
    {
        List<Item> list = q.kind switch
        {
            Kind.Weapon => gm.bag.FindAll(i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == q.target && i.level >= q.minLevel),
            Kind.Loot => gm.bag.FindAll(i => i.recipe.type == ItemType.Loot && i.recipe.tier == q.tier && !i.Contraband),
            _ => new List<Item>(),
        };
        list.Sort((a, b) => a.SellPrice.CompareTo(b.SellPrice));
        return list;
    }

    public static int Have(GameManager gm, Quest q) =>
        q.kind == Kind.Material ? gm.Stock(q.target) : Matching(gm, q).Count;

    public static bool CanDeliver(GameManager gm, Quest q) => Have(gm, q) >= q.count;

    // 납품. 가짜가 섞여 있으면 보상 없이 물건만 잃고 신뢰가 내려감 (팔기 전에는 가짜인지 알 수 없음)
    public static string Deliver(GameManager gm, Quest q, out bool good)
    {
        good = false;
        if (!CanDeliver(gm, q)) return "물건이 모자라요";
        bool fake = false;
        int cost = 0; // 넘긴 물건에 들인 돈 (재료는 시세로 침)
        if (q.kind == Kind.Material) { gm.AddStock(q.target, -q.count); cost = gm.MaterialPrice(q.target) * q.count; }
        else
        {
            var items = Matching(gm, q).GetRange(0, q.count);
            foreach (var it in items) { if (it.fake) fake = true; cost = GameManager.AddCost(cost, it.cost); gm.RemoveItem(it); }
        }
        gm.quests.Remove(q);
        if (fake)
        {
            Reputation.Add(Reputation.Kind.Trust, FailTrust, "길드에 가짜를 납품했어요");
            return "\"...이 중에 가짜가 있네요. 이번 의뢰는 없던 걸로 할게요.\"";
        }
        int pay = GuildMaster.Reward(q); // 길드 금 등급부터 보너스
        gm.gold += pay;
        gm.RecordSale(pay, cost);
        gm.guildDone++;
        Reputation.Add(Reputation.Kind.Fame, q.fame, q.special ? "길드장의 특별 의뢰를 끝냈어요" : "길드 의뢰를 끝냈어요");
        good = true;
        string msg = $"\"수고하셨어요!\" 보상 +{Money.T(pay)}" + gm.RecordDeal($"길드 의뢰: {q.Title}", cost, pay, q.kind == Kind.Material);
        if (GuildMaster.CanPromote(gm)) msg += " · 길드장에게 가 보세요 (승급)";
        return msg;
    }

    // 아침마다: 기한이 지난 받은 의뢰는 실패
    public static void OnMorning(GameManager gm)
    {
        int failed = gm.quests.RemoveAll(q => q.accepted && !q.special && gm.day > q.dueDay);
        if (failed > 0) Reputation.Add(Reputation.Kind.Trust, FailTrust * failed, $"길드 의뢰 {failed}개를 기한 안에 못 끝냈어요");
        if (gm.quests.RemoveAll(q => q.special && gm.day > q.dueDay) > 0)
            Reputation.Add(Reputation.Kind.Trust, GuildMaster.SpecialFailTrust, "길드장의 특별 의뢰를 못 끝냈어요");
    }
}
