using System.Collections.Generic;
using UnityEngine;

// 무기 진화: 강화 +3 · +6 · +9에 닿으면 촉매 아이템을 넣어 다른 무기로 진화해야 더 강화할 수 있음
// - 촉매가 계열을 정함: 마법북·스크롤(속성), 몬스터 전리품(몬스터 분류), 보물(장식), 유통 금지 물건(저주) → 16계열
// - 1차(+3): 기본 무기 → 계열 무기 (예: 검 + 화염 마법북 → 화염검)
// - 2차(+6): 같은 계열 → 상위 무기(업화검), 다른 계열 → 혼합 무기(얼어붙은 화염검)
// - 3차(+9): 촉매 계열의 전설 무기. 처음부터 끝까지 한 계열이면 '순혈' (더 비쌈)
// - 변이: 진화에 성공해도 아주 가끔 촉매와 상관없는 변이 무기가 됨 (완성형, +10까지 강화 가능)
// - 전부 운: 성공 확률은 단계가 오를수록 낮고, 촉매 등급이 높으면 조금 오름. 무조건 성공은 없음
// - 실패: 촉매는 사라짐. 2차부터는 단계 하락, 3차는 무기가 부서질 수도 있음
public static class WeaponEvolution
{
    public const int StageEvery = 3;   // 진화가 필요한 강화 단계 간격 (+3, +6, +9)
    public const int FinalStage = 3;   // 3차 진화(또는 변이)가 끝
    public const int Minutes = 10;     // 진화 시도 1번에 드는 시간

    public class Family
    {
        public string name, adj;  // 계열 이름, 혼합 무기에 붙는 꾸밈말
        public Color color;
        public float value;       // 값 배율
        public string[][] names;  // [무기 0 검, 1 활, 2 창][1차, 2차, 3차]
        public bool contraband;   // 저주 계열: 유통 금지 (암시장에서만)
    }

    static readonly string[] Bases = { "검", "활", "창" };

