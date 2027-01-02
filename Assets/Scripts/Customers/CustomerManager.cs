using System.Collections.Generic;
using UnityEngine;

// 손님을 한 명씩 가게 앞(카운터)으로 보냄. 손님 종류는 CustomerTypes에 정의
// 전당표(맡아 둔 물건)도 여기서 관리
public class CustomerManager : MonoBehaviour
{
    public static CustomerManager Instance { get; private set; }

    public Transform spot;                               // 손님이 서는 자리 (카운터 앞)
    public Vector3 entrance = new Vector3(13f, 0f, -7f); // 손님이 나타나고 사라지는 곳
    public const float PawnInterest = 0.2f;              // 전당 이자 (빌려준 돈의 20%)
    public const int PawnDaysMin = 2, PawnDaysMax = 4;   // 며칠 뒤에 찾으러 오는지
    public const int MaxPawns = 3;                       // 한 번에 맡을 수 있는 물건 수 (꽉 차면 전당 손님이 안 옴)
    [Range(0, 1)] public float pawnReturnChance = 0.7f;  // 전당 손님이 찾으러 올 확률
    [Range(0, 1)] public float displayBuyerChance = 0.4f; // 진열품이 있을 때 그걸 사러 오는 손님 확률

    // 소문 손님: 정해진 날짜부터 가게에 와서 처음 듣는 장소를 알려 줌. 이야기를 들어야 그 장소에 갈 수 있음
    // 하루에 한 번, 그날 첫 손님으로 옴. 돌려보내면 다음 날 또 옴
    [System.Serializable]
    public class PlaceRumor
    {
        public string place;        // 알려 줄 장소 (이동 메뉴 이름과 같아야 함)
        public int fromDay = 3;     // 며칠째부터 오는지
        public string typeName;     // 손님 종류
        public string displayName;  // 손님 이름
        public Color color = Color.gray;
        [TextArea] public string text; // 들려주는 이야기
    }

    [Range(0, 1)] public float characterChance = 0.25f; // 손님이 올 때 인물이 대신 올 확률 (하루 한 명까지)

    public List<PlaceRumor> rumors = new List<PlaceRumor>
    {
        new PlaceRumor { place = "도박장", fromDay = 3, typeName = "소문 손님", displayName = "수상한 도박꾼", color = new Color(0.45f, 0.2f, 0.5f),
            text = "이봐 주인장, 밤에 뒷골목으로 가 본 적 있어?\n운만 좋으면 하룻밤에 큰돈을 버는 도박장이 있다네" },
        new PlaceRumor { place = "경매장", fromDay = 5, typeName = "소문 손님", displayName = "경매 중개인", color = new Color(0.75f, 0.6f, 0.2f),
            text = "좋은 물건을 다루시는군요. 귀한 물건은 경매장에서 거래됩니다\n귀한 보물과 많이 강화한 무기도 가끔 나오지요. 한번 들러 보세요" },
    };

    public Customer Current { get; private set; }
    public readonly List<PawnTicket> tickets = new List<PawnTicket>();
    public readonly List<ItemOrder> orders = new List<ItemOrder>(); // 귀한 손님의 의뢰 (NobleOrders) · 무기 예약 주문
    public const int MaxOrders = 2;                                 // 한 번에 받을 수 있는 주문 수

