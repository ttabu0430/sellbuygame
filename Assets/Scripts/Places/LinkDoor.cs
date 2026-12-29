using UnityEngine;

// 이동 메뉴 없이 정해진 곳으로 바로 가는 문 (예: 도박장 ↔ 지하격투장)
public class LinkDoor : Interactable
{
    public string label = "들어가기";
    public string placeName;  // 도착하면 현재 위치로 표시할 이름
    public Transform target;  // 도착 위치와 바라보는 방향
    public bool weekendOnly;  // 토·일에만 열림 (지하격투장)

    bool Closed => weekendOnly && GameManager.Instance != null && !Calendar.IsWeekend(GameManager.Instance.day);

    public override string GetPrompt() => Closed ? $"{placeName} (주말(토·일)에만 열려요)" : $"[E] {label}";

    public override void Interact()
    {
        if (Closed) { GameManager.Instance.ShowMessage($"{Josa.Eun(placeName)} 주말(토·일)에만 열려요"); return; }
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && target != null) player.Teleport(target.position, target.rotation);
        if (TravelMenu.Instance != null) TravelMenu.Instance.current = placeName;
        GameManager.Instance.ShowMessage($"{placeName}에 도착했어요");
    }
}
