using System.Collections.Generic;
using UnityEngine;

// 아이템 겉모습 만들기: 진열대·모루 위에 올렸을 때
// 모델이 있는 아이템은 Resources/Items의 모델을, 아직 없는 아이템은 임시 도형을 씀
public static class ItemVisual
{
    // 새 모델을 만들면 여기에 한 줄 추가 (아이템 이름 → Resources/Items 안의 파일 이름)
    static readonly Dictionary<string, string> Models = new Dictionary<string, string>
    {
        { "검",        "Sword" },
        { "단검",      "Dagger" },
        { "활",        "Bow" },
        { "양초 묶음", "Candles" },
        { "밧줄",      "Rope" },
    };

    // 스테이션 위에 올려놓은 모습
    public static GameObject PlaceOn(Item item, Transform station)
    {
        Vector3 top = station.position + Vector3.up * (station.lossyScale.y / 2);
        if (Models.TryGetValue(item.recipe.name, out var file))
        {
            var model = Resources.Load<GameObject>("Items/" + file);
            if (model != null)
            {
                // 앞면이 방 가운데를 보고(진열대는 동쪽 벽, 모루는 서쪽 벽), 긴 물건은 살짝 비스듬하게. 원점이 바닥이라 윗면에 그대로 놓음
                var placed = Object.Instantiate(model, top, Quaternion.Euler(0, station.position.x > 0 ? 285 : 75, 0));
                placed.name = item.Name;
                return placed;
            }
        }

        var go = CreateShape(item, 2f);
        // 세로로 긴 물건(활 등)은 눕혀서 올려놓기
        var s = item.recipe.modelScale;
        if (s.y > s.x && s.y > s.z && item.recipe.modelRotation == Vector3.zero)
            go.transform.eulerAngles = new Vector3(90, 0, 0);
        go.transform.position = top + Vector3.up * 0.15f;
        return go;
    }

    static GameObject CreateShape(Item item, float size)
    {
        var go = GameObject.CreatePrimitive(item.recipe.shape);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = item.Name;
        go.transform.localScale = item.recipe.modelScale * size;
        go.transform.localEulerAngles = item.recipe.modelRotation;
        Paint.Set(go, item.recipe.color);
        return go;
    }
}