    bool nextRequested;
    [System.NonSerialized] public bool arriveNow; // 다음 손님은 걸어오지 않고 이미 카운터 앞에 서 있음 (오프닝 뒤 첫 손님)
    [System.NonSerialized] public int rumorDay; // 소문 손님이 마지막으로 온 날 (저장됨)
    string lastType;
    // 오늘 온 손님 종류·이름 (같은 사람이 하루에 몇 번씩 오지 않게: 많이 온 종류는 덜 뽑고, 이름은 오늘 안 온 사람부터)
    readonly Dictionary<string, int> todayTypes = new Dictionary<string, int>();
    readonly HashSet<string> todayNames = new HashSet<string>();
    int todayDay = -1;
    void ResetToday() { var gm = GameManager.Instance; if (gm != null && gm.day != todayDay) { todayDay = gm.day; todayTypes.Clear(); todayNames.Clear(); } }
    string PickName(CustomerTypes.Def def, bool record = true)
    {
        ResetToday();
        var names = System.Array.FindAll(def.names, n => !orders.Exists(o => o.owner == n)); // 부탁하고 돌아간 귀족은 약속한 날에만 (한 번에 3명까지라 늘 남음)
        var fresh = System.Array.FindAll(names, n => !todayNames.Contains(n));
        var pool = fresh.Length > 0 ? fresh : names;
        string name = pool[Random.Range(0, pool.Length)];
        if (record) RecordToday(def.type, name);
        return name;
    }
    void RecordToday(string type, string name)
    {
        ResetToday();
        todayNames.Add(name);
        todayTypes[type] = (todayTypes.TryGetValue(type, out var k) ? k : 0) + 1;
    }
    TextMesh labelTemplate;
    public TextMesh LabelTemplate => labelTemplate; // 검에 새기는 이름 (WeaponLooks.Inscribe)
    bool lastCallWarned;
    // 카운터가 빈 뒤 다음 손님이 알아서 들어오기까지 걸리는 시간 (초). '다음 손님'을 누르면 기다리지 않고 바로 부름
    public const float AutoNextDelay = 4f;
    float emptyTimer;
    Customer leaver; // 방금 거래를 끝내고 돌아서는 손님
    public float NextIn => Mathf.Max(0f, AutoNextDelay - emptyTimer); // 다음 손님이 오기까지 남은 시간

    void Awake() { Instance = this; gameObject.AddComponent<EmptyBottles>(); }

    void Start()
    {
        labelTemplate = FindAnyObjectByType<TextMesh>(); // 한글 폰트가 설정된 씬 글씨(달력 등)를 말풍선 틀로 사용
    }

    // 가게가 영업 중이면 카운터가 빈 뒤 AutoNextDelay초 지나 다음 손님이 알아서 들어옴 ('다음 손님'을 누르면 바로)
    void Update()
    {
        var gm = GameManager.Instance;
        // 마감 시각(오후 5시)이 지나면 새 손님은 안 받음. 지금 손님이 떠나면 자동으로 문을 닫음
        if (TradePanel.IsOpen && gm != null && gm.AfterHours)
        {
            if (Current == null)
            {
                nextRequested = false;
                TradePanel.Instance.Close();
                gm.ShowMessage($"{GameManager.CloseHourText}가 지나 가게 문을 닫았어요. {GameManager.NightHint}", 3f);
                return;
            }
            if (!lastCallWarned) { lastCallWarned = true; gm.ShowMessage($"{GameManager.CloseHourText}예요. 지금 손님이 오늘 마지막 손님이에요", 3f); }
        }
        else lastCallWarned = false;

        if (gm != null && gm.guardDue && Current == null && TradePanel.IsOpen) nextRequested = true; // 불러오기 전에 와 있던 경비병은 기다리지 않고 바로 옴

        // 카운터가 비어 있으면 잠시 뒤 다음 손님을 부름 (조수가 말하는 동안·일시정지 중에는 시간이 안 감)
        if (Current == null && TradePanel.IsOpen && !nextRequested)
        {
            if (!FirstDaysGuide.Talking) emptyTimer += Time.deltaTime;
            if (emptyTimer >= AutoNextDelay && !TownTalk.Busy) nextRequested = true;
        }
        else emptyTimer = 0f;

        if (Current == null && nextRequested && TradePanel.IsOpen)
        {
            nextRequested = false;
            emptyTimer = 0f;
            if (leaver != null) leaver.HurryOut();
            gm.PassMinutes(GameManager.MinutesPerCustomer); // 손님을 맞는 데 드는 시간
            Spawn();
        }
    }

    public void CallNext() => nextRequested = true;

    // 거래 완료/거절 → 손님 퇴장
    public void Finish(string line, Face face = Face.Plain)
    {
        if (Current == null) return;
        Current.Leave(line, face);
        leaver = Current;
        Current = null;
    }

    // 전당 손님에게 돈을 빌려주고 물건을 맡음
    public PawnTicket AcceptPawn(Customer c)
    {
        var t = new PawnTicket
        {
            item = c.offer,
            owner = c.displayName,
            loan = c.askPrice,
            repay = Mathf.RoundToInt(c.askPrice * (1 + PawnInterest)),
            dueIn = Random.Range(PawnDaysMin, PawnDaysMax + 1), // 며칠 뒤 (아침마다 OnMorning에서 하루씩 줄어듦)
            willReturn = !c.offer.fake && Random.value < pawnReturnChance, // 가짜를 맡긴 손님은 안 옴
        };
        tickets.Add(t);
        return t;
    }

