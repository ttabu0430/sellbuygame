using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 메뉴 Game2 > 아이템 그림 다시 찍기: Resources/Items의 모델을 찍어 Resources/Icons에 같은 이름의 PNG로 저장
// 거래 창·인벤토리 칸에 쓰는 그림 (ItemVisual.IconOf). 새 아이템 모델을 넣으면 한 번 눌러 주면 됨
static class ItemIconMaker
{
    const string From = "Assets/Resources/Items", To = "Assets/Resources/Icons";
    const int Cell = 128;       // 칸 하나의 그림 크기 (픽셀)
    const float Margin = 0.06f; // 칸 가장자리 여백 (칸 너비 기준)

    // 1×1이 아닌 물건의 칸 크기 (ItemRecipe.Size와 같게)
    static Vector2Int Cells(string file)
    {
        switch (file.Split('_')[0])
        {
            case "ShortSword": case "LongSword": case "Rapier": case "Bow": case "Axe": return new Vector2Int(1, 3);
            case "GreatSword": return new Vector2Int(1, 4);
            case "Crossbow": return new Vector2Int(2, 3);
            case "Dagger": case "Quiver": case "Sickle":
            case "Wine": case "Cider": case "Rum": case "Vodka": case "FineWine": case "Flour": case "Lantern": case "Linen": case "LeatherBoots": return new Vector2Int(1, 2);
            case "Shield": case "IronPot": case "WoolBlanket": case "TravelCloak": case "FurPelt": return new Vector2Int(2, 2);
            case "Firewood": return new Vector2Int(2, 1);
            case "GoddessStatue": return new Vector2Int(2, 3);
            default: return TreasureList.OfFile(file)?.cells ?? Vector2Int.one;
        }
    }

    // 찍는 방향: 무기와 긴 도구는 눕혀 둔 모델을 바로 위에서 (날 끝·화살이 위로), 나머지는 앞에서 살짝 내려다봄
    static Quaternion View(string file)
    {
        var treasure = TreasureList.OfFile(file);
        if (treasure != null) return treasure.flat ? Quaternion.LookRotation(Vector3.down, Vector3.right) : Quaternion.Euler(18, 180 + 14, 0);
        switch (file.Split('_')[0])
        {
            case "Dagger": case "ShortSword": case "LongSword": case "GreatSword": case "Rapier": case "Bow": case "Crossbow": case "Shield": case "Quiver":
                return Quaternion.LookRotation(Vector3.down, Vector3.right);
            case "Axe": case "Sickle": return Quaternion.LookRotation(Vector3.down, Vector3.left);
            case "FurPelt": return Quaternion.LookRotation(Vector3.down, Vector3.back);
            case "Linen": return Quaternion.Euler(50, 180, 0) * Quaternion.Euler(0, 0, 90); // 세로로 긴 칸이라 세워서
            case "Firewood": case "GoddessStatue": case "GoldNecklace": case "KnightEmblem": case "TravelCloak": return Quaternion.Euler(18, 180, 0); // 서 있는 물건은 덜 내려다봄
            default: return Quaternion.Euler(35, 180, 0);
        }
    }

    [MenuItem("Game2/아이템 그림 다시 찍기")]
    public static void MakeAll() => Make(true);
    [MenuItem("Game2/아이템 그림 없는 것만 찍기")]
    public static void MakeMissing() => Make(false);

