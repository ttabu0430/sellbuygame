using UnityEngine;

// 가게 영업 화면: 카운터에서 E로 열면 손님 얼굴이 화면 가운데 위쪽에 오도록 시점을 고정하고,
// 왼쪽에 거래 패널, 오른쪽 아래에 인벤토리를 띄움 (가운데는 손님 얼굴을 보도록 비워 둠)
// 버튼: 거래한다(E, 초록) / 흥정(F, 주황) / 거절(Q, 빨강) / 다음 손님 / 도매 처분(손님 없을 때) / 영업 종료 (종료하면 밤이 되고 다음 날까지 다시 못 엶)
// 가게 시계: 아침 9시 ~ 오후 5시 (GameManager.clock). 5시가 지나면 지금 손님까지만 받고 자동으로 문을 닫음
// 카운터가 비면 잠시 뒤 다음 손님이 알아서 들어옴 (CustomerManager.AutoNextDelay). '다음 손님'은 바로 부르기
// (영업 시작할 때 첫 손님은 바로 부름)
public class TradePanel : MonoBehaviour
{
    public static TradePanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public const float Width = 420;               // 거래 패널 너비 (1920×1080 기준)
    // 내가 부르는 값 (손님이나 물건이 바뀌면 손님 제시값으로 다시 시작)
    int ask, askBase; Customer askFor; Item askItem;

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
        openFrame = Time.frameCount;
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