    // 모험가의 무기 예약 주문을 받음
    public void AcceptOrder(Customer c)
    {
        c.order.owner = c.displayName;
        orders.Add(c.order);
    }

    // 아침마다: 맡아 둔 물건의 남은 날을 하루 줄임 (0이 되면 그날 찾으러 오거나 가게 소유가 됨)
    public void OnMorning()
    {
        // 어제 돌아가던 손님은 치움 (하루를 빨리 마치면 말풍선이 아침까지 떠 있었음)
        foreach (var c in FindObjectsByType<Customer>()) if (c != Current) Destroy(c.gameObject);
        foreach (var t in tickets) if (t.dueIn > 0) t.dueIn--;
    }

    // 가게를 열기 전부터 카운터 앞에 와서 기다리는 손님 (오프닝 뒤 첫 손님). 걸어오지 않고 이미 서 있음
    public void SpawnWaiting()
    {
        arriveNow = true;
        Spawn();
    }

    void Spawn()
    {
        var gm = GameManager.Instance;
        bool guard = gm.guardDue | FakeSale.GuardComes(gm); // 저장할 때 와 있던 경비병, 신고를 받은 경비병이 가장 먼저
        gm.guardDue = false;

        // 1) 기한이 된 전당표 처리: 찾으러 오거나, 안 오면 물건이 가게 소유
        PawnTicket due = null;
        foreach (var t in tickets.ToArray())
        {
            if (t.dueIn > 0) continue;
            if (t.willReturn) { if (!guard) due ??= t; continue; }
            t.item.cost = t.loan; // 빌려준 돈이 곧 들인 돈
            if (gm.AddToShelf(t.item)) // 가게 소유가 된 물건은 가판대로
            {
                tickets.Remove(t);
                gm.ShowMessage($"{Josa.I(t.owner)} 오지 않아 {Josa.I(t.item.Name)} 가게 소유가 됐어요");
            }
        }

        // 2) 약속한 날이 된 주문: 그 손님이 물건을 사러 옴 (귀한 손님은 오후에)
        var order = due == null && !guard ? orders.Find(o => o.noble ? NobleOrders.ComesNow(o, gm) : o.dueDay <= gm.day) : null;

        Customer c = null;
        var sold = due == null && !guard && order == null ? FakeSale.Due(gm) : null; // 속아서 산 가품을 들고 온 손님
        if (sold != null)
        {
            c = CreateBody(CustomerTypes.All.Find(d => d.type == sold.type)?.color ?? Color.gray);
            if (FakeSale.Setup(c, sold, gm)) RecordToday(sold.type, sold.who);
            else { Destroy(c.gameObject); c = null; }
        }
        var rumor = guard || !Features.Travel || rumorDay == gm.day ? null : rumors.Find(r => !gm.Knows(r.place) && gm.day >= r.fromDay);
        if (c != null) { }
        else if (order != null)
        {
            var def = CustomerTypes.All.Find(d => d.type == (order.noble ? "귀족" : "모험가"));
            c = CreateBody(def.color);
            c.typeName = def.type;
            c.rank = 1; // 예약 주문은 숙련 모험가가 함
            c.displayName = order.owner;
            c.role = CustomerRole.Buyer;
            c.wantText = $"{(order.noble ? "부탁한" : "주문한")} {order.Name}";
            c.wants = order.Matches;
            c.priceFactor = order.priceFactor;
            c.maxFactor = order.priceFactor * 1.1f;
            c.walkOffBase = 0.2f; c.walkOffStep = 0.3f;
            c.order = order; c.pickup = true;
            c.remark = order.noble ? "(약속한 날)" : "(예약 주문)";
            if (order.noble) c.pitch = order.Ready(gm) ? $"부탁한 {Josa.Eun(order.Name)} 구했소?" : $"부탁한 {Josa.Eul(order.Name)} 찾으러 왔소. 구해 두었소?";
            RecordToday(def.type, order.owner); // 물건을 찾아간 손님이 같은 날 또 오지 않게
            orders.Remove(order); // 이번에 못 주면 주문은 끝 (신뢰 감소)
        }
        else if (due == null && rumor != null)
        {
            c = CreateBody(rumor.color);
            c.role = CustomerRole.Rumor;
            c.typeName = rumor.typeName;
            c.displayName = rumor.displayName;
            c.rumorPlace = rumor.place;
            c.rumorText = rumor.text;
            rumorDay = gm.day; // 하루에 한 번만 옴 (돌려보내면 다음 날 다시 옴)
        }
        else if (due != null)
        {
            c = CreateBody(new Color(0.65f, 0.55f, 0.45f));
            c.role = CustomerRole.Redeem;
            c.typeName = "전당 손님";
            c.displayName = due.owner;
            c.ticket = due;
        }
        else if (!guard && EmptyBottles.CollectorComes(gm))
        {
            c = CreateBody(new Color(0.3f, 0.5f, 0.45f));
            c.role = CustomerRole.Collector;
            c.typeName = "상인";
            c.displayName = "빈 병 수거 상인";
            c.pitch = "빈 병 삽니다! 모아 둔 병 있으면 주세요";
            gm.bottleDay = gm.day; // 하루에 한 번. 돌려보내면 다음 주에 다시 옴
        }
        else
        {
            var first = guard ? null : FirstDayType(gm);
            var who = first == null && !guard ? Characters.PickVisitor(gm, characterChance) : null;
            if (first != null)
            {
                // 첫날 정해진 손님 (시작 물건으로 사고팔기를 배우게)
                var def = CustomerTypes.All.Find(d => d.type == first);
                c = CreateBody(def.color);
                c.displayName = PickName(def);
                CustomerTypes.Setup(c, def.type, gm, gm.firstDayStep == 0 ? 1 : 0); // 첫 손님은 숙련, 나머지는 초보 모험가
                lastType = def.type;
                SetupFirstDay(c, gm);
            }
            else if (who != null)
            {
                // 다시 찾아오는 인물
                c = CreateBody(who.color);
                c.displayName = who.displayName;
                CustomerTypes.Setup(c, who.customerType, gm);
                WantWhatWeHave(c, who.customerType, gm);
                c.character = who.id;
                if (who.id == "왕녀") c.royal = true; // 왕녀는 귀족처럼 거래하지만 변장한 왕족 (흥정 없이 팔면 사례)
                lastType = who.customerType;
                Characters.MarkVisit(gm, who);
                Characters.ApplyPerks(c, gm);
            }
            else
            {
                // 첫 며칠(튜토리얼 동안)은 살 물건이 인벤토리에 하나도 없는 사는 손님은 다시 뽑음 (계속 돌려보내기만 하지 않게)
                for (int tries = 0; ; tries++)
                {
                    var def = guard ? CustomerTypes.All.Find(d => d.type == "경비병") : PickType(gm);
                    c = CreateBody(def.color);
                    c.displayName = PickName(def, false); // 다시 뽑을 수도 있어서 기록은 고른 뒤에
                    CustomerTypes.Setup(c, def.type, gm);
                    lastType = def.type;
                    PreferBuyer(c, def.type, gm);
                    WantWhatWeHave(c, def.type, gm);
                    TryMakeDisplayBuyer(c);
                    RefillWhenLow(c, def.type, gm);
                    if (tries >= 8 || !NothingToSell(c, gm)) break;
                    if (c.display != null) { c.display.reserved = false; c.display = null; }
                    Destroy(c.gameObject);
                }
                Rumors.Bring(c, gm, todayNames.Contains); // 소문과 이어지는 물건
                RecordToday(lastType, c.displayName);
                if (c.role == CustomerRole.Guard) { gm.lastGuardDay = gm.day; gm.ShowMessage(gm.fakes.report > 0 ? "신고를 받은 경비병이 찾아왔어요!" : "경비병이 장물을 찾으러 들이닥쳤어요!", 4f); }
                Characters.ApplyPerks(c, gm);
            }
        }

        DayEvents.ApplyToCustomer(c, GameManager.Instance); // 축제 날이면 사는 손님 값 올림
        NobleOrders.MaybeAsk(c, gm); // 찾는 보물이 없는 귀족은 구해 달라고 부탁
        CustomerTypes.TellStory(c, gm); // 찾는 물건이 다 정해진 뒤에 사정 대사
        c.LayOut(); // 팔러 온 손님이 가져온 물건들을 손님 쪽 카운터에
        CustomerBody.Dress(c);
        if (EmptyBottles.Drinks(c, gm)) DrinkingBottle.Give(c); // 병나발을 불며 오는 손님

        // 말풍선
        var bubble = Instantiate(labelTemplate.gameObject).GetComponent<TextMesh>();
        bubble.name = "Bubble";
        bubble.anchor = TextAnchor.LowerCenter;
        bubble.alignment = TextAlignment.Center;
        bubble.characterSize = 0.04f; bubble.fontSize = 64; bubble.color = Color.white; // 틀이 달력 글씨여도 똑같이 보이게
        bubble.GetComponent<MeshRenderer>().enabled = true; // 틀이 숨겨진 가까이 이름일 수도 있음
        bubble.GetComponent<MeshRenderer>().material.SetFloat("_Shadow", 0.8f); // 구름·밝은 하늘 앞에서도 이름이 읽히게
        bubble.transform.SetParent(c.transform, false);
        bubble.transform.localPosition = new Vector3(0, 1.1f, 0);
        bubble.transform.rotation = Quaternion.LookRotation(Vector3.right); // 가게 안쪽(서쪽)에서 읽히도록
        bubble.transform.localScale = Vector3.one * 0.55f;

        c.Init(spot.position + Vector3.up, entrance + Vector3.up, bubble);
        Current = c;
        if (arriveNow) { arriveNow = false; c.ArriveNow(); }
    }

