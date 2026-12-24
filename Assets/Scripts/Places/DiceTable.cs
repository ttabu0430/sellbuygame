using UnityEngine;

// 도박장: 기사의 주사위
// 나와 딜러가 주사위 2개씩 굴려 합이 큰 쪽이 이김
// - 이기면 건 돈만큼 땀, 지면 건 돈을 잃음, 비기면 절반을 잃음 (도박장 몫)
// - 내가 6·6이 나오면 건 돈의 2배를 땀
// 판돈: 10 / 50 / 100 / 500 G (가진 돈보다 많이는 못 검)
public class DiceTable : PanelStation
{
    public override string Title => "기사의 주사위";
    public override string GetPrompt() => "[E] 기사의 주사위 (도박)";

    static readonly int[] Bets = { 10, 50, 100, 500 };
    int[] mine, dealer;   // 마지막 판 주사위

    protected override void OnOpen() { mine = dealer = null; }

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 90),
            "나와 딜러가 주사위 2개씩 굴려 합이 큰 쪽이 이겨요.\n이기면 건 돈만큼 따고, 비기면 절반을 잃어요. <color=#ffd866>6·6이 나오면 2배!</color>", Label(20));
        y += 100;

        // 주사위
        var dice = Label(64, true, TextAnchor.MiddleCenter);
        var cap = Label(22, false, TextAnchor.MiddleCenter);
        float half = w / 2;
        GUI.Label(new Rect(x, y, half, 30), "나", cap);
        GUI.Label(new Rect(x + half, y, half, 30), "딜러", cap);
        y += 34;
        GUI.Label(new Rect(x, y, half, 90), mine == null ? "?  ?" : $"{mine[0]}  {mine[1]}", dice);
        GUI.Label(new Rect(x + half, y, half, 90), dealer == null ? "?  ?" : $"{dealer[0]}  {dealer[1]}", dice);
        y += 90;
        if (mine != null)
        {
            GUI.Label(new Rect(x, y, half, 30), $"합 {mine[0] + mine[1]}", cap);
            GUI.Label(new Rect(x + half, y, half, 30), $"합 {dealer[0] + dealer[1]}", cap);
        }
        y += 60;

        // 판돈 버튼
        GUI.Label(new Rect(x, y, w, 30), "판돈을 골라 굴리기", Label(20));
        y += 36;
        float bw = (w - 30) / 4;
        for (int i = 0; i < Bets.Length; i++)
        {
            GUI.enabled = gm.gold >= Bets[i];
            if (GUI.Button(new Rect(x + i * (bw + 10), y, bw, 60), $"{Money.T(Bets[i])}", Button(24))) Roll(Bets[i]);
        }
        GUI.enabled = true;
        y += 76;
        GUI.Label(new Rect(x, y, w, 30), $"지금까지 도박 수익: {Money.T(gm.stats.casinoProfit)}", Label(18, false, TextAnchor.MiddleCenter));
    }

    public void Roll(int bet)
    {
        var gm = GameManager.Instance;
        if (gm.gold < bet) { Note("돈이 모자라요", false); return; }
        if (!gm.SpendTime(GameManager.GambleMinutes)) { Note("밤 12시가 넘었어요. 오늘은 그만", false); return; }
        mine = new[] { Random.Range(1, 7), Random.Range(1, 7) };
        dealer = new[] { Random.Range(1, 7), Random.Range(1, 7) };
        int a = mine[0] + mine[1], b = dealer[0] + dealer[1];

        int net;
        if (a == 12) { net = bet * 2; Note($"6·6! 기사의 행운! +{Money.T(net)}", true); }
        else if (a > b) { net = bet; Note($"이겼어요! +{Money.T(net)}", true); }
        else if (a < b) { net = -bet; Note($"졌어요... -{Money.T(bet)}", false); }
        else { net = -bet / 2; Note($"비겼어요. 도박장이 절반을 가져가요 {Money.T(net)}", false); }

        gm.gold += net;
        gm.stats.casinoProfit += net;
    }
}
