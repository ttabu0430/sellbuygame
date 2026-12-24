using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 새 게임 오프닝: (검은 화면) 드워프의 편지를 읽고 왜 찾아가는지 짧게 혼잣말 → 골목이 밝아짐. 모험에 지친 주인공이 가게를 내놓는다는 드워프의 편지를 받고, 도시 골목을 돌고 돌아 지도를 보며 가게를 찾아오고, 옛 동료 드워프가 가게 앞에서 맞아 가게를 넘겨주고 떠남
// 인물이 움직이고, 말은 아래 대화 상자(TutorialOverlay.TalkBox)로 한 줄씩 (클릭·Space·Enter·E로 넘김)
// 끝나면 주인공은 가게 안으로 들어가고, 조수의 튜토리얼이 이어짐 (FirstDaysGuide)
// GameManager가 새 게임일 때(pendingIntro) 붙임. 도는 동안 플레이어 조작·튜토리얼은 멈춤
public class OpeningCutscene : MonoBehaviour
{
    public static bool Playing { get; private set; }
    bool finished; // 끝까지 보거나 건너뛰어서 끝남 (가게 안에서 첫 손님과 시작)

    // 자리 (Game 씬 기준: 가게 동쪽 벽에 카운터 창, 그 바깥이 손님이 오는 마당)
    // 골목길 (씬의 Town: 가게 남쪽의 가게들이 늘어선 도시). 큰길 → 골목을 돌고 돌아 → 마당으로 나옴
    static readonly Vector3[] Alley =
    {
        new Vector3(30.5f, 0, -22.5f),                            // 서쪽 골목 중간에서 시작 (오프닝이 늘어지지 않게)
        new Vector3(24.5f, 0, -22.5f),
        new Vector3(24.5f, 0, -13.5f),                            // 북쪽 골목 (끝에서 지도를 봄)
    };
    static readonly Vector3[] Alley2 =
    {
        new Vector3(24.5f, 0, -13.5f), new Vector3(15.5f, 0, -13.5f), // 서쪽 골목
        new Vector3(15.5f, 0, -9.5f),                                  // 마당으로 나가는 골목
        new Vector3(14.5f, 0, -7.5f),                                  // 골목을 나와 마당에 들어선 곳 (여기부터 가게를 봄)
        new Vector3(11.5f, 0, -4.5f),                                  // "저곳인가.." 하는 곳 (WalkMid)
    };
    const int Alley2SeeShop = 2;  // Alley2에서 이 점을 지나면 가게 쪽을 봄 (골목을 빠져나올 때)
    const float WalkSpeed = 5.2f; // 골목 걷는 빠르기 (m/초)
    const float EaseDist = 1.6f;  // 멈출 때 이 거리 동안 천천히 (뚝 멈추지 않게)
    const float TurnRate = 5f;    // 시선이 돌아가는 빠르기 (클수록 빨리, 휙 돌지 않게)
    static Vector3 WalkMid => Alley2[Alley2.Length - 1];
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
    // 시선: 장면들은 서 있을 곳과 볼 곳만 정하고(Look), 실제 시선은 LateUpdate에서 그쪽으로 부드럽게 돌아감
    Vector3 standAt, lookGoal, lookDir;
    bool lookSet;
    float eyeHeight;
    float fade;             // 마지막 말에서 화면이 어두워짐 (0~1)
    string letter;          // 화면 가운데 편지 (null이면 안 보임)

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
        eyeHeight = player.GetComponentInChildren<Camera>().transform.position.y - player.transform.position.y;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(body.GetComponent<Collider>());
        body.name = "Dwarf";
        body.transform.localScale = new Vector3(0.85f, DwarfHeight / 2f, 0.85f); // 작고 다부진 몸
        Paint.Set(body, new Color(0.55f, 0.4f, 0.3f));
        dwarf = body.transform;
        PlaceDwarf(DwarfAt);

