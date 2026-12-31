using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 저장: 게임 상태 전체를 저장 칸 파일에 씀 (Application.persistentDataPath)
// 칸: 자동 저장(save_auto.json, 덮어쓰기 전용 고정 칸) + 직접 저장 1~5번(save_slot1~5.json)
// - 골드, 날짜, 낮·밤, 알게 된 장소, 재료 창고
// - 가방 속 아이템 (위치·회전), 진열대 물건, 모루 위 무기, 맡아 둔 전당 물건
// 자동 저장(10초마다·잠잘 때·게임 끌 때)은 자동 저장 칸만 덮어씀
// 예전 방식(PlayerPrefs)으로 저장된 기록이 있으면 처음 불러올 때 옮겨 옴
public static class SaveSystem
{
    const int Version = 3; // 3: 세금이 매출의 10%에서 번 돈의 20%로 바뀜

    // 저장 칸: 0번은 자동 저장(10초마다·잠잘 때·끌 때 덮어씀, 직접 저장 불가), 1~ManualSlots번은 ESC 메뉴에서 직접 저장
    public const int ManualSlots = 5;
    static string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, slot == 0 ? "save_auto.json" : $"save_slot{slot}.json");
    static string OldPath => Path.Combine(Application.persistentDataPath, "save.json"); // 칸이 생기기 전 기록

    // 다음에 씬이 열릴 때 불러올 칸 (기본은 자동 저장)
    static int loadSlot = 0;

    [System.Serializable]
    public class ItemData
    {
        public string recipe;
        public ItemType type;
        public int level, count = 1, x, y;
        public bool stolen, originKnown, fake, rotated, appraised, certified, suspect;
        public int cost = -1; // 들인 돈 (모르면 -1)
        public int look;      // 겉모양 번호 (옛 기록엔 없음 → 0 기본 모양)
        public int quality; // 물건 상태 (옛 기록엔 없음 → 보통)
        public string maker; // 새긴 장인 이름
        public string mark; public int markSeed; // 무기의 흔적과 그 자리
        public bool inner;  // 상태의 근거가 속에 있음 (물에 넣어 봐야 앎)
    }

    [System.Serializable]
    public class TicketData
    {
        public ItemData item;
        public string owner;
        public int loan, repay, dueIn;
        public bool willReturn;
    }

    [System.Serializable]
    public class OrderData
    {
        public bool noble;           // 귀한 손님의 의뢰 (weapon이 보물 이름)
        public string weapon, owner; // 옛 기록의 마법북 주문은 weapon이 비어 있음 → 불러올 때 빠짐
        public int level, dueDay;
        public float priceFactor;
    }

    static OrderData ToData(ItemOrder o) => new OrderData { noble = o.noble, weapon = o.weapon, level = o.level, owner = o.owner, dueDay = o.dueDay, priceFactor = o.priceFactor };

    [System.Serializable]
    public class StandData
    {
        public int index;      // 진열대 순서 (위치 기준으로 정렬한 번호)
        public ItemData item;
    }

    [System.Serializable]
    public class Data
    {
        public int version = Version;
        public string savedAt;   // 저장한 실제 시각 (메뉴 표시용)
        public int gold, day = 1;
        public bool night;
        public int clock;           // 가게 시계 (분). 0이면 옛 기록 → 아침 9시
        public int rumorDay;
        public int weekSales, debt, missedWeeks, lastShadyDay, lastGuardDay;
        public bool guardDue; // 저장할 때 경비병이 와 있었음
        public string tipWeapon; public int tipDay; // 루나의 쪽지 (Characters.tipWeapon): 불러와도 그날 약속한 손님이 오게
        public int askDay, askCount, honestDay, honestCount;
        public int trust = 30, fame, shady;
        public Trait trait; public int repairDay;
        public RunStats stats = new RunStats();
        public Rumors.State rumors = new Rumors.State();
        public FakeSale.State fakes = new FakeSale.State();
        public List<Characters.State> people = new List<Characters.State>();
        public List<GuildQuests.Quest> quests = new List<GuildQuests.Quest>();
        public int questsDay;
        public int consignDay;
        public int bmEvolvedDay, bmEvolvedCount;
        public int eventDay, eventKind, eventUsed, locks, bottles, bottlesOut, bottleDay, firstDayStep, tutorialStep;
        public int dayStartGold = -1, daySold, dayBought, bestProfit, dayMaterials, yesterdayNet = int.MinValue; // 하루 기록 (옛 기록은 -1 → 불러온 돈으로 시작)
        public string bestDeal = "";
        public GuildExpeditionLeader.State expedition = new GuildExpeditionLeader.State();
        public int guildDone, guildRank, specialWeek;
        public GuildQuests.Quest specialOffer;
        public List<string> knownPlaces = new List<string>();
        public List<string> evolveSeen = new List<string>(); // 진화 도감
        public List<string> chessPlaced = new List<string>(); // 체스판에 올린 체스 말
        public List<string> stockNames = new List<string>();
        public List<int> stockCounts = new List<int>();
        public List<ItemData> bag = new List<ItemData>();
        public List<ItemData> shelf = new List<ItemData>(); // 가게 재고(가판대)
        public List<StandData> stands = new List<StandData>();
        public ItemData anvil;                           // 모루 위 무기 (없으면 recipe가 빈 칸)
        public List<TicketData> tickets = new List<TicketData>();
        public List<OrderData> orders = new List<OrderData>();   // 무기 예약 주문
    }

    // 불러온 기록 중 씬 물건(진열대·모루·전당표)에 넣을 부분. GameManager.Start에서 LoadWorld로 넣음
    static Data pending;

    // 불러오기가 끝나기 전에는 저장하지 않음 (덜 불러온 상태로 덮어쓰는 것을 막음)
    public static bool Ready { get; private set; }

    static bool HasLegacy => PlayerPrefs.GetInt("save_exists", 0) == 1;
    public static bool HasSave
    {
        get
        {
            if (HasLegacy || File.Exists(OldPath)) return true;
            for (int i = 0; i <= ManualSlots; i++) if (File.Exists(SlotPath(i))) return true;
            return false;
        }
    }

    // ---------- 저장
    // 자동 저장 (0번 칸)
    // 자동 저장. 에디터 시험 플레이에서는 꺼져 있음 (메뉴 Game2 > 시험 플레이 자동 저장으로 켤 수 있음)
    public static void Save(GameManager gm)
    {
#if UNITY_EDITOR
        if (!EditorAutoSave) return;
#endif
        Write(gm, 0);
    }

