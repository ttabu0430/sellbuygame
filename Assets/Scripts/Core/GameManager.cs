using System.Collections.Generic;
using UnityEngine;

// 물건 분류: 무기 / 재료 / 마법북 / 전리품(석상·사치품, 되팔기 전용) / 스크롤(합성하면 초급 마법북) / 몬스터 전리품(MonsterLoot)
public enum ItemType { Weapon, Material, Book, Treasure, Scroll, Loot, Herb, Potion } // 뒤에만 덧붙일 것 (저장 기록이 번호로 기억함)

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
    public Cost[] cost;         // 제작에 드는 재료
    public string group;        // 마법북 속성 (화염/얼음/번개/치유), 전리품 분류 (석상/사치품). 약초·물약은 비어 있음
    public int tier;            // 마법북 단계 (0 초급, 1 중급, 2 상급), 전리품·약초·물약 희귀도 (0 흔함 ~ 2 귀함)
    public PrimitiveType shape;
    public Color color;
    [UnityEngine.Serialization.FormerlySerializedAs("heldScale")] public Vector3 modelScale = Vector3.one * 0.15f;   // 진열대·모루 위에 올렸을 때 모양 크기
    [UnityEngine.Serialization.FormerlySerializedAs("heldRotation")] public Vector3 modelRotation;
    public Vector2Int size;     // 인벤토리에서 차지하는 칸 (가로×세로). 0이면 분류별 기본값
    public bool contraband;     // 유통 금지 물건 (경비병 검사에 걸리면 압수 + 큰 벌금). 불길한 몬스터 전리품 22개 (MonsterLoot.Contraband)

    // 인벤토리 칸 크기: 작은 물건 1칸, 검·활 3칸, 창 4칸, 마법북 2×2
    public Vector2Int Size
    {
        get
        {
            if (size.x > 0 && size.y > 0) return size;
            switch (type)
            {
                case ItemType.Weapon: return name == "창" ? new Vector2Int(1, 4) : new Vector2Int(1, 3);
                case ItemType.Book:   return new Vector2Int(2, 2);
                case ItemType.Scroll: return new Vector2Int(1, 2);
                case ItemType.Treasure:
                    return name == "여신 석상" ? new Vector2Int(2, 3)
                         : name == "고대 왕의 흉상" ? new Vector2Int(2, 2)
                         : name == "작은 석상" ? new Vector2Int(1, 2)
                         : new Vector2Int(1, 1);
                default: return new Vector2Int(1, 1);
            }
        }
    }

    public string CostText()
    {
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
    public bool stolen;   // 도적에게 산 장물 (경비병에게 걸리면 압수)
    public bool fake;     // 사기꾼에게 산 가짜 (겉으로는 구분 안 됨)
    public bool appraised; // 길드 감정사가 확인함 (가짜면 이름에 [가짜], 진품이면 [진품])
    public bool certified; // 감정서 붙음 (값 +10%). 강화하면 떨어짐
    public string trait;   // 진화할 때 가끔 붙는 무작위 특성 (날카로운·튼튼한·금 간 …). WeaponEvolution.Traits
    public int cost = -1;  // 이 물건에 들인 돈 (산 값·재료값·망치질 재료값). 모르면 -1 → 팔 때 남긴 돈을 보여 줌

    // 인벤토리 위치 (왼쪽 위 칸)와 회전 여부
    public int x, y;
    public bool rotated;
    public int W => rotated ? recipe.Size.y : recipe.Size.x;
    public int H => rotated ? recipe.Size.x : recipe.Size.y;

    public Item(ItemRecipe recipe, int level = 0) { this.recipe = recipe; this.level = level; }

    public string Name =>
        (string.IsNullOrEmpty(trait) ? "" : trait + " ")
        + (recipe.type == ItemType.Material ? $"{recipe.name} ×{count}"
         : level > 0 ? $"{recipe.name} +{level}" : recipe.name)
        + (certified ? " [감정서]" : appraised ? (fake ? " [가짜]" : " [진품]") : "")
        + (stolen ? " [장물]" : "")
        + (Contraband ? " [유통 금지]" : "");

    public bool Contraband => recipe.contraband;

    // 강화 단계에 따른 값 배율: 1 + 0.4n + 0.4n² (+1 1.8배, +2 3.4배, +3 5.8배, +5 13배, +7 23.4배, +10 45배)
    // 예전 1 + n²은 높은 단계 값이 너무 빨리 올라 강화만 하면 돈이 너무 남았음 (2026-12-14 시뮬레이션으로 바꿈)
    // 2026-12-17: 낮은 단계(+1~+3)를 만들어 팔면 이윤이 너무 커서 그 구간 오름폭만 줄임 (1 + n + n²/3 → 1 + 0.4n + 0.4n². 검 +1 35→27 G, +2 65→51 G, +3 105→87 G. +5 이상은 거의 그대로)
    public static float LevelFactor(int n) => 1 + 0.4f * n + 0.4f * n * n;

    // 시세. 무기는 강화할수록 오름 (LevelFactor)
    // 감정서가 붙으면 +10%
    // 특성이 있으면 특성 배율도 곱함
    public int SellPrice => Mathf.RoundToInt(recipe.sellPrice * LevelFactor(level) * count
        * (certified ? GuildAppraiser.CertBonus : 1f) * WeaponEvolution.TraitValue(this));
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
    // - 영업 화면이 열려 있는 동안 1초에 2.5분씩, 손님을 맞을 때마다 10분씩 흐름 (하루 손님 약 7~11명, 빨리 처리할수록 많이)
    // - 제작·강화·합성·외출·도박도 시간이 듦 (SpendTime). 밤에 무기를 끝없이 만들 수 없게
    public const int OpenTime = 9 * 60, CloseTime = 17 * 60, Midnight = 24 * 60;
    public static string CloseHourText => $"오후 {CloseTime / 60 - 12}시"; // 마감 시각 (안내 글에 씀)
    public const float MinutesPerSecond = 2.5f;
    public const int MinutesPerCustomer = 10;
    public int clock = OpenTime;
    float clockAcc;
    public bool AfterHours => clock >= CloseTime;
    public void PassMinutes(int m) => clock = Mathf.Min(clock + m, 24 * 60 - 1);
    // 일에 시간을 씀. 밤 12시를 넘기면 못 하고 false
    public bool SpendTime(int minutes)
    {
        if (clock + minutes > Midnight) { ShowMessage("밤 12시가 넘어요. 오늘은 그만하고 자야 해요", 3f); return false; }
        clock += minutes;
        return true;
    }
    public const int CraftMinutes = 30, BookMinutes = 20, SynthMinutes = 10, StrikeMinutes = 5, TravelMinutes = 20, GambleMinutes = 5, FightMinutes = 15;

    public static string ClockText(int m) { if (m >= Midnight) return "밤 12:00"; int h = m / 60, mm = m % 60; int h12 = h % 12 == 0 ? 12 : h % 12; return $"{(h < 12 ? "오전" : "오후")} {h12}:{mm:00}"; }

    // 주간 정산 (WeeklyBill): 이번 주 가게 매출, 밀린 빚, 연속으로 못 낸 주 수
    [System.NonSerialized] public int weekSales, debt, missedWeeks;
    [System.NonSerialized] public int lastShadyDay; // 마지막으로 뒷골목 평판이 오른 날

    // 평판 (Reputation): 신뢰는 30에서 시작
    [System.NonSerialized] public int trust = 30, fame, shady;
    [System.NonSerialized] public RunStats stats = new RunStats(); // 엔딩 판정용 기록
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
        return p >= 0 ? $"\n<color=#9f9>들인 돈 {cost} G → <b>+{p} G 남김!</b></color>" : $"\n<color=#f99>들인 돈 {cost} G → {p} G 손해</color>";
    }
    // 들인 돈 더하기 (하나라도 모르면 모름)
    public static int AddCost(int a, int b) => a < 0 || b < 0 ? -1 : a + b;
    public void StartDayLog() { dayStartGold = gold; dayCraftBase = stats.crafted; dayWeaponSold = 0; daySold = dayBought = dayMaterials = bestProfit = 0; bestDeal = ""; }
    // 잠들 때: 오늘 번 돈을 어제 기록으로 넘김 (Sleep 앞에서 부름)
    public void EndDayLog() { if (dayStartGold >= 0) yesterdayNet = gold - dayStartGold; }
    // 재료값 (제작·망치질에 쓴 재료의 시세 합)
    public int MaterialPrice(string name) { var r = materialTypes.Find(m => m.name == name); return r != null ? r.sellPrice : 0; }
    public int MaterialValue(Cost[] cost) { int v = 0; if (cost != null) foreach (var c in cost) v += MaterialPrice(c.material) * c.count; return v; }
    [System.NonSerialized] public int locks; // 자물쇠 (도둑을 한 번 막음, 일반 상점에서 삼, 하나까지)
    string pendingNote; // 주간 정산·엔딩 창이 닫히면 보여 줄 아침 사건 알림
    bool pendingWaited; // 그 알림이 창이 닫히길 기다렸는지
    [System.NonSerialized] public GuildExpeditionLeader.State expedition = new GuildExpeditionLeader.State(); // 길드 원정
    [System.NonSerialized] public int guildDone, guildRank; // 길드: 끝낸 의뢰 수, 등급 (0 동, 1 은, 2 금, 3 미스릴)
    [System.NonSerialized] public GuildQuests.Quest specialOffer; // 이번 주 길드장 특별 의뢰 (받기 전)
    [System.NonSerialized] public int specialWeek; // 특별 의뢰를 마지막으로 만든 주 (+1, 0이면 아직 없음)
    public int GetRep(Reputation.Kind k) => k == Reputation.Kind.Trust ? trust : k == Reputation.Kind.Fame ? fame : shady;
    public void SetRep(Reputation.Kind k, int v) { if (k == Reputation.Kind.Trust) trust = v; else if (k == Reputation.Kind.Fame) fame = v; else shady = v; }
    public void RecordSale(int amount) { weekSales += Mathf.Max(0, amount); stats.trades++; }

    // 소문 손님에게 들어서 알게 된 장소 (도박장·경매장). 모르는 곳은 이동 메뉴에 안 나옴
    [System.NonSerialized] public List<string> knownPlaces = new List<string>();
    [System.NonSerialized] public List<string> evolveSeen = new List<string>(); // 진화 도감: 만들어 본 진화 무기 이름
    public bool Knows(string place) => knownPlaces.Contains(place);
    public void Learn(string place) { if (!Knows(place)) knownPlaces.Add(place); }

    public void StartNight()
    {
        night = true;
        ShowMessage("가게 문을 닫았어요. 이제 밤이에요");
    }

    public void Sleep()
    {
        EndDayLog(); // 오늘 번 돈 → 어제 기록
        night = false;
        day++;
        clock = OpenTime;
        ShowMessage($"아침이 밝았어요 — {Calendar.DateString(day)}");
        if (WeeklyBill.Instance != null) WeeklyBill.Instance.OnMorning(this); // 월요일이면 임대료·세금 정산
        if (WeeklyBill.IsMonday(day)) Reputation.WeeklyCalm(this); // 한 주 조용했으면 뒷골목 평판 내려감
        Characters.OnMorning(this); // 루나의 아침 귀띔
        GuildQuests.OnMorning(this); // 기한 지난 길드 의뢰는 실패
        if (CustomerManager.Instance != null) CustomerManager.Instance.OnMorning(); // 전당 물건 남은 날 줄이기
        GuildExpeditionLeader.OnMorning(this); // 원정대가 돌아오는 날
        string happened = DayEvents.OnMorning(this); // 축제·도둑·귀한 손님·상단
        if (happened != null) pendingNote = happened; // 창(주간 정산·엔딩)이 떠 있으면 닫힌 뒤에 보여 줌 (Update)
        if (Ending.Instance != null) Ending.Instance.CheckMorning(this);       // 중간 엔딩, 11월 30일이 지났으면 본편 엔딩
        StartDayLog(); // 오늘 하루 기록 새로 시작
        SaveSystem.Save(this);
    }

    // ---- 칸 인벤토리: 가방(GridW×GridH 칸)에 크기가 다른 아이템을 배치 (손에 드는 기능은 없음: 1인칭으로 보기만 하고, 물건은 끌어다 놓아 씀)
    // 가게 재고(가판대, shelf): 가게에 두고 파는 물건. 영업 중엔 인벤토리 옆에 보이고, 여기 물건도 바로 팔 수 있음
    // (가게에서 산 물건·가게 소유가 된 전당 물건은 가판대로. 다른 장소에 들고 가려면 인벤토리로 옮김)
    public const int GridW = 16, GridH = 10;
    public const int ShelfW = 10, ShelfH = 6;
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
    string message = "";
    float messageTime;

    // 재료 종류. 재료는 인벤토리가 아니라 재료 창고에 개수로 쌓임
    public List<ItemRecipe> materialTypes = new List<ItemRecipe>
    {
        new ItemRecipe { name = "철광석", type = ItemType.Material, sellPrice = 4,  color = new Color(0.55f, 0.5f, 0.5f) },
        new ItemRecipe { name = "나무",   type = ItemType.Material, sellPrice = 3,  color = new Color(0.6f, 0.4f, 0.2f) },
        new ItemRecipe { name = "가죽",   type = ItemType.Material, sellPrice = 4,  color = new Color(0.5f, 0.3f, 0.2f) },
        new ItemRecipe { name = "마력석", type = ItemType.Material, sellPrice = 15, color = new Color(0.3f, 0.85f, 0.95f) },
    };
    [System.NonSerialized] public int[] stock = new int[0]; // materialTypes와 같은 순서 (Awake에서 크기 맞춤)

    // 작업대에서 만드는 무기
    public List<ItemRecipe> weapons = new List<ItemRecipe>
    {
        new ItemRecipe { name = "검", type = ItemType.Weapon, sellPrice = 15, cost = new[] { new Cost("철광석", 2) },
                         shape = PrimitiveType.Cube, color = new Color(0.75f, 0.75f, 0.8f), modelScale = new Vector3(0.06f, 0.06f, 0.5f) },
        new ItemRecipe { name = "활", type = ItemType.Weapon, sellPrice = 18, cost = new[] { new Cost("나무", 2), new Cost("가죽", 1) },
                         shape = PrimitiveType.Capsule, color = new Color(0.55f, 0.35f, 0.2f), modelScale = new Vector3(0.04f, 0.3f, 0.04f) },
        new ItemRecipe { name = "창", type = ItemType.Weapon, sellPrice = 20, cost = new[] { new Cost("나무", 1), new Cost("철광석", 2) },
                         shape = PrimitiveType.Cylinder, color = new Color(0.45f, 0.3f, 0.15f), modelScale = new Vector3(0.03f, 0.4f, 0.03f), modelRotation = new Vector3(90, 0, 0) },
    };

    // 전리품: 모험가가 던전에서 가져오는 석상과 사치품. 만들 수 없고 사고팔기만 함
    public List<ItemRecipe> treasures = new List<ItemRecipe>
    {
        new ItemRecipe { name = "은 술잔",        type = ItemType.Treasure, group = "사치품", tier = 0, sellPrice = 25,
                         shape = PrimitiveType.Cylinder, color = new Color(0.8f, 0.82f, 0.85f), modelScale = new Vector3(0.08f, 0.08f, 0.08f) },
        new ItemRecipe { name = "금 목걸이",      type = ItemType.Treasure, group = "사치품", tier = 1, sellPrice = 60,
                         shape = PrimitiveType.Sphere, color = new Color(1f, 0.8f, 0.2f), modelScale = new Vector3(0.12f, 0.03f, 0.12f) },
        new ItemRecipe { name = "보석 반지",      type = ItemType.Treasure, group = "사치품", tier = 2, sellPrice = 95,
                         shape = PrimitiveType.Sphere, color = new Color(0.85f, 0.15f, 0.3f), modelScale = Vector3.one * 0.06f },
        new ItemRecipe { name = "작은 석상",      type = ItemType.Treasure, group = "석상", tier = 0, sellPrice = 35,
                         shape = PrimitiveType.Capsule, color = new Color(0.6f, 0.6f, 0.58f), modelScale = new Vector3(0.1f, 0.12f, 0.1f) },
        new ItemRecipe { name = "여신 석상",      type = ItemType.Treasure, group = "석상", tier = 1, sellPrice = 110,
                         shape = PrimitiveType.Capsule, color = new Color(0.9f, 0.9f, 0.85f), modelScale = new Vector3(0.12f, 0.2f, 0.12f) },
        new ItemRecipe { name = "고대 왕의 흉상", type = ItemType.Treasure, group = "석상", tier = 2, sellPrice = 220,
                         shape = PrimitiveType.Cube, color = new Color(0.5f, 0.5f, 0.45f), modelScale = new Vector3(0.18f, 0.2f, 0.14f) },
    };

    // 약초: 약초꾼이 캐 와서 팔고, 연금술사가 사 감 (tier 0 흔함 ~ 2 귀함)
    [System.NonSerialized] public List<ItemRecipe> herbs = new List<ItemRecipe>
    {
        new ItemRecipe { name = "들꽃 약초", type = ItemType.Herb, tier = 0, sellPrice = 8,
                         shape = PrimitiveType.Capsule, color = new Color(0.45f, 0.75f, 0.3f), modelScale = new Vector3(0.05f, 0.1f, 0.05f) },
        new ItemRecipe { name = "은빛 이끼", type = ItemType.Herb, tier = 1, sellPrice = 20,
                         shape = PrimitiveType.Sphere, color = new Color(0.7f, 0.8f, 0.75f), modelScale = new Vector3(0.08f, 0.04f, 0.08f) },
        new ItemRecipe { name = "달빛 버섯", type = ItemType.Herb, tier = 2, sellPrice = 45,
                         shape = PrimitiveType.Capsule, color = new Color(0.6f, 0.55f, 0.9f), modelScale = new Vector3(0.07f, 0.08f, 0.07f) },
    };

    // 물약: 연금술사가 만들어 팔고, 용사가 가끔 사 감
    [System.NonSerialized] public List<ItemRecipe> potions = new List<ItemRecipe>
    {
        new ItemRecipe { name = "회복 물약", type = ItemType.Potion, tier = 0, sellPrice = 25,
                         shape = PrimitiveType.Cylinder, color = new Color(0.9f, 0.2f, 0.25f), modelScale = new Vector3(0.05f, 0.07f, 0.05f) },
        new ItemRecipe { name = "마나 물약", type = ItemType.Potion, tier = 1, sellPrice = 50,
                         shape = PrimitiveType.Cylinder, color = new Color(0.25f, 0.4f, 0.95f), modelScale = new Vector3(0.05f, 0.07f, 0.05f) },
        new ItemRecipe { name = "엘릭서", type = ItemType.Potion, tier = 2, sellPrice = 120,
                         shape = PrimitiveType.Cylinder, color = new Color(1f, 0.85f, 0.3f), modelScale = new Vector3(0.05f, 0.08f, 0.05f) },
    };

    // 속성별 마법북 (초급 → 중급 → 상급). 같은 속성·단계 2권을 합성하면 다음 단계 1권
    public List<ItemRecipe> books = MakeBooks();

    // 속성별 스크롤. 같은 속성 스크롤 2장을 합성하면 초급 마법북 1권
    public List<ItemRecipe> scrolls = MakeScrolls();

    // 몬스터 전리품 423종 (코드에서 만듦, 씬에 저장하지 않음)
    [System.NonSerialized] public List<ItemRecipe> loot = MonsterLoot.Make();

    static readonly string[] TierNames = { "초급", "중급", "상급" };
    static readonly int[] TierPrices = { 20, 60, 160 }; // 합성할수록 값이 더 오름 (2권 → 1권이 손해가 아니게)

    static readonly (string name, Color color)[] Elements =
    {
        ("화염", new Color(0.9f, 0.3f, 0.15f)),
        ("얼음", new Color(0.4f, 0.8f, 0.95f)),
        ("번개", new Color(0.95f, 0.85f, 0.2f)),
        ("치유", new Color(0.35f, 0.85f, 0.4f)),
    };

    static List<ItemRecipe> MakeScrolls()
    {
        var list = new List<ItemRecipe>();
        foreach (var e in Elements)
            list.Add(new ItemRecipe
            {
                name = $"{e.name} 스크롤",
                type = ItemType.Scroll,
                group = e.name,
                tier = -1,
                sellPrice = 8,
                cost = new[] { new Cost("나무", 1), new Cost("가죽", 1) }, // 종이(나무) + 양피지 끈(가죽)
                shape = PrimitiveType.Cylinder,
                color = Color.Lerp(new Color(0.93f, 0.88f, 0.72f), e.color, 0.35f),
                modelScale = new Vector3(0.05f, 0.12f, 0.05f),
                modelRotation = new Vector3(0, 0, 90),
            });
        return list;
    }

    static List<ItemRecipe> MakeBooks()
    {
        var list = new List<ItemRecipe>();
        foreach (var e in Elements)
            for (int t = 0; t < TierNames.Length; t++)
                list.Add(new ItemRecipe
                {
                    name = $"{e.name} 마법북({TierNames[t]})",
                    type = ItemType.Book,
                    group = e.name,
                    tier = t,
                    sellPrice = TierPrices[t],
                    // 초급 마법북만 연금술 항아리에서 직접 만들 수 있음
                    cost = t == 0 ? new[] { new Cost("가죽", 1), new Cost("마력석", 1) } : new Cost[0],
                    shape = PrimitiveType.Cube,
                    color = Color.Lerp(e.color, Color.white, 0.25f - t * 0.12f),
                    modelScale = new Vector3(0.16f + t * 0.02f, 0.04f + t * 0.015f, 0.2f + t * 0.025f),
                });
        return list;
    }

    public static string TierName(int tier) => TierNames[Mathf.Clamp(tier, 0, TierNames.Length - 1)];

    void Awake()
    {
        Instance = this;
        stock = new int[materialTypes.Count];
        foreach (var b in books) b.sellPrice = TierPrices[Mathf.Clamp(b.tier, 0, TierPrices.Length - 1)]; // 씬에 저장된 옛 값 대신 코드의 마법북 값
        SaveSystem.Load(this); // 저장 기록이 있으면 이어서 (새 게임이면 기록이 지워져 있음)
    }

    // 새 게임 시작 물건: 첫 손님부터 팔거나 만들 게 있도록
    public void GiveStartingKit()
    {
        AddStock("철광석", 6);
        AddStock("나무", 4);
        AddStock("가죽", 2);
        AddStock("마력석", 3); // 강화 +1부터 마력석이 들어서 처음에 몇 번 두드려 볼 만큼
        AddItem(new Item(weapons.Find(w => w.name == "검")) { cost = 0 }); // 공짜로 받은 물건: 판 값이 모두 남김
        AddItem(new Item(weapons.Find(w => w.name == "활")) { cost = 0 });
        AddItem(new Item(scrolls.Find(s => s.name == "화염 스크롤")) { cost = 0 });
        // 가게 재고(가판대): 드워프가 팔다 남긴 물건. 강화 무기를 찾는 손님·흔한 손님에게 팔 수 있게
        AddToShelf(new Item(weapons.Find(w => w.name == "창")) { level = 1, cost = 0 });
        AddToShelf(new Item(weapons.Find(w => w.name == "검")) { cost = 0 });
        AddToShelf(new Item(loot.Find(l => l.name == "늑대 가죽")) { cost = 0 });
        AddToShelf(new Item(herbs.Find(h => h.name == "들꽃 약초")) { cost = 0 });
    }

    // 진열대·모루·전당표는 다른 물건들의 Awake가 끝난 뒤에 되살림. 이게 끝나야 저장이 시작됨
    void Start() => SaveSystem.LoadWorld(this);
    void OnEnable() { if (GetComponent<HudMessage>() == null) gameObject.AddComponent<HudMessage>(); }

    // 저장 기록의 아이템 이름으로 설계도 찾기
    public ItemRecipe FindRecipe(ItemType type, string name)
    {
        List<ItemRecipe> list = type switch
        {
            ItemType.Material => materialTypes,
            ItemType.Weapon => weapons,
            ItemType.Treasure => treasures,
            ItemType.Book => books,
            ItemType.Loot => loot,
            ItemType.Herb => herbs,
            ItemType.Potion => potions,
            _ => scrolls,
        };
        var found = list.Find(r => r.name == name);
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
        if (pendingIntro && WeeklyBill.Instance != null && !WeeklyBill.IsOpen) { pendingIntro = false; OpeningCutscene.Begin(); } // 새 게임: 오프닝 (드워프에게 가게를 넘겨받음)
        if (pendingNote != null)
        {
            if (WeeklyBill.IsOpen || Ending.IsOpen) pendingWaited = true;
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
    void OnDestroy() { if (Instance == this) SaveSystem.Save(this); }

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

    // 합성 결과: 스크롤 → 초급 마법북 → 중급 → 상급 (같은 속성. 최고 단계면 null)
    public ItemRecipe NextBook(ItemRecipe book) =>
        book.type == ItemType.Scroll
            ? books.Find(b => b.group == book.group && b.tier == 0)
            : books.Find(b => b.group == book.group && b.tier == book.tier + 1);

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

    void DrawHud()
    {
        if (OpeningCutscene.Playing) return; // 오프닝 동안은 화면 정보 숨김
        float sw = UIScale.W, sh = UIScale.H;
        var big = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        var center = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };

        GUI.Label(new Rect(20, 20, 1000, 30), $"골드: {gold} G   ·   {ClockText(clock)}{(night ? " (밤)" : "")}{(DayEvents.HudTag(this) is var tag && tag != "" ? $"   ·   <color=#ffd966>{tag}</color>" : "")}{(locks > 0 ? "   ·   <color=#bbb>자물쇠 있음</color>" : "")}{(string.IsNullOrEmpty(stats.title) ? "" : $"   ·   〈{stats.title}〉")}", big);
        var mats = new List<string>();
        for (int i = 0; i < materialTypes.Count; i++) mats.Add($"{materialTypes[i].name} {stock[i]}");
        GUI.Label(new Rect(20, 50, 700, 30), "재료: " + string.Join(" · ", mats), big);

        // 튜토리얼 대화·안내·화살표는 TutorialOverlay가 그림

        // 영업·모루 화면은 그 패널이 메시지를 보여 주므로 나머지 생략
        if (TradePanel.IsOpen || AnvilPanel.IsOpen) return;

        DailyGoals.Draw(this, big); // 오늘 목표 (재료 아래)

        // 조준점 (가운데 창이 열려 있으면 안 그림)
        bool windowOpen = InventoryWindow.IsOpen || PanelStation.Current != null || TravelMenu.IsOpen || PauseMenu.IsOpen || Reputation.IsOpen || WeeklyBill.IsOpen || Ending.IsOpen || EvolutionGuide.IsOpen || Achievements.IsOpen;
        if (!windowOpen) GUI.Label(new Rect(sw / 2 - 10, sh / 2 - 15, 20, 30), "+", center);

        if (!string.IsNullOrEmpty(prompt))
            GUI.Label(new Rect(0, sh / 2 + 30, sw, 30), prompt, center);

        // 알림 글은 HudMessage가 창들 위에 그림 (인벤토리 등에 가려지지 않게)

        GUI.Label(new Rect(20, sh - 40, 1880, 30), FirstDaysGuide.Controls(this), big); // 튜토리얼 동안은 배운 키만
    }
}