        StartCoroutine(Run());
    }

    public static int EndedFrame = -1; // 끝난 프레임 (그 프레임의 Esc로 일시정지 메뉴가 열리지 않게)
    void OnDestroy()
    {
        Playing = false; EndedFrame = Time.frameCount;
        if (finished) StartFirstDay(); // 장면을 닫거나 플레이를 멈출 때는 아님
    }

    // 오프닝을 뺐을 때: 바로 가게 안에서 카운터를 보며 시작
    public static void StartInShop()
    {
        var player = FindAnyObjectByType<PlayerController>();
        FaceCounter(player, player.transform.position, player.transform.rotation);
        ScreenFade.In(1f);
        StartFirstDay();
    }

    // 가게 안 처음 자리에서 카운터를 바라보게 (첫 할 일이 카운터에서 가게 열기)
    static void FaceCounter(PlayerController player, Vector3 at, Quaternion rot)
    {
        float eye = player.GetComponentInChildren<Camera>().transform.position.y - player.transform.position.y;
        var counter = FindAnyObjectByType<SellCounter>();
        var face = counter != null ? counter.transform.position - at : Vector3.zero;
        face.y = 0;
        player.Teleport(at, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : rot);
        player.StandAndLook(at, at + player.transform.forward + Vector3.up * eye); // 고개도 똑바로 (골목에서 숙인 채로 남지 않게)
    }

    // 오프닝이 끝나면: 가게 안에서 조수의 안내(FirstDaysGuide 0단계)로 이어지고, 그동안 첫 손님(숙련 모험가)이 이미 카운터 앞에 와서 기다림
    // 안내 끝에 조수가 "어! 손님이 와 있어요!" → 카운터에서 E로 가게를 열면 바로 그 손님과 거래
    static void StartFirstDay()
    {
        var gm = GameManager.Instance;
        var cm = CustomerManager.Instance;
        if (gm == null || cm == null || gm.day != 1 || gm.stats.openedShop || cm.Current != null) return;
        cm.SpawnWaiting();
    }

    IEnumerator Run()
    {
        // 0) 검은 화면에 드워프의 편지 (가게를 내놓으면 연락하라던 약속) → 모험 대신 가게를 하고 싶어 인수하러 간다는 혼잣말 → 골목이 밝아지며 걷기 시작
        Look(Alley[0], Alley[1] + Vector3.up * eyeHeight); // 뒤에서 골목 첫 자리에 서 있게
        fade = 1f;
        yield return ShowLetter($"자네, 잘 지내는가.\n\n나는 이제 고향으로 돌아가려 하네.\n예전에 자네가, 내가 가게를 내놓을 땐\n꼭 연락하라고 했었지?\n\n도시 골목의 내 전당포를 이제 내놓네.\n생각이 있으면 들르게.\n\n— {Dwarf}");
        yield return Say(Me, "지긋지긋한 모험은 이제 끝이다.\n드디어 내 가게를 꾸려 볼 수 있겠어.");
        StartCoroutine(FadeIn(1f));

        // 1) 가게들이 늘어선 도시의 골목을 돌고 돌아 걸어옴
        yield return WalkPath(Alley, false, -1);
        // 골목 끝에서 지도를 펼쳐 봄
        map = ShowMap();
        yield return Say(Me, "이쯤일 텐데...");
        yield return Say(Me, "아니, 지도를 왜 이렇게 못 그린 거야?\n이게 집이야, 감자야?");
        Destroy(map);
        // 2) 골목을 돌아 나오면 가게가 보임 (나오는 길에 가게 쪽으로 고개를 돌리며 이어서 걸음)
        yield return WalkPath(Alley2, true, Alley2SeeShop);
        yield return Say(Me, "저곳인가..");

        // 3) 가게 앞의 드워프가 알아보고 반갑게 뛰어오며 인사
        var hop = StartCoroutine(Hop(DwarfAt, 2));
        yield return Say(Dwarf, "여어~ 오랜만이네! 드디어 왔구만!");
        StopCoroutine(hop); // 말을 빨리 넘겨도 뛰던 드워프가 제자리로 툭 떨어지지 않게 (지금 높이에서 이어서 다가옴)
        StartCoroutine(MoveDwarf(dwarf.position - Vector3.up * (DwarfHeight / 2f), DwarfMeet, 2f));
        yield return Walk(WalkMid, WalkTo, 2f, () => dwarf.position + Vector3.up * 0.4f);

        // 3) 인수인계: 가게를 내놓는다는 편지를 받고 온 주인공에게 드워프가 가게를 넘겨줌
        yield return Say(Me, "편지 받고 바로 왔어. 가게를 내놓는다며?");
        yield return Say(Dwarf, "그려. 고향으로 돌아가기로 했구먼.\n자네가 인수한다니 한시름 놨네.\n근디 모험은 정말 접은 겐가?"); // 같은 사람 말은 한 칸에 (넘기는 횟수 줄이기)
        yield return Say(Me, "응. 모험이고 던전이고 이제 지긋지긋해.");
        yield return Say(Dwarf, "허허, 잘 생각했네.\n좋은 무기를 많이 다뤄 봤으니 감정도 잘할 걸세.");
        yield return Say(Dwarf, "가게엔 내 밑에서 일하던 아이가 있네.\n갈 데 없는 아이니께, 잘 좀 부탁하네.");
        // 조수가 가게 모퉁이에서 달려 나와 끼어듦
        assistant = MakeBody("Assistant", AssistantHeight, new Color(0.85f, 0.75f, 0.55f));
        yield return MoveBody(assistant, AssistantFrom, AssistantMeet, AssistantHeight, 1.5f);
        yield return Say(Helper, $"안녕하세요, 사장님! 저는 {FirstDaysGuide.AssistantName}예요.\n모르는 게 있으면 제가 다 가르쳐 드릴게요!");
        yield return Say(Dwarf, "이 녀석 보게, 벌써부터 신이 났구먼.");
        yield return Say(Helper, "드워프님, 고향 가시면 술 좀 줄이세요!");
        yield return Say(Dwarf, $"끝까지 잔소리구먼.\n임대료는 {Calendar.StartMonth}월 {WeeklyBill.FirstPayDay}일부터 3주마다 월요일 아침에 내면 되네.\n세금은 달마다 마지막 날에 따로 걷어 가고.");
        yield return Say(Dwarf, "자, 열쇠 받게. 어디 보자...\n어느 게 창고 열쇠였더라...");
        yield return Say(Helper, "그거 제가 다 표시해 뒀어요.");
        yield return Say(Dwarf, "허허, 그럼 됐구먼.\n잘 지내게. 언젠간 한 번 들를지도 모르겄네.");

        // 4) 드워프가 떠남 (주인공은 뒷모습을 바라봄)
        float t = 0, dur = 3f;
        var keep = player.transform.position;
        leaving = true;
        StartCoroutine(MoveDwarf(DwarfMeet, DwarfLeave, dur));
        while (t < dur) { t += Time.deltaTime; Look(keep, dwarf.position + Vector3.up * 0.4f); yield return null; }

        // 5) 조수가 가게로 들어가자고 함 (첫 손님은 가게 안에서 알아챔) (주인공은 조수 쪽으로 돌아봄)
        Look(keep, assistant.position + Vector3.up * 0.4f);
        yield return Say(Helper, "자, 사장님! 이제 가게로 들어가요!");

        StartCoroutine(FadeOut(1.2f)); // 마지막 말 동안 화면이 어두워지고, 가게 안에서 다시 밝아짐
        yield return Say("", $"그렇게 {Calendar.StartMonth}월 1일, 당신의 전당포가 문을 열었어요.");

        Finish();
    }

    // 끝 (또는 Esc로 건너뜀): 인물을 치우고 가게 안으로
    void Finish()
    {
        finished = true;
        StopAllCoroutines();
        lookSet = false; // 같은 프레임의 LateUpdate가 주인공을 골목으로 되돌리지 않게
        if (dwarf != null) Destroy(dwarf.gameObject);
        if (assistant != null) Destroy(assistant.gameObject);
        if (map != null) Destroy(map);
        FaceCounter(player, insidePos, insideRot);
        ScreenFade.In(Mathf.Max(fade, 0.6f)); // 가게 안으로 넘어가는 곳이 뚝 끊기지 않게 어두운 데서 밝아짐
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

    // 길(점들)을 따라 걸음. 몇 걸음 앞을 보며 걸어서 모퉁이에서 자연스럽게 돎
    // easeIn: 멈춰 있다가 천천히 걷기 시작 / 끝에서는 늘 천천히 멈춤 (뚝 서지 않게)
    // seeShop >= 0이면 그 점을 지난 뒤로는 가게 정면을 봄
    IEnumerator WalkPath(Vector3[] path, bool easeIn, int seeShop)
    {
        float total = 0, shopAt = float.MaxValue;
        for (int i = 1; i < path.Length; i++) { total += Vector3.Distance(path[i - 1], path[i]); if (i == seeShop) shopAt = total; }
        float d = 0, t = 0;
        while (d < total)
        {
            float speed = WalkSpeed * Mathf.Clamp((total - d) / EaseDist, 0.25f, 1f);
            if (easeIn) speed *= Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0, 1, t / 0.6f));
            Look(PathAt(path, d), d >= shopAt ? ShopFront : PathAt(path, d + 3f) + Vector3.up * eyeHeight);
            yield return null;
            t += Time.deltaTime;
            d += speed * Time.deltaTime;
        }
        var end = path[path.Length - 1];
        Look(end, total >= shopAt ? ShopFront : end + (end - path[path.Length - 2]).normalized * 3f + Vector3.up * eyeHeight);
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
        OpeningMapPicture.Apply(map); // 간단한 골목 지도 그림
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
        Paint.Set(body, color);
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

    // 서 있을 곳과 볼 곳을 정함. 시선은 LateUpdate에서 그쪽으로 부드럽게 돌아감 (처음 한 번은 바로)
    void Look(Vector3 at, Vector3 target)
    {
        standAt = at; lookGoal = target;
        if (!lookSet) { lookSet = true; lookDir = (target - (at + Vector3.up * eyeHeight)).normalized; Apply(); }
    }

    void LateUpdate()
    {
        if (!lookSet) return;
        var want = lookGoal - (standAt + Vector3.up * eyeHeight);
        if (want.sqrMagnitude > 0.0001f) lookDir = Vector3.Slerp(lookDir, want.normalized, 1f - Mathf.Exp(-TurnRate * Time.deltaTime));
        Apply();
    }
    void Apply() => player.StandAndLook(standAt, standAt + Vector3.up * eyeHeight + lookDir * 5f);

    IEnumerator FadeIn(float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime) { fade = 1f - Mathf.Clamp01(t / dur); yield return null; }
        fade = 0;
    }

    IEnumerator FadeOut(float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime) { fade = Mathf.Clamp01(t / dur) * 0.85f; yield return null; }
        fade = 0.85f;
    }

    // 대화 상자에 한 줄 띄우고 넘길 때까지 기다림
    IEnumerator Say(string who, string text)
    {
        speaker = who; line = text; next = false; lineStart = Time.unscaledTime;
        while (!next) yield return null;
        line = null;
    }

    // 화면 가운데 편지를 띄우고 넘길 때까지 기다림
    IEnumerator ShowLetter(string text)
    {
        letter = text; next = false; lineStart = Time.unscaledTime;
        while (!next) yield return null;
        letter = null;
    }

    // 지금 말을 넘김 (시험용으로도 씀)
    public static void Skip() { var c = FindAnyObjectByType<OpeningCutscene>(); if (c != null) c.Finish(); } // Esc와 같음 (시험용으로도 씀)
    public static void NextLine() { var c = FindAnyObjectByType<OpeningCutscene>(); if (c != null && (c.line != null || c.letter != null)) c.next = true; }

    void Update()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Finish(); return; } // 건너뛰기 (일시정지 메뉴는 오프닝 동안 안 열림)
        bool pressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (letter != null && LetterOpen < 1f) { if (pressed) lineStart = Time.unscaledTime - LetterUnroll - 1f; return; } // 펼쳐지는 중에 누르면 바로 다 펼침 (넘기진 않음)
        if ((line == null && letter == null) || Time.unscaledTime - lineStart < 0.25f) return;
        if (pressed) next = true;
    }

    // 편지지: 화면 가운데 종이 한 장 (글은 진한 갈색)
    // 두루마리: 가운데에 말린 채로 나타나, 위아래 막대가 벌어지며 종이가 풀려 펼쳐짐 (LetterUnroll초)
    const float LetterUnroll = 1.1f;
    float LetterOpen => Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - lineStart - 0.15f) / LetterUnroll));

    void DrawLetter()
    {
        float w = 620, h = 520, x = (UIScale.W - w) / 2, y = (UIScale.H - h) / 2 - 20;
        float p = LetterOpen;
        float showH = Mathf.Max(2f, h * p), top = y + (h - showH) / 2;

        // 펼쳐진 만큼만 보이는 종이 (글은 제자리에 있고 가려졌던 부분이 드러남)
        GUI.BeginGroup(new Rect(x, top, w, showH));
        float oy = y - top;
        GUI.color = new Color(0.93f, 0.87f, 0.72f); GUI.DrawTexture(new Rect(0, 0, w, showH), Texture2D.whiteTexture);
        GUI.color = new Color(0.8f, 0.7f, 0.52f); // 양옆 가장자리를 조금 어둡게 (낡은 양피지)
        GUI.DrawTexture(new Rect(0, 0, 10, showH), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(w - 10, 0, 10, showH), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(0.35f, 0.22f, 0.12f) } };
        GUI.Label(new Rect(0, oy + 36, w, 34), "드워프에게서 온 편지", title);
        var body = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true, normal = { textColor = new Color(0.2f, 0.13f, 0.08f) } };
        GUI.Label(new Rect(50, oy + 90, w - 100, h - 140), letter, body);
        if (p >= 1f)
        {
            var hint = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerRight, normal = { textColor = new Color(0.35f, 0.22f, 0.12f, 0.7f) } };
            GUI.Label(new Rect(0, oy, w - 24, h - 26), "클릭·Space로 넘기기", hint);
        }
        GUI.EndGroup();

        // 위아래 말린 종이 (가는 나무 막대에 감긴 수수한 두루마리)
        DrawRod(x, top, w);
        DrawRod(x, top + showH, w);
    }

    static void DrawRod(float x, float cy, float w)
    {
        const float r = 11; // 감긴 종이 굵기의 절반 (가늘고 수수하게)
        GUI.color = new Color(0.74f, 0.65f, 0.48f); GUI.DrawTexture(new Rect(x - 4, cy - r, w + 8, r * 2), Texture2D.whiteTexture); // 감긴 종이 (무늬 없이 한 색)
        GUI.color = new Color(0.62f, 0.53f, 0.38f); GUI.DrawTexture(new Rect(x - 4, cy + r - 3, w + 8, 3), Texture2D.whiteTexture); // 아래 그늘 한 줄
        GUI.color = new Color(0.42f, 0.33f, 0.24f); // 양끝: 짧고 거친 나무 막대 끝 (장식 없음)
        GUI.DrawTexture(new Rect(x - 14, cy - 6, 10, 12), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x + w + 4, cy - 6, 10, 12), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        GUI.depth = -100;
        if (fade > 0) { GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
        UIScale.Apply();
        var skip = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperRight, normal = { textColor = new Color(1, 1, 1, 0.6f) } };
        GUI.Label(new Rect(0, 24, UIScale.W - 32, 30), "Esc 건너뛰기", skip);
        if (letter != null) DrawLetter();
        if (line != null) TutorialOverlay.TalkBox(speaker, line, 0, 0, UIScale.W, UIScale.H);
        UIScale.Reset();
    }
}
