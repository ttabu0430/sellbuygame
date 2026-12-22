using System.Collections.Generic;
using UnityEngine;

// 다시 찾아오는 인물 5명과 호감도
// - 인물은 평범한 손님 종류(마법사·귀족·도적·정체를 숨긴 왕족·기사)의 거래를 하면서, 이름과 대사가 정해져 있음
// - 하루에 인물은 한 명까지만 옴. 손님이 올 때마다 일정 확률로 인물이 대신 옴 (오래 안 온 인물일수록 잘 옴)
// - 호감도 0~100: 거래하면 +5, 정직한 값이면 +3 더, 바가지 -5, 화나서 떠나면 -8, 돌려보내면 -2, 하루 첫 대화 +2
// - 호감도 20 / 50 / 80을 넘으면 다음 대화에서 그 단계의 이야기를 들려줌
// - 레이븐을 경비대에 고발하면 다시 오지 않음
public static class Characters
{
    public class Def
    {
        public string id;            // 저장용 이름
        public string displayName;   // 화면에 보이는 이름
        public string customerType;  // 거래는 이 손님 종류처럼 함
        public Color color;
        public int fromDay;          // 이 날부터 옴
        public string[] smallTalk;   // 단계별 평소 대사 (0~3단계)
        public string[] stageEvents; // 1·2·3단계에 들려주는 이야기
        public string[] perks;       // 1·2·3단계 이야기를 들으면 열리는 효과 (설명)
        public string[] epilogue;    // 엔딩 후일담: 친한 사이, 특별한 사이, 다시 오지 않음
    }

    public static readonly string[] StageNames = { "처음 본 사이", "아는 사이", "친한 사이", "특별한 사이" };
    static readonly int[] StageAt = { 0, 20, 50, 80 };

