using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 새 게임 오프닝: 모험에 지친 주인공이 가게를 내놓는다는 드워프의 편지를 받고, 도시 골목을 돌고 돌아 지도를 보며 가게를 찾아오고, 옛 동료 드워프가 가게 앞에서 맞아 가게를 넘겨주고 떠남
// 인물이 움직이고, 말은 아래 대화 상자(TutorialOverlay.TalkBox)로 한 줄씩 (클릭·Space·Enter·E로 넘김)
// 끝나면 주인공은 가게 안으로 들어가고, 조수의 튜토리얼이 이어짐 (FirstDaysGuide)
// GameManager가 새 게임일 때(pendingIntro) 붙임. 도는 동안 플레이어 조작·튜토리얼은 멈춤
public class OpeningCutscene : MonoBehaviour
{
    public static bool Playing { get; private set; }

    // 자리 (Game 씬 기준: 가게 동쪽 벽에 카운터 창, 그 바깥이 손님이 오는 마당)
    // 골목길 (씬의 Town: 가게 남쪽의 가게들이 늘어선 도시). 큰길 → 골목을 돌고 돌아 → 마당으로 나옴
    static readonly Vector3[] Alley =
    {
        new Vector3(35f, 0, -25f), new Vector3(35f, 0, -22.5f),   // 큰길 (모퉁이 바로 앞에서 시작)
        new Vector3(24.5f, 0, -22.5f),                            // 서쪽 골목
        new Vector3(24.5f, 0, -13.5f),                            // 북쪽 골목 (끝에서 지도를 봄)
    };
    static readonly Vector3[] Alley2 =
    {
        new Vector3(24.5f, 0, -13.5f), new Vector3(15.5f, 0, -13.5f), // 서쪽 골목
        new Vector3(15.5f, 0, -9.5f),                                  // 마당으로 나가는 골목
    };
    const float WalkSpeed = 4.5f; // 골목 걷는 빠르기 (m/초, 오프닝이 늘어지지 않게 조금 빠르게)
    static readonly Vector3 WalkFrom = new Vector3(14.5f, 0, -7.5f);  // 골목을 나와 마당에 들어선 곳
    static readonly Vector3 WalkMid = new Vector3(11.5f, 0, -4.5f);   // "저곳인가.." 하는 곳
    static readonly Vector3 WalkTo = new Vector3(10.6f, 0, -3.4f);    // 드워프 앞에 서는 곳 (3m쯤 떨어져서)
    static readonly Vector3 DwarfAt = new Vector3(7.4f, 0, 0.6f);     // 드워프가 기다리는 곳 (카운터 창 옆)
    static readonly Vector3 DwarfMeet = new Vector3(8.4f, 0, -1.0f);  // 드워프가 다가와 서는 곳
    static readonly Vector3 DwarfLeave = new Vector3(15f, 0, 8f);     // 드워프가 떠나는 쪽
    static readonly Vector3 ShopFront = new Vector3(6f, 1.4f, -1f);   // 가게 정면 (바라볼 곳)
    static readonly Vector3 AssistantFrom = new Vector3(6.5f, 0, -5.2f); // 조수가 나오는 곳 (가게 남쪽 모퉁이)
    static readonly Vector3 AssistantMeet = new Vector3(7.7f, 0, -2.3f); // 드워프 옆에 서는 곳
    const float DwarfHeight = 1.15f;
    const float AssistantHeight = 1.45f;

    const string Me = "나";
    static string Dwarf => FirstDaysGuide.DwarfName;
    static string Helper => FirstDaysGuide.AssistantName;

    PlayerController player;
    Vector3 insidePos; Quaternion insideRot;
    Transform dwarf, assistant;
    GameObject map;          // 손에 든 지도 (지도를 보는 동안만)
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

    public static int EndedFrame = -1; // 끝난 프레임 (그 프레임의 Esc로 일시정지 메뉴가 열리지 않게)
    void OnDestroy() { Playing = false; EndedFrame = Time.frameCount; }

