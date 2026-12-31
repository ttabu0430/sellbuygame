using System.Collections.Generic;
using UnityEngine;

// 무기 9종류의 생김새(모두 81가지)와 좋음·나쁨 흔적 표
//  - 생김새: Item.look = 그 종류 목록의 번호. 저장 기록이 번호를 쓰므로 새 모양은 맨 뒤에 추가
//  - 흔적: 좋거나 나쁜 무기는 그 흔적 모델이 있는 생김새 중에서 나옴 (Item.mark = 흔적 이름, Item.markSeed = 자리). 보통 무기는 81가지 모두
//  - 모델은 Resources/Items/<종류>_<모양>, 흔적은 Resources/Items/Marks/<종류>_<모양><흔적> (메뉴 Game2 > 무기 프리팹 다시 만들기)
//  - 흔적 모델을 새로 만들면 Traces에 넣을 것
public static class WeaponLooks
{
    static readonly Dictionary<string, (string file, string[] looks)> Kinds = new()
    {
        ["단검"] = ("Dagger", new[] { "Rondel", "Stiletto", "Baselard", "Cinquedea", "Parrying", "Breaker", "Seax", "Hunting", "Fang", "Serpent", "Crystal", "Jewel" }),
        ["숏소드"] = ("ShortSword", new[] { "Gladius", "Knight", "Katzbalger", "Falchion", "Messer", "Norse", "Leaf", "Sawback", "Cutlass", "Winged" }),
        ["롱소드"] = ("LongSword", new[] { "Cross", "Fishtail", "SideRing", "Rune", "Lion" }),
        ["양손검"] = ("GreatSword", new[] { "Claymore", "Zweihander", "Flamberge", "Executioner", "Giant" }),
        ["레이피어"] = ("Rapier", new[] { "Swept", "Rose", "Thorn", "Feather", "Moon", "Swan", "Dragon", "Paladin", "Royal", "Blackknight" }),
        ["활"] = ("Bow", new[] { "Long", "Recurve", "Horn", "Antler", "Bone", "Iron", "Dragon", "Royal", "Paladin", "Blackknight" }),
        ["석궁"] = ("Crossbow", new[] { "Stirrup", "Windlass", "Double", "Siege", "Dragon", "Royal", "Paladin", "Blackknight", "Gear" }),
        ["방패"] = ("Shield", new[] { "Round", "Buckler", "Heater", "Kite", "Scale", "Lion", "Castle", "Crown", "Tournament", "Spiked" }),
        ["화살통"] = ("Quiver", new[] { "Leather", "Hip", "Fur", "Box", "BoltCase", "Horn", "Twin", "Dragon", "Royal", "Blackknight" }),
    };

