// 몬스터 전리품: 지금은 없음 (중세 생필품으로 바꾸면서 뺐음. 예전 목록은 바탕화면 Game2_Unused_Assets/Docs/monsters_by_tier.md)
// 등급 칸 5개(0 일반 ~ 4 전설)는 비워서 남겨 둠: 등급 번호를 쓰는 코드가 깨지지 않게. (전리품, 몬스터, 분류)
public static class MonsterLootData
{
    static readonly (string loot, string monster, string kind)[] None = new (string, string, string)[0];

    public static readonly (string loot, string monster, string kind)[][] Tiers = { None, None, None, None, None };
}
