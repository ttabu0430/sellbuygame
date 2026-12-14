// 침대: 밤에 E로 잠들면 다음 날 아침(낮)이 되고 날짜가 하루 넘어감
public class Bed : Interactable
{
    public override string GetPrompt()
    {
        var gm = GameManager.Instance;
        return gm != null && gm.night ? "[E] 잠자기 (다음 날 아침으로)" : "침대 (가게 영업을 마치고 밤에 잘 수 있어요)";
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (gm.night) gm.Sleep();
        else gm.ShowMessage("아직 낮이에요. 영업을 마치면 잘 수 있어요");
    }
}
