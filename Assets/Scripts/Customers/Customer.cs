using UnityEngine;

// 손님이 카운터에서 하는 일
public enum CustomerRole
{
    Seller, // 물건을 팔러 옴 (모험가, 도적, 사기꾼)
    Buyer,  // 물건을 사러 옴 (용사, 기사, 마법사, 수집가, 귀족, 구두쇠, 왕족)
    Pawn,   // 물건을 맡기고 돈을 빌리러 옴 (전당 손님)
    Redeem, // 맡긴 물건을 되찾으러 옴 (전당 손님)
    Guard,  // 장물 검사 (경비병)
    Beggar, // 구걸 (거지)
    Rumor,  // 이야기만 하고 감. 처음 듣는 장소(도박장·경매장)를 알려 줌
    Order,  // 마법북을 미리 주문하고 감 (마법사). 정한 날 찾으러 옴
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

// 마법북 예약 주문: 정한 날 그 책을 비싸게 사러 옴
public class BookOrder
{
    public string book;      // 책 이름 (예: 치유 마법북(상급))
    public string owner;     // 주문한 손님 이름
    public int dueDay;       // 찾으러 오는 날
    public float priceFactor; // 시세 대비 쳐 주는 비율
}

// 손님 한 명: 걸어와서 카운터 앞에서 거래가 끝날 때까지 기다림
public class Customer : MonoBehaviour
{
    public CustomerRole role;
    public string typeName;    // 손님 종류 (초보 모험가 등)
    public string displayName; // 화면에 보이는 이름 (변장하면 종류와 다름)
    public string remark = ""; // 말풍선 끝 한마디 (예: 급처분!)
    [System.NonSerialized] public bool preferBag; // 사 갈 물건을 고를 때 인벤토리 것을 먼저 (둘째 날 튜토리얼 손님: 어젯밤 강화한 무기)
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
        "정체를 숨긴 왕족" => "나그네",
        _ => typeName,
    };

    // 특수
    public bool royal;          // 정체를 숨긴 왕족
    public PawnTicket ticket;   // 되찾으러 온 전당표
    public BookOrder order;     // 주문하러 온(Order) 또는 주문한 책을 찾으러 온(pickup) 마법북 주문
    public bool pickup;         // 주문한 책을 찾으러 온 손님 (못 주면 신뢰가 깎임)
    public bool askedAssistant; // 이 손님의 물건을 조수에게 물어봤는가 (한 번만)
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
    int haggleFails;
    TextMesh bubble;

    public void Init(Vector3 spot, Vector3 exit, TextMesh bubble)
    {
        this.spot = spot;
        this.exit = exit;
        this.bubble = bubble;
        bubble.text = "";
    }

    public bool Accepts(Item item) => role == CustomerRole.Buyer && item != null && wants(item);

