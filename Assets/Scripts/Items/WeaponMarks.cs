using System.Collections.Generic;
using UnityEngine;

// 무기의 좋음·나쁨 흔적: 앞에서 봐도 보이고, 생길 만한 곳에만, 자리는 무작위
//  - 흔적 모델(Objects/WeaponMarks, Objects/WeaponWear)에는 붙을 만한 자리 후보가 조각으로 여러 개 들어 있고, 여기서 몇 개만 골라 켬
//    모델 이름 = <무기><흔적>, 조각 이름 = <흔적>_00…  (녹만 앞 Rust_F00…, 뒤 Rust_B00…로 나뉨)
//  - 후보 자리는 만들 때 정함: 녹은 쇠에만, 벌레 구멍은 나무에만, 이 빠짐은 날의 가장자리에만. 어울리지 않는 무기는 그 흔적 모델이 없음
//  - 뚜렷한 정도도 물건마다 다름 (Degree): 한눈에 보임 / 가까이 봐야 보임 / 돋보기로 봐야 보임. 옅을수록 개수도 적음
//  - seed가 같으면 늘 같은 자리: 같은 물건을 다시 보여 줄 때 흔적이 옮겨 다니지 않게 물건마다 하나 정해 둘 것
public static class WeaponMarks
{
    // 흔적마다 켜는 개수 (적어도, 많아도). 여기 없는 흔적은 하나
    static readonly Dictionary<string, (int min, int max)> Counts = new()
    {
        // 나쁨
        ["Rust_F"] = (2, 4), ["Rust_B"] = (0, 2), // 녹
        ["Chip"] = (1, 3),   // 이 빠짐
        ["Gilt"] = (1, 3),   // 도금 벗겨짐
        ["Tear"] = (1, 2),   // 가죽 해짐
        ["Worm"] = (3, 8),   // 벌레 구멍
        ["Split"] = (1, 2),  // 나무 갈라짐
        ["Peel"] = (1, 3),   // 칠 벗겨짐
        ["Fletch"] = (1, 3), // 깃 찢김
        // 하나씩: Crack 실금, Solder 땜질한 혹, Gem 보석 빠짐, String 시위 닳음
        // 좋음은 모두 하나씩: Mark 새김 표식, Damask 강철 물결무늬, Temper 담금질 빛, Inlay 금실 새김,
        //                    Wrap 새로 감은 가죽, Grain 고운 나뭇결, Tally 전투를 이긴 표시, Plate 덧댄 쇠
    };

    // 흔적의 뚜렷한 정도: 0 한눈에 보임, 1 옅어서 가까이 봐야 앎, 2 아주 옅어서 돋보기로 봐야 앎. 자리처럼 seed로 정해져 늘 같음
    const float PlainChance = 0.35f, FaintChance = 0.35f; // 나머지 0.3은 돋보기
    public static int Degree(int seed) => Strength(seed).degree;
    static (int degree, float alpha) Strength(int seed)
    {
        var rng = new System.Random(seed ^ 0x5EED);
        double roll = rng.NextDouble(); float t = (float)rng.NextDouble(); // 같은 정도 안에서도 진하기가 조금씩 다름
        return roll < PlainChance ? (0, Mathf.Lerp(0.8f, 1f, t)) : roll < PlainChance + FaintChance ? (1, Mathf.Lerp(0.28f, 0.42f, t)) : (2, Mathf.Lerp(0.06f, 0.12f, t));
    }
    // 본래 티가 덜 나는 흔적은 덜 옅어지게 (가장 옅을 때 남는 진하기)
    static readonly Dictionary<string, float> Least = new()
    {
        ["Rust_F"] = 0.12f, ["Rust_B"] = 0.12f, ["Gilt"] = 0.2f, ["Inlay"] = 0.2f, ["Gem"] = 0.15f, ["Temper"] = 0.06f,
    };
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    // 제대로 들여다보는 동안 흔적을 또렷하게 (TradePanel). clear: 0 본래대로, 1 완전히 진하게
    public static void Clear(Transform weapon, int seed, float clear)
    {
        float alpha = Strength(seed).alpha;
        foreach (var t in weapon.GetComponentsInChildren<Transform>())
            if (t.name == "Mark") { Fade(t, Mathf.Lerp(alpha, 1, clear)); return; }
    }

    static void Fade(Transform marks, float alpha)
    {
        var block = new MaterialPropertyBlock();
        foreach (var r in marks.GetComponentsInChildren<MeshRenderer>(true))
        {
            string kind = KindOf(r.name);
            float a = Mathf.Lerp(Least.TryGetValue(kind, out var least) ? least : 0, 1, alpha);
            block.SetColor(BaseColor, new Color(1, 1, 1, a));
            r.SetPropertyBlock(block);
        }
    }

    // 무기 모델에 흔적을 붙임. marks = 흔적 모델
    public static GameObject Attach(Transform weapon, GameObject marks, int seed)
    {
        if (weapon == null || marks == null) return null;
        var go = Object.Instantiate(marks, weapon, false);
        go.name = "Mark";
        var (degree, alpha) = Strength(seed);
        Pick(go.transform, seed, degree);
        Fade(go.transform, alpha);
        return go;
    }

    static string KindOf(string piece) => piece.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd('_');

    static void Pick(Transform marks, int seed, int degree)
    {
        var rng = new System.Random(seed);
        var groups = new SortedDictionary<string, List<GameObject>>(System.StringComparer.Ordinal);
        foreach (var r in marks.GetComponentsInChildren<MeshRenderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            string kind = KindOf(r.name);
            if (!groups.TryGetValue(kind, out var list)) groups[kind] = list = new();
            list.Add(r.gameObject);
        }
        foreach (var (kind, list) in groups)
        {
            var (min, max) = Counts.TryGetValue(kind, out var c) ? c : (1, 1);
            if (degree == 0) min = (min + max + 1) / 2; else max = (min + max) / 2; // 뚜렷하면 많이, 옅으면 적게
            if (degree == 2) { min = Mathf.Min(min, 1); max = Mathf.Max(1, min); }
            Keep(list, rng.Next(min, max + 1), rng);
        }
    }

    // 무작위로 n개만 켜고 나머지는 끔
    static void Keep(List<GameObject> all, int n, System.Random rng)
    {
        for (int i = 0; i < all.Count; i++)
        {
            int j = rng.Next(i, all.Count);
            (all[i], all[j]) = (all[j], all[i]);
            all[i].SetActive(i < n);
        }
    }
}
