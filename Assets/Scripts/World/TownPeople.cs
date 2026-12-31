using System.Collections.Generic;
using UnityEngine;

// 바깥 사람들
// - 낮에 골목을 걸어 다니는 사람들: 길 점(nodes)과 이어진 길(links)을 따라 목적지를 정해 걷고, 도착하면 잠깐 쉬었다 또 걸음. 밤에는 광장을 떠나 멀어지거나 안 보이면 사라짐
//   거래하는 동안에는 가게 창에서 보이는 광장을 가로질러 오가는 사람이 많아짐
// - 늘 같은 자리에 서 있는 사람들(standing): 씬에서 빈 물체를 옮기면 자리가 바뀜. 나중에 상점이 될 자리
// 겉모습은 손님처럼 임시 캡슐
public class TownPeople : MonoBehaviour
{
    public int count = 24;
    public Vector3[] nodes;       // 길 점
    public int[] links;           // 이어진 점 두 개씩 (a, b, a, b, …)
    public Transform[] standing;  // 고정된 사람 자리

    static readonly Color[] Clothes =
    {
        new Color(0.62f, 0.45f, 0.30f), new Color(0.35f, 0.42f, 0.52f), new Color(0.55f, 0.52f, 0.40f), new Color(0.48f, 0.30f, 0.28f),
        new Color(0.70f, 0.62f, 0.50f), new Color(0.38f, 0.45f, 0.36f), new Color(0.46f, 0.38f, 0.50f),
    };
    static readonly Rect Square = Rect.MinMaxRect(10f, -7f, 22f, 12f); // 가게 창에서 보이는 광장 (목적지로 자주 고름)
    const float SquareChance = 0.55f, CrossChance = 0.85f, TurnBack = 2f; // TurnBack: 나나 손님에게 막혀 이만큼(초) 서 있으면 돌아감

    class Walker { public Transform body; public List<int> path = new List<int>(); public int at; public float speed, rest, side, stuck; public Vector3 dir; }
    readonly List<Walker> walkers = new List<Walker>();
    List<int>[] near;
    int[] from; // 길 찾기에 쓰는 자리
    bool wasNight;

    void Start()
    {
        gameObject.AddComponent<TownTalk>();
        for (int i = 0; standing != null && i < standing.Length; i++)
        {
            var p = Body("Standing_Person", Clothes[(i * 3 + 1) % Clothes.Length], standing[i]);
            p.position = standing[i].position + Vector3.up;
            p.gameObject.AddComponent<StandingPerson>();
        }
        if (nodes == null || nodes.Length < 2) return;
        near = new List<int>[nodes.Length];
        from = new int[nodes.Length];
        for (int i = 0; i < near.Length; i++) near[i] = new List<int>();
        for (int i = 0; i + 1 < links.Length; i += 2) { near[links[i]].Add(links[i + 1]); near[links[i + 1]].Add(links[i]); }
        for (int i = 0; i < count; i++)
        {
            var w = new Walker { body = Body("Passerby", Clothes[i % Clothes.Length], transform), speed = Random.Range(1.1f, 1.7f), side = Random.Range(0.25f, 0.6f) };
            w.body.gameObject.layer = 2; // Ignore Raycast: 창밖을 지나가도 물건 클릭을 안 가로챔. 몸은 부딪힘
            walkers.Add(w);
        }
        ComeOut();
    }

    static Transform Body(string name, Color color, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.localScale = new Vector3(0.8f, 1, 0.8f);
        Paint.Set(go, color);
        return go.transform;
    }

    void ComeOut()
    {
        foreach (var w in walkers)
        {
            w.at = Pick(w);
            w.body.position = nodes[w.at] + Vector3.up;
            w.path.Clear(); w.rest = 0; w.stuck = 0;
            w.body.gameObject.SetActive(true);
        }
    }

    // 창밖을 가로지르는 목적지: 지금 있는 쪽의 반대편 광장 끝
    static bool Across(Vector3 n, bool north) => n.x > 10f && n.x < 20f && (north ? n.z > 6f && n.z < 11f : n.z < -5f && n.z > -8f);

