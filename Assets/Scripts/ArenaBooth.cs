using System.Collections.Generic;
using UnityEngine;

// 지하격투장 내기 창구: 매일 3경기, 경기마다 한 번 걸 수 있음
// 투사는 사람 또는 몬스터. 기량이 높을수록 이길 확률이 높고 배당은 낮음
// 이기면 판돈 × 배당을 받음 (배당에는 격투장 몫 10%가 빠져 있음)
public class ArenaBooth : PanelStation
{
    public override string Title => "지하격투장 — 내기 창구";
    public override string GetPrompt() => "[E] 격투장 내기";

    static readonly string[] Fighters =
    {
        "검투사 레오", "떠돌이 기사 가스", "도끼잡이 브룬", "쌍검의 이브", "늙은 용병 할바르", "철주먹 마그나",
        "오크 투사 우르그", "트롤", "미노타우로스", "늑대인간", "오우거", "리자드맨 전사", "해골 기사", "고블린 무리", "가고일", "켄타우로스",
    };
    static readonly int[] Bets = { 10, 50, 100, 500 };

    class Match
    {
        public string a, b;
        public int powA, powB;
        public float oddsA, oddsB;
        public bool done;
        public string result;
    }

    readonly List<Match> matches = new List<Match>();
    int matchDay = -1;
    int betIndex = 1; // 고른 판돈 (50 G)

    protected override void OnOpen()
    {
        var gm = GameManager.Instance;
        if (matchDay != gm.day) MakeMatches(gm);
    }

    void MakeMatches(GameManager gm)
    {
        matchDay = gm.day;
        matches.Clear();
        var pool = new List<string>(Fighters);
        for (int i = 0; i < 3; i++)
        {
            var m = new Match();
            m.a = Take(pool); m.b = Take(pool);
            m.powA = Random.Range(40, 101); m.powB = Random.Range(40, 101);
            float pa = WinChance(m.powA, m.powB);
            m.oddsA = Odds(pa); m.oddsB = Odds(1 - pa);
            matches.Add(m);
        }
    }

    static string Take(List<string> pool) { int i = Random.Range(0, pool.Count); var s = pool[i]; pool.RemoveAt(i); return s; }
    static float WinChance(int a, int b) => a * a / (float)(a * a + b * b);
    static float Odds(float p) => Mathf.Max(1.05f, Mathf.Round(0.9f / p * 10f) / 10f);

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 30), "이길 쪽에 걸어요. 배당이 낮을수록 강한 투사예요.", Label(18));
        y += 36;

        // 판돈 고르기
        GUI.Label(new Rect(x, y + 10, 90, 30), "판돈", Label(20));
        float bw = (w - 100 - 30) / 4;
        for (int i = 0; i < Bets.Length; i++)
        {
            bool sel = i == betIndex;
            if (GUI.Button(new Rect(x + 100 + i * (bw + 10), y, bw, 46), sel ? $"<b>▶ {Bets[i]} G</b>" : $"{Bets[i]} G", Button(20))) betIndex = i;
        }
        y += 60;
        int bet = Bets[betIndex];

        foreach (var m in matches)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(x, y, w, 118), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (m.done)
            {
                GUI.Label(new Rect(x + 14, y + 8, w - 28, 30), $"<b>{m.a}</b>  vs  <b>{m.b}</b>", Label(21, false, TextAnchor.UpperCenter));
                GUI.Label(new Rect(x + 14, y + 42, w - 28, 70), m.result, Label(18, false, TextAnchor.UpperCenter));
            }
            else
            {
                float half = (w - 40) / 2;
                GUI.enabled = gm.gold >= bet;
                if (GUI.Button(new Rect(x + 14, y + 10, half, 98), $"<b>{m.a}</b>\n배당 ×{m.oddsA:0.0}\n{bet} G 걸기", Button(19))) Fight(m, true, bet);
                if (GUI.Button(new Rect(x + 26 + half, y + 10, half, 98), $"<b>{m.b}</b>\n배당 ×{m.oddsB:0.0}\n{bet} G 걸기", Button(19))) Fight(m, false, bet);
                GUI.enabled = true;
            }
            y += 128;
        }
        GUI.Label(new Rect(x, y, w, 26), $"지금까지 내기 승리 {gm.stats.arenaWins}번", Label(17, false, TextAnchor.MiddleCenter));
    }

    // 번호로 내기 (확인용)
    public string BetOn(int i, bool pickA, int bet) { OnOpen(); var m = matches[i]; if (m.done) return "이미 끝난 경기"; Fight(m, pickA, bet); return m.result; }
    public void NewDay() => matchDay = -1;

    void Fight(Match m, bool pickA, int bet)
    {
        var gm = GameManager.Instance;
        if (gm.gold < bet) { Note("돈이 모자라요", false); return; }
        gm.gold -= bet;
        bool aWins = Random.value < WinChance(m.powA, m.powB);
        string winner = aWins ? m.a : m.b, loser = aWins ? m.b : m.a;
        bool won = aWins == pickA;
        m.done = true;

        string[] how = { "마지막 일격으로", "피투성이 접전 끝에", "단숨에", "쓰러졌다 일어나", "관중의 함성 속에" };
        string line = $"{winner}이(가) {how[Random.Range(0, how.Length)]} {loser}을(를) 쓰러뜨렸다!";
        if (won)
        {
            int pay = Mathf.RoundToInt(bet * (pickA ? m.oddsA : m.oddsB));
            gm.gold += pay;
            gm.stats.arenaWins++;
            m.result = $"{line}\n<color=#9f9>내기 성공! +{pay} G</color>";
            Note($"{winner}에게 건 내기 성공! +{pay} G", true);
        }
        else
        {
            m.result = $"{line}\n<color=#f99>내기 실패 -{bet} G</color>";
            Note($"{winner}이(가) 이겼어요... -{bet} G", false);
        }
    }
}