    // 생김새마다 가진 흔적 (좋음, 나쁨). 81가지 모두 양쪽 다 있음. Good·Bad는 새겨진 표식
    static readonly Dictionary<string, (string good, string bad)> Traces = new()
    {
        ["Dagger_Rondel"] = ("Damask", "Rust Chip"), ["Dagger_Stiletto"] = ("Temper", "Rust Chip"), ["Dagger_Baselard"] = ("Damask", "Rust Worm Split"),
        ["Dagger_Cinquedea"] = ("Inlay", "Crack Gilt"), ["Dagger_Parrying"] = ("Wrap", "Rust Chip"), ["Dagger_Breaker"] = ("Inlay", "Crack"),
        ["Dagger_Seax"] = ("Damask", "Rust Chip"), ["Dagger_Hunting"] = ("Damask", "Rust Chip"), ["Dagger_Fang"] = ("Wrap", "Crack Tear"),
        ["Dagger_Serpent"] = ("Inlay", "Gilt"), ["Dagger_Crystal"] = ("Inlay", "Crack"), ["Dagger_Jewel"] = ("Temper", "Gem"),
        ["ShortSword_Gladius"] = ("Damask", "Rust Chip"), ["ShortSword_Knight"] = ("Good", "Bad Rust Crack"), ["ShortSword_Katzbalger"] = ("Wrap", "Rust Chip Gilt"),
        ["ShortSword_Falchion"] = ("Wrap", "Chip Solder"), ["ShortSword_Messer"] = ("Grain", "Rust Chip Worm"), ["ShortSword_Norse"] = ("Inlay", "Rust Chip"),
        ["ShortSword_Leaf"] = ("Tally", "Crack"), ["ShortSword_Sawback"] = ("Temper", "Rust Chip"), ["ShortSword_Cutlass"] = ("Wrap", "Chip Peel"),
        ["ShortSword_Winged"] = ("Temper", "Chip Gem"),
        ["LongSword_Cross"] = ("Wrap Good", "Bad Rust Tear"), ["LongSword_Fishtail"] = ("Damask", "Chip Gilt"), ["LongSword_SideRing"] = ("Temper", "Solder"),
        ["LongSword_Rune"] = ("Temper", "Rust Chip Gem"), ["LongSword_Lion"] = ("Good", "Bad Rust Gilt"),
        ["GreatSword_Claymore"] = ("Inlay Wrap", "Chip Tear"), ["GreatSword_Zweihander"] = ("Temper", "Solder"), ["GreatSword_Flamberge"] = ("Wrap", "Rust Gilt"),
        ["GreatSword_Executioner"] = ("Damask", "Rust Chip"), ["GreatSword_Giant"] = ("Plate", "Rust Crack"),
        ["Rapier_Swept"] = ("Temper", "Chip"), ["Rapier_Rose"] = ("Temper", "Chip Peel"), ["Rapier_Thorn"] = ("Wrap", "Chip Gem"),
        ["Rapier_Feather"] = ("Wrap", "Fletch"), ["Rapier_Moon"] = ("Temper", "Chip Gilt"), ["Rapier_Swan"] = ("Wrap", "Crack"),
        ["Rapier_Dragon"] = ("Wrap", "Tear"), ["Rapier_Paladin"] = ("Temper", "Chip Peel"), ["Rapier_Royal"] = ("Temper", "Gilt"),
        ["Rapier_Blackknight"] = ("Temper", "Chip Gem"),
        ["Bow_Long"] = ("Grain Plate", "Split String"), ["Bow_Recurve"] = ("Plate", "String"), ["Bow_Horn"] = ("Wrap", "String"),
        ["Bow_Antler"] = ("Wrap", "Split String"), ["Bow_Bone"] = ("Wrap", "Crack String"), ["Bow_Iron"] = ("Wrap", "Gem String"),
        ["Bow_Dragon"] = ("Wrap", "Gem String"), ["Bow_Royal"] = ("Wrap", "Gilt String"), ["Bow_Paladin"] = ("Wrap", "Gem String"),
        ["Bow_Blackknight"] = ("Wrap", "Gem String"),
        ["Crossbow_Stirrup"] = ("Good", "Bad Rust"), ["Crossbow_Windlass"] = ("Grain", "Rust Crack"), ["Crossbow_Double"] = ("Grain", "Rust Crack Gilt"),
        ["Crossbow_Siege"] = ("Grain", "Worm"), ["Crossbow_Dragon"] = ("Tally", "Tear"), ["Crossbow_Royal"] = ("Inlay", "Gilt Gem"),
        ["Crossbow_Paladin"] = ("Inlay", "Peel"), ["Crossbow_Blackknight"] = ("Inlay", "Gem"), ["Crossbow_Gear"] = ("Grain", "Rust Crack Worm"),
        ["Shield_Round"] = ("Grain Tally", "Worm Split Peel"), ["Shield_Buckler"] = ("Tally", "Rust Gilt"), ["Shield_Heater"] = ("Tally Good", "Bad Rust Peel"),
        ["Shield_Kite"] = ("Tally", "Rust Peel"), ["Shield_Scale"] = ("Plate", "Gem Peel"), ["Shield_Lion"] = ("Tally", "Gilt"),
        ["Shield_Castle"] = ("Plate", "Crack Peel"), ["Shield_Crown"] = ("Good", "Bad Gilt Gem"), ["Shield_Tournament"] = ("Tally", "Gilt Peel"),
        ["Shield_Spiked"] = ("Inlay", "Gem"),
        ["Quiver_Leather"] = ("Plate", "Tear Fletch"), ["Quiver_Hip"] = ("Plate", "Fletch"), ["Quiver_Fur"] = ("Tally", "Tear Fletch"),
        ["Quiver_Box"] = ("Plate", "Worm Split Fletch"), ["Quiver_BoltCase"] = ("Tally", "Tear Fletch"), ["Quiver_Horn"] = ("Inlay", "Crack Fletch"),
        ["Quiver_Twin"] = ("Inlay", "Tear Fletch"), ["Quiver_Dragon"] = ("Plate", "Gilt Fletch"), ["Quiver_Royal"] = ("Plate", "Gilt Gem Fletch"),
        ["Quiver_Blackknight"] = ("Inlay", "Gem Fletch"),
    };

