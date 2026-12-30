using UnityEngine;

// 가게 뒷문: 안에서도 밖에서도 E로 열고 닫음 (문짝이 가게 안쪽으로 열림). 밖의 골목은 모두 걸어 다닐 수 있고, 동네 끝은 집들(Yard_Surround/Outer)이 막음
// 문을 열어 둔 채 영업을 시작하면 저절로 닫힘. 열린 문은 몸에 안 걸리게 통과됨 (바라보고 E는 됨)
public class BackDoor : Interactable
{
    public float openAngle = 84f;  // 더 열면 문틀에 파묻힘
    public float time = 0.55f;     // 여닫는 시간
    bool open; float t;            // t: 0 닫힘, 1 열림
    Quaternion shut; Collider body;

    void Awake() { shut = transform.localRotation; body = GetComponent<Collider>(); }

    void Update()
    {
        if (open && TradePanel.IsOpen) open = false;
        float to = open ? 1 : 0;
        if (t == to) return;
        t = Mathf.MoveTowards(t, to, Time.deltaTime / time);
        transform.localRotation = shut * Quaternion.Euler(0, openAngle * Mathf.SmoothStep(0, 1, t), 0);
        body.isTrigger = t > 0;
    }

    public override string GetPrompt() => open ? "[E] 뒷문 닫기" : "[E] 뒷문 열기";

    public override void Interact()
    {
        if (open && InTheWay()) { GameManager.Instance.ShowMessage("문간에서 비켜야 문을 닫을 수 있어요"); return; }
        open = !open;
    }

    // 문이 닫힐 자리에 내가 서 있는가 (문짝이 몸을 끼우지 않게)
    bool InTheWay()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        Vector3 d = cam.transform.position - transform.position;
        return Mathf.Abs(d.x) < 0.5f && d.z > -0.3f && d.z < 1.25f;
    }
}
