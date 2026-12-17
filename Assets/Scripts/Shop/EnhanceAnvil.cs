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
    public enum StrikeResult { Success, Fail, Drop, Destroy, Fake, Evolve, Mutate, EvolveFail, Great }
    public event System.Action<StrikeResult> OnStrike;

    AudioSource audioSource;
    static AudioClip clang, tink, crash;
    public int maxLevel = 10;
    // 망치질 1번에 드는 재료 (지금 단계별). 높은 단계일수록 철광석이 더 들고, +3부터 마력석도 듦
    // 평균 완성 비용(일반 상점 묶음값 기준) 대비 시세: 검 +1 약 2배 · +2 약 1.4배 · +3 약 1.3배 · +5 약 0.6배 (+4부터는 비싸게 쳐 주는 손님에게 팔아야 남음)
    public static readonly int[] OrePerStrike  = { 2, 2, 3, 3, 4, 4, 5, 5, 6, 6 };
    public static readonly int[] ManaPerStrike = { 0, 1, 1, 2, 3, 3, 3, 4, 4, 5 };
    public static int OreAt(int level) => OrePerStrike[Mathf.Clamp(level, 0, OrePerStrike.Length - 1)];
    public static int ManaAt(int level) => ManaPerStrike[Mathf.Clamp(level, 0, ManaPerStrike.Length - 1)];
    public static string CostText(int level) => ManaAt(level) > 0 ? $"철광석 {OreAt(level)} · 마력석 {ManaAt(level)}" : $"철광석 {OreAt(level)}";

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

    // +0→+1 90%, 단계마다 12%씩 감소, 최저 10% (78 · 66 · 54 · 42 · 30 · 18 · 10%)
    // 평균 망치질: +3 약 4번, +5 약 10번, +7 약 64번 (옛 규칙은 3 · 6.5 · 14번)
    // 무기 특성(가벼운·행운의·불안정한 …)이 있으면 더하거나 뺌
    public int Chance => Mathf.Clamp(Mathf.Max(10, 90 - slot.level * 12) + (WeaponEvolution.TraitOf(slot)?.strike ?? 0) + Achievements.StrikeBonus, 5, 95);

    // 실패했을 때 파괴/하락될 확률 (실패 중에서의 비율)
    int DestroyOnFail => slot.level >= destroyStartLevel
        ? Mathf.Min(100, Mathf.RoundToInt((destroyChanceBase + (slot.level - destroyStartLevel) * destroyChancePerLevel)
                                           * (WeaponEvolution.TraitOf(slot)?.destroy ?? 1f))) : 0;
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

    // 진화 촉매: 가방에 그대로 두고 가리키기만 함 (진화를 시도할 때 가방에서 빠짐)
    public Item Catalyst => catalyst != null && GameManager.Instance.Owns(catalyst) ? catalyst : null;
    Item catalyst;

    // 인벤토리에서 끌어 온 아이템을 모루에 올림 (무기만, 모루가 비어 있을 때만)
    public bool Place(Item item)
    {
        var gm = GameManager.Instance;
        // 진화가 필요한 무기가 올라가 있으면, 끌어 온 아이템을 촉매로 고름
        if (slot != null && WeaponEvolution.NeedsEvolution(slot) && item != slot)
        {
            if (WeaponEvolution.FamilyOf(item) == null) { gm.ShowMessage("촉매로 쓸 수 없어요 (마법북·스크롤·보물·몬스터 전리품)"); return false; }
            catalyst = item;
            var to = WeaponEvolution.Result(slot, item);
            gm.ShowMessage($"촉매: {item.Name} → {(to != null ? to.name : "?")}");
            return false; // 가방에 그대로 둠
        }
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
        if (swinging) return;
        if (slot == null) { gm.ShowMessage("먼저 인벤토리에서 무기를 끌어다 모루에 올려놓으세요"); return; }
        if (slot.level >= maxLevel) { gm.ShowMessage("더 이상 강화할 수 없어요"); return; }
        if (WeaponEvolution.NeedsEvolution(slot)) { Evolve(); return; }
        int ore = OreAt(slot.level), mana = ManaAt(slot.level);
        if (gm.Stock("철광석") < ore || gm.Stock("마력석") < mana) { gm.ShowMessage($"재료가 부족해요 (망치질 1번: {CostText(slot.level)})"); return; }
        if (!gm.SpendTime(GameManager.StrikeMinutes)) return; // 망치질 1번 5분

        gm.AddStock("철광석", -ore);
        if (mana > 0) gm.AddStock("마력석", -mana);
        if (slot.cost >= 0) slot.cost += ore * gm.MaterialPrice("철광석") + mana * gm.MaterialPrice("마력석"); // 망치질 재료값도 들인 돈
        StartCoroutine(Strike());
    }

    // 진화 확률 (화면 표시용). 촉매가 없으면 빈 문자열
    public string EvolveOdds()
    {
        var c = Catalyst;
        if (slot == null || c == null) return "";
        int ok = WeaponEvolution.Chance(slot, c);
        int fail = 100 - ok;
        int destroy = fail * WeaponEvolution.DestroyOnFail(slot) / 100;
        int drop = (fail - destroy) * WeaponEvolution.DropOnFail(slot) / 100;
        string s = $"진화 {ok}% (변이 {WeaponEvolution.MutateChance(slot)}% 포함)";
        int omen = WeaponEvolution.OmenOf(c);
        if (omen != 0) s += omen > 0 ? " · 오늘 길일!" : " · 오늘 흉일…";
        if (drop > 0) s += $" · 하락 {drop}%";
        if (destroy > 0) s += $" · 파괴 {destroy}%";
        return s + " · 실패하면 촉매가 사라짐";
    }

    // 촉매를 넣고 진화 시도 (+3 · +6 · +9에서)
    public void Evolve()
    {
        var gm = GameManager.Instance;
        if (swinging || slot == null || !WeaponEvolution.NeedsEvolution(slot)) return;
        var c = Catalyst;
        if (c == null) { gm.ShowMessage("진화가 필요해요! 인벤토리에서 촉매(마법북·스크롤·보물·몬스터 전리품)를 끌어다 모루에 놓으세요"); return; }
        if (!gm.SpendTime(WeaponEvolution.Minutes)) return; // 진화 1번 10분
        gm.RemoveItem(c);
        catalyst = null;
        StartCoroutine(EvolveStrike(c));
    }

    IEnumerator EvolveStrike(Item c)
    {
        swinging = true;
        yield return Rotate(RestAngle, 5f, 0.1f);

        var gm = GameManager.Instance;
        var fam = WeaponEvolution.FamilyOf(c);
        StrikeResult result;
        if (slot.fake)
        {
            gm.ShowMessage($"와장창! {slot.Name}은(는) 가짜였어요... 촉매도 날아갔어요");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            result = StrikeResult.Fake;
        }
        else if (!c.fake && Random.Range(0, 100) < WeaponEvolution.Chance(slot, c))
        {
            bool mutate = Random.Range(0, 100) < WeaponEvolution.MutateChance(slot);
            bool great = Random.Range(0, 100) < WeaponEvolution.GreatChance;
            var to = mutate ? WeaponEvolution.RandomMutant(slot) : WeaponEvolution.Result(slot, c);
            string from = slot.Name;
            int lv = great ? Mathf.Min(maxLevel, slot.level + 1) : slot.level;
            slot = new Item(to, lv) { stolen = slot.stolen, appraised = slot.appraised, trait = slot.trait, cost = GameManager.AddCost(slot.cost, c.cost) }; // 촉매값도 들인 돈
            // 특성: 가끔 붙거나 바뀜 (좋을 수도 나쁠 수도)
            string traitNote = "";
            if (Random.Range(0, 100) < WeaponEvolution.TraitChance)
            {
                var t = WeaponEvolution.RollTrait();
                traitNote = string.IsNullOrEmpty(slot.trait) ? $" · 특성 [{t.name}] 붙음" : t.name == slot.trait ? "" : $" · 특성 [{slot.trait}] → [{t.name}]";
                slot.trait = t.name;
            }
            gm.stats.evolved++;
            if (mutate) gm.stats.mutated++;
            if (WeaponEvolution.StageOf(to) >= 3) gm.stats.evolved3++;
            bool isNew = !gm.evolveSeen.Contains(to.name);
            WeaponEvolution.Discover(gm, to);
            gm.stats.maxEnhance = Mathf.Max(gm.stats.maxEnhance, slot.level);
            gm.ShowMessage((mutate ? $"번쩍!! 변이! {from} → {slot.Name}" : $"번쩍! 진화 성공 → {slot.Name}")
                           + (great ? " · 대성공! +1단계" : "") + traitNote + (isNew ? " · 도감 등록!" : "")
                           + (gm.stats.evolved == 1 ? "\n진화 무기는 경매장에 출품하거나 암시장에 팔 수 있어요 (G 안내서)" : ""), gm.stats.evolved == 1 ? 6f : 4f);
            Refresh();
            StartCoroutine(Punch(visual.transform));
            result = mutate ? StrikeResult.Mutate : great ? StrikeResult.Great : StrikeResult.Evolve;
        }
        else if (Random.Range(0, 100) < WeaponEvolution.DestroyOnFail(slot))
        {
            gm.ShowMessage($"와장창! 진화 실패... {slot.Name}이(가) 부서졌어요");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            gm.stats.shattered++;
            result = StrikeResult.Destroy;
        }
        else if (Random.Range(0, 100) < WeaponEvolution.DropOnFail(slot))
        {
            slot.level--;
            slot.certified = false;
            gm.ShowMessage($"진화 실패... {c.recipe.name}이(가) 타 버리고 단계 하락 → {slot.Name}");
            visual.name = slot.Name;
            result = StrikeResult.Drop;
        }
        else
        {
            gm.ShowMessage(c.fake ? $"치익... {c.recipe.name}은(는) 가짜 촉매였어요" : $"치익... 진화 실패. {c.recipe.name}이(가) 타 버렸어요");
            result = StrikeResult.EvolveFail;
        }

        audioSource.pitch = Random.Range(0.93f, 1.07f);
        audioSource.PlayOneShot(result == StrikeResult.Evolve || result == StrikeResult.Mutate || result == StrikeResult.Great ? clang
                              : result == StrikeResult.Destroy || result == StrikeResult.Fake ? crash : tink);
        OnStrike?.Invoke(result);

        yield return Rotate(5f, RestAngle, 0.25f);
        swinging = false;
    }

    // 모루 위 무기를 인벤토리로 회수
    public void Retrieve()
    {
        var gm = GameManager.Instance;
        if (slot == null || swinging) return;
        if (!gm.AddItem(slot)) { gm.ShowMessage("인벤토리에 자리가 없어요"); return; }
        gm.ShowMessage($"{slot.Name}을(를) 회수했어요");
        slot = null;
        catalyst = null;
        Refresh();
    }

    IEnumerator Strike()
    {
        swinging = true;

        // 내려치기
        yield return Rotate(RestAngle, 5f, 0.1f);

        var gm = GameManager.Instance;
        StrikeResult result;
        if (slot.fake)
        {
            gm.ShowMessage($"와장창! {slot.Name}은(는) 가짜였어요...");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            result = StrikeResult.Fake;
        }
        else if (Random.Range(0, 100) < Chance)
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
        else if (Random.Range(0, 100) < DestroyOnFail)
        {
            gm.ShowMessage($"와장창! {slot.Name}이(가) 부서졌어요...");
            FirstDaysGuide.React(true, "앗... 괜찮아요. 드워프님도 처음엔 자주 부수셨대요.");
            Shatter(visual.transform.position, slot.recipe.color);
            slot = null;
            Refresh();
            gm.stats.shattered++;
            result = StrikeResult.Destroy;
        }
        else if (Random.Range(0, 100) < DropOnFail)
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

        // 다시 들어 올리기
        yield return Rotate(5f, RestAngle, 0.25f);
        swinging = false;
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
            piece.GetComponent<Renderer>().material.color = color;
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
        if (slot != null) visual = ItemVisual.PlaceOn(slot, transform);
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

    // 임시 도형으로 만든 망치: 손잡이 끝을 축으로 회전
    void BuildHammer()
    {
        float top = transform.position.y + transform.lossyScale.y / 2;
        float reach = transform.lossyScale.z / 2 + 0.15f;

        hammerPivot = new GameObject("HammerPivot").transform;
        hammerPivot.position = new Vector3(transform.position.x, top + 0.25f, transform.position.z - reach);
        hammerPivot.rotation = Quaternion.identity;

        var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(handle.GetComponent<Collider>());
        handle.transform.SetParent(hammerPivot, false);
        handle.transform.localPosition = new Vector3(0, 0, reach / 2);
        handle.transform.localEulerAngles = new Vector3(90, 0, 0);
        handle.transform.localScale = new Vector3(0.05f, reach / 2, 0.05f);
        handle.GetComponent<Renderer>().material.color = new Color(0.45f, 0.3f, 0.15f);

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(hammerPivot, false);
        head.transform.localPosition = new Vector3(0, 0, reach);
        head.transform.localScale = new Vector3(0.3f, 0.15f, 0.15f);
        head.GetComponent<Renderer>().material.color = new Color(0.3f, 0.3f, 0.33f);

        hammerPivot.localEulerAngles = new Vector3(RestAngle, 0, 0);
    }
}
