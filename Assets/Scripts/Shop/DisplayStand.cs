using System.Collections.Generic;
using UnityEngine;

// 진열대: 손에 든 물건을 E로 올려 두고, 다시 E로 가져옴 (진열 중엔 인벤토리에서 빠짐)
// 진열된 물건은 손님이 보고 사러 옴 (CustomerManager가 진열품 손님을 보냄)
public class DisplayStand : Interactable
{
    public static readonly List<DisplayStand> All = new List<DisplayStand>();

    public Item item;          // 진열 중인 물건 (없으면 null)
    public bool reserved;      // 이 물건을 사러 손님이 오는 중
    GameObject visual;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public override string GetPrompt()
    {
        if (item != null)
            return reserved ? $"{item.Name} (손님이 사러 오는 중)" : $"[E] {item.Name} 가져오기";
        var held = GameManager.Instance.heldItem;
        return held != null ? $"[E] {held.Name} 진열하기" : "진열대 (진열할 물건을 손에 드세요)";
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (item != null)
        {
            if (reserved) { gm.ShowMessage("손님이 사러 오는 물건이에요"); return; }
            if (!gm.AddItem(item)) { gm.ShowMessage("인벤토리에 자리가 없어요"); return; }
            gm.ShowMessage($"{item.Name}을(를) 진열대에서 가져왔어요");
            Clear();
            return;
        }

        var held = gm.heldItem;
        if (held == null) return;
        gm.RemoveItem(held);
        item = held;
        visual = ItemVisual.PlaceOn(item, transform);
        gm.ShowMessage($"{item.Name} 진열!");
    }

    // 팔렸거나 가져갔을 때
    // 저장 기록에서 되살릴 때: 물건을 바로 올려 둠
    public void Put(Item it)
    {
        Clear();
        item = it;
        visual = ItemVisual.PlaceOn(item, transform);
    }

    public void Clear()
    {
        item = null;
        reserved = false;
        if (visual != null) Destroy(visual);
    }

    // 손님이 아직 노리지 않은 진열품 중 하나 (없으면 null)
    public static DisplayStand PickFree()
    {
        // 유통 금지 물건은 진열해도 일반 손님이 사 가지 않음 (암시장에서만)
        var free = All.FindAll(s => s.item != null && !s.reserved && !s.item.Contraband);
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }
}
