using UnityEngine;

// 손님이 카운터에서 하는 일
public enum CustomerRole
{
    Seller, // 물건을 팔러 옴 (모험가, 도적, 사기꾼)
    Buyer,  // 물건을 사러 옴
    Pawn,   // 물건을 맡기고 돈을 빌리러 옴 (전당 손님)
    Redeem, // 맡긴 물건을 되찾으러 옴 (전당 손님)
    Guard,  // 장물 검사 (경비병)
    Beggar, // 구걸 (거지)
    Rumor,  // 이야기만 하고 감. 처음 듣는 장소(도박장·경매장)를 알려 줌
    Order,  // 강화한 무기를 미리 주문하고 감 (모험가). 정한 날 찾으러 옴
    Collector, // 모아 둔 빈 병을 사 감 (토요일마다, EmptyBottles)
    Claim,  // 속아서 산 가품을 들고 따지러 옴 (FakeSale)
}

// 전당표: 맡아 둔 물건과 갚을 돈
public class PawnTicket
{
    public Item item;
    public string owner;
    public int loan, repay;  // 빌려준 돈, 갚을 돈(이자 포함)
    public int dueIn;        // 며칠 뒤에 찾으러 오는지
    public bool willReturn;  // 정말 찾으러 올지 (안 오면 물건이 가게 소유)
}

// 무기 예약 주문: 정한 날 그 무기(강화 단계까지 딱 맞는 것)를 비싸게 사러 옴
public class ItemOrder
{
    public bool noble;       // 귀한 손님의 의뢰 (보물. 메모장에 적힘). 아니면 모험가의 무기 예약 주문
    public string weapon;    // 찾는 물건 이름 (예: 검, 왕관)
    public int level;        // 강화 단계 (1~2)
    public string owner;     // 주문한 손님 이름
    public int dueDay;       // 찾으러 오는 날
    public float priceFactor; // 시세 대비 쳐 주는 비율

    public string Name => level > 0 ? $"{weapon} +{level}" : weapon;
    public ItemType Type => noble ? ItemType.Treasure : ItemType.Weapon;
    public bool Matches(Item i) => i != null && i.recipe.type == Type && i.recipe.name == weapon && i.level == level;
    public bool Ready(GameManager gm) => gm.AnyOwned(i => Matches(i) && !i.KnownFake); // 구해 두었나 (들킨 가품은 치지 않음)
    public ItemRecipe Recipe(GameManager gm) => gm.FindRecipe(Type, weapon);
    public int Pay(GameManager gm)
    {
        var r = Recipe(gm);
        return r != null ? Mathf.RoundToInt(new Item(r, level).SellPrice * priceFactor) : 0;
    }
}

// 손님 한 명: 걸어와서 카운터 앞에서 거래가 끝날 때까지 기다림
public class Customer : MonoBehaviour
{
    public CustomerRole role;
    public string typeName;    // 손님 종류 (모험가·농부·도적·귀족)
    public int rank;           // 모험가 실력: 0 초보 / 1 숙련 / 2 베테랑 (CustomerTypes.Ranks)
    public string displayName; // 화면에 보이는 이름 (변장하면 종류와 다름)
    public string remark = ""; // 말풍선 끝 한마디 (예: 급처분!)
    public string pitch;       // 카운터에 도착하면 한 번 하는 말 (값을 모르는 손님의 능청스러운 한마디)
    public int eager = 1;      // 얼마나 급한가: 0 아쉬울 것 없음, 1 보통, 2 급함. 보여 주지 않고 말(story·hint)로만 짐작하게 함 (CustomerTypes.TellStory)
    public string hint;        // 첫마디 뒤에 붙는 사정 한마디
    public string reason;      // 손님이 말한 사정. 말풍선이 사라져도 거래창에 남음
    [System.NonSerialized] public bool pushed; // "그럼 됐어요"를 이미 했는가 (손님마다 한 번)
    public string story;       // 사는 손님의 첫마디: 사정과 찾는 물건 (CustomerTypes.TellStory. 없으면 "○○ 있어요?")
    [System.NonSerialized] public bool preferBag; // 사 갈 물건을 고를 때 강화한 것·인벤토리 것을 먼저 (둘째 날 튜토리얼 손님: 어젯밤 강화한 무기)
    public float walkSpeed = 5f; // 입구에서 카운터까지 약 8.5m → 1.7초 (2.5일 땐 3.4초라 답답했음)

