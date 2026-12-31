using System.Collections.Generic;
using UnityEngine;

// 다시 찾아오는 인물 5명과 호감도
// - 인물은 평범한 손님 종류(마법사·귀족·도적·정체를 숨긴 왕족·기사)의 거래를 하면서, 이름과 대사가 정해져 있음
// - 하루에 인물은 한 명까지만 옴. 손님이 올 때마다 일정 확률로 인물이 대신 옴 (오래 안 온 인물일수록 잘 옴)
// - 호감도 0~100: 거래하면 +5, 정직한 값이면 +3 더, 바가지 -5, 화나서 떠나면 -8, 돌려보내면 -2, 하루 첫 대화 +4
// - 호감도 15 / 35 / 60을 넘으면 다음 대화에서 그 단계의 이야기를 들려줌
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
        public string[][] smallTalk; // 단계별 평소 대사 (0~3단계). 올 때마다 다음 말을 차례로 함
        public string[] stageEvents; // 1·2·3단계에 들려주는 이야기
        public string[] perks;       // 1·2·3단계 이야기를 들으면 열리는 효과 (설명)
    }

    public static readonly string[] StageNames = { "처음 본 사이", "아는 사이", "친한 사이", "특별한 사이" };
    static readonly int[] StageAt = { 0, 15, 35, 60 };

    public static readonly List<Def> All = new List<Def>
    {
        new Def
        {
            id = "루나", displayName = "마법사 루나", customerType = "모험가", color = new Color(0.45f, 0.35f, 0.85f), fromDay = 2,
            perks = new[] { Features.Weapons ? "아침에 무기 손님 귀띔" : "아침에 모험가가 찾을 물건 귀띔", "모험가 손님이 흥정에 덜 떠남", "보물을 싸게" },
            smallTalk = new[]
            {
                new[] { "이 가게… 예전에 자주 왔었어요. 문 여는 소리는 그대로네요.", "천천히 봐도 되죠? 구경하는 걸 좋아해서요.", "여기 물건들은 하나하나 사연이 있을 것 같아요." },
                new[] { "요즘은 무슨 책 읽어요? 아, 장사하느라 바쁘겠구나.", "오늘은 광장에 사람이 많더라고요. 조용한 데를 찾다 보니 여기였어요.", "지난번에 본 물건, 벌써 팔렸네요. 주인을 잘 만났으면 좋겠다." },
                new[] { "여기 오면 이상하게 마음이 놓여요. 도서관보다 조용해서 그런가.", "어제는 연구하다가 밤을 샜어요. 눈 밑이 까맣죠?", "당신은 물건 볼 때 눈이 달라져요. 제가 책 볼 때랑 똑같아요." },
                new[] { "오늘은 책 말고… 그냥 얼굴 보러 왔어요.", "오는 길에 빵집에서 갓 구운 빵 냄새가 났어요. 다음엔 하나 사 올게요.", "비 오는 날엔 이 창가 자리가 제일 좋아요.", "스승님이 요즘 왜 자꾸 웃느냐고 물으시더라고요. 비밀이라고 했어요.", "연구가 막히면 여기까지 걸어와요. 신기하게 돌아갈 땐 답이 떠올라요." },
            },
            stageEvents = new[]
            {
                "제 첫 지팡이도 전당포에서 샀어요. 주인이 \"언젠가 갚으면 된다\"며 외상으로 줬죠. 그래서 전당포엔 정이 가요.",
                "밤늦게 불 켜진 가게를 보면 왠지 안심돼요. 당신도 늦게까지 일하죠?",
                "…이 책, 제가 아끼던 거예요. 당신 가게에 두는 게 더 어울릴 것 같아서요.",
            },
        },
        new Def
        {
            id = "클라라", displayName = "영애 클라라", customerType = "귀족", color = new Color(0.8f, 0.3f, 0.55f), fromDay = 8,
            perks = new[] { "귀족 손님이 흥정에 덜 떠남", "귀족 손님이 자주 옴", "경매 경쟁자 한도 귀띔" },
            smallTalk = new[]
            {
                new[] { "흥, 전당포치고는 깔끔하네요. 칭찬은 아니에요.", "이런 골목까지 제가 직접 오다니. 영광인 줄 아세요.", "아무거나 권하지 마세요. 저, 보는 눈은 있거든요." },
                new[] { "또 왔다고 이상하게 보지 마세요. 지나가던 길이에요.", "마차가 마침 이 앞에서 멈췄을 뿐이에요. 정말이에요.", "오늘은 어제보다 진열이 낫네요. …어제 봤다는 뜻은 아니에요." },
                new[] { "당신 가게 물건, 사교 모임에서 은근히 인기예요. 알고나 있으라고요.", "무도회는 지루해요. 다들 똑같은 얘기만 하거든요.", "집사가 또 어디 가느냐고 묻길래 산책이라고 했어요. 틀린 말은 아니죠." },
                new[] { "…오늘은 그냥 차 한잔하고 싶어서요. 안 돼요?", "이 장갑, 여기 올 때만 껴요. 별 뜻은 없어요. 없다니까요.", "오늘 하루가 엉망이었는데, 여기 오니까 좀 낫네요.", "제가 물건값을 깎아 달라고 하면 그건 농담이에요. 표정 좀 풀어요.", "당신이 추천하는 건 이제 그냥 믿기로 했어요. 고마운 줄 아세요." },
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
            id = "레이븐", displayName = "도적 레이븐", customerType = "도적", color = new Color(0.15f, 0.15f, 0.2f), fromDay = 5,
            perks = new[] { "도적의 장물을 20% 싸게", "경비병 검사 때 장물을 숨겨 줌 (주 1번)", "뇌물이 반드시 통함" },
            smallTalk = new[]
            {
                new[] { "물건 좋은 거 알잖아. 묻지 말고 사.", "뒷문은 어디야? …그냥 물어본 거야.", "빤히 보지 마. 얼굴 외워 봤자 좋을 거 없어." },
                new[] { "경비병 냄새는 안 나네. 좋아.", "여긴 올 때마다 자물쇠부터 보게 되네. 버릇이야.", "오늘은 지붕 말고 길로 왔어. 대단하지?" },
                new[] { "오늘은 장사보다… 그냥 좀 쉬다 갈게.", "이 골목 고양이가 날 알아보더라. 너보다 먼저야.", "요즘 다른 녀석들이 네 가게를 노리길래, 딴 데 알아보라고 했어." },
                new[] { "너랑 있으면 도망칠 생각이 안 나. 이상하지.", "오늘 건 진짜 내 돈으로 산 거야. 믿든 말든.", "문 닫을 시간엔 골목 끝까지 봐 둬. 내가 없는 날도 있으니까.", "배고프다. …아니, 달라는 건 아니고.", "낮에 걸어 다니는 것도 나쁘지 않더라. 햇빛이 좀 눈부셔서 그렇지." },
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
            id = "왕녀", displayName = "수상한 여행자", customerType = "귀족", color = new Color(0.55f, 0.5f, 0.45f), fromDay = 9,
            perks = new[] { "왕족 사례금 1.5배", "월말 세금 10% 할인", "압류를 한 번 막아 줌" },
            smallTalk = new[]
            {
                new[] { "이 마을은 처음이에요. 물건 구경 좀 해도 될까요?", "이건 어디에 쓰는 물건이에요? 처음 봐요!", "길에서 파는 구운 밤을 먹어 봤어요. 정말 뜨겁더라고요." },
                new[] { "여기 사람들은 다들 솔직해서 좋아요.", "오늘은 혼자 물건값을 치러 봤어요. 거스름돈도 받았답니다!", "시장에서 길을 잃었는데 할머니께서 여기까지 데려다주셨어요." },
                new[] { "오늘은 몰래 나오느라 힘들었어요. 그래도 왔어요.", "이 망토, 눈에 띄나요? 제일 수수한 걸로 고른 건데요.", "누가 저를 찾으면 못 봤다고 해 주세요. 잠깐이면 돼요." },
                new[] { "언젠가 진짜 모습으로 찾아올게요. 그때도 똑같이 대해 줄 거죠?", "이 마을 이야기를 할아버지께 해 드렸더니 한참 웃으셨어요.", "여기서는 제가 먼저 인사할 수 있어서 좋아요.", "당신이 장사하는 걸 보면 배우는 게 많아요. 정직하다는 거, 쉽지 않잖아요.", "돌아갈 시간이에요. …조금만 더 있다가 갈게요." },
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
            id = "세실리아", displayName = "기사 세실리아", customerType = "기사", color = new Color(0.55f, 0.6f, 0.7f), fromDay = 6,
            perks = new[] { Features.Weapons ? "기사 손님에게 무기를 10% 비싸게 팔기" : "기사 손님에게 물건을 10% 비싸게 팔기", "강화에서 부서지거나 단계가 내려갈 때 한 번 막아 줌 (주 1번)", "도적 손님이 장물 값을 올려 부르지 못함" },
            smallTalk = new[]
            {
                new[] { "검 손질용 기름 있나? …아니, 그냥 둘러보는 거다.", "순찰 중이다. 수상한 건 없군.", "물건은 튼튼하면 된다. 장식은 필요 없어." },
                new[] { "이 가게는 값을 속이지 않는다고 들었다. 확인하러 왔지.", "아침 훈련을 마치고 오는 길이다. 땀 냄새가 나도 참아라.", "후배들에게 이 가게를 알려 줬다. 시끄러우면 내 이름을 대라." },
                new[] { "순찰 끝나고 들르는 게 습관이 됐군.", "오늘 대련에서 셋을 이겼다. …자랑하는 거 맞다.", "문단속은 잘하나? 요즘 밤에 도둑이 다닌다더군." },
                new[] { "갑옷 벗고 올 수 있는 곳은 여기뿐이다.", "단 과자를 좋아한다는 건 기사단에 비밀이다.", "오늘은 아무 일도 없었다. 그런 날이 제일 좋은 날이지.", "내가 웃는 게 그렇게 신기한가? 그만 봐라.", "힘든 일이 있으면 말해라. 검 말고도 도울 수 있는 게 있을 거다." },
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
        public int said;        // 대화한 날 수 (평소 대사를 차례로 하게)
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
        int today = 0;
        foreach (var d in All) if (Get(gm, d.id).lastVisit == gm.day) today++;
        if (today >= (Traits.Has(Trait.Ears) ? 2 : 1)) return null; // 하루 한 명 (마당발은 둘)
        if (Random.value > chance) return null;
        Def best = null; int bestGap = 0;
        foreach (var d in All)
        {
            var s = Get(gm, d.id);
            if (s.gone || gm.day < d.fromDay || s.lastVisit == gm.day) continue;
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

    // 대화: 새 단계에 올랐으면 그 이야기, 아니면 평소 대사. 하루 첫 대화는 호감 +4
    public static string Talk(Customer c)
    {
        var gm = GameManager.Instance;
        var d = Find(c.character);
        var s = Get(gm, c.character);
        if (s.talkedDay != gm.day) { s.talkedDay = gm.day; s.said++; Change(c, 4, "이야기를 나눴어요"); }

        int reach = StageFor(s.affinity);
        if (reach > s.stage)
        {
            s.stage++;
            return $"{d.displayName}: {d.stageEvents[s.stage - 1]}" + (PerkOff(d.id, s.stage) ? "" : $"\n(새 효과: {d.perks[s.stage - 1]})");
        }
        var lines = d.smallTalk[Mathf.Min(s.stage, d.smallTalk.Length - 1)];
        return $"{d.displayName}: {lines[Mathf.Max(0, s.said - 1) % lines.Length]}";
    }

    // 지금 빼 둔 기능에만 쓰는 효과인가 (클라라 3단계: 경매, 세실리아 2단계: 강화)
    public static bool PerkOff(string id, int stage) => (id == "클라라" && stage == 3 && !Features.Travel) || (id == "세실리아" && stage == 2 && !Features.Enhance);
    // 평판 창에 보여 줄 열린 효과 (없으면 빈 문자열)
    public static string PerkText(Def d, int stage)
    {
        var list = new List<string>();
        for (int i = 1; i <= stage; i++) if (!PerkOff(d.id, i)) list.Add(d.perks[i - 1]);
        return list.Count > 0 ? "효과: " + string.Join(" · ", list) : "";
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

    // 루나 1단계: 아침에 오늘 모험가 손님이 찾을 무기를 알려 줌 (무기를 뺀 동안은 가게에 있는 생필품 중 하나)
    public static ItemRecipe tipWeapon;
    public static int tipDay = -1;

    public static void OnMorning(GameManager gm)
    {
        tipWeapon = null;
        if (!Has(gm, "루나", 1)) return;
        var pool = gm.weapons.Count > 0 ? gm.weapons.FindAll(w => w.sellPrice <= CustomerTypes.MaxPrice(gm)) : gm.goods.FindAll(g => gm.AnyOwned(i => i.recipe == g));
        if (pool.Count == 0) pool = gm.goods;
        tipWeapon = pool[Random.Range(0, pool.Count)];
        tipDay = gm.day;
        gm.ShowMessage((gm.Message == "" ? "" : gm.Message + "\n") + $"루나의 쪽지: \"오늘 {Josa.Eul(tipWeapon.name)} 찾는 모험가가 올 거예요. 비싸게 사 줄 거예요!\"", 8f);
    }

    // 손님 등장 빈도 배수
    public static int WeightMul(GameManager gm, string type)
    {
        if (type == "귀족" && Has(gm, "클라라", 2)) return 2;                           // 클라라 2단계
        if (type == "모험가" && tipWeapon != null && tipDay == gm.day) return 3;          // 루나의 귀띔이 맞도록
        return 1;
    }

    // 손님이 정해진 뒤 효과 적용
    public static void ApplyPerks(Customer c, GameManager gm)
    {
        // 루나 1단계: 귀띔한 무기를 찾는 모험가 (그날 한 명, 인물 말고)
        if (c.typeName == "모험가" && string.IsNullOrEmpty(c.character) && c.role == CustomerRole.Buyer && c.display == null && tipWeapon != null && tipDay == gm.day)
        {
            var weapon = tipWeapon;
            c.wantText = weapon.name;
            c.wants = i => i.recipe == weapon || (i.recipe.type == ItemType.Weapon && WeaponEvolution.BaseName(i.recipe) == weapon.name);
            c.priceFactor = Random.Range(1.3f, 1.5f); // 무기는 강화하면 시세가 크게 올라서 마법북 때(1.5~1.8)보다 낮춤
            c.maxFactor = c.priceFactor * 1.2f;
            c.remark = "(루나가 말한 그 손님이에요)";
            tipWeapon = null;
        }

        // 루나 2단계: 모험가 손님이 흥정에 덜 떠남
        if (c.typeName == "모험가" && Has(gm, "루나", 2)) { c.walkOffBase *= 0.5f; c.walkOffStep *= 0.5f; }

        // 루나 3단계: 루나가 가끔 보물을 싸게 넘겨줌 (시세의 70~80%)
        if (c.character == "루나" && Has(gm, "루나", 3) && Random.value < 0.4f)
        {
            var item = CustomerTypes.Treasure(gm, null, 0, 2);
            c.role = CustomerRole.Seller;
            c.offer = item;
            c.more.Clear();
            c.display = null;
            c.askPrice = Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * Random.Range(0.7f, 0.8f)));
            c.minPrice = c.askPrice;
            c.walkOffBase = 0f; c.walkOffStep = 0f;
            c.remark = "(친구 가격으로 드릴게요)";
        }

        // 클라라 1단계: 귀족 손님이 흥정에 덜 떠남
        if (c.typeName == "귀족" && Has(gm, "클라라", 1)) { c.walkOffBase *= 0.5f; c.walkOffStep *= 0.5f; }

        // 세실리아 1단계: 기사 손님이 무기를 10% 비싸게 사 감
        if (c.typeName == "기사" && c.role == CustomerRole.Buyer && (gm.weapons.Count == 0 || gm.weapons.Exists(w => w.name == c.wantText)) && Has(gm, "세실리아", 1))
        { c.priceFactor *= 1.1f; c.maxFactor *= 1.1f; }

        // 세실리아 3단계: 도적이 장물 값을 올려 부르지 못함 (처음부터 가장 낮은 값)
        if (c.typeName == "도적" && c.role == CustomerRole.Seller && Has(gm, "세실리아", 3))
        {
            c.askPrice = Mathf.Max(1, c.minPrice);
            foreach (var l in c.more) l.ask = l.min;
        }

        // 레이븐 1단계: 도적의 장물을 20% 싸게
        if (c.typeName == "도적" && c.role == CustomerRole.Seller && Has(gm, "레이븐", 1))
        {
            c.askPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * 0.8f));
            c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.minPrice * 0.8f));
            foreach (var l in c.more) { l.ask = Mathf.Max(1, Mathf.RoundToInt(l.ask * 0.8f)); l.min = Mathf.Max(1, Mathf.RoundToInt(l.min * 0.8f)); }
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

    // 왕녀 2단계: 월말 세금 10% 할인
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
}