    // ---- 첫날 손님 순서: ① 숙련 모험가가 숏소드(FirstDaysGuide.FirstWant)를 사러 → ② 초보 모험가가 싸게 팔러 (그다음부터는 보통 손님)
    // 시작 물건이 가방에 없으면 그 손님은 건너뜀. 순서는 GameManager.firstDayStep (저장됨)
    static bool IsBase(Item i, string name) => i != null && (i.recipe.name == name || (i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == name));
    // 가방이나 모루 위에 있는가 (튜토리얼에서 검을 모루에 올려 둔 채 가게를 열 수도 있음)
    static bool HasBase(GameManager gm, string name)
    {
        if (gm.AnyOwned(i => IsBase(i, name))) return true;
        var anvil = FindAnyObjectByType<EnhanceAnvil>(FindObjectsInactive.Include);
        return anvil != null && IsBase(anvil.Slot, name);
    }

    // 초보에게 위험하거나 초반엔 못 맞추는 손님: 튜토리얼이 끝나고 이 날부터 옴
    public const int ShadyFromDay = 5, RichFromDay = 8, GuardFromDay = 5;
    const int GuardGapStolen = 3; static int GuardGap => Traits.Has(Trait.Forger) ? 5 : 7; // 경비병은 적어도 이만큼 날이 지나야 다시 옴 (가게에 장물이 있으면 냄새를 맡고 더 자주)
    public static bool Unlocked(GameManager gm, string type)
    {
        // 전당 손님은 둘째 날 조수가 전당을 알려 준 뒤부터 (그 전엔 설명 없이 와서 전당 안내 단계가 건너뛰어졌음)
        int from = type == "도적" ? ShadyFromDay : type == "귀족" ? RichFromDay : type == "경비병" ? GuardFromDay : 0;
        return from == 0 || (FirstDaysGuide.BasicsOver(gm) && gm.day >= from);
    }

