using UnityEngine;

// 아이템 겉모습(임시 도형) 만들기: 진열대·모루 위에 올렸을 때
public static class ItemVisual
{
    public static GameObject Create(Item item, float size = 1f)
    {
        var go = GameObject.CreatePrimitive(item.recipe.shape);
        Object.Destroy(go.GetComponent<Collider>());
        go.name = item.Name;
        go.transform.localScale = item.recipe.modelScale * size;
        go.transform.localEulerAngles = item.recipe.modelRotation;
        go.GetComponent<Renderer>().material.color = item.recipe.color;
        return go;
    }

    // 스테이션 위에 올려놓은 모습
    public static GameObject PlaceOn(Item item, Transform station)
    {
        var go = Create(item, 2f);
        // 세로로 긴 물건(활 등)은 눕혀서 올려놓기
        var s = item.recipe.modelScale;
        if (s.y > s.x && s.y > s.z && item.recipe.modelRotation == Vector3.zero)
            go.transform.eulerAngles = new Vector3(90, 0, 0);
        go.transform.position = station.position + Vector3.up * (station.lossyScale.y / 2 + 0.15f);
        return go;
    }
}
