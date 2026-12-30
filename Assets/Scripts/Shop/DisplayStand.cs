using System.Collections.Generic;
using UnityEngine;

// 진열대: E → 인벤토리에서 물건을 클릭해 올려 두고, 다시 E로 가져옴 (진열 중엔 인벤토리에서 빠짐)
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
        return "[E] 진열하기 (인벤토리에서 물건 고르기)";
    }

    public override void Interact()
    {
        var gm = GameManager.Instance;
        if (item != null)
        {
            if (reserved) { gm.ShowMessage("손님이 사러 오는 물건이에요"); return; }
            if (!gm.AddItem(item)) { gm.ShowMessage("인벤토리에 자리가 없어요"); return; }
            gm.ShowMessage($"{Josa.Eul(item.Name)} 진열대에서 가져왔어요");
            Clear();
            return;
        }

        if (!gm.AnyOwned(_ => true)) { gm.ShowMessage("진열할 물건이 없어요"); return; }
        InventoryWindow.Pick("진열대에 올릴 물건을 클릭하세요", null, Place);
    }

    // 고른 물건을 진열 (가방·가판대에서 빠짐)
    void Place(Item it)
    {
        var gm = GameManager.Instance;
        if (item != null || it == null || !gm.Owns(it)) return;
        if (FirstDaysGuide.Reserved(it)) { gm.ShowMessage(FirstDaysGuide.ReservedText); return; } // 첫날 밤 강화 연습에 쓸 활
        if (it.KnownFake) { gm.ShowMessage("가품은 진열할 수 없어요. 손님이 금방 알아봐요"); return; }
        gm.RemoveItem(it);
        item = it;
        visual = ItemVisual.PlaceOn(item, transform);
        gm.stats.displayed = true;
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

    // 카운터에 올려놓은 동안 진열대에서는 안 보이게 (TradePanel)
    public void Show(bool on) { if (visual != null && visual.activeSelf != on) visual.SetActive(on); }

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
        var free = All.FindAll(s => s.item != null && !s.reserved && !s.item.Contraband && !s.item.KnownFake); // 들킨 가품이 손님을 계속 불러 신뢰가 0까지 깎이던 것을 막음
        return free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
    }
}
