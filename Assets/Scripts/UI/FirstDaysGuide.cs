using System.Collections.Generic;
using UnityEngine;

// 튜토리얼: 드워프의 조수가 한 단계씩 알려 줌
// - 새 단계가 되면 화면 아래 대화 상자에 조수의 말이 나오고, 다 읽을 때까지 게임이 멈춤 (클릭·Space·Enter·E로 넘김)
// - 다 읽으면 게임이 다시 움직이고, 지금 할 일 한 줄과 눌러야 할 곳을 가리키는 화살표가 남음 (그리기는 TutorialOverlay)
// 손님부터 만남: 가게 열기 → 검 팔기 → 사기 → 밤에 모루 강화 → 잠
// → 둘째 날 첫 손님이 강화 무기를 사 감, 다음 손님은 전당 손님 (CustomerManager.FirstDayType) → 셋째 날 만들기·일반 상점
// 진행 단계는 gm.tutorialStep (저장됨). 날이 바뀌면 그날 단계로 건너뜀 (둘째 날은 5, 셋째 날부터는 7)
// 평판 키와 가짜 조심은 처음 그 일이 생길 때 따로 알려 줌 (Hints). 거래·강화 결과엔 조수가 한마디 (React)
// 만들기·상점 단계는 끝낼 때까지 날짜와 상관없이 이어지고, 마지막에 조수가 마무리 말을 함
// Say로 넣은 조수의 말은 튜토리얼이 끝난 뒤에도 대화 상자로 나옴 (예: 첫 임대료 전날 알림)
// 기본 안내가 끝나야(BasicsOver: 튜토리얼 끝 또는 3일차 지남) 도적·경비병(5일차~), 귀족(8일차~)이 옴 (CustomerManager.Unlocked)
public static class FirstDaysGuide
{
    public const int LastDay = 3;   // 이날이 지나면 다른 손님들이 오기 시작 (BasicsOver)
    const int DayTwoStep = 5;       // 둘째 날 첫 단계 (강화 무기 팔기)
    public const int DisplayDay = 2; // 진열대를 알려 주는 날 (아침에 WeeklyBill.OnMorning이 달력·빈 상자 다음에 말함) (DailyGoals의 그날 목표)
    const int BuyStep = 2;          // 첫날 두 번째 손님에게 사기
    const int MakeStep = 7;         // 셋째 날 첫 단계 (만들기)

    static EnhanceAnvil anvil;
    static EnhanceAnvil Anvil => anvil != null ? anvil : anvil = Object.FindAnyObjectByType<EnhanceAnvil>(FindObjectsInactive.Include);

    // 이야기 인물 이름 (나중에 정하면 여기만 바꾸면 됨)
    public const string DwarfName = "옛 동료 드워프"; // 가게를 넘겨준 모험가 시절 동료 (남자). 고향으로 돌아감 ("언젠간 한 번 들를지도" 하고 떠남)
    public const string AssistantName = "조수";        // 드워프의 어린 조수(고아, 여자). 가게에서 같이 지내며 튜토리얼 안내, 감정·경비대 부르기를 맡음

    // 화살표가 가리킬 곳: 화면의 버튼·아이템(ui) 또는 세상 속 물건(world)
    public struct Target { public string ui; public Vector3? world; }
    static Target Ui(string id) => new Target { ui = id };
    static Target World<T>() where T : Component
    {
        var o = Object.FindAnyObjectByType<T>();
        return o != null ? new Target { world = o.transform.position } : default;
    }

    class Step
    {
        public string[] talk;                          // 대화 상자에 나오는 조수의 말 (한 칸씩 넘김)
        public System.Func<GameManager, string[]> talkNow; // 그때까지 한 일에 따라 달라지는 말 (있으면 talk 대신)
        public System.Func<GameManager, string> goal;  // 다 읽은 뒤 남는 지금 할 일 한 줄
        public System.Func<GameManager, Target> target;// 화살표
        public System.Func<Item, bool> item;           // 인벤토리에서 가리킬 아이템 (target이 "item"일 때)
        public System.Func<GameManager, bool> done;
        public System.Func<GameManager, bool> ready;  // 이때가 되어야 말을 꺼냄 (없으면 바로). 예: 그 손님이 카운터에 왔을 때
        public bool off;                               // 빼 둔 기능의 단계라 건너뜀 (Features)
        public bool guest;                             // 특정 손님이 와야 시작하는 단계 (카운터가 비면 '다음 손님'을 가리킴)
    }

    // 첫 손님이 사러 오는 물건 (시작할 때 가방에 있음)
    public static string FirstWant => Features.Weapons ? "숏소드" : "여행용 망토"; // 무기를 빼면 망토
    static string FirstWantShort => Features.Weapons ? "검" : "망토"; // 대사용
    static bool IsFirstWant(Item i) => i.recipe.name == FirstWant || (i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == FirstWant);
    static bool IsEnhanced(Item i) => i.recipe.type == ItemType.Weapon && i.level > 0 && !i.fake;
    // 첫날 밤 강화 연습에 쓸 활: 강화 단계가 끝날 때까지 손님·도매·상점에 팔 수 없음 (팔아 버리면 밤에 강화할 무기가 없어 막힘)
    public static bool Reserved(Item i)
    {
        var gm = GameManager.Instance;
        return Features.Enhance && i != null && gm != null && gm.tutorialStep <= 3 && gm.stats.maxEnhance == 0 && i.recipe.name == "활" && i.level == 0 && !i.fake;
    }
    // 강화 이야기(3단계) 전엔 계획을 미리 말하지 않음
    public static string ReservedText => GameManager.Instance != null && GameManager.Instance.tutorialStep < 3
        ? AssistantName + ": 그 활은 아직 팔지 마세요. 곧 쓸 데가 있어요!"
        : AssistantName + ": 활은 오늘 밤 모루에서 강화 연습에 쓸 거예요. 강화한 뒤에 파세요!";
    // 강화할 무기가 가방·모루에 하나도 없음 (활을 다른 데 써 버렸을 때 대비)
    static bool NoWeaponToEnhance(GameManager g) => g.stats.maxEnhance == 0 && OnAnvil() == null && !g.bag.Exists(i => i.recipe.type == ItemType.Weapon && !i.fake);
    // 오늘 가게를 열었다가 닫았음 (영업 종료를 눌렀거나 마감 시간이 됨)
    static bool ClosedToday(GameManager g) => g.stats.openedShop && !TradePanel.IsOpen;
    static Customer Cur => CustomerManager.Instance != null ? CustomerManager.Instance.Current : null;
    static SellCounter counter;
    // 카운터 앞에 와서 거래할 수 있는 손님 (오는 중이면 null)
    static Customer AtCounter { get { if (counter == null) counter = Object.FindAnyObjectByType<SellCounter>(); return counter != null ? counter.Ready() : null; } }

    // 팔거나 맡기러 온 손님이 있는데 아직 물건을 내 쪽으로 안 가져옴
    static bool NotTaken => AtCounter != null && (AtCounter.role == CustomerRole.Seller || AtCounter.role == CustomerRole.Pawn) && AtCounter.offer == null;

