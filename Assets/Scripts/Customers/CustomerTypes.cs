using System.Collections.Generic;
using UnityEngine;

// 손님 종류 정의: 등장 빈도, 이름, 색, 가져오는/원하는 물건, 흥정 성격
// 사는 손님은 강화 단계를 미리 몰라서 "검"처럼 무기 이름으로만 찾음. 강화한 무기를 내밀면 그때 알아보고 강화 시세대로 값을 부름 (Customer.PayFor)
// 손님은 모험가(초보·숙련·베테랑) · 농부 · 도적 · 귀족 4종과 검사하러 오는 경비병. 사기꾼·전당 손님은 코드만 남기고 안 나옴
public static class CustomerTypes
{
    public const float PawnFakeChance = 0.15f; // 전당 손님이 가짜를 맡길 확률 (가짜는 안 찾으러 옴)
    public const float WeaponBuyerChance = 0.35f; // 초보 모험가가 사러 올 때 +1 무기를 찾을 확률의 절반 (나머지는 여행용품)

    // 숙련 모험가 예약 주문
    public const float OrderChance = 0.25f;                   // 무기를 찾는 숙련 모험가 중 예약 주문을 할 수 있는 절반이 정말 주문할 확률
    public const int OrderDaysMin = 2, OrderDaysMax = 4;     // 며칠 뒤 찾으러 오는지
    public const float OrderPriceMin = 1.8f, OrderPriceMax = 2.2f; // 주문한 무기를 사 갈 때 시세 대비 값
    public const int OrderLevelMin = 1, OrderLevelMax = 2;   // 주문하는 무기의 강화 단계 (딱 이 단계만 받음)

    public class Def
    {
        public string type;
        public int weight;     // 등장 빈도 (클수록 자주)
        public Color color;
        public string[] names;
    }

    public static readonly List<Def> All = new List<Def>
    {
        new Def { type = "모험가", weight = 8, color = new Color(0.45f, 0.6f, 0.35f), names = new[] { "모험가 핀", "모험가 미아", "모험가 토비", "모험가 브람", "모험가 세라", "모험가 가렌", "모험가 로웬", "모험가 릴리", "모험가 데릭", "모험가 엘라", "모험가 가스", "모험가 니나" } },
        new Def { type = "농부",   weight = 5, color = new Color(0.4f, 0.55f, 0.25f), names = new[] { "농부 리네", "농부 바질", "농부 할멈 모라", "농부 한스", "농부 마르타", "농부 올가", "농부 피트", "농부 로사", "농부 휴고", "농부 베르타", "농부 닐스", "농부 영감 토마" } },
        new Def { type = "도적",   weight = 3, color = new Color(0.2f, 0.2f, 0.22f),  names = new[] { "도적 시엘", "도적 칼", "도적 쥐눈이" } },
        new Def { type = "귀족",   weight = 4, color = new Color(0.7f, 0.2f, 0.5f),   names = new[] { "귀족 엘리스", "백작 바론", "자작 오스카", "남작 에드문드", "자작 부인 로잘린", "백작 알베르", "남작 부인 마르그리트", "귀족 휴고" } },
        // 기사: 무기·원정 채비를 사거나 헌 무기·전리품·훈장을 파는 손님. 일반 기사 손님은 아직 안 나옴 (weight 0). 인물 세실리아가 이 종류로 옴
        new Def { type = "기사",   weight = 0, color = new Color(0.55f, 0.6f, 0.7f),  names = new[] { "기사 (이름 미정)" } },
        // 지금은 안 나옴 (weight 0): 다시 넣을지 고민 중. 코드는 남겨 둠
        // 사기꾼은 평범한 모험가처럼 보이는 이름과 색을 씀
        new Def { type = "사기꾼",    weight = 0, color = new Color(0.5f, 0.6f, 0.38f),  names = new[] { "모험가 카이", "모험가 로렌", "떠돌이 상인 벤" } },
        new Def { type = "전당 손님", weight = 0, color = new Color(0.65f, 0.55f, 0.45f), names = new[] { "농부 한스", "주민 마르타", "대장장이 볼크", "어부 톰" } },
        new Def { type = "경비병",    weight = 1, color = new Color(0.25f, 0.35f, 0.6f),  names = new[] { "경비병 로크", "경비대장 하겐" } }, // 장물 검사. 이틀에 한 번까지 (CustomerManager.GuardGap)
    };

    // 모험가 실력: 0 초보 / 1 숙련 / 2 베테랑 (이름엔 안 붙음. 나중에 겉모습으로 구분). 나오는 비율은 날이 갈수록 90 / 10 / 0 → 50 / 35 / 15% (RollRank)

    // ── 장물·가품: 팔러 온 손님이 가져온 물건이 장물이거나 가품일 확률 (직업마다) ──
    // 둘 중 하나만 걸림. 가품은 무기·보물에만 있음 (생필품은 가품 없음). 튜토리얼 동안(BadGoodsFromDay 전)에는 안 나옴
    // 도적이 아닌 손님이 장물·가품을 팔 때는 조금 싸게 부름 (너무 싸면 의심해 볼 만하게)
    public class OriginDef { public string type; public float stolen, fake; }
    public static readonly OriginDef[] Origins =
    {
        new OriginDef { type = "모험가", stolen = 0.10f, fake = 0.08f },
        new OriginDef { type = "농부",   stolen = 0.06f, fake = 0.05f },
        new OriginDef { type = "귀족",   stolen = 0.08f, fake = 0.12f },
        new OriginDef { type = "기사",   stolen = 0.05f, fake = 0.04f },
        new OriginDef { type = "도적",   stolen = 0.80f, fake = 0.10f },
    };
    public const int BadGoodsFromDay = 4;
    public const float BadStolenPrice = 0.75f, BadFakePrice = 0.85f; // 도적이 아닌 손님이 부르는 값 배율
    public static bool BadGoodsOn(GameManager gm) => gm != null && gm.day >= BadGoodsFromDay && FirstDaysGuide.BasicsOver(gm);
    public static bool CanBeFake(Item i) => i != null && (i.recipe.type == ItemType.Weapon || i.recipe.type == ItemType.Treasure);

    static void RollOrigin(string type, Item item, ref int ask, ref int min, GameManager gm)
    {
        if (!BadGoodsOn(gm)) return;
        var def = System.Array.Find(Origins, o => o.type == type);
        if (def == null) return;
        float r = Random.value;
        if (r < def.stolen) item.stolen = true;
        else if (r < def.stolen + def.fake && CanBeFake(item)) item.fake = true;
        else return;
        if (type == "도적") return; // 도적은 원래 싸게 부름
        float mul = item.stolen ? BadStolenPrice : BadFakePrice;
        ask = Mathf.Max(1, Mathf.RoundToInt(ask * mul));
        min = Mathf.Max(1, Mathf.RoundToInt(min * mul));
    }

