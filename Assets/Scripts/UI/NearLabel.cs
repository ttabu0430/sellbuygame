using UnityEngine;

// 가까이 가면 물건 위에 이름이 또렷하게 보이고, 멀어지면 바로 사라짐
// 침대·카운터·가판대·모루·작업대·뒷문에 붙어 있음
public class NearLabel : MonoBehaviour
{
    public string label = "물건";
    public float showDistance = 1.5f;   // 이 거리 안이면 보임
    public float height = 0.2f;         // 물건 꼭대기에서 얼마나 위에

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

        // 물건에서 플레이어 쪽 겉면 바로 앞에 두고 (문처럼 얇은 물건 속에 묻히지 않게), 늘 카메라 쪽을 보게
        var t = text.transform;
        Vector3 c = cam.transform.position;
        Vector3 near = new Vector3(Mathf.Clamp(c.x, bounds.min.x, bounds.max.x), labelY, Mathf.Clamp(c.z, bounds.min.z, bounds.max.z));
        Vector3 toCam = c - near; toCam.y = 0;
        t.position = toCam.sqrMagnitude > 0.0001f ? near + toCam.normalized * 0.05f : near;
        Vector3 dir = t.position - c; dir.y = 0;
        if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir);

        // 화면 글자와 겹치는 동안은 숨김: 가운데의 조준점·[E] 안내·알림 글(차례로 8·60·155 아래까지), 튜토리얼의 아래쪽 안내 상자
        var gm = GameManager.Instance;
        float s = UIScale.S, x = Screen.width / 2f - 350 * s, w = 700 * s;
        float low = (gm.Message != "" ? 155 : gm.prompt != "" ? 60 : 8) * s;
        var r = CounterGoods.ScreenRect(text.gameObject); // 왼쪽 아래가 0,0
        if (r.Overlaps(new Rect(x, Screen.height / 2f - low, w, low + 8 * s)) ||
            !FirstDaysGuide.Done(gm) && r.Overlaps(new Rect(x, 0, w, 140 * s))) textRenderer.enabled = false;
    }

    void OnDestroy() { if (text != null) Destroy(text.gameObject); }

    static bool AnyWindowOpen() =>
        TradePanel.IsOpen || AnvilPanel.IsOpen || InventoryWindow.IsOpen || TravelMenu.IsOpen ||
        PauseMenu.IsOpen || WeeklyBill.IsOpen || PanelStation.Current != null;
}
