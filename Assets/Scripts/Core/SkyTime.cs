using UnityEngine;

// 시간에 따라 변하는 하늘: 가게 시계(GameManager.clock)를 따라 아침 → 한낮 → 오후 → 노을 → 밤으로 이어짐
// - 하늘·구름 색(ToonSky), 햇빛, 바깥 건물·손님의 색(WorldToon의 _OutsideDim)을 함께 바꿈. 가게 안은 그대로
// - 일찍 문을 닫아도 '밤'이면 밤하늘. 이때는 몇 초에 걸쳐 노을을 지나 어두워짐
public class SkyTime : MonoBehaviour
{
    struct Look
    {
        public float time;                          // 몇 시 (분)
        public Color top, bottom, sun;              // 하늘 위쪽, 지평선, 햇빛 색
        public Vector3 cloud, shade, outside;       // 구름, 구름 그늘, 바깥 색 (1 = 그대로)
        public float sunPower, night;               // 햇빛 세기 (배수), 별·달
        public Look(float hour, Color top, Color bottom, Vector3 cloud, Vector3 shade, Vector3 outside, Color sun, float sunPower, float night)
        { time = hour * 60; this.top = top; this.bottom = bottom; this.cloud = cloud; this.shade = shade; this.outside = outside; this.sun = sun; this.sunPower = sunPower; this.night = night; }
    }

    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Vector3 V(float r, float g, float b) => new Vector3(r, g, b);
    static readonly Color Day = C(1, 0.95f, 0.82f); // 씬의 햇빛 색

    static readonly Look[] Looks =
    {
        new Look(9f,    C(0.24f, 0.60f, 0.98f), C(0.90f, 0.96f, 0.94f), V(1.6f, 1.52f, 1.42f),    V(1.12f, 1.08f, 1.12f),   V(1, 0.98f, 0.94f),      C(1, 0.93f, 0.76f), 1f, 0),    // 아침
        new Look(11f,   C(0.22f, 0.56f, 0.98f), C(0.78f, 0.95f, 1.00f), V(1.6f, 1.6f, 1.6f),      V(1.05f, 1.12f, 1.25f),   V(1, 1, 1),              Day, 1f, 0),                   // 한낮
        new Look(14f,   C(0.22f, 0.56f, 0.98f), C(0.78f, 0.95f, 1.00f), V(1.6f, 1.6f, 1.6f),      V(1.05f, 1.12f, 1.25f),   V(1, 1, 1),              Day, 1f, 0),
        new Look(15.7f, C(0.30f, 0.54f, 0.88f), C(1.00f, 0.88f, 0.62f), V(1.6f, 1.4f, 1.1f),      V(1.1f, 0.9f, 0.8f),      V(1, 0.93f, 0.81f),      C(1, 0.86f, 0.6f), 1f, 0),     // 늦은 오후
        new Look(17f,   C(0.40f, 0.42f, 0.74f), C(1.00f, 0.62f, 0.36f), V(1.5f, 0.85f, 0.55f),    V(0.8f, 0.38f, 0.4f),     V(1, 0.80f, 0.66f),      C(1, 0.68f, 0.42f), 0.9f, 0),  // 노을 (가게 마감)
        new Look(18.2f, C(0.16f, 0.17f, 0.44f), C(0.74f, 0.40f, 0.52f), V(0.5f, 0.24f, 0.36f),    V(0.22f, 0.12f, 0.24f),   V(0.66f, 0.56f, 0.76f),  C(0.8f, 0.6f, 0.75f), 0.55f, 0.35f), // 해 진 뒤
        new Look(19.5f, C(0.05f, 0.08f, 0.24f), C(0.16f, 0.24f, 0.48f), V(0.09f, 0.12f, 0.25f),   V(0.045f, 0.06f, 0.15f),  V(0.36f, 0.43f, 0.70f),  C(0.6f, 0.7f, 1f), 0.35f, 1),   // 밤
    };
    public const float NightTime = 19.5f * 60;

    Material sky; Light sunLight; float power;
    float now = -1;

    void Start()
    {
        if (RenderSettings.skybox != null) RenderSettings.skybox = sky = new Material(RenderSettings.skybox); // 재질 파일을 안 건드리게 복사본으로
        sunLight = RenderSettings.sun;
        if (sunLight != null) power = sunLight.intensity;
    }

    void OnDisable() => Shader.SetGlobalVector("_OutsideDim", Vector4.zero);

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || sky == null) return;
        float goal = gm.night ? Mathf.Max(gm.clock, NightTime) : gm.clock;
        if (now < 0 || goal < now - 1) now = goal; // 처음이거나 다음 날 아침: 바로
        else now = Mathf.MoveTowards(now, goal, Time.deltaTime * (10 + (goal - now) * 0.8f));
        Apply(now);
    }

    void Apply(float time)
    {
        int i = 0;
        while (i < Looks.Length - 2 && time > Looks[i + 1].time) i++;
        Look a = Looks[i], b = Looks[i + 1];
        float t = Mathf.InverseLerp(a.time, b.time, time);
        sky.SetColor("_Top", Color.Lerp(a.top, b.top, t));
        sky.SetColor("_Bottom", Color.Lerp(a.bottom, b.bottom, t));
        sky.SetVector("_Cloud", Vector3.Lerp(a.cloud, b.cloud, t));
        sky.SetVector("_CloudShade", Vector3.Lerp(a.shade, b.shade, t));
        sky.SetFloat("_Night", Mathf.Lerp(a.night, b.night, t));
        Shader.SetGlobalVector("_OutsideDim", Vector3.one - Vector3.Lerp(a.outside, b.outside, t));
        if (sunLight == null) return;
        sunLight.color = Color.Lerp(a.sun, b.sun, t);
        sunLight.intensity = power * Mathf.Lerp(a.sunPower, b.sunPower, t);
    }
}
