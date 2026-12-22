using UnityEngine;

// 코드로 만든 물체(손님·드워프·조수·망치·지도·물건 모형 등)에 색을 입힘
// CreatePrimitive가 붙여 주는 기본 머티리얼은 빌드에서 셰이더가 빠져 분홍색으로 나옴
// → 씬 물체들이 쓰는 URP Lit 셰이더로 새 머티리얼을 만들어 입힘
public static class Paint
{
    static Shader lit;

    public static void Set(GameObject go, Color color)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { r.material.color = color; return; }
        var m = new Material(lit);
        m.SetColor("_BaseColor", color);
        r.material = m;
    }
}
