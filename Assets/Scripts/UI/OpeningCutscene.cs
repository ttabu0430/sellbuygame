using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 새 게임 오프닝: 모험가를 그만둔 주인공이 가게로 걸어오고, 옛 동료 드워프가 가게 앞에서 맞아 가게를 넘겨주고 떠남
// 인물이 움직이고, 말은 아래 대화 상자(TutorialOverlay.TalkBox)로 한 줄씩 (클릭·Space·Enter·E로 넘김)
// 끝나면 주인공은 가게 안으로 들어가고, 조수의 튜토리얼이 이어짐 (FirstDaysGuide)
// GameManager가 새 게임일 때(pendingIntro) 붙임. 도는 동안 플레이어 조작·튜토리얼은 멈춤
public class OpeningCutscene : MonoBehaviour
{
    public static bool Playing { get; private set; }

    // 자리 (Game 씬 기준: 가게 동쪽 벽에 카운터 창, 그 바깥이 손님이 오는 마당)
    static readonly Vector3 WalkFrom = new Vector3(14.5f, 0, -7.5f);  // 주인공이 걸어오기 시작하는 곳 (마당 끝)
    static readonly Vector3 WalkMid = new Vector3(11.5f, 0, -4.5f);   // "저곳인가.." 하는 곳
    static readonly Vector3 WalkTo = new Vector3(10.6f, 0, -3.4f);    // 드워프 앞에 서는 곳 (3m쯤 떨어져서)
    static readonly Vector3 DwarfAt = new Vector3(7.4f, 0, 0.6f);     // 드워프가 기다리는 곳 (카운터 창 옆)
    static readonly Vector3 DwarfMeet = new Vector3(8.4f, 0, -1.0f);  // 드워프가 다가와 서는 곳
    static readonly Vector3 DwarfLeave = new Vector3(15f, 0, 8f);     // 드워프가 떠나는 쪽
    static readonly Vector3 ShopFront = new Vector3(6f, 1.4f, -1f);   // 가게 정면 (바라볼 곳)
    const float DwarfHeight = 1.15f;

    const string Me = "나";
    static string Dwarf => FirstDaysGuide.DwarfName;

    PlayerController player;
    Vector3 insidePos; Quaternion insideRot;
    Transform dwarf;
    string speaker, line;   // 지금 대화 상자 (line이 null이면 안 보임)
    bool next;
    float lineStart;
    bool leaving;           // 드워프가 떠나는 중 (주인공 쪽을 보지 않음)

    public static void Begin()
    {
        if (Playing) return;
        new GameObject("OpeningCutscene").AddComponent<OpeningCutscene>();
    }

    void Start()
    {
        Playing = true;
        player = FindAnyObjectByType<PlayerController>();
        insidePos = player.transform.position; insideRot = player.transform.rotation;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(body.GetComponent<Collider>());
        body.name = "Dwarf";
        body.transform.localScale = new Vector3(0.85f, DwarfHeight / 2f, 0.85f); // 작고 다부진 몸
        body.GetComponent<Renderer>().material.color = new Color(0.55f, 0.4f, 0.3f);
        dwarf = body.transform;
        PlaceDwarf(DwarfAt);

        StartCoroutine(Run());
    }

    void OnDestroy() { Playing = false; }

