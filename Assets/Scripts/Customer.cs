using UnityEngine;

// 손님이 카운터에서 하는 일
public enum CustomerRole
{
    Seller, // 물건을 팔러 옴 (모험가, 도적, 사기꾼)
    Buyer,  // 물건을 사러 옴 (용사, 기사, 마법사, 수집가, 귀족, 구두쇠, 왕족)
    Pawn,   // 물건을 맡기고 돈을 빌리러 옴 (전당 손님)
    Redeem, // 맡긴 물건을 되찾으러 옴 (전당 손님)
    Guard,  // 장물 검사 (경비병)
    Beggar, // 구걸 (거지)
    Rumor,  // 이야기만 하고 감. 처음 듣는 장소(도박장·경매장)를 알려 줌
}

// 전당표: 맡아 둔 물건과 갚을 돈
public class PawnTicket
{
    public Item item;
    public string owner;
    public int loan, repay;  // 빌려준 돈, 갚을 돈(이자 포함)
    public int dueIn;        // 손님 몇 명 뒤에 찾으러 오는지
    public bool willReturn;  // 정말 찾으러 올지 (안 오면 물건이 가게 소유)
}

// 손님 한 명: 걸어와서 카운터 앞에서 거래가 끝날 때까지 기다림
public class Customer : MonoBehaviour
{
    public CustomerRole role;
    public string typeName;    // 손님 종류 (초보 모험가 등)
    public string displayName; // 화면에 보이는 이름 (변장하면 종류와 다름)
    public string remark = ""; // 말풍선 끝 한마디 (예: 급처분!)
    public float walkSpeed = 2.5f;

    // 판매·전당: 물건과 부르는 값(전당은 빌려 달라는 돈), 흥정 최저선
    public Item offer;
    public int askPrice, minPrice;

    // 구매: 원하는 물건 조건, 시세 대비 쳐 주는 비율과 흥정 최대치
    public string wantText;
    public System.Func<Item, bool> wants;
    public float priceFactor, maxFactor;

    // 흥정 성격: 실패했을 때 화나서 떠날 확률 (기본 + 실패마다 증가)
    public float walkOffBase = 0.2f, walkOffStep = 0.25f;
    public bool haggled;

    // 특수
    public bool royal;          // 정체를 숨긴 왕족
    public PawnTicket ticket;   // 되찾으러 온 전당표
    public DisplayStand display; // 진열대 물건을 보고 사러 온 손님이면 그 진열대
    public int beggarAsk = 5;
    public string rumorPlace;   // 소문 손님이 알려 주는 장소 이름
    public string rumorText;    // 소문 손님이 하는 이야기
    public string character;    // 다시 찾아오는 인물이면 그 이름 (Characters)

    public bool Arrived { get; private set; }
    public bool CanHaggle => role == CustomerRole.Seller || role == CustomerRole.Buyer || role == CustomerRole.Pawn;

    Vector3 spot, exit;
    bool leaving;
    int haggleFails;
    TextMesh bubble;

    public void Init(Vector3 spot, Vector3 exit, TextMesh bubble)
    {
        this.spot = spot;
        this.exit = exit;
        this.bubble = bubble;
        bubble.text = "";
    }

    public bool Accepts(Item item) => role == CustomerRole.Buyer && item != null && wants(item);

    public int PayFor(Item item) => Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * priceFactor));

    // 흥정: 값을 10% 내 쪽으로 당겨 봄. 한계를 넘으면 실패, 실패할수록 화나서 떠날 확률 증가
    public bool TryHaggle(out bool walkedOff)
    {
        walkedOff = false;
        haggled = true;
        if (role == CustomerRole.Seller || role == CustomerRole.Pawn)
        {
            int proposal = Mathf.Min(askPrice - 1, Mathf.RoundToInt(askPrice * 0.9f));
            if (proposal >= minPrice) { askPrice = proposal; RefreshBubble(); return true; }
        }
        else
        {
            float proposal = priceFactor * 1.1f;
            if (proposal <= maxFactor) { priceFactor = proposal; RefreshBubble(); return true; }
        }

        haggleFails++;
        walkedOff = Random.value < walkOffBase + walkOffStep * (haggleFails - 1);
        return false;
    }

    // 내가 값을 부름 (구매 손님에게 팔 때). 손님의 최대치 이하면 그 값에 삼
    // 넘으면 거절하고, 많이 넘을수록 화나서 떠날 확률이 커짐
    public bool TryAsk(Item item, int price, out bool walkedOff)
    {
        walkedOff = false;
        if (role != CustomerRole.Buyer || item == null || item.SellPrice <= 0) return false;
        if (price > PayFor(item)) haggled = true; // 제시한 값보다 올려 불렀으면 흥정한 것으로 침
        float f = price / (float)item.SellPrice;
        if (f <= maxFactor) { priceFactor = f; RefreshBubble(); return true; }

        haggleFails++;
        float over = f / maxFactor - 1f; // 최대치를 얼마나 넘었나 (0.5 = 50% 넘음)
        walkedOff = Random.value < walkOffBase + walkOffStep * (haggleFails - 1) + over;
        return false;
    }

    void RefreshBubble()
    {
        string body = role switch
        {
            CustomerRole.Seller => $"{offer.Name} 팝니다\n{askPrice} G",
            CustomerRole.Buyer  => $"{wantText} 구해요\n시세의 {Mathf.RoundToInt(priceFactor * 100)}%",
            CustomerRole.Pawn   => $"{offer.Name} 맡길게요\n{askPrice} G 빌려주세요",
            CustomerRole.Redeem => $"{ticket.item.Name} 찾으러 왔어요\n{ticket.repay} G 갚을게요",
            CustomerRole.Guard  => "장물 검사 나왔소",
            CustomerRole.Beggar => $"한 푼만 줍쇼...\n{beggarAsk} G",
            CustomerRole.Rumor  => "주인장, 재밌는 얘기 하나 해 줄까?",
            _ => "",
        };
        bubble.text = $"{displayName}\n{body}{(remark != "" ? "\n" + remark : "")}";
    }

    public void Leave(string line)
    {
        if (display != null) { display.reserved = false; display = null; } // 안 사고 가면 다시 진열
        leaving = true;
        Arrived = false;
        bubble.text = line;
    }

    void Update()
    {
        var target = leaving ? exit : spot;
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);

        if (leaving)
        {
            if (Vector3.Distance(transform.position, exit) < 0.05f) Destroy(gameObject);
            return;
        }

        if (!Arrived && Vector3.Distance(transform.position, spot) < 0.05f)
        {
            Arrived = true;
            RefreshBubble();
        }
    }
}