    public const string Guest = "[손님]"; // 대화 줄 앞에 붙이면 조수 대신 카운터의 손님이 말함 (두 줄까지: 세 줄이면 말풍선이 손님 이름에 닿음)
    public const int PawnStep = 6; // 전당 손님 단계 (SellCounter가 이 단계에 맡은 물건은 꼭 찾으러 오게 함)

    // 첫날: 가게 열기 → 검 팔기 → 사기 → 밤에 모루 강화(돌려받기까지) → 잠
    // 둘째 날: 강화 무기 팔기 → 전당 / 셋째 날: 만들기 → 일반 상점 (셋째 날 목표가 '무기를 만들어 팔기')
    // C(평판)·G(제작 안내서)와 가짜 조심은 그 일이 처음 생길 때 조수가 따로 알려 줌 (Hints)
    static readonly string[] ShopTalk = { "여기가 이제 사장님 가게예요!\n모험하실 때 쓰던 물건은 가방에 잘 챙겨 뒀어요.", $"우리 첫 목표는 임대료예요!\n{Calendar.StartMonth}월 {WeeklyBill.FirstPayDay}일 아침까지 {Money.Say(WeeklyBill.Rent)}를 모아야 해요.\n모자란 돈은 빚으로 남고 이자까지 붙으니 조심하세요.", "어, 벌써 손님이 와 계시네요!\n카운터로 가서 문을 열어 주세요." };
    static readonly Step[] Steps =
    {
        new Step { // 0
            talk = Features.Opening ? ShopTalk : new[] { $"안녕하세요, 사장님! 기다리고 있었어요.\n저는 여기서 지내며 가게 일을 돕는 {AssistantName}예요.", ShopTalk[0], ShopTalk[1], ShopTalk[2] }, // 오프닝을 뺐으면 조수가 여기서 인사 // 시작 검·활이 어디서 났는지. 첫 손님(숙련 모험가)은 오프닝 뒤 이미 카운터 앞에 와 있음 (OpeningCutscene.StartFirstDay)
            goal = g => "카운터로 가서 가게 문 열기",
            target = g => World<SellCounter>(),
            done = g => g.stats.openedShop },
        new Step { // 1
            talk = new[] { Guest + "저기... 어? 당신... 그 유명한 모험가 아니오? 가게를 차렸다니!\n마침 잘됐소. " + (Features.Weapons ? "모험에 들고 갈 검이 하나 필요하던 참이오." : "산을 넘을 때 두를 망토가 하나 필요하던 참이오."), $"와, 사장님 그렇게 유명한 분이셨어요?\n마침 {Josa.I(FirstWantShort)} 하나 있어서 카운터에 올려 뒀어요.", "값도 괜찮게 쳐 주시네요. 이대로 거래해 보세요!\n물건을 손님에게 끌어다 건네도 돼요." },
            goal = g => $"'거래한다'를 눌러 {FirstWantShort} 팔기",
            target = g => Ui("trade"),
            item = IsFirstWant,
            ready = g => AtCounter != null,
            done = g => g.stats.counterSold > 0 || g.firstDayStep >= 2 || ClosedToday(g) }, // 첫 손님을 돌려보냈으면 다음 손님이 올 때 넘어감. 못 팔고 영업을 마쳐도 강화 안내로 넘어감
        new Step { // 2
            // 값 깎기는 물건을 가져온 다음에 이어서 (BuyLesson), 가게 닫는 법은 하나 사고 나서 (Tick)
            talkNow = g => new[] { (g.stats.counterSold > 0 ? "첫 손님이 기분 좋게 가셨어요!\n" : "괜찮아요, 손님은 또 오시니까요!\n") + "이번 분은 물건을 팔러 오셨나 봐요.", "이렇게 싸게 사 뒀다가 비싸게 파는 게 우리 장사예요.\n우선 무슨 물건인지 가까이서 볼까요?", "손님 앞에 물건이 놓여 있죠?\n클릭하거나, 잡아서 사장님 앞으로 끌어오면 돼요.\n'거래한다'를 눌러도 가져올 수 있어요." },
            goal = g => AtCounter == null || AtCounter.role != CustomerRole.Seller ? "물건을 팔러 온 손님에게 하나 사 보기" : NotTaken ? "손님 앞의 물건을 클릭하거나 내 앞으로 끌어오기"
                      : lookStep == 1 ? "앞에 놓인 물건을 클릭해서 가까이 들어 보기" : lookStep == 2 ? "물건을 잡고 끌어서 앞뒤로 돌려 보기" : lookStep == 3 ? "물건 옆 빈 곳을 클릭해서 내려놓기" : "'거래한다'를 눌러 물건 사기",
            guest = true,
            ready = g => AtCounter != null && AtCounter.role == CustomerRole.Seller,
            target = g => AtCounter == null || AtCounter.role != CustomerRole.Seller ? default : NotTaken ? Ui("good") : lookStep == 1 ? Ui("offer") : lookStep == 2 || lookStep == 3 ? default : Ui("trade"),
            done = g => g.stats.counterBought > 0 || ClosedToday(g) }, // 안 사고 영업을 마쳐도 강화 안내로 넘어감
        new Step { // 3 (강화하고 인벤토리로 돌려받기까지) 장사를 마치면 조수가 말을 꺼내며 모루로 이끎
            off = !Features.Enhance,
            // 모루 화면에서는 할 때마다 조수가 이어서 설명함: 모루를 열면 → 활을 올리면 → 첫 망치질 결과 (AnvilLesson·Struck)
            talk = new[] { "오늘 장사 수고하셨어요, 사장님!\n첫날치고 아주 훌륭했어요.", "참, 가방에 남은 그 활 말인데요...\n그대로 팔기엔 좀 아깝지 않아요?", "무기는 모루에서 두드려 강화할 수 있어요.\n강화한 무기는 훨씬 비싸게 팔려요!", "제가 옆에서 알려 드릴게요.\n저기 모루로 가 볼까요?" },
            ready = g => !TradePanel.IsOpen,
            item = i => i.recipe.name == "활" && i.level == 0 && !i.fake,
            goal = g => TradePanel.IsOpen ? "장사를 마치면 모루에서 활 강화 (일찍 닫아도 돼요)"
                      : g.stats.maxEnhance > 0 ? (AnvilPanel.IsOpen ? "'무기 회수'를 눌러 활을 인벤토리로 돌려받기" : "모루에서 강화한 무기 돌려받기")
                      : NoWeaponToEnhance(g) ? "작업대에서 무기를 만들어 모루에서 강화하기"
                      : !AnvilPanel.IsOpen ? "모루로 가기"
                      : OnAnvil() == null ? "인벤토리의 활을 끌어다 모루 위에 놓기"
                      : "모루를 클릭하거나 '망치로 내려치기'를 눌러 +1로 강화하기",
            target = g => TradePanel.IsOpen ? default
                        : AnvilPanel.IsOpen ? Ui(OnAnvil() == null ? "item" : g.stats.maxEnhance > 0 ? "retrieve" : "hit")
                        : NoWeaponToEnhance(g) ? World<Workbench>() : World<EnhanceAnvil>(),
            done = g => g.stats.maxEnhance > 0 && OnAnvil() == null && g.bag.Exists(i => i.recipe.type == ItemType.Weapon && i.level > 0) },
        new Step { // 4
            talkNow = g => new[] { Features.Enhance ? "잘하셨어요! 내일 무기를 찾는 손님이 오면\n그 활을 내밀어 보세요. 값을 더 쳐 줄 거예요." : "오늘 장사 수고하셨어요, 사장님!\n" + (g.stats.counterSold > 0 && g.stats.counterBought > 0 ? "첫날인데 팔기도 하고 사기도 하고, 아주 잘하셨어요." : g.stats.counterSold + g.stats.counterBought > 0 ? "첫날에 거래까지 하셨으니 시작이 좋아요." : "첫날이라 낯설죠? 내일은 더 잘될 거예요."), Features.Bedroom ? "이제 푹 쉬세요. 밤 12시 전에 침대에서 주무시면\n하루 정산을 보고 다음 날로 넘어가요." : "카운터로 가시면 오늘 번 돈을 정리하고\n하루를 마칠 수 있어요.", "혹시 나중에 빚이 생기면, 그때도 거기서 미리 갚을 수 있어요.\n두 번 연속으로 크게 밀리면 제일 비싼 물건을 가져가 버리니까\n빚은 틈틈이 갚아 두세요. 그럼 내일도 힘내요!" },
            ready = g => !TradePanel.IsOpen,
            goal = g => TradePanel.IsOpen ? "" : Features.Bedroom ? "침대에서 자기" : "카운터로 가서 하루 마치기",
            target = g => TradePanel.IsOpen ? default : !Features.Bedroom ? World<SellCounter>() : InShop ? World<Bed>() : NearestDoor(),
            done = g => g.day > 1 },
        new Step { // 5 (DayTwoStep)
            off = !Features.Enhance,
            talk = new[] { "오늘은 무기를 찾는 손님이 와요.\n어젯밤 강화한 무기를 내밀어서\n강화한 만큼 받아 내 보세요!" },
            goal = g => !TradePanel.IsOpen ? "카운터로 가서 가게 문 열기" : "강화한 무기를 내밀어 팔기",
            target = g => !TradePanel.IsOpen ? World<SellCounter>() : Ui("trade"),
            item = IsEnhanced,
            done = g => g.stats.soldEnhanced || g.firstDayStep >= 5 || g.day > 2 }, // 강화 무기 손님이 그냥 갔으면 전당 손님이 올 때 넘어감
        new Step { // 6 (PawnStep) 거래 전엔 짧게. 거래 뒤 이자·기한은 SellCounter가 Say로, 가짜 조심은 Hints가 처음 수상한 물건 때
            off = true, // 전당 손님은 지금 안 나옴 (CustomerManager.FirstDayType)
            talk = new[] { "아, 이분은 전당 손님이에요!", "전당은 손님의 물건을 맡고 돈을 빌려주는 거예요.\n'거래한다'를 눌러 돈을 빌려줘 보세요.\n(옆의 ▲▼로 빌려줄 돈을 깎을 수도 있어요)" },
            goal = g => Cur != null && Cur.role == CustomerRole.Pawn ? "'거래한다'를 눌러 돈 빌려주기" : "'다음 손님'을 불러 전당 손님 맞기",
            target = g => Ui(Cur != null && Cur.role == CustomerRole.Pawn ? "trade" : "next"),
            guest = true,
            ready = g => AtCounter != null && AtCounter.role == CustomerRole.Pawn,
            done = g => g.stats.pawned || (g.firstDayStep >= 5 && (Cur == null || Cur.role != CustomerRole.Pawn)) || g.day > 2 },
        new Step { // 7 (MakeStep, 셋째 날)
            off = !Features.Craft,
            talk = new[] { "오늘은 만드는 걸 배워 볼까요?", "무기 보는 눈은 있으셔도 만드는 건 처음이시죠?\n작업대에서 하나 만들어 보세요." },
            goal = g => "작업대에서 무기 만들기",
            target = g => InShop ? World<Workbench>() : NearestDoor(),
            ready = g => g.day >= 3 && !TradePanel.IsOpen,
            done = g => talkedStep == MakeStep && g.stats.crafted > craftAtTalk },
        new Step { // 8
            off = !Features.Travel,
            talk = new[] { (Features.Weapons ? "생필품이나 무기는" : "생필품은") + " 문으로 나가 일반 상점에서 살 수 있어요.\n하나 사 보세요." },
            goal = g => "문으로 나가 일반 상점에서 물건 사기",
            target = StoreTarget,
            ready = g => !TradePanel.IsOpen,
            done = g => g.stats.storeBuys > 0 },
        new Step { // 9 마무리 (말만 하고 끝)
            talk = new[] { "사장님, 벌써 장사꾼 다 되셨는데요?\n처음 보는 일이 생기면 그때그때 알려 드릴게요.\n앞으로도 잘 부탁드려요!" },
            goal = g => "",
            target = g => default,
            ready = g => !TradePanel.IsOpen && (g.night || g.day > 2), // 둘째 날 아침이 아니라 그날 장사를 마친 뒤에
            done = g => talkedStep == g.tutorialStep },
    };

