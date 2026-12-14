using UnityEngine;

// 길드 NPC (빈 틀). E로 말을 걸면 아직은 "준비 중" 한마디만 함
// 역할별 기능(의뢰, 분해, 감정, 원정 등)은 나중에 role에 따라 채움
public class GuildNpc : Interactable
{
    public enum Role { Receptionist, Dismantler, Appraiser, ExpeditionLeader, GuildMaster, RivalOwner, Wanderer }

    public Role role;
    public string npcName = "NPC";        // 화면에 보이는 이름 (가까이 가면 머리 위에)
    [TextArea] public string line = "";   // 말을 걸면 하는 말 (비어 있으면 "준비 중")

    public override string GetPrompt() => $"[E] {npcName}에게 말 걸기";

    public override void Interact()
    {
        string say = string.IsNullOrEmpty(line) ? "(아직 준비 중이에요)" : line;
        GameManager.Instance.ShowMessage($"{npcName}: {say}", 3f);
    }
}