    // 튜토리얼 동안: 사는 손님인데 인벤토리에 그 손님이 살 물건이 하나도 없음 (진열대를 보고 온 손님은 빼고)
    static bool NothingToSell(Customer c, GameManager gm) =>
        !FirstDaysGuide.BasicsOver(gm) && c.role == CustomerRole.Buyer && c.display == null && !gm.AnyOwned(i => c.Accepts(i) && !FirstDaysGuide.Reserved(i));

    // 사러 온 손님이 찾는 물건이 가게에 없으면, 이 확률로 가게에 있는 물건의 소문을 듣고 온 것으로 바꿈 (그대로 두면 열에 여섯이 빈손으로 돌아갔음)
    public const float StockedChance = 0.7f; // 열에 일곱쯤이 가게에 있는 물건을 찾음
    public const float MoreBuyers = 0.25f; // 팔러 온 손님을 이 확률로 사러 온 손님으로 다시 뽑음 (사러 오는 손님이 적다는 의견으로 늘림)
    static void PreferBuyer(Customer c, string type, GameManager gm)
    {
        if (c.role != CustomerRole.Seller || !FirstDaysGuide.BasicsOver(gm) || DayEvents.IsCaravan(gm) || LowStock(gm) || Random.value >= MoreBuyers) return; // 상단이 온 날엔 팔러 오는 손님이 많아야 함
        for (int k = 0; k < 20 && c.role == CustomerRole.Seller; k++) { c.offer = null; c.remark = ""; CustomerTypes.Setup(c, type, gm); }
    }
    // 재고가 적은 날: 찾는 물건이 없는 사는 손님을 이 확률로 팔러 온 손님으로 바꿈 (물건이 떨어지면 하루 종일 빈손으로만 보내던 것을 막음)
    public const int LowStockAt = 8;
    public const float RefillChance = 0.6f;
    static bool LowStock(GameManager gm) => gm.AllOwned(i => !i.KnownFake).Count + DisplayStand.All.FindAll(s => s.item != null).Count < LowStockAt;
    static void RefillWhenLow(Customer c, string type, GameManager gm)
    {
        if (c.role != CustomerRole.Buyer || c.display != null || !FirstDaysGuide.BasicsOver(gm) || !LowStock(gm) || HasFor(c, gm) || Random.value >= RefillChance) return;
        if (gm.treasures.Exists(t => c.wants(new Item(t)))) return; // 보물을 찾는 귀족은 그대로 (구해 달라고 부탁함: NobleOrders)
        for (int k = 0; k < 20 && c.role != CustomerRole.Seller; k++) { c.offer = null; c.remark = ""; CustomerTypes.Setup(c, type, gm); }
    }
    static bool HasFor(Customer c, GameManager gm) => gm.AnyOwned(i => c.Accepts(i) && !i.KnownFake);
    static void WantWhatWeHave(Customer c, string type, GameManager gm)
    {
        if (c.role != CustomerRole.Buyer || !FirstDaysGuide.BasicsOver(gm) || HasFor(c, gm) || Random.value >= StockedChance) return;
        for (int k = 0; k < 12 && !(c.role == CustomerRole.Buyer && HasFor(c, gm)); k++) Redo();
        for (int k = 0; k < 40 && c.role != CustomerRole.Buyer; k++) Redo(); // 맞는 게 없어도 사는 손님인 것은 그대로
        if (!HasFor(c, gm)) CustomerTypes.WantOwned(c, gm); // 아무도 잘 안 찾는 물건(리넨 천·장작 등)만 있어도 팔 곳이 생기게
        void Redo() { c.offer = null; c.remark = ""; CustomerTypes.Setup(c, type, gm); }
    }

