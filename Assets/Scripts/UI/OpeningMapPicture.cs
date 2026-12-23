using UnityEngine;

// 오프닝에서 손에 든 지도 판에 붙이는 그림 (Resources/OpeningMap: 드워프가 엉성하게 그린 약도, 빨간 화살표가 가리키는 주황 지붕이 가게)
public static class OpeningMapPicture
{
    public static void Apply(GameObject map)
    {
        var mat = Resources.Load<Material>("OpeningMap");
        if (mat == null) { Paint.Set(map, new Color(0.85f, 0.78f, 0.6f)); return; } // 그림이 없으면 예전처럼 빈 판
        map.GetComponent<Renderer>().sharedMaterial = mat;
    }
}