    IEnumerator Run()
    {
        // 1) 마당 끝에서 가게 쪽으로 걸어옴
        Look(WalkFrom, ShopFront);
        yield return Walk(WalkFrom, WalkMid, 2.5f, () => ShopFront);
        yield return Say(Me, "저곳인가..");

        // 2) 가게 앞의 드워프가 알아보고 다가옴
        yield return Say(Dwarf, "여어~ 오랜만이네! 드디어 왔구먼!");
        StartCoroutine(MoveDwarf(DwarfAt, DwarfMeet, 2f));
        yield return Walk(WalkMid, WalkTo, 2f, () => dwarf.position + Vector3.up * 0.4f);

        // 3) 인수인계
        yield return Say(Me, "오랜만이야. 편지 받고 바로 왔어.");
        yield return Say(Dwarf, "모험은 접었다믄서? 잘했네, 잘했어.\n몸 성할 때 그만두는 게 제일이여.");
        yield return Say(Dwarf, "나는 이번에 고향으로 돌아가기로 했구먼.\n그래서 말인디... 이 전당포를 자네가 맡아 주게.");
        yield return Say(Me, "전당포? 나는 무기 보는 눈밖에 없는데.");
        yield return Say(Dwarf, "허허, 그거면 충분하네.\n나머진 하다 보면 다 배워지는 법이여.");
        yield return Say(Dwarf, $"가게엔 내 {FirstDaysGuide.AssistantName} 아이가 있네.\n갈 데 없는 아이니께, 잘 좀 부탁하네.");
        yield return Say(Dwarf, $"임대료는 9월 {WeeklyBill.FirstPayDay}일부터 매주 월요일 아침이구먼.\n11월 말까지 가게 잘 지켜 주게.");
        yield return Say(Dwarf, "자, 열쇠 받게.\n가끔 들러서 들여다볼 테니께, 너무 걱정 말고.");
        yield return Say(Me, "고마워. 잘 지켜 볼게.");
        yield return Say(Dwarf, "그럼, 잘 있게나!");

        // 4) 드워프가 떠남 (주인공은 뒷모습을 바라봄)
        float t = 0, dur = 3f;
        var keep = player.transform.position;
        leaving = true;
        StartCoroutine(MoveDwarf(DwarfMeet, DwarfLeave, dur));
        while (t < dur) { t += Time.deltaTime; Look(keep, dwarf.position + Vector3.up * 0.4f); yield return null; }

        yield return Say("", "그렇게 9월 1일, 당신의 전당포가 문을 열었어요.");

        // 5) 가게 안으로
        Destroy(dwarf.gameObject);
        player.Teleport(insidePos, insideRot);
        Destroy(gameObject);
    }

    // 주인공을 from → to로 걸어가게 함 (바라볼 곳은 매 프레임 lookAt())
    IEnumerator Walk(Vector3 from, Vector3 to, float dur, System.Func<Vector3> lookAt)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            Look(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur)), lookAt());
            yield return null;
        }
        Look(to, lookAt());
    }

    IEnumerator MoveDwarf(Vector3 from, Vector3 to, float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            PlaceDwarf(Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur)));
            if (leaving) { var dir = to - from; dir.y = 0; dwarf.rotation = Quaternion.LookRotation(dir); } // 떠날 땐 가는 쪽을 봄
            yield return null;
        }
        PlaceDwarf(to);
    }

    void PlaceDwarf(Vector3 at)
    {
        dwarf.position = at + Vector3.up * (DwarfHeight / 2f);
        if (leaving) return;
        var face = player.transform.position - dwarf.position; face.y = 0;
        if (face.sqrMagnitude > 0.01f) dwarf.rotation = Quaternion.LookRotation(face);
    }

    void Look(Vector3 at, Vector3 target) => player.StandAndLook(at, target);

    // 대화 상자에 한 줄 띄우고 넘길 때까지 기다림
    IEnumerator Say(string who, string text)
    {
        speaker = who; line = text; next = false; lineStart = Time.unscaledTime;
        while (!next) yield return null;
        line = null;
    }

    // 지금 말을 넘김 (시험용으로도 씀)
    public static void NextLine() { var c = FindAnyObjectByType<OpeningCutscene>(); if (c != null && c.line != null) c.next = true; }

    void Update()
    {
        if (line == null || PauseMenu.IsOpen || Time.unscaledTime - lineStart < 0.25f) return;
        var kb = Keyboard.current; var mouse = Mouse.current;
        if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame)) next = true;
    }

    void OnGUI()
    {
        if (line == null || PauseMenu.IsOpen) return;
        GUI.depth = -100;
        UIScale.Apply();
        TutorialOverlay.TalkBox(speaker, line, 0, 0, UIScale.W, UIScale.H);
        UIScale.Reset();
    }
}
