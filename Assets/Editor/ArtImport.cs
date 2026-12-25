using System.IO;
using UnityEditor;

// 새 모델과 그림을 Assets/Objects나 Assets/Art에 처음 넣을 때, 이름만 보고 알맞게 설정함 (이미 넣은 파일은 안 건드림)
//  …_Color = 색 · …_Normal = 요철 · …_Mask = 금속(R)·그늘(G)·광택(A)
class ArtImport : AssetPostprocessor
{
    bool IsNew => assetImporter.importSettingsMissing && (assetPath.StartsWith("Assets/Objects/") || assetPath.StartsWith("Assets/Art/"));

    void OnPreprocessTexture()
    {
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool color = name.EndsWith("_Color"), normal = name.EndsWith("_Normal"), town = assetPath.StartsWith("Assets/Art/Town/");
        if (!IsNew || !(color || normal || name.EndsWith("_Mask"))) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = color;
        t.anisoLevel = 8; // 비스듬히 보는 바닥과 벽이 뭉개지지 않게
        t.textureCompression = town ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ; // 멀리서 보는 마을은 더 가볍게
        if (!town || !color || !assetPath.EndsWith(".png")) return;
        t.alphaIsTransparency = t.mipMapsPreserveCoverage = true; // 간판·문·창·차양: 멀어져도 잘린 가장자리가 안 얇아지게
        t.alphaTestReferenceValue = 0.5f;
    }

    void OnPreprocessModel()
    {
        if (!IsNew) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.None;
        m.importAnimation = m.importBlendShapes = m.importVisibility = m.importCameras = m.importLights = false;
        m.importTangents = ModelImporterTangents.CalculateMikk; // 요철을 구울 때와 같은 방식
    }
}
