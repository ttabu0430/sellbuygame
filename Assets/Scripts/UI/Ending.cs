using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 엔딩 판정과 엔딩 화면
// - 중간 엔딩: 매일 아침(잠에서 깬 뒤, 월요일 정산 다음) 확인. 압류된 가게 / 감옥행 / 불타 버린 가게
// - 본편 엔딩: 11월 30일(Calendar.SeasonEndDay)을 보내고 잠들면 판정. 위에서부터 처음 맞는 엔딩 하나
// 엔딩을 보면 기록(stats.ending)에 남고, 그 저장을 불러오면 엔딩 화면이 다시 나옴
// Esc 메뉴는 열 수 있어서, 직접 저장한 이전 칸을 불러올 수 있음
public class Ending : MonoBehaviour
{
    public static Ending Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.shown != null;

    class Def
    {
        public string title, text;
        public bool bad;                         // 중간에 끝나는 나쁜 엔딩
        public System.Func<GameManager, bool> when;
    }

    // 중간 엔딩 (매일 아침 확인)
    static readonly List<Def> Midway = new List<Def>
    {
        new Def { title = "감옥행", bad = true,
            when = g => g.stats.contrabandCaught >= 3,
            text = "유통 금지 물건이 세 번째로 적발되던 날,\n경비대장 하겐이 직접 수갑을 채웠다.\n\n아버지의 가게 문에는 경비대의 봉인이 붙었다." },
        new Def { title = "불타 버린 가게", bad = true,
            when = g => g.stats.betrayedThieves && g.shady >= 60,
            text = "도적들을 경비대에 넘긴 지 사흘째 밤,\n가게 창문 너머로 붉은빛이 번졌다.\n\n그들은 배신을 잊지 않았다." },
        new Def { title = "압류된 가게", bad = true,
            when = g => g.debt >= 500 || g.missedWeeks >= 3,
            text = "집행관이 가게 문에 압류 딱지를 붙였다.\n\n아버지가 평생 지킨 간판이\n빚 문서 한 장에 내려갔다." },
    };

    // 본편 엔딩 (11월 30일 이후, 위에서부터 처음 맞는 것)
    static readonly List<Def> Season = new List<Def>
    {
        new Def { title = "아버지를 넘어선 가게",
            when = g => g.trust >= 80 && g.fame >= 80 && g.shady < 20 && g.debt == 0,
            text = "마을 사람들은 믿고, 모험가들은 이름을 안다.\n\n아버지의 낡은 간판 옆에\n오늘 내 이름이 새겨진 간판이 걸렸다." },
        new Def { title = "왕녀의 친구",
            when = g => g.stats.royalHonest >= 3,
            text = "허름한 차림의 그 여행자가\n오늘은 왕실 마차를 타고 왔다.\n\n\"정직한 상인은 드물지. 앞으로도 친구로 지내 주겠나?\"" },
        new Def { title = "밀수왕",
            when = g => g.stats.contrabandSold >= 10 && g.stats.contrabandCaught == 0,
            text = "금지된 물건이라면 이 가게에 있다.\n\n경비대는 끝내 증거 하나 찾지 못했고,\n뒷골목에서는 내 이름이 전설이 되었다." },
        new Def { title = "왕국 제일의 부자",
            when = g => g.gold >= 10000,
            text = "금고가 모자라 지하실을 팠다.\n\n작은 전당포에서 시작한 돈이\n이제 왕국의 돈줄이 되었다." },
        new Def { title = "도박의 신",
            when = g => g.stats.casinoProfit >= 5000,
            text = "도박장 주인이 정중하게 고개를 숙였다.\n\"제발 다시는 오지 말아 주십시오.\"\n\n출입 금지는 도박꾼에게 최고의 훈장이다." },
        new Def { title = "경매장의 큰손",
            when = g => g.stats.auctionWins >= 10,
            text = "내가 손을 들면 경매장이 조용해진다.\n\n경매인은 이제 경매를 시작하기 전에\n내 눈치부터 본다." },
        new Def { title = "격투장의 후원자",
            when = g => g.stats.arenaWins >= 10,
            text = "내가 건 투사는 지지 않는다.\n\n새 챔피언이 피 묻은 허리띠를 들고\n가게에 감사 인사를 왔다." },
        new Def { title = "용사들의 대장간",
            when = g => g.stats.heroSales >= 5 && g.stats.soldPlus5 >= 1,
            text = "마왕 토벌을 떠나는 용사 파티가\n모두 이 가게의 무기를 들고 있었다.\n\n왕국은 그 무기를 '전당포의 검'이라 불렀다." },
        new Def { title = "전설의 무기 장인",
            when = g => g.evolveSeen.Count >= 40 && g.stats.evolved3 >= 3,
            text = "내 손에서 태어난 무기에는 이름이 붙는다.\n\n경매장에 내 무기가 나오는 날이면\n먼 나라의 기사들까지 말을 달려왔다." },
        new Def { title = "대장장이의 길",
            when = g => g.stats.crafted >= 50 && g.stats.maxEnhance >= 7,
            text = "전당포 주인보다 대장장이로 이름이 났다.\n\n모루 소리가 그치지 않는 가게,\n그게 내가 고른 길이다." },
        new Def { title = "수집가의 보물 창고",
            when = g => g.stats.collectorSales >= 5 && g.fame >= 60,
            text = "진귀한 물건은 결국 이 가게로 모인다.\n\n먼 나라의 수집가들이\n편지로 물건을 예약하기 시작했다." },
        new Def { title = "귀족들의 살롱",
            when = g => g.stats.nobleSales >= 8,
            text = "귀부인들이 차를 마시러 가게에 들른다.\n\n전당포라는 간판이 조금 어색해졌지만,\n장사는 그 어느 때보다 잘된다." },
        new Def { title = "정직한 바보",
            when = g => g.trust >= 90 && g.debt > 0,
            text = "마을에서 가장 믿을 만한 가게.\n그리고 마을에서 가장 가난한 가게.\n\n너무 정직해서 돈은 못 벌었다.\n그래도 아버지라면 웃었을 것이다." },
        new Def { title = "그럭저럭 버틴 가게",
            when = g => true,
            text = "대단한 일은 없었다.\n그래도 가게는 아직 문을 열고 있다.\n\n첫눈이 오기 전, 겨울을 날 준비를 한다." },
    };

