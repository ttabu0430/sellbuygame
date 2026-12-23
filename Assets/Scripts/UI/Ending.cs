using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 엔딩 판정과 엔딩 화면
// 2026-12-22: 엔딩 조건은 모두 비워 둠 (when 없음 = 안 나옴). 지금은 본편이 끝나면 늘 '그럭저럭 버틴 가게'. 조건은 나중에 정함
// - 중간 엔딩: 매일 아침(잠에서 깬 뒤, 월요일 정산 다음) 확인. 감옥행 / 압류된 가게
// - 본편 엔딩: 1월 1일(Calendar.SeasonEndDay)을 보내고 잠들면 판정. 위에서부터 처음 맞는 엔딩 하나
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
            // 조건 미정
            text = "장물이 세 번째로 적발되던 날,\n경비대장 하겐이 직접 수갑을 채웠다.\n\n내 가게 문에는 경비대의 봉인이 붙었다." },
        new Def { title = "압류된 가게", bad = true,
            // 조건 미정 (예전: 빚 500 G 이상, 또는 임대료 3주 밀림)
            text = "집행관이 가게 문에 압류 딱지를 붙였다.\n\n내가 지키던 간판이\n빚 문서 한 장에 내려갔다." },
    };

    // 본편 엔딩 (1월 1일 이후, 위에서부터 처음 맞는 것)
    static readonly List<Def> Season = new List<Def>
    {
        new Def { title = "마을 제일의 전당포", // 왕국 제일의 부자와 합침
            // 조건 미정
            text = "마을 사람들은 믿고, 모험가들은 이름을 안다.\n금고가 모자라 지하실까지 팠다.\n\n낡은 간판을 내리고\n오늘 내 이름이 새겨진 새 간판을 걸었다." },
        new Def { title = "왕녀의 친구",
            // 조건 미정
            text = "허름한 차림의 그 여행자가\n오늘은 왕실 마차를 타고 왔다.\n\n\"정직한 상인은 드물지. 앞으로도 친구로 지내 주겠나?\"" },
        new Def { title = "도박의 신",
            // 조건 미정
            text = "도박장 주인이 정중하게 고개를 숙였다.\n\"제발 다시는 오지 말아 주십시오.\"\n\n출입 금지는 도박꾼에게 최고의 훈장이다." },
        new Def { title = "경매장의 큰손",
            // 조건 미정
            text = "내가 손을 들면 경매장이 조용해진다.\n\n경매인은 이제 경매를 시작하기 전에\n내 눈치부터 본다." },
        new Def { title = "최고의 대장장이", // 대장장이의 길 + 전설의 무기 장인
            // 조건 미정
            text = "내 손에서 태어난 무기에는 이름이 붙는다.\n\n모루 소리가 그치지 않는 가게에\n먼 나라의 기사들까지 말을 달려왔다." },
        new Def { title = "그럭저럭 버틴 가게",
            when = g => true,
            text = "대단한 일은 없었다.\n그래도 가게는 아직 문을 열고 있다.\n\n새해 첫날, 남은 겨울을 버틸 준비를 한다." },
    };

    Def shown;

    void Awake() => Instance = this;

    // 저장된 엔딩이 있으면 다시 보여 줌
    void Start()
    {
        var gm = GameManager.Instance;
        if (gm != null && !string.IsNullOrEmpty(gm.stats.ending))
        {
            var d = Find(gm.stats.ending);
            if (d != null) Show(d); else gm.stats.ending = null; // 지운 엔딩이 든 예전 저장
        }
    }

    static Def Find(string title)
    {
        if (title == "왕국 제일의 부자") title = "마을 제일의 전당포"; // 합친 엔딩 (예전 저장)
        if (title == "대장장이의 길" || title == "전설의 무기 장인") title = "최고의 대장장이";
        foreach (var d in Midway) if (d.title == title) return d;
        foreach (var d in Season) if (d.title == title) return d;
        return null;
    }

    // 잠에서 깬 직후 GameManager.Sleep이 부름. 엔딩이 나오면 true
    public bool CheckMorning(GameManager gm)
    {
        if (!string.IsNullOrEmpty(gm.stats.ending) && Find(gm.stats.ending) == null) gm.stats.ending = null; // 지운 엔딩이 든 예전 저장: 다시 판정
        if (!string.IsNullOrEmpty(gm.stats.ending)) return true;
        Def hit = null;
        foreach (var d in Midway) if (d.when != null && d.when(gm)) { hit = d; break; }
        if (hit == null && gm.day > Calendar.SeasonEndDay)
            foreach (var d in Season) if (d.when != null && d.when(gm)) { hit = d; break; }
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
        foreach (var d in Midway) if (d.when != null && d.when(gm)) return d.title;
        foreach (var d in Season) if (d.when != null && d.when(gm)) return d.title;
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
            if (gm != null) SaveSystem.Save(gm); // 장면이 사라지기 전에 자동 저장
            SceneManager.LoadScene("Title");
        }
        UIScale.Reset();
    }
}
