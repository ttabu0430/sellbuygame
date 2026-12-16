using UnityEngine;
using UnityEngine.InputSystem;

// 1인칭 이동 + 시점 + 상호작용 + 손에 든 물건 표시
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cam;
    public float moveSpeed = 4f;
    public float lookSpeed = 0.1f;
    public float interactRange = 2.5f;

    // 지금 바라보는 상호작용 대상 (인벤토리 창이 거래 중인지 판단할 때 씀)
    public static Interactable Target { get; private set; }

    CharacterController cc;
    float pitch;
    float verticalVel;
    GameObject heldVisual;
    Item shownItem;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        LockCursor(true);
    }

    // 다른 장소로 순간이동 (CharacterController는 잠시 꺼야 위치가 바뀜)
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        if (cc == null) cc = GetComponent<CharacterController>();
        cc.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0, rotation.eulerAngles.y, 0));
        pitch = 0;
        cam.localEulerAngles = Vector3.zero;
        verticalVel = 0;
        cc.enabled = true;
    }

    // position에 서서 target을 바라보게 함 (영업 시작 때 손님 얼굴 쪽으로 시점 고정)
    public void StandAndLook(Vector3 position, Vector3 target)
    {
        Vector3 flat = target - position; flat.y = 0;
        Teleport(position, Quaternion.LookRotation(flat));
        Vector3 eye = cam.position;
        pitch = Mathf.Clamp(-Mathf.Atan2(target.y - eye.y, flat.magnitude) * Mathf.Rad2Deg, -80f, 80f);
        cam.localEulerAngles = new Vector3(pitch, 0, 0);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // 메뉴·인벤토리 창이 열려 있으면 조작 안 함 (Esc는 PauseMenu가 처리)
        if (OpeningCutscene.Playing || FirstDaysGuide.Talking || PauseMenu.IsOpen || EvolutionGuide.IsOpen || Achievements.IsOpen || TravelMenu.IsOpen || InventoryWindow.IsOpen || InventoryWindow.Docked || WeeklyBill.IsOpen || Ending.IsOpen || PanelStation.Current != null)
        {
            GameManager.Instance.prompt = "";
            UpdateHeldVisual(GameManager.Instance.heldItem);
            return;
        }
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

        // 시점
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = mouse.delta.ReadValue() * lookSpeed;
            transform.Rotate(0, d.x, 0);
            pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            cam.localEulerAngles = new Vector3(pitch, 0, 0);
        }

        // 이동
        Vector2 m = Vector2.zero;
        if (kb.wKey.isPressed) m.y += 1;
        if (kb.sKey.isPressed) m.y -= 1;
        if (kb.dKey.isPressed) m.x += 1;
        if (kb.aKey.isPressed) m.x -= 1;
        Vector3 move = (transform.forward * m.y + transform.right * m.x).normalized * moveSpeed;
        verticalVel = cc.isGrounded ? -1f : verticalVel - 9.81f * Time.deltaTime;
        move.y = verticalVel;
        cc.Move(move * Time.deltaTime);

        var gm = GameManager.Instance;

        // 마우스 휠: 가방 속 다른 물건 손에 들기
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0) gm.CycleHeld(scroll < 0 ? 1 : -1);

        // 상호작용
        gm.prompt = "";
        Target = null;
        if (Physics.Raycast(cam.position, cam.forward, out var hit, interactRange))
        {
            var target = hit.collider.GetComponentInParent<Interactable>();
            Target = target;
            if (target != null)
            {
                if (kb.eKey.wasPressedThisFrame) target.Interact();
                if (kb.qKey.wasPressedThisFrame) target.AltInteract();
                if (kb.fKey.wasPressedThisFrame) target.Haggle();
                gm.prompt = target.GetPrompt();
            }
        }

        UpdateHeldVisual(gm.heldItem);
    }

    void UpdateHeldVisual(Item item)
    {
        if (item == shownItem) return;
        shownItem = item;
        if (heldVisual != null) Destroy(heldVisual);
        if (item == null) return;

        heldVisual = ItemVisual.Create(item);
        heldVisual.transform.SetParent(cam, false);
        heldVisual.transform.localPosition = new Vector3(0.35f, -0.3f, 0.6f);
    }
}