    // 게임에 무기가 있는가. 무기를 뺀 동안(Features.Weapons)에는 무기를 찾거나 팔던 손님이 생필품·보물을 찾거나 팖
    static bool Arms(GameManager gm) => gm.weapons.Count > 0;

    public static readonly string[] Ranks = { "초보", "숙련", "베테랑" };
    // ── 날이 갈수록 비싼 물건을 파는 손님이 늘어남 ──
    // 3일부터는 싼 생필품을 파는 농부와 초보 모험가가 대부분 → 5일부터 도적이 조금씩, 무기·귀한 보물도 → 8일부터 귀족과 베테랑이 조금씩 → 16일쯤 원래 비율
    static float Grow(int day, int from, int full, float a, float b) => Mathf.Lerp(a, b, Mathf.InverseLerp(from, full, day));
    // 종류별 등장 배수 (처음 오는 날은 CustomerManager.Unlocked)
    public static float DayMul(GameManager gm, string type) => type switch
    {
        "농부" => Grow(gm.day, 3, 10, 2f, 1f),
        "도적" => Grow(gm.day, CustomerManager.ShadyFromDay, 12, 0.1f, 1f),
        "귀족" => Grow(gm.day, CustomerManager.RichFromDay, 16, 0.1f, 1f),
        _ => 1f,
    };
    // ── 비싼 물건이 처음 나오는 날 ── 손님이 팔러 오는 것도, 콕 집어 찾는 것도 이 값(은화)까지만
    // 천천히 장사하는 사람도 사고 나서 밑천이 반쯤 남도록 정함 (2026-12-31 자동 장사 60판: 아침에 가진 돈 6일 금화 16, 8일 20, 10일 26, 18일 41, 22일 67)
    static readonly (int day, int price)[] PriceSteps = { (1, 40), (6, 60), (8, 80), (10, 100), (14, 140), (18, 240), (22, int.MaxValue) };
    public static int MaxPrice(GameManager gm) { int max = 0; foreach (var s in PriceSteps) if (gm.day >= s.day) max = s.price; return max; }
    static ItemRecipe AnyWeapon(GameManager gm)
    {
        int max = MaxPrice(gm);
        var pool = gm.weapons.FindAll(w => w.sellPrice <= max);
        if (pool.Count == 0) pool = gm.weapons;
        return pool[Random.Range(0, pool.Count)];
    }

    static int RollRank(GameManager gm)
    {
        float skilled = Grow(gm.day, 3, 10, 0.1f, 0.35f), veteran = gm.day < CustomerManager.RichFromDay ? 0 : Grow(gm.day, CustomerManager.RichFromDay, 14, 0.04f, 0.15f);
        float r = Random.value;
        return r < veteran ? 2 : r < veteran + skilled ? 1 : 0;
    }

    // ── 값을 모르는 손님: 직업마다 한 명. 그 인물이 오면 chance 확률로 강화 단계를 모르는 무기를 싸게 팖 ──
    // 무기 강화 단계: +0 25% · +1~2 40% · +3~4 30% · +5 5% (+0이면 감정해 봐야 헛수고)
    // 두 가지 태도 (반반): 급처분 (lines, +0 값의 70~100%로 싸게 부름) / 욕심 (greedyLines, 귀한 물건인 줄 알고 +0 값의 150~250%로 비싸게 부름)
    //   욕심일 때 진짜 +0이면 바가지, +3 이상이면 그래도 싼 값. 감정해 봐야 앎
    // 대사: 카운터에 와서 하는 능청스러운 한마디 ({0} = 무기 이름)
    public const float UnawareGreedyChance = 0.5f;
    public class UnawareDef { public string name; public float chance; public string[] lines, greedyLines; }
    public static readonly UnawareDef[] Unaware =
    {
        new UnawareDef { name = "모험가 토비", chance = 0.3f, lines = new[] {
            "할아버지가 쓰시던 {0}인데요, 그냥 낡은 거예요. 아마도요.",
            "이 {0} 말이에요? 창고 구석에 있던 거예요. 별거 아닐걸요~ 헤헤",
            "저도 잘은 몰라요. 그냥 오래된 {0}인데... 진짜 별거 아니에요." },
            greedyLines = new[] {
            "이 {0}, 할아버지가 용을 잡을 때 쓰셨대요! 그러니까... 비싸겠죠?",
            "딱 보면 아시겠죠? 이 {0}, 보통 물건 아니에요. 값 좀 잘 쳐 주세요!",
            "이 {0}에 제 모험 자금이 걸렸어요. 싸게는 절대 못 드려요!" } },
        new UnawareDef { name = "농부 바질", chance = 0.4f, lines = new[] {
            "밭 갈다 나온 {0}인디, 녹은 좀 슬었어도 쓸 만할 거유~",
            "이런 걸 지가 뭘 알겄슈. 다 그게 그거지유. 싸게 드릴게유.",
            "허허, 고철값만 쳐 주셔도 돼유. 마누라가 치우라고 난리라." },
            greedyLines = new[] {
            "우리 밭에서 이 {0} 나왔슈. 옛날 기사님 물건일 게 분명허유!",
            "동네 대장장이가 보더니 눈이 휘둥그레졌다니께유. 비싸게 쳐 주셔유.",
            "올해 농사 망쳤슈. 이거라도 제값 받아야 겨울 나유~" } },
        new UnawareDef { name = "도적 쥐눈이", chance = 0.35f, lines = new[] {
            "이 {0}? 길에서 '주웠지'. 값은 나도 몰라, 대충 쳐 줘.",
            "묻지 마쇼. 어디서 났는지도, 얼마짜린지도 난 모르니까.",
            "급해서 그래. 얼마짜린지 따질 시간 없어. 빨리빨리." },
            greedyLines = new[] {
            "이 {0}, 어느 기사 나리 짐에서... 아니, 아무튼 귀한 거야. 비싸.",
            "목숨 걸고 가져온 {0}인데, 헐값엔 못 넘기지.",
            "다른 가게에선 두 배 준댔어. 진짜야. 아마도." } },
        new UnawareDef { name = "자작 오스카", chance = 0.25f, lines = new[] {
            "흠흠, 집안 창고에서 굴러다니던 {0}일세. 내 눈엔 고철이네만.",
            "이런 잡동사니 값을 내가 알 리 있나. 적당히 쳐 주게.",
            "아버님 물건인데... 뭐, 다 거기서 거기 아닌가?" },
            greedyLines = new[] {
            "우리 가문 대대로 내려온 {0}일세. 값을 감히 깎을 생각은 말게.",
            "왕실 대장장이 손을 거친 {0}일세. 그에 맞는 값을 기대하지.",
            "흠, 이 정도 물건이면 금화 몇 닢으론 어림없지 않겠나?" } },
    };