    public static readonly List<Def> All = new List<Def>
    {
        new Def
        {
            id = "루나", displayName = "마법사 루나", customerType = "모험가", color = new Color(0.45f, 0.35f, 0.85f), fromDay = 2,
            perks = new[] { "아침에 마법북 손님 귀띔", "가짜 마법북 감별", "마법북을 싸게" },
            epilogue = new[] { "루나는 가끔 가게에 들러 새로 나온 마법북 이야기를 하고 간다.", "루나는 지금도 매주 가게에 들러, 차 한잔과 함께 책 이야기를 늘어놓는다.", null },
            smallTalk = new[]
            {
                "이 가게… 예전에 자주 왔었어요. 책 냄새는 그대로네요.",
                "요즘은 무슨 책 읽어요? 아, 장사하느라 바쁘겠구나.",
                "여기 오면 이상하게 마음이 놓여요. 도서관보다 조용해서 그런가.",
                "오늘은 책 말고… 그냥 얼굴 보러 왔어요.",
            },
            stageEvents = new[]
            {
                "제 첫 마법북도 전당포에서 샀어요. 주인이 \"언젠가 갚으면 된다\"며 외상으로 줬죠. 그래서 전당포엔 정이 가요.",
                "밤늦게 불 켜진 가게를 보면 왠지 안심돼요. 당신도 늦게까지 일하죠?",
                "…이 책, 제가 아끼던 거예요. 당신 가게에 두는 게 더 어울릴 것 같아서요.",
            },
        },
        new Def
        {
            id = "클라라", displayName = "영애 클라라", customerType = "귀족", color = new Color(0.8f, 0.3f, 0.55f), fromDay = 4,
            perks = new[] { "귀족 손님이 흥정에 덜 떠남", "귀족 손님이 자주 옴", "경매 경쟁자 한도 귀띔" },
            epilogue = new[] { "클라라는 \"지나가던 길\"이라며 여전히 가게에 들른다.", "클라라는 사교 모임마다 이 가게를 자랑하고 다닌다. 물론 본인은 절대 인정하지 않는다.", null },
            smallTalk = new[]
            {
                "흥, 전당포치고는 깔끔하네요. 칭찬은 아니에요.",
                "또 왔다고 이상하게 보지 마세요. 지나가던 길이에요.",
                "당신 가게 물건, 사교 모임에서 은근히 인기예요. 알고나 있으라고요.",
                "…오늘은 그냥 차 한잔하고 싶어서요. 안 돼요?",
            },
            stageEvents = new[]
            {
                "지난번 물건, 친구들이 다들 부러워했어요. …그러니까 또 온 거예요. 다른 이유 없어요.",
                "사실 저도 어릴 때 집안 물건을 몰래 맡기러 전당포에 간 적이 있어요. 주인이 \"아가씨는 이런 데 오면 안 된다\"며 돌려보냈죠.",
                "이 가게는… 제가 유일하게 마음 편히 오는 곳이에요. 다른 사람한텐 비밀이에요.",
            },
        },
        new Def
        {
            // 레이븐: 여자 도적 (2026-12-22 정함. 대사는 성별 표현이 없어 그대로)
            id = "레이븐", displayName = "도적 레이븐", customerType = "도적", color = new Color(0.15f, 0.15f, 0.2f), fromDay = 3,
            perks = new[] { "도적의 장물을 20% 싸게", "경비병 검사 때 장물을 숨겨 줌 (주 1번)", "뇌물이 반드시 통함" },
            epilogue = new[] { "레이븐은 여전히 밤이면 뒷문을 두드린다. 이번엔 빵 한 조각만 달라며.", "레이븐은 결국 손을 씻고, 가게 뒷문을 지키는 사람이 되었다.", "뒷골목 어딘가에서 레이븐이 이 가게 이름을 저주하고 있다고 한다." },
            smallTalk = new[]
            {
                "물건 좋은 거 알잖아. 묻지 말고 사.",
                "경비병 냄새는 안 나네. 좋아.",
                "오늘은 장사보다… 그냥 좀 쉬다 갈게.",
                "너랑 있으면 도망칠 생각이 안 나. 이상하지.",
            },
            stageEvents = new[]
            {
                "…다른 데는 날 보자마자 경비부터 부르거든. 넌 좀 다르네.",
                "이 골목엔 장물 안 받는 가게를 이상하게 보는 사람이 많아. 근데 난 그런 가게가 좋더라. 어릴 때 배고픈 나한테 빵 준 가게도 그랬거든.",
                "언젠가 손 씻으면, 여기서 일해도 돼? …농담이야. 반쯤은.",
            },
        },
        new Def
        {
            id = "왕녀", displayName = "수상한 여행자", customerType = "귀족", color = new Color(0.55f, 0.5f, 0.45f), fromDay = 6,
            perks = new[] { "왕족 사례금 1.5배", "주간 세금 10% 할인", "압류를 한 번 막아 줌" },
            epilogue = new[] { "수상한 여행자는 가끔 편지를 보낸다. 봉투에는 왕실 문장이 찍혀 있다.", "왕녀는 진짜 모습으로 가게를 찾아와, 약속대로 똑같이 대해 달라며 웃었다.", null },
            smallTalk = new[]
            {
                "이 마을은 처음이에요. 물건 구경 좀 해도 될까요?",
                "여기 사람들은 다들 솔직해서 좋아요.",
                "오늘은 몰래 나오느라 힘들었어요. 그래도 왔어요.",
                "언젠가 진짜 모습으로 찾아올게요. 그때도 똑같이 대해 줄 거죠?",
            },
            stageEvents = new[]
            {
                "궁… 아니, 집에서는 다들 듣기 좋은 말만 해요. 여기선 아니라서 좋아요.",
                "제 정체, 이미 눈치챘죠? …모른 척해 줘서 고마워요.",
                "할아버지께서 이 마을에 정직한 전당포가 있다고 하셨대요. 그 이야기를 듣고 찾아온 거예요.",
            },
        },
        new Def
        {
            // 세실리아: 여자 기사 (2026-12-22). 기사 손님처럼 무기를 사러 옴
            id = "세실리아", displayName = "기사 세실리아", customerType = "기사", color = new Color(0.55f, 0.6f, 0.7f), fromDay = 5,
            perks = new[] { "기사 손님에게 무기를 10% 비싸게 팔기", "강화에서 부서지거나 단계가 내려갈 때 한 번 막아 줌 (주 1번)", "도적 손님이 장물 값을 올려 부르지 못함" },
            epilogue = new[] { "세실리아는 기사단장이 되어, 취임식 날 이 가게의 검을 찼다.", "세실리아는 갑옷을 벗고 가게 앞 벤치에 앉아 있는 날이 많아졌다.", "세실리아는 더 이상 이 가게에 오지 않는다." },
            smallTalk = new[]
            {
                "검 손질용 기름 있나? …아니, 그냥 둘러보는 거다.",
                "이 가게는 값을 속이지 않는다고 들었다. 확인하러 왔지.",
                "순찰 끝나고 들르는 게 습관이 됐군.",
                "갑옷 벗고 올 수 있는 곳은 여기뿐이다.",
            },
            stageEvents = new[]
            {
                "기사단에선 여자라고 무딘 검만 준다. 그래서 내 검은 내가 산다.",
                "언젠가 기사단장이 될 거다. 그때 첫 검은 이 가게에서 사겠다.",
                "…네 앞에서는 기사가 아니어도 될 것 같다.",
            },
        },
    };