    // ---- 처음 생길 때 한 번만 하는 안내 (튜토리얼이 끝난 뒤에도). 본 것은 stats에 저장
    // 손님과 거래하는 중이 아닐 때 (영업 중이면 카운터가 빈 사이, 손님이 떠난 바로 뒤)
    static bool Between => (!TradePanel.IsOpen || Cur == null) && Time.unscaledTime >= ReactUntil; // 조수의 한마디가 떠 있으면 끝난 뒤에
    // 장사와 상관없는 안내(평판)는 영업을 마친 뒤에 (영업 중에 게임을 멈추며 끼어들지 않게)
    // 튜토리얼 단계 말(예: 첫 장사 뒤 강화 안내)이 남아 있으면 그 말을 먼저 하고 나서
    static bool Closed => !TradePanel.IsOpen && Time.unscaledTime >= ReactUntil
        && (GameManager.Instance == null || Done(GameManager.Instance) || talkedStep == GameManager.Instance.tutorialStep);
    // 진열대 안내 (진열대를 보여 주면서)
    public static void SayDisplay(string first) => SayLook(_ => StandBounds, first + "\n창가에 물건을 올려 두면 지나가던 손님이 보고 들어와요.\n시세대로, 가끔은 더 비싸게도 사 가세요!");
    static Bounds? StandBounds
    {
        get
        {
            Bounds? all = null;
            foreach (var d in DisplayStand.All) { var b = TradePanel.BoundsOf(d.gameObject); if (all == null) all = b; else { var a = all.Value; a.Encapsulate(b); all = a; } }
            return all;
        }
    }

