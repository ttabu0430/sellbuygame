using System.Collections.Generic;
using UnityEngine;

// 길드 원정대장: 후원금을 내고 원정대를 보냄 (한 번에 1팀)
// - 가까운 숲 / 먼 동굴 / 위험한 던전. 멀수록 비싸고 오래 걸리고 실패가 많지만 좋은 전리품
// - 돌아오는 날 아침에 알림 → 길드에 와서 받음 (가방 자리가 없으면 남은 건 맡겨 둠)
// - 실패하면 후원금은 잃고, 절반쯤은 일반 전리품 한두 개를 건져 옴
// - 유통 금지 물건은 안 나옴
public class GuildExpeditionLeader : PanelStation
{
    public override string Title => "모험가 길드 · 원정대장";
    public override string GetPrompt() => "[E] 원정대장과 원정 이야기";

    public class Route
    {
        public string name, desc;
        public int cost, minDays, maxDays, success; // 돌아오는 날은 minDays~maxDays 중 무작위. success: 성공 확률 (%)
        public string DaysText => $"{minDays}~{maxDays}일";
        public (int tier, int min, int max)[] haul; // 성공하면 가져오는 것
        public int bonusTier, bonusChance;          // 가끔 더 좋은 것 하나 (%)
    }

    public static readonly Route[] Routes =
    {
        new Route { name = "가까운 숲", desc = "늑대와 멧돼지가 사는 숲", cost = 50, minDays = 1, maxDays = 3, success = 80,
                    haul = new[] { (0, 3, 4), (1, 1, 2) }, bonusTier = 2, bonusChance = 10 },
        new Route { name = "먼 동굴", desc = "거미와 골렘이 사는 깊은 동굴", cost = 150, minDays = 2, maxDays = 4, success = 65,
                    haul = new[] { (1, 2, 3), (2, 2, 2) }, bonusTier = 3, bonusChance = 20 },
        new Route { name = "위험한 던전", desc = "살아 돌아온 사람이 드문 던전", cost = 400, minDays = 4, maxDays = 7, success = 50,
                    haul = new[] { (2, 3, 3), (3, 2, 3) }, bonusTier = 4, bonusChance = 20 },
    };

    // 저장되는 원정 상태 (GameManager.expedition)
    [System.Serializable]
    public class State
    {
        public bool active;       // 원정 중이거나 돌아와서 받기를 기다림 (기본 false: 옛 기록도 안전)
        public int route;
        public int sentDay, returnDay; // 돌아오는 날은 보낼 때 정해지지만 플레이어에게는 안 보여 줌
        public bool returned, success;
        public List<string> loot = new List<string>(); // 돌아와서 아직 안 받은 전리품 이름
        public int paid = -1, costEach = -1; // 보낼 때 낸 돈, 전리품 하나에 든 돈 (낸 돈 ÷ 전리품 수. 옛 기록은 -1 → 시세로 침)
        public bool Busy => active;
    }

    public static void Send(GameManager gm, int index)
    {
        var r = Routes[index];
        gm.gold -= r.cost;
        gm.expedition = new State { active = true, route = index, paid = r.cost, sentDay = gm.day, returnDay = gm.day + Random.Range(r.minDays, r.maxDays + 1) };
    }

    // 아침마다: 돌아올 날이면 결과를 정함
    public static void OnMorning(GameManager gm)
    {
        var e = gm.expedition;
        if (e == null || !e.Busy || e.returned || gm.day < e.returnDay) return;
        var r = Routes[e.route];
        e.returned = true;
        e.success = Random.Range(0, 100) < r.success + GuildMaster.ExpeditionBonus; // 길드 금 등급부터 +10%
        e.loot.Clear();
        if (e.success)
        {
            foreach (var (tier, min, max) in r.haul)
                for (int n = Random.Range(min, max + 1); n > 0; n--) AddLoot(gm, e, tier);
            if (Random.Range(0, 100) < r.bonusChance) AddLoot(gm, e, r.bonusTier);
            gm.ShowMessage($"원정대가 {r.name}에서 돌아왔어요! 길드에서 전리품을 받으세요", 4f);
        }
        else
        {
            if (Random.value < 0.5f)
                for (int n = Random.Range(1, 3); n > 0; n--) AddLoot(gm, e, 0);
            gm.ShowMessage($"원정대가 {r.name}에서 쫓겨 돌아왔어요... 길드에 들러 보세요", 4f);
        }
        e.costEach = e.paid >= 0 && e.loot.Count > 0 ? e.paid / e.loot.Count : -1; // 보낸 돈을 전리품 수로 나눔
    }

