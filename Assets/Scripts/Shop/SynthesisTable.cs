// 합성대: 같은 것 2개 → 다음 단계 (스크롤 → 초급 마법북 → 중급 → 상급, 같은 속성끼리)
// 손에 들고 E: 인벤토리에 같은 것이 하나 더 있으면 바로 합성
public class SynthesisTable : Interactable
{
    static bool Synthesizable(Item i) => i.recipe.type == ItemType.Book || i.recipe.type == ItemType.Scroll;

    public override string GetPrompt()
    {
        var gm = GameManager.Instance;
        var held = gm.heldItem;
        if (held == null || !Synthesizable(held)) return "합성대 (같은 스크롤·책 2개 → 상위 책)";

        var next = gm.NextBook(held.recipe);
        if (next == null) return $"{held.Name}은(는) 최고 단계예요";
        if (gm.FindOther(held.recipe) == null) return $"합성대: {held.Name}이(가) 하나 더 필요해요";
        return $"[E] {held.Name} 2개 → {next.name} 합성";
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        var held = gm.heldItem;
        if (held == null) return;
        if (!Synthesizable(held)) { gm.ShowMessage("스크롤과 마법북만 합성할 수 있어요"); return; }

        var next = gm.NextBook(held.recipe);
        if (next == null) { gm.ShowMessage("최고 단계라 합성할 수 없어요"); return; }
        var other = gm.FindOther(held.recipe);
        if (other == null) { gm.ShowMessage($"{held.Name}이(가) 하나 더 필요해요"); return; }
        if (!gm.SpendTime(GameManager.SynthMinutes)) return; // 10분

        gm.RemoveItem(other);
        gm.heldItem = new Item(next) { cost = GameManager.AddCost(held.cost, other.cost) }; // 두 개에 들인 돈의 합
        gm.ShowMessage($"합성 성공! {next.name} 획득");
    }
}
