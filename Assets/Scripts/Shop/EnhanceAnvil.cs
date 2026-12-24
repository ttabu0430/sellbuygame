using System.Collections;
using UnityEngine;

// 강화 모루: E로 모루 화면(AnvilPanel)을 열고, 인벤토리에서 무기를 끌어다 올린 뒤 클릭으로 망치질.
// 한 번 내려칠 때마다 철광석을 쓰고, 확률로 +1 강화 (단계가 오를수록 확률 감소)
public class EnhanceAnvil : Interactable
{
    public Item Slot => slot;
    public bool Swinging => swinging;
    public GameObject Visual => visual;

    // 망치질 결과 (화면에 "깡!" 같은 글자를 띄울 때 씀)
    public enum StrikeResult { Success, Fail, Drop, Destroy, Fake }
    public event System.Action<StrikeResult> OnStrike;

    AudioSource audioSource;
    static AudioClip clang, tink, crash;
    public int maxLevel = 10;
    // 망치질 1번에 드는 골드 = 무기 기본 시세 × CostRate[지금 단계]. 재료·시간 없이 골드만 씀
    // 시세대로 팔 때 기대 이익(부서짐 포함)은 무기 값에 비례: +4가 가장 남고(기본 시세의 약 3.6배), +5는 조금 덜, +6부터는 손해 (비싸게 쳐 주는 손님에게 팔아야 남음)
    // 무기 기본 시세(강화 전 값)의 몇 배인지. 싼 무기는 싸게, 비싼 무기는 비싸게 강화됨 (시세 40 G 무기면 예전 고정 비용 8·23·27·42·61... G와 같음)
    public static readonly float[] CostRate = { 0.2f, 0.55f, 0.7f, 1.05f, 1.5f, 1.5f, 1.6f, 2f, 2.1f, 2.5f };
    public static float RateAt(int level) => CostRate[Mathf.Clamp(level, 0, CostRate.Length - 1)];
    public static int GoldFor(Item item) => item == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(item.recipe.sellPrice * RateAt(item.level)));
    public static string CostText(Item item) => $"{Money.T(GoldFor(item))}";

    [Header("실패 페널티")]
    public int dropStartLevel = 3;      // 이 단계부터 실패 시 하락할 수 있음
    public int dropChanceOnFail = 50;   // 실패했을 때 하락할 확률(%)
    public int destroyStartLevel = 5;   // 이 단계부터 실패 시 파괴될 수 있음
    public int destroyChanceBase = 10;  // 파괴 시작 단계에서 실패 시 파괴 확률(%)
    public int destroyChancePerLevel = 10; // 단계마다 추가되는 파괴 확률(%)

    Item slot;
    GameObject visual;
    Transform hammerPivot;
    bool swinging;

    const float RestAngle = -65f; // 망치를 들어 올린 각도
    const float LiftTime = 0.45f;  // 누운 망치를 들어 올리는 (내려놓는) 시간
    float lift;                   // 0 = 모루 위에 누움, 1 = 들어 올림

    // +0→+1 90%, 단계마다 12%씩 감소, 최저 10% (78 · 66 · 54 · 42 · 30 · 18 · 10%)
    // 평균 망치질: +3 약 4번, +5 약 10번, +7 약 64번 (옛 규칙은 3 · 6.5 · 14번)
    public int Chance => Mathf.Clamp(Mathf.Max(10, 90 - slot.level * 12), 5, 95);

    // 실패했을 때 파괴/하락될 확률 (실패 중에서의 비율)
    int DestroyOnFail => slot.level >= destroyStartLevel
        ? Mathf.Min(100, Mathf.RoundToInt((destroyChanceBase + (slot.level - destroyStartLevel) * destroyChancePerLevel))) : 0;
    int DropOnFail => slot.level >= dropStartLevel ? dropChanceOnFail : 0;

    // 화면에 보여줄 전체 확률
    int FailTotal => 100 - Chance;
    int DestroyTotal => FailTotal * DestroyOnFail / 100;
    int DropTotal => (FailTotal - DestroyTotal) * DropOnFail / 100;

    public string Odds()
    {
        string s = $"성공 {Chance}%";
        if (DropTotal > 0) s += $" · 하락 {DropTotal}%";
        if (DestroyTotal > 0) s += $" · 파괴 {DestroyTotal}%";
        return s;
    }

    void Start()
    {
        BuildHammer();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
        if (clang == null)
        {
            clang = MakeClang("clang", new[] { 1250f, 2030f, 3170f, 4410f }, 7f, 0.5f);
            tink  = MakeClang("tink",  new[] { 1900f, 3400f }, 18f, 0.25f);
            crash = MakeClang("crash", new[] { 700f, 1130f, 1650f, 2470f, 3300f }, 5f, 0.7f, 0.6f);
        }
    }

    public override string GetPrompt() => "[E] 강화 모루 사용";

    public override void Interact()
    {
        if (AnvilPanel.Instance != null && !AnvilPanel.IsOpen) AnvilPanel.Instance.Open(this);
    }

    // 인벤토리에서 끌어 온 아이템을 모루에 올림 (무기만, 모루가 비어 있을 때만)
    public bool Place(Item item)
    {
        var gm = GameManager.Instance;
        if (item.recipe.type != ItemType.Weapon) { gm.ShowMessage("무기만 올릴 수 있어요"); return false; }
        if (slot != null) { gm.ShowMessage("모루에 이미 무기가 있어요. 먼저 회수하세요"); return false; }
        if (swinging) return false;
        gm.RemoveItem(item);
        slot = item;
        Refresh();
        gm.ShowMessage($"{item.Name}을(를) 모루에 올렸어요. 모루를 클릭해서 내려치세요!");
        return true;
    }

    // 망치로 한 번 내려치기
    public void Hit()
    {
        var gm = GameManager.Instance;
        if (swinging || lift < 1f) return; // 망치를 아직 들어 올리는 중
        if (slot == null) { gm.ShowMessage("먼저 인벤토리에서 무기를 끌어다 모루에 올려놓으세요"); return; }
        if (slot.level >= maxLevel) { gm.ShowMessage("더 이상 강화할 수 없어요"); return; }
        int price = GoldFor(slot);
        if (gm.gold < price) { gm.ShowMessage($"돈이 부족해요 (망치질 1번: {Money.T(price)})"); return; }
        // 망치질은 시간이 안 감 (골드만 듦)

        gm.gold -= price;
        if (slot.cost >= 0) slot.cost += price; // 망치질 비용도 들인 돈
        StartCoroutine(Strike());
    }

    // 모루 위 무기를 인벤토리로 회수
    public void Retrieve()
    {
        var gm = GameManager.Instance;
        if (slot == null || swinging) return;
        if (!gm.AddItem(slot)) { gm.ShowMessage("인벤토리에 자리가 없어요"); return; }
        gm.ShowMessage($"{slot.Name}을(를) 회수했어요");
        slot = null;
        Refresh();
    }

    IEnumerator Strike()
    {
        swinging = true;

        // 내려치기
        yield return Rotate(RestAngle, 5f, 0.1f);

        var gm = GameManager.Instance;
        StrikeResult result;
        bool success = !slot.fake && Random.Range(0, 100) < Chance;
        bool destroy = !slot.fake && !success && Random.Range(0, 100) < DestroyOnFail;
        bool drop = !slot.fake && !success && !destroy && Random.Range(0, 100) < DropOnFail;
        if (slot.fake)
        {
            gm.ShowMessage($"와장창! {slot.Name}은(는) 가짜였어요...");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            result = StrikeResult.Fake;
        }
        else if (success)
        {
            slot.level++;
            slot.certified = false; // 단계가 바뀌면 감정서는 무효
            gm.stats.maxEnhance = Mathf.Max(gm.stats.maxEnhance, slot.level);
            gm.ShowMessage($"깡! 강화 성공 → {slot.Name}");
            FirstDaysGuide.React(false, "성공이에요! 망치질 솜씨 좋으신데요?", "깡! 소리가 좋았어요!");
            visual.name = slot.Name;
            StartCoroutine(Punch(visual.transform));
            result = StrikeResult.Success;
        }
        else if ((destroy || drop) && Characters.CeciliaGuards(gm)) // 세실리아 2단계: 부서지거나 단계가 내려갈 때 한 번 막아 줌 (주 1번)
        {
            gm.ShowMessage("팅... 강화 실패. 세실리아가 가르쳐 준 대로 망치를 멈춰서 무기는 그대로예요");
            result = StrikeResult.Fail;
        }
        else if (destroy)
        {
            gm.ShowMessage($"와장창! {slot.Name}이(가) 부서졌어요...");
            FirstDaysGuide.React(true, "앗... 괜찮아요. 드워프님도 처음엔 자주 부수셨대요.");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            gm.stats.shattered++;
            result = StrikeResult.Destroy;
        }
        else if (drop)
        {
            slot.level--;
            slot.certified = false;
            gm.ShowMessage($"강화 실패... 단계 하락 → {slot.Name}");
            FirstDaysGuide.React(false, "아깝다... 다음엔 될 거예요!");
            visual.name = slot.Name;
            result = StrikeResult.Drop;
        }
        else
        {
            gm.ShowMessage("팅... 강화 실패");
            FirstDaysGuide.React(false, "아깝다... 다음엔 될 거예요!", "괜찮아요, 한 번 더 해 봐요!");
            result = StrikeResult.Fail;
        }

        audioSource.pitch = Random.Range(0.93f, 1.07f);
        audioSource.PlayOneShot(result == StrikeResult.Success ? clang
                              : result == StrikeResult.Destroy || result == StrikeResult.Fake ? crash : tink);
        OnStrike?.Invoke(result);
        FirstDaysGuide.Struck(result, slot); // 첫날 밤 강화 수업: 첫 실패·성공에 조수가 설명

        // 다시 들어 올리기
        yield return Rotate(5f, RestAngle, 0.25f);
        swinging = false;
        PoseHammer();
    }

    IEnumerator Rotate(float from, float to, float time)
    {
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            hammerPivot.localEulerAngles = new Vector3(Mathf.Lerp(from, to, t / time), 0, 0);
            yield return null;
        }
        hammerPivot.localEulerAngles = new Vector3(to, 0, 0);
    }

    // 성공하면 무기가 살짝 튀어오름
    IEnumerator Punch(Transform target)
    {
        Vector3 baseScale = target.localScale;
        for (float t = 0; t < 0.2f && target != null; t += Time.deltaTime)
        {
            target.localScale = baseScale * (1f + 0.3f * Mathf.Sin(t / 0.2f * Mathf.PI));
            yield return null;
        }
        if (target != null) target.localScale = baseScale;
    }

    // 파괴 연출: 조각들이 튀어 흩어짐
    void Shatter(Vector3 pos, Color color)
    {
        for (int i = 0; i < 8; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.transform.position = pos + Random.insideUnitSphere * 0.1f;
            piece.transform.localScale = Vector3.one * Random.Range(0.04f, 0.08f);
            piece.transform.rotation = Random.rotation;
            Paint.Set(piece, color);
            var rb = piece.AddComponent<Rigidbody>();
            rb.AddForce((Random.insideUnitSphere + Vector3.up) * 2.5f, ForceMode.Impulse);
            piece.layer = 2; // Ignore Raycast: 조준 방해 안 하도록
            Destroy(piece, 1.5f);
        }
    }

    // 저장 기록에서 되살릴 때: 무기를 모루에 바로 올려 둠
    public void Restore(Item item)
    {
        slot = item;
        Refresh();
    }

    void Refresh()
    {
        if (visual != null) Destroy(visual);
        visual = slot != null ? ItemVisual.PlaceOn(slot, transform) : null;
        if (hammerPivot != null && !swinging) PoseHammer(); // 무기 두께에 맞춰 망치 높이를 다시 맞춤
    }

    // 쇠 두드리는 소리를 코드로 만듦: 여러 높이의 사인파가 빠르게 줄어드는 소리 + 처음의 짧은 잡음
    static AudioClip MakeClang(string name, float[] freqs, float decay, float length, float noise = 0.25f)
    {
        const int rate = 44100;
        int n = (int)(rate * length);
        var data = new float[n];
        var rng = new System.Random(name.GetHashCode());
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float v = 0;
            for (int k = 0; k < freqs.Length; k++)
                v += Mathf.Sin(2 * Mathf.PI * freqs[k] * t) * Mathf.Exp(-t * decay * (1 + k * 0.4f)) / (k + 1);
            v += ((float)rng.NextDouble() * 2 - 1) * noise * Mathf.Exp(-t * 60f);
            data[i] = v * 0.5f;
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // 큰 망치(Resources/Items/Hammer): 손잡이 끝이 원점이고 앞(+Z)으로 1m 뻗어 머리가 달림. 손잡이 끝을 축으로 회전
    void BuildHammer()
    {
        var hammer = Instantiate(Resources.Load<GameObject>("Items/Hammer"));
        hammer.name = "Hammer";
        hammerPivot = hammer.transform;
        PoseHammer();
    }

    // 모루 화면을 열면 누워 있던 망치가 들어 올린 자리로, 닫으면 다시 모루 위로
    // (첫날 밤 강화 수업의 대화 중에는 시간이 멈추므로 unscaled로 움직임)
    void Update()
    {
        float goal = AnvilPanel.IsOpen ? 1f : 0f;
        if (swinging || lift == goal) return;
        lift = Mathf.MoveTowards(lift, goal, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / LiftTime);
        PoseHammer();
    }

    void PoseHammer()
    {
        const float Reach = 1f;        // 손잡이 끝에서 머리 가운데까지
        const float StrikeUp = 0.36f;  // 내려쳤을 때 머리 아래쪽이 무기에 닿는 높이 (검·활처럼 얇은 무기 기준)
        const float Thin = 0.07f;      // 이보다 두꺼운 무기(화살통·가시 방패 등)는 그만큼 위에서 내려침
        Vector3 top = transform.position + Vector3.up * transform.lossyScale.y / 2;
        float t = Mathf.SmoothStep(0, 1, lift);

        // 누운 자세: 머리를 옆으로 눕히고 손잡이 끝은 모루에 닿게 살짝 낮춤. 무기가 놓여 있으면 그 위에 얹음
        float under = 0;
        if (visual != null) foreach (var r in visual.GetComponentsInChildren<Renderer>()) under = Mathf.Max(under, r.bounds.max.y - top.y);
        Vector3 lie = top + new Vector3(0.06f, 0.06f + under, -0.72f);
        hammerPivot.position = Vector3.Lerp(lie, top + new Vector3(0, StrikeUp + Mathf.Max(0, under - Thin), -Reach), t);
        hammerPivot.rotation = Quaternion.Slerp(Quaternion.Euler(-4f, -6f, 90f), Quaternion.Euler(RestAngle, 0, 0), t);
    }
}
