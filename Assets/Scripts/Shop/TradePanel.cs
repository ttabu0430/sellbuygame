using UnityEngine;

// 가게 영업 화면: 카운터에서 E로 열면 손님 얼굴이 화면 가운데 위쪽에 오도록 시점을 고정하고,
// 왼쪽에 거래 패널, 오른쪽 아래에 인벤토리를 띄움 (가운데는 손님 얼굴을 보도록 비워 둠)
// 버튼: 거래한다 / 흥정 / 거절 / 다음 손님 / 도매 처분(손님 없을 때) / 영업 종료 (종료하면 밤이 되고 다음 날까지 다시 못 엶)
// 가게 시계: 아침 9시 ~ 오후 5시 (GameManager.clock). 5시가 지나면 지금 손님까지만 받고 자동으로 문을 닫음
// 손님은 '다음 손님'을 눌러야 들어옴 (영업 시작할 때 첫 손님은 자동으로 부름)
public class TradePanel : MonoBehaviour
{
    public static TradePanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public const float Width = 420;               // 거래 패널 너비 (1920×1080 기준)
    // 내가 부르는 값 (손님이나 물건이 바뀌면 손님 제시값으로 다시 시작)
    int ask; Customer askFor; Item askItem;

    public float clerkDistance = 2.6f;            // 손님과 주인 사이 거리 (카운터 너머)
    public float lookHeight = 1.2f;               // 바라보는 높이. 얼굴(1.6m)보다 낮게 봐서 얼굴이 화면 위쪽에 오게 함

    SellCounter counter;
    Renderer counterLabel;                        // '카운터' 글자: 손님 몸을 가리므로 영업 중엔 숨김

    void Awake() { Instance = this; IsOpen = false; }
    void OnDestroy() => IsOpen = false;

    public void Open()
    {
        counter = FindAnyObjectByType<SellCounter>();
        IsOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 카운터 뒤 주인 자리에 서서 손님 얼굴 쪽을 바라봄
        var cm = CustomerManager.Instance;
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && cm.spot != null)
        {
            Vector3 spot = cm.spot.position;
            Vector3 dir = counter.transform.position - spot; dir.y = 0; dir.Normalize();
            Vector3 stand = spot + dir * clerkDistance; stand.y = player.transform.position.y;
            player.StandAndLook(stand, new Vector3(spot.x, spot.y + lookHeight, spot.z));
        }
        foreach (var tm in FindObjectsByType<TextMesh>())
            if (tm.text == "카운터") { counterLabel = tm.GetComponent<Renderer>(); counterLabel.enabled = false; }

