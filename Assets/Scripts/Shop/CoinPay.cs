using System.Collections.Generic;
using UnityEngine;

// 거래가 성사됐을 때 카운터 위로 동전이 오가는 모습 (보여 주기만 함. 돈 계산은 SellCounter가 이미 끝냄)
// 값을 부르는 동안 쌓여 있던 동전(CoinPile)이 있으면 그 동전이 바로 건너가고, 없으면(전당 갚기 등) 내는 쪽에서 날아와 쌓였다가 건너감
public class CoinPay : MonoBehaviour
{
    const float Fly = 0.28f, Spread = 0.35f;             // 카운터로 날아오는 시간, 첫 동전과 마지막 동전의 차이
    const float Hold = 0.2f, Out = 0.3f, OutSpread = 0.25f; // 쌓인 채 멈추는 시간, 가져가는 시간

    // 아직 화면의 돈에 반영하지 않은 돈 (받는 중이면 +, 내는 중이면 -). 화면에는 gold - Pending을 보여 줌
    public static int Pending { get; private set; }

    struct Coin { public Transform t; public Vector3 slot; public Quaternion rot; public float inAt, outAt; }
    readonly List<Coin> coins = new List<Coin>();
    Vector3 from, to;
    Transform payee;    // 돈을 받을 손님. 거래가 끝나면 바로 걸어 나가므로 동전이 따라감
    int amount, left;   // 받으면 +, 내면 - / 아직 반영하지 않은 돈
    float time;
    bool stacked;       // 이미 쌓여 있던 동전

    // top = 카운터 위 물건 놓는 자리, amount = 내가 받으면 +, 내면 -
    public static void Show(Vector3 top, Customer c, int amount)
    {
        bool stacked = CoinPile.HandOver(out int gold, out int silver, out int worth);
        if (amount == 0 || c == null) return;
        var p = new GameObject("CoinPay").AddComponent<CoinPay>();
        Vector3 toCustomer = Forward(top, c);
        Vector3 customer = c.transform.position - toCustomer * 0.35f; customer.y = top.y + 0.3f;
        Vector3 me = top - toCustomer * 0.95f + Vector3.down * 0.05f; // 화면 아래쪽 밖
        p.amount = p.left = amount;
        p.stacked = stacked;
        p.from = amount > 0 ? customer : me;
        p.to = amount > 0 ? me : customer;
        if (amount < 0) p.payee = c.transform;
        Pending += amount;
        if (!stacked || worth != Mathf.Abs(amount)) { gold = CoinPile.GoldCount(Mathf.Abs(amount)); silver = CoinPile.SilverCount(Mathf.Abs(amount)); } // 쌓여 있던 개수 그대로, 금액이 다르면(사례 등) 새로 셈
        p.Build(top, toCustomer, gold, silver);
    }

    // 카운터에서 손님 쪽 방향 (손님이 걸어오는 중이어도 똑바로)
    public static Vector3 Forward(Vector3 top, Customer c)
    {
        var cm = CustomerManager.Instance;
        Vector3 d = (cm != null && cm.spot != null ? cm.spot.position : c.transform.position) - top; d.y = 0;
        return d.normalized;
    }

    void Build(Vector3 top, Vector3 toCustomer, int gold, int silver)
    {
        int n = gold + silver;
        float landed = stacked ? 0 : Spread + Fly;
        for (int i = 0; i < n; i++)
        {
            bool isGold = i < gold;
            var (pos, rot) = CoinPile.Slot(top, toCustomer, isGold, isGold ? i : i - gold, gold);
            float order = n > 1 ? (float)i / (n - 1) : 0;
            var t = Instantiate(CoinPile.Prefab(isGold), stacked ? pos : from, rot, transform).transform;
            t.gameObject.SetActive(stacked);
            coins.Add(new Coin { t = t, slot = pos, rot = rot, inAt = stacked ? -Fly : order * Spread, outAt = landed + Hold + (1 - order) * OutSpread }); // 가져갈 땐 위에 있는 것부터
        }
    }

    void Update()
    {
        time += Time.deltaTime;
        if (payee != null) to = payee.position; // 몸 가운데로 들어가며 사라짐
        int done = 0; // 상대 쪽에 들어간 동전 (낼 때 날아오는 동전은 카운터에 내려놓으면 낸 것)
        bool allOut = true;
        foreach (var c in coins)
        {
            float a = (time - c.inAt) / Fly, b = (time - c.outAt) / Out;
            c.t.gameObject.SetActive(a > 0 && b < 1);
            if (b < 1) allOut = false;
            if (amount > 0 || stacked ? b >= 1 : a >= 1) done++;
            if (a <= 0 || b >= 1) continue;
            if (b <= 0) // 포물선으로 날아와 한 바퀴 돌며 납작하게 내려앉음
            {
                a = Mathf.Clamp01(a);
                c.t.SetPositionAndRotation(Vector3.Lerp(from, c.slot, a) + Vector3.up * (0.22f * 4 * a * (1 - a)), Quaternion.Euler((1 - a) * 360, 0, 0) * c.rot);
            }
            else // 점점 빠르게 끌려감
                c.t.SetPositionAndRotation(Vector3.Lerp(c.slot, to, b * b) + Vector3.up * (0.05f * 4 * b * (1 - b)), c.rot);
        }
        SetLeft(amount - Mathf.RoundToInt((float)amount * done / coins.Count));
        if (allOut) Destroy(gameObject);
    }

    void SetLeft(int v) { Pending += v - left; left = v; }
    void OnDestroy() => SetLeft(0); // 도중에 장면이 바뀌어도 화면의 돈이 틀어지지 않게
}