    public static readonly Family[] Families =
    {
        F("화염", "불타는", new Color(0.95f, 0.35f, 0.15f), 1.0f,
          new[] { "화염검", "업화검", "불사조의 검" }, new[] { "화염궁", "업화궁", "태양을 쏜 활" }, new[] { "화염창", "업화창", "화산의 창" }),
        F("얼음", "얼어붙은", new Color(0.5f, 0.85f, 1f), 1.0f,
          new[] { "서리검", "빙결검", "영겁의 빙검" }, new[] { "서리궁", "빙결궁", "겨울 여왕의 활" }, new[] { "서리창", "빙결창", "만년설의 창" }),
        F("번개", "번개 깃든", new Color(1f, 0.9f, 0.3f), 1.0f,
          new[] { "뇌전검", "천둥검", "벼락신의 검" }, new[] { "뇌전궁", "천둥궁", "폭풍을 부른 활" }, new[] { "뇌전창", "천둥창", "뇌신의 창" }),
        F("치유", "축복받은", new Color(0.55f, 1f, 0.6f), 1.1f,
          new[] { "축복검", "성검", "빛의 성검" }, new[] { "축복궁", "성궁", "새벽의 활" }, new[] { "축복창", "성창", "순교자의 창" }),
        F("야수", "야성의", new Color(0.6f, 0.4f, 0.2f), 0.9f,
          new[] { "송곳니 검", "맹수의 검", "짐승왕의 검" }, new[] { "힘줄 활", "사냥꾼의 활", "대사냥의 활" }, new[] { "엄니 창", "맹수의 창", "짐승왕의 창" }),
        F("하늘", "바람 깃든", new Color(0.75f, 0.9f, 1f), 1.0f,
          new[] { "깃털 검", "질풍검", "하늘 군주의 검" }, new[] { "깃털 활", "질풍궁", "구름을 꿰뚫은 활" }, new[] { "깃털 창", "질풍창", "천공의 창" }),
        F("파충류·용", "용의 피가 흐르는", new Color(0.2f, 0.6f, 0.3f), 1.3f,
          new[] { "용비늘 검", "용아검", "용왕의 검" }, new[] { "용힘줄 활", "용아궁", "용 사냥꾼의 활" }, new[] { "용비늘 창", "용아창", "용살자의 창" }),
        F("물·바다", "물결치는", new Color(0.2f, 0.45f, 0.9f), 1.0f,
          new[] { "파도 검", "해일검", "심해 왕의 검" }, new[] { "산호 활", "해일궁", "인어 여왕의 활" }, new[] { "작살 창", "해일창", "해신의 삼지창" }),
        F("식물·구조물", "덩굴 감긴", new Color(0.35f, 0.7f, 0.25f), 0.9f,
          new[] { "가시덩굴 검", "세계수 가지 검", "숲의 수호검" }, new[] { "덩굴 활", "세계수 활", "숲 정령왕의 활" }, new[] { "가시 창", "세계수 창", "대지의 창" }),
        F("인간형·거인", "거대한", new Color(0.55f, 0.5f, 0.45f), 1.0f,
          new[] { "무쇠 대검", "거인 파쇄검", "티탄의 검" }, new[] { "강철 장궁", "공성 장궁", "티탄의 활" }, new[] { "무쇠 장창", "성벽 파쇄창", "티탄의 창" }),
        F("벌레·갑각", "맹독 묻은", new Color(0.6f, 0.8f, 0.2f), 0.95f,
          new[] { "독침 검", "맹독검", "여왕벌의 검" }, new[] { "독침 활", "맹독궁", "독전갈 왕의 활" }, new[] { "독침 창", "맹독창", "역병 군주의 창" }),
        F("언데드", "망령 들린", new Color(0.8f, 0.8f, 0.7f), 1.0f,
          new[] { "뼈 검", "망령검", "명계의 검" }, new[] { "뼈 활", "망령궁", "죽음 사냥꾼의 활" }, new[] { "뼈 창", "망령창", "명왕의 창" }),
        F("요정·정령", "정령 깃든", new Color(0.85f, 0.6f, 1f), 1.15f,
          new[] { "요정의 검", "정령검", "정령왕의 검" }, new[] { "요정의 활", "정령궁", "달빛 정령의 활" }, new[] { "요정의 창", "정령창", "정령왕의 창" }),
        F("악마·요괴", "마기 서린", new Color(0.5f, 0.1f, 0.4f), 1.2f,
          new[] { "마검", "흑마검", "마왕의 검" }, new[] { "마궁", "흑마궁", "마왕의 활" }, new[] { "마창", "흑마창", "마왕의 창" }),
        F("장식", "보석 박힌", new Color(1f, 0.8f, 0.25f), 1.4f,
          new[] { "황금 의장검", "보석 의장검", "왕관의 검" }, new[] { "황금 의장궁", "보석 의장궁", "왕실 사냥 활" }, new[] { "황금 의장창", "보석 의장창", "근위대장의 창" }),
        F("저주", "저주 서린", new Color(0.35f, 0.05f, 0.1f), 1.8f,
          new[] { "저주받은 검", "피를 마시는 검", "파멸의 검" }, new[] { "저주받은 활", "피를 마시는 활", "파멸의 활" }, new[] { "저주받은 창", "피를 마시는 창", "파멸의 창" }, true),
    };

    // 변이 무기 (무기 종류별 5개)
    static readonly string[][] Mutants =
    {
        new[] { "울부짖는 검", "시간을 벤 검", "별똥별 검", "거울 검", "노래하는 검" },
        new[] { "그림자 활", "무지개 활", "운명을 쏜 활", "유령 활", "꿈꾸는 활" },
        new[] { "혜성 창", "공허의 창", "황혼의 창", "용암 수정 창", "웃는 창" },
    };

    // 기본 시세에 곱하는 배율
    const float S1 = 1.5f, S2 = 2.5f, Mix = 2.3f, Combo = 3f, S3 = 4f, Pure3 = 5f, Signature = 6f, Mutant = 3.5f;
    public const int MutationChance = 4;   // 진화 성공 중 변이 확률(%)
    public const int GreatChance = 10;     // 진화 성공 중 대성공(+1단계 덤) 확률(%)
    public const int TraitChance = 40;     // 진화 성공하면 특성이 붙을(바뀔) 확률(%)
    public const int OmenBonus = 10;       // 그날 길한 계열 +10%, 흉한 계열 -10%

