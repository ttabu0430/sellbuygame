using UnityEngine;

// 튜토리얼: 드워프의 조수가 화면 위쪽 가운데에서 지금 할 일 한 단계만 말해 줌. 그 단계를 해내야 다음 단계가 나옴
// 손님부터 만남: 가게 열기 → 검 팔기(기사가 "강화한 검이면 두 배" 귀띔) → 사기 → 밤에 모루 강화 → 제작·상점·잠
// → 둘째 날 첫 손님이 강화 무기를 사 감 (CustomerManager.FirstDayType)
// 진행 단계는 gm.tutorialStep (저장됨). 3일차가 지나면 다 못 했어도 끝남
// 튜토리얼이 끝나야 도적·사기꾼(4일차~), 수집가·용사·귀족(6일차~)이 옴 (CustomerManager.Weight)
public static class FirstDaysGuide
{
    public const int LastDay = 3;

    static EnhanceAnvil anvil;
    static EnhanceAnvil Anvil => anvil != null ? anvil : anvil = Object.FindAnyObjectByType<EnhanceAnvil>(FindObjectsInactive.Include);

    // 이야기 인물 이름 (나중에 정하면 여기만 바꾸면 됨)
    public const string DwarfName = "옛 동료 드워프"; // 가게를 넘겨준 모험가 시절 동료. 고향으로 돌아갔고, 가게를 봐 주러·놀러 가끔 들름 (방문은 아직 없음)
    public const string AssistantName = "조수";        // 드워프의 어린 조수(고아). 가게에서 같이 지내며 튜토리얼 안내, 감정·경비대 부르기를 맡음

    static readonly (string text, System.Func<GameManager, bool> done)[] Steps =
    {
        ("사장님, 오셨어요! 먼저 Tab으로 가방을 열어 보세요.\n모험가 시절 쓰던 물건이 그대로 있죠?", g => g.stats.openedBag),
        ("가게 문은 카운터에서 E를 누르면 열려요.\n손님들이 기다리고 있어요!", g => g.stats.openedShop),
        ("첫 손님이 검을 찾네요.\n가방에서 검을 클릭해 들고 '거래한다'를 누르세요.\n'흥정'을 누르면 조금 더 받을 수도 있어요.", g => g.stats.counterSold > 0),
        ("이번엔 물건을 팔러 온 손님이에요. '거래한다'로 사 보세요.\n싸게 사서 비싸게 팔면, 그게 장사예요!", g => g.stats.counterBought > 0),
        ("들으셨죠? 강화한 검이면 두 배래요.\n가게를 닫으면 모루에서 E를 누르고, 활을 올려 망치질로 +1을 만들어 보세요.\n(+2까지는 실패해도 부서지지 않아요)", g => g.stats.maxEnhance > 0),
        ("잘하셨어요! 강화한 무기를 가방으로 돌려받으세요.\n내일 강화 무기를 찾는 손님이 올 거예요.", g => OnAnvil() == null && g.bag.Exists(i => i.recipe.type == ItemType.Weapon && i.level > 0)),
        ("무기 보는 눈은 있으셔도 만드는 건 처음이시죠?\n작업대에서 E를 눌러 하나 만들어 보세요.", g => g.stats.crafted > 0),
        ("재료는 문으로 나가 일반 상점에서 살 수 있어요.\n하나 사 보세요.", g => g.stats.storeBuys > 0),
        ("오늘은 여기까지예요. 밤 12시 전에 침대에서 주무세요.\n하루 정산도 볼 수 있어요.", g => g.day > 1),
        ("오늘은 강화 무기를 찾는 손님이 와요.\n강화한 무기를 파세요. 강화한 만큼 비싸게 팔려요!", g => g.stats.soldEnhanced),
    };

    public static int Count => Steps.Length;

    static Item OnAnvil() => Anvil != null ? Anvil.Slot : null;

    // 튜토리얼이 끝났는가 (다 했거나, 3일차가 지났거나)
    public static bool Done(GameManager gm) => gm.tutorialStep >= Steps.Length || gm.day > LastDay;

    // 매 프레임: 지금 단계를 해냈으면 다음 단계로 (한 번에 한 단계씩)
    public static void Tick(GameManager gm)
    {
        if (Done(gm)) return;
        if (Steps[gm.tutorialStep].done(gm)) gm.tutorialStep++;
    }

    // 화면 아래 조작 안내: 튜토리얼 동안은 배운 키만
    public static string Controls(GameManager gm)
    {
        if (Done(gm)) return "WASD 이동 · 마우스 시점 · 휠 든 물건 바꾸기 · Tab 인벤토리 · C 평판 · G 진화 안내서 · J 업적 · E 상호작용 · Q 보조(선택/거절/회수) · F 흥정 · Esc 메뉴";
        int s = gm.tutorialStep;
        string t = "WASD 이동 · 마우스 시점 · E 상호작용";
        if (s >= 0) t += " · Tab 인벤토리";
        if (s >= 2) t += " · 휠 든 물건 바꾸기 · F 흥정";
        if (s >= 2) t += " · Q 보조(선택/거절/회수)";
        return t + " · Esc 메뉴";
    }

    // 1920×1080 기준 좌표로 그림 (UIScale.Apply 안에서 부름)
    public static void Draw(GameManager gm)
    {
        if (Done(gm)) return;
        var head = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, normal = { textColor = new Color(1f, 0.85f, 0.45f) } };
        var line = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.UpperCenter, wordWrap = true };

        const float w = 700;
        string text = Steps[gm.tutorialStep].text;
        float h = 44 + line.CalcHeight(new GUIContent(text), w - 32); // 글 줄 수에 맞춰 높이
        // 보통은 위쪽 가운데. 영업 중(거래 창)에는 손님 말풍선이 위를 가려서 아래 가운데로
        float x = (UIScale.W - w) / 2, y = TradePanel.IsOpen ? UIScale.H - h - 24 : 72;
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.85f, 0.45f, 0.9f);
        GUI.DrawTexture(new Rect(x, y, w, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(x, y + 8, w, 26), $"{AssistantName}의 안내 {gm.tutorialStep + 1} / {Steps.Length}", head);
        GUI.Label(new Rect(x + 16, y + 36, w - 32, h - 40), text, line);
    }
}
