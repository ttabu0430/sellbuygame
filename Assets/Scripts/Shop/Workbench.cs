// 작업대: Q로 만들 무기 선택, E로 제작 (골드를 내고 만듦 → 인벤토리). 한 번에 30분
public class Workbench : Interactable
{
    int selected;

    ItemRecipe Current => GameManager.Instance.weapons[selected];

    public override string GetPrompt() =>
        $"[E] {Current.name} 제작 ({Current.CostText()} · 30분)   [Q] 다른 무기";

    public override void AltInteract()
    {
        selected = (selected + 1) % GameManager.Instance.weapons.Count;
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (!gm.CanFit(Current)) { gm.ShowMessage($"인벤토리에 {Current.Size.x}×{Current.Size.y}칸 자리가 없어요"); return; }
        if (gm.gold < Current.craftGold) { gm.ShowMessage($"돈이 부족해요 ({Money.T(Current.craftGold)})"); return; }
        if (!gm.SpendTime(GameManager.CraftMinutes)) return; // 30분

        gm.gold -= Current.craftGold;
        gm.AddItem(new Item(Current) { cost = Current.craftGold }); // 만든 값을 들인 돈으로
        gm.stats.crafted++;
        gm.ShowMessage($"{Current.name} 완성!");
    }
}
