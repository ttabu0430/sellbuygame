using UnityEngine;

// 새 게임에서 하나 고르는 특성 (TitleScreen). GameManager.trait에 있고 저장됨. 특성이 생기기 전 기록은 None
// 모두 좋은 점과 나쁜 점이 하나씩. 숫자는 자동 장사로 재서 특성이 없는 장사보다 많이 벌지 않게 맞춤
public enum Trait { None, Forger, Eye, Tongue, Ears, Repair } // 저장 번호라 순서를 바꾸지 않기 (새 특성은 뒤에)

public static class Traits
{
    public static readonly (Trait id, string name, string good, string bad, string fit)[] All =
    {
        (Trait.Forger, "뒷골목 출신", "검에 새긴 이름을 고쳐 새길 줄 알고,\n도적이 장물을 들고 자주 와요.", "경비병도 자주 오고,\n마을 사람들이 덜 믿어요.", "위험한 장사가 좋다면"),
        (Trait.Eye, "정직한 감정사", "조수에게 감정을 하루 3번 부탁하고,\n믿음을 얻고 시작해요.", "바가지를 씌우거나 속이다 들키면\n신뢰를 두 배로 잃어요.", "깨끗한 장사가 좋다면"),
        (Trait.Tongue, "흥정꾼", "값을 세게 불러도\n손님이 훨씬 덜 떠나요.", "물건의 시세가 안 보여요.\n값을 외워서 장사해야 해요.", "값을 잘 아는 사람에게"),
        (Trait.Ears, "마당발", "창밖의 소문이 더 많이 들리고,\n아는 얼굴이 하루에 둘까지 와요.", "인사가 길어서\n하루에 받는 손님이 줄어요.", "사람과 이야기가 좋다면"),
        (Trait.Repair, "수선공", "하루에 한 번, 상태가 나쁜 물건을\n고칠 수 있어요. (오른쪽 클릭)", "조수에게 감정을\n하루 1번만 부탁할 수 있어요.", "헌 물건을 살려 팔고 싶다면"),
    };
    public static bool Has(Trait t) => GameManager.Instance != null && GameManager.Instance.trait == t;
    public static string Name(Trait t) => System.Array.Find(All, d => d.id == t).name ?? "";

    // 새 게임을 만들 때 (SaveSystem.Load)
    public static void Start(GameManager gm, Trait t)
    {
        gm.trait = t;
        gm.fakes.canEngrave = t == Trait.Forger;
        if (t == Trait.Forger) { gm.trust = 15; gm.shady = 10; }
        if (t == Trait.Eye) gm.trust = 45;
    }

    // 흥정꾼은 시세를 모름
    public static string Price(int silver) => Has(Trait.Tongue) ? "?" : Money.T(silver);

    // ── 수선공 ── 하루 한 번 나쁨 → 보통. 음식과 재료는 못 고침. 가품은 고쳐도 가품
    public const int RepairMinutes = 60;
    const float RepairCost = 0.3f; // 멀쩡한 물건 값의 이만큼
    public static bool CanRepair(Item i) => Has(Trait.Repair) && i != null && i.quality < 0 && !i.qualityHidden && i.recipe.group != "음식" && i.recipe.group != "재료";
    public static int CostOf(Item i) => Mathf.Max(1, Mathf.RoundToInt(i.recipe.sellPrice * RepairCost));
    public static void Repair(Item i, GameManager gm)
    {
        int cost = CostOf(i);
        if (!CanRepair(i)) return;
        if (gm.repairDay == gm.day) { gm.ShowMessage("오늘은 이미 하나 고쳤어요. 손이 아파요"); return; }
        if (gm.gold < cost) { gm.ShowMessage("돈이 부족해요"); return; }
        if (!gm.SpendTime(RepairMinutes)) return;
        gm.gold -= cost; gm.repairDay = gm.day;
        if (i.cost >= 0) i.cost += cost;
        i.quality = 0; i.mark = null; i.inner = false;
        gm.ShowMessage($"{Josa.Eul(i.Name)} 말끔하게 고쳤어요! -{Money.T(cost)}", 4f);
    }
}