    // 흔적마다 근거 한 줄
    static readonly Dictionary<string, string> Clues = new()
    {
        ["Damask"] = "날에 강철 물결무늬가 흘러요. 여러 번 접어 두드린 좋은 쇠예요",
        ["Temper"] = "날에 담금질한 빛이 고르게 남아 있어요. 단단하게 잘 벼린 날이에요",
        ["Inlay"] = "금실로 무늬를 새겨 넣었어요. 솜씨 좋은 장인의 물건이에요",
        ["Wrap"] = "손잡이에 새 가죽을 촘촘히 감았어요. 아껴 쓴 물건이에요",
        ["Grain"] = "나뭇결이 곧고 촘촘해요. 오래 말린 좋은 나무예요",
        ["Tally"] = "싸움에서 이길 때마다 새긴 금이 있어요. 여러 싸움을 버틴 물건이에요",
        ["Plate"] = "약한 곳에 쇠판을 덧대 두었어요. 훨씬 튼튼해요",
        ["Rust"] = "쇠에 붉은 녹이 슬었어요",
        ["Chip"] = "날에 이가 빠졌어요",
        ["Crack"] = "쇠에 실금이 갔어요. 세게 치면 부러질 수 있어요",
        ["Solder"] = "땜질한 혹이 있어요. 부러진 걸 이어 붙였어요",
        ["Gilt"] = "금칠이 벗겨져 속이 드러났어요",
        ["Gem"] = "보석이 빠져 빈자리만 남았어요",
        ["Tear"] = "가죽이 해지고 뜯어졌어요",
        ["Worm"] = "나무에 벌레 먹은 구멍이 있어요",
        ["Split"] = "나무가 갈라졌어요",
        ["Peel"] = "칠이 벗겨져 바탕이 드러났어요",
        ["String"] = "시위가 닳아서 올이 풀렸어요",
        ["Fletch"] = "화살 깃이 찢어졌어요",
        // 재질이 달라서 말이 바뀌는 것
        ["Dagger_FangCrack"] = "송곳니 날에 금이 갔어요. 세게 치면 부러질 수 있어요",
        ["Dagger_CrystalCrack"] = "수정 날에 금이 갔어요. 세게 치면 깨질 수 있어요",
        ["ShortSword_LeafCrack"] = "청동 날에 금이 갔어요. 세게 치면 부러질 수 있어요",
        ["Rapier_SwanCrack"] = "백조 날개 장식에 금이 갔어요",
        ["Rapier_DragonTear"] = "날개 장식이 찢어졌어요",
        ["Rapier_FeatherFletch"] = "깃털 장식이 찢어졌어요",
        ["Bow_AntlerSplit"] = "사슴뿔이 갈라졌어요",
        ["Bow_BoneCrack"] = "뼈로 된 활대에 금이 갔어요",
        ["Crossbow_DragonTear"] = "날개 막이 찢어졌어요",
        ["Shield_CastleCrack"] = "돌판에 금이 갔어요. 세게 맞으면 깨질 수 있어요",
        ["Quiver_HornCrack"] = "뿔에 금이 갔어요",
        // 새긴 표식은 무기마다 다름
        ["ShortSword_KnightGood"] = MakerGood, ["ShortSword_KnightBad"] = MakerBad, ["Crossbow_StirrupGood"] = MakerGood, ["Crossbow_StirrupBad"] = MakerBad,
        ["Shield_CrownGood"] = CrownGood, ["Shield_CrownBad"] = CrownBad, ["LongSword_LionGood"] = CrownGood, ["LongSword_LionBad"] = CrownBad,
        ["Shield_HeaterGood"] = FamilyGood, ["Shield_HeaterBad"] = FamilyBad, ["LongSword_CrossGood"] = FamilyGood, ["LongSword_CrossBad"] = FamilyBad,
    };
    const string MakerGood = "이름난 대장장이 '발덴(VALDEN)'의 이름과 망치 표식이 있어요",
                 MakerBad = "대장장이 이름이 'VALDNE'로 잘못 새겨져 있어요. 발덴을 흉내 낸 물건이에요",
                 CrownGood = "왕관과 번호가 새겨져 있어요. 왕국 보물창고에 있던 물건이에요",
                 CrownBad = "왕관 표식의 뾰족한 끝이 하나 모자라요. 보물창고 표식을 흉내 냈어요",
                 FamilyGood = "대대로 물려준 이름이 새겨져 있어요. 오래된 이름일수록 닳았어요",
                 FamilyBad = "물려준 이름 셋이 모두 똑같이 새것이에요. 한꺼번에 새긴 가짜예요";

