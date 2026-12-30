using UnityEngine;
using UnityEngine.InputSystem;

// 1인칭 이동 + 시점 + 상호작용 (손에 드는 물건은 없음)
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
    int busyFrame = -9; // 창·대화가 떠 있던 마지막 프레임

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

    // 조수가 가게 안 물건을 가리키며 말하는 동안 (시간이 멈춰 있음): dist 안까지 다가가며 부드럽게 바라봄
    public void Face(Vector3 target, float dist)
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), k = 1 - Mathf.Exp(-6 * dt);
        Vector3 to = target - cam.position, flat = new Vector3(to.x, 0, to.z);
        if (flat.magnitude > dist) { cc.Move(flat.normalized * Mathf.Min(2.5f * dt, flat.magnitude - dist)); to = target - cam.position; flat = new Vector3(to.x, 0, to.z); }
        if (flat.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), k);
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, -80f, 80f), k);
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
        if (OpeningCutscene.Playing || FirstDaysGuide.Talking || PauseMenu.IsOpen || EvolutionGuide.IsOpen || TravelMenu.IsOpen || InventoryWindow.IsOpen || InventoryWindow.Docked || WeeklyBill.IsOpen || PanelStation.Current != null)
        {
            GameManager.Instance.prompt = "";
            busyFrame = Time.frameCount;
            return;
        }
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { LockCursor(true); busyFrame = Time.frameCount; }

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
        if (Keys.Forward.Held) m.y += 1;
        if (Keys.Back.Held) m.y -= 1;
        if (Keys.Right.Held) m.x += 1;
        if (Keys.Left.Held) m.x -= 1;
        Vector3 move = (transform.forward * m.y + transform.right * m.x).normalized * moveSpeed;
        verticalVel = cc.isGrounded ? -1f : verticalVel - 9.81f * Time.deltaTime;
        move.y = verticalVel;
        cc.Move(move * Time.deltaTime);

        var gm = GameManager.Instance;

        // 상호작용
        gm.prompt = "";
        Target = null;
        if (Physics.Raycast(cam.position, cam.forward, out var hit, interactRange))
        {
            var target = hit.collider.GetComponentInParent<Interactable>();
            Target = target;
            if (target != null)
            {
                if (Keys.Use.Down && Time.frameCount > busyFrame + 1) target.Interact(); // 창·대화를 닫은 그 누름으로는 안 쓰게
                if (kb.qKey.wasPressedThisFrame) target.AltInteract(); // Q·F는 꺼 둔 일반 상점·작업대에서만 씀
                if (kb.fKey.wasPressedThisFrame) target.Haggle();
                gm.prompt = target.GetPrompt();
                var col = target.GetComponentInChildren<Collider>();
                var b = col != null ? col.bounds : hit.collider.bounds;
                gm.promptAt = NearLabel.Spot(b, cam.position, b.max.y + (Mathf.Min(b.size.x, b.size.z) < 0.1f ? 0.16f : 0.07f)); // 글은 조준점이 아니라 물건에 고정 (벽에 걸린 것은 걸이 위로)
            }
        }
    }
}