    IEnumerator Run()
    {
        // 1) 가게들이 늘어선 도시의 골목을 돌고 돌아 걸어옴
        yield return WalkPath(Alley);
        // 골목 끝에서 지도를 펼쳐 봄
        map = ShowMap();
        yield return Say(Me, "분명 이 근처인데...");
        Destroy(map);
        yield return WalkPath(Alley2);

        // 2) 골목을 나오자 가게가 보임
        yield return Walk(Alley2[Alley2.Length - 1], WalkFrom, 0.6f, () => ShopFront);
        yield return Walk(WalkFrom, WalkMid, 1.8f, () => ShopFront);
        yield return Say(Me, "저곳인가..");

        // 3) 가게 앞의 드워프가 알아보고 반갑게 뛰어오며 인사
        StartCoroutine(Hop(DwarfAt, 2));
        yield return Say(Dwarf, "여어~ 오랜만이네! 드디어 왔구만!");
        StartCoroutine(MoveDwarf(DwarfAt, DwarfMeet, 2f));
        yield return Walk(WalkMid, WalkTo, 2f, () => dwarf.position + Vector3.up * 0.4f);

        // 3) 인수인계: 가게를 내놓는다는 편지를 받고 온 주인공에게 드워프가 가게를 넘겨줌
        yield return Say(Me, "편지 받고 바로 왔어. 가게를 내놓는다며?");
        yield return Say(Dwarf, "그려. 고향으로 돌아가기로 했구먼.\n자네가 맡아 준다니 한시름 놨네.");
        yield return Say(Dwarf, "근디 모험은 정말 접은 겐가?");
        yield return Say(Me, "응. 모험이고 던전이고 이제 지긋지긋해.");
        yield return Say(Dwarf, "허허, 잘 생각했네.\n무기 보는 눈이면 장사도 금방 배울 걸세.");
        yield return Say(Dwarf, "가게엔 내 밑에서 일하던 아이가 있네.\n갈 데 없는 아이니께, 잘 좀 부탁하네.");
        // 조수가 가게 모퉁이에서 달려 나와 끼어듦
        assistant = MakeBody("Assistant", AssistantHeight, new Color(0.85f, 0.75f, 0.55f));
        yield return MoveBody(assistant, AssistantFrom, AssistantMeet, AssistantHeight, 1.5f);
        yield return Say(Helper, $"안녕하세요, 사장님! 저는 {FirstDaysGuide.AssistantName}예요.\n모르는 게 있으면 제가 다 가르쳐 드릴게요!");
        yield return Say(Dwarf, "이 녀석 보게, 벌써부터 신이 났구먼.");
        yield return Say(Helper, "드워프님, 고향 가시면 술 좀 줄이세요!");
        yield return Say(Dwarf, $"끝까지 잔소리구먼.\n임대료는 9월 {WeeklyBill.FirstPayDay}일부터 매주 월요일 아침에 내면 되네.");
        yield return Say(Dwarf, "자, 열쇠 받게. 어디 보자...\n어느 게 창고 열쇠였더라...");
        yield return Say(Helper, "그거 제가 다 표시해 뒀어요.");
        yield return Say(Dwarf, "허허, 그럼 됐구먼.\n잘 지내게. 언젠간 한 번 들를지도 모르겄네.");

        // 4) 드워프가 떠남 (주인공은 뒷모습을 바라봄)
        float t = 0, dur = 3f;
        var keep = player.transform.position;
        leaving = true;
        StartCoroutine(MoveDwarf(DwarfMeet, DwarfLeave, dur));
        while (t < dur) { t += Time.deltaTime; Look(keep, dwarf.position + Vector3.up * 0.4f); yield return null; }

        // 5) 조수가 첫 손님이 왔다고 알림 (주인공은 조수 쪽으로 돌아봄)
        Look(keep, assistant.position + Vector3.up * 0.4f);
        yield return Say(Helper, "사장님, 오늘의 첫 손님이 왔어요!\n거래를 해 볼까요?");

        yield return Say("", "그렇게 9월 1일, 당신의 전당포가 문을 열었어요.");

        Finish();
    }