    // 특수 조합: 2차 진화에서 이 두 계열이 만나면 이름 붙은 조합 무기 (순서 상관없음). 이름 뿌리 + 검·궁·창
    static readonly (string a, string b, string root)[] Combos =
    {
        ("화염", "얼음", "증기"), ("화염", "번개", "뇌화"), ("얼음", "번개", "빙뢰"),
        ("화염", "파충류·용", "용염"), ("얼음", "물·바다", "빙해"), ("번개", "하늘", "천뢰"),
        ("번개", "물·바다", "해뢰"), ("치유", "언데드", "진혼"), ("치유", "악마·요괴", "퇴마"),
        ("치유", "요정·정령", "성령"), ("화염", "식물·구조물", "들불"), ("화염", "악마·요괴", "지옥불"),
        ("벌레·갑각", "식물·구조물", "독초"), ("야수", "벌레·갑각", "독아"), ("야수", "하늘", "그리핀"),
        ("파충류·용", "하늘", "비룡"), ("인간형·거인", "파충류·용", "거룡"), ("인간형·거인", "장식", "제왕"),
        ("요정·정령", "장식", "별빛"), ("요정·정령", "식물·구조물", "신록"), ("언데드", "악마·요괴", "명마"),
        ("저주", "언데드", "사령"), ("저주", "악마·요괴", "타락"), ("저주", "치유", "배교"),
    };
    static readonly string[] ComboNoun = { "검", "궁", "창" };

    // 전설 고유 무기: 3차 진화에 전설 전리품을 넣으면 그 몬스터의 이름이 붙은 무기 (57마리 × 3)
    static readonly string[] SignatureNoun = { "비검", "비궁", "비창" };

    // 안내서(EvolutionGuide)에서 보여 줄 목록
    public static (string a, string b, string root)[] ComboList => Combos;
    public static string ComboName(string root, int baseIndex) => root + ComboNoun[baseIndex];
    public static string[] MutantNames(int baseIndex) => Mutants[baseIndex];
    public static readonly string[] BaseNames = Bases;
    public static readonly int[] BaseChanceTable = { 0, 60, 45, 30 };

    // 도감 분류 이름
    public static string Category(ItemRecipe r)
    {
        var i = InfoOf(r);
        if (i == null) return "";
        if (i.mutant) return "변이";
        if (i.signature) return "전설 고유";
        if (i.stage == 1) return "1차";
        if (i.stage == 2) return i.combo ? "특수 조합" : i.pure ? "2차 상위" : "혼합";
        return i.pure ? "순혈" : "3차 전설";
    }
    public static readonly string[] Categories = { "1차", "2차 상위", "혼합", "특수 조합", "3차 전설", "순혈", "전설 고유", "변이" };

    public static string ComboRoot(Family x, Family y)
    {
        foreach (var c in Combos)
            if ((c.a == x.name && c.b == y.name) || (c.a == y.name && c.b == x.name)) return c.root;
        return null;
    }

    // 몬스터 이름에서 괄호 설명을 뺌 ("카론 (망자의 뱃사공)" → "카론")
    static string Short(string monster) { int i = monster.IndexOf(" ("); return i < 0 ? monster : monster.Substring(0, i); }

    // ── 무작위 특성: 진화에 성공하면 가끔 붙음 (이미 있으면 바뀜, 더 나빠질 수도 있음) ──
    public class Trait
    {
        public string name, desc;
        public int weight;          // 뽑힐 비중
        public float value = 1;     // 시세 배율
        public int strike;          // 강화 성공률 +%p
        public float destroy = 1;   // 강화 실패 시 파괴 확률 배율
        public int evolve;          // 진화 성공률 +%p
        public float mutate = 1;    // 변이 확률 배율
    }