        // 처음 가게를 열 때: 조수가 가판대(가게 재고)를 가리키며 알려 줌
        if (!GameManager.Instance.stats.openedShop && GameManager.Instance.shelf.Count > 0)
            FirstDaysGuide.SayAt("shelf", "우리 가게에 남아있던 아이템 목록이에요. (드워프님이 팔다 남긴 것)\n여기 물건도 손님에게 바로 팔 수 있어요."); // 한 쪽으로 (인벤토리 키는 가게 열기 전 안내에서. 파는 법·초록 테두리는 바로 뒤 첫 손님 안내에서)
        InventoryWindow.DropOutside = DropOnCustomer; // 가판대·인벤토리 물건을 손님에게 끌어다 놓아 팔기
        GameManager.Instance.stats.openedShop = true;
        if (cm.Current == null) cm.CallNext();
        GameManager.Instance.ShowMessage("가게 문을 열었어요");
    }

    // 인물과 이야기: 말은 손님 말풍선으로, 새 효과는 아래 알림으로
    static void TalkTo(Customer c, GameManager gm)
    {
        string t = Characters.Talk(c);
        string prefix = c.displayName + ": ";
        if (t.StartsWith(prefix)) t = t.Substring(prefix.Length);
        int fx = t.IndexOf("\n(새 효과");
        if (fx >= 0) { gm.ShowMessage(t.Substring(fx + 1), 6f); t = t.Substring(0, fx); }
        c.Say(t);
    }

    public void Close()
    {
        var cm = CustomerManager.Instance;
        if (cm.Current != null) cm.Finish("영업 끝났어요? 다음에 올게요");
        if (counterLabel != null) counterLabel.enabled = true;
        IsOpen = false;
        InventoryWindow.DropOutside = null;
        InventoryWindow.CancelPick();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        GameManager.Instance.StartNight();
    }

    // 인벤토리 창 밖에 아이템을 놓았을 때: 놓은 곳이 카운터 손님 몸 위면 그 물건으로 '거래한다'와 똑같이 팖
    bool DropOnCustomer(Item item, Vector2 screenPos)
    {
        var c = counter != null ? counter.Ready() : null;
        if (c == null || !OverCustomer(c, screenPos)) return false;
        var gm = GameManager.Instance;
        if (c.role != CustomerRole.Buyer) { gm.ShowMessage($"{c.displayName}은(는) 물건을 사러 온 손님이 아니에요"); return false; }
        counter.SellDropped(item); // 판매 버튼과 같은 처리 (원하지 않는 물건이면 안내만 나옴)
        return true;
    }

    // 화면 좌표가 손님 몸(렌더러 범위를 화면에 비춘 사각형, 조금 넉넉하게) 안인가
    static bool OverCustomer(Customer c, Vector2 screenPos)
    {
        var cam = Camera.main;
        if (cam == null) return false;
        bool any = false; Bounds b = default;
        foreach (var r in c.GetComponentsInChildren<Renderer>())
        {
            if (r is not MeshRenderer && r is not SkinnedMeshRenderer) continue; // 머리 위 글자(TextMesh) 등은 뺌
            if (r.GetComponent<TextMesh>() != null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return false;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var s = cam.WorldToScreenPoint(p);
            if (s.z <= 0) continue;
            x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
        }
        float m = Screen.height * 0.04f;
        return screenPos.x >= x0 - m && screenPos.x <= x1 + m && screenPos.y >= y0 - m && screenPos.y <= y1 + m;
    }

    // 단축키: E 거래한다 · F 흥정 · Q 거절 (버튼에 적혀 있음). 조수가 말하는 중·다른 창이 열려 있을 땐 안 먹음
    int openFrame, talkFrame;
    void Update()
    {
        if (FirstDaysGuide.Talking) talkFrame = Time.frameCount;
        if (!IsOpen || Time.frameCount <= openFrame + 1 || Time.frameCount <= talkFrame + 1) return; // 카운터에서 E로 연 순간·조수 말을 E로 넘긴 순간엔 안 눌리게
        if (PauseMenu.IsOpen || TravelMenu.IsOpen || EvolutionGuide.IsOpen || Achievements.IsOpen || InventoryWindow.Picking) return;
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null || counter == null) return;
        var c = counter.Ready();
        if (c == null) return;
        if (kb.eKey.wasPressedThisFrame) counter.Interact();
        else if (kb.fKey.wasPressedThisFrame && c.CanHaggle && c.HaggleLeft) counter.Haggle();
        else if (kb.qKey.wasPressedThisFrame && counter.RefuseLabel(c) != null) counter.AltInteract();
    }

    // 색 버튼 (거래 초록 · 흥정 주황 · 거절 빨강): 단색 바탕이라 눈에 잘 띔
    static readonly System.Collections.Generic.Dictionary<Color, Texture2D> texCache = new System.Collections.Generic.Dictionary<Color, Texture2D>();
    static Texture2D Tex(Color c)
    {
        if (texCache.TryGetValue(c, out var t) && t != null) return t;
        t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c); t.Apply();
        return texCache[c] = t;
    }
    static GUIStyle ColorButton(Color c, int size)
    {
        var s = new GUIStyle(GUI.skin.button) { fontSize = size, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter, richText = true };
        s.normal.background = Tex(c);
        s.hover.background = Tex(Color.Lerp(c, Color.white, 0.2f));
        s.active.background = Tex(Color.Lerp(c, Color.black, 0.25f));
        s.focused.background = s.normal.background;
        s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = Color.white;
        s.border = new RectOffset(0, 0, 0, 0);
        return s;
    }
    static readonly Color TradeColor = new Color(0.18f, 0.55f, 0.25f), HaggleColor = new Color(0.8f, 0.5f, 0.1f), RefuseColor = new Color(0.65f, 0.2f, 0.2f);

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
        GUI.Label(new Rect(x, y, w, 36), gmc.AfterHours ? "마지막 손님" : LeftText(GameManager.CloseTime - gmc.clock), clockStyle); // 지금 시각은 왼쪽 위에 있으니 여기엔 남은 시간만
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
            }
            if (!string.IsNullOrEmpty(c.remark)) { GUI.Label(new Rect(x, y, w, 24), c.remark, small); y += 26; }
            // 손님 기색 (성격): 처음부터 보임. 세게 불렀을 때 얼마나 쉽게 떠나는지
            if (counter.CanAsk(c))
            {
                var tc = c.walkOffBase < 0.12f ? new Color(0.6f, 0.95f, 0.6f) : c.walkOffBase < 0.3f ? new Color(0.95f, 0.9f, 0.6f) : new Color(1f, 0.6f, 0.55f);
                GUI.Label(new Rect(x, y, w, 24), "기색: " + c.Temper, new GUIStyle(small) { normal = { textColor = tc } });
                y += 26;
            }
            if (c.Mood != "") { GUI.Label(new Rect(x, y, w, 24), c.Mood, new GUIStyle(small) { normal = { textColor = new Color(0.7f, 0.85f, 1f) } }); y += 26; } // 흥정 중 손님 기색 (머리 위엔 이름만)
            GUI.Label(new Rect(x, y, w, 80), counter.Describe(c), body);
            y += 90;
        }
        else
        {
            GUI.Label(new Rect(x, y, w, 60),
                cm.Current != null ? "손님이 오는 중이에요..." : $"카운터가 비었어요.\n{Mathf.CeilToInt(cm.NextIn)}초 뒤 다음 손님이 와요. ('다음 손님'을 누르면 바로)", body);
            y += 90;
        }

        y += 8;

        const float bh = 54, gap = 10;
        if (cm.Current != null && InventoryWindow.Picking) InventoryWindow.CancelPick(); // 고르는 중에 손님이 오면 도매 고르기는 취소
        if (c != null)
        {
            // 거래한다 (크게, 초록) → 바로 아래 흥정(주황)·거절(빨강). 단축키 E · F · Q
            const float mainH = 68;
            FirstDaysGuide.Mark("trade", new Rect(x, y, w, mainH)); // 튜토리얼 화살표
            if (GUI.Button(new Rect(x, y, w, mainH), $"{counter.PrimaryLabel(c)}  <size=16>[E]</size>", ColorButton(TradeColor, 24))) counter.Interact();
            y += mainH + gap;

            GUI.enabled = !FirstDaysGuide.Talking && c.CanHaggle && c.HaggleLeft;
            if (GUI.Button(new Rect(x, y, (w - gap) / 2, bh), (!c.CanHaggle || !counter.CanAsk(c) ? "흥정 불가" : c.HaggleLeft ? $"흥정 {(c.role == CustomerRole.Buyer ? "+" : "-")}{counter.HaggleStep(c)} G" : "흥정 끝") + "  <size=15>[F]</size>", ColorButton(HaggleColor, 21))) counter.Haggle();
            string refuse = counter.RefuseLabel(c);
            GUI.enabled = !FirstDaysGuide.Talking && refuse != null;
            if (GUI.Button(new Rect(x + (w + gap) / 2, y, (w - gap) / 2, bh), (refuse ?? "거절 불가") + "  <size=15>[Q]</size>", ColorButton(RefuseColor, 21))) counter.AltInteract();
            GUI.enabled = !FirstDaysGuide.Talking;
            y += bh + gap * 2;

            // 값 부르기 (사고팔 때 모두) + 거래 전 이윤 미리 보기
            if (counter.CanAsk(c))
            {
                var item = counter.OfferItem(c);
                int offer = counter.CurrentOffer(c);
                bool selling = c.role == CustomerRole.Buyer; // 내가 파는 쪽
                // 손님이나 물건이 바뀌거나 손님이 값을 고쳐 부르면 손님 값으로 다시 시작 (강화 무기를 올리면 손님이 알아보고 강화 값을 부름)
                if (askFor != c || askItem != item || askBase != offer) { askFor = c; askItem = item; askBase = offer; ask = offer; }
                var rich = new GUIStyle(body) { richText = true };
                GUI.Label(new Rect(x, y, w, 26), $"손님 값 {offer} G  →  내가 부르는 값 <b>{ask} G</b>", rich);
                y += 28;
                GUI.Label(new Rect(x, y, w, 24), ProfitText(c, item, ask, selling), new GUIStyle(rich) { fontSize = 16 });
                y += 28;
                float sw = (w - gap * 3) / 4;
                int step = Mathf.Max(1, item.ShownPrice / 10);
                if (GUI.Button(new Rect(x, y, sw, 40), $"-{step * 5}", btn)) ask -= step * 5;
                if (GUI.Button(new Rect(x + (sw + gap), y, sw, 40), $"-{step}", btn)) ask -= step;
                if (GUI.Button(new Rect(x + (sw + gap) * 2, y, sw, 40), $"+{step}", btn)) ask += step;
                if (GUI.Button(new Rect(x + (sw + gap) * 3, y, sw, 40), $"+{step * 5}", btn)) ask += step * 5;
                ask = Mathf.Max(1, ask);
                y += 40 + gap;
                string verb = selling ? "팔겠다고" : c.role == CustomerRole.Pawn ? "빌려주겠다고" : "사겠다고";
                if (GUI.Button(new Rect(x, y, w, bh), $"{ask} G에 {verb} 하기", btn)) counter.AskPrice(ask);
                y += bh + gap;
            }

            // 다시 찾아오는 인물: 이야기 나누기
            if (!string.IsNullOrEmpty(c.character))
            {
                if (GUI.Button(new Rect(x, y, w, bh), "이야기 나누기", btn)) TalkTo(c, gm);
                y += bh + gap;
            }

            // 값을 모르는 손님의 무기: 내가 살펴보기 (한 번, 공짜)
            if (counter.CanExamine(c))
            {
                if (GUI.Button(new Rect(x, y, w, bh), "물건 살펴보기", btn)) counter.Examine();
                y += bh + gap;
            }

            // 손님이 팔거나 맡기려는 물건: 조수에게 감정·진짜인지 물어보기 (하루 몇 번)
            if (counter.CanAskAssistant(c))
            {
                bool wasEnabled = GUI.enabled; // 조수가 말하는 동안엔 꺼져 있음 (켜 버리지 않게)
                GUI.enabled = wasEnabled && counter.AsksLeft > 0;
                FirstDaysGuide.Mark("ask", new Rect(x, y, w, bh));
                if (GUI.Button(new Rect(x, y, w, bh), $"{FirstDaysGuide.AssistantName}에게 {(c.offer.hiddenLevel ? "감정 부탁하기" : "진짜인지 물어보기")} (오늘 {counter.AsksLeft}번 남음)", btn)) counter.AskAssistant();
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
        else if (cm.Current == null && gm.AnyOwned(_ => true))
        {
            // 손님이 없을 때: 인벤토리·가판대에서 물건을 골라 도매 처분
            bool picking = InventoryWindow.Picking;
            if (GUI.Button(new Rect(x, y, w, bh), picking ? "도매 처분 취소" : "도매 처분 (물건 고르기, 시세의 50%)", btn))
            {
                if (picking) InventoryWindow.CancelPick();
                else InventoryWindow.Pick("도매상에 넘길 물건을 클릭하세요", null, counter.WholesaleItem);
            }
            y += bh + gap;
        }

        // 메시지 (거래 버튼들 아래 빈 곳)
        float nextY = panel.yMax - (bh + 16) - (bh + gap);
        if (!string.IsNullOrEmpty(gm.Message))
            GUI.Label(new Rect(x, y, w, Mathf.Min(150, nextY - y - gap)), gm.Message, new GUIStyle(body) { normal = { textColor = new Color(0.7f, 1f, 0.7f) } });

        // 다음 손님: 손님이 4초 뒤 알아서 오므로 자주 누르지 않음 → 거래 버튼과 떨어진 아래쪽, '영업 종료' 바로 위
        // 손님이 걸어오는 중이거나, 돌려보낼 수 없는 손님(전당 찾으러 온 손님)이면 못 누름
        bool canNext = cm.Current == null || (c != null && counter.RefuseLabel(c) != null && c.role != CustomerRole.Guard);
        GUI.enabled = !FirstDaysGuide.Talking && canNext;
        FirstDaysGuide.Mark("next", new Rect(x, nextY, w, bh));
        if (GUI.Button(new Rect(x, nextY, w, bh), c != null ? "다음 손님 (지금 손님은 돌려보냄)" : "다음 손님", btn)) NextCustomer();
        GUI.enabled = !FirstDaysGuide.Talking;

        if (GUI.Button(new Rect(x, panel.yMax - bh - 16, w, bh), "영업 종료", btn)) Close();
    }

    // 거래 전 이윤 미리 보기: 팔 때는 들인 돈 대비 남는 돈, 살 때는 시세보다 얼마나 싼지
    static string ProfitText(Customer c, Item item, int price, bool selling)
    {
        if (selling)
        {
            if (item.cost < 0) return $"들인 돈을 몰라요 (시세 {item.SellPrice} G)";
            int p = price - item.cost;
            return p >= 0 ? $"들인 돈 {item.cost} G → <color=#9f9><b>+{p} G 남아요</b></color>"
                          : $"들인 돈 {item.cost} G → <color=#f99><b>{p} G 손해예요</b></color>";
        }
        if (c.role == CustomerRole.Pawn)
            return $"시세 {item.SellPrice} G · 갚을 돈 {Mathf.RoundToInt(price * (1 + CustomerManager.PawnInterest))} G";
        if (item.hiddenLevel) return "시세를 몰라요 (강화 단계 +?) · 살펴보거나 조수에게 감정을 부탁하세요";
        int d = item.SellPrice - price;
        return d >= 0 ? $"시세 {item.SellPrice} G → <color=#9f9><b>{d} G 싸게 사요</b></color>"
                      : $"시세 {item.SellPrice} G → <color=#f99><b>{-d} G 비싸게 사요</b></color>";
    }

    // 마감까지 남은 시간 (분 → "마감까지 3시간 20분")
    static string LeftText(int minutes)
    {
        minutes = Mathf.Max(0, minutes);
        int h = minutes / 60, m = minutes % 60;
        return "마감까지 " + (h > 0 ? $"{h}시간" + (m > 0 ? $" {m}분" : "") : $"{m}분");
    }
}