    // 끝 (또는 Esc로 건너뜀): 인물을 치우고 가게 안으로
    void Finish()
    {
        StopAllCoroutines();
        if (dwarf != null) Destroy(dwarf.gameObject);
        if (assistant != null) Destroy(assistant.gameObject);
        if (map != null) Destroy(map);
        // 가게 안 처음 자리에서 카운터를 바라보게 (첫 할 일이 카운터에서 가게 열기)
        var counter = FindAnyObjectByType<SellCounter>();
        var face = counter != null ? counter.transform.position - insidePos : Vector3.zero;
        face.y = 0;
        player.Teleport(insidePos, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : insideRot);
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

    // 길(점들)을 따라 일정한 빠르기로 걸음. 몇 걸음 앞을 보며 걸어서 모퉁이에서 자연스럽게 돎
    IEnumerator WalkPath(Vector3[] path)
    {
        float total = 0;
        for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
        for (float d = 0; d < total; d += WalkSpeed * Time.deltaTime)
        {
            Look(PathAt(path, d), PathAt(path, d + 3f) + Vector3.up * 1.6f);
            yield return null;
        }
        Look(path[path.Length - 1], path[path.Length - 1] + (path[path.Length - 1] - path[path.Length - 2]).normalized + Vector3.up * 1.6f);
    }

    static Vector3 PathAt(Vector3[] path, float d)
    {
        for (int i = 1; i < path.Length; i++)
        {
            float len = Vector3.Distance(path[i - 1], path[i]);
            if (d <= len) return Vector3.Lerp(path[i - 1], path[i], d / len);
            d -= len;
        }
        var last = path[path.Length - 1];
        return last + (last - path[path.Length - 2]).normalized * d; // 끝을 지나면 그대로 앞쪽
    }

    // 손에 든 지도 (임시 모양: 판 하나). 시선을 조금 내려 지도를 봄
    GameObject ShowMap()
    {
        var cam = player.GetComponentInChildren<Camera>().transform;
        var at = player.transform.position;
        Look(at, Alley2[1] + Vector3.up * 1.2f); // 다음 골목 쪽을 보며 (시선은 조금 아래)
        var map = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(map.GetComponent<Collider>());
        map.name = "Map";
        map.transform.SetParent(cam, false);
        map.transform.localPosition = new Vector3(0, 0.02f, 0.5f); // 대화 상자에 가리지 않게 화면 가운데쯤
        map.transform.localRotation = Quaternion.Euler(25f, 0, 0); // 위쪽이 조금 멀게 (손에 든 것처럼)
        map.transform.localScale = new Vector3(0.36f, 0.26f, 0.004f);
        map.GetComponent<Renderer>().material.color = new Color(0.85f, 0.78f, 0.6f);
        return map;
    }

    // 제자리에서 통통 뜀 (반가워서)
    IEnumerator Hop(Vector3 at, int times)
    {
        for (int i = 0; i < times; i++)
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                PlaceDwarf(at + Vector3.up * Mathf.Sin(t / 0.35f * Mathf.PI) * 0.25f);
                yield return null;
            }
        PlaceDwarf(at);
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

    // 조수 같은 인물 몸 (캡슐, 충돌 없음)
    Transform MakeBody(string name, float height, Color color)
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(body.GetComponent<Collider>());
        body.name = name;
        body.transform.localScale = new Vector3(0.6f, height / 2f, 0.6f);
        body.GetComponent<Renderer>().material.color = color;
        return body.transform;
    }

    // 인물을 from → to로 옮김 (가는 동안은 가는 쪽, 도착하면 주인공 쪽을 봄)
    IEnumerator MoveBody(Transform body, Vector3 from, Vector3 to, float height, float dur)
    {
        var dir = to - from; dir.y = 0;
        body.rotation = Quaternion.LookRotation(dir);
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            body.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur)) + Vector3.up * (height / 2f);
            yield return null;
        }
        body.position = to + Vector3.up * (height / 2f);
        var face = player.transform.position - body.position; face.y = 0;
        if (face.sqrMagnitude > 0.01f) body.rotation = Quaternion.LookRotation(face);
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
    public static void Skip() { var c = FindAnyObjectByType<OpeningCutscene>(); if (c != null) c.Finish(); } // Esc와 같음 (시험용으로도 씀)
    public static void NextLine() { var c = FindAnyObjectByType<OpeningCutscene>(); if (c != null && c.line != null) c.next = true; }

    void Update()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Finish(); return; } // 건너뛰기 (일시정지 메뉴는 오프닝 동안 안 열림)
        if (line == null || Time.unscaledTime - lineStart < 0.25f) return;
        if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame)) next = true;
    }

    void OnGUI()
    {
        GUI.depth = -100;
        UIScale.Apply();
        var skip = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperRight, normal = { textColor = new Color(1, 1, 1, 0.6f) } };
        GUI.Label(new Rect(0, 24, UIScale.W - 32, 30), "Esc 건너뛰기", skip);
        if (line != null) TutorialOverlay.TalkBox(speaker, line, 0, 0, UIScale.W, UIScale.H);
        UIScale.Reset();
    }
}
