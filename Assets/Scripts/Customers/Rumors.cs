using System.Collections.Generic;
using UnityEngine;

// 소문: 창밖 사람들이 하는 말(TownTalk)을 듣고 기억해 두었다가, 물건이 진짜인지 직접 가려내는 재료
// - 던전 소문: 누가 어느 던전을 깨서 무엇이 나왔는지. 며칠 안에 모험가가 그 물건이라며 팔러 옴. 가짜는 사람·던전·물건 가운데 하나가 소문과 다름
// - 장인 소문: 이름난 장인의 이름. 검에 새긴 이름(Item.maker)의 철자나 이름이 다르면 가짜
// 소문은 늘 사실. 들었는지와 상관없이 손님은 똑같이 오고, 맞는지 틀린지는 게임이 알려 주지 않음 (조수 감정은 됨)
// 장인 이름은 새 게임마다 다름. 상태(State)는 GameManager.rumors에 있고 저장됨
public static class Rumors
{
    static bool Ears => Traits.Has(Trait.Ears); // 밝은 귀: 던전 소식이 아침마다 생기고, 장인 이야기도 하루에 여러 번
    static int PerDay => Ears ? 5 : 3;          // 하루에 들리는 소문 (많아도)
    const int WeaponsFromDay = 6;               // 장인의 검이 나오는 날
    const float DeedChance = 0.6f;              // 아침마다 새 던전 소식이 생길 확률 (팔러 올 사람이 남아 있을 때. 없으면 늘 생김)
    const int HeardDays = 14;                   // 들린 던전 소식을 손님들이 기억하는 날 수
    static int MaxDeeds => Ears ? 4 : 2; const int ComeWithin = 4; // 한 번에 도는 던전 소식, 팔러 올 날부터 이만큼 지나면 잊힘
    const float SellChance = 0.6f;              // 소식의 주인공(이라는 사람)이 물건을 팔러 올 확률. 나머지는 소문으로만 끝남
    const float DeedFake = 0.4f;                // 던전 물건이 가짜일 확률
    const float LootPrice = 0.6f; const int LootMin = 40, LootMax = 200; // 던전 물건 값: 그날 다루는 가장 비싼 값의 이만큼까지 (속아서 사도 크게 휘청이지 않게)
    const float MakerChance = 0.6f;             // 팔러 온 검이 장인의 이름이 새겨진 검일 확률
    const float ClaimChance = 0.6f;             // 그 손님이 장인의 물건이라고 말하며 비싸게 부를 확률 (나머지는 모르고 보통 값에 팖)
    const float ClaimFake = 0.45f, QuietFake = 0.25f;
    public const float MakerMul = 1.5f;         // 장인의 검 시세
    static readonly int[] MakerDays = { 4, 8, 13, 19 }; // 장인이 이름을 떨치기 시작하는 날

    [System.Serializable] public class Deed { public int comeDay; public bool sells; public string dungeon, hero, item; }
    [System.Serializable] public class State
    {
        public List<string> makers = new List<string>();
        public List<Deed> deeds = new List<Deed>();
        public List<Deed> heard = new List<Deed>(); // 창밖에서 한 번이라도 들린 던전 소식 (comeDay = 들린 날). 가품을 팔 때 둘러댈 거리 (FakeSale)
        public int day; public List<string> told = new List<string>(); // 오늘 들린 소문
    }

    static readonly string[] Dungeons = { "잿빛 광산", "울음 동굴", "가라앉은 신전", "검은 탑", "서리 무덤", "거미 골짜기", "무너진 요새", "늑대 굴", "해골 성당", "안개 늪" };
    static readonly string[] First = { "발터", "고드릭", "베른", "로데릭", "마르틴", "에드문", "하인츠", "오스발", "콘라드", "루퍼트" };
    static readonly string[] Last = { "그림", "하머", "슈타인", "볼프", "브란트", "켈러", "아이젠", "로스만", "팔켄", "둔" };

    static State S(GameManager gm)
    {
        var s = gm.rumors;
        if (s.makers.Count < MakerDays.Length) // 새 게임이거나 이 기능이 생기기 전 기록
        {
            var a = new List<string>(First); var b = new List<string>(Last);
            while (s.makers.Count < MakerDays.Length) { var f = Take(a); s.makers.Add(f + " " + Take(b)); }
        }
        if (s.day != gm.day) { s.day = gm.day; s.told.Clear(); }
        return s;
    }
    static T Take<T>(List<T> l) { int i = Random.Range(0, l.Count); var x = l[i]; l.RemoveAt(i); return x; }
    static T Any<T>(IList<T> l) => l[Random.Range(0, l.Count)];

