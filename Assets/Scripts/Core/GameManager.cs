using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 물건 분류: 무기 / 보물(석상·사치품, 되팔기 전용) / 생필품 (마법북·스크롤·재료·전리품·약초·물약은 없앰. ItemType 번호는 저장 기록 때문에 남겨 둠)
public enum ItemType { Weapon, Material, Book, Treasure, Scroll, Loot, Herb, Potion, Goods } // 뒤에만 덧붙일 것 (저장 기록이 번호로 기억함)

// 제작에 드는 재료 (재료 이름, 개수)
[System.Serializable]
public class Cost
{
    public string material;
    public int count;
    public Cost(string material, int count) { this.material = material; this.count = count; }
}

// 아이템 종류(설계도): 이름, 분류, 가격, 제작 재료, 모양
[System.Serializable]
public class ItemRecipe
{
    public string name;
    public ItemType type;
    public int sellPrice;       // 시세 (재료는 1개 값)
    public Cost[] cost;         // 제작에 드는 재료 (예전 방식. 지금은 안 씀)
    public int craftGold;       // 작업대에서 만들 때 드는 골드
    public string group;        // 보물 분류 (석상/사치품/훈장), 생필품 분류 (음식/재료/생활용품/옷·천/도구)
    public int tier;            // 희귀도 (몬스터 전리품 0 일반 ~ 4 전설, 보물·물약 0~1)
    public PrimitiveType shape;
    public Color color;
    [UnityEngine.Serialization.FormerlySerializedAs("heldScale")] public Vector3 modelScale = Vector3.one * 0.15f;   // 진열대·모루 위에 올렸을 때 모양 크기
    [UnityEngine.Serialization.FormerlySerializedAs("heldRotation")] public Vector3 modelRotation;
    public Vector2Int size;     // 인벤토리에서 차지하는 칸 (가로×세로). 0이면 분류별 기본값
    public bool contraband;     // 유통 금지 물건 (경비병 검사에 걸리면 압수 + 큰 벌금). 지금은 없음 (MonsterLoot.Contraband가 비어 있음)

    // 인벤토리 칸 크기 (무기는 weapons 목록에서 정함)
    public Vector2Int Size
    {
        get
        {
            if (size.x > 0 && size.y > 0) return size;
            switch (type)
            {
                case ItemType.Treasure:
                    return name == "여신 석상" ? new Vector2Int(2, 3)
                         : new Vector2Int(1, 1);
                default: return new Vector2Int(1, 1);
            }
        }
    }

    public string CostText()
    {
        if (craftGold > 0) return $"{Money.T(craftGold)}";
        if (cost == null || cost.Length == 0) return "";
        var parts = new List<string>();
        foreach (var c in cost) parts.Add($"{c.material} {c.count}");
        return string.Join(", ", parts);
    }
}

// 실제 아이템 하나 (무기는 강화 단계, 재료는 묶음 개수를 가짐)
public class Item
{
    public ItemRecipe recipe;
    public int level;
    public int count = 1; // 재료 묶음 개수
    public bool stolen;   // 장물 (경비병 검사에 걸리면 압수). 확인하기 전에는 겉으로 알 수 없음
    public bool originKnown; // 장물인지 아닌지 확인함 (장물이면 이름에 [장물]만 보임)
    public bool fake;     // 가품 (겉으로는 구분 안 됨)
    public bool appraised; // 진품인지 확인함: 조수나 길드 감정사 (가품이면 이름에 [가품], 진품이면 [진품])
    public bool KnownStolen => stolen && originKnown;
    public bool KnownFake => fake && appraised;
    public bool suspect;  // 내가 가품으로 표시해 둠 (인벤토리 오른쪽 클릭). 맞는지는 알려 주지 않음
    public bool AsFake => KnownFake || (suspect && !appraised); // 가품으로 여기고 다루는 물건: 알아서 팔리지 않고, 내밀면 손님이 물어봄 (FakeSale)
    public bool certified; // 감정서 붙음 (값 +10%). 강화하면 떨어짐
    public int cost = -1;  // 이 물건에 들인 돈 (산 값·재료값·망치질 비용). 모르면 -1 → 팔 때 남긴 돈을 보여 줌
    public bool hiddenLevel; // 값을 모르는 손님이 파는 무기: 강화 단계를 아직 모름 (이름에 +?). 살펴보거나 조수가 감정하면, 또는 사고 나면 드러남

    // 음식·음료·재료·무기의 상태 (GoodsQuality): -1 나쁨 / 0 보통 / 1 좋음. 시세에 반영됨
    public int quality;
    public bool qualityHidden;   // 팔러 온 손님의 물건: 상태를 아직 모름. 살펴보거나 감정하면, 또는 사고 나면 드러남
    public bool inner;           // 상태의 근거가 겉에 없음: 물에 넣어 봐야 앎 (달걀·후추, WaterTest)
    public bool ownerKnows;      // 팔러 온 손님이 상태를 알고 값을 매겼는가

    public int look;       // 무기 생김새 번호 (WeaponLooks). 새로 생길 때 정해지고, 사고팔거나 저장해도 그대로. 값과는 상관없음
    public string mark;    // 좋거나 나쁜 무기에 남은 흔적 이름 (WeaponLooks.Traces. 보통이면 빈칸)
    public string maker;   // 칼날에 새긴 장인 이름 (Rumors. 가짜는 철자나 이름이 다름). 없으면 빈칸
    public bool Made => !string.IsNullOrEmpty(maker);
    public int markSeed;   // 흔적의 자리: 같은 물건은 늘 같은 자리에 보이게

    // 인벤토리 위치 (왼쪽 위 칸)와 회전 여부
    public int x, y;
    public bool rotated;
    public int W => rotated ? recipe.Size.y : recipe.Size.x;
    public int H => rotated ? recipe.Size.x : recipe.Size.y;

    public Item(ItemRecipe recipe, int level = 0) { this.recipe = recipe; this.level = level; look = WeaponLooks.RandomLook(recipe.name); }

