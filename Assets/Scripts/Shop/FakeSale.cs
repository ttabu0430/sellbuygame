using System.Collections.Generic;
using UnityEngine;

// 가품인 줄 알면서 진짜인 척 팔기 (모르고 내민 가품은 예전처럼 바로 들킴: SellCounter.Interact)
// 스스로 가품이라고 짐작한 물건은 표시(Item.suspect)해 두면 똑같이 다룸. 진짜였으면 물어보기만 하고 그대로 팔림
// 1) 가품을 내밀면 손님이 한 가지를 물음. 창밖에서 들은 소문(Rumors)과 맞는 대답은 믿고, 틀린 대답은 의심함
// 2) 들킬 확률 = 손님의 눈썰미(묻는 말투로 짐작) + 대답 + 부른 값(시세보다 비싸거나 너무 싸면 의심) + 칼날에 새긴 이름
// 3) 속아서 사 간 손님이 며칠 뒤 알아채면 들고 와서 산 값과 벌금을 달라고 하거나, 창밖에서 소문을 냄. 시치미를 떼면 소문이 나고 경비병이 옴
// 상태(State)는 GameManager.fakes에 있고 저장됨
public static class FakeSale
{
    static readonly float[] EyeDoubt = { 0.08f, 0.28f, 0.55f };       // 눈썰미: 어두움 / 보통 / 밝음
    const float GoodAnswer = -0.2f, BadAnswer = 0.35f;
    const float CheapAt = 0.6f, CheapDoubt = 0.15f, DearDoubt = 0.5f; // 시세의 60% 아래면 의심, 시세를 넘으면 10%마다 5%p
    const float RightName = -0.1f; static readonly float[] WrongName = { 0.05f, 0.3f, 0.5f };
    const float LaterBase = 0.2f, LaterMul = 0.6f, LaterMax = 0.7f;   // 나중에 알아챌 확률: 팔 때 의심스러웠을수록 큼
    const int LaterMin = 3, LaterMaxDays = 8;
    const float ComesBack = 0.6f;       // 알아챈 손님이 직접 찾아올 확률 (나머지는 소문만 냄)
    const float FineRate = 0.3f; const int FineMin = 5;
    const float ReportMul = 1.5f;       // 시치미를 떼면 경비병이 매기는 벌금 (물어 줄 돈의 몇 배)
    public const int GossipTrust = 3, ReportTrust = 3;
    const int GossipDays = 2;           // 이만큼 지나도록 창밖에서 못 들었으면 소문은 이미 퍼진 것
    public const int LearnShady = 20;   // 뒷골목 평판이 이만큼 오르면 이름 고쳐 새기는 법을 배움 (뒷골목 출신은 처음부터 앎)

    [System.Serializable] public class Sold { public int day, paid; public string who, type, character; public SaveSystem.ItemData item; }
    [System.Serializable] public class Gossip { public int day; public string who, item; }
    [System.Serializable] public class State
    {
        public List<Sold> sold = new List<Sold>();       // 언젠가 알아챌 손님 (모르고 넘어가는 손님은 안 적음)
        public List<Gossip> gossip = new List<Gossip>();
        public int guardDay, report;                     // 신고를 받은 경비병이 오는 날, 그때 낼 벌금
        public bool canEngrave;
    }

    // 손님이 물건 하나에 대해 묻는 말과 고를 수 있는 대답
    public class Question { public Item item; public string line; public string[] answers; public int[] worth; public int picked = -1; }

    static string T(Customer c, string plain, string noble) => c.typeName == "귀족" ? noble : plain;
    static bool ByName(Item i) => i.recipe.type == ItemType.Weapon;
    static bool NameRight(Item i) => GameManager.Instance.rumors.makers.Contains(i.maker);

