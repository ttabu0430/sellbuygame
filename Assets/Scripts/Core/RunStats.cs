using UnityEngine;

// 플레이 기록 (저장됨). 튜토리얼 등에 씀
// 제작·강화, 도박장·경매장·격투장, 도적 고발
[System.Serializable]
public class RunStats
{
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
    public bool hintRep, hintEvo, hintFake, hintAppraise, hintGuard, hintQuality, hintWeapon, hintWater, hintChess; // 조수가 평판(C)·제작 안내서(G) (합성 안내는 지웠음)·가짜 조심·값 모르는 손님(살펴보기·감정)을 알려 줬는가 (처음 한 번만)
    public bool rentGoalTold; // 첫 임대료를 모았다고 알렸는지 (DailyGoals, 한 번만)
    public int auctionSold;      // 경매장에 진화 무기를 출품해 판 횟수
}