    Def shown;

    void Awake() => Instance = this;

    // 저장된 엔딩이 있으면 다시 보여 줌
    void Start()
    {
        var gm = GameManager.Instance;
        if (gm != null && !string.IsNullOrEmpty(gm.stats.ending)) Show(Find(gm.stats.ending));
    }

    static Def Find(string title)
    {
        foreach (var d in Midway) if (d.title == title) return d;
        foreach (var d in Season) if (d.title == title) return d;
        return null;
    }

    // 잠에서 깬 직후 GameManager.Sleep이 부름. 엔딩이 나오면 true
    public bool CheckMorning(GameManager gm)
    {
        if (!string.IsNullOrEmpty(gm.stats.ending)) return true;
        Def hit = null;
        foreach (var d in Midway) if (d.when(gm)) { hit = d; break; }
        if (hit == null && gm.day > Calendar.SeasonEndDay)
            foreach (var d in Season) if (d.when(gm)) { hit = d; break; }
        if (hit == null) return false;
        gm.stats.ending = hit.title;
        Show(hit);
        return true;
    }

    // 엔딩 이름 목록 (확인용)
    public static IEnumerable<string> AllTitles()
    {
        foreach (var d in Midway) yield return d.title;
        foreach (var d in Season) yield return d.title;
    }

    // 지금 상태로 판정하면 어떤 본편 엔딩인지 (확인용, 화면은 안 띄움)
    public static string Judge(GameManager gm)
    {
        foreach (var d in Midway) if (d.when(gm)) return d.title;
        foreach (var d in Season) if (d.when(gm)) return d.title;
        return null;
    }

    void Show(Def d)
    {
        if (d == null) return;
        shown = d;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        if (shown != null && !PauseMenu.IsOpen) { Time.timeScale = 0f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }

    void OnGUI()
    {
        if (shown == null || PauseMenu.IsOpen) return;
        var gm = GameManager.Instance;
        GUI.depth = -8;

        GUI.color = new Color(0, 0, 0, 0.92f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        UIScale.Apply();
        float W = UIScale.W, H = UIScale.H;
        var small = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, normal = { textColor = shown.bad ? new Color(1f, 0.55f, 0.55f) : new Color(1f, 0.85f, 0.45f) } };
        var title = new GUIStyle(GUI.skin.label) { fontSize = 60, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var body = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.UpperCenter, wordWrap = true };
        var info = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.75f, 0.75f, 0.75f) } };

        float y = H * 0.16f;
        GUI.Label(new Rect(0, y, W, 34), shown.bad ? "— 가게의 끝 —" : "— 엔딩 —", small);
        y += 44;
        GUI.Label(new Rect(0, y, W, 80), shown.title, title);
        y += 120;
        GUI.Label(new Rect(W / 2 - 450, y, 900, 240), shown.text, body);
        y += 240;

        // 후일담: 친해진 사람들의 그 뒤 이야기
        if (gm != null)
        {
            var epi = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(1f, 0.78f, 0.86f) } };
            foreach (var line in Characters.Epilogues(gm))
            {
                GUI.Label(new Rect(W / 2 - 500, y, 1000, 30), line, epi);
                y += 32;
            }
        }
        y += 20;
        if (gm != null)
            GUI.Label(new Rect(0, y, W, 30),
                $"{Calendar.DateString(gm.day)} · {gm.gold} G · 빚 {gm.debt} G · 신뢰 {gm.trust} · 명성 {gm.fame} · 뒷골목 {gm.shady}", info);
        y += 70;

        if (GUI.Button(new Rect(W / 2 - 140, y, 280, 60), "타이틀로", new GUIStyle(GUI.skin.button) { fontSize = 26 }))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Title");
        }
        UIScale.Reset();
    }
}
