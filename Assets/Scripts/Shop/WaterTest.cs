using System.Collections.Generic;
using UnityEngine;

// 물에 넣어 보기: 달걀·후추를 물그릇에 넣어 속 상태를 알아냄 (GoodsQuality.InWater). 옛날에 실제로 쓰던 분별법
//  - 달걀: 신선하면 가라앉아 누움 / 보통은 가라앉지만 한쪽 끝이 들림 / 상하면 뜸
//  - 후추: 진짜는 알갱이가 그대로 / 보통은 먼지가 조금 뜸 / 가짜를 섞은 것은 부서지고 물이 흐려짐
// 넣는 동안에는 몸을 숙여 그릇 속을 내려다보고(Lean), 다 보면 제자리로 돌아옴
// 여기서는 모습만 보여 주고, 다 보이면 SellCounter.WaterDone이 결과를 알림. TradePanel이 만들고, 물건이 바뀌면 치움
// 모델은 Resources/WaterTest (WaterBowl·MurkyBowl = 물이 담긴 그릇, Egg, Peppercorn, PepperCrumbs)
public class WaterTest : MonoBehaviour
{
    const float Come = 0.3f, Drop = 0.35f, Sink = 0.7f, Rest = 0.5f; // 그릇이 놓임, 떨어짐, 가라앉거나 뜸, 결과를 보는 시간
    const float Surface = 0.215f, Bottom = 0.045f;                   // 그릇 바닥에서 잰 물 높이와 안쪽 바닥
    const float EggHalf = 0.082f, EggR = 0.064f, CornR = 0.016f;     // 달걀 반 길이·반지름, 후추 알 반지름

    class Bit { public Transform t; public Vector3 at; public float start, end; public Quaternion rot0, rot1; public bool crumble; }
    readonly List<Bit> bits = new List<Bit>();
    GameObject clear, murky;
    Vector3 spot;
    const float LeanTime = 0.4f, Hold = 1.8f;                         // 몸을 숙이는 시간, 결과를 안 뒤 더 들여다보는 시간
    const float EndTime = Come + Drop + Sink + Rest;
    float time;
    Transform cam; Vector3 camPos, eye; Quaternion camRot, look;
    bool told, muddy;
    System.Action done;

    static GameObject Make(string file, Transform parent) => Instantiate(Resources.Load<GameObject>("WaterTest/" + file), parent);

    // spot = 그릇이 놓일 자리, forward = 손님 쪽
    public static WaterTest Show(Item item, Vector3 spot, Vector3 forward, System.Action done)
    {
        var w = new GameObject("WaterTest").AddComponent<WaterTest>();
        w.spot = spot; w.done = done;
        w.transform.position = spot;
        w.clear = Make("WaterBowl", w.transform);
        if (item.recipe.name == "달걀") w.AddEgg(item.quality); else w.AddPepper(item.quality);
        if (Camera.main != null)
        {
            w.cam = Camera.main.transform; w.camPos = w.cam.localPosition; w.camRot = w.cam.localRotation;
            w.eye = spot + Vector3.up * 0.78f - forward * 0.42f;
            w.look = Quaternion.LookRotation(spot + Vector3.up * 0.1f - w.eye);
        }
        w.Update();
        return w;
    }

    // 치우기: 시점도 바로 되돌림 (Destroy는 프레임 끝에 일어나므로 OnDestroy에 두지 않음)
    public void Clear()
    {
        if (cam != null) { cam.localPosition = camPos; cam.localRotation = camRot; cam = null; }
        Destroy(gameObject);
    }

    void Lean()
    {
        if (cam == null) return;
        float back = time - EndTime - Hold;
        float k = Mathf.SmoothStep(0, 1, back < 0 ? time / LeanTime : 1 - back / LeanTime);
        var up = cam.parent;
        Vector3 from = up != null ? up.TransformPoint(camPos) : camPos;
        Quaternion rot = up != null ? up.rotation * camRot : camRot;
        cam.SetPositionAndRotation(Vector3.Lerp(from, eye, k), Quaternion.Slerp(rot, look, k));
        if (back >= LeanTime) { cam.localPosition = camPos; cam.localRotation = camRot; cam = null; }
    }