    static List<string> Makers(GameManager gm, State s) => s.makers.FindAll(m => gm.day >= MakerDays[s.makers.IndexOf(m)]);
    static string[] Adventurers => System.Array.ConvertAll(CustomerTypes.All.Find(d => d.type == "모험가").names, n => n.Replace("모험가 ", ""));

    // 아침마다: 오래된 소식은 지우고 새 던전 소식을 만듦
    public static void OnMorning(GameManager gm)
    {
        var s = S(gm);
        s.heard.RemoveAll(d => gm.day > d.comeDay + HeardDays);
        s.deeds.RemoveAll(d => gm.day > d.comeDay + (d.sells ? ComeWithin : 1));
        if (!CustomerTypes.BadGoodsOn(gm) || s.deeds.Count >= MaxDeeds || (!Ears && s.deeds.Count > 0 && Random.value >= DeedChance)) return;
        var item = Loot(gm, s, null);
        if (item == null) return;
        s.deeds.Add(new Deed
        {
            comeDay = gm.day + Random.Range(1, 3), sells = Random.value < SellChance, item = item,
            dungeon = Any(System.Array.FindAll(Dungeons, n => !s.deeds.Exists(d => d.dungeon == n))),
            hero = Any(System.Array.FindAll(Adventurers, n => !s.deeds.Exists(d => d.hero == n))),
        });
    }
    // 던전에서 나올 보물
    static string Loot(GameManager gm, State s, string not)
    {
        float max = Mathf.Clamp(CustomerTypes.MaxPrice(gm) * LootPrice, LootMin, LootMax);
        var pool = gm.treasures.FindAll(t => t.group != "훈장" && t.group != ChessShelf.Group && t.sellPrice <= max && t.name != not && !s.deeds.Exists(d => d.item == t.name));
        return pool.Count > 0 ? Any(pool).name : null;
    }

    static string next; // Next가 고른 소문. 말하기 시작하면 Told로 적음 (말할 사람이 없었으면 나중에 다시)
    const string Bad = "가품 소문";
    public static void Told(GameManager gm)
    {
        if (next == Bad) { FakeSale.GossipTold(gm); return; }
        var s = S(gm);
        s.told.Add(next);
        var d = s.deeds.Find(x => x.dungeon == next);
        if (d != null && !s.heard.Exists(x => x.dungeon == d.dungeon && x.hero == d.hero && x.item == d.item)) s.heard.Add(new Deed { comeDay = gm.day, dungeon = d.dungeon, hero = d.hero, item = d.item });
    }