    public static readonly Trait[] Traits =
    {
        new Trait { name = "날카로운", desc = "시세 +15%", weight = 20, value = 1.15f },
        new Trait { name = "가벼운", desc = "시세 +10% · 강화 +3%", weight = 18, value = 1.1f, strike = 3 },
        new Trait { name = "튼튼한", desc = "강화 실패 시 파괴 확률 절반", weight = 15, destroy = 0.5f },
        new Trait { name = "행운의", desc = "강화 +6% · 진화 +6%", weight = 12, strike = 6, evolve = 6 },
        new Trait { name = "화려한", desc = "시세 +30%", weight = 10, value = 1.3f },
        new Trait { name = "축복받은", desc = "진화 +12%", weight = 8, evolve = 12 },
        new Trait { name = "불안정한", desc = "강화 +12% · 파괴 확률 2배", weight = 10, strike = 12, destroy = 2f },
        new Trait { name = "금 간", desc = "시세 -20% · 파괴 확률 1.5배", weight = 12, value = 0.8f, destroy = 1.5f },
        new Trait { name = "녹슨", desc = "시세 -30%", weight = 8, value = 0.7f },
        new Trait { name = "불길한", desc = "시세 -10% · 변이 확률 3배", weight = 6, value = 0.9f, mutate = 3f },
        new Trait { name = "명장의", desc = "시세 +60%", weight = 3, value = 1.6f },
        new Trait { name = "전설적인", desc = "시세 +100% · 강화 +5%", weight = 1, value = 2f, strike = 5 },
    };

    public static Trait TraitOf(Item it) =>
        it == null || string.IsNullOrEmpty(it.trait) ? null : System.Array.Find(Traits, t => t.name == it.trait);
    public static float TraitValue(Item it) { var t = TraitOf(it); return t == null ? 1f : t.value; }

    public static Trait RollTrait()
    {
        int total = 0;
        foreach (var t in Traits) total += t.weight;
        int r = Random.Range(0, total);
        foreach (var t in Traits) { if (r < t.weight) return t; r -= t.weight; }
        return Traits[0];
    }

    // ── 그날의 길흉: 날마다 한 계열은 길(+10%), 한 계열은 흉(-10%) ──
    public static Family LuckyToday(int day) => Families[(int)((uint)day * 2654435761u % (uint)Families.Length)];
    public static Family UnluckyToday(int day)
    {
        int i = (int)(((uint)day * 40503u + 7u) % (uint)Families.Length);
        if (Families[i] == LuckyToday(day)) i = (i + 5) % Families.Length;
        return Families[i];
    }

    // ── 진화 도감: 한 번이라도 만들어 본 진화 무기 ──
    public static void Discover(GameManager gm, ItemRecipe r) { if (!gm.evolveSeen.Contains(r.name)) gm.evolveSeen.Add(r.name); }

    static Family F(string n, string adj, Color c, float v, string[] sword, string[] bow, string[] spear, bool contraband = false) =>
        new Family { name = n, adj = adj, color = c, value = v, names = new[] { sword, bow, spear }, contraband = contraband };

    // ── 진화 무기 설계도 (처음 쓸 때 한 번에 전부 만듦: 저장 기록이 이름으로 찾을 수 있게) ──
    static List<ItemRecipe> all;
    static Dictionary<string, ItemRecipe> byName;
    static Dictionary<ItemRecipe, Info> info;

    // 진화 무기가 어디서 왔나
    public class Info { public int baseIndex; public int stage; public Family family; public Family first; public bool pure, mutant, combo, signature; }

    public static List<ItemRecipe> All { get { Build(); return all; } }

    public static ItemRecipe Find(string name) { Build(); return byName.TryGetValue(name, out var r) ? r : null; }