    public static Question Ask(Customer c, Item item, GameManager gm)
    {
        var q = c.questions.Find(x => x.item == item);
        if (q != null) return q; // 도로 넣었다 다시 내밀어도 같은 질문
        if (c.eye < 0)
        {
            float r = Random.value, sharp = c.typeName == "귀족" ? 0.4f : c.typeName == "농부" ? 0.15f : 0.25f;
            c.eye = c.royal || r < sharp ? 2 : c.pickup || r < sharp + 0.4f ? 1 : 0;
        }
        q = new Question { item = item };
        string that = $"이 {item.recipe.name}";
        string look = c.eye == 0 ? T(c, "와, 예쁘네요! ", "마음에 드는군. ") : c.eye == 1 ? T(c, "잠깐만요. ", "흠, 잠깐. ") : T(c, "이런 건 제가 좀 볼 줄 알거든요. ", "이런 물건은 내가 좀 볼 줄 아네. ");
        var a = new List<(string text, int worth)>();
        if (ByName(item))
        {
            q.line = look + that + T(c, ", 어디서 난 거예요?", ", 어디서 났는가?");
            a.Add(($"이름난 장인이 만든 {item.recipe.name}{Josa.Pick(item.recipe.name, "이에요", "예요")}", item.Made && NameRight(item) ? 1 : -1)); // 이름난 장인은 칼날에 이름을 새김
            a.Add(("기사님이 쓰시던 물건이에요", c.eye == 0 ? 1 : -1));
            a.Add(("손님이 팔고 가셨어요", 0));
        }
        else
        {
            Rumors.Origins(gm, item.recipe.name, c.displayName, out bool who, out string right, out string[] wrong);
            q.line = look + that + (who ? T(c, ", 누가 가져온 거예요?", ", 누가 가져온 것인가?") : T(c, ", 어디서 난 거예요?", ", 어디서 났는가?"));
            string Say(string n) => who ? $"모험가 {Josa.I(n)} 가져왔어요" : $"{n}에서 나온 물건이에요";
            a.Add((Say(right ?? wrong[1]), right != null ? 1 : -1));
            a.Add((Say(wrong[0]), -1));
            a.Add(("사정이 생긴 댁에서 내놓으셨어요", 0));
        }
        for (int i = a.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (a[i], a[k]) = (a[k], a[i]); }
        q.answers = a.ConvertAll(x => x.text).ToArray(); q.worth = a.ConvertAll(x => x.worth).ToArray();
        c.questions.Add(q);
        return q;
    }

    static float Doubt(Customer c, Question q, int pay)
    {
        float r = pay / (float)Mathf.Max(1, q.item.SellPrice), d = EyeDoubt[c.eye];
        d += q.worth[q.picked] > 0 ? GoodAnswer : q.worth[q.picked] < 0 ? BadAnswer : 0;
        d += r < CheapAt ? CheapDoubt : Mathf.Max(0, r - 1) * DearDoubt;
        if (q.item.Made) d += NameRight(q.item) ? RightName : WrongName[c.eye];
        return Mathf.Clamp(d, 0.03f, 0.95f);
    }

    // 대답을 듣고 살펴본 손님이 알아챘으면 하는 말, 속았으면 null (그때 나중 일도 정해 둠)
    public static string Caught(Customer c, Question q, int pay, GameManager gm)
    {
        float doubt = Doubt(c, q, pay);
        var i = q.item;
        bool bad = q.worth[q.picked] < 0;
        if (i.fake && Random.value < doubt)
        {
            if (i.Made && !NameRight(i)) return T(c, "칼날에 새긴 이름이 틀렸잖아요. 이거 가짜네요!", "칼날의 이름이 틀렸군. 이건 가짜일세!");
            if (bad) return ByName(i) ? T(c, "그런 물건으로는 안 보이는데요. 이거 가짜잖아요!", "그런 물건으로는 안 보이는군. 가짜일세!")
                                      : T(c, "그런 소문은 못 들었는데요. 이거 가짜잖아요!", "그런 소문은 못 들었네. 가짜로군!");
            float r = pay / (float)Mathf.Max(1, i.SellPrice);
            if (r < CheapAt) return T(c, "어쩐지 너무 싸다 했어요. 가짜잖아요!", "어쩐지 너무 싸다 했네. 가짜로군!");
            if (r > 1.2f) return T(c, "비싼 물건이니 자세히 봐야죠. 이거 가짜잖아요!", "비싼 물건이니 자세히 봐야지. 가짜로군!");
            return T(c, "이거 가짜잖아요!", "이건 가짜일세!");
        }
        c.Say(bad ? T(c, "그래요? 그렇다면 뭐...", "그런가? 그렇다면 뭐...") : q.worth[q.picked] > 0 ? T(c, "아, 저도 그런 얘기 들었어요!", "그 이야기는 나도 들었네.") : T(c, "그렇군요.", "그렇군."));
        if (i.fake && Random.value < Mathf.Clamp(LaterBase + doubt * LaterMul, LaterBase, LaterMax))
        {
            int day = gm.day + Random.Range(LaterMin, LaterMaxDays + 1);
            if (Random.value < ComesBack) gm.fakes.sold.Add(new Sold { day = day, paid = pay, who = c.displayName, type = c.typeName, character = c.character, item = SaveSystem.ToData(i) });
            else gm.fakes.gossip.Add(new Gossip { day = day, who = c.displayName, item = i.recipe.name });
        }
        return null;
    }

    // ── 며칠 뒤 ──
    public static Sold Due(GameManager gm) => gm.fakes.sold.Find(s => gm.day >= s.day);
    public static int Fine(Sold s) => Mathf.Max(FineMin, Mathf.RoundToInt(s.paid * FineRate));
    public static int Owed(Sold s) => s.paid + Fine(s);

