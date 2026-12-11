using System.Collections.Generic;
using UnityEngine;

// 암시장 노점 (주말 밤에만 열림)
// - 사기: 매일 불길한 유통 금지 전리품 4점 (시세의 130%)
// - 팔기: 유통 금지 물건은 시세 그대로 (밀수왕 엔딩 기록), 장물은 시세의 80%. 가짜는 안 받음
//   (유통 금지 물건은 도적에게 싸게 사서 여기 넘기면 남음)
// - 거래할 때마다 뒷골목 평판이 오름. 산 물건은 경비병 검사에 걸리면 압수 + 큰 벌금
public class BlackMarketStall : PanelStation
{
    public override string Title => "암시장";
    public override string GetPrompt() => "[E] 암시장 상인과 거래";

    const float BuyMul = 1.3f, SellContrabandMul = 1.0f, SellStolenMul = 0.8f; // 사서 바로 되팔면 손해
    static readonly string[] Lines =
    {
        "\"물건 출처는 서로 묻지 않는 거요.\"",
        "\"경비대 냄새가 나면 바로 접는다.\"",
        "\"오늘 물건은 좀 무겁소. 밤에 꿈자리가 사나울 거요.\"",
        "\"값은 비싸도 찾는 놈들은 꼭 있지.\"",
    };

    class Offer { public Item item; public int price; public bool sold; }
    readonly List<Offer> offers = new List<Offer>();
    int offersDay = -1;
    string line;
    Vector2 scroll;

    protected override void OnOpen()
    {
        var gm = GameManager.Instance;
        line = Lines[Random.Range(0, Lines.Length)];
        if (offersDay == gm.day) return;
        offersDay = gm.day;
        offers.Clear();
        var pool = gm.loot.FindAll(r => r.contraband);
        for (int i = 0; i < 4 && pool.Count > 0; i++)
        {
            var r = pool[Random.Range(0, pool.Count)];
            pool.Remove(r);
            var it = new Item(r);
            offers.Add(new Offer { item = it, price = Mathf.CeilToInt(it.SellPrice * BuyMul) });
        }
    }

    static int SellValue(Item i) =>
        i.fake ? 0 : Mathf.Max(1, Mathf.RoundToInt(i.SellPrice * (i.Contraband ? SellContrabandMul : SellStolenMul)));

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 50), $"<i>{line}</i>\n<size=16>여기서 산 물건은 [유통 금지]예요. 경비병에게 걸리면 압수와 큰 벌금이에요.</size>", Label(18));
        y += 62;

        float colW = (w - 20) / 2;
        float lx = x, rx = x + colW + 20;

        // 사기
        GUI.Label(new Rect(lx, y, colW, 28), "<b>오늘의 물건</b>", Label(20));
        float ly = y + 32;
        foreach (var o in offers)
        {
            GUI.color = new Color(0.6f, 0.1f, 0.15f, 0.25f);
            GUI.DrawTexture(new Rect(lx, ly, colW, 84), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var r = o.item.recipe;
            GUI.Label(new Rect(lx + 10, ly + 4, colW - 20, 26), $"<b>{r.name}</b>", Label(19));
            GUI.Label(new Rect(lx + 10, ly + 30, colW - 140, 48),
                $"{MonsterLoot.TierNames[r.tier]} · {r.group}\n시세 {o.item.SellPrice} G · {r.Size.x}×{r.Size.y}칸", Label(15));
            if (o.sold) GUI.Label(new Rect(lx + colW - 130, ly + 28, 120, 30), "<color=#9f9>샀어요</color>", Label(18, false, TextAnchor.MiddleCenter));
            else
            {
                GUI.enabled = gm.gold >= o.price;
                if (GUI.Button(new Rect(lx + colW - 130, ly + 24, 120, 40), $"{o.price} G", Button(19))) Buy(o);
                GUI.enabled = true;
            }
            ly += 92;
        }

        // 팔기
        GUI.Label(new Rect(rx, y, colW, 28), "<b>내 물건 팔기</b>", Label(20));
        var mine = gm.bag.FindAll(i => i.Contraband || i.stolen);
        var view = new Rect(rx, y + 32, colW, 360);
        if (mine.Count == 0)
        {
            GUI.Label(view, "팔 만한 물건이 없어요.\n<size=15>유통 금지 물건은 시세 그대로,\n장물은 80%에 사 줘요.</size>", Label(17));
            return;
        }
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, colW - 20, mine.Count * 64));
        float sy = 0;
        foreach (var it in mine)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(0, sy, colW - 20, 58), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(8, sy + 4, colW - 160, 50), $"{it.Name}\n<size=14>시세 {it.SellPrice} G</size>", Label(16));
            if (GUI.Button(new Rect(colW - 150, sy + 9, 120, 40), $"+{SellValue(it)} G", Button(18))) { Sell(it); break; }
            sy += 64;
        }
        GUI.EndScrollView();
    }

    void Buy(Offer o)
    {
        var gm = GameManager.Instance;
        if (gm.gold < o.price) { Note("돈이 모자라요", false); return; }
        if (!gm.AddItem(o.item)) { Note("가방에 자리가 없어요 (Tab으로 정리)", false); return; }
        gm.gold -= o.price;
        o.sold = true;
        Reputation.Add(Reputation.Kind.Shady, 2, "암시장에서 유통 금지 물건을 샀어요");
        Note($"{o.item.recipe.name}을(를) {o.price} G에 샀어요. 경비병을 조심하세요", true);
    }

    void Sell(Item it)
    {
        var gm = GameManager.Instance;
        if (it.fake) { Note("\"가짜를 들고 오다니, 간이 크군. 꺼지시오.\"", false); return; }
        int pay = SellValue(it);
        gm.RemoveItem(it);
        gm.gold += pay;
        if (it.Contraband)
        {
            gm.stats.contrabandSold++;
            Reputation.Add(Reputation.Kind.Shady, 3, "암시장에 유통 금지 물건을 팔았어요");
        }
        else Reputation.Add(Reputation.Kind.Shady, 1, "암시장에 장물을 넘겼어요");
        Note($"{it.Name} 판매 (+{pay} G)", true);
    }

    // 확인용
    public string Debug_BuyFirst() { OnOpen(); if (offers.Count == 0) return "no offers"; Buy(offers[0]); return note; }
    public string Debug_SellFirst() { var i = GameManager.Instance.bag.Find(x => x.Contraband || x.stolen); if (i == null) return "none"; Sell(i); return note; }
    public int OfferCount => offers.Count;
}