#if UNITY_EDITOR
    public const string EditorAutoSaveKey = "Game2_EditorAutoSave";
    public static bool EditorAutoSave => UnityEditor.EditorPrefs.GetBool(EditorAutoSaveKey, false);
#endif

    // ESC 메뉴에서 직접 저장 (1번 칸부터). 자동 저장 칸에는 쓸 수 없음
    public static bool SaveToSlot(GameManager gm, int slot)
    {
        if (slot < 1 || slot > ManualSlots) return false;
        return Write(gm, slot);
    }

    static bool Write(GameManager gm, int slot)
    {
        if (!Ready || gm == null) return false;
        var d = new Data
        {
            gold = gm.gold + AuctionDesk.PendingGold, day = gm.day, night = gm.night, clock = gm.clock,
            weekSales = gm.weekSales, debt = gm.debt, missedWeeks = gm.missedWeeks, lastShadyDay = gm.lastShadyDay, lastGuardDay = gm.lastGuardDay,
            guardDue = gm.guardDue || (CustomerManager.Instance != null && CustomerManager.Instance.Current != null && CustomerManager.Instance.Current.role == CustomerRole.Guard),
            tipWeapon = Characters.tipWeapon != null ? Characters.tipWeapon.name : "", tipDay = Characters.tipDay,
            askDay = gm.askDay, askCount = gm.askCount, honestDay = gm.honestDay, honestCount = gm.honestCount,
            trust = gm.trust, fame = gm.fame, shady = gm.shady,
            trait = gm.trait, repairDay = gm.repairDay, stats = gm.stats, rumors = gm.rumors, fakes = gm.fakes,
            people = gm.people,
            quests = gm.quests, questsDay = gm.questsDay, consignDay = gm.consignDay, bmEvolvedDay = gm.bmEvolvedDay, bmEvolvedCount = gm.bmEvolvedCount, eventDay = gm.eventDay, eventKind = gm.eventKind, eventUsed = gm.eventUsed, locks = gm.locks, bottles = gm.bottles, bottlesOut = gm.bottlesOut, bottleDay = gm.bottleDay, firstDayStep = gm.firstDayStep, tutorialStep = gm.tutorialStep, dayStartGold = gm.dayStartGold, daySold = gm.daySold, dayBought = gm.dayBought, bestProfit = gm.bestProfit, bestDeal = gm.bestDeal, dayMaterials = gm.dayMaterials, yesterdayNet = gm.yesterdayNet, expedition = gm.expedition,
            guildDone = gm.guildDone, guildRank = gm.guildRank, specialWeek = gm.specialWeek, specialOffer = gm.specialOffer,
            savedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            knownPlaces = new List<string>(gm.knownPlaces),
            evolveSeen = new List<string>(gm.evolveSeen),
            chessPlaced = new List<string>(gm.chessPlaced),
        };
        for (int i = 0; i < gm.materialTypes.Count; i++)
        {
            d.stockNames.Add(gm.materialTypes[i].name);
            d.stockCounts.Add(gm.stock[i]);
        }
        foreach (var it in gm.bag) d.bag.Add(ToData(it));
        foreach (var it in gm.shelf) d.shelf.Add(ToData(it));

        var stands = SortedStands();
        for (int i = 0; i < stands.Count; i++)
            if (stands[i].item != null) d.stands.Add(new StandData { index = i, item = ToData(stands[i].item) });

        var anvil = Object.FindAnyObjectByType<EnhanceAnvil>();
        if (anvil != null && anvil.Slot != null) d.anvil = ToData(anvil.Slot);

        var cm = CustomerManager.Instance;
        if (cm != null)
        {
            d.rumorDay = cm.rumorDay;
            foreach (var t in cm.tickets)
                d.tickets.Add(new TicketData { item = ToData(t.item), owner = t.owner, loan = t.loan, repay = t.repay, dueIn = t.dueIn, willReturn = t.willReturn });
            foreach (var o in cm.orders) d.orders.Add(ToData(o));
            // 주문한 무기를 찾으러 와 있는 손님: 주문은 목록에서 빠져 있으므로 같이 저장 (불러오면 그 손님이 다시 옴)
            var visitor = cm.Current;
            if (visitor != null && visitor.pickup)
                d.orders.Add(ToData(visitor.order));
            // 지금 거래 중인 진열품 손님이 있으면 그 물건은 아직 진열대에 있으므로 이미 저장됨
        }

        try
        {
            // 쓰다가 꺼져도 기존 기록이 깨지지 않게 임시 파일에 쓴 뒤 바꿔 끼움
            string path = SlotPath(slot), tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            return true;
        }
        catch (System.Exception e) { Debug.LogWarning($"저장 실패: {e.Message}"); return false; }
    }

    // 저장 칸 내용 (메뉴에 보여 줄 요약용). 비어 있으면 null
    public static Data Peek(int slot)
    {
        string path = SlotPath(slot);
        if (!File.Exists(path)) return null;
        try { return JsonUtility.FromJson<Data>(File.ReadAllText(path)); }
        catch { return null; }
    }

    // 고른 칸을 불러옴: 씬을 다시 열고, 새 GameManager가 그 칸을 읽음
    // (지금 진행은 자동 저장되지 않음. 자동 저장 칸을 불러올 때 지금 상태로 덮어써지는 것을 막기 위해)
    public static void LoadSlotAndRestart(int slot)
    {
        if (Peek(slot) == null) return;
        loadSlot = slot;
        Ready = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // 타이틀의 '게임 시작': 가장 최근에 저장된 칸을 불러옴
    public static void ContinueLatest()
    {
        int best = 0; System.DateTime bestTime = System.DateTime.MinValue;
        for (int i = 0; i <= ManualSlots; i++)
        {
            string path = SlotPath(i);
            if (!File.Exists(path)) continue;
            var t = File.GetLastWriteTime(path);
            if (t > bestTime) { bestTime = t; best = i; }
        }
        loadSlot = best;
    }

    // ---------- 불러오기 (GameManager.Awake): 게임 상태와 가방
    public static void Load(GameManager gm)
    {
        Ready = false;
        pending = null;
        int slot = loadSlot;
        loadSlot = 0;
        FirstDaysGuide.ResetTalk(); // 앞 게임에서 하던 조수의 말이 이어지지 않게
        DailyGoals.ResetDay();
        Characters.tipWeapon = null; Characters.tipDay = -1; // 앞 게임의 쪽지가 남지 않게

        // 칸이 생기기 전 기록(save.json)은 자동 저장 칸으로 옮김
        if (File.Exists(OldPath) && !File.Exists(SlotPath(0)))
            try { File.Move(OldPath, SlotPath(0)); } catch { }

        Data d = Peek(slot);
        if (d == null && slot != 0) d = Peek(0);
        bool legacy = d == null && !File.Exists(SlotPath(0)) && HasLegacy
            && PlayerPrefs.GetInt("save_day", 1) > 1; // 첫날 그대로인 옛 기록은 새 게임으로 (오프닝·튜토리얼부터)
        if (legacy) d = FromLegacy();

        if (d == null)
        {
            gm.GiveStartingKit(); gm.pendingIntro = true;
            Traits.Start(gm, TitleScreen.NewTrait); TitleScreen.NewTrait = Trait.None;
            if (TitleScreen.SkipTutorial) { gm.tutorialStep = FirstDaysGuide.Count; TitleScreen.SkipTutorial = false; } // 튜토리얼 없이 시작
            return;
        } // 새 게임: 시작 물건을 갖고 시작, 시작 이야기 보여 주기

        gm.gold = d.gold;
        gm.day = Mathf.Max(1, d.day);
        gm.night = d.night;
        gm.clock = d.clock > 0 ? d.clock : GameManager.OpenTime;
        gm.weekSales = d.version < 3 ? d.weekSales / 2 : d.weekSales; // 옛 기록은 매출이라 절반만 (세율이 두 배가 되어서)
        gm.debt = d.debt; gm.missedWeeks = d.missedWeeks; gm.lastShadyDay = d.lastShadyDay; gm.lastGuardDay = d.lastGuardDay;
        gm.guardDue = d.guardDue;
        if (!string.IsNullOrEmpty(d.tipWeapon)) { Characters.tipWeapon = gm.FindRecipe(ItemType.Weapon, d.tipWeapon) ?? gm.FindRecipe(ItemType.Goods, d.tipWeapon); Characters.tipDay = d.tipDay; }
        gm.askDay = d.askDay; gm.askCount = d.askCount; gm.honestDay = d.honestDay; gm.honestCount = d.honestCount;
        gm.trust = d.trust; gm.fame = d.fame; gm.shady = d.shady;
        gm.trait = d.trait; gm.repairDay = d.repairDay;
        gm.stats = d.stats ?? new RunStats();
        gm.rumors = d.rumors ?? new Rumors.State();
        gm.fakes = d.fakes ?? new FakeSale.State();
        gm.people = d.people ?? new List<Characters.State>();
        gm.quests = d.quests ?? new List<GuildQuests.Quest>(); gm.questsDay = d.questsDay; gm.consignDay = d.consignDay; gm.bmEvolvedDay = d.bmEvolvedDay; gm.bmEvolvedCount = d.bmEvolvedCount; gm.eventDay = d.eventDay; gm.eventKind = d.eventKind; gm.eventUsed = d.eventUsed; gm.locks = d.locks; gm.bottles = d.bottles; gm.bottlesOut = d.bottlesOut; gm.bottleDay = d.bottleDay; gm.firstDayStep = d.firstDayStep; gm.tutorialStep = d.tutorialStep; gm.dayStartGold = d.dayStartGold; gm.daySold = d.daySold; gm.dayBought = d.dayBought; gm.bestProfit = d.bestProfit; gm.bestDeal = d.bestDeal ?? ""; gm.dayMaterials = d.dayMaterials; gm.yesterdayNet = d.yesterdayNet;
        gm.expedition = d.expedition ?? new GuildExpeditionLeader.State();
        gm.guildDone = d.guildDone; gm.guildRank = d.guildRank; gm.specialWeek = d.specialWeek; gm.specialOffer = d.specialOffer;
        gm.knownPlaces.Clear();
        gm.knownPlaces.AddRange(d.knownPlaces);
        gm.evolveSeen.Clear();
        if (d.evolveSeen != null) gm.evolveSeen.AddRange(d.evolveSeen);
        gm.chessPlaced.Clear();
        if (d.chessPlaced != null) gm.chessPlaced.AddRange(d.chessPlaced);
        for (int i = 0; i < d.stockNames.Count; i++)
        {
            int idx = gm.MaterialIndex(d.stockNames[i]);
            if (idx >= 0) gm.stock[idx] = d.stockCounts[i];
        }

        gm.bag.Clear();
        var overflow = new List<Item>(); // 가방이 작아져(옛 기록) 안 들어가는 물건은 가판대로 옮김
        for (int i = 0; i < d.bag.Count; i++)
        {
            var it = FromData(gm, d.bag[i]);
            if (it == null) continue; // 없어진 아이템 종류는 건너뜀
            if (!gm.Fits(it, it.x, it.y, it.rotated, null)) { if (!gm.CanFit(it)) { overflow.Add(it); continue; } gm.AddItem(it); }
            else gm.bag.Add(it);
        }
        gm.shelf.Clear();
        for (int i = 0; i < d.shelf.Count; i++)
        {
            var it = FromData(gm, d.shelf[i]);
            if (it == null) continue;
            if (!gm.Fits(it, it.x, it.y, it.rotated, null, gm.shelf)) { if (!gm.AddToShelf(it)) continue; }
            else gm.shelf.Add(it);
        }
        foreach (var it in overflow) gm.AddToShelf(it);
        pending = d;
        // 옛 방식(PlayerPrefs) 기록에는 물건이 없음 → 시작 물건을 줌 (안 주면 첫날 팔 게 없음)
        if (legacy && gm.bag.Count == 0) gm.GiveStartingKit();
    }

    // ---------- 불러오기 (GameManager.Start): 씬 물건들. 모든 Awake·OnEnable이 끝난 뒤라 진열대 목록이 채워져 있음
    public static void LoadWorld(GameManager gm)
    {
        var d = pending;
        pending = null;
        if (d != null)
        {
            var stands = SortedStands();
            foreach (var s in d.stands)
            {
                var it = FromData(gm, s.item);
                if (it != null && s.index >= 0 && s.index < stands.Count) stands[s.index].Put(it);
            }

            var anvilItem = FromData(gm, d.anvil);
            var anvil = Object.FindAnyObjectByType<EnhanceAnvil>();
            if (anvilItem != null && anvil != null) anvil.Restore(anvilItem);
            else if (anvilItem != null) gm.AddToShelf(anvilItem); // 강화를 뺐으면 모루 위 물건은 가판대로

            var cm = CustomerManager.Instance;
            if (cm != null)
            {
                cm.rumorDay = d.rumorDay;
                cm.tickets.Clear();
                foreach (var t in d.tickets)
                {
                    var it = FromData(gm, t.item);
                    if (it == null) continue;
                    cm.tickets.Add(new PawnTicket { item = it, owner = t.owner, loan = t.loan, repay = t.repay, dueIn = t.dueIn, willReturn = t.willReturn });
                }
                cm.orders.Clear();
                if (d.orders != null)
                    foreach (var o in d.orders)
                        if (gm.FindRecipe(o.noble ? ItemType.Treasure : ItemType.Weapon, o.weapon) != null) cm.orders.Add(new ItemOrder { noble = o.noble, weapon = o.weapon, level = Features.Enhance ? o.level : 0, owner = o.owner, dueDay = o.dueDay, priceFactor = o.priceFactor }); // 강화를 뺐으면 보통 무기 주문으로
            }
        }
        Ready = true;
    }

    // 새 게임: 자동 저장 기록만 삭제 (직접 저장한 칸은 남겨 둠)
    public static void Delete()
    {
        loadSlot = 0;
        if (File.Exists(SlotPath(0))) File.Delete(SlotPath(0));
        if (File.Exists(OldPath)) File.Delete(OldPath);
        foreach (var k in new[] { "save_exists", "save_gold", "save_day", "save_night", "save_known" }) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
    }

    // ---------- 도우미
    static List<DisplayStand> SortedStands()
    {
        var list = new List<DisplayStand>(DisplayStand.All);
        list.Sort((a, b) =>
        {
            Vector3 p = a.transform.position, q = b.transform.position;
            return p.z != q.z ? p.z.CompareTo(q.z) : p.x != q.x ? p.x.CompareTo(q.x) : p.y.CompareTo(q.y);
        });
        return list;
    }

    public static ItemData ToData(Item it) => new ItemData
    {
        recipe = it.recipe.name, type = it.recipe.type, level = it.level, count = it.count,
        stolen = it.stolen, originKnown = it.originKnown, fake = it.fake, appraised = it.appraised, suspect = it.suspect, certified = it.certified, x = it.x, y = it.y, rotated = it.rotated, cost = it.cost, look = it.look, mark = it.mark, maker = it.maker, markSeed = it.markSeed, quality = it.quality, inner = it.inner,
    };

    public static Item FromData(GameManager gm, ItemData d)
    {
        if (d == null || string.IsNullOrEmpty(d.recipe)) return null;
        var r = gm.FindRecipe(d.type, d.recipe);
        if (r == null) return null;
        var it = new Item(r, d.level) { count = d.count, stolen = d.stolen, originKnown = d.originKnown, fake = d.fake, appraised = d.appraised, suspect = d.suspect, certified = d.certified, x = d.x, y = d.y, rotated = d.rotated, cost = d.cost, look = d.look, mark = d.mark, maker = d.maker, markSeed = d.markSeed, quality = d.quality, inner = d.inner };
        if (it.cost < 0) it.cost = it.SellPrice; // 들인 돈 기록 전의 옛 물건: 지금 시세로 침
        return it;
    }

    // 예전 PlayerPrefs 기록 → 새 형식 (골드·날짜·낮밤·알게 된 장소·재료만 있었음)
    static Data FromLegacy()
    {
        var d = new Data
        {
            gold = PlayerPrefs.GetInt("save_gold", 100),
            day = PlayerPrefs.GetInt("save_day", 1),
            night = PlayerPrefs.GetInt("save_night", 0) == 1,
        };
        foreach (var p in PlayerPrefs.GetString("save_known", "").Split('|')) if (p != "") d.knownPlaces.Add(p);
        var gm = GameManager.Instance;
        if (gm != null)
            foreach (var m in gm.materialTypes)
            {
                d.stockNames.Add(m.name);
                d.stockCounts.Add(PlayerPrefs.GetInt("save_mat_" + m.name, 0));
            }
        return d;
    }
}
