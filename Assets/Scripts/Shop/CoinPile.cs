using System.Collections.Generic;
using UnityEngine;

// 내가 부르고 있는 금액만큼 물건 오른쪽에 쌓여 있는 동전. 금액을 바꾸면 동전이 하나씩 더해지거나 빠짐
// 금화 = Money.Gold(은화 10), 은화 = 1. 금화와 은화는 각각 Max개까지만 보여 줌
public class CoinPile : MonoBehaviour
{
    public const int Max = 30;
    const int Stack = 5;                       // 한 줄에 쌓는 개수
    const float Thick = 0.0265f, Gap = 0.128f; // 동전 두께, 줄 사이 간격
    const float Side = 0.46f;                  // 물건 가운데에서 오른쪽으로
    const float Drop = 0.2f, Leave = 0.18f, Each = 0.03f, Height = 0.28f;

    static CoinPile live;
    class Coin { public Transform t; public Vector3 slot, now; public Quaternion rot; public float at; }
    readonly List<Coin> gold = new List<Coin>(), silver = new List<Coin>(), going = new List<Coin>();
    Vector3 top, toCustomer, payer; // 물건 놓는 자리, 손님 쪽 방향, 돈 내는 쪽 (빠지는 동전이 돌아가는 곳)

    public static GameObject Prefab(bool isGold) => Resources.Load<GameObject>(isGold ? "Coins/GoldCoin" : "Coins/SilverCoin");
    public static int GoldCount(int amount) => Mathf.Min(amount / Money.Gold, Max);
    public static int SilverCount(int amount) => amount % Money.Gold;

    // i번째 동전 자리: 금화는 두 줄씩 뒤로 늘어나고, 은화는 금화 바로 오른쪽 (gold = 함께 놓인 금화 수). 넘치면 뒤로. 조금씩 삐뚤게 (번호마다 정해져 있어 다시 그려도 같은 자리)
    public static (Vector3 pos, Quaternion rot) Slot(Vector3 top, Vector3 toCustomer, bool isGold, int i, int gold)
    {
        int stack = i / Stack, h = i % Stack, col = isGold ? stack % 2 : Mathf.Min(2, (gold + Stack - 1) / Stack), row = isGold ? stack / 2 : stack;
        float n1 = Noise(i * 2 + (isGold ? 0 : 101)), n2 = Noise(i * 2 + 1 + (isGold ? 0 : 101));
        Vector3 right = Vector3.Cross(Vector3.up, toCustomer);
        Vector3 p = top + right * (Side + col * Gap + (isGold ? (row % 2) * Gap * 0.25f : Gap * 0.1f) + n1 * 0.007f) + toCustomer * (row * Gap * 0.95f + n2 * 0.007f) + Vector3.up * (h * Thick);
        return (p, Quaternion.Euler(0, n1 * 180, 0));
    }
    static float Noise(int i) { float s = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f; return (s - Mathf.Floor(s)) * 2 - 1; } // -1 ~ 1

    // 매 프레임 부름. goldAsk, silverAsk = 부른 금화·은화 개수 (둘 다 0이면 치움). 은화가 10개를 넘어도 그대로 은화로 쌓음, customerPays = 손님이 내는 돈인가
    public static void Show(Vector3 top, Vector3 toCustomer, int goldAsk, int silverAsk, bool customerPays)
    {
        if (live == null)
        {
            if (goldAsk + silverAsk <= 0) return;
            live = new GameObject("CoinPile").AddComponent<CoinPile>();
        }
        live.top = top; live.toCustomer = toCustomer;
        live.payer = top + toCustomer * (customerPays ? 0.9f : -0.6f) + Vector3.up * 0.15f;
        live.goldNow = Mathf.Min(goldAsk, Max);
        live.worth = goldAsk * Money.Gold + silverAsk;
        live.Match(live.gold, live.goldNow, true);
        live.Match(live.silver, Mathf.Min(silverAsk, Max), false);
    }

    int goldNow; // 지금 금화 수 (은화 줄 위치를 정함)
    int worth;   // 쌓인 동전이 나타내는 금액

    void Match(List<Coin> list, int want, bool isGold)
    {
        for (int i = 0; i < list.Count; i++) list[i].slot = Slot(top, toCustomer, isGold, i, goldNow).pos; // 금화가 늘면 은화가 옆으로 비켜남
        float next = Time.time;
        if (list.Count > 0) next = Mathf.Max(next, list[list.Count - 1].at + Each); // 앞 동전 다음에
        while (list.Count < want)
        {
            var (pos, rot) = Slot(top, toCustomer, isGold, list.Count, goldNow);
            var c = new Coin { now = pos, t = Instantiate(Prefab(isGold), pos + Vector3.up * Height, rot, transform).transform, slot = pos, rot = rot, at = next };
            c.t.gameObject.SetActive(false);
            list.Add(c);
            next += Each;
        }
        next = Time.time;
        while (list.Count > want)
        {
            var c = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            if (!c.t.gameObject.activeSelf) { Destroy(c.t.gameObject); continue; } // 아직 안 떨어진 동전
            c.at = next; c.slot = c.t.position; next += Each * 0.5f;
            going.Add(c);
        }
    }

    // 거래가 성사됨: 쌓인 동전을 CoinPay가 이어받음 (보이고 있었으면 true)
    public static bool HandOver() => HandOver(out _, out _, out _);
    public static bool HandOver(out int gold, out int silver, out int worth)
    {
        gold = live != null ? live.gold.Count : 0; silver = live != null ? live.silver.Count : 0; worth = live != null ? live.worth : 0;
        if (gold + silver == 0) return false;
        Destroy(live.gameObject);
        live.gameObject.SetActive(false);
        live = null;
        return true;
    }

    void Update()
    {
        Fall(gold); Fall(silver);
        for (int i = going.Count - 1; i >= 0; i--)
        {
            var c = going[i];
            float k = (Time.time - c.at) / Leave;
            if (k >= 1) { Destroy(c.t.gameObject); going.RemoveAt(i); continue; }
            if (k <= 0) continue;
            c.t.position = Vector3.Lerp(c.slot, payer, k * k) + Vector3.up * (0.3f * k * (1 - k));
            c.t.localScale = Vector3.one * (1 - k * 0.6f);
        }
        if (gold.Count + silver.Count + going.Count == 0) { live = live == this ? null : live; Destroy(gameObject); }
    }

    static void Fall(List<Coin> list)
    {
        foreach (var c in list)
        {
            float k = (Time.time - c.at) / Drop;
            c.now = Vector3.MoveTowards(c.now, c.slot, Time.deltaTime * 1.2f);
            c.t.gameObject.SetActive(k > 0);
            if (k <= 0) continue;
            k = Mathf.Clamp01(k);
            c.t.SetPositionAndRotation(c.now + Vector3.up * (Height * (1 - k * k)), c.rot * Quaternion.Euler((1 - k) * 50, 0, 0));
        }
    }
}