    static void Make(bool all)
    {
        Directory.CreateDirectory(To);
        bool async = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false; // 셰이더가 준비되기 전 하늘색으로 찍히지 않게
        var scene = EditorSceneManager.NewPreviewScene(); // 열려 있는 씬은 건드리지 않음
        // 금속과 유리는 주변이 비쳐야 제 색이 나므로, 찍는 동안만 이 공간에 가게 안의 빛을 줌
        Unsupported.SetOverrideLightingSettings(scene);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.86f, 0.85f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.79f, 0.77f, 0.77f);
        RenderSettings.ambientGroundColor = new Color(0.62f, 0.58f, 0.55f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/Shop/Textures/Shop_Reflection.exr");
        try
        {
            var cam = Add(new GameObject("Camera"), scene).AddComponent<Camera>();
            cam.scene = scene; cam.enabled = false; cam.orthographic = true; cam.nearClipPlane = 0.01f; cam.farClipPlane = 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var light = Add(new GameObject("Light"), scene).AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1; light.shadows = LightShadows.None;

            foreach (var path in Directory.GetFiles(From, "*.prefab"))
            {
                string file = Path.GetFileNameWithoutExtension(path);
                if (file == "Hammer" || file.EndsWith("Good") || file.EndsWith("Bad")) continue; // 모루 망치는 물건이 아님. 상태가 다른 모델은 앞모습이 같아서 원래 그림을 씀
                if (!all && File.Exists($"{To}/{file}.png")) continue;
                var go = Add(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)), scene);
                File.WriteAllBytes($"{To}/{file}.png", Shoot(cam, light.transform, go, file));
                Object.DestroyImmediate(go);
            }
        }
        finally
        {
            Unsupported.RestoreOverrideLightingSettings();
            EditorSceneManager.ClosePreviewScene(scene);
            ShaderUtil.allowAsyncCompilation = async;
        }

        AssetDatabase.Refresh();
        foreach (var path in Directory.GetFiles(To, "*.png"))
        {
            var im = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            if (im.alphaIsTransparency && im.npotScale == TextureImporterNPOTScale.None) continue;
            im.alphaIsTransparency = true; im.mipmapEnabled = true; im.wrapMode = TextureWrapMode.Clamp;
            im.npotScale = TextureImporterNPOTScale.None; im.textureCompression = TextureImporterCompression.CompressedHQ;
            im.SaveAndReimport();
        }
    }

    static GameObject Add(GameObject go, UnityEngine.SceneManagement.Scene scene)
    {
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static byte[] Shoot(Camera cam, Transform light, GameObject go, string file)
    {
        var cells = Cells(file);
        int w = cells.x * Cell, h = cells.y * Cell;
        var rot = View(file);
        cam.transform.rotation = rot;
        light.rotation = rot * Quaternion.Euler(35, 30, 0); // 보는 쪽 왼쪽 위에서 비춤

        // 화면에서 차지하는 크기를 재서 칸에 꽉 차게
        var mf = go.GetComponentInChildren<MeshFilter>(); // 무기는 모델이 한 단계 아래에 있음
        Vector2 min = Vector2.one * 99, max = -min;
        foreach (var v in mf.sharedMesh.vertices)
        {
            Vector2 p = Quaternion.Inverse(rot) * mf.transform.TransformPoint(v);
            min = Vector2.Min(min, p); max = Vector2.Max(max, p);
        }
        var size = max - min;
        float pad = 1 - 2 * Margin / Mathf.Max(cells.x, 1), padY = 1 - 2 * Margin / cells.y;
        cam.aspect = (float)w / h;
        cam.orthographicSize = Mathf.Max(size.y / padY, size.x / pad / cam.aspect) / 2;
        cam.transform.position = rot * new Vector3((min.x + max.x) / 2, (min.y + max.y) / 2, -5);

        // 검은 바탕과 흰 바탕으로 두 번 찍어, 차이로 투명도를 구함
        var black = Render(cam, w, h, Color.black);
        var white = Render(cam, w, h, Color.white);
        var a = black.GetPixels(); var b = white.GetPixels();
        for (int i = 0; i < a.Length; i++)
        {
            float alpha = Mathf.Clamp01(1 - (b[i].g - a[i].g));
            a[i] = alpha < 0.004f ? Color.clear : new Color(a[i].r / alpha, a[i].g / alpha, a[i].b / alpha, alpha);
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(a);
        var png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex); Object.DestroyImmediate(black); Object.DestroyImmediate(white);
        return png;
    }

    static Texture2D Render(Camera cam, int w, int h, Color back)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.backgroundColor = back;
        cam.targetTexture = rt;
        cam.Render();
        var old = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = old;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        return t;
    }
}