    static void Hints(GameManager gm)
    {
        var s = gm.stats;
        if (!s.hintRep && gm.day > 2 && Closed && (gm.trust != 30 || gm.fame != 0 || gm.shady != 0)) // 둘째 날은 배울 게 많아서 셋째 날부터
        {
            s.hintRep = true;
            Say("우리 가게 소문이 조금씩 돌고 있대요!\n사람들이 가게를 어떻게 보는지 평판을 한번 살펴보세요.");
        }
        if (!s.hintMemo && TradePanel.IsOpen && AtCounter == null && MemoPad.Notes.Count > 0) // 처음 의뢰를 받고 손님이 돌아선 뒤
        {
            s.hintMemo = true;
            SayAt("memo", "부탁받은 물건은 메모장에 적어 뒀어요!\n누가 무엇을 찾고 언제 다시 오는지 볼 수 있어요.", "물건을 팔러 오는 손님이 가져올지도 몰라요.\n약속한 날까지 구해 두면 시세보다 훨씬 비싸게 사 주신대요!", "메모장은 카운터 위에 놓아둘게요.\n문을 닫은 뒤에도 언제든 펴 보세요.");
        }
        if (!s.hintRumor && TownTalk.Heard && Between)
        {
            s.hintRumor = true;
            Say("방금 창밖에서 하는 말 들으셨어요?\n던전 소식이나 이름난 장인 이야기가 자주 들려요.", "잘 기억해 두면 나중에 손님이 가져온 물건이\n진짜인지 가려낼 때 도움이 될 거예요!", "가품 같은 물건은 인벤토리에서 오른쪽 클릭해\n표시해 둘 수도 있어요. 섞이지 않게요!");
        }
        if (!s.hintFakeSale && Between && gm.AnyOwned(i => i.AsFake))
        {
            s.hintFakeSale = true;
            Say("가품은 도매로 넘기면 은화 1개밖에 못 받아요.", "손님에게 내밀 수도 있지만, 어디서 난 물건인지 물어볼 거예요.\n창밖에서 도는 소문과 말이 맞아야 믿어 줄걸요?", "나중에 속은 걸 알면 다시 찾아올지도 몰라요...\n어떻게 할지는 사장님께 맡길게요.");
        }
        if (!gm.fakes.canEngrave && gm.shady >= FakeSale.LearnShady && Closed && gm.day >= CustomerTypes.BadGoodsFromDay)
        {
            gm.fakes.canEngrave = true;
            Say("사장님, 문틈에 이런 쪽지가 끼어 있었어요.\n'칼날에 새긴 이름은 고칠 수 있다. 이름 하나로 값이 달라지지.'", "검에 새긴 이름을 고쳐 새기는 법이 적혀 있네요...\n인벤토리에서 검을 오른쪽 클릭하면 할 수 있대요.", "누가 보낸 걸까요? 들키면 큰일 날 것 같은데...\n어떻게 할지는 사장님께 맡길게요.");
        }
        if (!s.hintChess && Closed && gm.AnyOwned(i => i.recipe.group == ChessShelf.Group))
        {
            s.hintChess = true;
            Say("체스 말을 구하셨네요!\n가게 안쪽 벽 앞의 체스판에 올려 두면 예쁠 거예요.", $"체스 말은 모두 {gm.chess.Count}종류예요.\n팔러 온 손님이 가끔 가져오니 한번 다 모아 보세요!");
        }
        // 진열대: 둘째 날 아침에 못 들었으면(튜토리얼을 건너뛰었을 때) 여기서 (안 쓰면 물건이 잘 안 팔려 쌓이기만 함). 혼자 알아내 써 봤으면 넘어감. DailyGoals의 둘째 날 목표와 짝
        if (!s.hintDisplay && gm.day >= DisplayDay && !gm.night && !TradePanel.IsOpen && DisplayStand.All.Count > 0)
        {
            s.hintDisplay = true;
            if (!s.displayed) SayDisplay("오늘은 진열대를 써 볼까요?");
        }
        var c = AtCounter;
        if (!s.hintPeople && c != null && !string.IsNullOrEmpty(c.character))
        {
            s.hintPeople = true;
            SayAt("talk", "이분은 앞으로도 종종 들르실 것 같아요!\n'이야기 나누기'로 말을 걸어 보세요.\n친해지면 가게에 도움이 되는 일도 해 주신대요.");
        }
        if (!s.hintFake && c != null && (c.role == CustomerRole.Seller || c.role == CustomerRole.Pawn)
            && counter.CanAskAssistant(c) && CustomerTypes.BadGoodsOn(gm) && !c.offer.hiddenLevel)
        {
            s.hintFake = true;
            SayAt("ask", "사장님, 잠깐만요! 요즘 장물이나 가품을\n슬쩍 끼워 파는 손님이 있대요.", "미심쩍으면 '물건 살펴보기'로 직접 살펴보세요.\n돈은 안 들지만, 잘못 볼 때도 있어요.", $"꼭 확실해야 할 땐 저한테 감정을 부탁하세요.\n하루에 {SellCounter.AskPerDay}번까지는 봐 드릴 수 있어요!");
        }
        bool unknown = c != null && c.role == CustomerRole.Seller && c.offer != null && c.offer.qualityHidden; // 상태를 모르는 물건이 앞에 있음
        if (!s.hintWeapon && unknown && !Looking && c.offer.recipe.type == ItemType.Weapon)
        {
            s.hintWeapon = true;
            if (flawStep < 5) Say("무기는 사기 전에 상태를 꼭 봐야 해요!\n무기를 클릭해 들고, 잡고 끌어서 앞뒤로 돌려 보세요.\n녹이나 이 빠진 자국, 장인의 표식이 있을지도 몰라요.", "흔적이 옅으면 더 가까이 들여다보세요.\n아주 옅은 건 돋보기를 대 봐야 보여요.", "다 훑어봐도 아무것도 없으면 보통 무기예요.\n흠이 있으면 값을 깎고, 좋은 무기면 놓치지 마세요!");
            else Say("무기마다 흠이 있는 자리도, 뚜렷한 정도도 달라요.\n옅은 건 가까이서, 아주 옅은 건 돋보기로 보세요.\n다 봐도 아무것도 없으면 보통 무기예요.");
        }
        if (!s.hintQuality && unknown && !Looking && c.offer.recipe.type != ItemType.Weapon)
        {
            s.hintQuality = true;
            Say("같은 물건이라도 상태에 따라 값이 달라요!\n물건을 클릭해 들고, 잡고 끌어서 돌려 보세요.\n뒤나 밑에 흔적이 숨어 있어요.", "상태가 좋으면 조금 비싸게 사도 괜찮고,\n나쁘면 값을 깎거나 안 사는 게 나아요.\n손님도 모르고 가져올 때가 있어요!");
        }
        if (s.hintQuality && !s.hintWater && !Talking && counter.CanWaterTest(c))
        {
            s.hintWater = true;
            Say("달걀과 후추는 겉이 멀쩡해도 속을 알 수 없어요.\n그럴 땐 물에 넣어 보면 돼요!", $"신선한 달걀은 가라앉고, 상한 달걀은 떠요.\n가짜를 섞은 후추는 물에서 부서지고요.\n대신 {GoodsQuality.WaterMinutes}분이 걸려요.");
        }
        if (!s.hintGuard && c != null && c.role == CustomerRole.Guard)
        {
            s.hintGuard = true;
            Say("어떡해요, 경비병이 장물을 찾으러 왔어요!\n모르고 산 장물도 압수당하지만 벌금은 가벼워요.", $"알고 가진 장물이 {SellCounter.JailAt}개 이상 나오면\n감옥에 {SellCounter.JailDays}일이나 갇혀요!\n모르고 산 것까지 모두 {SellCounter.JailAtUnknown}개 이상이어도 갇혀요.", "뇌물을 주면 그냥 돌아가 주기도 한대요.\n안 통하면 벌금이 두 배니까 잘 생각하세요.");
        }
        if (!s.hintAppraise && c != null && c.unaware && c.offer != null && c.offer.hiddenLevel)
        {
            s.hintAppraise = true;
            Say("저 손님은 물건 값을 잘 모르나 봐요!\n'물건 살펴보기'로 직접 보거나, 저한테 감정을 부탁하세요.\n강화된 무기라면 싸게 살 기회예요.");
        }
    }