    static int RollUnawareLevel() { float r = Random.value; return r < 0.25f ? 0 : r < 0.65f ? Random.Range(1, 3) : r < 0.95f ? Random.Range(3, 5) : 5; }

    // 이 손님이 값을 모르는 손님 인물이면 확률로 그렇게 설정 (설정했으면 true). 모험가는 이름 앞 실력을 떼고 비교
    static bool TryUnaware(Customer c, string type, GameManager gm)
    {
        if (!Arms(gm) || !Features.Enhance) return false; // 강화 단계를 모르는 무기를 파는 손님이라, 강화를 뺀 동안에는 안 나옴
        string name = c.displayName ?? "";
        foreach (var r in Ranks) if (name.StartsWith(r + " ")) name = name.Substring(r.Length + 1);
        var def = System.Array.Find(Unaware, u => u.name == name);
        if (def == null || Random.value >= def.chance) return false;
        if (type == "모험가") { c.rank = 0; c.displayName = name; } // 값을 모르니 초보 (이름엔 실력을 안 붙임)
        var weapon = new Item(AnyWeapon(gm), RollUnawareLevel());
        bool greedy = Random.value < UnawareGreedyChance;
        if (greedy) { UnawareSeller(c, weapon, 1.5f, 2.5f); c.walkOffBase = 0.2f; c.remark = "(귀한 물건인 줄 아는 눈치)"; }
        else UnawareSeller(c, weapon);
        var lines = greedy ? def.greedyLines : def.lines;
        c.pitch = string.Format(lines[Random.Range(0, lines.Length)], weapon.recipe.name);
        return true;
    }

    // ── 사정을 말하는 대사: 직업과 찾는 물건에 맞춰 첫마디로 "사정 + 물건 이름"을 말함 ──
    // {0} = 물건 이름 (색을 넣어 보여 줌). 대사가 없는 물건은 원래처럼 "○○ 있어요?". 같은 대사는 하루에 한 번만
    // 이름 있는 인물(루나·클라라 등)은 말투가 달라서 안 씀
    static readonly (string type, string item, string line, int eager)[] Stories =
    {
        ("모험가", "여행용 망토", "산에서 며칠 자야 해요. {0} 주세요.", 1),
        ("모험가", "등불",        "내일 어두운 동굴에 들어가요. {0} 있어요?", 2),
        ("모험가", "밧줄",        "절벽을 내려가야 하거든요. {0} 하나 주세요.", 1),
        ("모험가", "훈제 고기",   "사흘은 걸어야 해요. {0} 좀 살게요.", 1),
        ("모험가", "방패",        "어제 고블린한테 방패가 쪼개졌어요. {0} 있나요?", 2),
        ("농부",   "낫",          "밀이 다 익었는데 낫이 부러졌어요. {0} 하나 주세요.", 2),
        ("농부",   "도끼",        "장작이 벌써 떨어져 가요. {0} 있어요?", 1),
        ("농부",   "무쇠 냄비",   "식구가 늘어서 냄비가 작아요. {0} 주세요.", 0),
        ("농부",   "바늘과 실",   "아이 옷이 또 찢어졌어요. {0} 있나요?", 1),
        ("농부",   "양초 묶음",   "밤에 송아지가 나올 것 같아요. {0} 주세요.", 2),
        ("도적",   "밧줄",        "담을... 아니, 짐을 묶어야 해. {0} 줘.", 1),
        ("도적",   "여행용 망토", "얼굴 좀 가릴 게 필요해. {0} 있지?", 1),
        ("도적",   "기름",        "문이 삐걱거려서 말이야. {0} 좀 줘.", 0),
        ("도적",   "말린 생선",   "며칠 숨어 지낼 거야. {0} 있어?", 1),
        ("도적",   "단검",        "요즘 밤길이 험해서. {0} 하나 줘.", 1),
        ("귀족",   "와인",        "오늘 저녁에 손님이 오시네. {0} 하나 주게.", 2),
        ("귀족",   "금 목걸이",   "무도회에 걸 것이 마땅치 않아. {0} 있나?", 1),
        ("귀족",   "여신 석상",   "정원이 허전하더군. {0} 하나 찾고 있네.", 0),
        ("귀족",   "롱소드",          "아들이 곧 기사 서임을 받네. {0} 한 자루 주게.", 1),
        ("귀족",   "방패",        "벽난로 위가 비었어. 장식할 {0} 있나?", 0),
        // 두 번째 묶음 (2026-12-24)
        ("모험가", "숏소드",      "방패를 들고 한 손으로 쓸 칼이 필요해요. {0} 있어요?", 1),
        ("모험가", "양손검",      "트롤은 웬만한 칼로는 꿈쩍도 안 해요. {0} 하나 주세요.", 1),
        ("모험가", "레이피어",    "갑옷 틈을 찌를 칼이 있어야 해요. {0} 있나요?", 1),
        ("모험가", "석궁",        "활은 배운 적이 없어요. {0}이면 저도 쏠 수 있겠죠?", 0),
        ("귀족",   "레이피어",    "결투 신청을 받았네. {0} 하나 주게.", 2),
        ("모험가", "아무 무기",   "첫 의뢰를 받았는데 맨손이에요. {0}나 하나 주세요.", 2),
        ("모험가", "롱소드",          "늑대가 길을 막고 있대요. {0} 있어요?", 2),
        ("모험가", "단검",        "좁은 굴에서는 긴 칼을 못 휘둘러요. {0} 하나 주세요.", 1),
        ("모험가", "활",          "하늘을 나는 놈이라 칼이 안 닿아요. {0} 있나요?", 1),
        ("모험가", "화살통",      "뛰다가 화살을 다 쏟았어요. {0} 하나 주세요.", 2),
        ("모험가", "부싯돌",      "비만 오면 불이 안 붙어요. {0} 있어요?", 1),
        ("모험가", "가죽 장화",   "늪을 건너다 신발을 잃어버렸어요. {0} 있나요?", 2),
        ("모험가", "털가죽",      "눈 덮인 고개를 넘어야 해요. {0} 하나 살게요.", 1),
        ("모험가", "호밀빵",      "새벽에 떠나야 해서요. {0} 하나 주세요.", 2),
        ("모험가", "치즈 덩이",   "동료가 이것만 찾아요. {0} 있어요?", 0),
        ("모험가", "말린 생선",   "배를 타고 섬에 들어가요. {0} 좀 주세요.", 1),
        ("농부",   "가죽 장화",   "밭이 온통 진흙탕이에요. {0} 있어요?", 1),
        ("농부",   "양털 담요",   "외양간에서 밤을 새워야 해요. {0} 하나 주세요.", 1),
        ("농부",   "소금 주머니", "돼지를 잡아서 절여야 해요. {0} 있나요?", 2),
        ("농부",   "와인",        "딸이 시집을 가요. {0} 하나 주세요.", 1),
        ("농부",   "기름",        "수레바퀴가 뻑뻑해서 안 굴러가요. {0} 좀 주세요.", 0),
        ("도적",   "등불",        "지하실이 어찌나 캄캄한지. {0} 있어?", 1),
        ("도적",   "가죽 장화",   "발소리가 안 나는 게 필요해. {0} 있지?", 1),
        ("도적",   "호밀빵",      "사흘을 굶었어. {0} 하나 줘.", 2),
        ("귀족",   "아무 무기",   "서재에 걸어 둘 것을 찾네. {0}나 보여 주게.", 0),
        ("귀족",   "기사단 문장", "조부께서 기사단에 계셨지. {0}이 있다고 들었네.", 0),
        ("귀족",   "은 훈장",     "수집품에 하나가 비어 있네. {0}을 넘겨주게.", 0),
        // 보물을 종류로 찾는 손님 (TreasureKind)
        ("귀족",   "아무 보석",   "아내의 생일이라네. {0}이라도 좋으니 보여 주게.", 2),
        ("귀족",   "아무 귀금속", "연회에서 빈손으로 보일 수는 없지. {0}이나 하나 주게.", 1),
        ("귀족",   "아무 유물",   "서재에 옛것을 하나 들이고 싶네. {0}이나 보여 주게.", 0),
    };
    static readonly HashSet<string> toldStories = new HashSet<string>();
    static int toldDay = -1;