    // 판매·전당: 물건과 부르는 값(전당은 빌려 달라는 돈), 흥정 최저선
    public Item offer;
    public int askPrice, minPrice;
    public float askLo, askHi, minLo, minHi; // 더 가져온 물건 값도 같은 비율로 매김 (CustomerTypes.AddMore)

    // 구매: 원하는 물건 조건, 시세 대비 쳐 주는 비율과 흥정 최대치
    public string wantText;
    public System.Func<Item, bool> wants;
    public float priceFactor, maxFactor;

    // 흥정 성격: 실패했을 때 화나서 떠날 확률 (기본 + 실패마다 증가)
    public float walkOffBase = 0.2f, walkOffStep = 0.25f;
    public bool haggled;

    // 거래 창에 보이는 겉모습. 변장한 손님은 진짜 종류 대신 겉모습만 보임 (사기꾼·왕족을 직접 가려내야 함)
    public string ShownType => typeName switch
    {
        "사기꾼" => displayName.StartsWith("떠돌이") ? "떠돌이 상인" : "모험가",
        _ => typeName,
    };

    // 특수
    public bool royal;          // 정체를 숨긴 왕족
    public PawnTicket ticket;   // 되찾으러 온 전당표
    public ItemOrder order;   // 주문하러 온(Order) 또는 주문한 무기를 찾으러 온(pickup) 예약 주문
    public bool pickup;         // 주문한 무기를 찾으러 온 손님 (못 주면 신뢰가 깎임)
    public bool askedAssistant; // 이 손님의 물건을 조수에게 물어봤는가 (한 번만)
    public bool unaware;  // 파는 물건의 값을 모름 (강화 단계를 모르고 +0 값으로 싸게 팖). CustomerTypes.UnawareSeller
    [System.NonSerialized] public bool flawLesson; // 둘째 날 흠 있는 검을 팔러 온 손님 (FirstDaysGuide.FlawLesson)
    [System.NonSerialized] public Item tale; // 던전에서 가져왔다는 물건 (Rumors)
    public bool examined; // 이 손님의 물건을 살펴봤는가 (한 번만)
    [System.NonSerialized] public int eye = -1; // 가품을 알아보는 눈썰미 0~2 (가품을 처음 내밀 때 정함)
    public readonly System.Collections.Generic.List<FakeSale.Question> questions = new System.Collections.Generic.List<FakeSale.Question>();
    [System.NonSerialized] public FakeSale.Question asking; // 대답을 기다리는 중 (없으면 null)
    [System.NonSerialized] public FakeSale.Sold claim;      // 따지러 온 물건
    public DisplayStand display; // 진열대 물건을 보고 사러 온 손님이면 그 진열대
    public int beggarAsk = 5;
    public string rumorPlace;   // 소문 손님이 알려 주는 장소 이름
    public string rumorText;    // 소문 손님이 하는 이야기
    public string character;    // 다시 찾아오는 인물이면 그 이름 (Characters)
    [System.NonSerialized] public DrinkingBottle bottle; // 병나발을 불며 온 손님이 든 병 (EmptyBottles)

    [System.NonSerialized] public CustomerBody body; // 3D 모델이 있는 손님의 몸 (없으면 캡슐)

    public bool Arrived { get; private set; }

    public bool CanHaggle => role == CustomerRole.Seller || role == CustomerRole.Buyer || role == CustomerRole.Pawn;

    Vector3 spot, exit;
    bool leaving;
    float leaveAt; // 떠나기 전에 표정을 보여 주고 돌아섬
    const float FaceBeforeLeave = 1.5f;
    TextMesh bubble;

    public void Init(Vector3 spot, Vector3 exit, TextMesh bubble)
    {
        this.spot = spot;
        this.exit = exit;
        this.bubble = bubble;
        bubble.text = "";
    }

