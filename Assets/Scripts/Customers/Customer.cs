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
public class WeaponOrder
{
    public string weapon;    // 무기 이름 (예: 검)
    public int level;        // 강화 단계 (1~2)
    public string owner;     // 주문한 손님 이름
    public int dueDay;       // 찾으러 오는 날
    public float priceFactor; // 시세 대비 쳐 주는 비율

    public string Name => level > 0 ? $"{weapon} +{level}" : weapon;
    public bool Matches(Item i) => i != null && i.recipe.type == ItemType.Weapon && i.recipe.name == weapon && i.level == level;
    public int Pay(GameManager gm)
    {
        var r = gm.weapons.Find(w => w.name == weapon);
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
    public string story;       // 사는 손님의 첫마디: 사정과 찾는 물건 (CustomerTypes.TellStory. 없으면 "○○ 있어요?")
    [System.NonSerialized] public bool preferBag; // 사 갈 물건을 고를 때 강화한 것·인벤토리 것을 먼저 (둘째 날 튜토리얼 손님: 어젯밤 강화한 무기)
    public float walkSpeed = 5f; // 입구에서 카운터까지 약 8.5m → 1.7초 (2.5일 땐 3.4초라 답답했음)

    // 판매·전당: 물건과 부르는 값(전당은 빌려 달라는 돈), 흥정 최저선
    public Item offer;
    public int askPrice, minPrice;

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
    public WeaponOrder order;   // 주문하러 온(Order) 또는 주문한 무기를 찾으러 온(pickup) 예약 주문
    public bool pickup;         // 주문한 무기를 찾으러 온 손님 (못 주면 신뢰가 깎임)
    public bool askedAssistant; // 이 손님의 물건을 조수에게 물어봤는가 (한 번만)
    public bool unaware;  // 파는 물건의 값을 모름 (강화 단계를 모르고 +0 값으로 싸게 팖). CustomerTypes.UnawareSeller
    public bool examined; // 이 손님의 물건을 살펴봤는가 (한 번만)
    public DisplayStand display; // 진열대 물건을 보고 사러 온 손님이면 그 진열대
    public int beggarAsk = 5;
    public string rumorPlace;   // 소문 손님이 알려 주는 장소 이름
    public string rumorText;    // 소문 손님이 하는 이야기
    public string character;    // 다시 찾아오는 인물이면 그 이름 (Characters)

    public bool Arrived { get; private set; }

    // 기다림: 카운터에 도착한 뒤부터 시간이 흐름. 40% · 65% · 85%에 재촉하고, 다 차면 떠남 (경비병은 바로 검사)
    public float patience;          // 기다려 주는 시간(초). 0이면 기다림 없음 (전당 찾기·소문 손님)
    public float waited;
    public int nagStage;            // 지금까지 한 재촉 수 (0~3)
    public string nag = "";         // 마지막 재촉 대사
    public bool OutOfPatience => patience > 0 && waited >= patience;
    public float PatienceLeft => patience > 0 ? Mathf.Clamp01(1f - waited / patience) : 1f;
    static readonly float[] NagAt = { 0.4f, 0.65f, 0.85f };
    public bool CanHaggle => role == CustomerRole.Seller || role == CustomerRole.Buyer || role == CustomerRole.Pawn;

    Vector3 spot, exit;
    bool leaving;
    TextMesh bubble;

    public void Init(Vector3 spot, Vector3 exit, TextMesh bubble)
    {
        this.spot = spot;
        this.exit = exit;
        this.bubble = bubble;
        bubble.text = "";
    }

    public bool Accepts(Item item) => role == CustomerRole.Buyer && item != null && wants(item);

    // 사는 손님이 이 물건에 내겠다는 값. 손님은 강화한 걸 미리 모르지만(그래서 "검"처럼 이름으로만 찾음), 물건을 보면 바로 알아보고 강화 시세대로 쳐 줌. 값 부르기로 정한 값이 있으면 그 값
    public int PayFor(Item item) => item == agreedItem ? agreedPrice : Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * priceFactor));
    Item agreedItem; int agreedPrice;

    // 값 부르기 (사고팔 때 모두): 내가 값을 부르면 손님이 받아들이거나, 값을 고쳐 부르거나(역제안), 화나서 떠남
    // - 손님의 한계(사는 손님: 시세 × maxFactor, 파는 손님: minPrice) 안이면 그 값에 바로 거래
    // - 한계를 넘으면 흥정 한 번(최대 MaxHaggles번). 손님은 한계 쪽으로 반쯤 물러서 다시 부르고, 마지막엔 한계 값을 부르고 흥정을 끝냄
    // - 떠날 확률: 손님 성격(walkOffBase, 거래창에 '기색'으로 보임) × 흥정 횟수 + 한계를 크게 넘을수록 더. 첫 흥정에 이유 없이 떠나는 일은 없음
    public const int MaxHaggles = 3;
    public const float TemperWalkOff = 0.6f;  // walkOffBase × 이 값 × 흥정 횟수
    public const float OverWalkOff = 1.5f;    // 한계를 10% 넘은 뒤부터 1%마다 1.5%p 더 (느긋함 0.6배, 자존심 셈 1.5배)
    public enum OfferResult { Accept, Counter, Refuse, WalkOff }
    static readonly string[] CounterLines = { "음... 그건 좀. {0} G면 어때요?", "으음... {0} G까지는 해 드리죠", "그 값은 무리예요. {0} G로 하죠", "{0} G. 더는 좀 힘들어요" };
    int haggleCount;           // 한계를 넘겨 부른 횟수
    bool haggleClosed;         // 마지막 값을 불렀음 (더 올려·깎아 부를 수 없음)
    Item roomItem; int roomStart, roomLimit, roomNow; // 기색(Mood) 계산용: 처음 값·한계·지금 값
    public bool HaggleLeft => haggleCount < MaxHaggles && !haggleClosed;
    bool IsSellingSide => role == CustomerRole.Seller || role == CustomerRole.Pawn; // 손님이 파는(빌리는) 쪽: 내가 값을 깎음

    // 지금 손님이 부르는 값 (사는 손님: 이 물건에 낼 값, 파는 손님: 받겠다는 값)
    public int CurrentPrice(Item item) => IsSellingSide ? askPrice : PayFor(item);
    // 손님 한계 (보이지 않음). 사는 손님은 물건을 받아 보면 진짜 값어치(강화 포함 시세)까지는 낼 수 있음
    // 싼 물건도 흥정할 여지가 있게: 처음 값에서 최소 MinRoom G(또는 처음 값의 15%)는 물러설 수 있음
    public const int MinRoom = 2;
    int RoomFor(int start) => Mathf.Max(MinRoom, Mathf.RoundToInt(start * 0.15f));
    int LimitPrice(Item item) => IsSellingSide ? Mathf.Max(1, Mathf.Min(minPrice, roomStart - RoomFor(roomStart)))
                                               : Mathf.Max(Mathf.FloorToInt(item.SellPrice * maxFactor), roomStart + RoomFor(roomStart));

    public OfferResult TryOffer(Item item, int price, out string say)
    {
        say = "";
        if (item == null || item.SellPrice <= 0) return OfferResult.Refuse;
        int cur = CurrentPrice(item);
        if (roomItem != item) { roomItem = item; roomStart = cur; }
        int limit = LimitPrice(item);
        roomLimit = limit;
        bool mine = IsSellingSide ? price < cur : price > cur; // 내 쪽으로 유리하게 불렀는가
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
                    say = $"{price} G요? 으음... 조금만 봐 주세요. {mid} G 어때요?\n(같은 값을 또 부르면 받아 줄 것 같아요)";
                    RefreshBubble();
                    return OfferResult.Counter;
                }
            }
            SetPrice(item, price);
            say = $"{price} G라... 좋아요, 그렇게 하죠";
            if (left >= Mathf.Max(2, price * 0.15f)) say += IsSellingSide ? "\n(손님 얼굴이 밝아요. 더 깎아도 됐겠는데?)" : "\n(손님 얼굴이 밝아요. 더 불러도 됐겠는데?)";
            return OfferResult.Accept;
        }
        if (!HaggleLeft) { say = "이제 값 얘기는 그만해요. 그 값에 할 거면 하고요"; return OfferResult.Refuse; }

        haggleCount++;
        float over = IsSellingSide ? 1f - price / (float)limit : price / (float)limit - 1f; // 한계를 얼마나 넘겼나 (0.2 = 20%)
        float walk = walkOffBase * TemperWalkOff * haggleCount + Mathf.Max(0f, over - 0.1f) * OverWalkOff * (0.5f + walkOffBase * 2f); // 느긋한 손님은 크게 넘겨도 덜 떠남
        if (haggleCount == 1) walk *= walkOffBase < 0.12f ? 0f : 0.5f; // 첫 흥정: 느긋한 손님은 절대 안 떠나고, 다른 손님도 덜 떠남
        if (Random.value < walk)
        {
            say = $"{price} G? 장난해요? 됐어요!";
            return OfferResult.WalkOff;
        }
        bool last = haggleCount >= MaxHaggles || Mathf.Abs(cur - limit) <= 1;
        int next = last ? limit : Mathf.RoundToInt(cur + (limit - cur) * Random.Range(0.45f, 0.65f));
        if (next == cur) { next = limit; last = true; }
        SetPrice(item, next);
        if (last) haggleClosed = true;
        say = string.Format(CounterLines[Random.Range(0, CounterLines.Length)], next) + (last ? "\n이게 마지막이에요" : "");
        RefreshBubble();
        return OfferResult.Counter;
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
        // 머리 위엔 이름만 (원하는 것·값·기색·재촉은 왼쪽 거래 패널에 나와서 화면 가운데를 가리지 않게)
        bubble.text = displayName;
    }

    // 걸어오지 않고 바로 카운터 앞에 섬 (오프닝 뒤 첫 손님)
    public void ArriveNow()
    {
        transform.position = spot;
        Arrived = true;
        RefreshBubble();
    }

    public void Leave(string line)
    {
        if (display != null) { display.reserved = false; display = null; } // 안 사고 가면 다시 진열
        leaving = true;
        Arrived = false;
        Say(line);
    }

    // ---- 말풍선: 손님이 하는 말은 머리 위 말풍선으로 (게임을 멈추지 않음). 여러 말이면 차례로
    readonly System.Collections.Generic.Queue<string> speechQueue = new System.Collections.Generic.Queue<string>();
    string speech;
    float speechUntil;
    public void Say(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (speech == null) ShowNext(line); else speechQueue.Enqueue(line);
    }
    void ShowNext(string line) { speech = line; speechUntil = Time.unscaledTime + Mathf.Clamp(1.5f + line.Length * 0.07f, 2.5f, 6f); }
    public Vector3 HeadPos => transform.position + Vector3.up * 1.6f;

    void OnGUI()
    {
        if (speech == null) return;
        if (Time.unscaledTime >= speechUntil) { speech = null; if (speechQueue.Count > 0) ShowNext(speechQueue.Dequeue()); if (speech == null) return; }
        GUI.depth = -50; // 거래 창보다 위 (튜토리얼 대화보다는 아래)
        UIScale.Apply();
        SpeechBubble.Draw(HeadPos, speech, null);
        UIScale.Reset();
    }

    void Update()
    {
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

        // 기다리는 동안 재촉. 흥정을 시작하면 이야기 중이므로 기다림이 멈춤 (흥정 실패로 떠날 수는 있음)
        if (Arrived && patience > 0 && !haggled && TradePanel.IsOpen) // 가게 문을 열기 전(오프닝 뒤 첫 손님)에는 기다림이 안 감
        {
            waited += Time.deltaTime;
            if (nagStage < NagAt.Length && waited >= patience * NagAt[nagStage])
            {
                nag = NagLines(this)[nagStage];
                nagStage++;
                Say(nag);
                RefreshBubble();
            }
        }
    }

    // 카운터에 와서 하는 첫마디 (능청스러운 한마디 pitch가 없을 때). 사고팔고 맡기는 손님만
    string Greeting() => role switch
    {
        CustomerRole.Seller when offer != null => $"{offer.Name}, 사 주실래요?",
        CustomerRole.Buyer when !string.IsNullOrEmpty(story) => story,
        CustomerRole.Buyer when !string.IsNullOrEmpty(wantText) => $"{wantText} 있어요?",
        CustomerRole.Pawn => "이걸 맡기고 돈 좀 빌릴 수 있을까요?",
        _ => null,
    };

    // 손님 종류별 기다림 시간(초). 0이면 재촉하지 않음
    public static float PatienceFor(Customer c)
    {
        if (c.role == CustomerRole.Redeem || c.role == CustomerRole.Rumor) return 0f;
        if (!string.IsNullOrEmpty(c.character)) return 60f;
        return c.typeName switch
        {
            "귀족" => 40f, "경비병" => 40f, "농부" => 55f, _ => 45f,
        };
    }

    // 재촉 대사 3개 + 떠날 때 대사 1개
    public static string[] NagLines(Customer c)
    {
        switch (c.character)
        {
            case "루나":   return new[] { "(책을 읽으며 기다린다)", "바쁘신가 봐요... 괜찮아요.", "오늘은 이만 가 볼까 봐요.", "다음에 또 올게요." };
            case "클라라": return new[] { "흥, 날 이렇게 세워 두다니.", "...기다리는 거 아니에요. 그냥 서 있는 거예요.", "이제 정말 갈 거예요!", "흥! 다음엔 빨리 봐 줘요." };
            case "레이븐": return new[] { "어이, 졸고 있어?", "여기 오래 서 있으면 곤란하다고.", "...먼저 간다.", "다음엔 빨리 해." };
            case "왕녀":   return new[] { "(창밖을 구경한다)", "가게 구경도 재밌네요.", "슬슬 궁... 아니, 집에 가야 해서요.", "또 올게요!" };
            case "세실리아": return new[] { "(팔짱을 끼고 기다린다)", "순찰 시간이 다 돼 간다.", "…다음에 다시 오지.", "기사는 오래 기다리지 않는다." };
        }
        return c.typeName switch
        {
            "도적"       => new[] { "이봐, 오래 서 있으면 눈에 띈다고.", "경비병 지나가기 전에 빨리 좀...", "마지막이다. 살 거야 말 거야?", "쳇, 시간 낭비했군." },
            "사기꾼"     => new[] { "급한데... 빨리 좀 봐 주시죠?", "이 가격, 오늘만이에요!", "다른 가게도 탐내는 물건인데...", "흥, 기회를 놓치셨네요." },
            "농부"       => new[] { "밭일이 밀려 있는데...", "해 지기 전에 돌아가야 해요.", "소 여물 줄 시간이 다 됐네.", "다음에 올게요. 밭이 기다려서요." },
            "귀족"       => new[] { "이 가게는 손님을 세워 두는 게 예법인가요?", "제 시간은 비싸답니다.", "더는 못 기다리겠군요. 실망이에요.", "다시는 안 와요!" },
            "전당 손님"  => new[] { "저... 급하게 돈이 필요해서요.", "아이들이 기다리고 있어요...", "다른 데라도 알아봐야 하나...", "...알겠어요. 다른 데 가 볼게요." },
            "경비병"     => new[] { "검사에 협조하시오.", "경비대를 기다리게 할 셈이오?", "마지막 경고요!", "더는 못 기다리오. 검사를 시작하겠소!" },
            _            => new[] { "저기요, 주인장?", "아직 멀었어요? 던전 가야 하는데...", "에이, 다른 가게 가 볼까...", "됐어요, 딴 데 갈게요!" },
        };
    }
}
