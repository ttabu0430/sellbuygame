using System.Collections.Generic;
using UnityEngine;

// 다시 찾아오는 인물 4명과 호감도
// - 인물은 평범한 손님 종류(마법사·귀족·도적·정체를 숨긴 왕족)의 거래를 하면서, 이름과 대사가 정해져 있음
// - 하루에 인물은 한 명까지만 옴. 손님이 올 때마다 일정 확률로 인물이 대신 옴 (오래 안 온 인물일수록 잘 옴)
// - 호감도 0~100: 거래하면 +5, 정직한 값이면 +3 더, 바가지 -5, 화나서 떠나면 -8, 돌려보내면 -2, 하루 첫 대화 +2
// - 호감도 20 / 50 / 80을 넘으면 다음 대화에서 그 단계의 이야기를 들려줌. 아버지 이야기가 섞여 있음 (아버지의 비밀 엔딩)
// - 레이븐을 경비대에 고발하면 다시 오지 않음
public static class Characters
{
    public class Def
    {
        public string id;            // 저장용 이름
        public string displayName;   // 화면에 보이는 이름
        public string customerType;  // 거래는 이 손님 종류처럼 함
        public Color color;
        public int fromDay;          // 이 날부터 옴
        public string[] smallTalk;   // 단계별 평소 대사 (0~3단계)
        public string[] stageEvents; // 1·2·3단계에 들려주는 이야기
        public bool[] fatherStory;   // 그 이야기가 아버지 이야기인가
    }

    public static readonly string[] StageNames = { "처음 본 사이", "아는 사이", "친한 사이", "특별한 사이" };
    static readonly int[] StageAt = { 0, 20, 50, 80 };

    public static readonly List<Def> All = new List<Def>
    {
        new Def
        {
            id = "루나", displayName = "마법사 루나", customerType = "마법사", color = new Color(0.45f, 0.35f, 0.85f), fromDay = 2,
            smallTalk = new[]
            {
                "이 가게… 예전에 자주 왔었어요. 책 냄새는 그대로네요.",
                "요즘은 무슨 책 읽어요? 아, 장사하느라 바쁘겠구나.",
                "여기 오면 이상하게 마음이 놓여요. 도서관보다 조용해서 그런가.",
                "오늘은 책 말고… 그냥 얼굴 보러 왔어요.",
            },
            stageEvents = new[]
            {
                "당신 아버지는 제게 첫 마법북을 외상으로 주셨어요. \"언젠가 갚으면 된다\"면서요. 결국 못 갚았는데…",
                "아버지께서 가끔 밤늦게 누군가에게 편지를 쓰셨어요. 받는 사람 이름은 끝내 안 알려 주셨지만요.",
                "…이 책, 당신 아버지가 맡겨 두신 거예요. 가게를 이을 사람이 생기면 전해 달라고. 이제야 드리네요.",
            },
            fatherStory = new[] { true, true, true },
        },
        new Def
        {
            id = "클라라", displayName = "영애 클라라", customerType = "귀족", color = new Color(0.8f, 0.3f, 0.55f), fromDay = 4,
            smallTalk = new[]
            {
                "흥, 전당포치고는 깔끔하네요. 칭찬은 아니에요.",
                "또 왔다고 이상하게 보지 마세요. 지나가던 길이에요.",
                "당신 가게 물건, 사교 모임에서 은근히 인기예요. 알고나 있으라고요.",
                "…오늘은 그냥 차 한잔하고 싶어서요. 안 돼요?",
            },
            stageEvents = new[]
            {
                "지난번 물건, 친구들이 다들 부러워했어요. …그러니까 또 온 거예요. 다른 이유 없어요.",
                "사실 저도 어릴 때 집안 물건을 몰래 맡기러 온 적이 있어요. 당신 아버지가 돌려보내셨죠. \"아가씨는 이런 데 오면 안 된다\"고.",
                "이 가게는… 제가 유일하게 마음 편히 오는 곳이에요. 다른 사람한텐 비밀이에요.",
            },
            fatherStory = new[] { false, true, false },
        },
        new Def
        {
            id = "레이븐", displayName = "도적 레이븐", customerType = "도적", color = new Color(0.15f, 0.15f, 0.2f), fromDay = 3,
            smallTalk = new[]
            {
                "물건 좋은 거 알잖아. 묻지 말고 사.",
                "경비병 냄새는 안 나네. 좋아.",
                "오늘은 장사보다… 그냥 좀 쉬다 갈게.",
                "너랑 있으면 도망칠 생각이 안 나. 이상하지.",
            },
            stageEvents = new[]
            {
                "…다른 데는 날 보자마자 경비부터 부르거든. 넌 좀 다르네.",
                "네 아버지, 뒷골목에서도 이름 있었어. 장물은 절대 안 받는 이상한 전당포 주인으로. 대신 배고픈 애들한테 빵은 줬지. 나도 그중 하나였어.",
                "언젠가 손 씻으면, 여기서 일해도 돼? …농담이야. 반쯤은.",
            },
            fatherStory = new[] { false, true, false },
        },
        new Def
        {
            id = "왕녀", displayName = "수상한 여행자", customerType = "정체를 숨긴 왕족", color = new Color(0.55f, 0.5f, 0.45f), fromDay = 6,
            smallTalk = new[]
            {
                "이 마을은 처음이에요. 물건 구경 좀 해도 될까요?",
                "여기 사람들은 다들 솔직해서 좋아요.",
                "오늘은 몰래 나오느라 힘들었어요. 그래도 왔어요.",
                "언젠가 진짜 모습으로 찾아올게요. 그때도 똑같이 대해 줄 거죠?",
            },
            stageEvents = new[]
            {
                "궁… 아니, 집에서는 다들 듣기 좋은 말만 해요. 여기선 아니라서 좋아요.",
                "제 정체, 이미 눈치챘죠? …모른 척해 줘서 고마워요.",
                "할아버지께서 젊었을 때 이 가게에 오신 적이 있대요. 정직한 주인이 있었다고, 그 이야기를 듣고 찾아온 거예요.",
            },
            fatherStory = new[] { false, false, true },
        },
    };

