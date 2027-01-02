using UnityEngine;

// 카운터: E로 가게를 열면 TradePanel 버튼으로 거래. 버튼은 아래 함수를 부름
//  - Interact(거래한다): 판매 손님 구매 / 구매 손님에게 판매 / 전당 빌려주기·돌려주기 / 경비병 검사 / 거지 돈 주기
//  - 값 부르기(AskPrice): 거래 패널의 금화 칸·은화 칸에서 부른 값을 거래한다로 제안 (흥정 버튼은 없앰)
//  - AltInteract(거절): 거절·돌려보내기 / 경비병 뇌물 / 거지 쫓아내기
//  - 손님이 없을 때: 고른 물건을 도매상에 헐값(시세 50%) 처분 (WholesaleItem)
public class SellCounter : Interactable
{
    public float wholesaleRate = 0.5f;
    public int finePerStolen = 15;   // 장물 1개당 최소 벌금
    public int finePerContraband = 100; // 유통 금지 물건 1개당 최소 벌금 (시세의 60%가 더 크면 그만큼. 못 내면 빚)
    public int bribe = 30;           // 경비병 뇌물 (최소)
    public const float BribeRate = 0.05f; // 가진 돈이 많으면 뇌물도 비싸짐 (가진 돈의 5%)
    public const float StolenFineRate = 1f; // 장물 벌금: 시세만큼 (finePerStolen보다 크면)
    public const float UnknownFineRate = 0.3f; // 모르고 산 장물: 시세의 30% (압수만으로도 손해라서)
    public const int UnknownFineMin = 5;
    public const int JailAt = 3;     // 장물인 걸 알고 가진 것이 이만큼 이상 나오면 벌금 대신 감옥
    public const int JailAtUnknown = 6; // 모르고 산 것까지 모두 합쳐 이만큼 이상이면 감옥 (모르고 산 3개로 바로 감옥에 가는 건 억울해서)
    public const int StolenTrust = 3, StolenTrustUnknown = 1; // 적발된 장물 하나마다 깎이는 신뢰 (알고 가진 것 / 모르고 산 것)
    public const int FakeTrust = 5, FakeTrustUnknown = 2;     // 가짜를 팔려다 들켰을 때 깎이는 신뢰 (알고 / 모르고)
    public const int JailDays = 3;   // 감옥에 갇히는 날 수
    public int BribeCost => Mathf.Max(bribe, Mathf.RoundToInt(GM.gold * BribeRate));
    [Range(0, 1)] public float bribeSuccess = 0.6f;
    public const float RoyalBonus = 1.5f; // 왕족에게 흥정 없이 팔면 받는 사례 (물건 기본 시세의 배수)
    public const int RoyalBonusMax = 50;  // 사례금 최대 (초반 돈이 운에 너무 좌우되지 않게)
    public const int HonestPerDay = 2;    // "정직한 값" 신뢰는 하루에 이만큼만 오름
    public const int OrderFailTrust = 2;  // 주문한 무기를 못 주면 깎이는 신뢰

    GameManager GM => GameManager.Instance;
    CustomerManager CM => CustomerManager.Instance;

    // 카운터 앞에 도착한 손님 (걸어오는 중이면 null)
    public Customer Ready()
    {
        var c = CM != null ? CM.Current : null;
        return c != null && c.Arrived ? c : null;
    }

    // 내가 골라 카운터에 올린 물건 (그 손님과 거래하는 동안만)
    Item placed; Customer placedFor;
    public void PlaceItem(Item item)
    {
        var c = Ready();
        if (c == null || item == null) return;
        if (c.role != CustomerRole.Buyer) { GM.ShowMessage($"{Josa.Eun(c.displayName)} 물건을 사러 온 손님이 아니에요"); return; }
        if (Waiting(c)) return;
        if (FirstDaysGuide.Reserved(item)) { GM.ShowMessage(FirstDaysGuide.ReservedText); return; }
        if (!c.Accepts(item)) { GM.ShowMessage($"손님은 {Josa.Eul(c.wantText)} 원해요"); return; }
        placed = item; placedFor = c;
    }

    // 구매 손님에게 팔 물건: 손님에게 끌어다 놓은 물건이 있으면 그것 (진열품 손님이면 "원해요" 안내만 나옴), 진열품 손님이면 진열대 물건,
    // 내가 카운터에 올린 물건이 있으면 그것, 아니면 손님이 원하는 물건(초록 테두리) 중 가장 비싸게 쳐 주는 것 (같으면 가판대 것 먼저)
    Item dropped;
    public Item SaleItem(Customer c)
    {
        if (c == null) return null;
        if (dropped != null) return dropped;
        if (c.display != null) return c.display.item;
        if (placed != null && placedFor == c && GM.Owns(placed) && c.Accepts(placed)) return placed;
        Item best = null;
        foreach (var list in c.preferBag ? new[] { GM.bag, GM.shelf } : new[] { GM.shelf, GM.bag })
        {
            foreach (var it in list)
                if (c.Accepts(it) && !it.AsFake && !FirstDaysGuide.Reserved(it) && (best == null || (c.preferBag ? it.level > best.level : it.level < best.level) || (it.level == best.level && c.PayFor(it) > c.PayFor(best)))) best = it; // 덜 강화된 것 먼저 (강화한 건 내가 끌어다 놓아야 팖). 같은 단계면 손님 값이 큰 것
            if (best != null && best.level > 0 && c.preferBag) break; // 둘째 날 튜토리얼 손님: 강화한 무기 먼저, 인벤토리에 있으면 가판대는 안 봄
        }
        return best;
    }

    // 손님이 가품에 대해 물어보고 대답을 기다리는 중 (FakeSale). 대답하거나 도로 넣기 전에는 다른 거래를 못 함
    bool Waiting(Customer c)
    {
        if (c.asking == null) return false;
        GM.ShowMessage("손님이 대답을 기다리고 있어요");
        return true;
    }
    public void Answer(int i)
    {
        var c = Ready();
        if (c == null || c.asking == null) return;
        c.asking.picked = i;
        c.asking = null;
        Interact();
    }
    public void TakeBack()
    {
        var c = Ready();
        if (c == null || c.asking == null) return;
        c.asking = null; placed = null;
        c.Say("왜 도로 넣어요?");
    }

    // 물건을 손님에게 끌어다 놓음: 그 물건으로 판매 (거래한다와 같음)
    public void SellDropped(Item item)
    {
        dropped = item;
        try { Interact(); } finally { dropped = null; }
    }