    static void Build()
    {
        if (all != null) return;
        var gm = GameManager.Instance;
        all = new List<ItemRecipe>();
        byName = new Dictionary<string, ItemRecipe>();
        info = new Dictionary<ItemRecipe, Info>();
        for (int b = 0; b < Bases.Length; b++)
        {
            var baseR = gm.weapons.Find(w => w.name == Bases[b]);
            foreach (var f in Families)
            {
                Add(baseR, f.names[b][0], f, S1, new Info { baseIndex = b, stage = 1, family = f, first = f, pure = true });
                Add(baseR, f.names[b][1], f, S2, new Info { baseIndex = b, stage = 2, family = f, first = f, pure = true });
                Add(baseR, f.names[b][2], f, S3, new Info { baseIndex = b, stage = 3, family = f, first = f, pure = false });
                Add(baseR, "순혈 " + f.names[b][2], f, Pure3, new Info { baseIndex = b, stage = 3, family = f, first = f, pure = true });
                foreach (var g in Families) // 혼합: f로 1차 진화한 무기에 g를 넣음 (특수 조합은 아래에서 따로)
                    if (g != f && ComboRoot(f, g) == null)
                        Add(baseR, $"{g.adj} {f.names[b][0]}", g, Mix * (f.value + g.value) / 2 / g.value,
                            new Info { baseIndex = b, stage = 2, family = g, first = f, pure = false }, f.contraband);
            }
            foreach (var c in Combos) // 특수 조합 무기
            {
                Family fa = System.Array.Find(Families, x => x.name == c.a), fb = System.Array.Find(Families, x => x.name == c.b);
                Add(baseR, c.root + ComboNoun[b], fb, Combo * (fa.value + fb.value) / 2 / fb.value,
                    new Info { baseIndex = b, stage = 2, family = fb, first = fa, combo = true }, fa.contraband);
            }
            foreach (var (loot, monster, kind) in MonsterLootData.Tiers[4]) // 전설 고유 무기
            {
                string name = $"{Short(monster)}의 {SignatureNoun[b]}";
                if (byName.ContainsKey(name)) continue;
                var fam = System.Array.Find(Families, x => x.name == kind);
                Add(baseR, name, fam, Signature, new Info { baseIndex = b, stage = 3, family = fam, first = fam, signature = true });
            }
            foreach (var m in Mutants[b])
                Add(baseR, m, null, Mutant, new Info { baseIndex = b, stage = FinalStage, mutant = true });
        }
    }

    static void Add(ItemRecipe baseR, string name, Family f, float mul, Info inf, bool alsoContraband = false)
    {
        float v = f != null ? f.value : 1.3f;
        Color c = f != null ? Color.Lerp(baseR.color, f.color, 0.55f + inf.stage * 0.1f)
                            : Color.HSVToRGB(Mathf.Abs(name.GetHashCode() % 1000) / 1000f, 0.6f, 1f);
        var r = new ItemRecipe
        {
            name = name, type = ItemType.Weapon, group = f != null ? f.name : "변이", tier = inf.stage,
            sellPrice = Mathf.Max(1, Mathf.RoundToInt(baseR.sellPrice * mul * v)),
            shape = baseR.shape, color = c, modelScale = baseR.modelScale * (1f + inf.stage * 0.08f), modelRotation = baseR.modelRotation,
            size = baseR.Size, contraband = (f != null && f.contraband) || alsoContraband,
        };
        all.Add(r);
        byName[name] = r;
        info[r] = inf;
    }

    public static Info InfoOf(ItemRecipe r) { Build(); return info.TryGetValue(r, out var i) ? i : null; }

    // 무기의 진화 단계 (기본 무기 0)
    public static int StageOf(ItemRecipe r) { var i = InfoOf(r); return i == null ? 0 : i.stage; }

    // 무기 종류 이름 (검·활·창). 진화해도 검은 검
    public static string BaseName(ItemRecipe r)
    {
        if (r.type != ItemType.Weapon) return r.name;
        var i = InfoOf(r);
        return i == null ? r.name : Bases[i.baseIndex];
    }

    // 진화가 필요한가: +3에서 1차, +6에서 2차, +9에서 3차를 안 했으면 더 강화 못 함
    public static bool NeedsEvolution(Item w) =>
        w != null && w.recipe.type == ItemType.Weapon && StageOf(w.recipe) < FinalStage && StageOf(w.recipe) < w.level / StageEvery;

    // ── 촉매 ──
    // 아이템이 어느 계열 촉매인지 (아니면 null)
    static Dictionary<string, string> lootKind;
    public static Family FamilyOf(Item it)
    {
        if (it == null) return null;
        var r = it.recipe;
        switch (r.type)
        {
            case ItemType.Book:
            case ItemType.Scroll: return Find(r.group, true);
            case ItemType.Treasure: return Find("장식", true);
            case ItemType.Loot:
                if (r.contraband) return Find("저주", true);
                if (lootKind == null)
                {
                    lootKind = new Dictionary<string, string>();
                    foreach (var tier in MonsterLootData.Tiers) foreach (var (loot, _, kind) in tier) lootKind[loot] = kind;
                }
                return lootKind.TryGetValue(r.name, out var k) ? Find(k, true) : null;
        }
        return null;
    }

    static Family Find(string family, bool _) => System.Array.Find(Families, f => f.name == family);