    // 들고 온 손님으로 꾸밈 (CustomerManager.Spawn). 물건 기록이 망가졌으면 false
    public static bool Setup(Customer c, Sold s, GameManager gm)
    {
        var item = SaveSystem.FromData(gm, s.item);
        if (item == null) { gm.fakes.sold.Remove(s); return false; }
        item.appraised = true; // 이제 가품인 게 드러남
        c.role = CustomerRole.Claim;
        c.typeName = s.type; c.displayName = s.who; c.character = s.character;
        c.claim = s; c.offer = item;
        string name = item.recipe.name;
        c.pitch = T(c, $"며칠 전에 여기서 산 {name}, 가짜라면서요! 돈 돌려주세요!", $"며칠 전 여기서 산 {Josa.I(name)} 가짜라더군. 어찌 된 일인가!");
        return true;
    }

    // 물어 주기: 산 값 + 벌금 (모자라면 빚). 가품은 돌려받음
    public static void Pay(Customer c, GameManager gm)
    {
        var s = c.claim; int owed = Owed(s), paid = Mathf.Min(gm.gold, owed);
        gm.gold -= paid; gm.debt += owed - paid;
        gm.weekSales -= s.paid - Mathf.Max(0, c.offer.cost); // 돌려준 돈에는 세금을 안 매김
        gm.fakes.sold.Remove(s);
        Reputation.Add(Reputation.Kind.Trust, -1, "가품을 판 것을 물어 줬어요");
        gm.ShowMessage($"산 값 {Money.T(s.paid)}에 벌금까지 {Money.T(owed)} 물어 줬어요" + (owed > paid ? $" (빚 +{Money.T(owed - paid)})" : "") + (gm.AddToShelf(c.offer) ? $"\n{Josa.Eul(c.offer.Name)} 돌려받았어요" : ""), 5f);
        CustomerManager.Instance.Finish(T(c, "이번만 참는 거예요. 앞으로 조심하세요!", "이번만 넘어가겠네. 앞으로는 조심하게."), Face.Doubt);
    }

    // 시치미 떼기: 소문이 나고, 신고를 받은 경비병이 옴
    public static void Deny(Customer c, GameManager gm)
    {
        var f = gm.fakes; var s = c.claim;
        f.sold.Remove(s);
        f.gossip.Add(new Gossip { day = gm.day, who = s.who, item = c.offer.recipe.name });
        f.report += Mathf.RoundToInt(Owed(s) * ReportMul);
        f.guardDay = gm.day + Random.Range(1, 3);
        Characters.Change(c, -15, "가품을 팔고 시치미를 뗐어요");
        gm.ShowMessage("시치미를 뗐어요. 손님이 경비대에 신고하겠대요", 4f);
        CustomerManager.Instance.Finish(T(c, "두고 봐요. 온 동네에 말하고 경비대에도 갈 거예요!", "좋네. 온 동네에 알리고 경비대에도 말하겠네!"), Face.Angry);
    }

    // 신고를 받은 경비병이 오는 날인가 (한 번만 true)
    public static bool GuardComes(GameManager gm)
    {
        if (gm.fakes.guardDay == 0 || gm.day < gm.fakes.guardDay) return false;
        gm.fakes.guardDay = 0;
        return true;
    }

    // 창밖의 소문 (Rumors.Next가 가장 먼저 물음)
    public static string[] NextGossip(GameManager gm)
    {
        var g = gm.fakes.gossip.Find(x => gm.day >= x.day);
        if (g == null) return null;
        string sure = $"저 가게에서 산 {Josa.I(g.item)} 가짜였대!";
        return Random.value < 0.5f ? new[] { sure, "정말? 나도 조심해야겠네." }
                                   : new[] { $"{Josa.I(g.who)} 가짜 {Josa.Eul(g.item)} 샀다며?", "응, 바로 저 가게에서 샀대." };
    }
    public static void GossipTold(GameManager gm)
    {
        var g = gm.fakes.gossip.Find(x => gm.day >= x.day);
        if (g == null) return;
        gm.fakes.gossip.Remove(g);
        Reputation.Add(Reputation.Kind.Trust, -GossipTrust, "가품을 판다는 소문이 났어요");
    }
    public static void OnMorning(GameManager gm)
    {
        while (gm.fakes.gossip.Exists(x => gm.day > x.day + GossipDays)) GossipTold(gm);
    }

    // ── 이름 고쳐 새기기 (EngraveBench) ── 가품만 된다고 하면 가품인 게 새어 나가므로, 이름이 있는 검이면 모두 됨
    public static bool CanEngrave(Item i, GameManager gm) => gm.fakes.canEngrave && i != null && i.level == 0 && (i.Made || i.KnownFake) && WeaponLooks.CanInscribe(i);
    public static void Engrave(Item i, string name)
    {
        i.maker = name;
        i.fake = i.appraised = true; // 손을 댄 이름은 진짜 검이었어도 가품
        i.certified = false;
    }
}