    // 손님이 정해진 뒤(CustomerManager.Spawn) 부름: 찾는 물건에 맞는 사정이 있으면 첫마디로 씀
    // 얼마나 급한지(Customer.eager)도 여기서 정함: 사정 대사가 있으면 그 사정대로, 없으면 셋 중 하나로 정하고 말투에 맞는 한마디(Hints)를 붙임
    // 이름 있는 인물·약속한 손님·따로 할 말이 있는 손님(pitch)은 보통 그대로
    public static void TellStory(Customer c, GameManager gm)
    {
        if (!c.CanHaggle || c.pickup || !string.IsNullOrEmpty(c.character) || !FirstDaysGuide.BasicsOver(gm) && c.role != CustomerRole.Buyer) return;
        if (toldDay != gm.day) { toldDay = gm.day; toldStories.Clear(); }
        if (c.role == CustomerRole.Buyer && c.display == null)
        {
            var s = System.Array.Find(Stories, x => x.type == c.typeName && x.item == c.wantText);
            if (s.line != null && toldStories.Add(s.line))
            {
                c.story = string.Format(s.line, $"<color=#a03c00><b>{s.item}</b></color>");
                c.eager = s.eager;
                int end = s.line.LastIndexOf('.', s.line.IndexOf("{0}"));
                if (end > 0) c.reason = $"“{s.line.Substring(0, end)}”";
                return;
            }
        }
        if (!string.IsNullOrEmpty(c.pitch) || !FirstDaysGuide.BasicsOver(gm)) return;
        float r = Random.value;
        c.eager = r < 0.3f ? 2 : r < 0.6f ? 0 : 1;
        if (c.eager == 1) return; // 보통은 아무 말도 덧붙이지 않음
        var h = System.Array.Find(Hints, x => x.type == c.typeName && x.selling == (c.role != CustomerRole.Buyer) && x.eager == c.eager).lines;
        if (h == null) { c.eager = 1; return; } // 말로 알려 줄 수 없으면 보통으로
        c.hint = h[Random.Range(0, h.Length)];
        c.reason = $"“{c.hint.TrimEnd('.')}”";
    }

    // 급한 정도가 드러나는 한마디 (selling: 손님이 팔러 옴)
    static readonly (string type, bool selling, int eager, string[] lines)[] Hints =
    {
        ("모험가", true, 2, new[] { "오늘 안에 여관비를 내야 해요.", "내일 새벽에 떠나서 짐을 줄여야 해요.", "다친 동료의 약값이 모자라요.", "저녁 배를 놓치면 큰일이에요." }),
        ("모험가", true, 0, new[] { "안 팔리면 제가 계속 쓰면 돼요.", "다른 가게도 둘러보는 중이에요.", "이번 모험은 벌이가 좋았어요.", "그냥 얼마나 하나 궁금해서요." }),
        ("모험가", false, 2, new[] { "동료들이 성문에서 기다려요.", "해 지기 전에 떠나야 해요.", "다른 가게는 다 떨어졌대요." }),
        ("모험가", false, 0, new[] { "당장 쓸 건 아니에요.", "그냥 구경하러 들렀어요.", "쓰던 게 아직 멀쩡하긴 해요." }),
        ("농부", true, 2, new[] { "내일까지 세금을 내야 해요.", "아이가 아파서 약을 사야 해요.", "씨앗 살 돈이 없어요.", "해 지기 전에 마을로 돌아가야 해요." }),
        ("농부", true, 0, new[] { "안 팔리면 집에서 쓰면 되지요.", "올해는 농사가 잘됐어요.", "장날에 내놓아도 되고요.", "이웃도 사고 싶다고 하네요." }),
        ("농부", false, 2, new[] { "오늘 꼭 있어야 해요.", "여기 말고는 파는 데가 없어요.", "식구들이 기다리고 있어요." }),
        ("농부", false, 0, new[] { "급한 건 아니에요.", "이웃에게 빌려도 되긴 해요.", "온 김에 물어보는 거예요." }),
        ("도적", true, 2, new[] { "오늘 밤에 이 마을을 떠야 해.", "누가 날 찾고 있어. 빨리 끝내자.", "빚쟁이가 문 앞까지 왔어." }),
        ("도적", true, 0, new[] { "살 사람은 줄을 섰어.", "난 하나도 안 급해.", "싫으면 다른 데 가면 그만이야." }),
        ("도적", false, 2, new[] { "오늘 밤에 써야 해.", "시간이 없어. 빨리 줘.", "아침까지 숨어 있어야 하거든." }),
        ("도적", false, 0, new[] { "없으면 말고.", "딴 데서 구해도 돼.", "그냥 둘러보는 거야." }),
        ("귀족", true, 2, new[] { "이번 달 연회비가 모자라서 말일세. 비밀이네.", "아내가 알기 전에 처분해야 하네.", "오늘 안에 갚을 돈이 있네." }),
        ("귀족", true, 0, new[] { "창고가 좁아서 치우는 것뿐일세.", "돈이 궁해서 온 것은 아닐세.", "안 팔려도 나는 상관없네." }),
        ("귀족", false, 2, new[] { "오늘 저녁에 꼭 필요하네.", "마차를 세워 두고 왔네. 서둘러 주게.", "빈손으로 돌아가면 체면이 말이 아닐세." }),
        ("귀족", false, 0, new[] { "꼭 필요한 것은 아닐세.", "산책하다 들렀을 뿐이네.", "집에도 비슷한 것이 있네." }),
    };

