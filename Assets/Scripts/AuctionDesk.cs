using System.Collections.Generic;
using UnityEngine;

// 경매장: 매일 귀한 물건 3점이 경매에 나옴
// - 입찰하면 값이 10%씩 오르고, 경쟁자가 따라 올릴지 정함 (경쟁자마다 속으로 정한 최대 금액이 있음)
// - 경쟁자가 포기하면 낙찰: 그 값을 내고 물건을 가방에 받음
// - 포기하면 경쟁자가 가져감. 한 물건은 하루에 한 번만 경매
// 감정가는 시세. 감정가보다 싸게 낙찰받으면 가게에서 남길 수 있음
public class AuctionDesk : PanelStation
{
    public override string Title => "경매장";
    public override string GetPrompt() => "[E] 경매 참가";

    class Lot
    {
        public Item item;
        public int price;      // 지금 최고가
        public int rivalMax;   // 경쟁자가 낼 수 있는 최대
        public string rival;
        public bool mine;      // 지금 최고가가 내 입찰인가
        public int state;      // 0 진행 중, 1 낙찰, 2 놓침
    }

    static readonly string[] Rivals = { "수집가 오웬", "백작 바론", "상인 길드장 모라", "가면 쓴 신사", "마법사 실비아", "자작 오스카" };

    readonly List<Lot> lots = new List<Lot>();
    int lotsDay = -1;

    protected override void OnOpen()
    {
        var gm = GameManager.Instance;
        if (lotsDay != gm.day) MakeLots(gm);
    }

    void MakeLots(GameManager gm)
    {
        lotsDay = gm.day;
        lots.Clear();
        for (int i = 0; i < 3; i++)
        {
            Item it;
            float r = Random.value;
            // 영웅 전리품 35%, 전설 전리품 10%, 귀한 석상·사치품 20%, 상급 마법북 15%, +3~6 무기 20%
            if (r < 0.35f) it = MonsterLoot.Pick(gm, 3, 3);
            else if (r < 0.45f) it = MonsterLoot.Pick(gm, 4, 4);
            else if (r < 0.65f) { var pool = gm.treasures.FindAll(t => t.tier >= 1); it = new Item(pool[Random.Range(0, pool.Count)]); }
            else if (r < 0.8f) { var pool = gm.books.FindAll(b => b.tier == 2); it = new Item(pool[Random.Range(0, pool.Count)]); }
            else it = new Item(gm.weapons[Random.Range(0, gm.weapons.Count)], Random.Range(3, 7));
            int value = it.SellPrice;
            lots.Add(new Lot
            {
                item = it,
                price = Mathf.Max(5, Mathf.RoundToInt(value * 0.5f)),
                rivalMax = Mathf.RoundToInt(value * Random.Range(0.7f, 1.4f)),
                rival = Rivals[Random.Range(0, Rivals.Length)],
            });
        }
    }

    public void NewDay() => lotsDay = -1;

    static int Step(int price) => Mathf.Max(1, Mathf.RoundToInt(price * 0.1f));

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 60), "입찰하면 값이 10%씩 올라요. 경쟁자가 포기하면 낙찰!\n감정가는 시세예요. 그보다 싸게 사면 가게에서 남길 수 있어요.", Label(18));
        y += 70;

        foreach (var lot in lots)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(x, y, w, 120), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 14, y + 8, w - 300, 30), $"<b>{lot.item.Name}</b>", Label(22));
            int hint = lot.state == 0 ? Characters.AuctionHint(gm, lot.rivalMax) : -1; // 클라라 효과
            GUI.Label(new Rect(x + 14, y + 40, w - 300, 26), $"감정가 {lot.item.SellPrice} G · 크기 {lot.item.recipe.Size.x}×{lot.item.recipe.Size.y}칸"
                + (hint > 0 ? $"  <color=#f9c>클라라: 약 {hint} G까지</color>" : ""), Label(17));
            string status = lot.state == 1 ? "<color=#9f9>낙찰받았어요</color>"
                          : lot.state == 2 ? $"<color=#f99>{lot.rival}에게 넘어갔어요</color>"
                          : lot.mine ? $"최고가 <b>{lot.price} G</b> (내 입찰)"
                          : $"최고가 <b>{lot.price} G</b> ({lot.rival})";
            GUI.Label(new Rect(x + 14, y + 72, w - 300, 30), status, Label(19));

            if (lot.state == 0)
            {
                int next = lot.price + Step(lot.price);
                GUI.enabled = gm.gold >= next;
                if (GUI.Button(new Rect(x + w - 270, y + 14, 256, 50), $"{next} G 입찰", Button(20))) Bid(lot);
                GUI.enabled = true;
                if (GUI.Button(new Rect(x + w - 270, y + 68, 256, 40), "포기", Button(18))) { lot.state = 2; Note($"{lot.item.Name}은(는) {lot.rival}에게 넘어갔어요", false); }
            }
            y += 132;
        }
        GUI.Label(new Rect(x, y, w, 26), $"지금까지 낙찰 {gm.stats.auctionWins}번", Label(17, false, TextAnchor.MiddleCenter));
    }

    // 번호로 입찰 (확인용)
    public string BidOn(int i) { OnOpen(); Bid(lots[i]); return $"{lots[i].item.Name} 상태={lots[i].state} 값={lots[i].price} / {note}"; }

    void Bid(Lot lot)
    {
        var gm = GameManager.Instance;
        int bid = lot.price + Step(lot.price);
        if (gm.gold < bid) { Note("돈이 모자라요", false); return; }
        if (!gm.CanFit(lot.item)) { Note("가방에 자리가 없어요 (Tab으로 정리)", false); return; }

        lot.price = bid;
        lot.mine = true;

        // 경쟁자: 최대 금액 안이면 대개 따라 올림
        int counter = bid + Step(bid);
        if (counter <= lot.rivalMax && Random.value < 0.85f)
        {
            lot.price = counter;
            lot.mine = false;
            Note($"{lot.rival}: {counter} G!", false);
            return;
        }

        // 낙찰
        gm.gold -= bid;
        gm.AddItem(lot.item);
        gm.stats.auctionWins++;
        lot.state = 1;
        Note($"낙찰! {lot.item.Name}을(를) {bid} G에 샀어요 (감정가 {lot.item.SellPrice} G)", true);
    }
}
