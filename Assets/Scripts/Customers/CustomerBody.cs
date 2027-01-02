using System.Collections.Generic;
using UnityEngine;

// 손님 표정: 평소, 흐뭇, 활짝 웃음, 망설임, 놀람, 섭섭함, 화남
public enum Face { Plain, Pleased, Happy, Doubt, Surprised, Sad, Angry }

// 3D 모델이 있는 손님의 몸 (없는 손님은 색 캡슐 그대로): 걸을 땐 걷고, 말할 땐 손짓하고, 기다릴 땐 숨만 쉼
// 모델은 Resources/Customers, 동작 이름은 모든 손님이 같음 (Idle·Walk·Talk·Drink). 새 손님은 Models에 한 줄만 더하면 됨
public class CustomerBody : MonoBehaviour
{
    static readonly Dictionary<string, string> Models = new Dictionary<string, string> { { "농부 한스", "Hans" }, { "농부 마르타", "Marta" } }; // 보이는 이름 → 모델
    const float TurnSpeed = 540f; // 1초에 도는 각도

    Customer owner;
    Animation anim;
    Transform grip, held; // 오른손에서 병 바닥이 놓이는 자리, 든 병
    Vector3 last;

    // 표정마다 모양 값(0~1): 웃음, 찡그림, 입 벌림, 눈썹 올림, 눈썹 찌푸림, 눈썹 안쪽만 올림, 눈꺼풀 내림
    public static readonly string[] Shapes = { "Smile", "Frown", "MouthOpen", "BrowUp", "BrowDown", "BrowSad" };
    public static readonly float[][] Looks =
    {
        new float[] { 0, 0, 0, 0, 0, 0, 0 },
        new float[] { 0.9f, 0, 0, 0.4f, 0, 0, 0 },
        new float[] { 1, 0, 0.85f, 1, 0, 0, 0 },
        new float[] { 0, 0.6f, 0, 0, 0, 0.8f, 0.3f },
        new float[] { 0, 0.2f, 0.6f, 1, 0, 0, 0 },
        new float[] { 0, 1, 0, 0, 0, 1, 0.37f },
        new float[] { 0, 1, 0, 0, 1, 0, 0.39f },
    };
    public const float LidDown = 126f, FaceTime = 4f, FaceSpeed = 7f, BlinkTime = 0.16f; // 눈을 다 감는 각도, 표정이 남는 시간(초)
    readonly float[] now = new float[7];
    readonly List<(SkinnedMeshRenderer r, int shape, int index)> shapes = new List<(SkinnedMeshRenderer, int, int)>();
    readonly List<(Transform bone, Quaternion rest)> lids = new List<(Transform, Quaternion)>();
    Face face;
    float faceUntil, blinkAt;

    public static void Dress(Customer c)
    {
        if (!Models.TryGetValue(c.displayName, out var model)) return;
        var go = Instantiate(Resources.Load<GameObject>("Customers/" + model), c.transform);
        go.transform.localPosition = Vector3.down; // 손님 중심은 바닥에서 1m 위
        c.GetComponent<Renderer>().enabled = false;
        var b = c.body = go.AddComponent<CustomerBody>();
        b.owner = c;
        b.last = c.transform.position;
        b.anim = go.GetComponent<Animation>();
        foreach (var n in new[] { "Idle", "Walk", "Talk", "Angry" }) b.anim[n].wrapMode = WrapMode.Loop;
        b.anim["Happy"].wrapMode = WrapMode.ClampForever; // 처음에 번쩍 벌리는 데가 있어 되풀이하지 않음
        b.anim["Walk"].speed = 1.5f;
        foreach (var t in go.GetComponentsInChildren<Transform>()) 
        {
            if (t.name == "Grip_R") b.grip = t;
            if (t.name.StartsWith("Lid_")) b.lids.Add((t, t.localRotation));
            if (t.TryGetComponent<SkinnedMeshRenderer>(out var r))
                for (int i = 0; i < Shapes.Length; i++)
                    if (r.sharedMesh.GetBlendShapeIndex(Shapes[i]) is int k && k >= 0) b.shapes.Add((r, k, i));
        }
        b.blinkAt = Time.time + 1f;
        b.transform.rotation = Quaternion.LookRotation(Vector3.left);
        b.anim.Play("Idle");
    }

