using System.Collections.Generic;
using UnityEngine;

// 보물 55종 (귀금속 21 · 유물 17 · 보석 17). 새 보물은 여기에 한 줄만 추가하면 이름·모델·값·칸 크기가 모두 이어짐
// 금 목걸이·여신 석상·훈장 2종은 GameManager.treasures에 따로 있음
public static class TreasureList
{
    public class Entry
    {
        public string name, file, group; // 이름, Resources/Items 안의 모델 이름, 분류
        public int gold;                 // 시세 (금화)
        public Vector2Int cells;         // 인벤토리 칸 (가로×세로)
        public float length;             // 가장 긴 쪽 길이 (m). 모델을 넣을 때 이 크기로 맞춤
        public bool flat;                // 앞면이 위로 오게 눕혀 둔 모델 (접시·열쇠·목걸이). 손님이 보여 줄 때는 세워 듦
    }
    static Entry T(string name, string file, string group, int gold, int w, int h, float length, bool flat = false) =>
        new Entry { name = name, file = file, group = group, gold = gold, cells = new Vector2Int(w, h), length = length, flat = flat };

    public static readonly Entry[] All =
    {
        //  이름, 모델, 분류, 값(금화), 칸 가로·세로, 길이
        T("은 촛대", "SilverCandelabra", "귀금속", 6, 2, 2, 0.54f),
        T("인장 반지", "SignetRing", "귀금속", 7, 1, 1, 0.21f),
        T("금 술잔", "RoyalGoblet", "귀금속", 12, 1, 1, 0.36f),
        T("왕관", "Crown", "귀금속", 30, 1, 1, 0.38f),
        T("봉인된 두루마리", "SealedScroll", "유물", 5, 2, 1, 0.45f),
        T("뿔나팔", "WarHorn", "유물", 9, 2, 1, 0.45f),
        T("기사 투구", "KnightHelm", "유물", 14, 2, 2, 0.54f),
        T("용 조각상", "DragonStatue", "유물", 18, 2, 2, 0.60f),
        T("자수정 원석", "AmethystCluster", "보석", 6, 2, 2, 0.54f),
        T("진주", "GreatPearl", "보석", 8, 1, 1, 0.29f),
        T("사파이어 브로치", "SapphireBrooch", "보석", 13, 1, 1, 0.30f, true),
        T("루비", "Ruby", "보석", 20, 1, 1, 0.22f),
        T("용머리 팔찌", "DragonBracelet", "귀금속", 8, 1, 1, 0.32f),
        T("꼬인 목고리", "TwistedTorc", "귀금속", 10, 1, 1, 0.36f),
        T("왕홀", "RoyalSceptre", "귀금속", 22, 1, 3, 0.66f),
        T("보주", "RoyalOrb", "귀금속", 25, 1, 1, 0.39f),
        T("은 주전자", "SilverEwer", "귀금속", 9, 1, 2, 0.48f),
        T("은 접시", "LionPlate", "귀금속", 5, 2, 2, 0.54f, true),
        T("성문 열쇠", "GateKey", "귀금속", 4, 1, 2, 0.39f, true),
        T("은 손종", "HandBell", "귀금속", 4, 1, 1, 0.30f),
        T("보석함", "JewelCasket", "귀금속", 11, 1, 1, 0.39f),
        T("금 귀걸이", "GoldEarrings", "귀금속", 5, 1, 1, 0.30f),
        T("공주의 티아라", "Tiara", "귀금속", 16, 1, 1, 0.38f),
        T("기사 허리띠 버클", "KnightBuckle", "귀금속", 6, 1, 1, 0.32f, true),
        T("기사단장 사슬", "CommanderChain", "귀금속", 14, 1, 2, 0.54f, true),
        T("망토 고리핀", "RingBrooch", "귀금속", 5, 1, 1, 0.32f, true),
        T("은 손거울", "HandMirror", "귀금속", 7, 1, 2, 0.42f, true),
        T("은 향로", "Censer", "귀금속", 8, 1, 1, 0.39f),
        T("왕실 금괴", "RoyalIngot", "귀금속", 20, 2, 1, 0.45f),
        T("모래시계", "Hourglass", "유물", 6, 1, 2, 0.48f),
        T("아스트롤라베", "Astrolabe", "유물", 15, 1, 1, 0.42f, true),
        T("혼천의", "ArmillarySphere", "유물", 19, 2, 2, 0.60f),
        T("성유물함", "Reliquary", "유물", 21, 2, 2, 0.54f),
        T("룬 비석", "RuneStone", "유물", 7, 1, 2, 0.48f),
        T("사자 문고리", "LionKnocker", "유물", 5, 1, 1, 0.42f, true),
        T("부러진 왕의 검", "BrokenSword", "유물", 12, 1, 2, 0.57f, true),
        T("기사의 장갑", "Gauntlet", "유물", 9, 1, 2, 0.48f),
        T("용의 이빨", "DragonTooth", "유물", 10, 1, 2, 0.48f),
        T("용의 알", "DragonEgg", "유물", 28, 2, 2, 0.57f),
        T("밀랍 도장", "SealStamp", "유물", 3, 1, 2, 0.33f),
        T("청동 나침반", "Compass", "유물", 7, 1, 2, 0.48f, true),
        T("고대 항아리", "AncientAmphora", "유물", 8, 1, 2, 0.48f),
        T("에메랄드", "Emerald", "보석", 18, 1, 1, 0.26f),
        T("다이아몬드", "Diamond", "보석", 35, 1, 1, 0.26f),
        T("호박", "Amber", "보석", 7, 1, 1, 0.27f),
        T("오팔", "Opal", "보석", 11, 1, 1, 0.32f),
        T("토파즈 펜던트", "TopazPendant", "보석", 10, 1, 1, 0.45f, true),
        T("가넷 주머니", "GarnetPouch", "보석", 6, 1, 1, 0.36f),
        T("진주 목걸이", "PearlNecklace", "보석", 16, 1, 1, 0.38f, true),
        T("보석 십자가", "JewelledCross", "보석", 17, 1, 1, 0.36f, true),
        T("수정 구슬", "CrystalBall", "보석", 9, 1, 2, 0.48f),
        T("흑요석", "Obsidian", "보석", 5, 1, 1, 0.27f),
        T("터키석 부적", "TurquoiseAmulet", "보석", 6, 1, 1, 0.36f, true),
        T("정동석", "Geode", "보석", 9, 1, 1, 0.42f),
        T("에메랄드 원석", "EmeraldOre", "보석", 8, 1, 1, 0.33f),
    };

    public static Entry Find(string name) => System.Array.Find(All, e => e.name == name);
    public static Entry OfFile(string file) => System.Array.Find(All, e => e.file == file);

    // 희귀도: 0 흔함(금화 7까지) · 1 귀함(14까지) · 2 아주 귀함(15부터)
    static int TierOf(int gold) => gold <= 7 ? 0 : gold <= 14 ? 1 : 2;

    public static IEnumerable<ItemRecipe> Recipes()
    {
        foreach (var e in All)
            yield return new ItemRecipe { name = e.name, type = ItemType.Treasure, group = e.group, tier = TierOf(e.gold), sellPrice = e.gold * Money.Gold, size = e.cells,
                                          shape = PrimitiveType.Cube, color = new Color(0.85f, 0.7f, 0.35f), modelScale = Vector3.one * 0.1f };
    }
}
