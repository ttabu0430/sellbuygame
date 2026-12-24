using System.Collections.Generic;
using UnityEngine;

// 길드 해체 장인: 지금은 빈 자리 (Idle). 예전엔 일반·고급 몬스터 전리품을 분해해 재료로 바꿔 줬음
// - 나오는 재료는 몬스터 분류로 정해짐 (야수 → 가죽, 식물 → 나무, 요정·악마 → 마력석 ...)
// - 개수: 일반 2개, 고급 5개 (마력석은 일반 1개, 고급 2개)
// - 수수료: 일반 2 G, 고급 5 G. 한 번에 10분
// - 유통 금지 물건은 안 받음. 가짜는 분해해 봐야 아무것도 안 나옴 (수수료는 냄)
public class GuildDismantler : PanelStation
{
    public override string Title => "모험가 길드 · 해체 장인";
    public override string GetPrompt() => "[E] 해체 장인에게 말 걸기";

    public const int Minutes = 10;
    static readonly int[] Fee = { 2, 5 };
    static int FeeOf(int tier) => Mathf.Max(1, Mathf.RoundToInt(Fee[tier] * GuildMaster.FeeMul)); // 길드 은 등급부터 반값
    static readonly int[] Amount = { 2, 5 }, MagicAmount = { 1, 2 };

    // 몬스터 분류 → 재료
    static readonly Dictionary<string, string> KindToMaterial = new Dictionary<string, string>
    {
        { "야수", "가죽" }, { "하늘", "가죽" }, { "파충류·용", "가죽" }, { "물·바다", "가죽" },
        { "식물·구조물", "나무" },
        { "인간형·거인", "철광석" }, { "벌레·갑각", "철광석" },
        { "언데드", "마력석" }, { "요정·정령", "마력석" }, { "악마·요괴", "마력석" }, // 언데드(해골 지팡이): 분해할 수 있는 것 중 마력석이 나오는 유일한 전리품
    };

    static Dictionary<string, string> lootKind; // 전리품 이름 → 몬스터 분류
    static string KindOf(string loot)
    {
        if (lootKind == null)
        {
            lootKind = new Dictionary<string, string>();
            foreach (var tier in MonsterLootData.Tiers)
                foreach (var (name, _, kind) in tier) lootKind[name] = kind;
        }
        return lootKind.TryGetValue(loot, out var k) ? k : "";
    }

    public static bool CanTake(Item i) => i.recipe.type == ItemType.Loot && i.recipe.tier <= 1 && !i.Contraband;

    // 분해하면 나오는 재료와 개수
    public static (string material, int count) Yield(Item i)
    {
        string mat = KindToMaterial.TryGetValue(KindOf(i.recipe.name), out var m) ? m : "철광석";
        int t = i.recipe.tier;
        return (mat, mat == "마력석" ? MagicAmount[t] : Amount[t]);
    }

    Vector2 scroll;

    // 빈 자리: 몬스터 전리품과 재료가 없어져 할 일이 없음 (역할은 나중에 정함). 아래 분해 코드는 그대로 남겨 둠
    public const bool Idle = true;

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        if (Idle) { GUI.Label(new Rect(x, y, w, 80), "<i>\"지금은 할 일이 없어요. 나중에 다시 와 보게.\"</i>", Label(18)); return; }
        GUI.Label(new Rect(x, y, w, 50),
            $"<i>\"가죽이든 뼈든, 쓸 만한 건 다 발라내 주지.\"</i>\n<size=16>일반·고급 전리품만 · 수수료 일반 {Money.T(FeeOf(0))}, 고급 {Money.T(FeeOf(1))} · 한 번에 {Minutes}분</size>", Label(18));
        y += 60;

        var mine = gm.bag.FindAll(CanTake);
        if (mine.Count == 0)
        {
            GUI.Label(new Rect(x, y, w, 80), "맡길 전리품이 없어요.\n<size=15>일반·고급 몬스터 전리품을 가져오면 재료로 바꿔 줘요. 유통 금지 물건은 안 받아요.</size>", Label(17));
            return;
        }

        // 모두 분해: 일반 전리품 전부
        var commons = mine.FindAll(i => i.recipe.tier == 0);
        GUI.enabled = commons.Count > 0;
        if (GUI.Button(new Rect(x + w - 260, y - 4, 240, 40), $"일반 모두 분해 ({commons.Count}개)", Button(17)))
            DismantleAll(commons);
        GUI.enabled = true;
        y += 44;

        float rowH = 58;
        var view = new Rect(x, y, w, 340);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20, mine.Count * (rowH + 6)));
        float ry = 0;
        foreach (var it in mine)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(0, ry, w - 20, rowH), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var (mat, n) = Yield(it);
            GUI.Label(new Rect(8, ry + 4, w - 220, 50),
                $"{it.Name} <size=14>({MonsterLoot.TierNames[it.recipe.tier]})</size>\n<size=14>→ {mat} ×{n} · 수수료 {Money.T(FeeOf(it.recipe.tier))} · 시세 {Money.T(it.SellPrice)}</size>", Label(16));
            GUI.enabled = gm.gold >= FeeOf(it.recipe.tier);
            if (GUI.Button(new Rect(w - 170, ry + 9, 140, 40), "분해", Button(18))) { Dismantle(it); GUI.enabled = true; break; }
            GUI.enabled = true;
            ry += rowH + 6;
        }
        GUI.EndScrollView();
    }

    // 하나 분해. 성공하면 재료 이름과 개수, 못 하면 null
    bool DismantleOne(Item it, Dictionary<string, int> got, out string why)
    {
        var gm = GameManager.Instance;
        int fee = FeeOf(it.recipe.tier);
        why = null;
        if (gm.gold < fee) { why = "돈이 모자라요"; return false; }
        if (!gm.SpendTime(Minutes)) { why = "밤 12시가 넘어요. 오늘은 그만하고 자야 해요"; return false; }
        gm.gold -= fee;
        gm.RemoveItem(it);
        if (it.fake) return true; // 가짜는 아무것도 안 나옴
        var (mat, n) = Yield(it);
        gm.AddStock(mat, n);
        got[mat] = (got.TryGetValue(mat, out var c) ? c : 0) + n;
        return true;
    }

    public void Dismantle(Item it)
    {
        var got = new Dictionary<string, int>();
        if (!DismantleOne(it, got, out string why)) { Note(why, false); return; }
        if (got.Count == 0) Note($"\"...이건 속이 텅 비었는데? 가짜야.\" {it.recipe.name}에서 아무것도 안 나왔어요", false);
        else Note($"{it.recipe.name} 분해 → {Summary(got)}", true);
    }

    public void DismantleAll(List<Item> items)
    {
        var got = new Dictionary<string, int>();
        int done = 0, fakes = 0;
        string why = null;
        foreach (var it in items)
        {
            if (!DismantleOne(it, got, out why)) break;
            done++;
            if (it.fake) fakes++;
        }
        if (done == 0) { Note(why, false); return; }
        string msg = $"{done}개 분해 → {(got.Count > 0 ? Summary(got) : "아무것도 안 나옴")}";
        if (fakes > 0) msg += $" (가짜 {fakes}개는 빈손)";
        if (why != null) msg += $" · {why}";
        Note(msg, fakes == 0 && why == null);
    }

    static string Summary(Dictionary<string, int> got)
    {
        var parts = new List<string>();
        foreach (var kv in got) parts.Add($"{kv.Key} +{kv.Value}");
        return string.Join(", ", parts);
    }
}
