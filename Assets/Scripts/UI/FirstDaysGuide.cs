using UnityEngine;

// 튜토리얼: 화면 위쪽 가운데에 지금 할 일 한 단계만 보여 줌. 그 단계를 해내야 다음 단계가 나옴
// 강화를 맨 앞에서 배우고(첫 손님 기사가 강화한 검을 비싸게 사 감), 그다음 장사·제작·상점·잠 순서
// 진행 단계는 gm.tutorialStep (저장됨). 3일차가 지나면 다 못 했어도 끝남
// 튜토리얼이 끝나야 도적·사기꾼(4일차~), 수집가·용사·귀족(6일차~)이 옴 (CustomerManager.Weight)
public static class FirstDaysGuide
{
    public const int LastDay = 3;

    static EnhanceAnvil anvil;
    static EnhanceAnvil Anvil => anvil != null ? anvil : anvil = Object.FindAnyObjectByType<EnhanceAnvil>(FindObjectsInactive.Include);

    static readonly (string text, System.Func<GameManager, bool> done)[] Steps =
    {
        ("Tab으로 가방을 열어 보세요.\n시작 물건: 검 · 활 · 화염 스크롤", g => g.stats.openedBag),
        ("모루 앞에서 E를 눌러 강화 창을 여세요.", g => AnvilPanel.IsOpen || OnAnvil() != null),
        ("가방에서 검을 끌어다 모루에 올리세요.", g => OnAnvil() != null || g.stats.maxEnhance > 0),
        ("망치질로 검을 +1로 만들어 보세요.\n(+2까지는 실패해도 부서지지 않아요)", g => g.stats.maxEnhance > 0),
        ("강화한 검을 가방으로 돌려받으세요.\n강화한 무기는 2배 넘게 비싸게 팔려요!", g => OnAnvil() == null && g.bag.Exists(i => i.recipe.type == ItemType.Weapon && i.level > 0)),
        ("카운터에서 E로 가게를 여세요.", g => g.stats.openedShop),
        ("첫 손님이 검을 찾아요.\n가방에서 강화한 검을 클릭해 들고 '거래한다'를 누르세요.\n'흥정'을 누르면 더 받을 수도 있어요.", g => g.stats.counterSold > 0),
        ("물건을 팔러 온 손님에게서 '거래한다'로 사 보세요.\n싸게 사서 비싸게 팔면 돈이 남아요.", g => g.stats.counterBought > 0),
        ("작업대에서 E로 무기를 만들어 보세요.", g => g.stats.crafted > 0),
        ("가게가 닫히면 문으로 나가 일반 상점에서 재료를 사세요.", g => g.stats.storeBuys > 0),
        ("밤 12시 전에 침대에서 자세요. 하루 정산을 볼 수 있어요.", g => g.day > 1),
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
        if (s >= 6) t += " · 휠 든 물건 바꾸기 · F 흥정";
        if (s >= 7) t += " · Q 보조(선택/거절/회수)";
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

        GUI.Label(new Rect(x, y + 8, w, 26), $"튜토리얼 {gm.tutorialStep + 1} / {Steps.Length}", head);
        GUI.Label(new Rect(x + 16, y + 36, w - 32, h - 40), text, line);
    }
}
