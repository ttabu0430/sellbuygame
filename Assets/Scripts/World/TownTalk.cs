using UnityEngine;

// 창밖을 지나가는 사람들의 말 (TownPeople이 붙임)
// - 영업 중에는 손님이 없는 사이에만. 소문(Rumors)이 나오면 다음 손님은 말이 끝난 뒤에 옴. '다음 손님'을 누르면 바로 넘어감
// - 영업 중이 아닐 때는 낮에 밖이 보이면 가끔
// - 말하는 사람은 화면에 보이는 사람 가운데 고르고, 말하는 동안 멈춰 섬. 보이는 사람이 없으면 이번에는 넘어감
public class TownTalk : MonoBehaviour
{
    const float RumorChance = 0.4f, ChatChance = 0.6f; // 손님이 떠날 때마다
    const float Settle = 1.2f, FindTime = 4f;          // 떠난 손님의 말이 끝날 틈, 말할 사람을 찾아보는 시간

    static readonly string[][] Chat =
    {
        new[] { "오늘 빵 냄새 좋다." }, new[] { "비가 오려나, 무릎이 쑤시네." }, new[] { "시장에 생선이 들어왔대.", "벌써 다 팔렸을걸." },
        new[] { "우리 집 고양이 못 봤어?", "아까 지붕 위에 있던데." }, new[] { "아이가 밤새 울어서 한숨도 못 잤어." }, new[] { "장화에 또 구멍이 났네." },
        new[] { "저 가게 새로 열었나 봐.", "물건은 많아 보이던데." }, new[] { "오늘은 일찍 들어가야지." }, new[] { "감자 값이 또 올랐더라.", "그래서 요즘은 순무만 먹어." },
        new[] { "우물물이 차가워졌어." }, new[] { "어제 술집에서 싸움이 났다며?", "늘 있는 일이지, 뭐." }, new[] { "누가 내 모자 밟았어!" },
        new[] { "다음 장날이 언제였더라?" }, new[] { "수레바퀴가 또 빠졌어.", "그러게 진작 고치라니까." }, new[] { "허리야... 장작을 너무 많이 팼나." },
        new[] { "종소리 들었어? 벌써 시간이 이렇게 됐네." }, new[] { "딸이 곧 시집을 가요.", "어머, 축하해요!" }, new[] { "비둘기가 빵을 물고 갔어!" },
        new[] { "옆집 닭이 새벽부터 울어 대서 원." }, new[] { "수프에 소금을 너무 넣었어.", "물을 더 부으면 되지." },
    };

    public static bool Busy { get; private set; }  // 소문이 나오는 중이라 다음 손님이 기다림
    public static bool Heard { get; private set; } // 소문을 끝까지 들음 (조수가 처음 한 번 알려 줌)

    TownPeople people;
    string[] lines; bool rumor; int at; float left, wait, quiet = 6;
    Transform a, b;
    bool between;

    void Awake() { people = GetComponent<TownPeople>(); Busy = Heard = false; }

    void Update()
    {
        var gm = GameManager.Instance; var cm = CustomerManager.Instance;
        if (gm == null || cm == null) return;
        bool open = TradePanel.IsOpen, gap = open && !gm.AfterHours && (cm.Current == null || !cm.Current.Arrived); // 다음 손님이 걸어오는 동안에는 하던 말을 마저 함
        if (gm.night || (open && !gap)) { Stop(); between = false; return; }
        if (cm.Current != null) between = false;
        if (FirstDaysGuide.Talking || Covered) return; // 조수가 말하거나 다른 창을 보는 동안은 멈춤

        if (gap && !between && cm.Current == null) // 손님이 막 떠남
        {
            between = true;
            Stop();
            if (Random.value < (Traits.Has(Trait.Ears) ? RumorChance * 2 : RumorChance)) Begin(Rumors.Next(gm), true, Settle);
            if (lines == null && Random.value < ChatChance) Begin(NextChat(), false, Settle);
        }
        else if (!open)
        {
            between = false;
            if (lines == null && (quiet -= Time.deltaTime) <= 0) Begin(NextChat(), false, 0);
        }
        if (lines == null) return;

        if (wait > 0) { wait -= Time.deltaTime; return; }
        if (a == null) // 말할 사람 찾기
        {
            if (!people.Speakers(open, out a, out b)) { if ((left -= Time.deltaTime) < -FindTime) Stop(); return; }
            if (rumor) Rumors.Told(gm);
            at = 0; left = Length(lines[0]);
            float all = 0; foreach (var l in lines) all += Length(l);
            people.Hold(a, all); people.Hold(b, all);
        }
        if ((left -= Time.deltaTime) > 0) return;
        if (++at < lines.Length) { left = Length(lines[at]); return; }
        if (rumor) Heard = true;
        Stop();
    }

    // 한 바퀴 다 돌 때까지 같은 수다는 다시 안 나옴
    static readonly System.Collections.Generic.List<string[]> unsaid = new System.Collections.Generic.List<string[]>();
    static string[] NextChat()
    {
        if (unsaid.Count == 0) unsaid.AddRange(Chat);
        int i = Random.Range(0, unsaid.Count);
        var c = unsaid[i]; unsaid.RemoveAt(i);
        return c;
    }

    static bool Covered => PauseMenu.IsOpen || TravelMenu.IsOpen || PanelStation.Current != null || InventoryWindow.IsOpen;
    static float Length(string line) => Mathf.Clamp(1.6f + line.Length * 0.08f, 2.4f, 5f);
    void Begin(string[] say, bool isRumor, float after)
    {
        if (say == null) return;
        lines = say; rumor = Busy = isRumor; wait = after; left = 0; a = b = null;
    }
    void Stop()
    {
        if (lines == null) return;
        lines = null; Busy = false; a = b = null; quiet = Random.Range(9f, 20f);
    }

    void OnGUI()
    {
        if (lines == null || a == null || Covered || FirstDaysGuide.Talking) return;
        GUI.depth = 5; // 거래 창보다 아래
        UIScale.Apply();
        SpeechBubble.Draw((at % 2 == 1 && b != null ? b : a).position + Vector3.up * 1.15f, lines[at], null);
        UIScale.Reset();
    }
}