    // ── 손님이 가져온 물건들 (팔러 온·맡기러 온 손님). 손님 쪽 카운터에 작게 놓이고, 내가 하나를 내 쪽으로 가져오면 그게 offer가 됨 ──
    // offer·askPrice·흥정 상태는 '지금 내 앞에 있는 물건' 것. 다른 물건으로 바꾸면 Lot에 넣어 두었다가 다시 꺼냄
    public class Lot
    {
        public Item item; public int ask, min; public string remark = "";
        public int place; // 손님 쪽 카운터에서 몇 번째 자리 (손님 가까운 쪽부터)
        public bool examined, askedAssistant, haggled, closed; public int count, start, limit, now; public Item room;
    }
    public readonly System.Collections.Generic.List<Lot> more = new System.Collections.Generic.List<Lot>(); // 첫 물건 말고 더 가져온 것 (CustomerTypes.AddMore)
    public readonly System.Collections.Generic.List<Lot> lots = new System.Collections.Generic.List<Lot>(); // 아직 거래하지 않은 물건 모두
    public Lot taken;       // 내 쪽으로 가져온 물건 (없으면 null, 그때 offer도 null)
    public const int MinAsk = 5; // 손님이 물건 하나에 부르는 가장 싼 값 (은화)
    public int traded;      // 이 손님과 거래한 물건 수

    // 카운터에 도착하기 전에 한 번 (CustomerManager.Spawn 끝): 가져온 물건을 모두 손님 쪽에 내려놓음
    public void LayOut()
    {
        lots.Clear(); taken = null; traded = 0;
        if (!IsSellingSide || offer == null) { more.Clear(); return; }
        lots.Add(new Lot { item = offer, ask = askPrice, min = minPrice, remark = remark });
        foreach (var l in more) { l.remark = unaware ? "" : remark; lots.Add(l); } // "값을 잘 모르는 눈치"는 그 무기에만
        more.Clear();
        foreach (var l in lots) // 너무 싸게 부르면 깎을 틈이 없으므로 (흠이 심한 싼 무기도)
            if (l.item.recipe.type == ItemType.Goods || l.ask < MinAsk) { l.ask = Mathf.Max(MinAsk, l.ask); l.min = Mathf.Min(l.min, l.ask - 1); }
        for (int i = 0; i < lots.Count; i++) lots[i].place = i;
        offer = null;
    }

    // 하나를 내 쪽으로 가져옴 (있던 것은 손님 쪽으로 돌아감). null이면 돌려놓기만
    public void Take(Lot l)
    {
        if (l == taken) return;
        if (taken != null)
        {
            var t = taken;
            t.ask = askPrice; t.min = minPrice; t.remark = remark; t.examined = examined; t.askedAssistant = askedAssistant;
            t.haggled = haggled; t.closed = haggleClosed; t.count = haggleCount; t.room = roomItem; t.start = roomStart; t.limit = roomLimit; t.now = roomNow;
        }
        taken = l;
        offer = l?.item;
        if (l == null) { haggled = false; return; }
        askPrice = l.ask; minPrice = l.min; remark = l.remark; examined = l.examined; askedAssistant = l.askedAssistant;
        haggled = l.haggled; haggleClosed = l.closed; haggleCount = l.count; roomItem = l.room; roomStart = l.start; roomLimit = l.limit; roomNow = l.now;
    }

    // 지금 물건의 거래가 끝남. 남은 물건이 있으면 true (손님이 더 기다림)
    public bool DoneWithOffer()
    {
        lots.Remove(taken);
        taken = null; offer = null; haggled = false;
        traded++;
        return lots.Count > 0;
    }

    public bool Accepts(Item item) => role == CustomerRole.Buyer && item != null && wants(item);

