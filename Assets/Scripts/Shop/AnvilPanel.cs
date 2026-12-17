using UnityEngine;
using UnityEngine.InputSystem;

// 강화 모루 화면: 모루에서 E로 열면 모루를 내려다보는 시점으로 고정하고 인벤토리를 띄움
//  1) 인벤토리에서 무기를 끌어다 화면의 모루 위에 놓기
//  2) 모루를 클릭(또는 Space)하면 망치로 깡! 내려침
//  3) '무기 회수'로 인벤토리에 돌려놓고, '나가기'로 끝냄
public class AnvilPanel : MonoBehaviour
{
    public static AnvilPanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    public float viewDistance = 2.3f;   // 모루에서 떨어져 서는 거리
    public float lookAbove = 0.2f;      // 모루 윗면보다 이만큼 위를 봄 (들어 올린 망치까지 보이게)

    EnhanceAnvil anvil;
    Renderer label;                     // '강화 모루' 글자: 화면을 가리므로 모루 화면에선 숨김
    public const float PanelRight = 20 + 480;  // 패널 오른쪽 끝 (조수 대화 상자를 이 오른쪽에 둠)
    Rect panelRect;                     // 패널 영역 (1920×1080 기준) - 여기 클릭은 망치질로 안 침

    // 망치질할 때 모루 위에 잠깐 뜨는 글자
    string popText;
    Color popColor;
    float popTime;

    void Awake() { Instance = this; IsOpen = false; }
    void OnDestroy() { IsOpen = false; InventoryWindow.DropOutside = null; }

    public void Open(EnhanceAnvil target)
    {
        anvil = target;
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 모루 옆에 서서 모루 윗면을 내려다봄 (망치가 옆모습으로 보이도록 동쪽에서)
        var player = FindAnyObjectByType<PlayerController>();
        Vector3 a = anvil.transform.position;
        float top = a.y + anvil.transform.lossyScale.y / 2;
        if (player != null)
            player.StandAndLook(new Vector3(a.x + viewDistance, player.transform.position.y, a.z), new Vector3(a.x, top + lookAbove, a.z));
        var tm = anvil.GetComponentInChildren<TextMesh>();
        if (tm != null) { label = tm.GetComponent<Renderer>(); label.enabled = false; }

        anvil.OnStrike += ShowPop;
        InventoryWindow.DropOutside = TryDropOnAnvil;
        GameManager.Instance.ShowMessage("인벤토리에서 무기를 끌어다 모루 위에 놓으세요");
    }

    // Esc: 모루 위에 무기가 있으면 먼저 회수, 없으면 모루 창을 닫음
    // (인벤토리에 자리가 없어 회수하지 못하면 무기는 모루에 둔 채 닫음 — '나가기'와 같음)
    public void Back()
    {
        if (anvil != null && anvil.Swinging) return;
        if (anvil != null && anvil.Slot != null) { anvil.Retrieve(); if (anvil.Slot == null) return; }
        Close();
    }

    public void Close()
    {
        if (anvil != null) anvil.OnStrike -= ShowPop;
        if (label != null) label.enabled = true;
        InventoryWindow.DropOutside = null;
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 인벤토리 창 밖에 아이템을 놓았을 때: 놓은 곳이 모루 근처면 모루에 올림
    bool TryDropOnAnvil(Item item, Vector2 screenPos)
    {
        if (!OverAnvil(screenPos)) return false;
        return anvil.Place(item);
    }

    // 화면 좌표(왼쪽 아래 원점)가 모루 위인지: 모루에 맞거나, 화면에서 모루 중심과 가까우면 인정
    bool OverAnvil(Vector2 screenPos)
    {
        var cam = Camera.main;
        if (cam == null) return false;
        if (Physics.Raycast(cam.ScreenPointToRay(screenPos), out var hit, 10f)
            && hit.collider.GetComponentInParent<EnhanceAnvil>() == anvil) return true;
        Vector3 c = cam.WorldToScreenPoint(anvil.transform.position);
        return c.z > 0 && Vector2.Distance(screenPos, c) < Screen.height * 0.18f;
    }

    void Update()
    {
        if (!IsOpen || PauseMenu.IsOpen || EvolutionGuide.IsOpen || Achievements.IsOpen) return;
        var mouse = Mouse.current;
        var kb = Keyboard.current;

        bool hit = kb != null && kb.spaceKey.wasPressedThisFrame;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !InventoryWindow.Dragging)
        {
            Vector2 p = mouse.position.ReadValue();
            Vector2 gui = new Vector2(p.x, Screen.height - p.y) / UIScale.S; // IMGUI 좌표(1920×1080 기준)
            bool onUi = panelRect.Contains(gui) || InventoryWindow.Over(gui);
            if (!onUi && OverAnvil(p)) hit = true;
        }
        if (hit) anvil.Hit();
    }