    public int PayFor(Item item) => Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * priceFactor));

    // 흥정 (역제안 밀당). 한 손님에게 최대 MaxHaggles번 (값 부르기 실패도 한 번으로 셈)
    // - 손님이 물러서는 횟수는 손님마다 다름 (1~2번, 보이지 않음). 처음 물러설 때 남은 여유의 절반 남짓, 두 번째에 한계까지
    // - 한계에 닿아도 "마지막"이라고 알려 주지 않음: 더 밀면 가끔 중간에서 한 번 더 양보, 아니면 거절하고 화나서 떠날 수 있음
    //   (거절하고 남으면 그 손님과의 흥정은 끝. 누르기 전엔 떠날지 모르게)
    public const int MaxHaggles = 3;
    public const float LastPushWalkOff = 0.35f;   // 한계에서 더 밀 때 더해지는 떠날 확률
    public const float MeetHalfwayChance = 0.25f; // 한계에서 더 밀 때 한 번 더 양보할 확률
    // 비싼 물건일수록 흥정에 예민함: 물건 값 30 G 이하 0 → 300 G 이상 1 (Stakes)
    //  - 한 번만 물러서고 버티는 손님이 많아짐 (두 번째 흥정부터 위험할 때가 잦음)
    //  - 한계에서 더 밀 때 떠날 확률 + ValueWalkOff × Stakes, 세 번째 흥정이면 + ThirdPushWalkOff + ThirdValueWalkOff × Stakes
    public const float ValueWalkOff = 0.3f, ThirdPushWalkOff = 0.15f, ThirdValueWalkOff = 0.15f;
    // 첫 흥정에도 가끔 떠남: FirstPushWalkOff + FirstValueWalkOff × Stakes (15 G 5% → 300 G 15%)
    // 잘 안 떠나는 손님은 덜 떠남 (walkOffBase 0.2 기준으로 비례: 튜토리얼 손님 0.05면 1/4, 인물 효과로 0이면 안 떠남)
    public const float FirstPushWalkOff = 0.05f, FirstValueWalkOff = 0.10f;
    static float Stakes(int value) => Mathf.InverseLerp(30f, 300f, value);
    static readonly string[] GiveLines = { "음... 그 정도는 해 드리죠", "으음... 이 이상은 힘들어요", "에휴, 알았어요. 그 값에 하죠", "...좋아요, 그렇게 하죠" };
    int haggleRound;           // 손님이 양보한 횟수
    int haggleCount;           // 흥정 버튼·값 부르기 실패 횟수
    int concessions;           // 이 손님이 한계까지 물러서는 횟수 (1~2, 처음 흥정할 때 정함)
    bool atLastOffer, metHalfway, haggleClosed;
    float startFactor; int startAsk;
    public bool HaggleLeft => haggleCount < MaxHaggles && !haggleClosed;

    // value: 흥정하는 물건의 시세 (비쌀수록 손님이 예민함)
    public bool TryHaggle(int value, out bool walkedOff, out string say)
    {
        walkedOff = false;
        say = "";
        if (!HaggleLeft) { say = "이제 값 얘기는 그만해요"; return false; }
        if (!haggled) { startFactor = priceFactor; startAsk = askPrice; concessions = Random.value < 0.5f + 0.3f * Stakes(value) ? 1 : 2; }
        haggled = true;
        haggleCount++;
        if (haggleCount == 1 && Random.value < (FirstPushWalkOff + FirstValueWalkOff * Stakes(value)) * Mathf.Clamp01(walkOffBase / 0.2f))
        {
            walkedOff = true;
            say = "흥정이요? 됐어요, 다른 데 가 볼게요";
            return false;
        }
        bool selling = role == CustomerRole.Seller || role == CustomerRole.Pawn; // 손님이 파는(빌리는) 쪽이면 값이 내려감

        if (!atLastOffer)
        {
            bool toLimit = haggleRound + 1 >= concessions;
            float part = toLimit ? 1f : Random.Range(0.45f, 0.65f); // 남은 여유 중 이번에 물러서는 몫
            if (selling)
            {
                int proposal = Mathf.Min(askPrice - 1, Mathf.RoundToInt(askPrice - (askPrice - minPrice) * part));
                if (toLimit || proposal <= minPrice) { proposal = minPrice; atLastOffer = true; }
                askPrice = Mathf.Max(1, proposal);
            }
            else
            {
                float proposal = priceFactor + (maxFactor - priceFactor) * part;
                if (toLimit || proposal >= maxFactor) { proposal = maxFactor; atLastOffer = true; }
                priceFactor = proposal;
            }
            haggleRound++;
            say = GiveLines[Random.Range(0, GiveLines.Length)]; // 한계인지 아닌지 말로 알려 주지 않음
            RefreshBubble();
            return true;
        }

        // 한계에서 더 밀었음
        if (!metHalfway && Random.value < MeetHalfwayChance)
        {
            metHalfway = true;
            if (selling) askPrice = Mathf.Max(1, Mathf.RoundToInt(askPrice * 0.97f));
            else priceFactor *= 1.03f;
            say = "하... 좋아요, 중간에서 만나죠";
            RefreshBubble();
            return true;
        }
        haggleFails++;
        float v = Stakes(value);
        float third = haggleCount >= 3 ? ThirdPushWalkOff + ThirdValueWalkOff * v : 0f;
        walkedOff = Random.value < walkOffBase + LastPushWalkOff + walkOffStep * (haggleFails - 1) + ValueWalkOff * v + third;
        haggleClosed = true; // 거절하고 남았으면 더는 흥정 안 받음
        say = "그 값엔 안 된다니까요!";
        return false;
    }

    // 흥정 여유가 얼마나 남았나 (1 = 처음 값, 0 = 한계)
    float Room()
    {
        if (role == CustomerRole.Seller || role == CustomerRole.Pawn)
            return startAsk > minPrice ? Mathf.Clamp01((askPrice - minPrice) / (float)(startAsk - minPrice)) : 0f;
        return maxFactor > startFactor ? Mathf.Clamp01((maxFactor - priceFactor) / (maxFactor - startFactor)) : 0f;
    }

    // 손님 기색: 흥정을 시작한 뒤에만. 한계에 닿았는지는 드러내지 않음 (반 넘게 물러서면 한계든 아니든 "망설이는 눈치")
    public string Mood => !haggled ? "" : haggleClosed ? "(기분이 상한 듯)" : Room() > 0.5f ? "(여유 있어 보임)" : "(망설이는 눈치)";

    // 내가 값을 부름 (구매 손님에게 팔 때). 손님의 최대치 이하면 그 값에 삼
    // 넘으면 거절하고, 많이 넘을수록 화나서 떠날 확률이 커짐
    public bool TryAsk(Item item, int price, out bool walkedOff)
    {
        walkedOff = false;
        if (role != CustomerRole.Buyer || item == null || item.SellPrice <= 0) return false;
        if (price > PayFor(item)) haggled = true; // 제시한 값보다 올려 불렀으면 흥정한 것으로 침
        float f = price / (float)item.SellPrice;
        if (f <= maxFactor) { priceFactor = f; RefreshBubble(); return true; }

        haggleFails++;
        haggleCount++; // 값 부르기 실패도 흥정 한 번
        float over = f / maxFactor - 1f; // 최대치를 얼마나 넘었나 (0.5 = 50% 넘음)
        walkedOff = Random.value < walkOffBase + walkOffStep * (haggleFails - 1) + over;
        return false;
    }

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

    // 손님 종류별 기다림 시간(초). 0이면 재촉하지 않음
    public static float PatienceFor(Customer c)
    {
        if (c.role == CustomerRole.Redeem || c.role == CustomerRole.Rumor) return 0f;
        if (!string.IsNullOrEmpty(c.character)) return 60f;
        return c.typeName switch
        {
            "귀족" => 40f, "경비병" => 40f, "용사" => 45f, "구두쇠 상인" => 60f,
            "거지" => 50f, "정체를 숨긴 왕족" => 60f, _ => 45f,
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
        }
        return c.typeName switch
        {
            "도적"       => new[] { "이봐, 오래 서 있으면 눈에 띈다고.", "경비병 지나가기 전에 빨리 좀...", "마지막이다. 살 거야 말 거야?", "쳇, 시간 낭비했군." },
            "사기꾼"     => new[] { "급한데... 빨리 좀 봐 주시죠?", "이 가격, 오늘만이에요!", "다른 가게도 탐내는 물건인데...", "흥, 기회를 놓치셨네요." },
            "기사"       => new[] { "기사를 기다리게 하는 건 무례요.", "순찰 시간이 다가오는군.", "더는 지체할 수 없소.", "다른 가게를 찾겠소." },
            "마법사"     => new[] { "...(책을 펼친다)", "한 챕터를 다 읽었는데요.", "주문 하나 외울 시간이었어요.", "시간이 아깝네요. 실례할게요." },
            "약초꾼"     => new[] { "약초는 시들기 전에 팔아야 하는데...", "산에 해 지기 전에 올라가야 해요.", "이러다 이슬 맺힌 풀을 놓치겠어요.", "다음에 올게요. 약초가 기다려서요." },
            "연금술사"   => new[] { "(작은 병을 흔들어 본다)", "솥에 불을 올려 두고 왔는데...", "반응 시간이 지나 버리겠군요.", "실험이 망하겠어요. 실례!" },
            "수집가"     => new[] { "흐음, 진열대 구경이나 할까...", "기다림도 수집의 일부지만...", "이쯤 되면 인내심도 바닥이오.", "좋은 물건은 기다려 주지 않는 법이오." },
            "귀족"       => new[] { "이 가게는 손님을 세워 두는 게 예법인가요?", "제 시간은 비싸답니다.", "더는 못 기다리겠군요. 실망이에요.", "다시는 안 와요!" },
            "구두쇠 상인" => new[] { "기다린 만큼 깎아 줘야 하는 거 알지?", "시간도 돈이라고, 돈!", "에잉, 손해만 보고 가는군.", "다시는 안 와! 시간 값도 못 받고!" },
            "용사"       => new[] { "마왕이 기다려 주진 않는데...", "동료들이 밖에서 기다려요.", "다음 마을 대장간으로 가야 하나...", "죄송해요, 갈 길이 멀어서!" },
            "정체를 숨긴 왕족" => new[] { "(조용히 기다린다)", "이곳 사람들은 여유가 있군요.", "...슬슬 돌아가야 할 시간이네요.", "다음에 다시 오지요." },
            "전당 손님"  => new[] { "저... 급하게 돈이 필요해서요.", "아이들이 기다리고 있어요...", "다른 데라도 알아봐야 하나...", "...알겠어요. 다른 데 가 볼게요." },
            "거지"       => new[] { "한 푼만...", "배고파요...", "......", "(터덜터덜 걸어간다)" },
            "경비병"     => new[] { "검사에 협조하시오.", "경비대를 기다리게 할 셈이오?", "마지막 경고요!", "더는 못 기다리오. 검사를 시작하겠소!" },
            _            => new[] { "저기요, 주인장?", "아직 멀었어요? 던전 가야 하는데...", "에이, 다른 가게 가 볼까...", "됐어요, 딴 데 갈게요!" },
        };
    }
}