    // 이 물건이 나왔다는 소문의 던전(who면 사람) 이름과, 소문과 다른 이름 둘. 그런 소문이 없었으면 right는 null
    public static void Origins(GameManager gm, string item, string asker, out bool who, out string right, out string[] wrong)
    {
        var s = S(gm);
        var known = s.heard.FindAll(d => d.item == item);
        bool byHero = Random.value < 0.5f && !known.Exists(d => asker.EndsWith(d.hero));
        string Pick(Deed d) => byHero ? d.hero : d.dungeon;
        right = known.Count > 0 ? Pick(Any(known)) : null;
        var others = s.heard.FindAll(d => d.item != item && !known.Exists(k => Pick(k) == Pick(d))).ConvertAll(Pick); // 다른 소문의 이름이 섞이면 더 헷갈림
        var rest = new List<string>(System.Array.FindAll(byHero ? Adventurers : Dungeons, n => !known.Exists(d => Pick(d) == n) && !(byHero && asker.EndsWith(n))));
        var a = others.FindAll(rest.Contains);
        string first = a.Count > 0 && Random.value < 0.6f ? Any(a) : Any(rest);
        rest.RemoveAll(n => n == first);
        wrong = new[] { first, Any(rest) };
        who = byHero;
    }
    // 오늘 아직 안 들린 소문 하나 (없으면 null). 두 줄: 말하는 사람과 대답하는 사람
    public static string[] Next(GameManager gm)
    {
        if (!CustomerTypes.BadGoodsOn(gm)) return null;
        var bad = FakeSale.NextGossip(gm);
        if (bad != null) { next = Bad; return bad; }
        var s = S(gm);
        if (s.told.Count >= PerDay) return null;
        var deeds = s.deeds.FindAll(d => !s.told.Contains(d.dungeon));
        var makers = Makers(gm, s).FindAll(m => !s.told.Contains(m));
        if (deeds.Count == 0 && (makers.Count == 0 || !Ears && s.told.Exists(t => s.makers.Contains(t)))) return null; // 장인 이야기는 하루에 하나
        if (deeds.Count > 0)
        {
            var d = Any(deeds);
            next = d.dungeon;
            string hero = d.hero, place = d.dungeon, item = d.item;
            return Any(new[]
            {
                new[] { $"들었어? {Josa.I(hero)} {Josa.Eul(place)} 깼대!", $"거기서 {Josa.I(item)} 나왔다던데." },
                new[] { $"{place}에서 {Josa.I(item)} 나왔다며?", $"응, {Josa.I(hero)} 끝까지 들어가서 가져왔대." },
                new[] { $"{Josa.I(hero)} 드디어 해냈대. {Josa.Eul(place)} 깼다더라!", $"{Josa.Eul(item)} 들고 나왔다지? 부럽다." },
            });
        }
        var m = Any(makers);
        next = m;
        return Any(new[]
        {
            new[] { $"요즘 검은 {Josa.I(m)} 최고라더군.", "맞아, 칼날에 꼭 제 이름을 새긴다지." },
            new[] { $"{m}의 검 봤어? 날이 정말 곱던데.", "그 대장장이는 칼마다 이름을 새겨 둔대." },
            new[] { "기사님들은 어느 대장장이의 검을 쓰신대?", $"{m}. 칼날에 새긴 이름만 봐도 다들 알아본다던데." },
        });
    }

    // 팔러 온 손님에게 소문과 이어지는 물건을 들려 보냄 (CustomerManager.Spawn, 손님이 다 정해진 뒤). came: 오늘 이미 온 이름인가
    public static void Bring(Customer c, GameManager gm, System.Predicate<string> came)
    {
        if (c.role != CustomerRole.Seller || c.offer == null || c.unaware || !string.IsNullOrEmpty(c.character) || !CustomerTypes.BadGoodsOn(gm)) return;
        if (c.typeName == "모험가" && BringLoot(c, gm, came)) return;
        BringMade(c, gm);
    }

    static bool BringLoot(Customer c, GameManager gm, System.Predicate<string> came)
    {
        var s = S(gm);
        var due = s.deeds.FindAll(x => x.sells && x.comeDay <= gm.day);
        if (due.Count == 0) return false;
        var d = Any(due);
        string hero = d.hero, dungeon = d.dungeon, item = d.item;
        bool fake = Random.value < DeedFake;
        if (fake)
            switch (Random.Range(0, 3)) // 하나만 어긋남
            {
                case 0: hero = Any(System.Array.FindAll(Adventurers, n => n != d.hero && !came("모험가 " + n))); break;
                case 1: dungeon = Any(System.Array.FindAll(Dungeons, n => !s.deeds.Exists(x => x.dungeon == n))); break;
                default: item = Loot(gm, s, d.item) ?? item; if (item == d.item) return false; break;
            }
        if (came("모험가 " + hero)) return false; // 오늘 이미 다녀간 사람이면 다음 날
        var recipe = gm.FindRecipe(ItemType.Treasure, item);
        if (recipe == null) return false;
        s.deeds.Remove(d);
        c.displayName = "모험가 " + hero;
        c.more.RemoveAll(l => !NobleOrders.Promised(l.item));
        Sell(c, new Item(recipe) { fake = fake }, recipe.sellPrice, 0.5f, 0.75f);
        c.tale = c.offer;
        c.pitch = string.Format(Any(new[] { "제가 {0}에서 가져온 {1}. 진짜인지 감정해 보세요!", "{0}, 제가 깼어요! 거기서 나온 {1}. 한번 봐 주세요." }), dungeon, item + Josa.Pick(item, "이에요", "예요"));
        return true;
    }