    static void AddLoot(GameManager gm, State e, int tier)
    {
        var it = MonsterLoot.Pick(gm, tier, tier);
        if (it != null) e.loot.Add(it.recipe.name);
    }

    // 받기: 가방에 들어가는 만큼. 다 받으면 원정이 끝남
    public static int Collect(GameManager gm, out int left)
    {
        var e = gm.expedition;
        int got = 0;
        for (int i = 0; i < e.loot.Count;)
        {
            var r = gm.FindRecipe(ItemType.Loot, e.loot[i]);
            if (r == null) { e.loot.RemoveAt(i); continue; }
            if (!gm.AddItem(new Item(r) { cost = e.costEach })) { i++; continue; }
            e.loot.RemoveAt(i);
            got++;
        }
        left = e.loot.Count;
        if (left == 0) gm.expedition = new State();
        return got;
    }

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        var e = gm.expedition ?? (gm.expedition = new State());

        if (e.Busy && e.returned)
        {
            var r = Routes[e.route];
            string head = e.success ? $"<b>{r.name} 원정 성공!</b>" : $"<b>{r.name} 원정 실패...</b>";
            string body = e.loot.Count == 0 ? "건져 온 게 하나도 없어요." : $"가져온 전리품 {e.loot.Count}개:\n<size=15>{string.Join(", ", e.loot)}</size>";
            GUI.Label(new Rect(x, y, w, 160), $"{head}\n{body}", Label(18));
            string btn = e.loot.Count == 0 ? "확인" : "받기";
            if (GUI.Button(new Rect(x + w / 2 - 90, y + 180, 180, 46), btn, Button(20)))
            {
                int got = Collect(gm, out int left);
                if (left > 0) Note($"{got}개 받았어요. 인벤토리에 자리가 없어 {left}개는 맡겨 뒀어요 (Tab으로 정리)", false);
                else Note(got > 0 ? $"전리품 {got}개를 받았어요" : "다음 원정을 보낼 수 있어요", true);
            }
            return;
        }

        if (e.Busy)
        {
            var r = Routes[e.route];
            int gone = gm.day - e.sentDay;
            GUI.Label(new Rect(x, y, w, 80),
                $"<i>\"원정대는 아직 {r.name}에 있어요. 언제 올지는 나도 모르오.\"</i>\n{(gone <= 0 ? "오늘 떠났어요" : $"떠난 지 {gone}일째")} · 보통 {r.DaysText} 걸려요. 돌아오면 아침에 알려 줘요.", Label(18));
            return;
        }

        GUI.Label(new Rect(x, y, w, 50),
            "<i>\"후원만 해 주면 애들을 보내 보지. 장담은 못 하오.\"</i>\n<size=16>한 번에 1팀 · 돌아오는 날 아침에 알려 줘요 · 실패하면 후원금은 잃어요</size>", Label(18));
        y += 62;
        for (int i = 0; i < Routes.Length; i++)
        {
            var r = Routes[i];
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(x, y, w, 84), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var parts = new List<string>();
            foreach (var (tier, min, max) in r.haul) parts.Add($"{MonsterLoot.TierNames[tier]} {(min == max ? $"{min}" : $"{min}~{max}")}개");
            GUI.Label(new Rect(x + 10, y + 4, w - 200, 80),
                $"<b>{r.name}</b> <size=14>· {r.desc}</size>\n<size=15>{r.DaysText} · 성공 {r.success + GuildMaster.ExpeditionBonus}% · 성공하면 {string.Join(", ", parts)}\n가끔 {MonsterLoot.TierNames[r.bonusTier]} 1개 더 ({r.bonusChance}%)</size>", Label(18));
            GUI.enabled = gm.gold >= r.cost;
            if (GUI.Button(new Rect(x + w - 170, y + 20, 150, 44), $"보내기 {Money.T(r.cost)}", Button(18)))
            {
                Send(gm, i);
                Note($"원정대가 {Josa.Ro(r.name)} 떠났어요. 보통 {r.DaysText} 걸려요", true);
            }
            GUI.enabled = true;
            y += 92;
        }
    }
}