        GameManager.Instance.stats.openedShop = true;
        if (cm.Current == null) cm.CallNext();
        GameManager.Instance.ShowMessage("가게 문을 열었어요");
    }

    public void Close()
    {
        var cm = CustomerManager.Instance;
        if (cm.Current != null) cm.Finish("영업 끝났어요? 다음에 올게요");
        if (counterLabel != null) counterLabel.enabled = true;
        IsOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        GameManager.Instance.StartNight();
    }

    void NextCustomer()
    {
        var cm = CustomerManager.Instance;
        var c = counter.Ready();
        if (c != null) counter.AltInteract(); // 아직 손님이 있으면 거절하고 보냄
        if (cm.Current == null) cm.CallNext();
    }

    void OnGUI()
    {
        GUI.depth = 0; // 튜토리얼 대화(TutorialOverlay)보다 아래
        if (!IsOpen || PauseMenu.IsOpen || TravelMenu.IsOpen) return;
        var gm = GameManager.Instance;
        var cm = CustomerManager.Instance;
        if (counter == null) counter = FindAnyObjectByType<SellCounter>();

        GUI.enabled = !FirstDaysGuide.Talking; // 조수가 말하는 동안엔 버튼이 안 눌림
        UIScale.Apply();
        Draw(gm, cm);
        GUI.enabled = true;
        UIScale.Reset();
    }

    void Draw(GameManager gm, CustomerManager cm)
    {
        var panel = new Rect(20, 150, Width, UIScale.H - 170);
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
        var body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        var small = new GUIStyle(body) { fontSize = 15, normal = { textColor = new Color(1f, 0.9f, 0.6f) } };
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };

        float x = panel.x + 20, w = panel.width - 40, y = panel.y + 16;
        var gmc = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 36), "영업 중", title);
        var clockStyle = new GUIStyle(title) { fontSize = 22, alignment = TextAnchor.MiddleRight, normal = { textColor = gmc.AfterHours ? new Color(1f, 0.55f, 0.5f) : Color.white } };
        GUI.Label(new Rect(x, y, w, 36), gmc.AfterHours ? "마지막 손님" : GameManager.ClockText(gmc.clock) + $" ({GameManager.CloseTime / 60 - 12}시 마감)", clockStyle);
        y += 44;

        var c = counter.Ready();
        if (c != null)
        {
            string sub = c.ShownType; // 변장한 손님은 겉모습만
            if (!string.IsNullOrEmpty(c.character))
            {
                var st = Characters.Get(gm, c.character);
                sub = $"{Characters.StageNames[st.stage]} · 호감 {st.affinity}";
            }
            GUI.Label(new Rect(x, y, w, 30), $"{c.displayName}  <size=15>({sub})</size>", new GUIStyle(body) { fontSize = 22, richText = true });
            y += 34;
            if (c.patience > 0)
            {
                // 기다림 막대: 초록 → 빨강. 재촉 대사가 있으면 옆에
                float left = c.PatienceLeft;
                GUI.color = new Color(1, 1, 1, 0.15f);
                GUI.DrawTexture(new Rect(x, y + 6, w, 8), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(0.95f, 0.3f, 0.25f), new Color(0.4f, 0.85f, 0.4f), left);
                GUI.DrawTexture(new Rect(x, y + 6, w * left, 8), Texture2D.whiteTexture);
                GUI.color = Color.white;
                y += 20;
                if (c.haggled) { GUI.Label(new Rect(x, y - 6, w, 20), "흥정 중 · 기다려 줘요", new GUIStyle(small) { fontSize = 13, normal = { textColor = new Color(0.7f, 0.85f, 1f) } }); y += 16; }
                if (c.nag != "") { GUI.Label(new Rect(x, y, w, 24), $"\"{c.nag}\"", new GUIStyle(small) { normal = { textColor = new Color(1f, 0.8f, 0.4f) } }); y += 24; }
            }
            if (!string.IsNullOrEmpty(c.remark)) { GUI.Label(new Rect(x, y, w, 24), c.remark, small); y += 26; }
            GUI.Label(new Rect(x, y, w, 80), counter.Describe(c), body);
            y += 90;
        }
        else
        {
            GUI.Label(new Rect(x, y, w, 60),
                cm.Current != null ? "손님이 오는 중이에요..." : "카운터가 비었어요.\n'다음 손님'을 불러 주세요.", body);
            y += 90;
        }

        GUI.Label(new Rect(x, y, w, 26), $"손에 든 것: {(gm.heldItem != null ? gm.heldItem.Name : "없음")}", small);
        y += 34;

        const float bh = 54, gap = 10;
        if (c != null)
        {
            FirstDaysGuide.Mark("trade", new Rect(x, y, w, bh)); // 튜토리얼 화살표
            if (GUI.Button(new Rect(x, y, w, bh), counter.PrimaryLabel(c), btn)) counter.Interact();
            y += bh + gap;

            // 구매 손님에게 팔 때: 내가 값을 불러 보기
            if (counter.CanAsk(c))
            {
                var item = c.display != null ? c.display.item : gm.heldItem;
                if (askFor != c || askItem != item) { askFor = c; askItem = item; ask = counter.CurrentOffer(c); }
                GUI.Label(new Rect(x, y, w, 26), $"내가 부르는 값: <b>{ask} G</b>  <size=14>(시세 {item.SellPrice} G, 손님 제시 {counter.CurrentOffer(c)} G)</size>", new GUIStyle(body) { richText = true });
                y += 30;
                float sw = (w - gap * 3) / 4;
                int step = Mathf.Max(1, item.SellPrice / 10);
                if (GUI.Button(new Rect(x, y, sw, 40), $"-{step * 5}", btn)) ask -= step * 5;
                if (GUI.Button(new Rect(x + (sw + gap), y, sw, 40), $"-{step}", btn)) ask -= step;
                if (GUI.Button(new Rect(x + (sw + gap) * 2, y, sw, 40), $"+{step}", btn)) ask += step;
                if (GUI.Button(new Rect(x + (sw + gap) * 3, y, sw, 40), $"+{step * 5}", btn)) ask += step * 5;
                ask = Mathf.Max(1, ask);
                y += 40 + gap;
                if (GUI.Button(new Rect(x, y, w, bh), $"{ask} G에 팔겠다고 하기", btn)) counter.AskPrice(ask);
                y += bh + gap;
            }

            GUI.enabled = !FirstDaysGuide.Talking && c.CanHaggle;
            if (GUI.Button(new Rect(x, y, (w - gap) / 2, bh), c.CanHaggle ? "흥정" : "흥정 불가", btn)) counter.Haggle();
            string refuse = counter.RefuseLabel(c);
            GUI.enabled = !FirstDaysGuide.Talking && refuse != null;
            if (GUI.Button(new Rect(x + (w + gap) / 2, y, (w - gap) / 2, bh), refuse ?? "거절 불가", btn)) counter.AltInteract();
            GUI.enabled = !FirstDaysGuide.Talking;
            y += bh + gap;

            // 다시 찾아오는 인물: 이야기 나누기
            if (!string.IsNullOrEmpty(c.character))
            {
                if (GUI.Button(new Rect(x, y, w, bh), "이야기 나누기", btn)) gm.ShowMessage(Characters.Talk(c), 8f);
                y += bh + gap;
            }

            // 손님이 팔거나 맡기려는 물건: 조수에게 진짜인지 물어보기 (하루 몇 번)
            if (counter.CanAskAssistant(c))
            {
                bool wasEnabled = GUI.enabled; // 조수가 말하는 동안엔 꺼져 있음 (켜 버리지 않게)
                GUI.enabled = wasEnabled && counter.AsksLeft > 0;
                FirstDaysGuide.Mark("ask", new Rect(x, y, w, bh));
                if (GUI.Button(new Rect(x, y, w, bh), $"{FirstDaysGuide.AssistantName}에게 진짜인지 물어보기 (오늘 {counter.AsksLeft}번 남음)", btn)) counter.AskAssistant();
                GUI.enabled = wasEnabled;
                y += bh + gap;
            }

            // 장물을 팔러 온 도적: 조수가 경비대를 불러 옴
            if (counter.CanReport(c))
            {
                if (GUI.Button(new Rect(x, y, w, bh), $"{FirstDaysGuide.AssistantName}에게 경비대 불러 오게 하기 (포상금 +{counter.reportReward} G)", btn)) counter.Report();
                y += bh + gap;
            }
        }
        else if (cm.Current == null && gm.heldItem != null)
        {
            // 손님이 없을 때: 손에 든 물건 도매 처분
            if (GUI.Button(new Rect(x, y, w, bh), $"{gm.heldItem.Name} 도매 처분 (+{counter.Wholesale(gm.heldItem)} G)", btn)) counter.AltInteract();
            y += bh + gap;
        }

        // 다음 손님: 손님이 걸어오는 중이거나, 돌려보낼 수 없는 손님(전당 찾으러 온 손님)이면 못 누름
        bool canNext = cm.Current == null || (c != null && counter.RefuseLabel(c) != null && c.role != CustomerRole.Guard);
        GUI.enabled = !FirstDaysGuide.Talking && canNext;
        FirstDaysGuide.Mark("next", new Rect(x, y, w, bh));
        if (GUI.Button(new Rect(x, y, w, bh), c != null ? "다음 손님 (지금 손님은 돌려보냄)" : "다음 손님", btn)) NextCustomer();
        GUI.enabled = !FirstDaysGuide.Talking;
        y += bh + gap;

        // 메시지
        if (!string.IsNullOrEmpty(gm.Message))
            GUI.Label(new Rect(x, y, w, 150), gm.Message, new GUIStyle(body) { normal = { textColor = new Color(0.7f, 1f, 0.7f) } });

        if (GUI.Button(new Rect(x, panel.yMax - bh - 16, w, bh), "영업 종료", btn)) Close();
    }
}