    // 사는 손님이 이 물건에 내겠다는 값. 손님은 강화한 걸 미리 모르지만(그래서 "검"처럼 이름으로만 찾음), 물건을 보면 바로 알아보고 강화 시세대로 쳐 줌. 값 부르기로 정한 값이 있으면 그 값
    public int PayFor(Item item) => item == agreedItem ? agreedPrice : Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * priceFactor));
    Item agreedItem; int agreedPrice;

    // 값 부르기 (사고팔 때 모두): 내가 값을 부르면 손님이 받아들이거나, 값을 고쳐 부르거나(역제안), 화나서 떠남
    // - 손님의 한계(사는 손님: BuyerLimit, 파는 손님: minPrice) 안이면 그 값에 바로 거래
    // - 한계를 넘으면 흥정 한 번(최대 MaxHaggles번). 손님은 한계 쪽으로 반쯤 물러서 다시 부르고, 마지막엔 한계 값을 부르고 흥정을 끝냄
    // - 떠날 확률: 손님 성격(walkOffBase, 거래창에 '기색'으로 보임) × 흥정 횟수 + 한계를 크게 넘을수록 더. 첫 흥정에 이유 없이 떠나는 일은 없음
    public const int MaxHaggles = 3;
    public const float TemperWalkOff = 0.6f;  // walkOffBase × 이 값 × 흥정 횟수
    public const float OverWalkOff = 1.5f;    // 한계를 10% 넘은 뒤부터 1%마다 1.5%p 더 (느긋함 0.6배, 자존심 셈 1.5배)
    public const float ProudWalkOff = 0.25f;  // 자존심 센 손님에게 비싸게 팔려다 한계를 넘으면 더
    public enum OfferResult { Accept, Counter, Refuse, WalkOff }
    static readonly string[] CounterLines = { "음... 그건 좀. {0}면 어때요?", "으음... {0}까지는 해 드리죠", "그 값은 무리예요. {0}로 하죠", "{0}. 더는 좀 힘들어요" };
    int haggleCount;           // 한계를 넘겨 부른 횟수
    bool haggleClosed;         // 마지막 값을 불렀음 (더 올려·깎아 부를 수 없음)
    Item roomItem; int roomStart, roomLimit, roomNow; // 기색(Mood) 계산용: 처음 값·한계·지금 값
    public bool HaggleLeft => haggleCount < MaxHaggles && !haggleClosed;
    bool IsSellingSide => role == CustomerRole.Seller || role == CustomerRole.Pawn; // 손님이 파는(빌리는) 쪽: 내가 값을 깎음

    // 지금 손님이 부르는 값 (사는 손님: 이 물건에 낼 값, 파는 손님: 받겠다는 값)
    public int CurrentPrice(Item item) => IsSellingSide ? askPrice : PayFor(item);
    // 손님 한계 (보이지 않음). 사는 손님은 물건을 받아 보면 진짜 값어치(강화 포함 시세)까지는 낼 수 있음
    // 싼 물건도 흥정할 여지가 있게: 처음 값에서 최소 은화 MinRoom개(은화 5개 이하는 1개, 또는 처음 값의 15%)는 물러설 수 있음
    public const int MinRoom = 2;
    int RoomFor(int start) => Mathf.Max(start <= 5 ? 1 : MinRoom, Mathf.RoundToInt(start * 0.15f));
    int LimitPrice(Item item) => IsSellingSide ? Mathf.Max(1, Mathf.Min(minPrice, roomStart - RoomFor(roomStart)))
                                               : Mathf.Max(Mathf.FloorToInt(item.SellPrice * maxFactor), roomStart + RoomFor(roomStart));

    // 물건의 흠을 찾아냄 (음식·재료 상태가 나쁨): 몰랐던 손님은 그만큼 더 물러섬. 값 얘기를 끝냈어도 다시 할 수 있음
    public void FlawFound(float mul)
    {
        minPrice = Mathf.Max(1, Mathf.RoundToInt(minPrice * mul));
        haggleClosed = false;
        haggleCount = Mathf.Min(haggleCount, MaxHaggles - 1);
    }

    // 사러 온 손님이 처음 부른 값에서 더 낼 수 있는 만큼. 손님마다 다르고 성향으로 짐작함 (전에는 누구나 15%를 더 내서 늘 같은 만큼 올려 부르면 됐음)
    // 느긋함 10~30%, 보통 0~18%, 자존심 셈 0~8%. 첫 며칠(안내 중)과 주문한 물건을 찾으러 온 손님은 LimitPrice 그대로
    float room = -1f; // 아직 안 정함
    int BuyerLimit(Item item)
    {
        if (pickup || !FirstDaysGuide.BasicsOver(GameManager.Instance)) return LimitPrice(item);
        bool easy = walkOffBase < 0.12f;
        if (room < 0f) room = easy ? Random.Range(0.1f, 0.3f) : Random.Range(0f, walkOffBase < 0.3f ? 0.18f : 0.08f);
        return roomStart + Mathf.Max(easy ? MinRoom : 0, Mathf.RoundToInt(roomStart * room));
    }

    public OfferResult TryOffer(Item item, int price, out string say)
    {
        var r = Answer(item, price, out say);
        if (body != null) body.Show(r == OfferResult.Accept ? (say.Contains("얼굴이 밝아요") ? Face.Happy : Face.Pleased) : r == OfferResult.Counter ? Face.Doubt : Face.Angry);
        return r;
    }

    OfferResult Answer(Item item, int price, out string say)
    {
        say = "";
        if (item == null || item.SellPrice <= 0) return OfferResult.Refuse;
        int cur = CurrentPrice(item);
        if (roomItem != item) { roomItem = item; roomStart = cur; }
        int limit = IsSellingSide ? LimitPrice(item) : BuyerLimit(item);
        roomLimit = limit;
        bool mine = IsSellingSide ? price < cur : price > cur; // 내 쪽으로 유리하게 불렀는가
        if (!mine && !IsSellingSide && item.AsFake && price < cur) SetPrice(item, price); // 가품은 의심을 덜 사려고 싸게 부를 수 있음
        if (!mine) { say = "좋아요, 그렇게 하죠"; return OfferResult.Accept; } // 손님이 부른 값 그대로(또는 손님에게 더 좋게)면 손님 값으로
        haggled = true;
        bool within = IsSellingSide ? price >= limit : price <= limit;
        if (within)
        {
            int left = Mathf.Abs(limit - price); // 손님이 더 물러설 수 있었던 돈
            // 처음 부른 값이 한계에 가까우면 손님이 한 번은 "조금만 더" 하고 가운데 값을 다시 부름 (떠나지 않음). 같은 값을 또 부르면 받아들임
            if (haggleCount == 0 && !haggleClosed && left * 3 < Mathf.Abs(limit - roomStart))
            {
                int mid = Mathf.RoundToInt((cur + price) / 2f);
                if (mid != cur && mid != price)
                {
                    haggleCount++;
                    SetPrice(item, mid);
                    say = $"{Money.Say(price)}요? 으음... 조금만 봐 주세요.\n{Money.Say(mid)}는 어때요?" + (FirstDaysGuide.BasicsOver(GameManager.Instance) ? "" : "\n(같은 값을 또 부르면 받아 줄 것 같아요)");
                    RefreshBubble();
                    return OfferResult.Counter;
                }
            }
            SetPrice(item, price);
            say = $"{Money.Say(price)}라... 좋아요, 그렇게 하죠";
            if (left >= Mathf.Max(2, price * 0.15f)) say += IsSellingSide ? "\n(손님 얼굴이 밝아요. 더 깎아도 됐겠는데?)" : "\n(손님 얼굴이 밝아요. 더 불러도 됐겠는데?)";
            return OfferResult.Accept;
        }
        if (!HaggleLeft) { say = "이제 값 얘기는 그만해요. 그 값에 할 거면 하고요"; return OfferResult.Refuse; }

        haggleCount++;
        float over = IsSellingSide ? 1f - price / (float)limit : price / (float)limit - 1f; // 한계를 얼마나 넘겼나 (0.2 = 20%)
        float walk = walkOffBase * TemperWalkOff * haggleCount + Mathf.Max(0f, over - 0.1f) * OverWalkOff * (0.5f + walkOffBase * 2f); // 느긋한 손님은 크게 넘겨도 덜 떠남
        if (!IsSellingSide && walkOffBase >= 0.3f) walk += ProudWalkOff;
        if (haggleCount == 1) walk *= walkOffBase < 0.12f ? 0f : 0.5f; // 첫 흥정: 느긋한 손님은 절대 안 떠나고, 다른 손님도 덜 떠남
        if (eager != 1) walk *= eager == 2 ? RushWalk : CoolWalk; // 급한 손님은 웬만하면 참고, 아쉬울 것 없는 손님은 금방 감
        if (Traits.Has(Trait.Tongue)) walk *= 0.5f;
        if (Random.value < walk)
        {
            say = $"{Money.Say(price)}요? 장난해요? 됐어요!";
            return OfferResult.WalkOff;
        }
        bool last = haggleCount >= MaxHaggles || Mathf.Abs(cur - limit) <= 1;
        int next = last ? limit : Mathf.RoundToInt(cur + (limit - cur) * Random.Range(0.45f, 0.65f));
        if (next == cur) { next = limit; last = true; }
        SetPrice(item, next);
        if (last) haggleClosed = true;
        say = string.Format(CounterLines[Random.Range(0, CounterLines.Length)], Money.Say(next)) + (last ? "\n이게 마지막이에요" : "");
        RefreshBubble();
        return OfferResult.Counter;
    }

    // 밀기: "그럼 됐어요" 하고 돌아서는 척. 급한 손님은 한계보다도 조금 더 물러서며 붙잡고, 보통은 반반, 아쉬울 것 없는 손님은 거의 그냥 감
    // 붙잡으면 마지막 값을 부름 (true). 그냥 가면 false
    public const float RushWalk = 0.5f, CoolWalk = 1.5f;
    public const float PushStay = 0.5f, PushStayCool = 0.1f, PushExtra = 0.1f;
    public bool CanPush => CanHaggle && !pushed && !pickup && FirstDaysGuide.BasicsOver(GameManager.Instance);
    public bool Push(Item item, out string say)
    {
        bool stays = Held(item, out say);
        if (body != null) body.Show(stays ? Face.Surprised : Face.Sad);
        return stays;
    }

    bool Held(Item item, out string say)
    {
        pushed = true;
        int cur = CurrentPrice(item);
        if (roomItem != item) { roomItem = item; roomStart = cur; }
        roomLimit = IsSellingSide ? LimitPrice(item) : BuyerLimit(item);
        if (Random.value >= (eager == 2 ? 1f : eager == 1 ? PushStay : PushStayCool)) { say = "그래요? 그럼 할 수 없죠."; return false; }
        // 값을 불러 보지도 않고 밀면 한계까지 반만 물러섬: 먼저 당기고 나서 밀어야 잘 통함
        int next = haggleCount == 0 ? Mathf.RoundToInt((cur + roomLimit) / 2f) : roomLimit, extra = eager == 2 && haggleCount > 0 ? Mathf.Max(1, Mathf.RoundToInt(roomStart * PushExtra)) : 0;
        next = IsSellingSide ? Mathf.Max(1, Mathf.Min(cur, next - extra)) : Mathf.Max(cur, next + extra);
        haggled = true; haggleClosed = true;
        say = next == cur ? "잠깐만요! 그런데 정말 이게 마지막이에요."
            : eager == 2 ? $"자, 잠깐만요! 가지 마세요. {Money.Say(next)}, 어때요?" : $"아, 잠깐만요. {Money.Say(next)}까지는 할게요.";
        SetPrice(item, next);
        RefreshBubble();
        return true;
    }

    void SetPrice(Item item, int price)
    {
        if (IsSellingSide) askPrice = Mathf.Max(1, price);
        else { agreedItem = item; agreedPrice = Mathf.Max(1, price); }
        roomNow = price;
    }

    // 손님 성격 (처음부터 보임): 세게 불렀을 때 얼마나 쉽게 떠나는가
    public string Temper => walkOffBase < 0.12f ? "느긋함 · 세게 불러도 잘 안 떠나요"
                          : walkOffBase < 0.3f ? "보통 · 너무 세게 부르면 떠날 수 있어요"
                          : "자존심 셈 · 무리하게 부르면 쉽게 떠나요";

    // 흥정 여유가 얼마나 남았나 (1 = 처음 값, 0 = 한계)
    float Room() => roomStart == roomLimit ? 0f : Mathf.Clamp01(Mathf.InverseLerp(roomLimit, roomStart, roomNow == 0 ? roomStart : roomNow));

    // 손님 기색: 흥정을 시작한 뒤에만. 한계에 닿았는지는 드러내지 않음 (반 넘게 물러서면 한계든 아니든 "망설이는 눈치")
    public string Mood => !haggled ? "" : haggleClosed ? "(이게 마지막 값이래요)" : Room() > 0.5f ? "(여유 있어 보임)" : "(망설이는 눈치)";

    void RefreshBubble()
    {
        // 머리 위엔 이름만 (원하는 것·값·기색은 왼쪽 거래 패널에 나와서 화면 가운데를 가리지 않게)
        bubble.text = displayName;
    }

    // 걸어오지 않고 바로 카운터 앞에 섬 (오프닝 뒤 첫 손님)
    public void ArriveNow()
    {
        transform.position = spot;
        Arrived = true;
        RefreshBubble();
    }

    public void HurryOut() => leaveAt = 0; // 다음 손님이 오면 표정을 그만 보이고 비켜남

    public void Leave(string line, Face face)
    {
        if (body != null && Arrived && face != Face.Plain) leaveAt = Time.time + FaceBeforeLeave;
        if (body != null) body.Show(face, true);
        if (display != null) { display.reserved = false; display = null; } // 안 사고 가면 다시 진열
        leaving = true;
        Arrived = false;
        if (bottle != null && traded > 0) // 거래를 마친 손님은 빈 병을 카운터에 두고 감. 그냥 가면 들고 감
        {
            Destroy(bottle.gameObject);
            GameManager.Instance.bottlesOut++;
            line += "\n빈 병은 여기 두고 갈게요";
        }
        Say(line);
    }

    // ---- 말풍선: 손님이 하는 말은 머리 위 말풍선으로 (게임을 멈추지 않음). 여러 말이면 차례로
    readonly System.Collections.Generic.Queue<string> speechQueue = new System.Collections.Generic.Queue<string>();
    string speech;
    float speechUntil;
    public bool Speaking => speech != null;
    public void Say(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (speech == null) ShowNext(line); else speechQueue.Enqueue(line);
    }
    public void SayNow(string line) { speechQueue.Clear(); ShowNext(line); } // 흥정 대답: 앞의 말이 사라지기를 기다리지 않음
    void ShowNext(string line) { speech = line; speechUntil = Time.unscaledTime + Mathf.Clamp(1.5f + line.Length * 0.07f, 2.5f, 6f); }
    public Vector3 HeadPos => transform.position + Vector3.up * 1.6f;

    void OnGUI()
    {
        if (speech == null) return;
        if (Time.unscaledTime >= speechUntil) { speech = null; if (speechQueue.Count > 0) ShowNext(speechQueue.Dequeue()); if (speech == null) return; }
        if (!TradePanel.IsOpen) // 문을 닫으면 카운터를 내려다봄: 화면 밖 손님의 말이 구석에 뜨지 않게 (영업 중엔 걸어 나가는 손님 말도 끝까지 보임)
        {
            var at = Camera.main != null ? Camera.main.WorldToViewportPoint(HeadPos) : Vector3.zero;
            if (at.z <= 0 || at.x < 0 || at.x > 1 || at.y < 0 || at.y > 1) return;
        }
        GUI.depth = -50; // 거래 창보다 위 (튜토리얼 대화보다는 아래)
        UIScale.Apply();
        SpeechBubble.Draw(HeadPos, speech, null);
        UIScale.Reset();
    }

    void Update()
    {
        if (Time.time < leaveAt) return;
        var target = leaving ? exit : spot;
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);

        if (leaving)
        {
            if (Vector3.Distance(transform.position, exit) < 0.05f) Destroy(gameObject);
            return;
        }

        if (!Arrived && Vector3.Distance(transform.position, spot) < 0.05f)
        {
            Arrived = true;
            RefreshBubble();
            if (!string.IsNullOrEmpty(pitch)) Say(pitch);
            else if (!FirstDaysGuide.Talking) Say(Greeting());
        }
    }

    // 카운터에 와서 하는 첫마디 (능청스러운 한마디 pitch가 없을 때). 사고팔고 맡기는 손님만
    string Greeting() => First() + (string.IsNullOrEmpty(hint) ? "" : "\n" + hint);
    string First() => role switch
    {
        CustomerRole.Seller when lots.Count > 1 => $"물건 {lots.Count}개를 가져왔어요. 골라 보세요",
        CustomerRole.Seller when lots.Count == 1 => $"{lots[0].item.Name}, 사 주실래요?",
        CustomerRole.Buyer when !string.IsNullOrEmpty(story) => story,
        CustomerRole.Buyer when !string.IsNullOrEmpty(wantText) => $"{wantText} 있어요?",
        CustomerRole.Pawn => "이걸 맡기고 돈 좀 빌릴 수 있을까요?",
        _ => null,
    };
}
