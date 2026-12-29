using UnityEngine;

// 길드장
// - 길드 등급: 동 → 은(의뢰 5개) → 금(15개) → 미스릴(30개). 개수가 차면 길드장에게 와서 승급을 받아야 함
//   은: 해체·감정 수수료 반값, 받을 수 있는 의뢰 +1
//   금: 원정 성공 확률 +10%, 의뢰 보상 +20%
//   미스릴: 의뢰 보상 +40%
// - 특별 의뢰: 은 등급부터 주 1회 (월요일마다 새로). 기한 7일, 보상은 시세의 2배 + 명성 5, 못 하면 신뢰 -3
public class GuildMaster : PanelStation
{
    public override string Title => "모험가 길드 · 길드장";
    public override string GetPrompt() => "[E] 길드장과 이야기";

    public static readonly string[] RankNames = { "동", "은", "금", "미스릴" };
    public static readonly int[] RankNeed = { 0, 5, 15, 30 }; // 그 등급이 되려면 끝낸 의뢰 수

    public const int SpecialFame = 5, SpecialFailTrust = -3;

    // ---- 등급과 혜택 (다른 곳에서 씀)
    static int Rank => GameManager.Instance != null ? GameManager.Instance.guildRank : 0;
    public static float FeeMul => Rank >= 1 ? 0.5f : 1f;                       // 해체·감정 수수료
    public static int ExtraQuestSlots => Rank >= 1 ? 1 : 0;
    public static int ExpeditionBonus => Rank >= 2 ? 10 : 0;                    // 원정 성공 확률 (%p)
    public static float RewardMul => Rank >= 3 ? 1.4f : Rank >= 2 ? 1.2f : 1f;  // 의뢰 보상

    public static bool CanPromote(GameManager gm) => gm.guildRank < 3 && gm.guildDone >= RankNeed[gm.guildRank + 1];

    static int Week(int day) => (day - 1) / 7;

    // 이번 주 특별 의뢰 (은 등급부터. 주가 바뀌면 받지 않은 것은 새로)
    static void RefreshSpecial(GameManager gm)
    {
        if (gm.guildRank < 1 || gm.specialWeek == Week(gm.day) + 1) return;
        gm.specialWeek = Week(gm.day) + 1; // 0은 '아직 없음'
        gm.specialOffer = MakeSpecial(gm);
    }

    static GuildQuests.Quest MakeSpecial(GameManager gm)
    {
        var q = new GuildQuests.Quest { special = true, dueDay = gm.day + 7, fame = SpecialFame };
        float r = Random.value;
        if (r < 0.4f)
        {
            var w = gm.weapons[Random.Range(0, gm.weapons.Count)];
            q.kind = GuildQuests.Kind.Weapon; q.target = w.name; q.count = 1;
            q.minLevel = gm.guildRank >= 2 ? 5 : 4;
            q.reward = w.sellPrice * (1 + q.minLevel * q.minLevel) * 2;
        }
        else if (r < 0.7f)
        {
            q.kind = GuildQuests.Kind.Loot; q.tier = 3; q.count = 1;
            q.reward = 215 * 2; // 영웅 평균 시세의 2배
        }
        else
        {
            q.kind = GuildQuests.Kind.Loot; q.tier = 2; q.count = 3;
            q.reward = 72 * 3 * 2; // 희귀 평균 시세의 2배
        }
        q.reward = Mathf.RoundToInt(q.reward / 10f) * 10;
        return q;
    }

    protected override void OnOpen()
    {
        var gm = GameManager.Instance;
        RefreshSpecial(gm);
    }

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        int rank = gm.guildRank;
        string next = rank < 3 ? $" · 다음 등급({RankNames[rank + 1]})까지 {Mathf.Max(0, RankNeed[rank + 1] - gm.guildDone)}개" : "";
        GUI.Label(new Rect(x, y, w, 50),
            $"<b>길드 등급: {RankNames[rank]}</b>  <size=16>끝낸 의뢰 {gm.guildDone}개{next}</size>\n<size=15>{Perks(rank)}</size>", Label(19));
        y += 58;