    public static bool Has(string kind) => Kinds.ContainsKey(kind);
    public static int RandomLook(string kind) => Kinds.TryGetValue(kind, out var k) ? Random.Range(0, k.looks.Length) : 0;

    // 모델 파일 이름 (무기가 아니면 null)
    public static string FileOf(string kind, int look) => Kinds.TryGetValue(kind, out var k) ? $"{k.file}_{k.looks[look >= 0 && look < k.looks.Length ? look : 0]}" : null;

    // quality(1 좋음, -1 나쁨)에 맞는 흔적을 골라 생김새·흔적·자리를 정함. 그런 흔적이 없으면 보통으로 둠
    public static void SetTrace(Item i, int quality)
    {
        i.quality = 0; i.mark = null;
        if (quality == 0 || !Kinds.TryGetValue(i.recipe.name, out var k)) return;
        var pool = new List<(int look, string mark)>();
        for (int n = 0; n < k.looks.Length; n++)
            if (Traces.TryGetValue($"{k.file}_{k.looks[n]}", out var t))
                foreach (var m in (quality > 0 ? t.good : t.bad).Split(' '))
                    if (m != "") pool.Add((n, m));
        if (pool.Count == 0) return;
        (i.look, i.mark) = pool[Random.Range(0, pool.Count)];
        i.quality = quality;
        i.markSeed = Random.Range(1, int.MaxValue);
    }

    // 둘째 날 수업용: marks 가운데 하나가 한눈에 보일 만큼 뚜렷하게 난 나쁜 무기
    public static void SetPlainFlaw(Item i, params string[] marks)
    {
        for (int k = 0; k < 500; k++)
        {
            SetTrace(i, -1);
            if (System.Array.IndexOf(marks, i.mark) >= 0 && WeaponMarks.Degree(i.markSeed) == 0) return;
        }
    }

    public static string Clue(Item i)
    {
        if (i.Made) return "칼날에 이름이 새겨져 있어요. 누구의 이름인지 읽어 보세요";
        if (string.IsNullOrEmpty(i.mark)) return "흔히 보는 평범한 물건이에요";
        if (i.mark == "Gem" && WeaponMarks.Degree(i.markSeed) > 0) return "보석이 깨져서 흠이 났어요"; // 옅은 것은 빈자리가 아니라 흠으로 보임
        if (i.mark == "Plate" && WeaponMarks.Degree(i.markSeed) > 0) return "약한 곳에 쇠판을 덧댄 자국이 있어요. 보기보다 튼튼해요";
        return Clues.TryGetValue(FileOf(i.recipe.name, i.look) + i.mark, out var c) || Clues.TryGetValue(i.mark, out c) ? c : "";
    }

