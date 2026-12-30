using UnityEngine;

// 가까이 가면 물건 위에 이름이 또렷하게 보이고, 멀어지면 바로 사라짐
// 침대·카운터·가판대·모루·작업대·뒷문에 붙어 있음
public class NearLabel : MonoBehaviour
{
    public string label = "물건";
    public float showDistance = 1.5f;   // 이 거리 안이면 보임
    public float height = 0.2f;         // 물건 꼭대기에서 얼마나 위에

    public bool behind;                 // 글자를 물건 너머에 띄움 (위에 올려 둔 것을 가리지 않게. 체스판)

    TextMesh text;
    MeshRenderer textRenderer;
    Bounds bounds;
    float labelY;

    void Start()
    {
        // 물건 크기 (글씨 자리와 거리 재기용)
        bool any = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is MeshRenderer && r.GetComponent<TextMesh>() != null) continue;
            if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
        }
        if (!any) bounds = new Bounds(transform.position, Vector3.one * 0.5f);

        // 씬에 있는 글씨(달력)와 같은 폰트·재질을 써야 한글이 보이고 벽 뒤로 비치지 않음
        var template = FindAnyObjectByType<TextMesh>();
        var go = new GameObject($"NearLabel_{label}"); // 물건 크기가 제각각이라 자식으로 두지 않음 (글씨가 찌그러짐)
        labelY = bounds.max.y + height;
        go.transform.position = new Vector3(bounds.center.x, labelY, bounds.center.z);
        text = go.AddComponent<TextMesh>();
        textRenderer = go.GetComponent<MeshRenderer>();
        if (template != null)
        {
            text.font = template.font;
            textRenderer.sharedMaterial = template.GetComponent<MeshRenderer>().sharedMaterial;
        }
        text.text = label;
        text.anchor = TextAnchor.LowerCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 48;
        text.characterSize = 0.014f;
        text.color = Color.white;
        textRenderer.enabled = false;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || text == null) return;

        float d = Mathf.Sqrt(bounds.SqrDistance(cam.transform.position));
        bool show = d <= showDistance && !AnyWindowOpen(); // 창이 열려 있으면 숨김 (손님·모루를 가리지 않게)
        textRenderer.enabled = show;
        if (!show) return;

        // 자리는 물건에 고정, 방향만 늘 카메라 쪽을 보게
        var t = text.transform;
        Vector3 c = cam.transform.position;
        t.position = Spot(bounds, c, labelY);
        if (behind) t.position = new Vector3(2 * bounds.center.x - t.position.x, labelY, 2 * bounds.center.z - t.position.z);
        Vector3 dir = t.position - c; dir.y = 0;
        if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir);

        // 화면 글자와 겹치는 동안은 숨김: 가운데의 알림 글(155 아래까지), 튜토리얼의 아래쪽 안내 상자. 조준점과 겹치면 조준점을 숨김
        var gm = GameManager.Instance;
        float s = UIScale.S, x = Screen.width / 2f - 350 * s, w = 700 * s;
        var r = CounterGoods.ScreenRect(text.gameObject); // 왼쪽 아래가 0,0
        if (gm.Message != "" && r.Overlaps(new Rect(x, Screen.height / 2f - 155 * s, w, 163 * s)) ||
            !FirstDaysGuide.Done(gm) && r.Overlaps(new Rect(x, 0, w, 140 * s))) textRenderer.enabled = false;
        else if (r.Overlaps(new Rect(Screen.width / 2f - 10 * s, Screen.height / 2f - 10 * s, 20 * s, 20 * s))) coverFrame = Time.frameCount;
    }

    static int coverFrame = -9;
    public static bool CoversCrosshair => Time.frameCount - coverFrame <= 1;

    // 물건에 고정된 글자 자리: 플레이어가 있는 쪽 넓은 면의 가운데 바로 앞 (물건 속에 묻히지 않게)
    public static Vector3 Spot(Bounds b, Vector3 cam, float y)
    {
        var p = new Vector3(b.center.x, y, b.center.z);
        if (b.size.x <= b.size.z + 0.01f) p.x += (cam.x < p.x ? -1 : 1) * (b.extents.x + 0.05f);
        else p.z += (cam.z < p.z ? -1 : 1) * (b.extents.z + 0.05f);
        return p;
    }

    void OnDestroy() { if (text != null) Destroy(text.gameObject); }

    static bool AnyWindowOpen() =>
        TradePanel.IsOpen || AnvilPanel.IsOpen || InventoryWindow.IsOpen || TravelMenu.IsOpen ||
        PauseMenu.IsOpen || WeeklyBill.IsOpen || PanelStation.Current != null;
}