    int Pick(Walker w)
    {
        int n = Random.Range(0, nodes.Length);
        if (TradePanel.IsOpen && Random.value < CrossChance)
        {
            bool north = w.body.position.z < 1f;
            for (int k = 0; k < 200 && !Across(nodes[n], north); k++) n = Random.Range(0, nodes.Length);
            return n;
        }
        if (GameManager.Instance != null && GameManager.Instance.night) // 밤에는 광장을 떠나 집으로
            for (int k = 0; k < 40 && Square.Contains(new Vector2(nodes[n].x, nodes[n].z)); k++) n = Random.Range(0, nodes.Length);
        else if (Random.value < SquareChance)
            for (int k = 0; k < 40 && !Square.Contains(new Vector2(nodes[n].x, nodes[n].z)); k++) n = Random.Range(0, nodes.Length);
        return n;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || walkers.Count == 0) return;
        if (wasNight && !gm.night) ComeOut();
        wasNight = gm.night;
        var cam = Camera.main;
        step = FirstDaysGuide.Talking && !PauseMenu.IsOpen ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : Time.deltaTime;
        foreach (var w in walkers)
        {
            if (!w.body.gameObject.activeSelf) continue;
            if (gm.night && (!InView(cam, w.body.position) || (w.body.position - cam.transform.position).sqrMagnitude > 15 * 15)) { w.body.gameObject.SetActive(false); continue; }
            Walk(w, cam);
        }
    }

    static bool InView(Camera cam, Vector3 p)
    {
        if (cam == null) return false;
        var v = cam.WorldToViewportPoint(p);
        return v.z > 0 && v.x > -0.1f && v.x < 1.1f;
    }

    // 말할 사람 둘 (TownTalk): 화면에 보이고 가리지 않은 사람 가운데 하나와, 그 사람에게서 가장 가까운 사람 (없으면 b는 null). shop: 거래 창이 왼쪽을 가림
    public bool Speakers(bool shop, out Transform a, out Transform b)
    {
        a = b = null;
        var cam = Camera.main;
        if (cam == null) return false;
        var seen = new List<Transform>();
        foreach (var w in walkers)
        {
            if (!w.body.gameObject.activeSelf) continue;
            Vector3 head = w.body.position + Vector3.up * 0.8f, v = cam.WorldToViewportPoint(head);
            if (v.z < 1.5f || v.z > 22 || v.x < (shop ? 0.45f : 0.08f) || v.x > 0.92f || v.y < 0.1f || v.y > 0.88f) continue;
            if (Physics.Linecast(cam.transform.position, head, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            seen.Add(w.body);
        }
        if (seen.Count == 0) return false;
        a = seen[Random.Range(0, seen.Count)];
        float best = 6;
        foreach (var t in seen) { float d = Vector3.Distance(t.position, a.position); if (t != a && d < best) { best = d; b = t; } }
        return true;
    }
    public void Hold(Transform t, float seconds) { var w = t != null ? walkers.Find(x => x.body == t) : null; if (w != null) w.rest = Mathf.Max(w.rest, seconds); }

    float step; // 이번 프레임에 흐른 시간. 조수가 말하는 동안 게임이 멈춰도 창밖 사람들은 계속 걸음 (메뉴를 열면 같이 멈춤)
    void Walk(Walker w, Camera cam)
    {
        if (w.rest > 0) { w.rest -= step; return; }
        if (w.path.Count == 0) { FindPath(w.at, Pick(w), w.path); if (w.path.Count == 0) { w.rest = 1; return; } }
        Vector3 pos = w.body.position, a = nodes[w.at], b = nodes[w.path[0]];
        Vector3 dir = (b - a).normalized, goal = b + Vector3.Cross(Vector3.up, dir) * w.side + Vector3.up; // 오른쪽으로 비켜 걸어서 마주 와도 안 부딪힘
        Vector3 to = goal - pos; to.y = 0;
        if (to.magnitude < 0.05f)
        {
            w.at = w.path[0];
            w.path.RemoveAt(0);
            if (w.path.Count == 0) w.rest = TradePanel.IsOpen ? Random.Range(0f, 1f) : Random.Range(1f, 6f);
            return;
        }
        // 바로 앞에 나나 손님이 있으면 멈춤
        var guest = CustomerManager.Instance != null ? CustomerManager.Instance.Current : null;
        if ((cam != null && Ahead(pos, to, cam.transform.position)) || (guest != null && Ahead(pos, to, guest.transform.position)))
        {
            w.stuck += step;
            if (w.stuck > TurnBack) { int next = w.path[0]; w.path.Clear(); w.path.Add(w.at); w.at = next; w.stuck = 0; } // 돌아섬
            return;
        }
        w.stuck = 0;
        w.dir = to.normalized;
        foreach (var o in walkers) // 같은 쪽으로 가는 앞사람을 뚫고 지나가지 않게
            if (o != w && o.rest <= 0 && o.body.gameObject.activeSelf && Vector3.Dot(o.dir, w.dir) > 0.7f && Ahead(pos, to, o.body.position)) return;
        w.body.position = Vector3.MoveTowards(pos, goal, w.speed * step);
    }

    static bool Ahead(Vector3 pos, Vector3 dir, Vector3 other)
    {
        Vector3 d = other - pos; d.y = 0;
        return d.magnitude < 1.2f && Vector3.Dot(d.normalized, dir.normalized) > 0.4f;
    }

    // 가장 적은 점을 거치는 길
    readonly Queue<int> queue = new Queue<int>();
    void FindPath(int start, int end, List<int> path)
    {
        path.Clear();
        if (start == end) return;
        for (int i = 0; i < from.Length; i++) from[i] = -1;
        from[start] = start;
        queue.Clear(); queue.Enqueue(start);
        while (queue.Count > 0 && from[end] < 0)
        {
            int n = queue.Dequeue();
            foreach (int m in near[n]) if (from[m] < 0) { from[m] = n; queue.Enqueue(m); }
        }
        if (from[end] < 0) return;
        for (int n = end; n != start; n = from[n]) path.Insert(0, n);
    }
}