    void Update()
    {
        var step = owner.transform.position - last;
        last = owner.transform.position;
        step.y = 0;
        bool walking = step.sqrMagnitude > 1e-8f;
        if (Time.deltaTime > 0) anim.CrossFade(walking ? "Walk" : Gesture() ?? (owner.Speaking ? "Talk" : "Idle"), 0.25f);
        if (held == null && anim["Drink"].enabled) anim["Drink"].weight -= Time.deltaTime * 4f; // 병을 내려놓으면 오른팔을 풂
        if (anim["Drink"].weight <= 0) anim["Drink"].enabled = false;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(walking ? step : Vector3.left), TurnSpeed * Time.deltaTime); // 서 있을 땐 가게 쪽(-X)
    }

    // 크게 기쁘거나 화나면 몸으로도 보여 줌 (병을 든 채로는 팔짱을 못 낌)
    string Gesture() => held != null ? null : face == Face.Happy ? "Happy" : face == Face.Angry ? "Angry" : null;

    // 표정을 지음. 잠시 뒤 평소 얼굴로 돌아오고, 떠날 때(stay)는 그대로 감
    public void Show(Face f, bool stay = false)
    {
        face = f;
        if (f == Face.Happy) anim["Happy"].time = 0;
        faceUntil = stay ? float.MaxValue : Time.time + FaceTime;
    }

    void MoveFace()
    {
        if (Time.time > faceUntil) face = Face.Plain;
        for (int i = 0; i < now.Length; i++) now[i] = Mathf.Lerp(now[i], Looks[(int)face][i], 1 - Mathf.Exp(-FaceSpeed * Time.deltaTime));
        float talk = owner.Speaking ? 0.55f * Mathf.PerlinNoise(Time.time * 7f, 0) * Mathf.Abs(Mathf.Sin(Time.time * 9f)) : 0; // 말할 땐 입을 오물거림
        foreach (var s in shapes) s.r.SetBlendShapeWeight(s.index, 100 * Mathf.Clamp01(s.shape == 2 ? Mathf.Max(now[2], talk) : now[s.shape]));
        if (Time.time > blinkAt + BlinkTime) blinkAt = Time.time + Random.Range(2f, 5f);
        float blink = Time.time > blinkAt ? Mathf.Clamp01(1.6f * Mathf.Sin((Time.time - blinkAt) / BlinkTime * Mathf.PI)) : 0; // 다 감은 채 잠깐 머묾
        foreach (var l in lids) l.bone.localRotation = l.rest * Quaternion.Euler(-LidDown * Mathf.Max(now[6], blink), 0, 0);
    }

    // 병나발: 병을 오른손에 쥐고 k만큼 입으로 가져감 (0 들고 있음, 1 입에 댐). 오른팔만 움직여 걷기·말하기와 함께 됨
    public void Hold(Transform bottle, float k)
    {
        var s = anim["Drink"];
        if (held == null)
        {
            s.layer = 1; s.speed = 0; s.wrapMode = WrapMode.ClampForever;
            s.AddMixingTransform(grip.parent.parent.parent.parent); // 어깨부터 손끝까지
            held = bottle;
        }
        s.enabled = true; s.weight = 1; // 다른 동작으로 넘어갈 때 꺼지기도 해서 늘 켜 둠
        s.normalizedTime = k;
    }

    void LateUpdate()
    {
        MoveFace();
        if (held != null) held.SetPositionAndRotation(grip.position, Quaternion.FromToRotation(Vector3.up, grip.up) * transform.rotation);
    }
}
