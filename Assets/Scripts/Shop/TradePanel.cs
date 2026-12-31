using UnityEngine;

// 가게 영업 화면: 카운터에서 E로 열면 손님 얼굴이 화면 가운데 위쪽에 오도록 시점을 고정하고,
// 왼쪽에 거래 패널, 오른쪽 아래에 인벤토리를 띄움 (가운데는 손님 얼굴을 보도록 비워 둠)
// 버튼: 거래한다(E, 초록, 금화 칸·은화 칸에서 부른 값이 반영됨) / 거절(Q, 빨강) / 다음 손님 / 도매 처분(손님 없을 때) / 영업 종료 (종료하면 밤이 되고 다음 날까지 다시 못 엶)
// 가게 시계: 아침 9시 ~ 오후 5시 (GameManager.clock). 5시가 지나면 지금 손님까지만 받고 자동으로 문을 닫음
// 카운터가 비면 잠시 뒤 다음 손님이 알아서 들어옴 (CustomerManager.AutoNextDelay). '다음 손님'은 바로 부르기
// (영업 시작할 때 첫 손님은 바로 부름)
public class TradePanel : MonoBehaviour
{
    public static TradePanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    const float Zoom = 0.9f;                      // 거래 패널을 글씨·버튼까지 통째로 줄이는 비율
    public const float Width = 420 * Zoom;        // 거래 패널이 화면에서 차지하는 너비 (1920×1080 기준)
    // 내가 부르는 값 (손님이나 물건이 바뀌면 손님 제시값으로 다시 시작)
    int askGold, askSilver, askBase; Customer askFor; Item askItem;
    int ask => askGold * Money.Gold + askSilver; // 금화와 은화는 따로 셈 (은화가 10개를 넘어도 금화로 안 바뀜)

    public float clerkDistance = 2.6f;            // 손님과 주인 사이 거리 (카운터 너머)
    public float lookHeight = 1.1f;               // 바라보는 높이. 얼굴(1.6m)보다 낮게 봐서 얼굴이 화면 위쪽에 오게 함 (더 낮추면 말풍선이 이름을 가림)
    public float tradeView = 65f;                 // 거래할 때 화각 (평소 60). 아주 조금 넓혀서 물건이 창에 덜 가리게
    float normalView;

    SellCounter counter;
    Renderer counterLabel;                        // '카운터' 글자: 손님 몸을 가리므로 영업 중엔 숨김

    CounterGoods goods;                           // 손님이 가져온 물건들 (손님 쪽에 작게)