    // ---- 첫날 두 번째 손님: 물건을 가져오면 → 들어 보기 → 돌려 보기 → 내려놓기 → 사는 법과 값 깎기 (한 번씩)
    // 설명을 다 안 듣고 바로 사거나 거절해도 막지 않음
    static int lookStep; // 0 아직 안 가져옴, 1 들어 보기, 2 돌려 보기, 3 내려놓기, 4 끝
    public static bool Looking => FlawOn || GameManager.Instance.tutorialStep == BuyStep && lookStep < 4;
    static void BuyLesson(GameManager gm)
    {
        if (lookStep >= 4 || gm.tutorialStep != BuyStep || talkedStep != BuyStep || gm.stats.counterBought > 0 || extra.Count > 0) return;
        var c = AtCounter;
        if (c == null || c.role != CustomerRole.Seller || c.offer == null) return;
        if (lookStep == 0)
        {
            lookStep = 1;
            if (!TradePanel.Inspecting) { SayAt("offer", $"{Josa.Eul(c.offer.recipe.name)} 가져오셨네요!\n사기 전에 꼼꼼히 봐야죠. 물건을 클릭해서 가까이 들어 보세요."); return; }
        }
        if (lookStep == 1)
        {
            if (!TradePanel.Inspecting) return;
            lookStep = 2;
            Say("이제 물건을 잡고 이리저리 끌어 보세요.\n끄는 쪽으로 돌아가니까 뒤쪽이랑 밑바닥까지 다 볼 수 있어요." + (c.offer.recipe.type == ItemType.Weapon ? "\n작은 흠은 마우스 휠을 굴려 가까이 보면 돼요." : ""));
            return;
        }
        if (lookStep == 2 && TradePanel.Inspecting)
        {
            if (!TradePanel.LookedOver) return;
            lookStep = 3;
            Say("잘하셨어요! 이 물건은 멀쩡해 보이네요.\n다 보셨으면 물건 옆 빈 곳을 클릭해서 내려놓으세요.");
            return;
        }
        if (TradePanel.Inspecting) return;
        lookStep = 4;
        SayAt("trade", "마음에 들면 '거래한다'로 사고,\n아니면 '거절'로 돌려보내셔도 돼요.",
              "비싸다 싶으면 금화·은화 위아래의 ▲▼로 값을 낮춰 불러 보세요.\n너무 많이 깎으면 손님이 화나서 가 버리니 조심하시고요!",
              "반대로 팔 때는 값을 올려 부를 수 있어요.\n흥정도 하다 보면 금방 느실 거예요!");
    }

    // ---- 둘째 날: 물건을 잘 살펴보고 사야 한다는 수업. 장사를 시작하면 한마디 → 흠 있는 검을 팔러 온 손님(Customer.flawLesson)
    // → 가져오기 → 들고 돌려 보기 → "봐요, 상태가 이렇죠?" → 값 깎기. 그냥 사거나 거절해도 막지 않음
    static int flawStep; // 0 시작 전, 1 손님 기다림, 2 가져오기, 3 살펴보기, 4 값 깎기, 5 끝
    static Customer flawGuest; static Item flawItem; static int flawAsk;
    public static bool FlawOn => flawStep >= 2 && flawStep <= 4;
    static string FlawGoal => flawStep == 2 ? "손님 앞의 검을 클릭하거나 내 앞으로 끌어오기"
                            : flawStep == 3 ? (TradePanel.Inspecting ? "검을 잡고 끌어서 날에 흠이 있는지 살펴보기" : "검을 클릭해서 가까이 들어 보기")
                            : "금화·은화 아래의 ▼로 값을 낮추고 '거래한다' 누르기";
    static void FlawLesson(GameManager gm)
    {
        if (flawStep >= 5 || extra.Count > 0 || (!FlawOn && (gm.day != 2 || Done(gm)))) return;
        var c = AtCounter;
        if (flawStep == 0)
        {
            if (!TradePanel.IsOpen || gm.weapons.Count == 0 || (gm.firstDayStep > 5 && (Cur == null || !Cur.flawLesson))) return;
            flawStep = 1;
            Say("참, 오늘부터는 물건을 잘 살펴보고 사셔야 해요!\n멀쩡해 보여도 흠이 있는 물건이 섞여 들어오거든요.");
            return;
        }
        if (flawStep == 1)
        {
            if (c == null || !c.flawLesson || c.lots.Count == 0) return;
            flawStep = 2;
            flawGuest = c; flawItem = c.lots[0].item; flawAsk = c.lots[0].ask;
            SayAt("good", "마침 검을 팔러 오셨네요.\n앞으로 가져와서 저랑 같이 살펴봐요.");
            return;
        }
        if (c != flawGuest || c.lots.Count == 0) // 샀거나 돌려보냄
        {
            bool seen = flawStep == 4, bought = flawItem.cost > 0 && gm.AnyOwned(i => i == flawItem);
            flawStep = 5; flawGuest = null;
            React(true, !bought ? "잘하셨어요. 흠 있는 물건은 안 사도 돼요!"
                      : !seen ? "앗, 흠이 있는 검이었어요! 다음엔 꼭 살펴봐요."
                      : flawItem.cost < flawAsk ? $"{Money.Say(flawAsk - flawItem.cost)}나 깎으셨어요! 잘하셨어요."
                      : "다음엔 흠을 찾으면 값을 깎아 보세요!");
            return;
        }
        if (c.offer == null) return;
        if (flawStep == 2)
        {
            flawStep = 3;
            SayAt("offer", "가까이 들고 천천히 돌려 보세요.\n날이 상하진 않았는지 잘 살펴보시고요!");
            return;
        }
        if (flawStep == 3 && !flawItem.qualityHidden)
        {
            flawStep = 4;
            Say($"봐요! {GoodsQuality.Clue(flawItem)}.\n멀쩡하면 {Money.Say(flawItem.recipe.sellPrice)}짜리지만, 이런 검은 {Money.Say(flawItem.SellPrice)}밖에 안 해요.\n그런데 {Money.Say(c.askPrice)}를 달라고 하시네요!");
            SayAt("trade", $"값을 깎아 보세요!\n금화·은화 아래의 ▼를 눌러서 {Money.Say(flawItem.SellPrice)}보다 싸게 불러 보는 거예요.");
        }
    }