    void ShowPop(EnhanceAnvil.StrikeResult r)
    {
        popTime = Time.time + 0.8f;
        switch (r)
        {
            case EnhanceAnvil.StrikeResult.Success: popText = $"깡! +{anvil.Slot.level}"; popColor = new Color(1f, 0.85f, 0.3f); break;
            case EnhanceAnvil.StrikeResult.Fail:    popText = "팅…";                     popColor = new Color(0.8f, 0.8f, 0.85f); break;
            case EnhanceAnvil.StrikeResult.Drop:    popText = $"팅… -1";                 popColor = new Color(1f, 0.55f, 0.3f); break;
            case EnhanceAnvil.StrikeResult.Evolve:    popText = "진화!";                    popColor = new Color(0.5f, 1f, 0.9f); break;
            case EnhanceAnvil.StrikeResult.Mutate:    popText = "변이!!";                   popColor = new Color(1f, 0.5f, 1f); break;
            case EnhanceAnvil.StrikeResult.Great:     popText = "대성공!!";                 popColor = new Color(1f, 0.95f, 0.4f); break;
            case EnhanceAnvil.StrikeResult.EvolveFail: popText = "치익…";                 popColor = new Color(0.7f, 0.7f, 0.75f); break;
            default:                                popText = "와장창!";                  popColor = new Color(1f, 0.3f, 0.3f); break;
        }
    }

