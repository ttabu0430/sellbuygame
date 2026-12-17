// 합성대: 같은 것 2개 → 다음 단계 (스크롤 → 초급 마법북 → 중급 → 상급, 같은 속성끼리)
// E: 인벤토리가 열리고, 짝이 있는 스크롤·책을 클릭하면 바로 합성 (짝이 없는 물건은 흐리게)
public class SynthesisTable : Interactable
{
    static bool Synthesizable(Item i) => i.recipe.type == ItemType.Book || i.recipe.type == ItemType.Scroll;

    // 합성할 수 있는 물건: 스크롤·책이고, 다음 단계가 있고, 같은 것이 하나 더 있음
    static bool CanSynth(Item i)
    {
        var gm = GameManager.Instance;
        return Synthesizable(i) && gm.NextBook(i.recipe) != null && gm.FindOther(i) != null;
    }

    public override string GetPrompt() => "[E] 합성대 (같은 스크롤·책 2개 → 상위 책)";

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (!gm.AnyOwned(CanSynth)) { gm.ShowMessage("같은 스크롤이나 마법북이 2개 있어야 합성할 수 있어요"); return; }
        InventoryWindow.Pick("합성할 스크롤·마법북을 클릭하세요 (같은 것 2개 → 상위 책)", CanSynth, Synthesize);
    }

    void Synthesize(Item item)
    {
        var gm = GameManager.Instance;
        if (item == null || !gm.Owns(item) || !CanSynth(item)) return;
        var next = gm.NextBook(item.recipe);
        var other = gm.FindOther(item);
        if (!gm.SpendTime(GameManager.SynthMinutes)) return; // 10분

        gm.RemoveItem(item);
        gm.RemoveItem(other);
        var result = new Item(next) { cost = GameManager.AddCost(item.cost, other.cost) }; // 두 개에 들인 돈의 합
        if (!gm.AddItem(result) && !gm.AddToShelf(result)) { gm.ShowMessage("넣을 자리가 없어 합성하지 못했어요"); return; }
        gm.ShowMessage($"합성 성공! {next.name} 획득");
    }
}
