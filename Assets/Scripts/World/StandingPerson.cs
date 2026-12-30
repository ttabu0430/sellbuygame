// 늘 같은 자리에 서 있는 사람 (TownPeople이 만듦). 나중에 상점으로 바꿀 자리라 지금은 인사만 함
public class StandingPerson : Interactable
{
    public override string GetPrompt() => "[E] 말 걸기";
    public override void Interact() => GameManager.Instance.ShowMessage("\"안녕하세요! 가게는 아직 준비 중이에요.\"");
}