    // 종류에 맞게 손님 설정. rank: 모험가 실력을 정할 때 (-1이면 무작위)
    public static void Setup(Customer c, string type, GameManager gm, int rank = -1)
    {
        c.more.Clear(); c.askLo = 0.5f; c.askHi = 0.9f; c.minLo = 0.6f; c.minHi = 0.85f;
        SetupTrade(c, type, gm, rank);
        if (c.role != CustomerRole.Seller || c.offer == null) return;
        RollOrigin(c.typeName, c.offer, ref c.askPrice, ref c.minPrice, gm);
        if (rank < 0) GoodsQuality.Roll(c.offer, ref c.askPrice, ref c.minPrice, gm); // 생필품·보물·무기의 상태
        if (rank < 0) { AddMore(c, gm); ChessShelf.MaybeOffer(c, gm); NobleOrders.MaybeOffer(c, gm); } // 첫날 튜토리얼 손님은 하나만
    }

    const float AnyTreasureChance = 0.5f; // 보물을 찾는 귀족이 물건 하나가 아니라 종류로 찾을 확률
    // 손님이 말하는 보물 종류 (훈장·체스 말은 종류로 안 찾음)
    static string TreasureKind(ItemRecipe r) => r.type != ItemType.Treasure ? null : r.group switch
    { "보석" => "보석", "귀금속" or "사치품" => "귀금속", "유물" or "석상" => "유물", _ => null };

    const float OwnedTreasureChance = 0.65f; // 보물을 찾는 귀족이 가게에 있는 것을 찾을 확률
    static void SetupTrade(Customer c, string type, GameManager gm, int rank)
    {
        c.typeName = type;
        c.pitch = null; c.unaware = false;
        if (rank < 0 && gm.day >= 2 && TryUnaware(c, type, gm)) return; // 둘째 날부터(튜토리얼 중에도) 값을 모르는 손님 인물이면 확률로 강화 단계 모르는 무기를 팖
        switch (type)
        {
            case "모험가":
            {
                // 이름 앞에 예전 실력 칭호가 남아 있으면 뗌 (옛 저장 기록). 인물(루나)은 숙련처럼 거래
                string name = c.displayName ?? "";
                foreach (var r in Ranks) if (name.StartsWith(r + " ")) name = name.Substring(r.Length + 1);
                bool plain = name.StartsWith("모험가");
                c.rank = rank >= 0 ? rank : plain ? RollRank(gm) : 1;
                c.displayName = name; // 실력(초보·숙련·베테랑)은 이름에 안 붙임. 나중에 겉모습(그래픽)으로 알아보게 할 예정
                if (c.rank == 0) Novice(c, gm);
                else if (c.rank == 1) Skilled(c, gm);
                else Veteran(c, gm);
                break;
            }

            // 직업마다 '자주 사는 것'·'자주 파는 것' 목록이 있고, 가끔(AnyGoodsChance) 목록 밖의 생필품도 사러 옴
            case "농부": // 도구·살림·음식도 사 가고, 기른 음식·짠 천·장작을 싸게 팖. 많이 깎으려 하지만 화는 잘 안 냄
            {
                if (Random.value < 0.5f)
                {
                    BuyGoods(c, gm, 1.2f, 1.5f, 0.05f, 0.1f, "도끼", "낫", "바늘과 실", "무쇠 냄비", "양초 묶음", "가죽 장화", "양털 담요", "소금", "소금 주머니", "후추", "밀가루", "버터", "사과주", "와인", "기름");
                    break;
                }
                Seller(c, SellerItem(c, gm), 0.5f, 0.8f, 0.6f, 0.8f, 0.05f, 0.1f);
                break;
            }

            case "도적": // 보물·무기·생필품(거의 장물, RollOrigin)을 헐값에 팔거나, 일에 쓸 물건·끼니를 사 감
            {
                if (Random.value < 0.35f)
                {
                    if (Arms(gm) && Random.value < 0.2f) { BuyWeapon(c, gm, 1.2f, 1.5f, 0.2f, 0.25f, "단검"); break; }
                    BuyGoods(c, gm, 1.2f, 1.5f, 0.2f, 0.25f, "밧줄", "등불", "여행용 망토", "가죽 장화", "호밀빵", "치즈 조각", "말린 생선", "말린 고기", "사과", "사과주", "럼주", "보드카", "기름");
                    break;
                }
                Seller(c, SellerItem(c, gm), 0.3f, 0.6f, 0.7f, 0.9f, 0.2f, 0.25f);
                c.remark = "(쉿, 출처는 묻지 마쇼)";
                break;
            }

            case "기사": // 무기·원정 채비를 사 가거나, 바꾸고 남은 헌 무기·전리품·훈장·받은 상품을 팖 (일반 기사 손님은 아직 안 나옴. 인물 세실리아가 이 종류로 옴)
            {
                if (Random.value < 0.7f)
                {
                    if (Arms(gm) && Random.value < 0.65f) BuyWeapon(c, gm, 1.2f, 1.5f, 0.3f, 0.2f, "숏소드", "롱소드", "양손검", "방패");
                    else BuyGoods(c, gm, 1.15f, 1.4f, 0.3f, 0.2f, "여행용 망토", "가죽 장화", "털가죽");
                    break;
                }
                Seller(c, SellerItem(c, gm), 0.85f, 1.05f, 0.85f, 0.95f, 0.3f, 0.2f);
                break;
            }

            case "귀족": // 70%는 사러 옴: 보물·무기·와인·고급 와인·후추·설탕·꿀 (비싸게) / 30%는 팔러 옴: 가보·싫증 난 사치품·장식용 무기·남는 와인·고급 와인·후추·설탕. 자존심이 세서 흥정에 쉽게 떠남
            {
                if (Random.value < 0.3f)
                {
                    Seller(c, SellerItem(c, gm), 0.8f, 1.05f, 0.88f, 0.98f, 0.45f, 0.3f);
                    c.remark = "(집에 두기 싫증 난 물건)";
                    break;
                }
                float r = Random.value;
                if (r < 0.25f) // 보물을 찾는 귀족 (0.45였는데 구하기 어려운 물건이라 거의 돌려보내서 줄임)
                {
                    // 훈장은 가게에 있을 때만 찾음 (구하기 어려워서). 있으면 귀족이 비싸게 삼
                    var medal = gm.treasures.Find(t => t.group == "훈장" && gm.AnyOwned(i => i.recipe == t && !i.KnownFake));
                    // 보물이 59종이라 아무거나 찾으면 늘 없으므로, 가게에 있는 보물의 소문을 듣고 오는 일이 많음
                    var owned = gm.treasures.FindAll(t => t.group != "훈장" && gm.AnyOwned(i => i.recipe == t && !i.KnownFake));
                    var pool = owned.Count > 0 && Random.value < OwnedTreasureChance ? owned : gm.treasures.FindAll(t => t.group != "훈장" && t.sellPrice <= MaxPrice(gm));
                    var want = medal != null && Random.value < 0.5f ? medal : pool[Random.Range(0, pool.Count)];
                    string kind = TreasureKind(want);
                    if (kind != null && Random.value < AnyTreasureChance) // 하나만 콕 집지 않고 "아무 보석"처럼 종류로 찾음 (고를 수 있는 만큼 값은 조금 덜 침)
                        Buyer(c, "아무 " + kind, i => TreasureKind(i.recipe) == kind, 1.2f, 1.45f, 1.0f, 1.15f, 0.5f, 0.3f);
                    else Buyer(c, want.name, i => i.recipe == want, 1.3f, 1.65f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                else if (Arms(gm) && r < 0.65f)
                {
                    // 절반은 사정이 있어 검이나 방패를 콕 집어 찾음 (Stories)
                    if (Random.value < 0.5f) BuyWeapon(c, gm, 1.2f, 1.55f, 0.5f, 0.3f, "롱소드", "레이피어", "방패");
                    else Buyer(c, "아무 무기", i => i.recipe.type == ItemType.Weapon, 1.2f, 1.55f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                else
                {
                    var food = GoodsNamed(gm, "와인", "후추", "후추통", "설탕", "꿀", "고급 와인").recipe;
                    Buyer(c, food.name, i => i.recipe == food, 1.4f, 1.8f, 1.0f, 1.15f, 0.5f, 0.3f);
                }
                break;
            }

            // ---- 사기꾼·전당 손님은 지금 안 나옴 (weight 0) ----
            case "사기꾼": // 귀한 석상·보석, 비싼 무기처럼 보이는 가짜
            {
                float r = Random.value;
                var item = r < 0.55f ? Treasure(gm, null, 1, 2) : Weapon(gm, 2, 4);
                item.fake = true;
                Seller(c, item, 0.4f, 0.7f, 0.6f, 0.85f, 0.15f, 0.2f);
                if (Random.value < 0.7f) c.remark = "(급처분!)";
                break;
            }

            case "전당 손님": // 집안의 사치품(가보), 무기를 맡기고 돈을 빌림
            {
                float r = Random.value;
                var item = r < 0.35f ? Treasure(gm, "사치품", 0, 2) : r < 0.7f ? Weapon(gm, 0, 3) : Weapon(gm, 0, 2);
                item.fake = Random.value < PawnFakeChance; // 가끔 가짜를 맡기고 안 찾으러 옴 (감정해 보기 전엔 모름)
                c.role = CustomerRole.Pawn;
                c.offer = item;
                c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(0.6f, 1.0f))); // 빌려 달라는 돈 (시세의 60~100%: 안 찾아가면 남는 게 적어서 흥정이 중요)
                c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(0.7f, 0.9f)));
                c.walkOffBase = 0.15f; c.walkOffStep = 0.2f;
                break;
            }

            case "경비병":
                c.role = CustomerRole.Guard;
                c.remark = "(장물 검사)";
                c.walkSpeed = 8f; // 성큼성큼 들이닥침
                break;
        }
    }

