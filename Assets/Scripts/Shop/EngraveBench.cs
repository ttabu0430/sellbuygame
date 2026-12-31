using UnityEngine;
using UnityEngine.InputSystem;

// 검의 이름 고쳐 새기기 창 (인벤토리에서 검을 오른쪽 클릭). 맞는 이름인지는 알려 주지 않음: 창밖에서 들은 장인 이름을 떠올려 직접 써야 함
public class EngraveBench : PanelStation
{
    const int Minutes = 30, MaxLength = 10;
    static EngraveBench bench;
    public static bool IsOpen => Current != null && Current == bench; // 글자를 쓰는 동안 다른 키가 안 눌리게 (Keys)
    Item item; string text; bool ime;

    public static void Open(Item i)
    {
        if (bench == null) bench = new GameObject("EngraveBench").AddComponent<EngraveBench>();
        bench.item = i; bench.text = i.maker ?? "";
        bench.Interact();
    }

    public override string Title => "이름 고쳐 새기기";
    public override string GetPrompt() => "";
    protected override void OnOpen() => SetIme(true);
    void Update() { if (ime && !IsOpen) SetIme(false); }
    void SetIme(bool on) { ime = on; Keyboard.current?.SetIMEEnabled(on); } // 한글 조합

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        var mid = Label(22, false, TextAnchor.MiddleCenter);
        var pic = new Rect(x + w / 2 - 90, y + 6, 180, 180);
        GUI.color = ItemVisual.IconBack; GUI.DrawTexture(pic, Texture2D.whiteTexture); GUI.color = Color.white;
        var icon = ItemVisual.IconOf(item);
        if (icon != null) ItemVisual.DrawIcon(new Rect(pic.x + 6, pic.y + 6, pic.width - 12, pic.height - 12), icon);
        GUI.Label(new Rect(x, y + 194, w, 34), item.Made ? $"{item.recipe.name}의 칼날에 '{item.maker}'{Josa.Pick(item.maker, "이라고", "라고")} 새겨져 있어요" : $"{item.recipe.name}의 칼날에 새긴 이름이 없어요", mid);
        GUI.Label(new Rect(x, y + 238, w, 30), "새길 이름을 써 보세요", mid);
        text = GUI.TextField(new Rect(x + w / 2 - 190, y + 276, 380, 54), text, MaxLength, new GUIStyle(GUI.skin.textField) { fontSize = 30, alignment = TextAnchor.MiddleCenter });
        GUI.Label(new Rect(x, y + 338, w, 60), "<size=18>한 글자만 틀려도 아는 손님은 알아봐요.\n진짜 검이라도 이름을 고치면 가품이 돼요.</size>", mid);
        string name = text.Trim();
        GUI.enabled = name != "" && name != item.maker;
        if (GUI.Button(new Rect(x + w / 2 - 150, y + 410, 300, 54), $"새기기 ({Minutes}분 걸림)", Button(22)) && gm.Owns(item) && gm.SpendTime(Minutes))
        {
            FakeSale.Engrave(item, name);
            Close();
            gm.ShowMessage($"칼날에 '{name}'{Josa.Pick(name, "이라고", "라고")} 새겼어요", 4f);
        }
        GUI.enabled = true;
    }
}