    public string Name =>
        (recipe.type == ItemType.Material ? $"{recipe.name} ×{count}"
         : hiddenLevel ? $"{recipe.name} +?"
         : level > 0 ? $"{recipe.name} +{level}" : recipe.name)
        + (certified ? " [감정서]" : appraised && !KnownStolen ? (fake ? " [가품]" : " [진품]") : suspect && !appraised ? " [가품?]" : "")
        + (KnownStolen ? " [장물]" : "")
        + (qualityHidden || quality == 0 ? "" : quality > 0 ? " [좋음]" : " [나쁨]")
        + (Made && !qualityHidden ? " [이름 새김]" : "")
        + (Contraband ? " [유통 금지]" : "");

    public bool Contraband => recipe.contraband;

    // 화면에 보여 줄 시세: 강화 단계나 상태를 모르면 보통 물건 값 (진짜 시세가 새지 않게)
    public int ShownPrice => hiddenLevel || qualityHidden ? Mathf.Max(1, Mathf.RoundToInt(recipe.sellPrice * count)) : SellPrice;

    // 강화 단계에 따른 값 배율: 1 + 0.4n + 0.4n² (+1 1.8배, +2 3.4배, +3 5.8배, +5 13배, +7 23.4배, +10 45배)
    // 예전 1 + n²은 높은 단계 값이 너무 빨리 올라 강화만 하면 돈이 너무 남았음 (2026-12-14 시뮬레이션으로 바꿈)
    // 2026-12-17: 낮은 단계(+1~+3)를 만들어 팔면 이윤이 너무 커서 그 구간 오름폭만 줄임 (1 + n + n²/3 → 1 + 0.4n + 0.4n². 검 +1 35→27 G, +2 65→51 G, +3 105→87 G. +5 이상은 거의 그대로)
    public static float LevelFactor(int n) => 1 + 0.4f * n + 0.4f * n * n;

    // 시세. 무기는 강화할수록 오름 (LevelFactor)
    // 감정서가 붙으면 +10%
    public int SellPrice => Mathf.RoundToInt(recipe.sellPrice * LevelFactor(level) * count * GoodsQuality.Mul(quality) * (Made ? Rumors.MakerMul : 1f)
        * (certified ? GuildAppraiser.CertBonus : 1f));
}