    // ---- 손님이 떠나 카운터가 빈 사이에 하는 말: 첫 거래 뒤 도매 처분, 처음 하나를 산 뒤 가판대와 가게 닫기
    const float GapWait = 1.6f; // 동전이 오가는 모습이 끝난 뒤에 (말하는 동안 게임이 멈추므로)
    static bool boughtFirst;
    static float emptyFrom = -1;
    static void GapTalk(GameManager gm)
    {
        if (!TradePanel.IsOpen) boughtFirst = false; // 말할 틈 없이 장사를 마쳤으면 다음 날까지 끌고 가지 않음
        if (!TradePanel.IsOpen || Cur != null) { emptyFrom = -1; return; }
        if (emptyFrom < 0) emptyFrom = Time.time;
        if (Time.time - emptyFrom < GapWait) return;
        if (boughtFirst)
        {
            boughtFirst = false;
            Say("잘 사셨어요! 산 물건은 가판대에 올려 뒀어요.\n찾는 손님이 오면 초록 테두리가 쳐지니까 금방 찾으실 거예요.",
                $"이제 손님이 계속 찾아올 거예요. {GameManager.CloseHourText}에 문을 닫지만\n힘드시면 '영업 종료'로 일찍 마치셔도 돼요." + (Features.Enhance ? "\n장사가 끝나면 보여 드릴 게 있어요!" : ""));
        }
        else if (!gm.stats.hintWholesale && gm.stats.trades + gm.stats.counterSold > 0 && gm.AnyOwned(_ => true))
        {
            gm.stats.hintWholesale = true;
            if (gm.day == 1) SayAt("shelf", "가판대에 있는 건 문 열기 전에 제가 미리 들여놓은 물건이에요.\n다 사장님 거니까, 찾는 손님이 있으면 파시면 돼요!");
            SayAt("wholesale", "도무지 안 팔리는 물건은 손님이 없을 때\n'도매 처분'으로 도매상에 넘길 수도 있어요.\n시세의 절반밖에 못 받으니까 급할 때만 쓰세요!");
        }
    }

    // ---- 손님 성향: 느긋함·보통·자존심 셈을 처음 만날 때마다 한 번씩 (첫 손님은 늘 느긋함). 본 것은 stats.hintTemper (비트 1·2·4)
    static void TemperTalk(GameManager gm)
    {
        var c = AtCounter;
        if (!TradePanel.IsOpen || c == null || !counter.CanAsk(c)) return;
        if (!Done(gm) && talkedStep != gm.tutorialStep && (Steps[gm.tutorialStep].ready == null || Steps[gm.tutorialStep].ready(gm))) return; // 단계 말을 먼저
        if (FlawOn || !Done(gm) && Looking && gm.stats.counterBought == 0) return; // 물건 보는 법을 배우는 동안엔 끼어들지 않음
        int bit = c.walkOffBase < 0.12f ? 1 : c.walkOffBase < 0.3f ? 2 : 4; // Customer.Temper와 같게
        if ((gm.stats.hintTemper & bit) != 0) return;
        string head = gm.stats.hintTemper == 0 ? "아, 왼쪽 아래 '손님 성향'도 같이 봐 두세요.\n" : "";
        gm.stats.hintTemper |= bit;
        SayAt("temper", head + (bit == 1 ? "이분은 느긋하시네요. 값을 조금 세게 불러도 잘 안 떠나세요."
                              : bit == 2 ? "이분 성향은 '보통'이에요.\n흥정은 받아 주시지만, 너무 세게 부르면 떠나실 수 있어요."
                                         : "이분은 자존심이 세 보여요!\n무리하게 부르면 바로 가 버리시니 조금씩만 흥정하세요."));
    }

    // ---- 첫날 밤 강화 수업 (3단계, 모루 화면에서): 할 때마다 조수가 이어서 설명
    // 모루를 열면 → 활 올리기 / 활을 올리면 → 확률·망치질 값 / 첫 실패 → 괜찮다고 / 첫 성공 → 오른 값·위험(하락·부서짐)·멈출 때 → 회수
    const int EnhanceStep = 3;
    static int lesson; // 한 말 (비트: 1 모루 열기, 2 올리기, 4 실패, 8 성공)
    static bool AnvilLessonOn(GameManager gm) => gm.tutorialStep == EnhanceStep && talkedStep == EnhanceStep && AnvilPanel.IsOpen;
    static void AnvilLesson(GameManager gm)
    {
        if (gm.tutorialStep != EnhanceStep) { lesson = 0; return; }
        if (!AnvilLessonOn(gm) || gm.stats.maxEnhance > 0) return;
        var slot = OnAnvil();
        if (slot == null && (lesson & 1) == 0 && !NoWeaponToEnhance(gm))
        {
            lesson |= 1;
            Say("여기가 강화 모루예요!");
            SayAt("item", "먼저 인벤토리에서 활을 끌어다\n모루 위에 올려놓으세요.");
        }
        else if (slot != null && (lesson & 2) == 0)
        {
            lesson |= 3;
            SayAt("anvilInfo", $"왼쪽 창을 보세요.\n지금 성공 확률은 {Anvil.Chance}%,\n망치질 한 번에 {Money.Say(EnhanceAnvil.GoldFor(slot))}가 들어요.",
                  "단계가 오를수록 성공 확률은 내려가고\n망치질 값은 올라가요.\n대신 그만큼 비싸게 팔 수 있죠!");
            SayAt("hit", "자, 모루를 클릭하거나\n'망치로 내려치기'를 눌러 깡! 내려쳐 보세요.");
        }
    }

    // 망치질 결과 (EnhanceAnvil이 부름). 강화 수업 중 첫 실패·첫 성공에 설명을 이어 감
    public static void Struck(EnhanceAnvil.StrikeResult r, Item slot)
    {
        var gm = GameManager.Instance;
        if (gm == null || !AnvilLessonOn(gm) || slot == null) return;
        if (r == EnhanceAnvil.StrikeResult.Fail && (lesson & 12) == 0)
        {
            lesson |= 4;
            Say("앗, 실패했네요.\n그래도 +0~+2에서는 실패해도\n망치질 값만 들고 무기는 그대로예요.");
            SayAt("hit", "한 번 더 내려쳐 보세요!");
        }
        else if (r == EnhanceAnvil.StrikeResult.Success && (lesson & 8) == 0)
        {
            lesson |= 8;
            int before = new Item(slot.recipe, slot.level - 1).SellPrice;
            SayAt("anvilInfo", $"깡! {slot.Name} 성공이에요!\n활 시세가 {Money.Say(before)}에서 {Money.Say(slot.SellPrice)}로 올랐어요.");
            Say("그런데 강화엔 위험도 있어요.\n+3부터는 실패하면 단계가 내려갈 수 있고,\n+5부터는 아예 부서질 수도 있어요.",
                "그래서 어디서 멈출지가 제일 중요해요.\n들인 돈보다 비싸게 팔 수 있을 때까지만요!");
            SayAt("retrieve", "오늘은 +1이면 충분해요.\n'무기 회수'를 눌러 활을 돌려받으세요.");
        }
    }