    // 초보 모험가: 무기·여행용품을 사 가거나, 쓰던 생필품·+0 무기를 싸게 팖. 순함
    static void Novice(Customer c, GameManager gm)
    {
        if (Random.value < 0.5f)
        {
            if (Arms(gm) && Random.value < WeaponBuyerChance * 2)
            {
                Buyer(c, "아무 무기", i => i.recipe.type == ItemType.Weapon, 1.1f, 1.35f, 1.1f, 1.3f, 0.1f, 0.15f);
                c.remark = "(첫 모험 준비 중)";
            }
            else if (Random.value < 0.65f)
                BuyGoods(c, gm, 1.2f, 1.5f, 0.1f, 0.15f, "밧줄", "부싯돌", "등불", "여행용 망토");
            else
                BuyGoods(c, gm, 1.2f, 1.5f, 0.1f, 0.15f, "호밀빵", "치즈 덩이", "치즈 조각", "훈제 고기", "말린 고기", "말린 생선", "소금", "사과", "우유", "달걀", "사과주"); // 여행 식량
            return;
        }
        Seller(c, SellerItem(c, gm), 0.5f, 0.9f, 0.6f, 0.85f, 0.1f, 0.15f);
    }

    // 숙련 모험가: 무기 하나를 사 가거나 (가끔 강화한 무기를 예약 주문), 무기·가끔 보물을 제값 근처에 팖
    static void Skilled(Customer c, GameManager gm)
    {
        if (Random.value < 0.5f)
        {
            if (!Arms(gm) || Random.value < 0.2f) { BuyGoods(c, gm, 1.1f, 1.4f, 0.2f, 0.2f, "밧줄", "등불", "여행용 망토", "가죽 장화", "훈제 고기", "말린 고기", "말린 생선", "럼주", "보드카"); return; } // 원정 채비
            var w = AnyWeapon(gm);
            var cm = CustomerManager.Instance;
            if (Features.Craft && Random.value < 0.5f && cm != null && cm.orders.Count < CustomerManager.MaxOrders && Random.value < OrderChance)
            {
                // 예약 주문: 며칠 뒤 이 무기를 비싸게 사러 옴
                c.role = CustomerRole.Order;
                c.order = new ItemOrder
                {
                    weapon = w.name,
                    level = Features.Enhance ? Random.Range(OrderLevelMin, OrderLevelMax + 1) : 0, // 강화를 뺐으면 작업대에서 만들 수 있는 보통 무기
                    dueDay = gm.day + Random.Range(OrderDaysMin, OrderDaysMax + 1),
                    priceFactor = Random.Range(OrderPriceMin, OrderPriceMax),
                };
                return;
            }
            Buyer(c, w.name, i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name, 1.1f, 1.4f, 1.1f, 1.3f, 0.25f, 0.25f);
            return;
        }
        Seller(c, SellerItem(c, gm), 0.75f, 0.95f, 0.85f, 0.97f, 0.3f, 0.3f);
    }

