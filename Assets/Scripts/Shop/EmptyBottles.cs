using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 빈 병: 사과주를 병째 마시며 온 손님이 거래를 마치면 카운터 앞에 빈 병을 두고 감 → 내가 주워서 모음 → 토요일에 오는 수거 상인이 한 병에 은화 1에 사 감
// - 줍기: 거래 중엔 병을 클릭, 가게 안을 걸을 땐 바라보고 E. 모은 병은 달력 아래 상자에 꽂힘 (인벤토리 칸을 안 차지함)
// - 개수는 GameManager.bottles(모은 것)·bottlesOut(아직 안 주운 것), 저장됨. 여기서는 개수에 맞춰 모습만 놓음
// - 병은 사과주 병 (Resources/Bottles): 손님이 든 것 = CiderOpen(가득 찬 병), 카운터에 두고 간 것·모은 것 = CiderEmpty(빈 병). 상자는 BottleCrate
// CustomerManager가 만듦
public class EmptyBottles : MonoBehaviour
{
    const string Full = "Bottles/CiderOpen", Empty = "Bottles/CiderEmpty", Crate = "Bottles/BottleCrate";
    public const float DrinkerChance = 0.2f;  // 모험가·농부·도적이 병나발을 불며 올 확률
    public const int MaxOut = 6;              // 카운터에 놓일 수 있는 병. 꽉 차면 병나발 손님이 안 옴
    public const int PricePer = 1;            // 수거 상인이 쳐 주는 값 (은화)
    const int Columns = 3, Rows = 3;          // 상자 칸 (다 차면 더 모아도 개수는 계속 셈)
    const float Cell = 0.155f;                // 상자 한 칸 너비 (모델 BottleCrate의 칸과 같게)
    static readonly Vector3 CrateSpot = new Vector3(5.67f, 0f, -3.35f); // 달력 아래 구석

    // 이번 손님이 병나발을 불며 오는가 (CustomerManager.Spawn). 튜토리얼이 끝난 뒤부터
    public static bool Drinks(Customer c, GameManager gm) =>
        FirstDaysGuide.BasicsOver(gm) && gm.bottlesOut < MaxOut && string.IsNullOrEmpty(c.character) && !c.royal && !c.pickup
        && (c.role == CustomerRole.Buyer || c.role == CustomerRole.Seller)
        && (c.typeName == "모험가" || c.typeName == "농부" || c.typeName == "도적") && Random.value < DrinkerChance;

    // 수거 상인이 올 차례인가: 토요일(10월 1일이 일요일이라 7의 배수 날)에 한 번, 모아 둔 병이 있을 때만
    public static bool CollectorComes(GameManager gm) => gm.day % 7 == 0 && gm.bottleDay != gm.day && gm.bottles > 0;

    public static GameObject Make(Transform parent, float scale, bool full = false)
    {
        var go = Instantiate(Resources.Load<GameObject>(full ? Full : Empty), parent);
        go.name = full ? "CiderBottle" : "EmptyBottle";
        go.transform.localScale *= scale;
        return go;
    }

    public static void Collect(Bottle b)
    {
        var gm = GameManager.Instance;
        if (b == null || gm.bottlesOut <= 0) return;
        b.transform.SetParent(null); // 이번 프레임에 다시 안 눌리게
        b.gameObject.SetActive(false);
        Destroy(b.gameObject);
        gm.bottlesOut--;
        gm.bottles++;
        gm.ShowMessage($"빈 병을 주웠어요 (모은 빈 병 {gm.bottles}개)");
    }

    // 카운터에 놓인 병 하나. 걸어 다닐 때는 E로 주움
    public class Bottle : Interactable
    {
        public override string GetPrompt() => "[E] 빈 병 줍기";
        public override void Interact() => Collect(this);
    }

    readonly List<Bottle> outside = new List<Bottle>();
    readonly List<GameObject> pile = new List<GameObject>();
    SellCounter counter;
    Transform crate;
    static EmptyBottles me;
    void Awake() => me = this;
    public static Bounds? CrateBounds => me != null && me.crate != null ? TradePanel.BoundsOf(me.crate.gameObject) : (Bounds?)null; // 조수가 가리킬 자리