    // ---- 조수의 한마디 (게임을 멈추지 않고 잠깐 떴다 사라짐. 거래·강화 결과에 반응)
    public static string ReactText { get; private set; }
    public static float ReactUntil { get; private set; }
    static float reactNext;
    // 여러 말 중 하나를 고름. 너무 자주 말하지 않게 잠깐 쉬고, 가끔은 그냥 넘어감 (always면 꼭 말함)
    public static void React(bool always, params string[] lines)
    {
        if (Talking || lines.Length == 0 || OpeningCutscene.Playing) return;
        if (GameManager.Instance != null && AnvilLessonOn(GameManager.Instance)) return; // 강화 수업 중엔 대화 상자로 설명함
        if (!always && (Time.unscaledTime < reactNext || Random.value > 0.6f)) return;
        ReactText = lines[Random.Range(0, lines.Length)];
        ReactUntil = Time.unscaledTime + 3.5f;
        reactNext = Time.unscaledTime + 15f;
    }

    public static int Count => Steps.Length;
    // 화면에 보이는 번호: 빼 둔 기능의 단계는 세지 않음
    public static int ShownCount => ShownBefore(Steps.Length - 1); // 마지막 단계는 마무리 말뿐이라 빼고
    public static int ShownNumber(GameManager gm) => ShownBefore(gm.tutorialStep) + 1;
    static int ShownBefore(int step)
    {
        int n = 0;
        for (int i = 0; i < step && i < Steps.Length; i++) if (!Steps[i].off) n++;
        return n;
    }

    static Item OnAnvil() => Anvil != null ? Anvil.Slot : null;
    static bool InShop => TravelMenu.Instance == null || TravelMenu.Instance.current == "가게";

    static Target NearestDoor()
    {
        var p = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        TravelDoor best = null;
        foreach (var d in Object.FindObjectsByType<TravelDoor>())
            if (best == null || (d.transform.position - p).sqrMagnitude < (best.transform.position - p).sqrMagnitude) best = d;
        return best != null ? new Target { world = best.transform.position } : default;
    }

    static Target StoreTarget(GameManager g)
    {
        if (TravelMenu.IsOpen) return Ui("travel:일반 상점");
        var store = Object.FindAnyObjectByType<GeneralStore>();
        var p = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        if (store != null && (store.transform.position - p).sqrMagnitude < 25 * 25) return new Target { world = store.transform.position };
        return NearestDoor();
    }

    // 튜토리얼이 끝났는가 (다 했거나, 3일차가 지났거나)
    public static bool Done(GameManager gm) => gm.tutorialStep >= Steps.Length;
    // 첫 며칠의 안내가 끝났는가 (만들기·상점 단계를 미뤄도 4일차부터는 다른 손님이 옴)
    public static bool BasicsOver(GameManager gm) => Done(gm) || gm.day > LastDay;

    // ---- 대화 (읽는 동안 게임 멈춤)
    public static bool Talking { get; private set; }
    public static int EndedFrame { get; private set; } = -10; // 대화가 끝난 프레임 (넘기려고 누른 키·클릭이 바로 다른 데 쓰이지 않게)
    static int talkedStep = -1, page;
    static int craftAtTalk; // 만들기 단계 말을 꺼낼 때의 제작 수 (둘째 날 미리 만들어 둬도 셋째 날 안내를 듣고 한 번 만들어야 넘어감)
    static float talkStart;
    static CursorLockMode prevLock;
    static bool prevVisible;
    static TutorialOverlay overlay;
    static string[] pages = { "" };                            // 지금 대화 상자의 말
    static bool extraTalk;                                     // 단계 말이 아닌 따로 하는 말 (Say)
    static readonly Queue<(string[] lines, string arrow, System.Func<int, Bounds?> look)> extra = new Queue<(string[], string, System.Func<int, Bounds?>)>(); // Say로 넣은 말 (arrow: 가리킬 버튼, look: 쪽마다 바라볼 가게 안 물건. 없으면 null)

    // 단계와 상관없이 조수가 할 말을 대화 상자로 띄움 (튜토리얼 동안. 예: 둘째 날 아침 임대료 안내)
    public static void Say(params string[] lines) => extra.Enqueue((lines, null, null));
    // 화면의 버튼(ui)을 가리키며 하는 말 (예: '진짜인지 물어보기' 버튼)
    static string extraArrow;
    public static void SayAt(string ui, params string[] lines) => extra.Enqueue((lines, ui, null));
    // 가게 안 물건을 보며 하는 말: 그 앞으로 다가가 바라보고, 그 자리만 밝게 두고 테두리를 침 (쪽 번호 → 자리)
    static System.Func<int, Bounds?> extraLook;
    public static void SayLook(System.Func<int, Bounds?> look, params string[] lines) => extra.Enqueue((lines, null, look));
    public static Bounds? LookAt => Talking && extraTalk ? extraLook?.Invoke(page) : null;
    static PlayerController player;
    public static string ExtraArrow => extraTalk ? extraArrow : null;

    // 새 게임·불러오기 때 (SaveSystem.Load): 앞 게임에서 하던 말을 지움. static이라 씬을 다시 열어도 남아 있음
    public static void ResetTalk()
    {
        Talking = false;
        talkedStep = -1;
        page = 0;
        lesson = 0;
        lookStep = 0;
        flawStep = 0; flawGuest = null; flawItem = null;
        boughtFirst = false;
        emptyFrom = -1;
        extraTalk = false;
        extraArrow = null; extraLook = null;
        extra.Clear();
        ReactText = null;
        ReactUntil = reactNext = 0;
    }

    static bool OtherWindow => OpeningCutscene.Playing || (GameManager.Instance != null && GameManager.Instance.pendingIntro) || PauseMenu.IsOpen || WeeklyBill.IsOpen || TravelMenu.IsOpen;