    void AddEgg(int q)
    {
        // 모델은 뾰족한 끝이 위로 선 모양. 누운 달걀은 옆으로 눕힘
        var lying = Quaternion.Euler(0, 25, 86);
        float end = q > 0 ? Bottom + EggR : q < 0 ? Surface - EggR * 0.15f : Bottom + EggHalf * 0.94f;
        bits.Add(new Bit { t = Make("Egg", transform).transform, at = Vector3.zero, start = 0.42f, end = end, rot0 = lying, rot1 = q == 0 ? Quaternion.Euler(0, 25, 24) : lying });
    }

    void AddPepper(int q)
    {
        muddy = q < 0;
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, r = 0.018f + 0.0105f * i;
            var at = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            var rot = Quaternion.Euler(i * 47, i * 83, 0);
            bits.Add(new Bit { t = Make("Peppercorn", transform).transform, at = at, start = 0.36f + 0.02f * (i % 4), end = Bottom + CornR, rot0 = Quaternion.identity, rot1 = rot, crumble = muddy });
            if (muddy) { var c = Make("PepperCrumbs", transform).transform; c.gameObject.SetActive(false); bits.Add(new Bit { t = c, at = at * 1.15f, start = -1, end = Surface - 0.004f, rot0 = rot, rot1 = Quaternion.Euler(0, i * 83, 0) }); }
        }
        if (q != 0) return;
        for (int i = 0; i < 6; i++) // 물 위에 뜬 먼지
        {
            float a = i * 1.9f + 0.6f, r = 0.05f + 0.014f * i;
            var t = Make("Peppercorn", transform).transform; t.localScale *= 0.35f;
            bits.Add(new Bit { t = t, at = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), start = 0.40f, end = Surface + 0.002f, rot0 = Quaternion.identity, rot1 = Quaternion.identity });
        }
    }

    void Update()
    {
        time += Time.deltaTime;
        Lean();
        float come = Mathf.Clamp01(time / Come);
        transform.position = spot + Vector3.up * (0.12f * (1 - come) * (1 - come));
        float fall = Mathf.Clamp01((time - Come) / Drop), sink = Mathf.Clamp01((time - Come - Drop) / Sink);
        bool broken = muddy && sink > 0.55f; // 가라앉다가 부서지며 물이 흐려짐
        foreach (var b in bits)
        {
            if (b.start < 0) // 부서진 가루
            {
                b.t.gameObject.SetActive(broken);
                if (!broken) continue;
                float k = Mathf.Clamp01((sink - 0.55f) / 0.45f);
                b.t.localPosition = b.at + Vector3.up * Mathf.Lerp(b.end - 0.03f, b.end, k);
                b.t.localRotation = b.rot1;
                continue;
            }
            b.t.gameObject.SetActive(time > Come && !(b.crumble && broken));
            float y = fall < 1 ? Mathf.Lerp(b.start, Surface, fall * fall) : Mathf.Lerp(Surface, b.end, 1 - (1 - sink) * (1 - sink));
            if (fall >= 1 && b.end > Surface - 0.03f) y -= Mathf.Sin(sink * Mathf.PI * 3) * 0.03f * (1 - sink); // 뜨는 건 출렁이다가 멈춤
            b.t.localPosition = b.at + Vector3.up * y;
            b.t.localRotation = Quaternion.Slerp(b.rot0, b.rot1, sink);
        }
        if (broken && murky == null) { murky = Make("MurkyBowl", transform); clear.SetActive(false); }
        if (!told && time > EndTime) { told = true; done?.Invoke(); }
    }
}