    string FirstDayType(GameManager gm)
    {
        if (gm.day == 2 && gm.firstDayStep <= 3)
        {
            // 둘째 날 첫 손님: 강화 무기를 사러 오는 초보 모험가 (어젯밤 강화한 무기를 팔 곳). 강화 무기가 없으면 건너뜀
            if (gm.AnyOwned(i => i.recipe.type == ItemType.Weapon && i.level > 0 && !i.fake)) { gm.firstDayStep = 3; return "모험가"; }
            gm.firstDayStep = 4;
        }
        // 둘째 날 다음 손님이던 전당 손님은 지금 안 나옴: 전당 단계는 건너뜀
        if (gm.day == 2 && gm.firstDayStep == 4) gm.firstDayStep = 5;
        // 둘째 날 손님: 녹슬거나 이 빠진 검을 멀쩡한 값에 팔러 옴 (살펴보고 깎는 법을 배움)
        if (gm.day == 2 && gm.firstDayStep == 5)
        {
            if (gm.weapons.Exists(w => w.name == FlawWeapon)) return "모험가";
            gm.firstDayStep = 6;
        }
        if (gm.day != 1) return null;
        while (gm.firstDayStep < 3)
        {
            int s = gm.firstDayStep;
            if (s == 0 && HasBase(gm, FirstDaysGuide.FirstWant)) return "모험가";
            if (s == 1) return "모험가";
            gm.firstDayStep++; // 가진 게 없으면 건너뜀
        }
        return null;
    }