    // ── 칼날에 새긴 장인 이름 (Rumors) ── 이름을 새길 만큼 넓은 날이 있는 검만 (레이피어는 날이 가늘어서 못 읽음). 모델 좌표의 자리와 글자 높이 (칼끝이 +x, 앞면이 +y)
    static readonly Dictionary<string, (float x, float y, float z, float h)> Blades = new()
    {
        ["Dagger_Cinquedea"] = (-0.046f, 0.0322f, 0f, 0.010f), ["Dagger_Breaker"] = (-0.042f, 0.0242f, 0.004f, 0.010f), ["Dagger_Seax"] = (-0.068f, 0.0219f, 0f, 0.010f),
        ["ShortSword_Falchion"] = (-0.098f, 0.0245f, 0f, 0.011f), ["ShortSword_Messer"] = (-0.083f, 0.0201f, 0f, 0.011f), ["ShortSword_Norse"] = (-0.063f, 0.0315f, 0f, 0.011f),
        ["ShortSword_Leaf"] = (-0.115f, 0.0188f, -0.012f, 0.011f), ["ShortSword_Sawback"] = (-0.112f, 0.0247f, 0f, 0.011f), ["ShortSword_Cutlass"] = (-0.085f, 0.0399f, 0f, 0.011f), ["ShortSword_Winged"] = (-0.035f, 0.0247f, 0f, 0.011f),
        ["LongSword_Cross"] = (-0.144f, 0.0240f, -0.004f, 0.011f), ["LongSword_Fishtail"] = (-0.170f, 0.0302f, 0f, 0.011f), ["LongSword_SideRing"] = (-0.065f, 0.0268f, 0f, 0.011f),
        ["GreatSword_Claymore"] = (-0.088f, 0.0260f, -0.004f, 0.013f), ["GreatSword_Zweihander"] = (0.047f, 0.0269f, 0f, 0.013f), ["GreatSword_Executioner"] = (-0.165f, 0.0360f, 0.016f, 0.013f), ["GreatSword_Giant"] = (-0.145f, 0.0470f, 0f, 0.013f),
    };
    public const string InscriptionName = "Inscription";
    // 이름을 새길 수 있는 생김새 하나 (없으면 -1)
    public static int EngravableLook(string kind)
    {
        if (!Kinds.TryGetValue(kind, out var k)) return -1;
        var pool = new List<int>();
        for (int n = 0; n < k.looks.Length; n++) if (Blades.ContainsKey($"{k.file}_{k.looks[n]}")) pool.Add(n);
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : -1;
    }
    public static bool CanInscribe(Item i) => i.recipe.type == ItemType.Weapon && FileOf(i.recipe.name, i.look) is string f && Blades.ContainsKey(f);
    static void Inscribe(Item i, Transform placed)
    {
        var from = CustomerManager.Instance != null ? CustomerManager.Instance.LabelTemplate : null;
        if (from == null || !Blades.TryGetValue(FileOf(i.recipe.name, i.look), out var at)) return;
        var text = Object.Instantiate(from.gameObject, placed, false).GetComponent<TextMesh>();
        text.name = InscriptionName;
        text.transform.localPosition = new Vector3(at.x, at.y + 0.0006f, at.z);
        text.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        text.transform.localScale = Vector3.one;
        text.text = i.maker; text.richText = false;
        text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.fontStyle = FontStyle.Normal;
        text.fontSize = 96; text.characterSize = at.h * 10 / 96; // 글자 높이 = 크기 × characterSize / 10
        text.color = new Color(0.07f, 0.05f, 0.04f, 0.62f);
        var r = text.GetComponent<MeshRenderer>();
        r.enabled = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // 모델에 흔적 붙이기 (ItemVisual.PlaceAt)
    public static void Dress(Item i, Transform placed)
    {
        if (i.Made) Inscribe(i, placed);
        if (string.IsNullOrEmpty(i.mark)) return;
        var marks = Resources.Load<GameObject>($"Items/Marks/{FileOf(i.recipe.name, i.look)}{i.mark}");
        WeaponMarks.Attach(placed.GetChild(0), marks, i.markSeed);
    }

#if UNITY_EDITOR
    // 점검용: 표에 있는 흔적 모델 이름 모두
    public static IEnumerable<string> AllFiles() { foreach (var k in Kinds.Values) foreach (var l in k.looks) yield return $"{k.file}_{l}"; }
    public static IEnumerable<string> AllTraces() { foreach (var (f, t) in Traces) foreach (var m in (t.good + " " + t.bad).Split(' ')) if (m != "") yield return f + m; }
#endif
}
