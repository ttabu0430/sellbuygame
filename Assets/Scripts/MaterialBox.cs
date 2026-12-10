// 재료 상자: Q로 재료 종류 선택, E로 1개 구매 (값 = 재료 시세)
public class MaterialBox : Interactable
{
    int selected;

    ItemRecipe Current => GameManager.Instance.materialTypes[selected];

    public override string GetPrompt() => $"[E] {Current.name} 구매 ({Current.sellPrice} G)   [Q] 다른 재료";

    public override void AltInteract() => selected = (selected + 1) % GameManager.Instance.materialTypes.Count;

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (gm.gold < Current.sellPrice) { gm.ShowMessage("골드가 부족해요"); return; }
        gm.gold -= Current.sellPrice;
        gm.AddStock(Current.name, 1);
        gm.ShowMessage($"{Current.name} +1 (-{Current.sellPrice} G)");
    }
}
