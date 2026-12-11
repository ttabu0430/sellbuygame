using UnityEngine;

// 엔딩 판정에 쓰는 플레이 기록 (저장됨)
// 도박장·격투장·경매장·아버지 이야기·도적 고발은 아직 그 기능이 없어서 0으로 남음 (나중에 기능을 만들 때 채움)
[System.Serializable]
public class RunStats
{
    public int heroSales;        // 용사에게 판 횟수
    public int collectorSales;   // 수집가에게 판 횟수
    public int nobleSales;       // 귀족에게 판 횟수
    public int royalHonest;      // 변장한 왕족에게 흥정 없이 판 횟수
    public int soldPlus5;        // +5 이상 무기를 판 횟수
    public int contrabandSold;   // 유통 금지 물건을 판 횟수
    public int contrabandCaught; // 유통 금지 물건으로 경비병에게 적발된 횟수
    public int crafted;          // 작업대에서 만든 무기 수
    public int maxEnhance;       // 가장 높게 강화한 단계
    public int casinoProfit;     // 도박장에서 딴 돈 - 잃은 돈 (도박장 게임이 생기면 채움)
    public int arenaWins;        // 지하격투장 내기에서 이긴 횟수 (격투장이 생기면 채움)
    public int auctionWins;      // 경매 낙찰 횟수 (경매장이 생기면 채움)
    public int fatherStories;    // 들은 아버지 이야기 수 (이야기 이벤트가 생기면 채움)
    public bool betrayedThieves; // 도적을 경비대에 고발했는가 (고발 기능이 생기면 채움)
    public string ending;        // 본 엔딩 이름 (없으면 빈 칸)
}