    // 인물 상태 (저장됨)
    [System.Serializable]
    public class State
    {
        public string id;
        public int affinity;
        public int stage;       // 들려준 이야기 단계 (0~3)
        public int lastVisit;   // 마지막으로 온 날
        public int talkedDay;   // 마지막으로 대화한 날
        public bool gone;       // 다시 오지 않음
        public bool met;
    }

    public static Def Find(string id) => All.Find(d => d.id == id);

    public static State Get(GameManager gm, string id)
    {
        var s = gm.people.Find(p => p.id == id);
        if (s == null) { s = new State { id = id, lastVisit = -99, talkedDay = -1 }; gm.people.Add(s); }
        return s;
    }

    public static int StageFor(int affinity) { int st = 0; for (int i = 1; i < StageAt.Length; i++) if (affinity >= StageAt[i]) st = i; return st; }

    // 오늘 인물이 올지 정함. 오면 그 인물, 아니면 null
    public static Def PickVisitor(GameManager gm, float chance)
    {
        foreach (var d in All) if (Get(gm, d.id).lastVisit == gm.day) return null; // 오늘 이미 한 명 왔음
        if (Random.value > chance) return null;
        Def best = null; int bestGap = 0;
        foreach (var d in All)
        {
            var s = Get(gm, d.id);
            if (s.gone || gm.day < d.fromDay) continue;
            if (d.id == "레이븐" && gm.stats.betrayedThieves) continue; // 도적을 고발한 가게엔 안 옴
            int gap = gm.day - s.lastVisit + Random.Range(0, 3);
            if (best == null || gap > bestGap) { best = d; bestGap = gap; }
        }
        return best;
    }

    public static void MarkVisit(GameManager gm, Def d)
    {
        var s = Get(gm, d.id);
        s.lastVisit = gm.day;
        s.met = true;
    }

    public static void Change(Customer c, int amount, string reason)
    {
        if (c == null || string.IsNullOrEmpty(c.character)) return;
        var gm = GameManager.Instance;
        var s = Get(gm, c.character);
        if (s.gone) return;
        int before = s.affinity;
        s.affinity = Mathf.Clamp(s.affinity + amount, 0, 100);
        if (s.affinity == before) return;
        var d = Find(c.character);
        Reputation.Note($"{d.displayName} 호감 {(amount > 0 ? "+" : "")}{amount}  ({reason})", amount > 0);
    }

    // 대화: 새 단계에 올랐으면 그 이야기, 아니면 평소 대사. 하루 첫 대화는 호감 +2
    public static string Talk(Customer c)
    {
        var gm = GameManager.Instance;
        var d = Find(c.character);
        var s = Get(gm, c.character);
        if (s.talkedDay != gm.day) { s.talkedDay = gm.day; Change(c, 2, "이야기를 나눴어요"); }

        int reach = StageFor(s.affinity);
        if (reach > s.stage)
        {
            s.stage++;
            if (d.fatherStory[s.stage - 1]) gm.stats.fatherStories++;
            return $"{d.displayName}: {d.stageEvents[s.stage - 1]}";
        }
        return $"{d.displayName}: {d.smallTalk[Mathf.Min(s.stage, d.smallTalk.Length - 1)]}";
    }

    // 고발당함: 다시 오지 않음
    public static void Betrayed(Customer c)
    {
        if (c == null || string.IsNullOrEmpty(c.character)) return;
        var s = Get(GameManager.Instance, c.character);
        s.affinity = 0;
        s.gone = true;
    }
}