    // 장인의 이름이 새겨진 검
    static void BringMade(Customer c, GameManager gm)
    {
        if (gm.day < WeaponsFromDay || Random.value >= MakerChance) return;
        int max = CustomerTypes.MaxPrice(gm), look = -1;
        bool Fits(Item i) => i.recipe.type == ItemType.Weapon && i.level == 0 && i.recipe.sellPrice * MakerMul <= max && (look = WeaponLooks.EngravableLook(i.recipe.name)) >= 0;
        if (!Fits(c.offer)) // 첫 물건이 아니면 더 가져온 것 가운데서 찾아 첫 물건과 자리를 바꿈
        {
            var l = c.more.Find(m => Fits(m.item));
            if (l == null) return;
            var (item, ask, min) = (l.item, l.ask, l.min);
            l.item = c.offer; l.ask = c.askPrice; l.min = c.minPrice;
            c.offer = item; c.askPrice = ask; c.minPrice = min;
        }
        var r = c.offer.recipe;
        var s = S(gm);
        bool claim = Random.value < ClaimChance, fake = Random.value < (claim ? ClaimFake : QuietFake);
        string name = Any(Makers(gm, s));
        Sell(c, new Item(r) { look = look, fake = fake, stolen = c.offer.stolen && !fake, maker = fake ? Forge(name, s.makers) : name, qualityHidden = true, ownerKnows = claim },
            r.sellPrice * (claim ? MakerMul : 1), c.askLo, c.askHi);
        c.remark = "";
        if (claim) c.pitch = string.Format(c.typeName switch
        {
            "도적" => "이름난 장인의 {0}야. 칼날에 이름도 있다고.",
            "귀족" => "이름난 장인의 {0}일세. 칼날에 새긴 이름을 보게.",
            "기사" => "이름난 장인이 만든 {0}입니다. 칼날에 새긴 이름을 보십시오.",
            _ => "이름난 장인이 만든 {0}예요. 칼날에 새긴 이름을 보세요!",
        }, r.name).Replace("검예요", "검이에요").Replace("검야", "검이야");
    }

    static void Sell(Customer c, Item item, float worth, float lo, float hi)
    {
        c.offer = item;
        c.askPrice = Mathf.Max(1, Mathf.RoundToInt(worth * Random.Range(lo, hi)));
        c.minPrice = Mathf.Max(1, Mathf.RoundToInt(c.askPrice * Random.Range(c.minLo, c.minHi)));
    }

    // 돌려보냈을 때 하는 말: 판단이 맞았는지는 이때 짐작할 수 있음. 해당 없으면 null
    public static string Refused(Customer c)
    {
        if (c.tale == null || c.tale.appraised || !c.lots.Exists(l => l.item == c.tale)) return null;
        return c.tale.fake ? "쳇... 눈치가 빠르시네요" : "진짜인데... 다른 가게에 가 볼게요";
    }

    // 가짜 이름: 철자를 한 군데 살짝 바꾸거나, 다른 장인과 성을 섞음
    const float MixChance = 0.3f;
    static readonly int[][] Vowels = { new[] { 0, 4 }, new[] { 8, 13 }, new[] { 1, 5 }, new[] { 18, 20 } };       // ㅏㅓ ㅗㅜ ㅐㅔ ㅡㅣ
    static readonly int[][] Finals = { new[] { 16, 4 }, new[] { 8, 4 }, new[] { 21, 4 }, new[] { 1, 17 }, new[] { 7, 19 } }; // ㅁㄴ ㄹㄴ ㅇㄴ ㄱㅂ ㄷㅅ
    public static string Forge(string name, List<string> real)
    {
        var part = name.Split(' ');
        if (Random.value < MixChance)
        {
            var other = real.FindAll(m => m != name);
            if (other.Count > 0) return part[0] + " " + Any(other).Split(' ')[1];
        }
        var ways = new List<string>();
        for (int i = 0; i < name.Length; i++)
        {
            int k = name[i] - 0xAC00;
            if (k < 0 || k >= 11172) continue;
            int head = k / 588, mid = k % 588 / 28, end = k % 28;
            foreach (var v in Vowels) if (mid == v[0] || mid == v[1]) ways.Add(Swap(name, i, head, mid == v[0] ? v[1] : v[0], end));
            foreach (var f in Finals) if (end == f[0] || end == f[1]) ways.Add(Swap(name, i, head, mid, end == f[0] ? f[1] : f[0]));
        }
        ways.RemoveAll(real.Contains);
        return ways.Count > 0 ? Any(ways) : part[0];
    }
    static string Swap(string s, int i, int head, int mid, int end) => s.Substring(0, i) + (char)(0xAC00 + head * 588 + mid * 28 + end) + s.Substring(i + 1);
}
