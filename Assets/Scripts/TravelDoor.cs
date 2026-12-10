// 문: E를 누르면 이동 메뉴를 띄움
public class TravelDoor : Interactable
{
    public string label = "문 열고 나가기";

    public override string GetPrompt() => $"[E] {label}";

    public override void Interact()
    {
        if (TravelMenu.Instance != null) TravelMenu.Instance.Open();
    }
}