    void Awake() { Instance = this; IsOpen = false; goods = gameObject.AddComponent<CounterGoods>(); }
    void OnEnable() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += LensBegin; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += LensEnd; }
    void OnDisable() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= LensBegin; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= LensEnd; }
    void OnDestroy() { IsOpen = false; if (lensCam != null) Destroy(lensCam.gameObject); if (lensView != null) lensView.Release(); }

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
        if (Camera.main != null) { normalView = Camera.main.fieldOfView; Camera.main.fieldOfView = tradeView; }
        foreach (var tm in FindObjectsByType<TextMesh>())
            if (tm.text == "카운터") { counterLabel = tm.GetComponent<Renderer>(); counterLabel.enabled = false; }

        // 가판대(남아 있던 물건)와 도매 처분은 첫 거래를 마친 뒤 조수가 알려 줌 (FirstDaysGuide.GapTalk). 첫 손님 말에 끼어들지 않게
        InventoryWindow.DropOutside = DropOnCustomer; // 가판대·인벤토리 물건을 카운터에 올리거나, 손님에게 끌어다 놓아 팔기
        InventoryWindow.Clicked = counter.PlaceItem;  // 물건을 클릭하면 카운터에 올림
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
        var c = cm.Current;
        if (c != null && c.role == CustomerRole.Guard) { GameManager.Instance.ShowMessage("경비병이 와 있어서 문을 닫을 수 없어요"); return; } // 문을 닫아 검사를 피하지 못하게
        if (c != null)
        {
            // 주문한 물건을 찾으러 온 손님: 아직 걸어오는 중이면 내일 다시 오고, 카운터에 와 있는데 문을 닫으면 돌려보낸 것과 같음
            if (c.pickup && !c.Arrived) cm.orders.Add(c.order);
            else if (c.pickup) Reputation.Add(Reputation.Kind.Trust, -SellCounter.OrderFailTrust, c.order.noble ? "부탁받은 물건을 주지 않고 문을 닫았어요" : "주문한 무기를 주지 않고 문을 닫았어요");
            if (c.role == CustomerRole.Claim && c.Arrived) FakeSale.Deny(c, GameManager.Instance); // 문을 닫아 버리면 시치미를 뗀 것과 같음
            else cm.Finish("영업 끝났어요? 다음에 올게요");
        }
        if (counterLabel != null) counterLabel.enabled = true;
        IsOpen = false;
        if (Camera.main != null && normalView > 0) Camera.main.fieldOfView = normalView;
        InventoryWindow.DropOutside = null;
        InventoryWindow.Clicked = null;
        ShowOnCounter(null);
        goods.Hide();
        CoinPile.HandOver(); // 쌓인 동전은 바로 치움 (하루 끝 안내가 시간을 멈추므로)
        InventoryWindow.CancelPick();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        GameManager.Instance.StartNight();
        if (!Features.Bedroom) // 바로 E를 눌러 하루를 마칠 수 있게 카운터를 바라봄
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null && counter != null) player.StandAndLook(player.transform.position, counter.GetComponent<Collider>().bounds.center);
        }
    }

    // 인벤토리 창 밖에 아이템을 놓았을 때: 놓은 곳이 카운터 손님 몸 위면 그 물건으로 '거래한다'와 똑같이 팖
    bool DropOnCustomer(Item item, Vector2 screenPos)
    {
        var c = counter != null ? counter.Ready() : null;
        if (c == null) return false;
        if (OverCounter(screenPos)) { counter.PlaceItem(item); return true; }
        if (!OverCustomer(c, screenPos)) return false;
        var gm = GameManager.Instance;
        if (c.role != CustomerRole.Buyer) { gm.ShowMessage($"{Josa.Eun(c.displayName)} 물건을 사러 온 손님이 아니에요"); return false; }
        counter.SellDropped(item); // 판매 버튼과 같은 처리 (원하지 않는 물건이면 안내만 나옴)
        return true;
    }

    // 거래하는 물건을 카운터 위에 3D로: 내가 팔 물건, 또는 손님이 팔거나 맡기려는 물건. 물건이 바뀌면 바로 바뀜 (Update)
    public static readonly Vector3 CounterSpot = new Vector3(-0.15f, 0.5f, 0); // 카운터 가운데에서 살짝 내 쪽, 윗면 (동전 자리. 손님 쪽 작은 물건과 빈 병도 여기서 잼)
    // 거래하는 물건 자리: 크기나 주인과 상관없이 모두 카운터 한가운데의 같은 곳 (더 내 쪽이면 화면 아래로 처져 보기 힘듦)
    Vector3 ItemSpot => counter.transform.position + Vector3.up * 0.5f;
    Item shown; GameObject shownModel; float shownAt; bool placing; Vector3? shownFrom; Vector3 shownSize;
    public static Item OnCounter => Instance != null ? Instance.shown : null;

    void ShowOnCounter(Item item)
    {
        if (shown != item)
        {
            if (shownModel != null) Destroy(shownModel);
            shown = item; eyeClear = 0;
            placing = true;
            shownAt = Time.unscaledTime; // 조수·손님이 말하는 동안(시간이 멈춤)에도 끝까지 내려앉게
            shownFrom = goods.ComesFrom(item);
            shownModel = item != null ? ItemVisual.PlaceAt(item, ItemSpot, 285) : null;
            spin = Quaternion.identity; drag = Vector2.zero; turned = false; turnedBy = 0; spinPress = null; inspecting = false; lift = 0; clueSeen = lensFront = lensBack = 0; backSeen = underSeen = lookedOver = lensHeld = false;
            if (water != null) { water.Clear(); water = null; }
            if (shownModel != null)
            {
                if (item.recipe.type == ItemType.Weapon || ItemVisual.Flat(item)) PoseWeapon(item);
                shownSize = shownModel.transform.localScale;
                shownRot = shownModel.transform.rotation;
                var box = BoundsOf(shownModel);
                shownMiddle = box.center - shownModel.transform.position;
                shownHalf = box.extents.y;
                shownSpan = Mathf.Max(box.size.x, box.size.y, box.size.z);
                shownModel.transform.rotation = Quaternion.identity;
                shownReach = BoundsOf(shownModel).extents.magnitude;
                shownModel.transform.rotation = shownRot;
            }
            foreach (var s in DisplayStand.All) s.Show(item == null || s.item != item); // 진열품이면 진열대에서 카운터로 옮겨 온 것처럼
        }
        if (!placing || shownModel == null) return; // 다 놓인 뒤의 자리와 각도는 Spin이 정함
        if (shownFrom != null) // 손님 쪽에 작게 있던 물건이 커지며 내 앞으로 옴 (0.22초)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.22f), k = t * t * (3 - 2 * t);
            shownModel.transform.position = Vector3.Lerp(shownFrom.Value, Rest(), k) + Vector3.up * (0.12f * 4 * k * (1 - k));
            shownModel.transform.localScale = shownSize * Mathf.Lerp(CounterGoods.SmallOf(shownSpan), 1f, k);
            placing = t < 1;
        }
        else // 위에서 툭 내려놓는 움직임 (0.18초)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.18f);
            shownModel.transform.position = Rest() + Vector3.up * (0.25f * (1 - t * t));
            placing = t < 1;
        }
    }

    // 무기: 화면에 다 들어오게 크기를 맞추고, 손님이 가져온 것은 앞면이 나를 보게 듦 (흔적이 앞에서도 보이게)
    const float WeaponWide = 0.68f, WeaponTall = 0.56f; // 무기의 길이 (옆의 동전에 안 닿게), 세워 드는 방패·화살통의 높이
    void PoseWeapon(Item item)
    {
        var t = shownModel.transform;
        var size = BoundsOf(shownModel).size;
        t.localScale *= Mathf.Min(1, (shownFrom != null && Upright(item) ? WeaponTall : WeaponWide) / Mathf.Max(size.x, size.z));
        if (shownFrom != null) FaceMe(t, item);
    }
    static bool Upright(Item item) => item.recipe.name == "방패" || item.recipe.name == "화살통" || ItemVisual.Flat(item);
    // 무기 앞면이 화면을 보게 돌림 (손님 쪽 작은 무기도: CounterGoods)
    public static void FaceMe(Transform t, Item item)
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 eye = -cam.transform.forward, right = Upright(item) ? cam.transform.up : cam.transform.right; // 모델은 앞면이 위, 칼끝·방패 위쪽이 오른쪽
        t.rotation = Quaternion.LookRotation(Vector3.Cross(right, eye), eye);
    }

    // 카운터의 물건을 클릭하거나 잡고 끌면 눈앞으로 들어 올림. 든 물건을 왼쪽 버튼으로 잡고 움직이면 그쪽으로 돌아가고(뒤·밑까지), 놓으면 살짝 더 돌다 멈춤
    // 물건 말고 다른 곳을 클릭하면 처음 모습으로 돌아오며 카운터에 내려놓임
    const float SpinSpeed = 0.4f; // 1픽셀(1920×1080 기준)에 몇 도
    const float SpinEase = 14f;   // 마우스를 부드럽게 따라가는 빠르기 (클수록 바로 따라감)
    const float BackEase = 9f;    // 내려놓을 때 처음 각도로 돌아오는 빠르기
    const float LiftTime = 0.35f; // 들어 올리고 내려놓는 시간
    const float FloatGap = 0.03f; // 어느 쪽으로 돌려도 카운터에서 이만큼은 떨어짐
    Quaternion spin = Quaternion.identity, shownRot; // spin: 지금 돌아가 있는 각도
    Vector2 drag; bool turned; // 마우스가 움직였지만 아직 안 돌아간 만큼(도), 한 번이라도 돌려 봤는가
    Vector3 shownMiddle; float shownSpan, shownReach, shownHalf; // 물건 원점에서 가운데까지, 가장 긴 쪽 길이, 가운데에서 가장 먼 모서리까지, 높이의 절반

    // 카운터에 놓였을 때 물건 원점이 있을 자리: 어떤 물건이든 밑면 한가운데가 ItemSpot에 오게
    Vector3 Rest() => ItemSpot + Vector3.up * shownHalf - spin * shownMiddle;

    Vector2? spinPress; Vector2 spinLast; bool spinning, onItem; // onItem: 누른 곳이 물건 위

    // 물건 살펴보기: 물건을 눈앞으로 들어 올려 돌려 봄 (버튼으로도, 물건을 클릭해서도)
    bool inspecting; float lift; // lift: 0 카운터 위, 1 눈앞
    public static bool Inspecting => Instance != null && Instance.inspecting;
    float turnedBy; // 돌려 본 만큼 (도)
    public static bool LookedOver => Inspecting && Instance.turnedBy > 150 && (Instance.shown == null || !Instance.shown.qualityHidden || Instance.lookedOver); // 충분히 돌려 봤는가 (튜토리얼)
    void PickUp(bool up)
    {
        if (up == inspecting) return;
        inspecting = up; spinPress = null; drag = Vector2.zero;
        if (up) counter.Examine();
    }

    // 돌려 보다가 흔적(모델의 Clue 자리)이 내 쪽을 보면 알아냄. 보통 물건은 뒤와 밑을 다 보면 앎
    float clueSeen; bool backSeen, underSeen, lookedOver; // lookedOver: 다 살펴봤는데 겉으로는 알 수 없었음
    void Look()
    {
        var item = shown; var cam = Camera.main;
        if (item != null && item.recipe.type == ItemType.Weapon) { LookWeapon(item, cam); return; }
        if (shownModel == null || cam == null || item == null || !item.qualityHidden || lookedOver || !inspecting || !turned) { clueSeen = 0; return; }
        Vector3 eye = (cam.transform.position - BoundsOf(shownModel).center).normalized;
        var t = shownModel.transform; Transform spot = null;
        foreach (var part in t.GetComponentsInChildren<Transform>()) if (part.name == "Clue") { spot = part; break; }
        if (ItemVisual.Flat(item) || Vector3.Dot(-t.forward, eye) > 0.6f) backSeen = true; // 세워 드는 보물은 밑이 곧 뒤
        if (Vector3.Dot(-t.up, eye) > 0.6f) underSeen = true;
        clueSeen = (spot != null ? Vector3.Dot(spot.forward, eye) > 0.5f : backSeen && underSeen) ? clueSeen + Time.deltaTime : 0;
        if (clueSeen > 0.35f) { clueSeen = 0; counter.FoundQuality(); lookedOver = item.qualityHidden; }
    }

    // 무기는 눈앞에 들었을 때 켜져 있는 흔적 하나라도 내 쪽을 보면 알아냄. 옅은 흔적(WeaponMarks.Degree)은 휠로 가까이 보거나, 돋보기를 그 위에 대야 함
    // 보통 무기는 돋보기로 앞과 뒤를 다 훑어봐야 앎. 맨눈으로 앞뒤를 다 봤는데 못 찾았으면, 흔적이 있든 없든 똑같은 안내만 나옴 (있는지 새어 나가지 않게)
    const float CloseZoom = 1.8f, LensTime = 2f; // 가까이 본 것으로 치는 배율, 돋보기로 한 면을 훑는 시간
    float lensFront, lensBack;
    void LookWeapon(Item item, Camera cam)
    {
        if (shownModel == null || cam == null || !item.qualityHidden || lift < 1) { clueSeen = 0; return; }
        var t = shownModel.transform;
        Vector3 eye = (cam.transform.position - BoundsOf(shownModel).center).normalized;
        float front = Vector3.Dot(t.up, eye);
        if (front > 0.6f) underSeen = true;
        if (front < -0.6f) backSeen = true;
        Vector2 at = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector2.zero;
        if (LensOn && CounterGoods.On(shownModel, at)) { if (front > 0.6f) lensFront += Time.deltaTime; else if (front < -0.6f) lensBack += Time.deltaTime; }
        if (backSeen && underSeen && !lookedOver) { lookedOver = true; counter.NothingAtAGlance(); }
        bool found = item.Made ? NameRead(t, eye, cam, at) : item.quality == 0 && lensFront > LensTime && lensBack > LensTime;
        if (item.quality != 0)
        {
            int degree = WeaponMarks.Degree(item.markSeed);
            foreach (var spot in t.GetComponentsInChildren<Transform>()) // 꺼진 후보 자리는 안 나옴
            {
                if (spot.name != "Clue" || Vector3.Dot(spot.forward, eye) <= 0.5f) continue;
                Vector2 p = cam.WorldToScreenPoint(spot.position);
                bool lens = LensOn && (p - at).magnitude < LensSize / 2 * UIScale.S / LensPower; // 돋보기 안에 들어옴
                bool onScreen = p.y > 0 && p.y < Screen.height && !CounterGoods.OverUi(p);
                if (lens || (onScreen && (degree == 0 || (degree == 1 && zoom >= CloseZoom)))) { found = true; break; }
            }
        }
        clueSeen = found ? clueSeen + Time.deltaTime : 0;
        if (clueSeen > 0.6f && (!FirstDaysGuide.FlawOn || turnedBy > 60)) { clueSeen = 0; counter.FoundQuality(); } // 둘째 날 수업에서는 직접 돌려 본 다음에
    }

    // 칼날에 새긴 이름을 가까이나 돋보기로 봄
    bool NameRead(Transform t, Vector3 eye, Camera cam, Vector2 at)
    {
        var spot = t.Find(WeaponLooks.InscriptionName);
        if (spot == null) return true;
        if (Vector3.Dot(t.up, eye) < 0.5f) return false;
        Vector2 p = cam.WorldToScreenPoint(spot.position);
        return (LensOn && (p - at).magnitude < LensSize / 2 * UIScale.S / LensPower) || (zoom >= CloseZoom && p.y > 0 && p.y < Screen.height && !CounterGoods.OverUi(p));
    }

    // 무기를 들고 있는 동안: 휠로 가까이 보고(마우스가 가리키는 곳을 크게), 돋보기를 대면 그 자리만 더 크게 보임
    const float ZoomMax = 3f, LensPower = 2.6f, LensSize = 340; // 돋보기 배율(지금 화면의 몇 배), 지름
    float zoom = 1; Vector2 zoomAt; bool lensHeld; Camera lensCam; RenderTexture lensView;
    bool WeaponUp => IsOpen && inspecting && shown != null && shown.recipe.type == ItemType.Weapon;
    bool LensOn => lensHeld && WeaponUp && lift >= 1 && !CounterGoods.Blocked && UnityEngine.InputSystem.Mouse.current != null && !CounterGoods.OverUi(UnityEngine.InputSystem.Mouse.current.position.ReadValue());
    void Magnify()
    {
        var cam = Camera.main; var mouse = UnityEngine.InputSystem.Mouse.current;
        if (cam == null) return;
        if (!WeaponUp || mouse == null)
        {
            lensHeld = false;
            if (zoom != 1) // 가까이 보던 화면은 내려놓는 동안 부드럽게 돌아옴
            {
                float k = IsOpen ? Mathf.Exp(-10 * Time.unscaledDeltaTime) : 0;
                zoom = 1 + (zoom - 1) * k; zoomAt *= k;
                cam.ResetProjectionMatrix();
                if (zoom < 1.005f) { zoom = 1; zoomAt = Vector2.zero; } else cam.projectionMatrix = Crop(zoomAt, zoom, zoom) * cam.projectionMatrix;
            }
        }
        else
        {
            Vector2 at = mouse.position.ReadValue(), n = new Vector2(at.x / Screen.width, at.y / Screen.height) * 2 - Vector2.one;
            if (!CounterGoods.Blocked && !CounterGoods.OverUi(at))
            {
                if (mouse.rightButton.wasPressedThisFrame) lensHeld = !lensHeld;
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0)
                {
                    Vector2 spot = n / zoom + zoomAt; // 마우스 밑의 자리는 그대로 두고 커짐
                    zoom = Mathf.Clamp(zoom * (wheel > 0 ? 1.2f : 1 / 1.2f), 1, ZoomMax);
                    if (zoom < 1.01f) zoom = 1;
                    float room = 1 - 1 / zoom;
                    zoomAt = spot - n / zoom;
                    zoomAt = new Vector2(Mathf.Clamp(zoomAt.x, -room, room), Mathf.Clamp(zoomAt.y, -room, room));
                }
            }
            cam.ResetProjectionMatrix();
            if (zoom > 1) cam.projectionMatrix = Crop(zoomAt, zoom, zoom) * cam.projectionMatrix;
            if (LensOn)
            {
                if (lensCam == null)
                {
                    lensView = new RenderTexture(512, 512, 24);
                    lensCam = new GameObject("Lens").AddComponent<Camera>();
                }
                lensCam.CopyFrom(cam);
                lensCam.targetTexture = lensView;
                lensCam.allowHDR = false;
                float side = LensSize * UIScale.S / LensPower; // 돋보기에 담기는 화면 넓이(픽셀)
                lensCam.projectionMatrix = Crop(n, Screen.width / side, Screen.height / side) * cam.projectionMatrix;
            }
        }
        ClearByZoom();
        if (lensCam != null) lensCam.enabled = LensOn;
    }
    // 화면의 center(-1~1)를 가운데로 옮기고 키움
    static Matrix4x4 Crop(Vector2 center, float sx, float sy)
    {
        var m = Matrix4x4.Scale(new Vector3(sx, sy, 1));
        m.m03 = -center.x * sx; m.m13 = -center.y * sy;
        return m;
    }

    // 옅은 흔적(정도 1)은 가까이 볼수록 또렷해지고, 아주 옅은 흔적은 돋보기 안에서만 또렷해짐
    const float SeenClear = 0.8f;
    float eyeClear;
    void ClearByZoom()
    {
        if (shownModel == null || string.IsNullOrEmpty(shown?.mark)) { eyeClear = 0; return; }
        float want = WeaponUp && WeaponMarks.Degree(shown.markSeed) == 1 ? Mathf.InverseLerp(1.2f, CloseZoom, zoom) * SeenClear : 0;
        if (want == eyeClear) return;
        eyeClear = want;
        WeaponMarks.Clear(shownModel.transform, shown.markSeed, eyeClear);
    }
    void LensBegin(UnityEngine.Rendering.ScriptableRenderContext _, Camera cam) => ClearMarks(cam, true);
    void LensEnd(UnityEngine.Rendering.ScriptableRenderContext _, Camera cam) => ClearMarks(cam, false);
    void ClearMarks(Camera cam, bool on) { if (lensCam != null && cam == lensCam && shownModel != null && !string.IsNullOrEmpty(shown?.mark)) WeaponMarks.Clear(shownModel.transform, shown.markSeed, on ? SeenClear : eyeClear); }

    // 돋보기 모습: 마우스를 따라다니는 둥근 유리와 놋쇠 테, 나무 손잡이
    void DrawLens()
    {
        if (!LensOn || lensView == null || Event.current.type != EventType.Repaint) return;
        UIScale.Apply();
        const float r = LensSize / 2, ring = 11;
        Vector2 at = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
        at = new Vector2(at.x, Screen.height - at.y) / UIScale.S;
        var glass = new Rect(at.x - r, at.y - r, LensSize, LensSize);
        var keep = GUI.matrix;
        GUI.matrix = keep * Matrix4x4.TRS(at, Quaternion.Euler(0, 0, 45), Vector3.one);
        GUI.DrawTexture(new Rect(r - 4, -13, 34, 26), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.62f, 0.45f, 0.2f), 0, 4);
        GUI.DrawTexture(new Rect(r + 26, -17, 150, 34), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.3f, 0.17f, 0.09f), 0, 14);
        GUI.matrix = keep;
        GUI.DrawTexture(glass, lensView, ScaleMode.StretchToFill, false, 0, Color.white, 0, r);
        GUI.DrawTexture(new Rect(glass.x - ring, glass.y - ring, LensSize + ring * 2, LensSize + ring * 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.62f, 0.45f, 0.2f), ring, r + ring);
        GUI.DrawTexture(new Rect(glass.x - ring, glass.y - ring, LensSize + ring * 2, LensSize + ring * 2), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.9f, 0.74f, 0.42f), 3, r + ring);
        UIScale.Reset();
    }

    // 물에 넣어 보기: 물건 왼쪽에 물그릇을 놓고 하나 넣어 봄. 물건이 바뀌면 치움
    WaterTest water;
    void DropInWater(Customer c)
    {
        if (water != null || !counter.CanWaterTest(c)) return;
        PickUp(false);
        var item = c.offer;
        Vector3 top = ItemSpot, f = CoinPay.Forward(top, c);
        GameManager.Instance.PassMinutes(GoodsQuality.WaterMinutes);
        water = WaterTest.Show(item, top - Vector3.Cross(Vector3.up, f) * 0.48f, f, () => counter.WaterDone(item));
    }

    void Spin()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        var cam = Camera.main;
        if (shownModel == null || mouse == null || cam == null) { spinPress = null; return; }
        Vector2 at = mouse.position.ReadValue();
        bool landing = placing; // 카운터에 놓이는 중
        if (CounterGoods.Blocked || goods.Holding || landing || water != null) spinPress = null;
        else if (mouse.leftButton.wasPressedThisFrame && !CounterGoods.OverUi(at)) { spinPress = at; spinning = false; onItem = CounterGoods.OnShape(shownModel, at); }
        if (spinPress != null && !spinning && (at - spinPress.Value).magnitude > CounterGoods.DragStart * Mathf.Max(1f, UIScale.S)) // 살짝 누른 건 클릭
        {
            if (onItem && !inspecting) { var from = spinPress; PickUp(true); spinPress = from; } // 카운터에 있던 물건을 잡고 바로 끌어도 들어 올림
            spinning = true; spinLast = at;
        }
        if (spinPress != null && spinning && onItem)
        {
            drag += (at - spinLast) * (SpinSpeed / UIScale.S / zoom); // 크게 보는 동안엔 천천히
            spinLast = at;
        }
        if (!mouse.leftButton.isPressed)
        {
            if (spinPress != null && !spinning && onItem != inspecting) PickUp(onItem); // 카운터의 물건을 클릭하면 들고, 든 채로 다른 곳을 클릭하면 내려놓음
            spinPress = null;
        }
        if (landing) return;
        lift = Mathf.MoveTowards(lift, inspecting ? 1 : 0, Time.unscaledDeltaTime / LiftTime);
        if (inspecting)
        {
            var d = drag * (1 - Mathf.Exp(-SpinEase * Time.unscaledDeltaTime)); // 남은 만큼을 조금씩 나눠 돌림 (아무리 빨리 끌어도 반대로 안 돎)
            drag -= d;
            if (d != Vector2.zero) { spin = Quaternion.Normalize(Quaternion.AngleAxis(-d.x, Vector3.up) * Quaternion.AngleAxis(d.y, cam.transform.right) * spin); turned = true; turnedBy += d.magnitude; }
        }
        else spin = Quaternion.Angle(spin, Quaternion.identity) < 0.05f ? Quaternion.identity : Quaternion.Slerp(spin, Quaternion.identity, 1 - Mathf.Exp(-BackEase * Time.unscaledDeltaTime));
        shownModel.transform.SetPositionAndRotation(Rest(), spin * shownRot);
        float sink = ItemSpot.y - BoundsOf(shownModel).min.y; // 돌아오는 동안 카운터에 파묻히지 않게
        if (sink > 0) shownModel.transform.position += Vector3.up * sink;
        if (lift > 0) // 눈앞으로: 큰 물건은 조금 멀리
        {
            // 화면 가운데 조금 아래 (휠로 키운 만큼은 빼고 셈: 가까이 봐도 물건은 제자리)
            Vector3 eye = cam.ViewportPointToRay((new Vector2(0, -0.1f) - zoomAt) * (zoom / 2) + new Vector2(0.5f, 0.5f)).GetPoint(shown != null && shown.recipe.type == ItemType.Weapon ? Mathf.Clamp(shownSpan * 0.9f, 0.55f, 0.8f) : Mathf.Clamp(shownSpan * 1.8f, 0.6f, 1.1f)); // 무기는 옆으로 길 뿐이라 더 가까이
            eye.y = Mathf.Max(eye.y, ItemSpot.y + shownReach + FloatGap); // 큰 물건도 카운터에 안 닿게
            shownModel.transform.position += (eye - (shownModel.transform.position + spin * shownMiddle)) * Mathf.SmoothStep(0, 1, lift);
        }
    }

    public static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // 내가 부른 값만큼 물건 오른쪽에 동전을 쌓아 보여 줌 (사는 손님이면 손님이 낼 돈, 파는 손님이면 내가 낼 돈)
    void ShowCoins(Customer c)
    {
        Vector3 top = counter.transform.position + CounterSpot;
        int gold = 0, silver = 0;
        if (counter.CanAsk(c)) { SyncAsk(c); gold = askGold; silver = askSilver; }
        CoinPile.Show(top, c != null ? CoinPay.Forward(top, c) : Vector3.right, gold, silver, c != null && c.role == CustomerRole.Buyer);
    }

    Item CounterItem()
    {
        var c = counter != null ? counter.Ready() : null;
        var item = counter != null ? counter.OfferItem(c) : null;
        return item != null && c.role == CustomerRole.Buyer && !c.Accepts(item) ? null : item;
    }

    // 화면 좌표가 카운터 위(안쪽 모서리보다 아래)거나 올려 둔 물건 위인가
    bool OverCounter(Vector2 screenPos)
    {
        var cam = Camera.main;
        if (cam == null || screenPos.x < (20 + Width) * UIScale.S) return false; // 왼쪽 거래 패널 위는 뺌
        var top = counter.transform.position + new Vector3(0.5f, 0.5f, 0);
        return screenPos.y < cam.WorldToScreenPoint(top).y || (shownModel != null && Over(shownModel, screenPos, 0));
    }

    // 화면 좌표가 손님 몸 위인가 (조금 넉넉하게)
    static bool OverCustomer(Customer c, Vector2 screenPos) => Over(c.gameObject, screenPos, Screen.height * 0.04f);

    // 화면 좌표가 물체(렌더러 범위를 화면에 비춘 사각형 + 여백 m) 안인가
    static bool Over(GameObject go, Vector2 screenPos, float m)
    {
        var cam = Camera.main;
        if (cam == null) return false;
        bool any = false; Bounds b = default;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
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
        return screenPos.x >= x0 - m && screenPos.x <= x1 + m && screenPos.y >= y0 - m && screenPos.y <= y1 + m;
    }

    // 단축키: E 거래한다 · Q 거절 (버튼에 적혀 있음). 조수가 말하는 중·다른 창이 열려 있을 땐 안 먹음
    int openFrame, talkFrame;
    void Update()
    {
        if (IsOpen)
        {
            if (counter == null) counter = FindAnyObjectByType<SellCounter>();
            var here = counter.Ready();
            goods.Tick(counter, here);
            ShowOnCounter(CounterItem());
            Spin();
            Look();
            ShowCoins(here);
        }
        Magnify();
        if (FirstDaysGuide.Talking) talkFrame = Time.frameCount;
        if (!IsOpen || Time.frameCount <= openFrame + 1 || Time.frameCount <= talkFrame + 1) return; // 카운터에서 E로 연 순간·조수 말을 E로 넘긴 순간엔 안 눌리게
        if (PauseMenu.IsOpen || TravelMenu.IsOpen || EvolutionGuide.IsOpen || InventoryWindow.Picking || PanelStation.Current != null) return;
        if (counter == null) return;
        var c = counter.Ready();
        if (c == null) return;
        if (Keys.Trade.Down) Trade(c);
        else if (Keys.Refuse.Down && counter.RefuseLabel(c) != null) counter.AltInteract();
    }

    // 금화 칸·은화 칸에서 손님 값과 다른 값을 불러 둔 상태면 그 값 (아니면 null). '거래한다'가 이 값으로 바뀜
    int? MyAsk(Customer c)
    {
        if (c == null || askFor != c || !counter.CanAsk(c)) return null;
        var item = counter.OfferItem(c);
        int offer = counter.CurrentOffer(c);
        return askItem == item && askBase == offer && ask != offer ? ask : (int?)null;
    }

    // 손님이나 물건이 바뀌거나 손님이 값을 고쳐 부르면 손님 값으로 다시 시작 (강화 무기를 올리면 손님이 알아보고 강화 값을 부름)
    void SyncAsk(Customer c)
    {
        var item = counter.OfferItem(c);
        int offer = counter.CurrentOffer(c);
        if (askFor != c || askItem != item || askBase != offer) { askFor = c; askItem = item; askBase = offer; askGold = offer / Money.Gold; askSilver = offer % Money.Gold; }
    }

    // 거래한다: 값을 바꿔 불렀으면 그 값으로 제안 (손님이 받거나·되부르거나·떠남), 아니면 손님 값에 바로 거래
    void Trade(Customer c)
    {
        int? my = MyAsk(c);
        if (my != null) counter.AskPrice(my.Value); else counter.Interact();
    }

    string TradeLabel(Customer c)
    {
        int? my = MyAsk(c);
        if (!counter.CanAsk(c) || askFor != c || (my == null && askSilver < Money.Gold)) return counter.PrimaryLabel(c);
        string price = AskText;
        return c.role switch
        {
            CustomerRole.Buyer => $"거래한다 ({counter.OfferItem(c).recipe.name} 판매 +{price})",
            CustomerRole.Pawn => $"거래한다 (빌려주기 -{price})",
            _ => $"거래한다 (구매 -{price})",
        };
    }

    // 부르는 값을 내가 정한 개수 그대로: "금화 3 은화 12"
    string AskText => askGold == 0 ? $"은화 {askSilver}" : askSilver == 0 ? $"금화 {askGold}" : $"금화 {askGold} 은화 {askSilver}";

    // 금화나 은화를 하나 늘리거나 줄임. 은화를 다 쓰면 금화를 헐어서 내려감. 둘 다 0이 되는 것은 안 됨
    void AddAsk(bool gold, int d)
    {
        int g = askGold + (gold ? d : 0), s = askSilver + (gold ? 0 : d);
        if (d < 0 && g >= 0 && s < 0 && g > 0) { g--; s = Money.Gold - 1; }              // 은화가 모자라면 금화 하나를 헐어서: 금화 1 → 은화 9
        else if (d < 0 && gold && g == 0 && s == 0) s = Money.Gold - 1;                  // 금화 1개뿐일 때 금화를 내려도 은화 9
        if (g >= 0 && s >= 0 && g + s > 0) { askGold = g; askSilver = s; }
    }

    // 금화 칸 또는 은화 칸: ▲ 금화 3 ▼. ▲▼를 누르거나 칸 위에서 휠을 굴림 (위로 올림)
    void CoinBox(Rect r, bool gold)
    {
        var mid = new Rect(r.x, r.y + 20, r.width, r.height - 40);
        var e = Event.current;
        if (e.type == EventType.ScrollWheel && GUI.enabled && r.Contains(e.mousePosition))
        {
            AddAsk(gold, e.delta.y < 0 ? 1 : -1);
            e.Use();
        }
        if (e.type == EventType.Repaint && GUI.enabled && r.Contains(e.mousePosition)) AddAsk(gold, (Keys.Raise.Down ? 1 : 0) - (Keys.Lower.Down ? 1 : 0));
        var color = gold ? new Color(1f, 0.82f, 0.35f) : new Color(0.86f, 0.9f, 0.96f);
        GUI.color = new Color(color.r, color.g, color.b, 0.12f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
        var arrow = new GUIStyle(GUI.skin.button) { fontSize = 12, padding = new RectOffset(0, 0, 0, 0) };
        if (GUI.Button(new Rect(r.x, r.y, r.width, 20), "▲", arrow)) AddAsk(gold, 1);
        if (GUI.Button(new Rect(r.x, r.yMax - 20, r.width, 20), "▼", arrow)) AddAsk(gold, -1);
        string text = gold ? $"금화 {askGold}" : $"은화 {askSilver}";
        GUI.Label(mid, text, new GUIStyle(GUI.skin.label) { fontSize = text.Length > 5 ? 15 : 17, wordWrap = false, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = color } });
    }

    // "거래한다 (방패 판매 +금화 3)" → 두 줄로 (금액이 단어 중간에서 안 잘리게)
    // 한 줄에 안 들어가면 금액을 통째로 다음 줄로 내림 ("금화 11 은 / 화 7"처럼 끊기지 않게)
    static string TwoLines(string label, float w)
    {
        int p = label.IndexOf(" (");
        if (p < 0) return $"{label}  <size=14>[E]</size>";
        string inner = label.Substring(p + 2, label.Length - p - 3);
        int size = label.Length - p > 18 ? 13 : 16, money = Mathf.Max(inner.LastIndexOf(" +"), inner.LastIndexOf(" -"));
        if (money > 0 && new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, wordWrap = false }.CalcSize(new GUIContent(inner)).x > w - 16)
            inner = inner.Substring(0, money) + "\n" + inner.Substring(money + 1);
        return $"{label.Substring(0, p)}  <size=14>[E]</size>\n<size={size}>{inner}</size>";
    }

    // 색 버튼 (거래 초록 · 거절 빨강): 단색 바탕이라 눈에 잘 띔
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
        if (!IsOpen || PauseMenu.IsOpen || TravelMenu.IsOpen || PanelStation.Current != null) return;
        var gm = GameManager.Instance;
        var cm = CustomerManager.Instance;
        if (counter == null) counter = FindAnyObjectByType<SellCounter>();

        GUI.enabled = !FirstDaysGuide.Talking; // 조수가 말하는 동안엔 버튼이 안 눌림
        UIScale.Apply(Zoom);
        try { Draw(gm, cm); }
        finally { GUI.enabled = true; UIScale.Reset(); } // 그리다 오류가 나도 화면 배율을 되돌려 다른 창·조수 대화가 안 멈추게
        if (inspecting) { DrawTip(); DrawLens(); }
        else if (shownModel != null && !placing)
        {
            var at = CounterGoods.ScreenRect(shownModel); float s = UIScale.S;
            FirstDaysGuide.Mark("offer", new Rect(at.x / s, (Screen.height - at.yMax) / s, at.width / s, at.height / s)); // 튜토리얼 화살표
        }
    }

    // 들고 있는 물건 아래 안내 (패널이 아니라서 줄이지 않음)
    static void DrawTip()
    {
        if (FirstDaysGuide.Looking) return; // 보는 법을 배우는 동안은 아래 안내 한 줄이 대신함
        UIScale.Apply();
        var tip = new Rect(UIScale.W / 2 - 430, UIScale.H - 90, 860, 44);
        GUI.color = new Color(0, 0, 0, 0.7f);
        GUI.DrawTexture(tip, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(tip, OnCounter != null && OnCounter.recipe.type == ItemType.Weapon ? "잡고 끌어서 돌리기 · 휠로 가까이 보기 · 우클릭 돋보기 · 빈 곳을 클릭하면 내려놓기" : "잡고 끌어서 돌려 보기 · 뒤와 밑도 살펴보세요 · 빈 곳을 클릭하면 내려놓기", new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, alignment = TextAnchor.MiddleCenter });
        UIScale.Reset();
    }

    // 튜토리얼 화살표가 가리킬 버튼 자리: Draw 안의 좌표를 화면 좌표로
    static void Mark(string id, Rect r) => FirstDaysGuide.Mark(id, new Rect(r.position * Zoom, r.size * Zoom));

    void Draw(GameManager gm, CustomerManager cm)
    {
        var panel = new Rect(20 / Zoom, 150 / Zoom, Width / Zoom, UIScale.H - 170); // 왼쪽 위 모서리는 그대로 두고 줄어듦. 여기서 쓰는 크기는 모두 줄이기 전 값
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
            GUI.Label(new Rect(x, y, w, 38), $"{c.displayName}  <size=15>({sub})</size>", new GUIStyle(body) { fontSize = 22, richText = true });
            y += 34;
            y += 6;
            if (!string.IsNullOrEmpty(c.reason)) { float sh = small.CalcHeight(new GUIContent(c.reason), w); GUI.Label(new Rect(x, y, w, sh), c.reason, new GUIStyle(small) { normal = { textColor = new Color(0.8f, 0.88f, 1f) } }); y += sh + 4; }
            if (!string.IsNullOrEmpty(c.remark)) { float rh = small.CalcHeight(new GUIContent(c.remark), w); GUI.Label(new Rect(x, y, w, rh), c.remark, small); y += rh + 4; }
            DrawOfferPicture(c, panel);
            // 손님 성향(기색)·흥정 중 기색은 패널 아래쪽 빈곳에 크게 (DrawTemper)
            string desc = counter.Describe(c).Replace(" · ", "\n"); // 무엇을 · 얼마에 를 두 줄로 (단어 중간에서 안 잘리게)
            var descStyle = new GUIStyle(body) { richText = true, wordWrap = true, fontSize = 25, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } }; // 크게·또렷하게
            float descH = descStyle.CalcHeight(new GUIContent(desc), w);
            GUI.Label(new Rect(x, y, w, descH), desc, descStyle);
            y += descH + 44; // 거래한다부터 조금 더 아래로
        }
        else
        {
            GUI.Label(new Rect(x, y, w, 60),
                cm.Current != null ? "손님이 오는 중이에요..." : TownTalk.Busy ? "카운터가 비었어요.\n창밖에서 사람들이 이야기하고 있어요." : $"카운터가 비었어요.\n{Mathf.CeilToInt(cm.NextIn)}초 뒤 다음 손님이 와요.", body);
            y += 90;
        }

        y += 8;

        const float bh = 54, gap = 10;
        if (cm.Current != null && InventoryWindow.Picking) InventoryWindow.CancelPick(); // 고르는 중에 손님이 오면 도매 고르기는 취소
        if (c != null && c.asking != null) // 가품을 내밀었더니 손님이 물어봄: 대답을 고름 (FakeSale)
        {
            var ask = new GUIStyle(body) { fontSize = 20 };
            float ah = ask.CalcHeight(new GUIContent(c.asking.line), w);
            GUI.Label(new Rect(x, y, w, ah), c.asking.line, ask);
            y += ah + gap;
            var q = c.asking;
            for (int i = 0; i < q.answers.Length; i++, y += bh + gap)
                if (GUI.Button(new Rect(x, y, w, bh), q.answers[i], btn)) { counter.Answer(i); break; }
            y += gap;
            if (GUI.Button(new Rect(x, y, w, bh), "물건 도로 넣기", ColorButton(RefuseColor, 21))) counter.TakeBack();
            y += bh + gap;
        }
        else if (c != null)
        {
            // 거래한다 (크게, 초록) → 바로 아래 거절(빨강). 단축키 E · Q. 값은 오른쪽 ▲ 값 ▼(휠)로 불러서 거래한다에 반영
            const float mainH = 68;
            // 오른쪽 옆 금화 칸 · 은화 칸 (CoinBox): ▲▼ 누르기, 휠 굴리기로 바꿈
            bool canAsk = counter.CanAsk(c);
            const float boxW = 72, spinW = boxW * 2 + 4;
            float tradeW = canAsk ? w - spinW - 6 : w;
            if (canAsk)
            {
                SyncAsk(c);
                CoinBox(new Rect(x + w - spinW, y, boxW, mainH), true);
                CoinBox(new Rect(x + w - boxW, y, boxW, mainH), false);
            }
            Mark("trade", new Rect(x, y, w, mainH)); // 튜토리얼 화살표 (▲값▼ 바깥을 가리키게 패널 너비로)
            if (GUI.Button(new Rect(x, y, tradeW, mainH), TwoLines(TradeLabel(c), tradeW), ColorButton(TradeColor, canAsk ? 19 : 24))) Trade(c);
            y += mainH;
            y += gap;

            string refuse = counter.RefuseLabel(c);
            GUI.enabled = !FirstDaysGuide.Talking && refuse != null;
            bool push = refuse != null && counter.CanPush(c); // 밀기: 거절 옆에 나란히
            float refuseW = push ? (w - 6) / 2 : w;
            if (push && GUI.Button(new Rect(x + w - refuseW, y, refuseW, bh), "그럼 됐어요\n<size=14>돌아서는 척하기</size>", ColorButton(HaggleColor, 19))) counter.PushAway();
            else if (GUI.Button(new Rect(x, y, refuseW, bh), (refuse ?? "거절 불가") + "  <size=15>[Q]</size>", ColorButton(RefuseColor, 21))) counter.AltInteract();
            GUI.enabled = !FirstDaysGuide.Talking;
            y += bh + gap * 2;

            // 값 부르기 (사고팔 때 모두) + 거래 전 이윤 미리 보기
            if (counter.CanAsk(c))
            {
                var item = counter.OfferItem(c);
                bool selling = c.role == CustomerRole.Buyer; // 내가 파는 쪽
                SyncAsk(c);
                var rich = new GUIStyle(body) { richText = true }; // 값은 위 거래한다·▲값▼에만 (손님 값은 위 한 줄 설명에)
                GUI.Label(new Rect(x, y, w, 24), ProfitText(c, item, ask, selling), new GUIStyle(rich) { fontSize = 16 });
                y += 28;
                y += gap;
            }

            // 다시 찾아오는 인물: 이야기 나누기
            if (!string.IsNullOrEmpty(c.character))
            {
                Mark("talk", new Rect(x, y, w, bh));
                if (GUI.Button(new Rect(x, y, w, bh), "이야기 나누기", btn)) TalkTo(c, gm);
                y += bh + gap;
            }

            // 팔러 온 손님의 물건: 내가 살펴보기 (한 번, 공짜. 장물·가품 단서는 틀릴 수도 있음)
            if (inspecting || counter.CanExamine(c) || counter.CanLookAgain(c))
            {
                bool wet = counter.CanWaterTest(c), glass = WeaponUp; // 달걀·후추는 물에 넣어 보기도, 무기는 돋보기도 나란히
                float half = wet || glass ? (w - 6) / 2 : w;
                var pair = wet ? new GUIStyle(btn) { fontSize = 18, richText = true } : btn;
                bool was = GUI.enabled;
                GUI.enabled = was && water == null; // 물에 넣어 보는 동안엔 꺼 둠
                if (GUI.Button(new Rect(x, y, half, bh), inspecting ? "내려놓기" : "물건 살펴보기", pair)) PickUp(!inspecting);
                if (glass && GUI.Button(new Rect(x + w - half, y, half, bh), lensHeld ? "돋보기 놓기" : "돋보기 들기", pair)) lensHeld = !lensHeld;
                if (wet)
                {
                    if (GUI.Button(new Rect(x + w - half, y, half, bh), $"물에 넣어 보기\n<size=14>{GoodsQuality.WaterMinutes}분 걸림</size>", pair)) DropInWater(c);
                }
                GUI.enabled = was;
                y += bh + gap;
            }

            // 손님이 팔거나 맡기려는 물건: 조수에게 감정 부탁하기 (하루 몇 번, 장물·가품·강화 단계를 확실히 앎)
            if (counter.CanAskAssistant(c))
            {
                bool wasEnabled = GUI.enabled; // 조수가 말하는 동안엔 꺼져 있음 (켜 버리지 않게)
                GUI.enabled = wasEnabled && counter.AsksLeft > 0;
                Mark("ask", new Rect(x, y, w, bh));
                if (GUI.Button(new Rect(x, y, w, bh), $"{FirstDaysGuide.AssistantName}에게 감정 부탁하기 (오늘 {counter.AsksLeft}번 남음)", btn)) counter.AskAssistant();
                GUI.enabled = wasEnabled;
                y += bh + gap;
            }

            // 장물인 걸 확인한 손님: 조수가 경비대를 불러 옴
            if (counter.CanReport(c))
            {
                if (GUI.Button(new Rect(x, y, w, bh), $"경비대에 넘기기 (포상금 +{Money.T(counter.reportReward)})", btn)) counter.Report();
                y += bh + gap;
            }
        }
        else if (cm.Current == null && gm.AnyOwned(_ => true))
        {
            // 손님이 없을 때: 인벤토리·가판대에서 물건을 골라 도매 처분
            bool picking = InventoryWindow.Picking;
            Mark("wholesale", new Rect(x, y, w, bh));
            if (GUI.Button(new Rect(x, y, w, bh), picking ? "도매 처분 취소" : "도매 처분 (물건 고르기, 시세의 50%)", btn))
            {
                if (picking) InventoryWindow.CancelPick();
                else InventoryWindow.Pick("도매상에 넘길 물건을 클릭하세요", null, counter.WholesaleItem);
            }
            y += bh + gap;
        }

        // 메시지 (거래 버튼들 아래 빈 곳) · 그 아래 손님 성향 카드
        float nextY = panel.yMax - (bh + 16) - (bh + gap);
        float msgBottom = nextY;
        var msgStyle = new GUIStyle(body) { richText = true, normal = { textColor = new Color(0.7f, 1f, 0.7f) } };
        float msgH = string.IsNullOrEmpty(gm.Message) ? 0 : msgStyle.CalcHeight(new GUIContent(gm.Message), w);
        if (c != null && counter.CanAsk(c))
        {
            float cardY = nextY + bh - TemperH;
            if (msgH <= cardY - y - gap) { msgBottom = cardY; DrawTemper(c, x, cardY, w); } // 버튼이 많고 글이 길어 자리가 모자라면 글이 사라질 때까지 카드를 잠시 비켜 둠
            else msgBottom = nextY + bh + gap;
        }
        if (msgH > 0) GUI.Label(new Rect(x, y, w, Mathf.Min(msgH, msgBottom - y - gap)), gm.Message, msgStyle);

        // 다음 손님: 손님이 4초 뒤 알아서 오므로 자주 누르지 않음 → 거래 버튼과 떨어진 아래쪽, '영업 종료' 바로 위
        // 손님이 걸어오는 중이거나, 돌려보낼 수 없는 손님(전당 찾으러 온 손님)이면 못 누름
        // 손님이 카운터에 있으면 '돌려보내기'와 같은 일이라 숨김 (손님이 없거나 걸어오는 중일 때만)
        if (c == null)
        {
            GUI.enabled = !FirstDaysGuide.Talking && cm.Current == null;
            Mark("next", new Rect(x, nextY, w, bh));
            if (GUI.Button(new Rect(x, nextY, w, bh), "다음 손님", btn)) NextCustomer();
            GUI.enabled = !FirstDaysGuide.Talking;
        }

        if (GUI.Button(new Rect(x, panel.yMax - bh - 16, w, bh), "영업 종료", btn)) Close();
    }

    // 지금 거래할 물건 그림: 패널 바로 오른쪽 위에 크게 (모델이 있는 물건만)
    void DrawOfferPicture(Customer c, Rect panel)
    {
        var item = counter.OfferItem(c);
        if (item == null || (c.role == CustomerRole.Buyer && !c.Accepts(item))) return;
        var icon = ItemVisual.IconOf(item);
        if (icon == null) return;
        var gm = GameManager.Instance;
        bool arrow = !FirstDaysGuide.Done(gm) && FirstDaysGuide.CurrentTarget(gm).ui == "trade"; // 튜토리얼 화살표가 거래 버튼을 가리킬 때는 그 자리만큼 비켜 놓음
        var box = new Rect(panel.xMax + (arrow ? 60 : 10), panel.y, 170, 288);
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        var pic = new Rect(box.x + 10, box.y + 38, box.width - 20, 210);
        GUI.color = ItemVisual.IconBack;
        GUI.DrawTexture(pic, Texture2D.whiteTexture);
        GUI.color = Color.white;
        ItemVisual.DrawIcon(new Rect(pic.x + 6, pic.y + 6, pic.width - 12, pic.height - 12), icon);
        var label = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        GUI.Label(new Rect(box.x, box.y + 6, box.width, 28), c.role == CustomerRole.Buyer ? "내가 팔 물건" : "손님 물건", label);
        var name = new GUIStyle(label) { fontSize = 19, fontStyle = FontStyle.Bold };
        while (name.fontSize > 11 && name.CalcSize(new GUIContent(item.Name)).x > box.width - 8) name.fontSize--; // [감정서] [장물]처럼 길면 글자를 줄임
        GUI.Label(new Rect(box.x, pic.yMax + 4, box.width, 30), item.Name, name);
    }

    // 손님 성향 카드: 패널 아래쪽 빈곳에 크게. 성격(처음부터 보임) + 흥정 중 기색
    const float TemperH = 118;
    void DrawTemper(Customer c, float x, float y, float w)
    {
        var tc = c.walkOffBase < 0.12f ? new Color(0.6f, 0.95f, 0.6f) : c.walkOffBase < 0.3f ? new Color(0.95f, 0.9f, 0.6f) : new Color(1f, 0.6f, 0.55f);
        var box = new Rect(x, y, w, TemperH);
        Mark("temper", box); // 조수가 성향을 알려 줄 때 가리킴
        GUI.color = new Color(tc.r, tc.g, tc.b, 0.12f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = tc;
        GUI.DrawTexture(new Rect(box.x, box.y, 4, box.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        string[] parts = c.Temper.Split(new[] { " · " }, 2, System.StringSplitOptions.None);
        var head = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = new Color(1, 1, 1, 0.6f) } };
        var big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, normal = { textColor = tc } };
        var sub = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = tc } };
        GUI.Label(new Rect(x + 16, y + 8, w - 24, 24), "손님 성향", head);
        GUI.Label(new Rect(x + 16, y + 28, w - 24, 44), parts[0], big); // 글자 밑이 안 잘리게 넉넉히
        if (parts.Length > 1) GUI.Label(new Rect(x + 16, y + 66, w - 24, 24), parts[1], sub);
        if (c.Mood != "") GUI.Label(new Rect(x + 16, y + 90, w - 24, 24), c.Mood, new GUIStyle(sub) { normal = { textColor = new Color(0.7f, 0.85f, 1f) } });
    }

    // 거래 전 이윤 미리 보기: 팔 때는 들인 돈 대비 남는 돈, 살 때는 시세보다 얼마나 싼지
    static string ProfitText(Customer c, Item item, int price, bool selling)
    {
        if (selling)
        {
            if (item.cost < 0) return $"들인 돈을 몰라요 (시세 {Traits.Price(item.SellPrice)})";
            int p = price - item.cost;
            return p >= 0 ? $"들인 돈 {Money.T(item.cost)} → <color=#9f9><b>+{Money.T(p)} 남아요</b></color>"
                          : $"들인 돈 {Money.T(item.cost)} → <color=#f99><b>{Money.T(p)} 손해예요</b></color>";
        }
        if (c.role == CustomerRole.Pawn)
            return $"시세 {Traits.Price(item.SellPrice)} · 갚을 돈 {Money.T(Mathf.RoundToInt(price * (1 + CustomerManager.PawnInterest)))}";
        if (item.KnownFake) return "<color=#f99><b>가품이에요. 은화 1개밖에 안 해요</b></color>";
        if (item.hiddenLevel) return "시세를 몰라요 (강화 단계 +?) · 살펴보거나 조수에게 감정을 부탁하세요";
        if (Traits.Has(Trait.Tongue)) return "시세를 몰라요 · 값을 떠올려 보세요";
        int d = item.ShownPrice - price;
        string known = item.Made && !item.qualityHidden && !item.appraised ? "진짜라면 시세" : item.qualityHidden ? "보통이면 시세" : "시세"; // 상태를 모르면 보통 물건 시세로 보여 줌
        if (d == 0) return $"{known} {Money.T(item.ShownPrice)} → 시세 그대로 사요";
        return d > 0 ? $"{known} {Money.T(item.ShownPrice)} → <color=#9f9><b>{Money.T(d)} 싸게 사요</b></color>"
                      : $"{known} {Money.T(item.ShownPrice)} → <color=#f99><b>{Money.T(-d)} 비싸게 사요</b></color>";
    }

    // 마감까지 남은 시간 (분 → "마감까지 3시간 20분")
    static string LeftText(int minutes)
    {
        minutes = Mathf.Max(0, minutes);
        int h = minutes / 60, m = minutes % 60;
        return "마감까지 " + (h > 0 ? $"{h}시간" + (m > 0 ? $" {m}분" : "") : $"{m}분");
    }
}