// 게임 상태: 골드, 재료 창고, 칸 인벤토리, 물건 목록
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int gold = 100; // 초기 자금
    public int day = 1;    // 게임 시작부터 센 날 수 (1일차부터). 달력(Calendar)이 보여 줌
    // 하루 흐름: 낮(가게 영업) → 영업 종료하면 밤(제작·강화, 도박장·암시장 외출) → 침대에서 잠들면 다음 날 낮
    public bool night;

    // 하루 시계 (분, 0시부터). 아침 9시에 시작, 오후 5시에 가게 마감, 밤 12시가 넘으면 아무것도 못 하고 자야 함
    // - 영업 화면이 열려 있는 동안 1초에 2.5분씩, 손님을 맞을 때마다 5분씩 흐름 (하루 손님 약 8~12명, 빨리 처리할수록 많이)
    // - 제작·강화·합성·외출·도박도 시간이 듦 (SpendTime). 밤에 무기를 끝없이 만들 수 없게
    public const int OpenTime = 9 * 60, CloseTime = 17 * 60, Midnight = 24 * 60;
    public static string CloseHourText => $"오후 {CloseTime / 60 - 12}시"; // 마감 시각 (안내 글에 씀)
    public const float MinutesPerSecond = 1.2f; // 2.5였는데, 살펴보고 흥정하며 천천히 하면 손님이 하루 네댓 명뿐이라 임대료를 못 벌었음
    public static int MinutesPerCustomer => Traits.Has(Trait.Ears) ? 29 : 24; // 시계가 느려진 만큼 늘림: 빨리 하는 사람과 천천히 하는 사람의 하루 손님 수 차이를 줄임 (12명 / 7명)
    public int clock = OpenTime;
    float clockAcc;
    public bool AfterHours => clock >= CloseTime;
    public void PassMinutes(int m) => clock = Mathf.Min(clock + m, 24 * 60 - 1);
    // 일에 시간을 씀. 밤 12시를 넘기면 못 하고 false
    public bool SpendTime(int minutes)
    {
        if (clock + minutes > Midnight) { ShowMessage("밤 12시가 넘어요. 오늘은 그만 쉬어야 해요", 3f); return false; }
        clock += minutes;
        return true;
    }
    public const int CraftMinutes = 30, TravelMinutes = 20, GambleMinutes = 5, FightMinutes = 15;

    public static string ClockText(int m) { if (m >= Midnight) return "밤 12:00"; int h = m / 60, mm = m % 60; int h12 = h % 12 == 0 ? 12 : h % 12; return $"{(h < 12 ? "오전" : "오후")} {h12}:{mm:00}"; }

    // 정산 (WeeklyBill): 이번 달 가게에서 번 돈 (weekSales: 이름만 예전 그대로. 손해 보고 팔면 줄어듦), 밀린 빚, 연속으로 못 낸 주 수
    [System.NonSerialized] public int weekSales, debt, missedWeeks;
    [System.NonSerialized] public int lastGuardDay; // 경비병이 마지막으로 온 날
    [System.NonSerialized] public bool guardDue;    // 경비병이 와 있을 때 저장한 기록을 불러옴: 가게를 열면 경비병부터 다시 옴
    [System.NonSerialized] public int askDay, askCount, honestDay, honestCount; // 오늘 조수 감정·정직한 값 신뢰를 쓴 횟수 (SellCounter)
    [System.NonSerialized] public int lastShadyDay; // 마지막으로 뒷골목 평판이 오른 날

    // 평판 (Reputation): 신뢰는 30에서 시작
    [System.NonSerialized] public int trust = 30, fame, shady;
    [System.NonSerialized] public FakeSale.State fakes = new FakeSale.State(); // 진짜인 척 판 가품의 뒷일
    [System.NonSerialized] public Trait trait; // 새 게임에서 고른 특성 (Traits)
    [System.NonSerialized] public int repairDay; // 수선공이 마지막으로 물건을 고친 날
    [System.NonSerialized] public Rumors.State rumors = new Rumors.State(); // 마을에 도는 소문
    [System.NonSerialized] public RunStats stats = new RunStats(); // 플레이 기록 (튜토리얼 등)
    [System.NonSerialized] public List<Characters.State> people = new List<Characters.State>(); // 인물 호감도
    [System.NonSerialized] public List<GuildQuests.Quest> quests = new List<GuildQuests.Quest>(); // 길드 의뢰 (게시판 + 받은 것)
    [System.NonSerialized] public int questsDay; // 게시판을 마지막으로 채운 날
    [System.NonSerialized] public int consignDay; // 경매장에 진화 무기를 마지막으로 출품한 날 (하루 1점)
    [System.NonSerialized] public int bmEvolvedDay, bmEvolvedCount; // 암시장에 진화 무기를 판 날과 그날 판 개수 (하루 3개)
    [System.NonSerialized] public int eventDay, eventKind, eventUsed; // 중반 사건 (DayEvents): 마지막 사건이 생긴 날, 종류, 귀한 손님이 왔는지
    [System.NonSerialized] public int firstDayStep; // 첫날 정해진 손님을 몇 명째까지 보냈는지 (CustomerManager.FirstDayType)
    [System.NonSerialized] public int tutorialStep; // 튜토리얼 지금 단계 (FirstDaysGuide)
    // 하루 기록 (Bed의 하루 정산 화면): 아침 돈, 판·산 물건 수, 가장 크게 남긴 거래 (저장됨)
    [System.NonSerialized] public int dayStartGold = -1, daySold, dayBought, bestProfit, dayMaterials, yesterdayNet = int.MinValue; // 재료 산 횟수, 어제 번 돈 (모르면 MinValue)
    [System.NonSerialized] public int dayCraftBase, dayWeaponSold; // 오늘 목표용: 아침의 제작 수, 오늘 판 무기 수
    [System.NonSerialized] public bool pendingIntro;           // 새 게임: 시작 이야기를 보여 줄 차례
    [System.NonSerialized] public string bestDeal = "";
    public void RecordBuy(bool material = false) { if (material) dayMaterials++; else dayBought++; }
    // 판 물건 기록. 들인 돈을 알면 남긴 돈 글을 돌려줌 (메시지 뒤에 붙임)
    public string RecordDeal(Item item, int price) => item == null ? RecordDeal("", -1, price) : RecordDeal(item.Name, item.cost, price);
    // 이름·들인 돈으로 기록 (길드 납품처럼 여러 개를 한 번에 넘길 때). 재료는 판 물건 수에 안 셈
    public string RecordDeal(string name, int cost, int price, bool material = false)
    {
        if (!material) daySold++;
        if (cost < 0) return "";
        int p = price - cost;
        if (bestDeal == "" || p > bestProfit) { bestProfit = p; bestDeal = name; }
        return p >= 0 ? $"\n<color=#9f9>들인 돈 {Money.T(cost)} → <b>+{Money.T(p)} 남김!</b></color>" : $"\n<color=#f99>들인 돈 {Money.T(cost)} → {Money.T(p)} 손해</color>";
    }
    // 들인 돈 더하기 (하나라도 모르면 모름)
    public static int AddCost(int a, int b) => a < 0 || b < 0 ? -1 : a + b;
    public void StartDayLog() { dayStartGold = gold; stats.repaidToday = 0; dayCraftBase = stats.crafted; dayWeaponSold = 0; daySold = dayBought = dayMaterials = bestProfit = 0; bestDeal = ""; }
    // 잠들 때: 오늘 번 돈을 어제 기록으로 넘김 (Sleep 앞에서 부름)
    public void EndDayLog() { if (dayStartGold >= 0) yesterdayNet = DayNet; }
    public int DayNet => gold - dayStartGold + stats.repaidToday; // 오늘 번 돈 (미리 갚은 빚은 손해로 안 셈)
    // 재료값 (제작에 쓴 재료의 시세 합)
    public int MaterialPrice(string name) { var r = materialTypes.Find(m => m.name == name); return r != null ? r.sellPrice : 0; }
    public int MaterialValue(Cost[] cost) { int v = 0; if (cost != null) foreach (var c in cost) v += MaterialPrice(c.material) * c.count; return v; }
    [System.NonSerialized] public int locks; // 자물쇠 (도둑을 한 번 막음, 일반 상점에서 삼, 하나까지)
    [System.NonSerialized] public int bottles, bottlesOut, bottleDay; // 모은 빈 병, 카운터에 놓인 빈 병, 수거 상인이 마지막으로 온 날 (EmptyBottles)
    string pendingNote; // 주간 정산 창이 닫히면 보여 줄 아침 사건 알림
    bool pendingWaited; // 그 알림이 창이 닫히길 기다렸는지
    [System.NonSerialized] public GuildExpeditionLeader.State expedition = new GuildExpeditionLeader.State(); // 길드 원정
    [System.NonSerialized] public int guildDone, guildRank; // 길드: 끝낸 의뢰 수, 등급 (0 동, 1 은, 2 금, 3 미스릴)
    [System.NonSerialized] public GuildQuests.Quest specialOffer; // 이번 주 길드장 특별 의뢰 (받기 전)
    [System.NonSerialized] public int specialWeek; // 특별 의뢰를 마지막으로 만든 주 (+1, 0이면 아직 없음)
    public int GetRep(Reputation.Kind k) => k == Reputation.Kind.Trust ? trust : k == Reputation.Kind.Fame ? fame : shady;
    public void SetRep(Reputation.Kind k, int v) { if (k == Reputation.Kind.Trust) trust = v; else if (k == Reputation.Kind.Fame) fame = v; else shady = v; }
    // 가게에서 판 값과 그 물건에 들인 돈 → 남긴 돈만 세금 계산에 쌓음 (들인 돈을 모르면 0으로 침)
    public void RecordSale(int amount, int cost = 0) { weekSales += Mathf.Max(0, amount) - Mathf.Max(0, cost); stats.trades++; }

    // 소문 손님에게 들어서 알게 된 장소 (도박장·경매장). 모르는 곳은 이동 메뉴에 안 나옴
    [System.NonSerialized] public List<string> knownPlaces = new List<string>();
    [System.NonSerialized] public List<string> evolveSeen = new List<string>(); // 진화 도감: 만들어 본 진화 무기 이름
    public bool Knows(string place) => knownPlaces.Contains(place);
    public void Learn(string place) { if (!Knows(place)) knownPlaces.Add(place); }

    // 가게를 닫은 뒤 할 일 (침실이 없으면 카운터에서 하루를 마침)
    public static string NightHint => Features.Bedroom ? "이제 밤이에요" : "카운터에서 하루를 마칠 수 있어요";

    public void StartNight()
    {
        night = true;
        if (!Features.Travel) clock = Mathf.Max(clock, (int)SkyTime.NightTime); // 일찍 닫아도 저녁이 됨 ("오전 10:38 (밤)"이 안 되게). 밤에 나다닐 수 있으면 남은 시간을 써야 하므로 그대로
        ShowMessage("가게 문을 닫았어요. " + NightHint);
    }

    // 감옥: 가게를 닫고 그 날 수만큼 갇힘. 그동안 장사는 못 하고 임대료·세금 날은 그대로 지나감. 나온 날 아침에 까닭을 보여 줌
    bool jailed; // 갇혀 있는 날의 아침 (그날 소식·도둑은 건너뜀)
    public bool Jailed => jailed;
    public void GoToJail(int days, string why)
    {
        if (TradePanel.IsOpen) TradePanel.Instance.Close();
        int from = day;
        if (WeeklyBill.Instance != null)
            WeeklyBill.Instance.Show($"<b>감옥에 갇혔어요</b>\n\n{why}\n\n{Calendar.DateString(from + days)} 아침에 풀려났어요.\n그동안 {days}일이 지났고, 가게는 닫혀 있었어요.");
        for (int i = 1; i <= days; i++)
        {
            jailed = i < days;
            Sleep();
        }
    }

    public void Sleep()
    {
        EndDayLog(); // 오늘 번 돈 → 어제 기록
        night = false;
        day++;
        clock = OpenTime;
        ShowMessage($"아침이 밝았어요 — {Calendar.DateString(day)}");
        if (WeeklyBill.Instance != null) WeeklyBill.Instance.OnMorning(this); // 임대료 날(3주마다 월요일)·세금 날(달의 마지막 날)이면 정산
        if (WeeklyBill.IsMonday(day)) Reputation.WeeklyCalm(this); // 한 주 조용했으면 뒷골목 평판 내려감
        Characters.OnMorning(this); // 루나의 아침 귀띔
        if (Features.Travel) GuildQuests.OnMorning(this); // 기한 지난 길드 의뢰는 실패
        if (CustomerManager.Instance != null) CustomerManager.Instance.OnMorning(); // 전당 물건 남은 날 줄이기
        if (Features.Travel) GuildExpeditionLeader.OnMorning(this); // 원정대가 돌아오는 날
        Rumors.OnMorning(this);
        FakeSale.OnMorning(this);
        string happened = jailed ? null : DayEvents.OnMorning(this); // 축제·도둑·귀한 손님·상단
        string promised = jailed ? null : NobleOrders.MorningNote(this); // 오늘 찾으러 오는 의뢰
        if (promised != null) happened = happened == null ? promised : happened + "\n" + promised;
        if (happened != null) pendingNote = happened; // 창(주간 정산)이 떠 있으면 닫힌 뒤에 보여 줌 (Update)
        if (!jailed) WeeklyBill.HelpIfBroke(this); // 돈도 물건도 없으면 조수가 밑천을 빌려줌
        StartDayLog(); // 오늘 하루 기록 새로 시작
        SaveSystem.Save(this);
    }

    // ---- 칸 인벤토리: 가방(GridW×GridH 칸)에 크기가 다른 아이템을 배치 (손에 드는 기능은 없음: 1인칭으로 보기만 하고, 물건은 끌어다 놓아 씀)
    // 가게 재고(가판대, shelf): 가게에 두고 파는 물건. 영업 중엔 인벤토리 옆에 보이고, 여기 물건도 바로 팔 수 있음
    // (가게에서 산 물건·가게 소유가 된 전당 물건은 가판대로. 다른 장소에 들고 가려면 인벤토리로 옮김)
    public const int GridW = 12, GridH = 8;   // 2026-12-22: 16×10에서 줄임 (인벤토리가 너무 넓어서)
    public const int ShelfW = 12, ShelfH = 8; // 2026-12-22: 10×6에서 늘림 (인벤토리와 너비를 맞춤)
    [System.NonSerialized] public List<Item> bag = new List<Item>();
    [System.NonSerialized] public List<Item> shelf = new List<Item>();

    // 칸 크기 (가방·가판대)
    public Vector2Int GridOf(List<Item> list) => list == shelf ? new Vector2Int(ShelfW, ShelfH) : new Vector2Int(GridW, GridH);
    // 가방이나 가판대에 있는가 (가게 안에서 팔 수 있는 물건)
    public bool Owns(Item item) => item != null && (bag.Contains(item) || shelf.Contains(item));
    // 가방·가판대 물건 중 조건에 맞는 것이 있는가 / 모두
    public bool AnyOwned(System.Predicate<Item> match) => bag.Exists(match) || shelf.Exists(match);
    public List<Item> AllOwned(System.Predicate<Item> match) { var l = bag.FindAll(match); l.AddRange(shelf.FindAll(match)); return l; }

    // 칸 (cx, cy)가 ignore 말고 다른 아이템으로 차 있는지 (list: 가방이 기본, 가판대면 shelf)
    public Item ItemAt(int cx, int cy, Item ignore = null, List<Item> list = null)
    {
        foreach (var it in list ?? bag)
            if (it != ignore && cx >= it.x && cx < it.x + it.W && cy >= it.y && cy < it.y + it.H) return it;
        return null;
    }

    public bool Fits(Item item, int px, int py, bool rotated, Item ignore, List<Item> list = null)
    {
        list ??= bag;
        var g = GridOf(list);
        int w = rotated ? item.recipe.Size.y : item.recipe.Size.x;
        int h = rotated ? item.recipe.Size.x : item.recipe.Size.y;
        if (px < 0 || py < 0 || px + w > g.x || py + h > g.y) return false;
        for (int cy = py; cy < py + h; cy++)
            for (int cx = px; cx < px + w; cx++)
                if (ItemAt(cx, cy, ignore ?? item, list) != null) return false;
        return true;
    }

    // 들어갈 자리를 찾아 넣음 (위·왼쪽부터, 안 되면 돌려서). 자리가 없으면 false
    bool TryPlace(Item item, List<Item> list = null)
    {
        list ??= bag;
        var g = GridOf(list);
        foreach (bool rot in new[] { item.rotated, !item.rotated })
            for (int py = 0; py < g.y; py++)
                for (int px = 0; px < g.x; px++)
                    if (Fits(item, px, py, rot, null, list))
                    {
                        item.x = px; item.y = py; item.rotated = rot;
                        list.Add(item);
                        return true;
                    }
        return false;
    }

    public bool CanFit(ItemRecipe recipe, List<Item> list = null)
    {
        list ??= bag;
        var g = GridOf(list);
        var probe = new Item(recipe);
        foreach (bool rot in new[] { false, true })
            for (int py = 0; py < g.y; py++)
                for (int px = 0; px < g.x; px++)
                    if (Fits(probe, px, py, rot, null, list)) return true;
        return false;
    }

    public bool CanFit(Item item) => CanFit(item.recipe);
    // 가판대나 가방 어디든 들어갈 자리가 있는가 (가게에서 사는 물건)
    public bool CanStock(ItemRecipe recipe) => CanFit(recipe, shelf) || CanFit(recipe);

    // 가방에 넣음. 자리가 없으면 false
    public bool AddItem(Item item)
    {
        if (!TryPlace(item)) return false;
        if (item.cost < 0) item.cost = item.SellPrice; // 들인 돈을 모르는 물건(옛 기록·원정 전리품 등)은 들어온 때 시세로 침
        return true;
    }

    // 가판대에 넣음 (가게에서 산 물건). 가판대가 꽉 차면 가방으로. 둘 다 없으면 false
    public bool AddToShelf(Item item)
    {
        if (!TryPlace(item, shelf)) return AddItem(item);
        if (item.cost < 0) item.cost = item.SellPrice;
        return true;
    }

    // 정리 방식 (인벤토리 오른쪽 클릭 메뉴): 위로/아래로 × 큰 것부터/작은 것부터
    //  위로: 위·왼쪽부터 채움 / 아래로: 맨 아래 줄·왼쪽부터 채움
    //  큰 것부터·작은 것부터: 차지하는 칸 수 순서 (같으면 분류 → 이름 → 강화 높은 순)

    // 정리: 정한 순서대로 다시 놓음 (기본 방향 먼저, 안 들어가면 돌려서). 다 안 들어가면 원래대로 두고 false
    public bool SortItems(List<Item> list, bool down, bool bigFirst)
    {
        var original = new List<Item>(list);
        var old = original.ConvertAll(i => (i.x, i.y, i.rotated));
        var items = new List<Item>(list);
        System.Comparison<Item> byKind = (a, b) =>
        {
            if (a.recipe.type != b.recipe.type) return a.recipe.type.CompareTo(b.recipe.type);
            int n = string.CompareOrdinal(a.recipe.name, b.recipe.name);
            return n != 0 ? n : b.level.CompareTo(a.level);
        };
        items.Sort((a, b) =>
        {
            int area = (a.recipe.Size.x * a.recipe.Size.y).CompareTo(b.recipe.Size.x * b.recipe.Size.y);
            if (area != 0) return bigFirst ? -area : area;
            return byKind(a, b);
        });
        list.Clear();
        var g = GridOf(list);
        foreach (var it in items)
        {
            bool placed = false;
            foreach (bool rot in new[] { false, true })
            {
                for (int i = 0; i < g.y && !placed; i++)
                {
                    int py = down ? g.y - 1 - i : i; // 아래로 정리는 맨 아래 줄부터
                    for (int px = 0; px < g.x && !placed; px++)
                        if (Fits(it, px, py, rot, null, list)) { it.x = px; it.y = py; it.rotated = rot; list.Add(it); placed = true; }
                }
                if (placed) break;
            }
            if (placed) continue;
            list.Clear();
            for (int i = 0; i < original.Count; i++) { original[i].x = old[i].x; original[i].y = old[i].y; original[i].rotated = old[i].rotated; }
            list.AddRange(original);
            return false;
        }
        return true;
    }

    // 가방 ↔ 가판대 옮기기 (끌어서 다른 창에 놓았을 때). 자리 (px, py)에 안 맞으면 빈 자리를 찾음
    public bool MoveTo(Item item, List<Item> to, int px, int py, bool rotated)
    {
        var from = bag.Contains(item) ? bag : shelf.Contains(item) ? shelf : null;
        if (from == null || from == to) return false;
        if (Fits(item, px, py, rotated, item, to)) { from.Remove(item); item.x = px; item.y = py; item.rotated = rotated; to.Add(item); return true; }
        from.Remove(item);
        if (TryPlace(item, to)) return true;
        from.Add(item); // 자리가 없으면 그대로
        return false;
    }

    public void RemoveItem(Item item)
    {
        bag.Remove(item);
        shelf.Remove(item);
    }

    // item 말고 같은 종류 아이템 (가방 먼저, 그다음 가판대. 없으면 null)
    public Item FindOther(Item item) => bag.Find(i => i != item && i.recipe == item.recipe) ?? shelf.Find(i => i != item && i.recipe == item.recipe);

    [System.NonSerialized] public string prompt = "";
    [System.NonSerialized] public Vector3 promptAt; // 안내 글이 붙어 있을 곳 (바라보는 물건 위)
    string message = "";
    float messageTime;

    // 재료: 없앰 (예전엔 철광석·나무·가죽·마력석을 재료 창고에 개수로 쌓았음). 빈 목록이라 재료 창고·재료 표시는 쓰이지 않음
    [System.NonSerialized] public List<ItemRecipe> materialTypes = new List<ItemRecipe>();
    [System.NonSerialized] public int[] stock = new int[0]; // materialTypes와 같은 순서 (Awake에서 크기 맞춤)

    // 무기 9종류. 생김새는 종류마다 여러 가지 (WeaponLooks). 값은 종류마다 하나이고, 상태(좋음·나쁨)에 따라 달라짐
    // craftGold는 작업대에서 만들 때 드는 돈 (지금은 꺼 둠: Features.Craft)
    [System.NonSerialized] public List<ItemRecipe> weapons = !Features.Weapons ? new List<ItemRecipe>() : new List<ItemRecipe>
    {
        W("단검",     20, 1, 2),
        W("화살통",   20, 1, 2),
        W("숏소드",   30, 1, 3),
        W("활",       40, 1, 3),
        W("방패",     50, 2, 2),
        W("레이피어", 50, 1, 3),
        W("롱소드",   60, 1, 3),
        W("석궁",     70, 2, 3),
        W("양손검",   80, 1, 4),
    };
    static ItemRecipe W(string name, int price, int w, int h) =>
        new ItemRecipe { name = name, type = ItemType.Weapon, sellPrice = price, craftGold = price / 2, size = new Vector2Int(w, h), color = new Color(0.7f, 0.7f, 0.75f) };

    // 보물: 모험가가 던전에서 가져오는 석상과 사치품 (각 1개). 만들 수 없고 사고팔기만 함. 코드에서 정함 (씬에 저장된 옛 목록은 안 씀)
    [System.NonSerialized] public List<ItemRecipe> treasures = new List<ItemRecipe>
    {
        new ItemRecipe { name = "금 목걸이",      type = ItemType.Treasure, group = "사치품", tier = 1, sellPrice = 80,
                         shape = PrimitiveType.Sphere, color = new Color(1f, 0.8f, 0.2f), modelScale = new Vector3(0.12f, 0.03f, 0.12f) },
        new ItemRecipe { name = "여신 석상",      type = ItemType.Treasure, group = "석상", tier = 1, sellPrice = 150,
                         shape = PrimitiveType.Capsule, color = new Color(0.9f, 0.9f, 0.85f), modelScale = new Vector3(0.12f, 0.2f, 0.12f) },
        // 기사가 가끔 파는 훈장 (group 훈장: 보통 손님·경매에는 안 나옴, 귀족이 비싸게 삼)
        new ItemRecipe { name = "기사단 문장",    type = ItemType.Treasure, group = "훈장", tier = 1, sellPrice = 50,
                         shape = PrimitiveType.Cylinder, color = new Color(0.75f, 0.2f, 0.2f), modelScale = new Vector3(0.12f, 0.01f, 0.12f) },
        new ItemRecipe { name = "은 훈장",        type = ItemType.Treasure, group = "훈장", tier = 1, sellPrice = 100,
                         shape = PrimitiveType.Cylinder, color = new Color(0.8f, 0.82f, 0.86f), modelScale = new Vector3(0.09f, 0.01f, 0.09f) },
    }.Concat(TreasureList.Recipes()).ToList(); // 나머지 55종은 TreasureList

    // 체스 말 6종류: 모아서 가게 안 체스판에 올림 (ChessShelf). 보물 목록과 따로 두어 귀족이 찾거나 보통 보물로 나오지 않게 함
    [System.NonSerialized] public List<ItemRecipe> chess = ChessShelf.Pieces();
    [System.NonSerialized] public List<string> chessPlaced = new List<string>(); // 체스판에 올린 말 이름

    // 값은 모두 은화 8부터: 더 싸면 손님이 은화 1~2에 팔러 와서 흥정할 틈이 없음 (손님이 부르는 값도 Customer.MinAsk부터)
    // 생필품 37종 (group: 음식 / 재료 / 생활용품 / 옷·천 / 도구). 만들 수 없고 사고팔기만 함
    [System.NonSerialized] public List<ItemRecipe> goods = new List<ItemRecipe>
    {
        G("호밀빵",      "음식",     8,  1, 1, PrimitiveType.Capsule,  new Color(0.6f, 0.42f, 0.25f)),
        G("소금 주머니", "재료",     11, 1, 1, PrimitiveType.Sphere,   new Color(0.95f, 0.95f, 0.92f)),
        G("치즈 덩이",   "음식",     10,  1, 1, PrimitiveType.Cylinder, new Color(0.98f, 0.82f, 0.35f)),
        G("와인",        "음식",     13, 1, 2, PrimitiveType.Cylinder, new Color(0.45f, 0.08f, 0.15f)),
        G("양초 묶음",   "생활용품", 10,  1, 1, PrimitiveType.Cylinder, new Color(0.96f, 0.93f, 0.8f)),
        G("등불",        "생활용품", 12, 1, 2, PrimitiveType.Cube,     new Color(0.95f, 0.7f, 0.25f)),
        G("무쇠 냄비",   "생활용품", 12, 2, 2, PrimitiveType.Cylinder, new Color(0.25f, 0.25f, 0.27f)),
        G("밧줄",        "생활용품", 9,  1, 1, PrimitiveType.Cylinder, new Color(0.7f, 0.58f, 0.38f)),
        G("양털 담요",   "옷·천",    12, 2, 2, PrimitiveType.Cube,     new Color(0.92f, 0.9f, 0.84f)),
        G("리넨 천",     "옷·천",    10, 1, 2, PrimitiveType.Cube,     new Color(0.85f, 0.8f, 0.68f)),
        G("가죽 장화",   "옷·천",    12, 1, 2, PrimitiveType.Cube,     new Color(0.42f, 0.27f, 0.16f)),
        G("여행용 망토", "옷·천",    13, 2, 2, PrimitiveType.Cube,     new Color(0.2f, 0.35f, 0.25f)),
        G("도끼",        "도구",     11, 1, 3, PrimitiveType.Cube,     new Color(0.5f, 0.45f, 0.4f)),
        G("낫",          "도구",     10, 1, 2, PrimitiveType.Capsule,  new Color(0.6f, 0.6f, 0.62f)),
        G("바늘과 실",   "도구",     8,  1, 1, PrimitiveType.Sphere,   new Color(0.8f, 0.8f, 0.85f)),
        G("부싯돌",      "도구",     9,  1, 1, PrimitiveType.Sphere,   new Color(0.3f, 0.3f, 0.32f)),
        // 2026-12-22 추가
        G("기름",        "생활용품", 10,  1, 1, PrimitiveType.Cylinder, new Color(0.75f, 0.6f, 0.2f)),
        G("장작 묶음",   "생활용품", 9,  2, 1, PrimitiveType.Cylinder, new Color(0.5f, 0.35f, 0.2f)),
        G("털가죽",      "옷·천",    13, 2, 2, PrimitiveType.Cube,     new Color(0.55f, 0.42f, 0.3f)),
        G("훈제 고기",   "음식",     10, 1, 1, PrimitiveType.Capsule,  new Color(0.55f, 0.25f, 0.2f)),
        G("말린 생선",   "음식",     10,  1, 1, PrimitiveType.Capsule,  new Color(0.7f, 0.65f, 0.5f)),
        // 2026-12-24 추가: 모델은 아직 없어서 색칠한 도형으로 보임 (ItemVisual.Models)
        G("소금",        "재료",     8,  1, 1, PrimitiveType.Sphere,   new Color(0.98f, 0.98f, 1f)),
        G("후추",        "재료",     9,  1, 1, PrimitiveType.Sphere,   new Color(0.5f, 0.48f, 0.45f)),
        G("후추통",      "재료",     13,  1, 1, PrimitiveType.Cylinder, new Color(0.62f, 0.38f, 0.2f)),
        G("치즈 조각",   "음식",     8,  1, 1, PrimitiveType.Cube,     new Color(1f, 0.78f, 0.25f)),
        G("말린 고기",   "음식",     10,  1, 1, PrimitiveType.Capsule,  new Color(0.45f, 0.17f, 0.13f)),
        G("설탕",        "재료",     13,  1, 1, PrimitiveType.Cube,     new Color(1f, 0.93f, 0.9f)),
        G("밀가루",      "재료",     9,  1, 2, PrimitiveType.Capsule,  new Color(0.9f, 0.82f, 0.65f)),
        G("꿀",          "재료",     12,  1, 1, PrimitiveType.Cylinder, new Color(1f, 0.6f, 0.1f)),
        G("사과",        "음식",     8,  1, 1, PrimitiveType.Sphere,   new Color(0.85f, 0.15f, 0.12f)),
        G("사과주",      "음식",     9,  1, 2, PrimitiveType.Cylinder, new Color(0.95f, 0.72f, 0.2f)),
        G("럼주",        "음식",     11,  1, 2, PrimitiveType.Cylinder, new Color(0.75f, 0.35f, 0.1f)),
        G("우유",        "음식",     8,  1, 1, PrimitiveType.Cylinder, new Color(0.95f, 0.97f, 1f)),
        G("보드카",      "음식",     12,  1, 2, PrimitiveType.Cylinder, new Color(0.6f, 0.8f, 0.9f)),
        G("고급 와인",   "음식",     17, 1, 2, PrimitiveType.Cylinder, new Color(0.65f, 0.1f, 0.3f)),
        G("달걀",        "음식",     8,  1, 1, PrimitiveType.Sphere,   new Color(0.98f, 0.9f, 0.78f)),
        G("버터",        "재료",     9,  1, 1, PrimitiveType.Cube,     new Color(1f, 0.92f, 0.5f)),
    };
    public static readonly string[] GoodsGroups = { "음식", "재료", "생활용품", "옷·천", "도구" };

    static ItemRecipe G(string name, string group, int price, int w, int h, PrimitiveType shape, Color color)
    {
        float s = 0.07f + 0.03f * Mathf.Max(w, h); // 진열대·모루 위 모양 크기
        return new ItemRecipe { name = name, type = ItemType.Goods, group = group, sellPrice = price, size = new Vector2Int(w, h),
                                shape = shape, color = color, modelScale = new Vector3(s * w / Mathf.Max(w, h), s, s * 0.8f) };
    }

    // 약초·물약: 없앰 (빈 목록. 예전 저장 기록의 약초·물약은 불러올 때 빠짐)
    [System.NonSerialized] public List<ItemRecipe> herbs = new List<ItemRecipe>();
    [System.NonSerialized] public List<ItemRecipe> potions = new List<ItemRecipe>();

    // 몬스터 전리품: 없앰 (MonsterLootData가 비어 있어 빈 목록)
    [System.NonSerialized] public List<ItemRecipe> loot = MonsterLoot.Make();

    void Awake()
    {
        Instance = this;
        Features.Apply(gameObject.scene); // 빼 둔 기능의 씬 물건 끄기
        stock = new int[materialTypes.Count];
        SaveSystem.Load(this); // 저장 기록이 있으면 이어서 (새 게임이면 기록이 지워져 있음)
    }

    // 새 게임 시작 물건: 첫 손님부터 팔거나 만들 게 있도록
    public void GiveStartingKit()
    {
        // 가방에는 모험가 시절 쓰던 물건(검은 첫 손님이 사 감), 가판대에는 조수가 들여놓은 물건
        var first = weapons.Find(w => w.name == FirstDaysGuide.FirstWant) ?? goods.Find(g => g.name == FirstDaysGuide.FirstWant);
        AddItem(new Item(first) { cost = 0, look = 1 }); // 1 = 곧은 날에 일자 막이인 평범한 검 (WeaponLooks의 Knight)
        AddItem(new Item(goods.Find(g => g.name == "등불")) { cost = 0 });
        foreach (var n in new[] { "와인", "가죽 장화", "양초 묶음", "밧줄" }) AddToShelf(new Item(goods.Find(g => g.name == n)) { cost = 0 });
        if (Features.Enhance) AddItem(new Item(weapons.Find(w => w.name == "활")) { cost = 0 }); // 첫날 밤 강화 연습용
    }

    // 진열대·모루·전당표는 다른 물건들의 Awake가 끝난 뒤에 되살림. 이게 끝나야 저장이 시작됨
    void Start() { SaveSystem.LoadWorld(this); ChessShelf.Make(); MemoPad.Make(); }
    void OnEnable() { if (GetComponent<HudMessage>() == null) gameObject.AddComponent<HudMessage>(); if (GetComponent<SkyTime>() == null) gameObject.AddComponent<SkyTime>(); }

    // 저장 기록의 아이템 이름으로 설계도 찾기
    public ItemRecipe FindRecipe(ItemType type, string name)
    {
        List<ItemRecipe> list = type switch
        {
            ItemType.Material => materialTypes,
            ItemType.Weapon => weapons,
            ItemType.Treasure => treasures,
            ItemType.Loot => loot,
            ItemType.Herb => herbs,
            ItemType.Potion => potions,
            ItemType.Goods => goods,
            _ => new List<ItemRecipe>(),
        };
        if (name == "포도주 병") name = "와인"; // 2026-12-24에 이름을 바꿈 (예전 저장 기록)
        var found = list.Find(r => r.name == name);
        if (found == null && type == ItemType.Treasure) found = chess.Find(r => r.name == name);
        if (found == null && type == ItemType.Weapon) found = WeaponEvolution.Find(name); // 진화 무기
        return found;
    }

    // 10초마다, 그리고 게임을 끌 때 자동 저장
    float nextSave;
    void Update()
    {
        if (dayStartGold < 0) StartDayLog(); // 새 게임·옛 기록
        FirstDaysGuide.Tick(this);
        DailyGoals.Tick(this);
        if (pendingIntro && WeeklyBill.Instance != null && !WeeklyBill.IsOpen) { pendingIntro = false; if (Features.Opening) OpeningCutscene.Begin(); else OpeningCutscene.StartInShop(); } // 새 게임: 오프닝 (드워프에게 가게를 넘겨받음)
        if (pendingNote != null)
        {
            if (WeeklyBill.IsOpen) pendingWaited = true;
            else
            {
                // 바로 보여 줄 땐 아침 글(날짜·루나 귀띔) 아래에 붙이고, 창이 닫히길 기다렸으면 날짜를 앞에 붙임
                string m = Message;
                ShowMessage(!pendingWaited && m != "" ? $"{m}\n{pendingNote}" : $"{Calendar.DateString(day)} 아침\n{pendingNote}", 7f);
                pendingNote = null;
                pendingWaited = false;
            }
        }
        // 영업 중에만 시계가 흐름 (일시정지 중엔 deltaTime이 0)
        if (TradePanel.IsOpen && !night)
        {
            clockAcc += Time.deltaTime * MinutesPerSecond;
            int whole = Mathf.FloorToInt(clockAcc);
            if (whole > 0) { clockAcc -= whole; PassMinutes(whole); }
        }

        if (Time.time < nextSave) return;
        nextSave = Time.time + 10f;
        SaveSystem.Save(this);
    }

    void OnApplicationQuit() => SaveSystem.Save(this);
    // 타이틀로 나갈 때는 장면을 바꾸기 전에 저장함 (PauseMenu). OnDestroy에서 저장하면 먼저 사라진 진열대·모루의 물건이 빠짐

    // ---- 재료 창고
    public int MaterialIndex(string name) => materialTypes.FindIndex(m => m.name == name);
    public ItemRecipe GetMaterial(string name) => materialTypes.Find(m => m.name == name);
    public int Stock(string name) { int i = MaterialIndex(name); return i >= 0 ? stock[i] : 0; }
    public void AddStock(string name, int n) { int i = MaterialIndex(name); if (i >= 0) stock[i] += n; }

    public bool CanPay(Cost[] cost)
    {
        if (cost == null) return true;
        foreach (var c in cost) if (Stock(c.material) < c.count) return false;
        return true;
    }

    public void Pay(Cost[] cost)
    {
        if (cost == null) return;
        foreach (var c in cost) AddStock(c.material, -c.count);
    }

    // 지금 보이는 메시지 (사라졌으면 빈 문자열)
    public string Message => Time.time < messageTime ? message : "";

    public void ShowMessage(string text) => ShowMessage(text, 2f);
    public void ShowMessage(string text, float seconds)
    {
        message = text;
        messageTime = Time.time + seconds;
    }

    void OnGUI()
    {
        UIScale.Apply();
        DrawHud();
        UIScale.Reset();
    }

    // 안내 글 자리: 물건이 있는 곳, 화면 밖이면 가장자리 안쪽
    Rect PromptRect(GUIStyle style, float sw, float sh)
    {
        var cam = Camera.main;
        if (cam == null) return default;
        float w = style.CalcSize(new GUIContent(prompt)).x + 4, s = UIScale.S;
        Vector3 p = cam.WorldToScreenPoint(promptAt);
        if (p.z <= 0) return new Rect((sw - w) / 2, sh / 2 + 30, w, 30);
        return new Rect(Mathf.Clamp(p.x / s - w / 2, 10, Mathf.Max(10, sw - w - 10)), Mathf.Clamp((Screen.height - p.y) / s - 15, 60, sh - 80), w, 30);
    }

    void DrawHud()
    {
        if (OpeningCutscene.Playing) return; // 오프닝 동안은 화면 정보 숨김
        float sw = UIScale.W, sh = UIScale.H;
        var big = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        var center = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };

        GUI.Label(new Rect(20, 20, 1000, 30), $"가진 돈: {Money.T(gold - CoinPay.Pending)}   ·   {ClockText(clock)}{(night ? " (밤)" : "")}{(DayEvents.HudTag(this) is var tag && tag != "" ? $"   ·   <color=#ffd966>{tag}</color>" : "")}{(locks > 0 ? "   ·   <color=#bbb>자물쇠 있음</color>" : "")}{(bottles > 0 ? $"   ·   빈 병 {bottles}개" : "")}", big);

        // 튜토리얼 대화·안내·화살표는 TutorialOverlay가 그림

        // 영업·모루 화면은 그 패널이 메시지를 보여 주므로 나머지 생략
        if (TradePanel.IsOpen || AnvilPanel.IsOpen) return;

        // 조준점 (가운데 창이 열려 있으면 안 그림)
        bool windowOpen = InventoryWindow.IsOpen || PanelStation.Current != null || TravelMenu.IsOpen || PauseMenu.IsOpen || Reputation.IsOpen || WeeklyBill.IsOpen || EvolutionGuide.IsOpen;
        if (!windowOpen) DailyGoals.Draw(this, big); // 오늘 목표 (창이 열려 있으면 알림 띠와 겹쳐서 안 그림)
        Rect at = string.IsNullOrEmpty(prompt) ? default : PromptRect(center, sw, sh);
        var mid = new Rect(sw / 2 - 10, sh / 2 - 15, 20, 30);
        if (!windowOpen && !at.Overlaps(mid) && !NearLabel.CoversCrosshair) GUI.Label(mid, "+", center); // 글자와 겹치면 조준점을 숨김

        // 바라보는 물건의 안내: 물건에 고정 (알림 글과 겹치는 동안만 숨김)
        if (at.width > 0 && !(Message != "" && at.Overlaps(new Rect(sw / 2 - 350, sh / 2 - 8, 700, 163))))
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.8f); // 밝은 물건 위에서도 읽히게 옅은 그림자
            GUI.Label(new Rect(at.x + 2, at.y + 2, at.width, at.height), prompt, center);
            GUI.color = old;
            GUI.Label(at, prompt, center);
        }

        // 알림 글은 HudMessage가 창들 위에 그림 (인벤토리 등에 가려지지 않게)

        GUI.Label(new Rect(20, sh - 40, 1880, 30), FirstDaysGuide.Controls(this), big); // 튜토리얼 동안은 배운 키만
    }
}