    // 인물 상태 (저장됨)
    [System.Serializable]
    public class State
    {
        public string id;
        public int affinity;
        public int stage;       // 들려준 이야기 단계 (0~3)
        public int lastVisit;   // 마지막으로 온 날
        public int talkedDay;   // 마지막으로 대화한 날
        public bool gone;       // 다시 오지 않음
        public bool met;
        public int perkDay = -99; // 레이븐: 마지막으로 장물을 숨겨 준 날
        public bool perkUsed;     // 왕녀: 압류를 막아 줌
        public int guardDay = -99;   // 세실리아: 마지막으로 강화를 막아 준 날
    }

    public static Def Find(string id) => All.Find(d => d.id == id);

    public static State Get(GameManager gm, string id)
    {
        var s = gm.people.Find(p => p.id == id);
        if (s == null) { s = new State { id = id, lastVisit = -99, talkedDay = -1 }; gm.people.Add(s); }
        return s;
    }

    public static int StageFor(int affinity) { int st = 0; for (int i = 1; i < StageAt.Length; i++) if (affinity >= StageAt[i]) st = i; return st; }

    // 오늘 인물이 올지 정함. 오면 그 인물, 아니면 null
    public static Def PickVisitor(GameManager gm, float chance)
    {
        foreach (var d in All) if (Get(gm, d.id).lastVisit == gm.day) return null; // 오늘 이미 한 명 왔음
        if (Random.value > chance) return null;
        Def best = null; int bestGap = 0;
        foreach (var d in All)
        {
            var s = Get(gm, d.id);
            if (s.gone || gm.day < d.fromDay) continue;
            if (d.id == "레이븐" && gm.stats.betrayedThieves) continue; // 도적을 고발한 가게엔 안 옴
            int gap = gm.day - s.lastVisit + Random.Range(0, 3);
            if (best == null || gap > bestGap) { best = d; bestGap = gap; }
        }
        return best;
    }

    public static void MarkVisit(GameManager gm, Def d)
    {
        var s = Get(gm, d.id);
        s.lastVisit = gm.day;
        s.met = true;
    }

    public static void Change(Customer c, int amount, string reason)
    {
        if (c == null || string.IsNullOrEmpty(c.character)) return;
        var gm = GameManager.Instance;
        var s = Get(gm, c.character);
        if (s.gone) return;
        int before = s.affinity;
        s.affinity = Mathf.Clamp(s.affinity + amount, 0, 100);
        if (s.affinity == before) return;
        var d = Find(c.character);
        Reputation.Note($"{d.displayName} 호감 {(amount > 0 ? "+" : "")}{amount}  ({reason})", amount > 0);
    }