        // 승급
        if (CanPromote(gm))
        {
            if (GUI.Button(new Rect(x, y, w, 44), $"{RankNames[rank + 1]} 등급으로 승급하기", Button(19)))
            {
                gm.guildRank++;
                Reputation.Add(Reputation.Kind.Fame, 3, $"길드 {RankNames[gm.guildRank]} 등급이 됐어요");
                RefreshSpecial(gm);
                Note($"\"축하하네. 이제 {RankNames[gm.guildRank]} 등급일세.\"", true);
            }
            y += 52;
        }

        // 특별 의뢰
        float boxH = 74;
        GUI.color = new Color(0.8f, 0.6f, 0.2f, 0.18f);
        GUI.DrawTexture(new Rect(x, y, w, boxH), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var mine = gm.quests.Find(q => q.special);
        if (rank < 1)
            GUI.Label(new Rect(x + 10, y + 8, w - 20, boxH), "<b>특별 의뢰</b>\n<size=15>은 등급이 되면 매주 특별 의뢰를 줄게.</size>", Label(18));
        else if (mine != null)
        {
            int left = mine.dueDay - gm.day;
            GUI.Label(new Rect(x + 10, y + 6, w - 200, boxH), $"<b>특별 의뢰: {mine.Title}</b>\n<size=15>보상 {Money.T(Reward(mine))} · 명성 +{mine.fame} · {(left <= 0 ? "오늘까지" : $"{left}일 남음")} · 가진 것 {GuildQuests.Have(gm, mine)}/{mine.count}</size>", Label(18));
            GUI.enabled = GuildQuests.CanDeliver(gm, mine);
            if (GUI.Button(new Rect(x + w - 170, y + 15, 150, 44), "납품", Button(19)))
                Note(GuildQuests.Deliver(gm, mine, out bool good), good);
            GUI.enabled = true;
        }
        else if (gm.specialOffer != null && gm.specialOffer.count > 0) // 저장했다 불러오면 빈 의뢰(count 0)가 될 수 있음
        {
            var o = gm.specialOffer;
            GUI.Label(new Rect(x + 10, y + 6, w - 200, boxH), $"<b>이번 주 특별 의뢰: {o.Title}</b>\n<size=15>보상 {Money.T(Reward(o))} · 명성 +{o.fame} · 7일 안에 · 못 하면 신뢰 {SpecialFailTrust}</size>", Label(18));
            if (GUI.Button(new Rect(x + w - 170, y + 15, 150, 44), "받기", Button(19)))
            {
                o.accepted = true;
                o.dueDay = gm.day + 7;
                gm.quests.Add(o);
                gm.specialOffer = null;
                Note($"특별 의뢰 '{o.Title}'{Josa.Pick(o.Title, "을", "를")} 받았어요", true);
            }
        }
        else
            GUI.Label(new Rect(x + 10, y + 8, w - 20, boxH), "<b>특별 의뢰</b>\n<size=15>이번 주 특별 의뢰는 끝났네. 다음 주에 오게.</size>", Label(18));
    }

    public static int Reward(GuildQuests.Quest q) => Mathf.RoundToInt(q.reward * RewardMul);

    static string Perks(int rank) => rank switch
    {
        0 => "혜택 없음 · 은 등급: 해체·감정 수수료 반값, 의뢰 자리 +1",
        1 => "해체·감정 수수료 반값, 의뢰 자리 +1 · 금 등급: 원정 성공 +10%, 의뢰 보상 +20%",
        2 => "해체·감정 반값, 의뢰 자리 +1, 원정 성공 +10%, 의뢰 보상 +20% · 미스릴: 의뢰 보상 +40%",
        _ => "해체·감정 반값, 의뢰 자리 +1, 원정 성공 +10%, 의뢰 보상 +40%",
    };
}
