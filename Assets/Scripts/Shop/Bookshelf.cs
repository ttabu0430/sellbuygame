using System.Collections.Generic;

// 연금술 항아리 (클래스 이름은 예전 이름 Bookshelf 그대로): Q로 만들 것 선택 (속성별 스크롤 / 초급 마법북), E로 만들기 (재료 소모 → 인벤토리)
public class Bookshelf : Interactable
{
    int selected;

    // 스크롤 4종 다음에 초급 마법북 4종 (중급 이상은 합성으로만)
    List<ItemRecipe> Options
    {
        get
        {
            var gm = GameManager.Instance;
            var list = new List<ItemRecipe>(gm.scrolls);
            list.AddRange(gm.books.FindAll(b => b.tier == 0));
            return list;
        }
    }

    ItemRecipe Current => Options[selected % Options.Count];

    public override string GetPrompt() => $"[E] {Current.name} 만들기 ({Current.CostText()} · 20분)   [Q] 다른 것";

    public override void AltInteract() => selected = (selected + 1) % Options.Count;

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (!gm.CanFit(Current)) { gm.ShowMessage($"인벤토리에 {Current.Size.x}×{Current.Size.y}칸 자리가 없어요"); return; }
        if (!gm.CanPay(Current.cost)) { gm.ShowMessage($"재료가 부족해요 ({Current.CostText()})"); return; }
        if (!gm.SpendTime(GameManager.BookMinutes)) return; // 20분

        gm.Pay(Current.cost);
        gm.AddItem(new Item(Current) { cost = gm.MaterialValue(Current.cost) }); // 재료값을 들인 돈으로
        gm.ShowMessage($"{Current.name} 완성!");
    }
}
