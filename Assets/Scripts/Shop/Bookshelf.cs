using System.Collections.Generic;

// 연금술 항아리 (클래스 이름은 예전 이름 Bookshelf 그대로): Q로 만들 것 선택 (속성별 마법북), E로 만들기 (골드를 내고 만듦 → 인벤토리)
public class Bookshelf : Interactable
{
    int selected;

    // 마법북 4종
    List<ItemRecipe> Options => GameManager.Instance.books;

    ItemRecipe Current => Options[selected % Options.Count];

    public override string GetPrompt() => $"[E] {Current.name} 만들기 ({Current.CostText()} · 20분)   [Q] 다른 것";

    public override void AltInteract() => selected = (selected + 1) % Options.Count;

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (!gm.CanFit(Current)) { gm.ShowMessage($"인벤토리에 {Current.Size.x}×{Current.Size.y}칸 자리가 없어요"); return; }
        if (gm.gold < Current.craftGold) { gm.ShowMessage($"골드가 부족해요 ({Current.craftGold} G)"); return; }
        if (!gm.SpendTime(GameManager.BookMinutes)) return; // 20분

        gm.gold -= Current.craftGold;
        gm.AddItem(new Item(Current) { cost = Current.craftGold }); // 만든 값을 들인 돈으로
        gm.ShowMessage($"{Current.name} 완성!");
    }
}