    // 대화: 새 단계에 올랐으면 그 이야기, 아니면 평소 대사. 하루 첫 대화는 호감 +2
    public static string Talk(Customer c)
    {
        var gm = GameManager.Instance;
        var d = Find(c.character);
        var s = Get(gm, c.character);
        if (s.talkedDay != gm.day) { s.talkedDay = gm.day; Change(c, 2, "이야기를 나눴어요"); }

        int reach = StageFor(s.affinity);
        if (reach > s.stage)
        {
            s.stage++;
            return $"{d.displayName}: {d.stageEvents[s.stage - 1]}\n(새 효과: {d.perks[s.stage - 1]})";
        }
        return $"{d.displayName}: {d.smallTalk[Mathf.Min(s.stage, d.smallTalk.Length - 1)]}";
    }

    // 고발당함: 다시 오지 않음
    public static void Betrayed(Customer c)
    {
        if (c == null || string.IsNullOrEmpty(c.character)) return;
        var s = Get(GameManager.Instance, c.character);
        s.affinity = 0;
        s.gone = true;
    }

    // ───────── 호감 효과 ─────────
    // 그 단계의 이야기를 들어야 효과가 열림. 다시 오지 않는 인물은 효과 없음

    public static bool Has(GameManager gm, string id, int stage)
    {
        if (gm == null) return false;
        var s = gm.people.Find(p => p.id == id);
        return s != null && !s.gone && s.stage >= stage;
    }

    // 루나 1단계: 아침에 오늘 모험가 손님이 찾을 책을 알려 줌
    public static ItemRecipe tipBook;
    public static int tipDay = -1;

    public static void OnMorning(GameManager gm)
    {
        tipBook = null;
        if (!Has(gm, "루나", 1) || gm.books.Count == 0) return;
        tipBook = gm.books[Random.Range(0, gm.books.Count)];
        tipDay = gm.day;
        gm.ShowMessage((gm.Message == "" ? "" : gm.Message + "\n") + $"루나의 쪽지: \"오늘 {tipBook.name}을(를) 찾는 모험가가 올 거예요. 비싸게 사 줄 거예요!\"", 8f);
    }

    // 손님 등장 빈도 배수
    public static int WeightMul(GameManager gm, string type)
    {
        if (type == "귀족" && Has(gm, "클라라", 2)) return 2;                           // 클라라 2단계
        if (type == "모험가" && tipBook != null && tipDay == gm.day) return 3;          // 루나의 귀띔이 맞도록
        return 1;
    }