    // 매 프레임 (GameManager.Update)
    public static void Tick(GameManager gm)
    {
        if (overlay == null) overlay = new GameObject("TutorialOverlay").AddComponent<TutorialOverlay>();
        if (Talking)
        {
            if (!PauseMenu.IsOpen)
            {
                Time.timeScale = 0f; // 일시정지 메뉴를 닫으면 1로 돌아가므로 매번 다시 멈춤
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                if (Time.unscaledTime - talkStart > 0.25f && Keys.Next.Down) NextPage();
                if (LookAt is Bounds b)
                {
                    if (player == null) player = Object.FindAnyObjectByType<PlayerController>();
                    if (player != null) player.Face(b.center, 1.7f);
                }
            }
            return;
        }

        if (!Done(gm))
        {
            // 날이 바뀌었는데 전날 단계가 남았으면 그날 단계로 건너뜀
            if (gm.day >= 2 && gm.tutorialStep < DayTwoStep) gm.tutorialStep = DayTwoStep;
            if (gm.day >= 3 && gm.tutorialStep < MakeStep) gm.tutorialStep = MakeStep;
            // 지금 단계를 해냈으면 다음 단계로 (한 번에 한 단계씩)
            if (Steps[gm.tutorialStep].done(gm))
            {
                if (gm.tutorialStep == BuyStep && gm.stats.counterBought > 0) boughtFirst = true; // 손님이 떠난 뒤에 이어서 말함 (GapTalk)
                gm.tutorialStep++;
            }
            while (!Done(gm) && Steps[gm.tutorialStep].off) gm.tutorialStep++; // 빼 둔 기능의 단계
        }

        if (OtherWindow) return;
        BuyLesson(gm);
        FlawLesson(gm);
        if (extra.Count == 0) TemperTalk(gm); // 하던 말을 먼저 마치고
        if (extra.Count == 0) GapTalk(gm);
        if (extra.Count == 0) Hints(gm);
        AnvilLesson(gm);
        // 따로 할 말이 있으면 먼저 (튜토리얼이 끝난 뒤에도)
        if (extra.Count > 0)
        {
            var (lines, arrow, look) = extra.Dequeue();
            extraArrow = arrow; extraLook = look;
            StartTalk(lines, true);
            return;
        }
        if (Done(gm)) return;

        // 새 단계: 조수의 말을 띄움
        var st = Steps[gm.tutorialStep];
        if (talkedStep != gm.tutorialStep && (st.ready == null || st.ready(gm)))
        {
            talkedStep = gm.tutorialStep;
            if (gm.tutorialStep == MakeStep) craftAtTalk = gm.stats.crafted;
            StartTalk(st.talkNow != null ? st.talkNow(gm) : st.talk, false);
        }
    }

    static void StartTalk(string[] lines, bool isExtra)
    {
        pages = lines;
        extraTalk = isExtra;
        page = 0;
        Talking = true;
        talkStart = Time.unscaledTime;
        prevLock = Cursor.lockState; prevVisible = Cursor.visible;
        Time.timeScale = 0f;
    }

    // 다음 말 (마지막이면 대화를 닫고 게임을 다시 움직임). TutorialOverlay의 클릭도 여기로
    public static void NextPage()
    {
        if (!Talking || Time.unscaledTime - talkStart < 0.25f) return;
        var gm = GameManager.Instance;
        page++;
        talkStart = Time.unscaledTime;
        if (gm == null || page >= pages.Length) EndTalk();
    }

    static void EndTalk()
    {
        Talking = false;
        EndedFrame = Time.frameCount;
        if (!PauseMenu.IsOpen) Time.timeScale = 1f;
        Cursor.lockState = prevLock; Cursor.visible = prevVisible;
    }

    // ---- TutorialOverlay가 그릴 때 쓰는 것
    static string Page => pages[Mathf.Min(page, pages.Length - 1)];
    public static string TalkText(GameManager gm) => Page.StartsWith(Guest) ? Page.Substring(Guest.Length) : Page;
    // 말하는 사람: 보통은 조수, [손님] 줄이면 카운터의 손님
    public static string TalkSpeaker(GameManager gm) => !Page.StartsWith(Guest) ? AssistantName : AtCounter != null ? AtCounter.displayName : "손님";
    // 지금 쪽이 손님 대사이고 손님이 카운터에 있으면 그 손님 (대화 상자 대신 손님 머리 위 말풍선으로 그림)
    public static Customer TalkGuest => Talking && Page.StartsWith(Guest) ? AtCounter : null;
    public static bool ExtraTalk => extraTalk; // 단계 말이 아니면 화살표 안 보임
    public static int TalkPage => page;
    public static bool Introduced(GameManager gm) => talkedStep == gm.tutorialStep; // 이 단계의 말을 이미 했는가 (전엔 안내·화살표 안 보임)
    public static int TalkPages(GameManager gm) => pages.Length;
    public static string Goal(GameManager gm) => FlawOn ? FlawGoal : WaitingNext(gm) ? "손님을 기다리기 ('다음 손님'을 누르면 바로 와요)" : Steps[gm.tutorialStep].goal(gm);
    public static Target CurrentTarget(GameManager gm) => FlawOn ? (flawStep == 2 ? Ui(NotTaken ? "good" : "offer") : flawStep == 3 ? (TradePanel.Inspecting ? default : Ui("offer")) : Ui("trade")) : WaitingNext(gm) ? Ui("next") : Steps[gm.tutorialStep].target(gm);
    // 이 단계의 손님(파는 손님·전당 손님)을 기다리는데 카운터가 비었음: '다음 손님'을 가리킴 (그동안 시간만 흐르지 않게)
    public static bool WaitingNext(GameManager gm) => !Done(gm) && !Introduced(gm) && Steps[gm.tutorialStep].guest && TradePanel.IsOpen && Cur == null;

    // 다른 화면이 그린 버튼 위치를 알려 둠 (1920×1080 기준 좌표). 화살표가 가리킬 때 씀
    static readonly Dictionary<string, (Rect r, int frame)> marks = new Dictionary<string, (Rect, int)>();
    public static void Mark(string id, Rect r)
    {
        if (Event.current != null && Event.current.type == EventType.Repaint) marks[id] = (r, Time.frameCount);
    }
    // 인벤토리가 아이템을 그릴 때 부름: 지금 단계가 찾는 아이템이면 위치를 기억 (첫 번째 것만)
    public static void MarkItem(Item it, Rect r)
    {
        var gm = GameManager.Instance;
        if (gm == null || Done(gm) || Steps[gm.tutorialStep].item == null || !Steps[gm.tutorialStep].item(it)) return;
        if (marks.TryGetValue("item", out var m) && m.frame == Time.frameCount) return;
        Mark("item", r);
    }
    public static bool TryGetMark(string id, out Rect r)
    {
        r = default;
        if (!marks.TryGetValue(id, out var m) || Time.frameCount - m.frame > 2) return false;
        r = m.r;
        return true;
    }

    // 화면 아래 조작 안내: 튜토리얼 동안은 배운 키만
    public static string Controls(GameManager gm)
    {
        if (Done(gm)) return "WASD 이동 · 마우스 시점 · Tab/I 인벤토리 · C 평판" + (Features.Craft ? " · G 제작 안내서" : "") + " · E 상호작용 · Q 보조(선택/거절" + (Features.Enhance ? "/회수" : "") + ") · Esc 메뉴";
        int s = gm.tutorialStep;
        string t = "WASD 이동 · 마우스 시점 · E 상호작용";
        if (s >= 0) t += " · Tab/I 인벤토리";
        if (s >= 2) t += " · Q 보조(선택/거절" + (Features.Enhance ? "/회수)" : ")");
        return t + (gm.stats.hintRep ? " · C 평판" : "") + " · Esc 메뉴";
    }
}
