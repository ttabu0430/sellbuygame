using UnityEngine;
using UnityEngine.SceneManagement;

// 게임에서 빼 둔 기능 스위치 (2026-12-24: 손님과의 거래에만 집중하려고 모두 끔)
// 다시 넣으려면 false를 true로 바꾸면 됨. 코드와 씬 물건은 그대로 남아 있고, 씬 물건은 게임을 시작할 때 Apply가 켜고 끔
// 단, 뒷문·침대·침실 문틀·모루·망치·작업대 모델은 빼 두었으니 (Game2_Unused_Assets/Switched_Off) Opening 말고는 켜기 전에 되돌려 놓아야 함
// 자세한 복구 방법과 통째로 보관한 곳: 바탕화면 Game2_Unused_Assets/Docs/removed_features.md
public static class Features
{
    public static readonly bool Opening = false;  // 오프닝 (편지 → 골목 → 드워프)
    public static readonly bool Travel  = false;  // 뒷문으로 다른 장소 가기 (길드 의뢰와 경매에 무기가 나오므로 Weapons도 켜야 함. 일반 상점·암시장·길드·도박장·격투장·경매장, 소문 손님)
    public static readonly bool Yard    = true;   // 뒷문으로 나가 가게 둘레를 걸어 다님 (끄면 뒷문 자리가 벽으로 막힘. 다른 장소로 가는 것은 Travel)
    public static readonly bool Bedroom = false;  // 침실과 침대 (끄면 밤에 카운터에서 하루를 마침)
    public static readonly bool Enhance = false;  // 모루 강화 (Weapons도 켜야 함)
    public static readonly bool Weapons = true;   // 손님과 사고파는 무기 (새 무기 9종류 81가지, WeaponLooks). 끄면 GameManager.weapons가 빈 목록
    public static readonly bool Craft   = false;  // 작업대에서 무기 만들기와 예약 주문 (Weapons도 켜야 함)

    // 스위치에 따라 켜고 끄는 씬 물건 (경로, 보일 때)
    static readonly (string path, bool on)[] Objects =
    {
        // 골목(Town)은 오프닝을 빼도 창밖으로 보이는 배경이라 늘 켜 둠
        ("BackDoor", Travel), ("Shop_Furniture/Prop_BackDoor", Travel), ("Places", Travel), ("Closed_Doors/BackDoor", !Travel && !Yard), ("Back_Yard", Yard && !Travel), ("Back_Yard/Ground_Patch", !Bedroom),
        ("Annex", Bedroom), ("Shop_Furniture/Prop_Bed", Bedroom), ("Shop_Furniture/Prop_Doorway", Bedroom), ("Closed_Doors/Bedroom", !Bedroom),
        ("EnhanceAnvil", Enhance), ("Shop_Furniture/Prop_Anvil", Enhance),
        ("Workbench", Craft), ("Shop_Furniture/Prop_Workbench", Craft),
    };

    // GameManager.Awake가 부름 (씬에 저장된 상태와 상관없이 스위치대로 맞춤)
    public static void Apply(Scene scene)
    {
        foreach (var (path, on) in Objects)
        {
            var t = Find(scene, path);
            if (t == null) Debug.LogWarning($"Features: 씬에 {path}이(가) 없어요");
            else if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }
    }

    // 꺼진 물건도 찾음 (GameObject.Find는 켜진 것만 찾음)
    static Transform Find(Scene scene, string path)
    {
        int cut = path.IndexOf('/');
        string root = cut < 0 ? path : path.Substring(0, cut);
        foreach (var g in scene.GetRootGameObjects())
            if (g.name == root) return cut < 0 ? g.transform : g.transform.Find(path.Substring(cut + 1));
        return null;
    }
}