    const string FlawWeapon = "숏소드";
    void SetupFirstDay(Customer c, GameManager gm)
    {
        int s = gm.firstDayStep++;
        if (s == 5)
        {
            var sword = new Item(gm.weapons.Find(w => w.name == FlawWeapon));
            WeaponLooks.SetPlainFlaw(sword, "Rust", "Chip");
            sword.qualityHidden = true; sword.ownerKnows = false; // 손님은 흠을 모름
            c.role = CustomerRole.Seller; c.flawLesson = true;
            c.wants = null; c.wantText = null; c.more.Clear();
            c.offer = sword; c.remark = "";
            c.askPrice = sword.recipe.sellPrice; // 멀쩡한 검 값
            c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * 0.47f)); // 흠을 짚으면 여기서 또 절반 (Customer.FlawFound): 절반 값을 부르면 바로 받아 줌
            c.walkOffBase = 0.05f; c.walkOffStep = 0.1f;
            return;
        }
        if (s == 4)
        {
            // 튜토리얼 전당 손님: 진짜 물건, 지금 가진 돈으로 빌려줄 수 있는 값
            for (int k = 0; k < 20 && c.offer == null; k++) CustomerTypes.Setup(c, "전당 손님", gm);
            c.offer.fake = false;
            c.askPrice = Mathf.Clamp(c.askPrice, 5, Mathf.Max(5, gm.gold / 2));
            c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * 0.8f));
            c.walkOffBase = 0.05f; c.walkOffStep = 0.15f;
            return;
        }
        if (s == 3)
        {
            c.role = CustomerRole.Buyer;
            c.offer = null;
            c.wantText = "아무 무기"; // 손님은 강화를 미리 모름. 어젯밤 강화한 무기를 내밀면 손님이 알아보고 강화 값을 쳐 주는 걸 배움
            c.wants = i => i.recipe.type == ItemType.Weapon;
            c.preferBag = true; // 아무 +1 무기나 사지만, 어젯밤 강화해 인벤토리로 돌려받은 무기를 가판대의 창+1보다 먼저 사 감
            c.priceFactor = Random.Range(1.1f, 1.25f);
            c.maxFactor = c.priceFactor * 1.15f;
            c.walkOffBase = 0.05f; c.walkOffStep = 0.15f;
            c.remark = "(첫 모험 준비 중)";
            return;
        }
        if (s == 1)
        {
            // 초보 모험가는 물건을 싸게 팔러 옴 (가끔 무기를 사러 오는 경우는 첫날엔 빼기)
            for (int k = 0; k < 20 && c.role != CustomerRole.Seller; k++) { c.remark = ""; CustomerTypes.Setup(c, "모험가", gm, 0); }
            return;
        }
        string want = FirstDaysGuide.FirstWant;
        c.role = CustomerRole.Buyer;
        c.offer = null;
        c.wantText = want;
        c.wants = i => i.recipe.name == want || (i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == want);
        c.priceFactor = Random.Range(1.3f, 1.5f);
        c.maxFactor = c.priceFactor * 1.15f;
        c.walkOffBase = 0.05f; c.walkOffStep = 0.15f;
    }

    // 진열대에 물건이 있으면 일정 확률로 그 물건을 보고 사러 온 손님으로 바꿈
    // (경비병·거지·전당 손님은 그대로. 진열품 값은 시세의 100~130%)
    void TryMakeDisplayBuyer(Customer c)
    {
        if (c.role == CustomerRole.Guard || c.role == CustomerRole.Beggar || c.role == CustomerRole.Pawn) return;
        if (Random.value > displayBuyerChance) return;
        var stand = DisplayStand.PickFree();
        if (stand == null) return;

        var item = stand.item;
        stand.reserved = true;
        c.display = stand;
        c.role = CustomerRole.Buyer;
        c.offer = null;
        c.royal = false;
        c.remark = "(진열대 보고 왔어요)";
        c.wantText = $"진열된 {item.Name}";
        c.wants = i => i == item;
        c.priceFactor = Random.Range(1.0f, 1.3f);
        c.maxFactor = c.priceFactor * Random.Range(1.1f, 1.3f);
        c.walkOffBase = 0.2f; c.walkOffStep = 0.25f;
    }

    Customer CreateBody(Color color)
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(body.GetComponent<Collider>());
        body.name = "Customer";
        body.transform.position = entrance + Vector3.up;
        Paint.Set(body, color);
        return body.AddComponent<Customer>();
    }

    // 가중치 랜덤. 바로 전과 같은 종류는 제외, 장물·유통 금지 물건을 갖고 있으면 경비병이 더 자주 옴
    CustomerTypes.Def PickType(GameManager gm)
    {
        bool hasStolen = gm.AnyOwned(s => s.stolen || s.Contraband)
                      || DisplayStand.All.Exists(s => s.item != null && (s.item.stolen || s.item.Contraband));

        int total = 0;
        foreach (var d in CustomerTypes.All) total += Weight(d, hasStolen);
        int roll = Random.Range(0, total);
        foreach (var d in CustomerTypes.All)
        {
            roll -= Weight(d, hasStolen);
            if (roll < 0) return d;
        }
        return CustomerTypes.All[0];
    }

    int Weight(CustomerTypes.Def d, bool hasStolen)
    {
        if (d.type == lastType || d.weight <= 0) return 0; // 등장 빈도 0인 손님(사기꾼·전당 손님)은 안 옴 (아래 Max(1, …) 때문에 가끔 나왔음)
        // 10배로 키워서 계산 (평판 배수가 소수라서)
        var gm = GameManager.Instance;
        if (!Unlocked(gm, d.type)) return 0; // 아직 안 오는 손님
        if (d.type == "경비병" && gm.day - gm.lastGuardDay < (hasStolen ? GuardGapStolen : GuardGap)) return 0; // 온 지 얼마 안 됨
        if (d.type == "전당 손님" && tickets.Count >= MaxPawns) return 0; // 맡을 자리가 없음
        float w = d.weight * 10f * Characters.WeightMul(gm, d.type) * Reputation.CustomerMul(gm, d.type) * DayEvents.WeightMul(gm, d.type) * CustomerTypes.DayMul(gm, d.type); // 날짜 · 인물 효과 · 평판 효과 · 상단 도착
        ResetToday();
        if (todayTypes.TryGetValue(d.type, out var seen)) w /= 1 + 0.5f * seen; // 오늘 많이 온 종류일수록 덜 뽑음
        if (d.type == "경비병" && hasStolen) w *= 3;
        return Mathf.Max(1, Mathf.RoundToInt(w));
    }

    // 맡아 둔 물건 목록 (화면 오른쪽 위)
    void OnGUI()
    {
        if ((tickets.Count == 0 && orders.Count == 0) || Reputation.IsOpen) return; // 평판 창과 같은 자리라 평판 창이 열리면 숨김
        UIScale.Apply();
        bool memo = MemoPad.DrawButton(); // 영업 중엔 여기서 메모장을 엶 (귀한 손님의 의뢰는 메모장에)
        var style = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperRight };
        float y = memo ? 94 : -4;
        if (tickets.Count > 0)
        {
            y += 24;
            GUI.Label(new Rect(UIScale.W - 520, y, 500, 26), "[맡아 둔 물건]", style);
            foreach (var t in tickets)
            {
                y += 24;
                string when = t.dueIn > 1 ? $"{t.dueIn}일 뒤" : t.dueIn == 1 ? "내일" : "오늘";
                GUI.Label(new Rect(UIScale.W - 520, y, 500, 26), $"{t.item.Name} - {t.owner} ({when}, {Money.T(t.repay)})", style);
            }
        }
        if (orders.Exists(o => !o.noble))
        {
            y += 30;
            GUI.Label(new Rect(UIScale.W - 520, y, 500, 26), "[무기 주문]", style);
            var gm = GameManager.Instance;
            foreach (var o in orders.FindAll(x => !x.noble))
            {
                y += 24;
                int left = o.dueDay - gm.day;
                string when = left > 1 ? $"{left}일 뒤" : left == 1 ? "내일" : "오늘";
                string price = $"{Money.T(o.Pay(gm))}";
                string have = o.Ready(gm) ? " · 준비됨" : "";
                GUI.Label(new Rect(UIScale.W - 520, y, 500, 26), $"{o.Name} - {o.owner} ({when}, {price}{have})", style);
            }
        }
        UIScale.Reset();
    }
}
