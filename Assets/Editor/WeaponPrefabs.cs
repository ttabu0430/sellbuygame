using System.IO;
using UnityEditor;
using UnityEngine;

// 메뉴 Game2 > 무기 프리팹 다시 만들기: Objects/Weapons의 무기와 흔적 모델을 게임이 불러 쓰는 프리팹(Resources/Items, Resources/Items/Marks)으로 만듦
//  - 무기: 바깥 빈 물체 아래에 모델을 넣고, 놓이는 자리 한가운데에 오게 옮김 (모델 원점은 손잡이 쪽이라)
//  - 흔적(무기, 생필품·보물): 조각마다 Clue(앞쪽이 겉면 방향)를 붙임. 거래 창이 이 방향을 보고 흔적을 봤는지 앎 (TradePanel.Look)
static class WeaponPrefabs
{
    const string Items = "Assets/Resources/Items", Marks = Items + "/Marks";

    [MenuItem("Game2/무기 프리팹 다시 만들기")]
    public static void MakeAll()
    {
        Directory.CreateDirectory(Marks);
        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var path in Directory.GetFiles("Assets/Objects/Weapons", "*.fbx")) Save(Weapon(path), Items);
            foreach (var dir in new[] { "Assets/Objects/WeaponMarks", "Assets/Objects/WeaponWear", "Assets/Objects/ItemMarks" })
                foreach (var path in Directory.GetFiles(dir, "*.fbx")) Save(Mark(path), Marks);
        }
        finally { AssetDatabase.StopAssetEditing(); }
    }

    static GameObject Load(string path) => (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));

    static void Save(GameObject go, string folder)
    {
        PrefabUtility.SaveAsPrefabAsset(go, $"{folder}/{go.name}.prefab");
        Object.DestroyImmediate(go);
    }

    static GameObject Weapon(string path)
    {
        var model = Load(path);
        var root = new GameObject(model.name);
        var b = model.GetComponentInChildren<MeshRenderer>().bounds;
        model.transform.SetParent(root.transform, false);
        model.transform.position = -new Vector3(b.center.x, b.min.y, b.center.z);
        return root;
    }

    static GameObject Mark(string path)
    {
        var go = Load(path);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            Vector3 sum = Vector3.zero;
            foreach (var n in mf.sharedMesh.normals) sum += mf.transform.TransformDirection(n);
            var clue = new GameObject("Clue").transform;
            mf.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            clue.SetParent(mf.transform, false);
            clue.SetPositionAndRotation(mf.GetComponent<MeshRenderer>().bounds.center, Quaternion.LookRotation(sum.sqrMagnitude > 0.01f ? sum : Vector3.up));
        }
        return go;
    }
}