    public int Wholesale(Item item) => item.fake ? 1 : Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * wholesaleRate));

    // 영업 중이 아닐 때는 E로 가게를 엶. 영업 중 거래는 TradePanel의 버튼으로 함
    // 뒷문으로 나가 창밖에서 카운터를 보고 있음: 밖에서는 못 씀
    bool Outside => !TradePanel.IsOpen && Camera.main != null && Camera.main.transform.position.x > transform.position.x;
    public override string GetPrompt() => Outside ? "" : GM.night ? (Features.Bedroom ? "카운터 (밤에는 영업하지 않아요)" : "[E] 하루 정산 보고 다음 날로") : "[E] 가게 열기 (영업 시작)";

    // 손님 설명 (거래 패널에 표시)
    // 거래 패널 맨 위 한 줄 (아이템 이름은 눈에 띄는 색)
    static string N(string name) => $"<color=#ffd75e><b>{name}</b></color>";
    public string Describe(Customer c)
    {
        var held = SaleItem(c);
        switch (c.role)
        {
            case CustomerRole.Seller:
                if (c.offer == null) return c.traded > 0 ? "더 볼 물건이 있으면 · 골라 보세요" : c.lots.Count > 1 ? $"물건 {N(c.lots.Count + "개")}를 팔러 왔어요 · 하나를 골라 가져오세요" : $"{Josa.Eul(N(c.lots.Count > 0 ? c.lots[0].item.Name : "물건"))} 팔러 왔어요 · 내 앞으로 가져오세요";
                return $"{Josa.Eul(N(c.offer.Name))} 팔러 왔어요 · {Money.T(c.askPrice)} 불러요"; // 시세·싸게 사는지는 아래 이윤 줄에
            case CustomerRole.Buyer:
                if (c.display != null)
                    return $"진열대의 {Josa.Eul(N(c.display.item.Name))} 찾아요 · {Money.T(c.PayFor(c.display.item))}에 사겠대요" + (NobleOrders.Promised(c.display.item) ? "\n<size=18><color=#ffb08a>다른 손님이 부탁한 물건이에요 (메모장)</color></size>" : "");
                // 한 줄: 무엇을 찾는지 · 얼마에 사는지 (팔 물건은 가판대·인벤토리에 초록 테두리)
                return $"{Josa.Eul(N(c.wantText))} 찾아요 · "
                     + (c.Accepts(held) ? $"{Money.T(c.PayFor(held))}에 사겠대요"
                          + (held.level > 0 && held.recipe.type == ItemType.Weapon && !c.pickup ? $"\n<color=#ffd27f>+{held.level}인 걸 보고 강화 값을 쳐 줘요 (시세 {Traits.Price(held.SellPrice)})</color>" : "")
                          + (!c.pickup && NobleOrders.Promised(held) ? "\n<size=18><color=#ffb08a>다른 손님이 부탁한 물건이에요 (메모장)</color></size>" : "")
                                        : "그런 물건이 없어요");
            case CustomerRole.Pawn:
                if (c.offer == null) return "물건을 맡기고 돈을 빌리고 싶대요 · 내 앞으로 가져오세요";
                return $"{Josa.Eul(N(c.offer.Name))} 맡기고\n{Money.T(c.askPrice)} 빌리고 싶대요"; // 시세·갚을 돈은 아래 줄에
            case CustomerRole.Redeem:
                return $"맡긴 {Josa.Eul(N(c.ticket.item.Name))} 찾으러 왔어요\n{Money.Say(c.ticket.repay)}를 갚겠대요";
            case CustomerRole.Guard:
            {
                int known = GM.AllOwned(i => i.KnownStolen).Count + DisplayStand.All.FindAll(s => s.item != null && s.item.KnownStolen).Count;
                return $"장물 검사를 나왔어요\n" + (GM.fakes.report > 0 ? $"<color=#ffb08a>가품을 팔았다는 신고도 받았대요\n(벌금 {Money.T(GM.fakes.report)})</color>\n" : "") + $"<size=17>장물은 압수, 벌금 (모르고 산 건 가볍게)\n감옥 {JailDays}일: 알고 가진 것 {JailAt}개,\n모르고 산 것까지는 모두 {JailAtUnknown}개부터\n내가 아는 장물 {known}개</size>";
            }
            case CustomerRole.Beggar:
                return $"구걸 중이에요\n{Money.Say(c.beggarAsk)}만 달래요";
            case CustomerRole.Rumor:
                return c.rumorText;
            case CustomerRole.Claim:
                return $"속아서 산 {Josa.Eul(N(c.offer.recipe.name))}\n물어 달래요\n<size=18>산 값 {Money.T(c.claim.paid)}\n벌금 {Money.T(FakeSale.Fine(c.claim))}</size>";
            case CustomerRole.Collector:
                return $"{N($"빈 병 {GM.bottles}개")}를 사러 왔어요 · {Money.T(GM.bottles * EmptyBottles.PricePer)}에 사겠대요";
            case CustomerRole.Order:
            {
                if (c.order.noble) return $"{Josa.Eul(N(c.order.Name))} 구해 달래요\n{c.order.dueDay - GM.day}일 뒤 오후에 다시 와서\n{Money.Say(c.order.Pay(GM))}쯤 쳐준대요\n<size=18>시세의 {Mathf.RoundToInt(c.order.priceFactor * 100)}% · 그날 없으면 신뢰 -{OrderFailTrust}</size>";
                return $"{Josa.Eul(N(c.order.Name))} 미리 주문하고 싶대요\n{c.order.dueDay - GM.day}일 뒤에 {Money.Say(c.order.Pay(GM))}(시세의 {Mathf.RoundToInt(c.order.priceFactor * 100)}%)에 사 간대요. 그날 없으면 신뢰 -{OrderFailTrust}";
            }
        }
        return "";
    }

    // '거래한다' 버튼 글씨
    public string PrimaryLabel(Customer c)
    {
        var held = SaleItem(c);
        switch (c.role)
        {
            case CustomerRole.Seller or CustomerRole.Pawn when c.offer == null: return "거래한다 (물건 가져오기)";
            case CustomerRole.Seller: return $"거래한다 (구매 -{Money.T(c.askPrice)})";
            case CustomerRole.Buyer:
                if (c.display != null) return $"거래한다 (진열품 판매 +{Money.T(c.PayFor(c.display.item))})";
                return c.Accepts(held) ? $"거래한다 ({held.Name} 판매 +{Money.T(c.PayFor(held))})" : "거래한다 (원하는 물건이 없어요)";
            case CustomerRole.Pawn:   return $"거래한다 (빌려주기 -{Money.T(c.askPrice)})";
            case CustomerRole.Redeem: return $"거래한다 (돌려주기 +{Money.T(c.ticket.repay)})";
            case CustomerRole.Claim:  return $"물어 주기 (-{Money.T(FakeSale.Owed(c.claim))})";
            case CustomerRole.Guard:  return "검사 받기";
            case CustomerRole.Beggar: return $"돈 주기 (-{Money.T(c.beggarAsk)})";
            case CustomerRole.Rumor:  return "이야기 듣기";
            case CustomerRole.Order:  return c.order.noble ? "부탁 받기" : "주문 받기";
            case CustomerRole.Collector: return $"거래한다 (빈 병 {GM.bottles}개 판매 +{Money.T(GM.bottles * EmptyBottles.PricePer)})";
        }
        return "거래한다";
    }

    // 거절 버튼 글씨 (null이면 거절 불가)
    public string RefuseLabel(Customer c)
    {
        switch (c.role)
        {
            case CustomerRole.Redeem: return null;
            case CustomerRole.Guard:  return $"뇌물 주기 (-{Money.T(BribeCost)})";
            case CustomerRole.Claim:  return "시치미 떼기";
            case CustomerRole.Beggar: return "쫓아내기";
            case CustomerRole.Rumor:  return "돌려보내기";
            case CustomerRole.Buyer:  return "돌려보내기";
            case CustomerRole.Collector: return "돌려보내기";
            case CustomerRole.Seller when c.lots.Count > 1 || c.traded > 0: return "돌려보내기";
            default:                  return "거절";
        }
    }

    public override void Interact()
    {
        if (Outside) return;
        if (!TradePanel.IsOpen)
        {
            if (GM.night && !Features.Bedroom) Bed.OpenHere();
            else if (GM.night) GM.ShowMessage("밤에는 영업하지 않아요. 내일 아침에 여세요");
            else TradePanel.Instance.Open();
            return;
        }
        var c = Ready();
        if (c == null) return;
        var gm = GM;
        if (Waiting(c)) return;
        if ((c.role == CustomerRole.Seller || c.role == CustomerRole.Pawn) && c.offer == null) // 아직 내 앞에 물건이 없으면 거래 대신 손님 물건을 가져옴 (여러 개면 손님 가까운 것부터). 한 번 더 누르면 거래
        {
            if (c.lots.Count > 0) c.Take(c.lots[0]);
            return;
        }

        switch (c.role)
        {
            case CustomerRole.Seller:
            {
                bool isMaterial = c.offer.recipe.type == ItemType.Material;
                if (!isMaterial && !gm.CanStock(c.offer.recipe)) { gm.ShowMessage($"가판대와 인벤토리에 {c.offer.recipe.Size.x}×{c.offer.recipe.Size.y}칸 자리가 없어요"); return; }
                if (gm.gold < c.askPrice) { gm.ShowMessage("돈이 부족해요"); return; }
                gm.gold -= c.askPrice;
                CoinPay.Show(transform.position + TradePanel.CounterSpot, c, -c.askPrice);
                c.offer.cost = c.askPrice; // 팔 때 남긴 돈 계산용
                string reveal = "";
                if (c.offer.hiddenLevel) // 사고 나면 강화 단계가 드러남
                {
                    c.offer.hiddenLevel = false;
                    reveal = c.offer.level > 0 ? $" · 알고 보니 +{c.offer.level}이었어요! (시세 {Traits.Price(c.offer.SellPrice)})" : " · 평범한 +0이었어요";
                }
                if (c.offer.qualityHidden) // 상태를 모르고 샀으면 이제 드러남
                {
                    c.offer.qualityHidden = false;
                    if (c.offer.Made) reveal = $"\n칼날에 '{c.offer.maker}'라는 이름이 새겨져 있네요 (진짜라면 시세 {Traits.Price(c.offer.SellPrice)})";
                    else if (c.offer.quality != 0) reveal = $"\n알고 보니 {GoodsQuality.Clue(c.offer)} (시세 {Traits.Price(c.offer.recipe.sellPrice)} → {Traits.Price(c.offer.SellPrice)})";
                }
                gm.RecordBuy(isMaterial); // 재료는 따로 셈
                if (c.offer.KnownStolen) Reputation.Add(Reputation.Kind.Shady, 3, "장물인 걸 알고도 샀어요"); // 모르고 샀으면 티를 안 냄
                Characters.Change(c, 5, "물건을 사 줬어요");
                if (isMaterial) gm.AddStock(c.offer.recipe.name, c.offer.count); // 재료는 재료 창고로
                else gm.AddToShelf(c.offer); // 산 물건은 가게 재고(가판대)로 (꽉 차면 인벤토리)
                gm.ShowMessage($"{c.offer.Name} 구매! -{Money.T(c.askPrice)}{reveal}", reveal != "" ? 5f : 3f);
                int worth = c.offer.SellPrice; // 조수의 한마디: 시세보다 싸게·비싸게 샀는가
                if (c.offer.KnownFake || c.offer.KnownStolen) { }
                else if (c.askPrice <= worth * 0.6f) FirstDaysGuide.React(false, "싸게 잘 사셨어요!", "와, 그 값이면 거저예요!");
                else if (c.askPrice > worth) FirstDaysGuide.React(false, "음... 조금 비싸게 사신 것 같아요.", "시세보다 비싸게 사셨어요. 흥정도 해 보세요!");
                gm.stats.trades++;
                gm.stats.counterBought++;
                if (c.DoneWithOffer()) c.Say(c.lots.Count > 1 ? "고마워요! 다른 것도 보실래요?" : "고마워요! 이것도 보실래요?"); // 남은 물건이 있으면 기다림
                else CM.Finish("거래 고마워요!", Face.Happy);
                break;
            }

            case CustomerRole.Buyer:
            {
                var held = SaleItem(c);
                if (FirstDaysGuide.Reserved(dropped)) { gm.ShowMessage(FirstDaysGuide.ReservedText); return; }
                if (!c.Accepts(held)) { gm.ShowMessage($"손님은 {Josa.Eul(c.wantText)} 원해요"); return; }
                string caught = held.fake ? "이거 가짜잖아요!" : null; // 모르고 내민 가품은 바로 들킴
                if (held.AsFake) // 알고 내밀면 손님이 묻고, 둘러대기에 따라 속기도 함
                {
                    var q = FakeSale.Ask(c, held, gm);
                    if (q.picked < 0) { placed = held; placedFor = c; c.asking = q; c.Say(q.line); return; }
                    caught = FakeSale.Caught(c, q, c.PayFor(held), gm);
                }
                if (caught != null)
                {
                    bool knew = held.AsFake;
                    held.appraised = true; // 이제 가품인 걸 앎 (이름에 [가품])
                    Reputation.Add(Reputation.Kind.Trust, knew ? -FakeTrust : -FakeTrustUnknown, knew ? "가짜를 팔려다 들켰어요" : "가짜인 줄 모르고 팔려다 들켰어요");
                    Characters.Change(c, -5, "가짜를 팔려고 했어요");
                    gm.ShowMessage(c.display != null ? "진열한 물건이 가짜인 걸 들켰어요. 진열대에서 내려 주세요" : "가짜를 팔려다 들켰어요", 4f);
                    c.Say(caught);
                    CM.Finish("가짜를 팔려고 하다니!", Face.Angry);
                    return;
                }
                int pay = c.PayFor(held);
                c.traded++; // 거래를 마친 손님 (병나발 손님이면 빈 병을 두고 감)
                gm.stats.counterSold++;
                if (held.recipe.type == ItemType.Weapon && held.level > 0 && !gm.stats.soldEnhanced) // 처음 강화 무기를 팔 때: 조수가 등급 높은 물건을 설명
                    FirstDaysGuide.Say($"이건 등급이 높은 아이템이에요! (+{held.level} 강화)\n그냥 {held.recipe.name}보다 더 높은 가격에 팔 수 있어요.\n" + (Features.Enhance ? "작업대에서 만들고 모루에서 강화해야 생기는 물건이에요." : "가끔 손님이 팔러 오니 놓치지 마세요!")); // 한 쪽으로
                if (held.recipe.type == ItemType.Weapon) { gm.dayWeaponSold++; if (held.level > 0) gm.stats.soldEnhanced = true; }
                                RepForSale(c, held, pay);
                if (c.display != null) { c.display.Clear(); c.display = null; } // 진열대에서 팔림
                else gm.RemoveItem(held); // 가판대나 인벤토리에서 빠짐
                if (c.royal && !c.haggled && !held.fake)
                {
                    int bonus = Mathf.RoundToInt(Mathf.Min(RoyalBonusMax, held.recipe.sellPrice * RoyalBonus) * Characters.RoyalBonusMul(gm)); // 기본 시세 기준 (강화한 무기로 크게 받지 못하게) · 왕녀 효과
                    gm.gold += pay + bonus;
                    CoinPay.Show(transform.position + TradePanel.CounterSpot, c, pay + bonus);
                    gm.RecordSale(pay + bonus, held.cost); // 세금은 남긴 돈에 매김
                    c.Say("사실 나는 이 나라의 왕족이오. 정직한 상인에게 사례를!");
                    gm.ShowMessage($"{held.Name} 판매 + 왕족의 사례! +{Money.T(pay + bonus)}{gm.RecordDeal(held, pay + bonus)}", 4f);
                    CM.Finish("이 가게는 기억해 두겠소", Face.Happy);
                }
                else
                {
                    gm.gold += pay;
                    CoinPay.Show(transform.position + TradePanel.CounterSpot, c, pay);
                    gm.RecordSale(pay, held.cost);
                    gm.ShowMessage($"{held.Name} 판매! +{Money.T(pay)}{gm.RecordDeal(held, pay)}", 3.5f);
                    // 조수의 한마디: 시세보다 비싸게·싸게 팔았는가
                    if (pay >= held.SellPrice * 1.25f)
                    {
                        if (c.haggled) FirstDaysGuide.React(false, "와, 사장님 흥정 잘하시네요!", "그 값에 팔다니, 대단해요!", "이제 진짜 장사꾼 같으세요!");
                        else FirstDaysGuide.React(false, "손님이 후하게 쳐 주셨네요!", "좋은 값에 파셨어요!"); // 흥정 없이 손님이 원래 비싸게 쳐 준 것
                    }
                    else if (pay < held.SellPrice * 0.9f) FirstDaysGuide.React(false, "조금 싸게 파신 것 같지만... 괜찮아요!", "다음엔 흥정을 더 해 봐요!");
                    if (c.pickup) Reputation.Add(Reputation.Kind.Trust, 1, c.order.noble ? "부탁받은 물건을 구해 줬어요" : "무기 주문을 지켰어요");
                    CM.Finish("좋은 물건이네요!", Face.Happy);
                }
                break;
            }

            case CustomerRole.Pawn:
                if (gm.gold < c.askPrice) { gm.ShowMessage("돈이 부족해요"); return; }
                gm.gold -= c.askPrice;
                CoinPay.Show(transform.position + TradePanel.CounterSpot, c, -c.askPrice);
                var t = CM.AcceptPawn(c);
                if (gm.tutorialStep == FirstDaysGuide.PawnStep)
                {
                    t.willReturn = true; // 튜토리얼 전당 손님은 꼭 찾으러 옴
                    FirstDaysGuide.Say("잘하셨어요! 며칠 뒤에 손님이 이자를 붙여 갚고\n물건을 찾아갈 거예요.", "약속한 날까지 안 오면, 맡긴 물건은 가게 것이 돼요.");
                }
                gm.stats.pawned = true;
                Reputation.Add(Reputation.Kind.Trust, 1, "전당 손님에게 돈을 빌려줬어요");
                gm.ShowMessage($"{Josa.Eul(c.offer.Name)} 맡고 {Money.T(c.askPrice)} 빌려줬어요 ({t.dueIn}일 뒤 {Money.Say(t.repay)}에 찾으러 오기로 했어요)");
                c.DoneWithOffer();
                CM.Finish("꼭 찾으러 올게요!", Face.Happy);
                break;

            case CustomerRole.Redeem:
                gm.gold += c.ticket.repay;
                CoinPay.Show(transform.position + TradePanel.CounterSpot, c, c.ticket.repay);
                gm.RecordSale(c.ticket.repay - c.ticket.loan); // 전당 이자만 번 돈
                CM.tickets.Remove(c.ticket);
                Reputation.Add(Reputation.Kind.Trust, 1, "맡은 물건을 약속대로 돌려줬어요");
                gm.ShowMessage($"{Josa.Eul(c.ticket.item.Name)} 돌려주고 {Money.T(c.ticket.repay)} 받았어요");
                CM.Finish("덕분에 살았어요, 고마워요!", Face.Happy);
                break;

            case CustomerRole.Claim:
                FakeSale.Pay(c, gm);
                break;

            case CustomerRole.Guard:
                Inspect(c, 1);
                break;

            case CustomerRole.Beggar:
                if (gm.gold < c.beggarAsk) { gm.ShowMessage("돈이 부족해요"); return; }
                gm.gold -= c.beggarAsk;
                Reputation.Add(Reputation.Kind.Trust, 1, "거지를 도왔어요");
                // 가끔 주워 온 양초로 보답 (인벤토리가 꽉 차면 말로만)
                if (Random.value < 0.15f)
                {
                    var gift = new Item(gm.goods.Find(g => g.name == "양초 묶음")) { cost = 0 };
                    if (gm.AddItem(gift)) { c.Say("고맙습니다! 주워 온 양초라도 받아 주세요"); gm.ShowMessage("양초 묶음 +1"); }
                    else c.Say("복 받으실 거예요...");
                }
                else
                    c.Say("복 받으실 거예요...");
                CM.Finish("고맙습니다!", Face.Happy);
                break;

            case CustomerRole.Order:
                CM.AcceptOrder(c);
                if (c.order.noble)
                {
                    gm.ShowMessage($"{Josa.Eul(c.order.Name)} 구해 주기로 했어요. {c.order.dueDay - gm.day}일 뒤 오후에 찾으러 와요 (메모장에 적었어요)", 3.5f);
                    CM.Finish("고맙소. 그럼 그날 다시 오겠소", Face.Happy);
                    break;
                }
                gm.ShowMessage($"{c.order.Name} 주문을 받았어요. {c.order.dueDay - gm.day}일 뒤에 찾으러 와요 (오른쪽 위 목록)", 3.5f);
                CM.Finish("그럼 그날 뵙죠!", Face.Happy);
                break;

            case CustomerRole.Collector:
            {
                int n = gm.bottles, paid = n * EmptyBottles.PricePer;
                gm.bottles = 0;
                gm.gold += paid;
                CoinPay.Show(transform.position + TradePanel.CounterSpot, c, paid);
                gm.RecordSale(paid);
                gm.ShowMessage($"빈 병 {n}개를 팔았어요! +{Money.T(paid)}", 3.5f);
                CM.Finish("고마워요! 다음 토요일에 또 올게요", Face.Happy);
                break;
            }

            case CustomerRole.Rumor:
                gm.Learn(c.rumorPlace);
                gm.ShowMessage($"{c.rumorPlace}의 존재를 알게 됐어요. 이제 뒷문에서 갈 수 있어요");
                CM.Finish("그럼 행운을 빌지");
                break;
        }
    }

    // 손님에게 물건을 팔 때 평판
    // 신뢰: 흥정·값 부르기로 시세의 150% 이상, 그리고 손님이 처음 부른 값보다 10% 넘게 더 받으면 바가지 -3 (예약 주문 값이면 변화 없음), 150% 미만이면 +1 (하루 HonestPerDay번까지). 왕족에게 정직하게 팔면 +5
    // 명성: 손님 종류 (베테랑 모험가 +3, 귀족 +2, 숙련 모험가 +1), 왕족 +5
    // 뒷골목: 장물을 팔면 +2
    const float GougeOver = 1.1f;
    void RepForSale(Customer c, Item item, int pay)
    {
        if (item.fake) // 속여 판 것: 정직·명성은 안 오름
        {
            Reputation.Add(Reputation.Kind.Shady, 2, "가품을 진짜인 척 팔았어요");
            Characters.Change(c, 5, "거래했어요");
            return;
        }
        float factor = item.SellPrice > 0 ? pay / (float)item.SellPrice : 1f;
        int first = Mathf.RoundToInt(item.SellPrice * c.priceFactor); // 손님이 처음 부른 값
        bool gouged = factor >= 1.5f && c.haggled && !c.pickup && pay > Mathf.Max(first + 1, first * GougeOver);
        if (c.royal && !c.haggled)
        {
            Reputation.Add(Reputation.Kind.Trust, 5, "변장한 왕족에게 정직하게 팔았어요");
            Reputation.Add(Reputation.Kind.Fame, 5, "왕족이 가게를 기억해요");
        }
        else if (gouged) Reputation.Add(Reputation.Kind.Trust, -3, $"바가지를 씌웠어요 (시세의 {Mathf.RoundToInt(factor * 100)}%)");
        else if (factor < 1.5f) // 시세의 150% 미만 (손님이 먼저 150% 이상 쳐 준 값·예약 주문 값은 신뢰 변화 없음)
        {
            var gm = GameManager.Instance;
            if (gm.honestDay != gm.day) { gm.honestDay = gm.day; gm.honestCount = 0; }
            if (gm.honestCount++ < HonestPerDay) Reputation.Add(Reputation.Kind.Trust, 1, "정직한 값에 팔았어요");
        }

        int fame = c.typeName == "귀족" ? 2 : c.typeName == "모험가" ? (c.rank == 2 ? 3 : c.rank) : 0;
        if (fame > 0) Reputation.Add(Reputation.Kind.Fame, fame, $"{c.typeName}에게 물건을 팔았어요");
        if (item.KnownStolen) Reputation.Add(Reputation.Kind.Shady, 2, "장물을 팔았어요");

        // 인물 호감도
        Characters.Change(c, 5, "거래했어요");
        if (gouged) Characters.Change(c, -5, "바가지를 씌웠어요");
        else if (factor <= 1.2f) Characters.Change(c, 3, "정직한 값이었어요");
    }

    // 고발: 장물인 걸 확인한 물건을 팔러 온 손님을 조수가 경비대를 불러 와 넘김 (어느 직업이든)
    // 포상금 + 신뢰 오름, 뒷골목 평판 내려감. 도적들은 배신을 기억함 (뒷골목 평판이 60 이상이면 가게에 불을 지름)
    public int reportReward = 10;
    public bool CanReport(Customer c) => c != null && c.role == CustomerRole.Seller && c.offer != null && c.offer.KnownStolen;

    public void Report()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (!CanReport(c)) return;
        gm.gold += reportReward;
        bool thief = c.typeName == "도적";
        if (thief) gm.stats.betrayedThieves = true;
        Characters.Betrayed(c); // 레이븐이면 다시 오지 않음
        Reputation.Add(Reputation.Kind.Trust, 3, "장물 파는 사람을 경비대에 고발했어요");
        if (thief) Reputation.Add(Reputation.Kind.Shady, -5, "도적들이 등을 돌렸어요");
        gm.ShowMessage($"{FirstDaysGuide.AssistantName}가 몰래 경비대를 불러 왔어요. {Josa.Eul(c.displayName)} 넘겼어요. 포상금 +{Money.T(reportReward)}");
        CM.Finish("두고 보자... 이 일은 잊지 않겠어", Face.Angry);
    }

    // 조수 감정: 손님이 팔거나 맡기려는 물건이 장물·가품인지, 강화 단계가 얼마인지, 음식·재료의 상태가 어떤지 확실히 알려 줌 (하루 AskPerDay번, 손님 한 명당 한 번)
    // 결과는 이름에 [장물]·[가품]·[진품]으로 붙음
    public static int AskPerDay => Traits.Has(Trait.Eye) ? 3 : Traits.Has(Trait.Repair) ? 1 : 2;
    public int AsksLeft { get { var gm = GM; if (gm.askDay != gm.day) { gm.askDay = gm.day; gm.askCount = 0; } return AskPerDay - gm.askCount; } }
    public bool CanAskAssistant(Customer c) => c != null && (c.role == CustomerRole.Seller || c.role == CustomerRole.Pawn) && c.offer != null && !c.askedAssistant
        && (c.offer.hiddenLevel || c.offer.qualityHidden || Unchecked(c.offer));
    // 장물·가품인지 아직 확인하지 않은 물건
    static bool Unchecked(Item i) => CustomerTypes.BadGoodsOn(GameManager.Instance) && i.recipe.type != ItemType.Material && !i.originKnown;

    public void AskAssistant()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (!CanAskAssistant(c)) return;
        string who = FirstDaysGuide.AssistantName;
        if (AsksLeft <= 0) { gm.ShowMessage($"{who}: 오늘은 너무 많이 봤어요... 눈이 아파요. 내일 다시 물어봐 주세요"); return; }
        gm.askCount++;
        c.askedAssistant = true;
        var it = c.offer;
        string level = "";
        if (it.hiddenLevel) // 강화 단계도 드러남
        {
            it.hiddenLevel = false;
            level = it.level > 0 ? $"+{it.level}짜리예요! 시세 {Traits.Price(it.SellPrice)}" : $"평범한 +0짜리예요. 시세 {Traits.Price(it.SellPrice)}";
        }
        string state = "";
        if (it.qualityHidden) { RevealQuality(c); state = GoodsQuality.Verdict(it); } // 생필품·보물 상태도 드러남 (근거는 손님 이름 아래에 나오므로 여기선 뺌)
        if (!Unchecked(it)) { gm.ShowMessage(state != "" ? $"{who}: (속닥) 사장님, {state}" : $"{who}: (속닥) 사장님, 이 {it.recipe.name}, {level}", 6f); return; }
        it.originKnown = true;
        bool canFake = CustomerTypes.CanBeFake(it);
        if (canFake) it.appraised = true;
        string origin = it.fake ? "이건 가품이에요! 사면 은화 1개밖에 못 받아요" : it.stolen ? "이건 장물이에요! 경비병한테 걸리면 큰일 나요" : canFake ? "진품이에요. 장물도 아니니까 믿어도 돼요" : "장물이 아니에요. 믿어도 돼요";
        gm.ShowMessage($"{who}: (속닥) 사장님, {origin}" + (level != "" ? $"\n그리고 {level}" : "") + (state != "" ? $"\n그리고 {state}" : ""), 7f);
    }

    // 음식·재료 상태를 알아냄: 이름에 [좋음]·[나쁨]이 붙고, 몰랐던 손님의 물건에 흠이 있으면 더 깎을 수 있음
    string RevealQuality(Customer c)
    {
        var it = c.offer;
        it.qualityHidden = false;
        if (it.quality < 0 && !it.ownerKnows) c.FlawFound(GoodsQuality.BadMul);
        string before = c.remark != null && c.remark.StartsWith("(살펴보니") && !c.remark.Contains(NoClue) ? "\n" + c.remark : ""; // 장물·가품 단서는 남겨 둠
        c.remark = $"(근거: {GoodsQuality.Clue(it)})" + before; // 거래하는 동안 계속 보이게
        return GoodsQuality.Found(it);
    }

    // 살펴보기: 팔러 온 물건을 내가 직접 봄 (손님 한 명당 한 번, 공짜). 단서만 나옴. 확실한 건 조수 감정
    // - 장물·가품이면 ClueChance 확률로 수상한 점이 보이고, 멀쩡한 물건도 FalseClue 확률로 수상해 보임
    // - 음식·음료·재료는 들고 돌려서 뒤나 밑의 흔적을 직접 찾아야 상태를 앎 (FoundQuality)
    // - 값을 모르는 손님의 무기는 강화 단계를 대강 짐작할 힌트도 나옴
    public const float ClueChance = 0.75f, FalseClue = 0.1f;
    static readonly string[] StolenClues = { "이름을 긁어낸 자국이 있어요", "다른 집안의 표시가 새겨져 있어요", "손님이 자꾸 뒤를 돌아봐요" };
    static readonly string[] FakeClues = { "색이 조금 벗겨져 있어요", "보기보다 너무 가벼워요", "이음매가 엉성해요" };
    const string NoClue = "수상한 점은 안 보여요";
    string OriginClue(Item i)
    {
        if (i == Ready()?.tale) return "겉으로는 진짜인지 알 수 없어요"; // 소문을 떠올려 볼 물건
        if (i.Made) return NoClue; // 새긴 이름을 직접 읽어 봐야 앎
        bool bad = i.stolen || i.fake;
        if (Random.value >= (bad ? ClueChance : FalseClue)) return NoClue;
        bool asFake = bad ? i.fake : CustomerTypes.CanBeFake(i) && Random.value < 0.5f;
        var pool = asFake ? FakeClues : StolenClues;
        return pool[Random.Range(0, pool.Length)] + (asFake ? " (가품일지도?)" : " (장물일지도?)");
    }
    public bool CanExamine(Customer c) => c != null && c.role == CustomerRole.Seller && c.offer != null && (c.offer.qualityHidden || (!c.examined && (c.offer.hiddenLevel || Unchecked(c.offer))));
    // 이미 알아본 물건도 거래가 끝날 때까지 다시 들어 볼 수 있음
    public bool CanLookAgain(Customer c) => c != null && c.role == CustomerRole.Seller && c.offer != null && (c.examined || (GoodsQuality.Has(c.offer.recipe) && !c.offer.qualityHidden && c.askedAssistant));
    // 물건을 집어 들 때 (TradePanel이 눈앞으로 들어 올림). 장물·가품 단서와 강화 힌트는 처음 들 때 한 번
    public void Examine()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        if (!CanExamine(c)) return;
        string text = "";
        if (!c.examined)
        {
            c.examined = true;
            string clue = Unchecked(c.offer) ? OriginClue(c.offer) : "";
            if (clue != "" && (clue != NoClue || !c.offer.qualityHidden)) { c.remark = $"(살펴보니: {clue})"; text = clue; } // 거래하는 동안 계속 보이게
            if (c.offer.hiddenLevel)
            {
                int lv = c.offer.level;
                string hint = lv <= 0 ? "평범해 보여요. 손질한 흔적은 없어요"
                            : lv <= 2 ? "손질한 흔적이 있어요. 조금 손본 것 같아요"
                            : lv <= 4 ? "유난히 반짝여요. 대장장이 손을 꽤 탄 것 같아요"
                            : "구석에 장인의 각인이 있어요! 보통 물건이 아니에요";
                text = hint + (text != "" ? "\n" + text : "");
            }
        }
        if (c.offer.qualityHidden) GM.ShowMessage((c.offer.recipe.type == ItemType.Weapon ? "무기를 돌려 보며 흔적을 찾아보세요. 옅은 흔적은 가까이 보거나 돋보기를 대야 보여요" : "물건을 돌려 보며 뒤와 밑을 살펴보세요") + (text != "" ? $"\n{text}" : ""), 6f);
        else if (text != "") GM.ShowMessage($"살펴보니... {text}", 6f);
    }

    // 돌려 보다가 흔적을 찾았을 때, 또는 뒤와 밑을 다 봤는데 아무것도 없을 때 (TradePanel.Look)
    public void FoundQuality()
    {
        var c = Ready();
        if (c == null || c.offer == null || !c.offer.qualityHidden) return;
        if (GoodsQuality.InWater(c.offer.recipe) && (c.offer.inner || c.offer.quality == 0)) // 겉이 멀쩡해도 속은 물에 넣어 봐야 앎
        {
            GM.ShowMessage("살펴보니... 겉에는 흔적이 없어요. 속은 물에 넣어 보면 알 수 있어요", 6f);
            return;
        }
        bool weapon = c.offer.recipe.type == ItemType.Weapon;
        int degree = !weapon ? 0 : c.offer.Made ? 1 : c.offer.quality == 0 ? 2 : WeaponMarks.Degree(c.offer.markSeed);
        string how = degree == 0 ? "살펴보니" : degree == 1 ? "자세히 보니" : "돋보기로 보니";
        GM.ShowMessage($"{how}... {(c.offer.quality == 0 && !c.offer.Made ? "특별한 흔적은 없어요. " : "")}{RevealQuality(c)}", 7f);
    }

    // 무기의 앞뒤를 맨눈으로 다 봤지만 아직 모를 때 (흔적이 옅은 것도, 정말 없는 것도 같은 말)
    public void NothingAtAGlance()
    {
        var c = Ready();
        if (c != null && c.offer != null && c.offer.qualityHidden) GM.ShowMessage("얼른 봐서는 특별한 흔적이 안 보여요. 가까이 보거나 돋보기를 대 보세요", 6f);
    }

    // 물에 넣어 보기: 달걀·후추의 속까지 확실히 앎. 대신 시간이 걸림 (모습은 WaterTest)
    public bool CanWaterTest(Customer c) => c != null && c.role == CustomerRole.Seller && c.offer != null && c.offer.qualityHidden && GoodsQuality.InWater(c.offer.recipe);
    public void WaterDone(Item item)
    {
        var c = Ready();
        if (!CanWaterTest(c) || c.offer != item) return;
        bool inner = item.inner;
        item.inner = true; // 근거를 물에서 봤으니 물 이야기로 알려 줌. 겉의 흔적(모델)은 그대로 두려고 되돌림
        string text = RevealQuality(c);
        item.inner = inner;
        GM.ShowMessage(text, 7f);
    }

    // 값 부르기: 사고팔 때 모두 내가 값을 불러 봄 (구매 손님에게 팔 물건이 있을 때 · 파는 손님 · 전당 손님)
    public bool CanAsk(Customer c) => c != null && (((c.role == CustomerRole.Seller || c.role == CustomerRole.Pawn) && c.offer != null) || (c.role == CustomerRole.Buyer && c.Accepts(SaleItem(c))));
    public Item OfferItem(Customer c) => c == null ? null : c.role == CustomerRole.Buyer ? SaleItem(c) : c.offer;
    public int CurrentOffer(Customer c) => CanAsk(c) ? c.CurrentPrice(OfferItem(c)) : 0;
    // 값 한 칸 (시세의 10%, 최소 1 G)
    public int HaggleStep(Customer c) { var i = OfferItem(c); return i == null ? 1 : Mathf.Max(1, Mathf.RoundToInt(i.ShownPrice * 0.1f)); }

    public void AskPrice(int price)
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (c != null && Waiting(c)) return;
        if (!CanAsk(c)) { gm.ShowMessage("손님이 원하는 물건이 가판대·인벤토리에 없어요"); return; }
        var item = OfferItem(c);
        switch (c.TryOffer(item, Mathf.Max(1, price), out string say))
        {
            case Customer.OfferResult.Accept:
                c.SayNow(say);
                Interact(); // 정해진 값으로 거래 (왕족은 올려 부르면 사례 없음)
                break;
            case Customer.OfferResult.Counter:
                c.SayNow(say);
                gm.ShowMessage($"손님이 {Money.Say(c.CurrentPrice(item))}를 불렀어요", 2.5f);
                break;
            case Customer.OfferResult.Refuse:
                c.SayNow(say);
                break;
            case Customer.OfferResult.WalkOff:
                Reputation.Add(Reputation.Kind.Trust, -2, "손님이 화가 나서 떠났어요");
                Characters.Change(c, -8, "화가 나서 떠났어요");
                gm.ShowMessage($"{Josa.I(c.displayName)} 화가 나서 떠났어요!");
                FirstDaysGuide.React(true, "앗, 손님이 가 버렸어요... 너무 세게 부르셨나 봐요.");
                c.SayNow(say);
                CM.Finish("흥, 장사 그렇게 하는 거 아니에요!", Face.Angry);
                break;
        }
    }

    // "그럼 됐어요": 돌아서는 척 (Customer.Push). 붙잡으면 새 값을 부르고, 안 붙잡으면 돌려보낸 것과 같음
    public bool CanPush(Customer c) => CanAsk(c) && c.CanPush && c.asking == null;
    public void PushAway()
    {
        var c = Ready();
        if (!TradePanel.IsOpen || !CanPush(c)) return;
        var item = OfferItem(c);
        bool stays = c.Push(item, out string say);
        c.SayNow(say);
        if (stays) { GM.ShowMessage($"손님이 붙잡았어요! {Money.Say(c.CurrentPrice(item))}래요", 3f); return; }
        AltInteract();
        GM.ShowMessage($"{Josa.I(c.displayName)} 붙잡지 않고 그냥 갔어요", 4f);
    }

    public override void AltInteract()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;

        if (c == null) return; // 손님이 없을 때 도매 처분은 WholesaleItem (거래 패널에서 물건을 고름)

        switch (c.role)
        {
            case CustomerRole.Redeem:
                gm.ShowMessage("맡은 물건은 돌려줘야 해요");
                return;

            case CustomerRole.Guard:
                int cost = BribeCost;
                if (gm.gold < cost) { gm.ShowMessage("뇌물 줄 돈이 부족해요"); return; }
                gm.gold -= cost;
                if (Characters.BribeAlwaysWorks(gm) || Random.value < bribeSuccess) // 레이븐 효과
                {
                    gm.fakes.report = 0; // 신고도 없던 일로
                    Reputation.Add(Reputation.Kind.Shady, 3, "경비병을 매수했어요");
                    c.Say("흠흠, 오늘은 이상 없는 걸로 하지");
                    CM.Finish("수고하시오");
                }
                else
                {
                    Reputation.Add(Reputation.Kind.Trust, -5, "뇌물이 들켰어요");
                    c.Say("감히 경비병을 매수하려 들어?!");
                    Inspect(c, 2);
                }
                return;

            case CustomerRole.Claim:
                FakeSale.Deny(c, gm);
                return;

            case CustomerRole.Collector:
                CM.Finish("그럼 다음 토요일에 또 올게요");
                return;

            case CustomerRole.Beggar:
                Reputation.Add(Reputation.Kind.Trust, -1, "거지를 쫓아냈어요");
                gm.ShowMessage($"{Josa.Eul(c.displayName)} 쫓아냈어요");
                CM.Finish("흑흑...", Face.Sad);
                return;

            default:
                if (c.traded > 0) { gm.ShowMessage($"{Josa.Gwa(c.displayName)} 거래를 마쳤어요"); CM.Finish("거래 고마워요!", Face.Happy); return; } // 하나라도 샀으면 섭섭해하지 않음
                gm.ShowMessage($"{Josa.Eul(c.displayName)} 돌려보냈어요");
                if (c.pickup) Reputation.Add(Reputation.Kind.Trust, -OrderFailTrust, c.order.noble ? "부탁받은 물건을 구하지 못했어요" : "주문한 무기를 준비하지 못했어요");
                Characters.Change(c, -2, "돌려보냈어요");
                CM.Finish(Rumors.Refused(c) ?? (c.role == CustomerRole.Order && c.order.noble ? "알겠소. 다른 데서 알아보지" : c.pickup && c.order.noble ? "믿고 기다렸는데... 실망이오" : c.role == CustomerRole.Buyer ? "아쉽네요..." : "쳇, 다른 데 가야지"), Face.Sad);
                return;
        }
    }

    // 손님이 없을 때: 고른 물건을 도매상에 헐값 처분 (거래 패널의 '도매 처분' → 인벤토리에서 고르기)
    public void WholesaleItem(Item item)
    {
        var gm = GM;
        if (!TradePanel.IsOpen || Ready() != null || item == null || !gm.Owns(item)) return;
        if (FirstDaysGuide.Reserved(item)) { gm.ShowMessage(FirstDaysGuide.ReservedText); return; }
        int price = Wholesale(item);
        gm.RemoveItem(item);
        gm.gold += price;
        gm.RecordSale(price, item.cost);
        string profit = gm.RecordDeal(item, price);
        gm.ShowMessage(item.fake ? $"도매상: 이건 가짜네요. 은화 1개밖에 못 드려요" : $"{item.Name} 도매 처분 +{Money.T(price)}{profit}", 3.5f);
    }

    // 유통 금지 물건 벌금: 기본 벌금과 물건 시세의 60% 중 큰 쪽 (비싼 물건일수록 걸리면 크게 잃음)
    // 장물 벌금: 장물로 확인된 것을 갖고 있었으면 시세만큼, 모르고 산 것이면 가볍게
    int StolenFine(Item it) => it.KnownStolen ? Mathf.Max(finePerStolen, Mathf.RoundToInt(it.SellPrice * StolenFineRate))
                                              : Mathf.Max(UnknownFineMin, Mathf.RoundToInt(it.SellPrice * UnknownFineRate));
    int ContrabandFine(Item it) => Mathf.Max(finePerContraband, Mathf.RoundToInt(it.SellPrice * 0.6f));

    // 경비병 검사 (fineMul배: 뇌물이 들키면 2배)
    // - 장물: 인벤토리·가판대·진열대에서 압수 + 벌금 (StolenFine). 모르고 산 장물도 걸리지만 벌금이 가벼움
    //   JailAt개 이상이면 벌금 대신 감옥 JailDays일. 벌금 낼 돈이 모자라면 빚으로
    // - 유통 금지 물건: 가방·진열대에서 압수 + 큰 벌금. 모자란 돈은 빚으로 (다음 정산에 들어감)
    const string BribeWarning = "오늘은 그냥 가지만, 또 그러면 가만두지 않겠소!";
    void Inspect(Customer c, int fineMul)
    {
        var gm = GM;
        bool caught = fineMul > 1; // 뇌물을 주려다 들킨 뒤의 검사
        // 레이븐 효과: 검사 전에 장물·금지 물건을 숨겨 줌 (7일에 한 번)
        int report = gm.fakes.report; gm.fakes.report = 0; // 가품을 팔았다는 신고
        bool hasBad = report > 0 || gm.AnyOwned(i => i.stolen || i.Contraband) || DisplayStand.All.Exists(s => s.item != null && (s.item.stolen || s.item.Contraband) && !s.reserved);
        if (hasBad && Characters.RavenHides(gm))
        {
            gm.ShowMessage("레이븐이 미리 물건을 숨겨 줬어요", 4f);
            if (!caught) c.Say("이상 없군. 수고하시오");
            CM.Finish(caught ? BribeWarning : "협조 고맙소");
            return;
        }
        int stolen = 0, known = 0, stolenFine = 0, banned = 0, bannedFine = 0;
        foreach (var it in gm.AllOwned(i => i.stolen || i.Contraband))
        {
            if (it.Contraband) { banned++; bannedFine += ContrabandFine(it); } else { stolen++; if (it.KnownStolen) known++; stolenFine += StolenFine(it); }
            gm.RemoveItem(it);
        }
        foreach (var s in DisplayStand.All)
        {
            if (s.item == null || s.reserved) continue;
            if (s.item.Contraband) { banned++; bannedFine += ContrabandFine(s.item); s.Clear(); }
            else if (s.item.stolen) { stolen++; if (s.item.KnownStolen) known++; stolenFine += StolenFine(s.item); s.Clear(); }
        }

        if (stolen == 0 && banned == 0 && report == 0)
        {
            if (caught) { CM.Finish(BribeWarning); return; } // 뇌물을 들켰으면 물건이 깨끗해도 칭찬은 없음
            Reputation.Add(Reputation.Kind.Trust, 1, "경비병 검사에서 이상 없었어요");
            c.Say("이상 없군. 수고하시오");
            CM.Finish("협조 고맙소");
            return;
        }

        if (stolen > 0) Reputation.Add(Reputation.Kind.Trust, -StolenTrust * known - StolenTrustUnknown * (stolen - known), $"장물 {stolen}개가 적발됐어요");
        if (banned > 0)
        {
            Reputation.Add(Reputation.Kind.Trust, -8 * banned, $"유통 금지 물건 {banned}개가 적발됐어요");
            Reputation.Add(Reputation.Kind.Shady, 2 * banned, "유통 금지 물건을 다뤘어요");
        }
        if (known >= JailAt || stolen >= JailAtUnknown)
        {
            gm.stats.jailed++;
            CM.Finish("경비대로 갑시다. 감옥에서 반성하시오!");
            gm.GoToJail(JailDays, $"장물이 {stolen}개나 나왔어요. 모두 압수당했어요.");
            return;
        }
        var parts = new System.Collections.Generic.List<string>();
        void Fine(string what, int fine) // 모자란 돈은 빚 (다음 정산에 들어감)
        {
            int paid = Mathf.Min(gm.gold, fine);
            gm.gold -= paid;
            gm.debt += fine - paid;
            parts.Add(fine > paid ? $"{what}, 벌금 {Money.T(fine)} (-{Money.T(paid)}, 빚 +{Money.T(fine - paid)})" : $"{what}, 벌금 -{Money.T(fine)}");
        }
        if (stolen > 0) Fine($"장물 {stolen}개 압수", stolenFine * fineMul);
        if (banned > 0) Fine($"유통 금지 물건 {banned}개 압수", bannedFine * fineMul);
        if (report > 0)
        {
            Reputation.Add(Reputation.Kind.Trust, -FakeSale.ReportTrust, "가품을 판 것이 드러났어요");
            Fine("가품 판매", report * fineMul);
        }
        gm.ShowMessage(string.Join(" / ", parts) + "!");
        CM.Finish(banned > 0 ? "유통 금지 물건이라니, 다음엔 가게 문을 닫게 될 거요!" : "다음엔 조심하시오!");
    }
}