    // 손님 앞 창턱의 오른편 (왼편은 손님이 가져온 물건 자리). 한 줄에 3개씩
    Vector3 Slot(int i)
    {
        Vector3 top = CounterGoods.Top(counter), f = CoinPay.Forward(top, null);
        return top + f * (0.83f - i / 3 * 0.24f) + Vector3.up * (i < 3 ? 0.07f : 0.02f) + Vector3.Cross(Vector3.up, f) * (0.55f + i % 3 * 0.2f); // 셋째 병까지 가판대 창에 안 가리게
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (counter == null && (counter = FindAnyObjectByType<SellCounter>()) == null) return;

        outside.RemoveAll(b => b == null || !b.gameObject.activeSelf);
        while (outside.Count > gm.bottlesOut) { Destroy(outside[^1].gameObject); outside.RemoveAt(outside.Count - 1); }
        while (outside.Count < gm.bottlesOut)
        {
            int slot = 0;
            while (outside.Exists(b => b.transform.position == Slot(slot))) slot++; // 비어 있는 첫 자리
            var go = Make(null, 0.6f);
            go.transform.SetPositionAndRotation(Slot(slot), Quaternion.LookRotation(-CoinPay.Forward(CounterGoods.Top(counter), null))); // 병 앞쪽이 내 쪽을 보게
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.18f, 0); box.size = new Vector3(0.24f, 0.38f, 0.24f);
            outside.Add(go.AddComponent<Bottle>());
        }

        if (crate == null) crate = Instantiate(Resources.Load<GameObject>(Crate), CrateSpot, Quaternion.Euler(0, 90, 0)).transform;
        int show = Mathf.Min(gm.bottles, Columns * Rows);
        while (pile.Count > show) { Destroy(pile[^1]); pile.RemoveAt(pile.Count - 1); }
        while (pile.Count < show)
        {
            int i = pile.Count;
            var go = Make(crate, 0.6f);
            go.transform.SetLocalPositionAndRotation(new Vector3((i % Columns - (Columns - 1) / 2f) * Cell, 0.03f, ((Rows - 1) / 2f - i / Columns) * Cell), Quaternion.Euler(0, i * 67, 0));
            pile.Add(go);
        }

        var mouse = Mouse.current;
        if (mouse != null && !CounterGoods.Blocked && mouse.leftButton.wasPressedThisFrame) Collect(Under(mouse.position.ReadValue()));
    }

    Bottle Under(Vector2 at) => outside.Find(b => b != null && CounterGoods.On(b.gameObject, at));

    // 카운터에 놓인 병 위에 이름표 (거래 중에만. 걸어 다닐 때는 E 안내가 나옴)
    void OnGUI()
    {
        if (!TradePanel.IsOpen || PauseMenu.IsOpen || TravelMenu.IsOpen || outside.Count == 0) return;
        GUI.depth = 1;
        UIScale.Apply();
        var mouse = Mouse.current;
        var hover = mouse != null && !CounterGoods.Blocked ? Under(mouse.position.ReadValue()) : null;
        foreach (var b in outside)
            if (b != null) CounterGoods.DrawTag(CounterGoods.ScreenRect(b.gameObject), b == hover ? "빈 병 줍기" : "빈 병", b == hover);
        UIScale.Reset();
    }
}

// 병나발을 부는 손님이 손에 든 병. 걸어오는 동안 계속 마시고, 카운터에서는 가끔 한 모금씩. 거래하고 떠날 때 카운터에 두고 감 (Customer.Leave)
public class DrinkingBottle : MonoBehaviour
{
    static readonly Vector3 Hand = new Vector3(-0.55f, 0.06f, -0.3f), Mouth = new Vector3(-0.55f, 0.5f, 0f); // 손님 몸 기준 (가게 쪽 = -X)
    static readonly Vector3 Neck = new Vector3(0.15f, -0.65f, 0.75f).normalized;  // 마실 때 병목이 향하는 쪽
    static readonly Quaternion Front = Quaternion.Euler(0, -90, 0); // 병 앞쪽이 가게 쪽을 보게
    const float Length = 0.355f * 0.8f; // 병 바닥에서 주둥이까지
    Customer owner;
    float time, up;

    public static void Give(Customer c)
    {
        var d = EmptyBottles.Make(c.transform, 0.8f, true).AddComponent<DrinkingBottle>();
        d.owner = c;
        d.up = 1f;
        d.Pose();
        c.bottle = d;
    }

    void Update()
    {
        time += Time.deltaTime;
        bool drinking = owner.Arrived ? time % 5f > 3.8f : time % 1.6f < 1.25f;
        up = Mathf.MoveTowards(up, drinking ? 1f : 0f, Time.deltaTime * 4f);
        Pose();
    }

    void Pose()
    {
        float k = up * up * (3 - 2 * up);
        if (owner.body != null) { owner.body.Hold(transform, k); return; }
        transform.localPosition = Vector3.Lerp(Hand, Mouth - Neck * Length, k);
        transform.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Neck), k) * Front;
    }
}