    // 베테랑 모험가: 무기 하나를 비싸게 사 가거나, 보물·높은 무기를 팖. 흥정하면 쉽게 떠남
    static void Veteran(Customer c, GameManager gm)
    {
        if (Random.value < 0.6f)
        {
            if (!Arms(gm) || Random.value < 0.15f) { BuyGoods(c, gm, 1.3f, 1.6f, 0.4f, 0.3f, "털가죽", "여행용 망토", "가죽 장화"); return; }
            var w = AnyWeapon(gm);
            Buyer(c, w.name, i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name, 1.3f, 1.7f, 1.05f, 1.2f, 0.4f, 0.3f);
            c.remark = "(장비 바꾸는 중)";
            return;
        }
        Seller(c, SellerItem(c, gm), 0.8f, 1.0f, 0.88f, 0.98f, 0.4f, 0.3f);
    }



    // 값을 모르고 싸게 파는 손님 (틀만 있음): 무기의 강화 단계를 몰라서 +0 값 기준으로 부름. 물건은 '+?'로 보임
    // 누가 이렇게 파는지는 위의 Unaware (직업마다 한 명)
    public static void UnawareSeller(Customer c, Item weapon, float askMin = 0.7f, float askMax = 1.0f)
    {
        c.role = CustomerRole.Seller;
        c.offer = weapon;
        c.unaware = true;
        weapon.hiddenLevel = true;
        int baseValue = Mathf.Max(1, weapon.recipe.sellPrice * weapon.count); // 손님이 아는 값 (+0)
        c.askPrice = Mathf.Max(1, Mathf.RoundToInt(baseValue * Random.Range(askMin, askMax)));
        c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(0.75f, 0.9f)));
        c.walkOffBase = 0.1f; c.walkOffStep = 0.1f;
        c.remark = "(값을 잘 모르는 눈치)";
    }

    // 생필품 하나를 사러 옴: names 중 하나, 가끔(AnyGoodsChance) 목록 밖의 아무 생필품
    public const float AnyGoodsChance = 0.1f;
    static void BuyGoods(Customer c, GameManager gm, float fMin, float fMax, float walkBase, float walkStep, params string[] names)
    {
        var r = Random.value < AnyGoodsChance ? gm.goods[Random.Range(0, gm.goods.Count)] : GoodsNamed(gm, names).recipe;
        Buyer(c, r.name, i => i.recipe == r, fMin, fMax, 1.05f, 1.2f, walkBase, walkStep);
    }

    // 가게에 있는 물건 하나를 콕 집어 사러 옴 (CustomerManager.WantWhatWeHave). 그 손님이 살 만한 것 중에서: 생필품은 누구나, 무기는 농부 말고, 보물은 귀족만
    public static void WantOwned(Customer c, GameManager gm)
    {
        bool noble = c.typeName == "귀족";
        var pool = gm.AllOwned(i => !i.KnownFake && !gm.chess.Contains(i.recipe) && (i.recipe.type == ItemType.Weapon ? c.typeName != "농부" : i.recipe.type == ItemType.Treasure ? noble : !noble));
        if (pool.Count == 0) return;
        var r = pool[Random.Range(0, pool.Count)].recipe;
        float lo = noble ? 1.2f : 1.15f, hi = noble ? 1.55f : 1.45f;
        if (r.type == ItemType.Weapon) BuyWeapon(c, gm, lo, hi, c.walkOffBase, c.walkOffStep, WeaponEvolution.BaseName(r));
        else Buyer(c, r.name, i => i.recipe == r, lo, hi, 1.05f, 1.2f, c.walkOffBase, c.walkOffStep);
        c.remark = "";
    }

    // 무기 한 종류를 사러 옴 (강화 단계는 상관없음)
    static void BuyWeapon(Customer c, GameManager gm, float fMin, float fMax, float walkBase, float walkStep, params string[] names)
    {
        var w = WeaponNamed(gm, 0, 0, names).recipe;
        Buyer(c, w.name, i => i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == w.name, fMin, fMax, 1.05f, 1.2f, walkBase, walkStep);
    }

    // 이름으로 고른 무기 하나 (강화 minLv~maxLv)
    static Item WeaponNamed(GameManager gm, int minLv, int maxLv, params string[] names)
    {
        var pool = gm.weapons.FindAll(w => System.Array.IndexOf(names, w.name) >= 0);
        if (pool.Count == 0) pool = gm.weapons;
        if (names.Length > 1) { int max = MaxPrice(gm); var cheap = pool.FindAll(w => w.sellPrice <= max); if (cheap.Count == 0) return Weapon(gm, minLv, maxLv); pool = cheap; } // 하나만 정해 준 이름은 그대로 (WantOwned: 가게에 있는 무기)
        return new Item(pool[Random.Range(0, pool.Count)], Level(minLv, maxLv));
    }

    // 파는 손님이 가져오는 물건 하나 (직업·실력마다 다름)
    static Item SellerItem(Customer c, GameManager gm)
    {
        float r = Random.value;
        if (!Arms(gm)) // 무기를 뺀 동안: 보물이 나올 확률은 그대로 두고, 무기 자리는 그 손님다운 생필품으로
            switch (c.typeName)
            {
                case "농부": break; // 아래 목록 그대로
                case "도적": return r < 0.35f ? Treasure(gm, null, 0, 2) : Goods(gm);
                case "기사": return r < 0.25f ? Treasure(gm, null, 0, 2) : r < 0.4f ? Treasure(gm, "훈장", 0, 2) : GoodsNamed(gm, "여행용 망토", "가죽 장화", "털가죽", "와인");
                case "귀족": return r < 0.45f ? Treasure(gm, null, 0, 2) : GoodsNamed(gm, "와인", "후추", "후추통", "설탕", "고급 와인");
                default: // 모험가: 초보는 쓰던 생필품, 숙련은 원정에서 남은 것, 베테랑은 보물도 자주
                    return c.rank == 0 ? Goods(gm) : r < (c.rank == 1 ? 0.15f : 0.5f) ? Treasure(gm, null, 0, c.rank)
                         : GoodsNamed(gm, "털가죽", "럼주", "보드카", "여행용 망토", "가죽 장화", "등불", "밧줄", "말린 고기", "훈제 고기");
            }
        switch (c.typeName)
        {
            case "농부": // 가끔 밭에서 나온 낡은 무기
                return Arms(gm) && r < 0.08f ? Weapon(gm, 0, 0) : GoodsNamed(gm, "호밀빵", "치즈 덩이", "치즈 조각", "와인", "소금", "소금 주머니", "리넨 천", "양털 담요", "장작 묶음", "훈제 고기", "말린 고기", "밀가루", "꿀", "사과", "우유", "달걀", "버터", "사과주");
            case "도적":
                return r < 0.35f ? Treasure(gm, null, 0, 2) : r < 0.6f ? Weapon(gm, 0, 3) : r < 0.8f ? Weapon(gm, 0, 2) : Goods(gm);
            case "기사":
                return r < 0.5f ? WeaponNamed(gm, 1, 3, "숏소드", "롱소드", "양손검", "방패") : r < 0.75f ? Treasure(gm, null, 0, 2) : r < 0.9f ? Treasure(gm, "훈장", 0, 2)
                     : Random.value < 0.5f ? GoodsNamed(gm, "와인") : Treasure(gm, "사치품", 0, 2);
            case "귀족":
                return r < 0.45f ? Treasure(gm, null, 0, 2) : r < 0.65f ? Weapon(gm, 0, 2) : r < 0.85f ? WeaponNamed(gm, 1, 3, "방패", "롱소드", "레이피어") : GoodsNamed(gm, "와인", "후추", "후추통", "설탕", "고급 와인");
        }
        if (c.rank == 0) return r >= Grow(gm.day, 3, 8, 0.1f, 0.3f) ? Goods(gm) : Weapon(gm, 0, 0);
        if (c.rank == 1) return r < 0.45f ? Weapon(gm, 1, 3) : r < 0.75f ? Weapon(gm, 0, 2) : r < 0.9f ? Treasure(gm, null, 0, 1) : GoodsNamed(gm, "털가죽", "럼주", "보드카"); // 사냥한 털가죽, 원정에서 남은 술
        return r < 0.5f ? Treasure(gm, null, 0, 2) : r < 0.85f ? Weapon(gm, 3, 5) : GoodsNamed(gm, "털가죽");
    }

    // 파는 손님은 물건을 1~3개 가져옴 (한 개 35% · 두 개 40% · 세 개 25%). 같은 물건은 두 번 안 가져옴
    public const float TwoChance = 0.4f, ThreeChance = 0.25f;
    static void AddMore(Customer c, GameManager gm)
    {
        float r = Random.value;
        int want = r < ThreeChance ? 2 : r < ThreeChance + TwoChance ? 1 : 0;
        for (int tries = 0; c.more.Count < want && tries < 12; tries++)
        {
            var item = SellerItem(c, gm);
            if (item.recipe == c.offer.recipe || c.more.Exists(l => l.item.recipe == item.recipe)) continue;
            int ask = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(c.askLo, c.askHi)));
            int min = Mathf.Max(1, Mathf.RoundToInt(ask * Random.Range(c.minLo, c.minHi)));
            RollOrigin(c.typeName, item, ref ask, ref min, gm);
            GoodsQuality.Roll(item, ref ask, ref min, gm);
            c.more.Add(new Customer.Lot { item = item, ask = ask, min = min });
        }
    }

    static void Seller(Customer c, Item item, float askMin, float askMax, float minMin, float minMax, float walkBase, float walkStep)
    {
        c.role = CustomerRole.Seller;
        c.offer = item;
        c.askLo = askMin; c.askHi = askMax; c.minLo = minMin; c.minHi = minMax;
        c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(askMin, askMax)));
        c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(minMin, minMax)));
        c.walkOffBase = walkBase; c.walkOffStep = walkStep;
    }

    static void Buyer(Customer c, string wantText, System.Func<Item, bool> wants, float fMin, float fMax, float maxMulMin, float maxMulMax, float walkBase, float walkStep)
    {
        c.role = CustomerRole.Buyer;
        c.wantText = wantText;
        c.wants = wants;
        c.priceFactor = Random.Range(fMin, fMax);
        c.maxFactor = c.priceFactor * Random.Range(maxMulMin, maxMulMax);
        c.walkOffBase = walkBase; c.walkOffStep = walkStep;
    }

    // 생필품 하나 (groups를 주면 그 분류 중에서만: 음식 / 생활용품 / 옷·천 / 도구)
    static Item Goods(GameManager gm, params string[] groups)
    {
        var pool = groups.Length == 0 ? gm.goods : gm.goods.FindAll(g => System.Array.IndexOf(groups, g.group) >= 0);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    // 이름으로 고른 생필품 중 하나
    static Item GoodsNamed(GameManager gm, params string[] names)
    {
        var pool = gm.goods.FindAll(g => System.Array.IndexOf(names, g.name) >= 0);
        return new Item(pool[Random.Range(0, pool.Count)]);
    }

    static Item Weapon(GameManager gm, int minLv, int maxLv) =>
        new Item(AnyWeapon(gm), Level(minLv, maxLv));
    static int Level(int min, int max) => Features.Enhance ? Random.Range(min, max + 1) : 0; // 강화를 뺀 동안에는 보통 무기만 (값은 상태가 가름)

    // 보물: group(사치품/유물/석상/훈장, null이면 훈장만 빼고 전부) 중 희귀도 minTier~maxTier. '사치품'에는 귀금속·보석도 들어감
    // 흔한 것이 더 자주 나오고, 비싼 것은 날이 지나야 나옴 (PriceSteps)
    static readonly float[] TierWeight = { 0.5f, 0.35f, 0.15f };
    public static Item Treasure(GameManager gm, string group, int minTier, int maxTier)
    {
        bool Fits(ItemRecipe t) => group == null ? t.group != "훈장" : t.group == group || group == "사치품" && (t.group == "귀금속" || t.group == "보석");
        int max = MaxPrice(gm);
        var pool = gm.treasures.FindAll(t => Fits(t) && t.tier >= minTier && t.tier <= maxTier && t.sellPrice <= max);
        if (pool.Count == 0) // 그 희귀도가 없으면 있는 것 중 가장 흔한 것
        {
            pool = gm.treasures.FindAll(Fits);
            int low = 9; foreach (var t in pool) low = Mathf.Min(low, t.tier);
            pool.RemoveAll(t => t.tier != low);
        }
        // 희귀도를 먼저 고르고, 그 안에서 하나
        float sum = 0;
        for (int t = 0; t < TierWeight.Length; t++) if (pool.Exists(p => p.tier == t)) sum += TierWeight[t];
        float r = Random.value * sum;
        for (int t = 0; t < TierWeight.Length; t++)
        {
            var same = pool.FindAll(p => p.tier == t);
            if (same.Count == 0) continue;
            if ((r -= TierWeight[t]) <= 0) return new Item(same[Random.Range(0, same.Count)]);
        }
        return new Item(pool[Random.Range(0, pool.Count)]);
    }
}