    // 촉매 등급 보너스(%): 높은 등급일수록 조금 잘 붙음. 스크롤은 약해서 깎임
    public static int CatalystBonus(Item c)
    {
        var r = c.recipe;
        switch (r.type)
        {
            case ItemType.Book: return r.tier * 12;          // 0 · 12 · 24
            case ItemType.Scroll: return -20;
            case ItemType.Treasure: return r.tier * 10;      // 0 · 10 · 20
            case ItemType.Loot: return r.tier * 7 + (r.contraband ? 5 : 0); // 0 ~ 28
        }
        return 0;
    }

    static readonly int[] BaseChance = { 0, 60, 45, 30 }; // 1차 · 2차 · 3차

    // 진화 성공률: 단계 기본값 + 촉매 등급 + 무기 특성 + 그날의 길흉 (5~90%)
    public static int Chance(Item weapon, Item catalyst)
    {
        int next = StageOf(weapon.recipe) + 1;
        int c = BaseChance[next] + CatalystBonus(catalyst) + OmenOf(catalyst);
        var t = TraitOf(weapon);
        if (t != null) c += t.evolve;
        c += Achievements.EvolveBonus; // 도감 보상
        return Mathf.Clamp(c, 5, 90);
    }

    // 그날의 길흉 보정 (+10 / -10 / 0)
    public static int OmenOf(Item catalyst)
    {
        var f = FamilyOf(catalyst);
        int day = GameManager.Instance.day;
        return f == LuckyToday(day) ? OmenBonus : f == UnluckyToday(day) ? -OmenBonus : 0;
    }

    // 진화 성공 중 변이 확률 (불길한 특성이면 3배)
    public static int MutateChance(Item weapon)
    {
        var t = TraitOf(weapon);
        return Mathf.RoundToInt(MutationChance * (t != null ? t.mutate : 1f));
    }

    // 실패했을 때: 2차부터 단계 하락 30%, 3차는 파괴 15% (튼튼한·금 간 등 특성 반영)
    public static int DropOnFail(Item weapon) => StageOf(weapon.recipe) + 1 >= 2 ? 30 : 0;
    public static int DestroyOnFail(Item weapon)
    {
        if (StageOf(weapon.recipe) + 1 < 3) return 0;
        var t = TraitOf(weapon);
        return Mathf.Min(100, Mathf.RoundToInt(15 * (t != null ? t.destroy : 1f)));
    }

    // 진화하면 무엇이 되나 (변이 제외)
    // 1차: 계열 무기 / 2차: 같은 계열 → 상위, 특수 조합 → 조합 무기, 그 밖 → 혼합 무기
    // 3차: 전설 전리품 → 그 몬스터의 고유 무기, 한 계열로만 키웠으면 순혈, 아니면 촉매 계열의 전설 무기
    public static ItemRecipe Result(Item weapon, Item catalyst)
    {
        var f = FamilyOf(catalyst);
        var cur = InfoOf(weapon.recipe);
        int b = cur != null ? cur.baseIndex : System.Array.IndexOf(Bases, weapon.recipe.name);
        if (b < 0 || f == null) return null;
        int next = (cur == null ? 0 : cur.stage) + 1;
        switch (next)
        {
            case 1: return Find(f.names[b][0]);
            case 2:
                if (cur.family == f) return Find(f.names[b][1]);
                var root = ComboRoot(cur.family, f);
                return root != null ? Find(root + ComboNoun[b]) : Find($"{f.adj} {cur.family.names[b][0]}");
            case 3:
                if (catalyst.recipe.type == ItemType.Loot && catalyst.recipe.tier == 4)
                {
                    var sig = Find($"{Short(catalyst.recipe.group)}의 {SignatureNoun[b]}");
                    if (sig != null) return sig;
                }
                return Find((cur.pure && cur.family == f ? "순혈 " : "") + f.names[b][2]);
        }
        return null;
    }

    public static ItemRecipe RandomMutant(Item weapon)
    {
        Build();
        var cur = InfoOf(weapon.recipe);
        int b = cur != null ? cur.baseIndex : System.Array.IndexOf(Bases, weapon.recipe.name);
        var m = Mutants[Mathf.Max(0, b)];
        return Find(m[Random.Range(0, m.Length)]);
    }
}
