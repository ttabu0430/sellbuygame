using UnityEngine;

// 플레이 기록 (저장됨). 업적·튜토리얼에 씀
// 손님별 판매, 유통 금지, 제작·강화, 도박장·경매장·격투장, 도적 고발
[System.Serializable]
public class RunStats
{
    public int heroSales;        // 용사에게 판 횟수
    public int collectorSales;   // 수집가에게 판 횟수
    public int nobleSales;       // 귀족에게 판 횟수
    public int royalHonest;      // 변장한 왕족에게 흥정 없이 판 횟수
    public int soldPlus5;        // +5 이상 무기를 판 횟수
    public int contrabandSold;   // 유통 금지 물건을 판 횟수
    public int contrabandCaught; // 경비병에게 적발된 횟수 (장물·유통 금지 물건. 이름은 예전 그대로)
    public int crafted;          // 작업대에서 만든 무기 수
    public int maxEnhance;       // 가장 높게 강화한 단계
    public int casinoProfit;     // 도박장에서 딴 돈 - 잃은 돈 (도박장 게임이 생기면 채움)
    public int arenaWins;        // 지하격투장 내기에서 이긴 횟수 (격투장이 생기면 채움)
    public int auctionWins;      // 경매 낙찰 횟수 (경매장이 생기면 채움)
    public int jailed;           // 감옥에 간 횟수
    public bool betrayedThieves; // 도적을 경비대에 고발했는가 (고발 기능이 생기면 채움)

    // 처음 며칠 안내(FirstDaysGuide)에 쓰는 기록
    public bool openedShop;      // 가게를 열어 봤는가
    public bool openedBag;       // 인벤토리(Tab/I)를 열어 봤는가
    public int counterSold, counterBought; // 카운터에서 손님에게 판 횟수, 손님에게 산 횟수 (튜토리얼)
    public int trades;           // 카운터에서 손님과 사고판 횟수
    public int storeBuys;        // 일반 상점에서 산 횟수
    public bool soldEnhanced;    // 손님에게 강화한 무기를 팔아 봤는가 (튜토리얼)
    public bool pawned;          // 전당 손님에게 돈을 빌려줘 봤는가 (튜토리얼 마지막 단계)
    public bool hintRep, hintAch, hintEvo, hintFake, hintAppraise, hintGuard, hintQuality, hintWeapon, hintWater, hintChess; // 조수가 평판(C)·업적(J)·제작 안내서(G) (합성 안내는 지웠음)·가짜 조심·값 모르는 손님(살펴보기·감정)을 알려 줬는가 (처음 한 번만)
    public bool rentGoalTold; // 첫 임대료를 모았다고 알렸는지 (DailyGoals, 한 번만)
    public int auctionSold;      // 경매장에 진화 무기를 출품해 판 횟수

    // 진화·강화 기록 (업적)
    public int evolved;          // 진화에 성공한 횟수 (변이 포함)
    public int evolved3;         // 3차 진화에 성공한 횟수
    public int mutated;          // 변이가 나온 횟수
    public int shattered;        // 강화·진화하다 무기가 부서진 횟수

    // 업적·도감 보상 (Achievements)
    public System.Collections.Generic.List<string> achieved = new System.Collections.Generic.List<string>(); // 받은 업적·도감 보상 id
    public string title = "";    // 달고 있는 칭호 (도감 보상으로 얻음)
}