    void OnGUI()
    {
        if (!IsOpen || PauseMenu.IsOpen || anvil == null) return;
        var gm = GameManager.Instance;
        UIScale.Apply();

        // 모루 위 "깡!" 글자 (위로 떠오르며 사라짐)
        if (Time.time < popTime && Camera.main != null)
        {
            Vector3 sp = Camera.main.WorldToScreenPoint(anvil.transform.position + Vector3.up * 0.4f);
            float k = 1 - (popTime - Time.time) / 0.8f;
            var pos = new Vector2(sp.x, Screen.height - sp.y) / UIScale.S + Vector2.up * (-80 * k);
            var st = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            popColor.a = 1 - k * k;
            GUI.color = new Color(0, 0, 0, popColor.a * 0.6f);
            GUI.Label(new Rect(pos.x - 197, pos.y - 37, 400, 80), popText, st);
            GUI.color = popColor;
            GUI.Label(new Rect(pos.x - 200, pos.y - 40, 400, 80), popText, st);
            GUI.color = Color.white;
        }

        panelRect = new Rect(20, 100, 480, 780);
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.DrawTexture(panelRect, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        var body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        var gold = new GUIStyle(body) { normal = { textColor = new Color(1f, 0.9f, 0.6f) } };
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 20 };

        float x = panelRect.x + 20, w = panelRect.width - 40, y = panelRect.y + 16;
        GUI.Label(new Rect(x, y, w, 36), "강화 모루", title);
        GUI.Label(new Rect(x, y + 8, w, 26), $"진화 도감 {gm.evolveSeen.Count} / {WeaponEvolution.All.Count}", new GUIStyle(body) { fontSize = 15, alignment = TextAnchor.UpperRight }); y += 40;
        GUI.Label(new Rect(x, y, w, 24), $"오늘의 길흉 · 길: {WeaponEvolution.LuckyToday(gm.day).name} (+{WeaponEvolution.OmenBonus}%) · 흉: {WeaponEvolution.UnluckyToday(gm.day).name} (-{WeaponEvolution.OmenBonus}%)", new GUIStyle(body) { fontSize = 14, normal = { textColor = new Color(0.9f, 0.8f, 1f) } }); y += 30;

        var slot = anvil.Slot;
        if (slot == null)
        {
            GUI.Label(new Rect(x, y, w, 80), "인벤토리에서 강화할 무기를\n끌어다 모루 위에 놓으세요", body);
            y += 90;
        }
        else
        {
            GUI.Label(new Rect(x, y, w, 30), slot.Name, new GUIStyle(body) { fontSize = 24, fontStyle = FontStyle.Bold }); y += 34;
            var evo = WeaponEvolution.InfoOf(slot.recipe);
            string line = evo == null ? "기본 무기" : evo.mutant ? "변이 무기 (완성형)" : $"{evo.stage}차 진화 · {evo.family.name} 계열{(evo.pure && evo.stage == 3 ? " · 순혈" : "")}";
            GUI.Label(new Rect(x, y, w, 26), $"{line} · 시세 {slot.SellPrice} G", body); y += 30;
            var trait = WeaponEvolution.TraitOf(slot);
            if (trait != null) { GUI.Label(new Rect(x, y, w, 24), $"특성 [{trait.name}]: {trait.desc}", new GUIStyle(body) { fontSize = 15, normal = { textColor = new Color(0.75f, 0.9f, 1f) } }); y += 26; }
            if (WeaponEvolution.NeedsEvolution(slot))
            {
                int next = WeaponEvolution.StageOf(slot.recipe) + 1;
                GUI.Label(new Rect(x, y, w, 26), $"{next}차 진화가 필요해요!", new GUIStyle(gold) { fontStyle = FontStyle.Bold }); y += 30;
                var c = anvil.Catalyst;
                if (c == null)
                {
                    GUI.Label(new Rect(x, y, w, 120), "인벤토리에서 촉매를 끌어다 모루에 놓으세요\n마법북·스크롤 → 속성 / 몬스터 전리품 → 몬스터 계열\n보물 → 장식 / 유통 금지 물건 → 저주\n특정 두 계열은 2차에서 특수 조합, 3차에 전설 전리품은 고유 무기", new GUIStyle(body) { fontSize = 15 });
                    y += 104;
                }
                else
                {
                    var to = WeaponEvolution.Result(slot, c);
                    GUI.Label(new Rect(x, y, w, 50), $"촉매: {c.Name}\n→ {(to != null ? to.name : "?")} (시세 약 {(to != null ? Mathf.RoundToInt(to.sellPrice * Item.LevelFactor(slot.level)) : 0)} G)", body); y += 54;
                    GUI.Label(new Rect(x, y, w, 50), anvil.EvolveOdds(), new GUIStyle(gold) { fontSize = 15 }); y += 50;
                }
            }
            else
            {
                GUI.Label(new Rect(x, y, w, 26), slot.level >= anvil.maxLevel ? "최대 강화!" : anvil.Odds(), gold); y += 34;
                if (WeaponEvolution.StageOf(slot.recipe) < WeaponEvolution.FinalStage)
                {
                    GUI.Label(new Rect(x, y, w, 26), $"+{(WeaponEvolution.StageOf(slot.recipe) + 1) * WeaponEvolution.StageEvery}에서 진화가 필요해요", new GUIStyle(body) { fontSize = 15 }); y += 28;
                }
            }
        }

        bool evolving = slot != null && WeaponEvolution.NeedsEvolution(slot);
        if (evolving)
            GUI.Label(new Rect(x, y, w, 26), $"진화 1번: 촉매 1개 · {WeaponEvolution.Minutes}분 (지금 {GameManager.ClockText(gm.clock)})", body);
        else
            GUI.Label(new Rect(x, y, w, 26), $"망치질 1번: {EnhanceAnvil.CostText(slot != null ? slot.level : 0)} · {GameManager.StrikeMinutes}분", body);
        y += 30;
        GUI.Label(new Rect(x, y, w, 24), $"보유: 철광석 {gm.Stock("철광석")} · 마력석 {gm.Stock("마력석")} · 지금 {GameManager.ClockText(gm.clock)}", new GUIStyle(body) { fontSize = 15 }); y += 28;
        GUI.Label(new Rect(x, y, w, 30), "모루를 클릭하거나 Space를 눌러 망치로 내려치세요", new GUIStyle(body) { fontSize = 15 }); y += 34;

        GUI.enabled = slot != null && !anvil.Swinging;
        if (GUI.Button(new Rect(x, y, w, 50), evolving ? "진화 시도" : "망치로 내려치기", btn)) anvil.Hit();
        y += 60;
        if (GUI.Button(new Rect(x, y, w, 50), "무기 회수", btn)) anvil.Retrieve();
        GUI.enabled = true;
        y += 60;

        if (!string.IsNullOrEmpty(gm.Message))
            GUI.Label(new Rect(x, y, w, 60), gm.Message, new GUIStyle(body) { normal = { textColor = new Color(0.7f, 1f, 0.7f) } });

        if (GUI.Button(new Rect(x, panelRect.yMax - 122, w, 46), "진화 안내서 (G)", btn)) EvolutionGuide.Open();
        if (GUI.Button(new Rect(x, panelRect.yMax - 66, w, 50), "나가기", btn)) Close();
        UIScale.Reset();
    }
}
