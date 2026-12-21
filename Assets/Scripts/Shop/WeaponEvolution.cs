using System.Collections.Generic;
using UnityEngine;

// 무기 합성: 지금은 개념만 남겨 둠 (계열·분류·합성 무기 목록은 지웠음. 모루에서도 합성은 안 됨)
// - 나중에 합성을 다시 정하면 여기에 합성 무기 목록과 규칙을 채움
// - 다른 곳(경매장 출품·암시장·손님)은 이 빈 틀을 그대로 부르므로, 지금은 합성 무기가 하나도 없는 것으로 동작함
public static class WeaponEvolution
{
    // 합성 무기가 어디서 왔나 (지금은 합성 무기가 없어 늘 null)
    public class Info { public int stage; public bool mutant; }

    static readonly List<ItemRecipe> none = new List<ItemRecipe>();
    public static List<ItemRecipe> All => none;
    public static ItemRecipe Find(string name) => null;
    public static Info InfoOf(ItemRecipe r) => null;
    public static int StageOf(ItemRecipe r) => 0;

    // 무기 종류 이름 (검·단검·활·화살통·방패)
    public static string BaseName(ItemRecipe r) => r.name;
}