    // 손님이 정해진 뒤 효과 적용
    public static void ApplyPerks(Customer c, GameManager gm)
    {
        // 루나 1단계: 귀띔한 책을 찾는 모험가 (그날 한 명, 인물 말고)
        if (c.typeName == "모험가" && string.IsNullOrEmpty(c.character) && c.role == CustomerRole.Buyer && c.display == null && tipBook != null && tipDay == gm.day)
        {
            var book = tipBook;
            c.wantText = book.name;
            c.wants = i => i.recipe == book;
            c.priceFactor = Random.Range(1.5f, 1.8f);
            c.maxFactor = c.priceFactor * 1.2f;
            c.remark = "(루나가 말한 그 손님이에요)";
            tipBook = null;
        }

        // 루나 2단계: 가짜 마법북 감별
        if (c.role == CustomerRole.Seller && c.offer != null && c.offer.fake && c.offer.recipe.type == ItemType.Book && Has(gm, "루나", 2))
            c.remark = "(루나에게 배운 눈: 가짜 마법북이에요!)";

        // 루나 3단계: 루나가 가끔 마법북을 싸게 넘겨줌
        if (c.character == "루나" && Has(gm, "루나", 3) && Random.value < 0.4f)
        {
            var tops = gm.books;
            if (tops.Count > 0)
            {
                var item = new Item(tops[Random.Range(0, tops.Count)]);
                c.role = CustomerRole.Seller;
                c.offer = item;
                c.display = null;
                c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(0.4f, 0.55f)));
                c.minPrice = c.askPrice;
                c.walkOffBase = 0f; c.walkOffStep = 0f;
                c.remark = "(친구 가격으로 드릴게요)";
            }
        }

        // 클라라 1단계: 귀족 손님이 흥정에 덜 떠남
        if (c.typeName == "귀족" && Has(gm, "클라라", 1)) { c.walkOffBase *= 0.5f; c.walkOffStep *= 0.5f; }

        // 세실리아 1단계: 기사 손님이 무기를 10% 비싸게 사 감
        if (c.typeName == "기사" && c.role == CustomerRole.Buyer && gm.weapons.Exists(w => w.name == c.wantText) && Has(gm, "세실리아", 1))
        { c.priceFactor *= 1.1f; c.maxFactor *= 1.1f; }

        // 세실리아 3단계: 도적이 장물 값을 올려 부르지 못함 (처음부터 가장 낮은 값)
        if (c.typeName == "도적" && c.role == CustomerRole.Seller && Has(gm, "세실리아", 3))
            c.askPrice = Mathf.Max(1, c.minPrice);

        // 레이븐 1단계: 도적의 장물을 20% 싸게
        if (c.typeName == "도적" && c.role == CustomerRole.Seller && Has(gm, "레이븐", 1))
        {
            c.askPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * 0.8f));
            c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.minPrice * 0.8f));
        }
    }

    // 클라라 3단계: 경매 경쟁자가 얼마까지 부를지 (모르면 -1)
    public static int AuctionHint(GameManager gm, int rivalMax) =>
        Has(gm, "클라라", 3) ? Mathf.RoundToInt(rivalMax / 10f) * 10 : -1;

    // 레이븐 2단계: 경비병 검사 때 장물·금지 물건을 숨겨 줌 (7일에 한 번)
    public static bool RavenHides(GameManager gm)
    {
        if (!Has(gm, "레이븐", 2)) return false;
        var s = Get(gm, "레이븐");
        if (gm.day - s.perkDay < 7) return false;
        s.perkDay = gm.day;
        return true;
    }

    // 세실리아 2단계: 강화에서 부서지거나 단계가 내려갈 때 막아 줌 (7일에 한 번)
    public static bool CeciliaGuards(GameManager gm)
    {
        if (!Has(gm, "세실리아", 2)) return false;
        var s = Get(gm, "세실리아");
        if (gm.day - s.guardDay < 7) return false;
        s.guardDay = gm.day;
        return true;
    }

    // 레이븐 3단계: 뇌물이 반드시 통함
    public static bool BribeAlwaysWorks(GameManager gm) => Has(gm, "레이븐", 3);

    // 왕녀 1단계: 왕족 사례금 1.5배
    public static float RoyalBonusMul(GameManager gm) => Has(gm, "왕녀", 1) ? 1.5f : 1f;

    // 왕녀 2단계: 주간 세금 10% 할인
    public static float TaxMul(GameManager gm) => Has(gm, "왕녀", 2) ? 0.9f : 1f;

    // 왕녀 3단계: 압류를 한 번 막아 줌
    public static bool PrincessBlocksSeize(GameManager gm)
    {
        if (!Has(gm, "왕녀", 3)) return false;
        var s = Get(gm, "왕녀");
        if (s.perkUsed) return false;
        s.perkUsed = true;
        return true;
    }

    // 엔딩 후일담: 친한 사이 이상이거나 다시 오지 않게 된 인물
    public static List<string> Epilogues(GameManager gm)
    {
        var lines = new List<string>();
        foreach (var d in All)
        {
            var s = gm.people.Find(p => p.id == d.id);
            if (s == null || !s.met) continue;
            string line = s.gone ? d.epilogue[2] : s.stage >= 3 ? d.epilogue[1] : s.stage >= 2 ? d.epilogue[0] : null;
            if (!string.IsNullOrEmpty(line)) lines.Add(line);
        }
        return lines;
    }
}
