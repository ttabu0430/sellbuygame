using System.Collections.Generic;
using UnityEngine;

// 카운터 위 메모장: 귀족에게 부탁받은 물건(NobleOrders)을 적어 둠. 걸어다닐 때는 바라보고 E, 영업 중에는 오른쪽 위 버튼으로 엶
public class MemoPad : PanelStation
{
    static readonly Vector3 Spot = new Vector3(5.32f, 1.0f, 0.2f); // 카운터 왼쪽 끝 (영업 중에는 거래 창 뒤라 손님 물건을 안 가림)
    static MemoPad pad;
    public static List<ItemOrder> Notes => CustomerManager.Instance != null ? CustomerManager.Instance.orders.FindAll(o => o.noble) : new List<ItemOrder>();

    public static void Make()
    {
        var go = Instantiate(Resources.Load<GameObject>("Furniture/MemoPad"), Spot, Quaternion.Euler(0, 258, 0));
        go.name = "MemoPad";
        var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
        var box = go.AddComponent<BoxCollider>();
        box.center = b.center; box.size = b.size + new Vector3(0.04f, 0.06f, 0.04f); // 납작해서 조금 넉넉하게 바라봐도 됨
        pad = go.AddComponent<MemoPad>();
    }

    static bool Outside => Camera.main != null && Camera.main.transform.position.x > Spot.x + 0.6f; // 가게 밖 창 너머
    public override string Title => "메모장";
    public override string GetPrompt() => Outside ? "" : "[E] 메모장 펴기";
    public override void Interact() { if (!Outside) base.Interact(); }

    // 영업 중 오른쪽 위 버튼 (CustomerManager.OnGUI). 그렸으면 true
    public static bool DrawButton()
    {
        int n = Notes.Count;
        if (n == 0 || pad == null || !TradePanel.IsOpen || PauseMenu.IsOpen || Current != null) return false;
        var r = new Rect(UIScale.W - 250, 64, 230, 40);
        FirstDaysGuide.Mark("memo", r);
        GUI.enabled = !FirstDaysGuide.Talking;
        if (GUI.Button(r, $"메모장 (부탁 {n}개)", new GUIStyle(GUI.skin.button) { fontSize = 20 })) pad.OpenPad();
        GUI.enabled = true;
        return true;
    }
    void OpenPad() => base.Interact();

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        var notes = Notes;
        var body = Label(21);
        if (notes.Count == 0)
        {
            GUI.Label(new Rect(x, y + 180, w, 90), "아직 부탁받은 물건이 없어요.\n<size=19>귀족 손님이 찾는 보물이 없으면 구해 달라고 부탁하기도 해요</size>", Label(24, false, TextAnchor.MiddleCenter));
            return;
        }
        GUI.Label(new Rect(x, y, w, 30), $"부탁받은 물건 {notes.Count}개 (한 번에 {NobleOrders.MaxOpen}개까지)", body);
        y += 40;
        notes.Sort((a, b) => a.dueDay.CompareTo(b.dueDay));
        foreach (var o in notes)
        {
            const float h = 156;
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            var pic = new Rect(x + 12, y + 12, h - 24, h - 24);
            GUI.color = ItemVisual.IconBack;
            GUI.DrawTexture(pic, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var icon = ItemVisual.IconOf(new Item(o.Recipe(gm)));
            if (icon != null) ItemVisual.DrawIcon(new Rect(pic.x + 6, pic.y + 6, pic.width - 12, pic.height - 12), icon);

            float tx = pic.xMax + 20, tw = x + w - tx - 12;
            int left = o.dueDay - gm.day;
            string when = left > 1 ? $"{left}일 뒤 오후" : left == 1 ? "내일 오후" : "오늘 오후";
            bool have = gm.AnyOwned(o.Matches), shown = !have && DisplayStand.All.Exists(s => o.Matches(s.item));
            GUI.Label(new Rect(tx, y + 10, tw, 36), $"<color=#ffd75e>{o.Name}</color>", Label(26, true));
            GUI.Label(new Rect(tx, y + 12, tw, 32), have ? "<color=#8dff8d>구했어요</color>" : shown ? "<color=#8dff8d>진열대에 있어요</color>" : "<color=#ffb08a>아직 없어요</color>", Label(21, true, TextAnchor.UpperRight));
            GUI.Label(new Rect(tx, y + 48, tw, 30), $"부탁한 사람: {o.owner.Replace("귀한 손님 (", "").TrimEnd(')')}", body);
            GUI.Label(new Rect(tx, y + 78, tw, 30), $"쳐줄 값: {Money.Say(o.Pay(gm))}쯤", body);
            GUI.Label(new Rect(tx, y + 108, tw, 30), $"다시 오는 날: {Calendar.DateString(o.dueDay)} <color={(left <= 1 ? "#ff9a80" : "#cccccc")}>({when})</color>", body);
            y += h + 12;
        }
    }
}
