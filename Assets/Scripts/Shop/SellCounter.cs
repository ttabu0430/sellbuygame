using UnityEngine;

// 카운터: E로 가게를 열면 TradePanel 버튼으로 거래. 버튼은 아래 함수를 부름
//  - Interact(거래한다): 판매 손님 구매 / 구매 손님에게 판매 / 전당 빌려주기·돌려주기 / 경비병 검사 / 거지 돈 주기
//  - Haggle(흥정): 판매·전당 손님은 깎기, 구매 손님은 올리기
//  - AltInteract(거절): 거절·돌려보내기 / 경비병 뇌물 / 거지 쫓아내기
//  - 손님이 없을 때: 고른 물건을 도매상에 헐값(시세 50%) 처분 (WholesaleItem)
public class SellCounter : Interactable
{
    public float wholesaleRate = 0.5f;
    public int finePerStolen = 15;   // 장물 1개당 벌금
    public int finePerContraband = 100; // 유통 금지 물건 1개당 최소 벌금 (시세의 60%가 더 크면 그만큼. 못 내면 빚)
    public int bribe = 30;           // 경비병 뇌물
    [Range(0, 1)] public float bribeSuccess = 0.6f;
    public const float RoyalBonus = 1.5f; // 왕족에게 흥정 없이 팔면 받는 사례 (물건 기본 시세의 배수)
    public const int RoyalBonusMax = 50;  // 사례금 최대 (초반 돈이 운에 너무 좌우되지 않게)
    public const int HonestPerDay = 2;    // "정직한 값" 신뢰는 하루에 이만큼만 오름
    public const int OrderFailTrust = 2;  // 주문한 책을 못 주면 깎이는 신뢰
    int honestDay, honestCount;

    GameManager GM => GameManager.Instance;
    CustomerManager CM => CustomerManager.Instance;

    // 카운터 앞에 도착한 손님 (걸어오는 중이면 null)
    public Customer Ready()
    {
        var c = CM != null ? CM.Current : null;
        return c != null && c.Arrived ? c : null;
    }

    // 구매 손님에게 팔 물건: 진열품 손님이면 진열대 물건, 손님에게 끌어다 놓은 물건이 있으면 그것,
    // 아니면 손님이 원하는 물건(초록 테두리) 중 가장 비싸게 쳐 주는 것 (같으면 가판대 것 먼저)
    Item dropped;
    public Item SaleItem(Customer c)
    {
        if (c == null) return null;
        if (c.display != null) return c.display.item;
        if (dropped != null) return dropped;
        Item best = null;
        foreach (var list in c.preferBag ? new[] { GM.bag, GM.shelf } : new[] { GM.shelf, GM.bag })
        {
            foreach (var it in list)
                if (c.Accepts(it) && !FirstDaysGuide.Reserved(it) && (best == null || c.PayFor(it) > c.PayFor(best))) best = it;
            if (best != null && c.preferBag) break; // 인벤토리에 살 게 있으면 가판대는 안 봄
        }
        return best;
    }

    // 물건을 손님에게 끌어다 놓음: 그 물건으로 판매 (거래한다와 같음)
    public void SellDropped(Item item)
    {
        dropped = item;
        try { Interact(); } finally { dropped = null; }
    }

    public int Wholesale(Item item) => item.fake ? 1 : Mathf.Max(1, Mathf.RoundToInt(item.SellPrice * wholesaleRate));

    // 영업 중이 아닐 때는 E로 가게를 엶. 영업 중 거래는 TradePanel의 버튼으로 함
    public override string GetPrompt() => GM.night ? "카운터 (밤에는 영업하지 않아요)" : "[E] 가게 열기 (영업 시작)";

    // 손님 설명 (거래 패널에 표시)
    public string Describe(Customer c)
    {
        var held = SaleItem(c);
        switch (c.role)
        {
            case CustomerRole.Seller:
                return $"{c.offer.Name}을(를) 팔러 왔어요\n부르는 값: {c.askPrice} G (시세 {c.offer.SellPrice} G)";
            case CustomerRole.Buyer:
                if (c.display != null)
                    return $"진열대의 {c.display.item.Name}을(를) 보고 왔어요\n{c.PayFor(c.display.item)} G에 사겠대요 (시세의 {Mathf.RoundToInt(c.priceFactor * 100)}%)";
                return $"{c.wantText}을(를) 구해요 (시세의 {Mathf.RoundToInt(c.priceFactor * 100)}%)\n"
                     + (c.Accepts(held) ? $"팔 물건: {held.Name} ({(GM.shelf.Contains(held) ? "가판대" : "인벤토리")}) · {c.PayFor(held)} G에 사겠대요"
                                        : "원하는 물건이 가판대·인벤토리에 없어요");
            case CustomerRole.Pawn:
                return $"{c.offer.Name}(시세 {c.offer.SellPrice} G)을(를) 맡기고\n{c.askPrice} G를 빌리고 싶대요 (갚을 돈 {Mathf.RoundToInt(c.askPrice * (1 + CustomerManager.PawnInterest))} G)";
            case CustomerRole.Redeem:
                return $"맡긴 {c.ticket.item.Name}을(를) 찾으러 왔어요\n{c.ticket.repay} G를 갚겠대요";
            case CustomerRole.Guard:
                return "장물 검사를 나왔어요\n인벤토리의 장물은 압수되고 벌금을 내요";
            case CustomerRole.Beggar:
                return $"구걸 중이에요\n{c.beggarAsk} G만 달래요";
            case CustomerRole.Rumor:
                return c.rumorText;
            case CustomerRole.Order:
            {
                var r = GM.books.Find(b => b.name == c.order.book);
                int pay = r != null ? Mathf.RoundToInt(r.sellPrice * c.order.priceFactor) : 0;
                return $"{c.order.book}을(를) 미리 주문하고 싶대요\n{c.order.dueDay - GM.day}일 뒤에 {pay} G(시세의 {Mathf.RoundToInt(c.order.priceFactor * 100)}%)에 사 간대요. 그날 없으면 신뢰 -{OrderFailTrust}";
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
            case CustomerRole.Seller: return $"거래한다 (구매 -{c.askPrice} G)";
            case CustomerRole.Buyer:
                if (c.display != null) return $"거래한다 (진열품 판매 +{c.PayFor(c.display.item)} G)";
                return c.Accepts(held) ? $"거래한다 ({held.Name} 판매 +{c.PayFor(held)} G)" : "거래한다 (원하는 물건이 없어요)";
            case CustomerRole.Pawn:   return $"거래한다 (빌려주기 -{c.askPrice} G)";
            case CustomerRole.Redeem: return $"거래한다 (돌려주기 +{c.ticket.repay} G)";
            case CustomerRole.Guard:  return "검사 받기";
            case CustomerRole.Beggar: return $"돈 주기 (-{c.beggarAsk} G)";
            case CustomerRole.Rumor:  return "이야기 듣기";
            case CustomerRole.Order:  return "주문 받기";
        }
        return "거래한다";
    }

    // 거절 버튼 글씨 (null이면 거절 불가)
    public string RefuseLabel(Customer c)
    {
        switch (c.role)
        {
            case CustomerRole.Redeem: return null;
            case CustomerRole.Guard:  return $"뇌물 주기 (-{bribe} G)";
            case CustomerRole.Beggar: return "쫓아내기";
            case CustomerRole.Rumor:  return "돌려보내기";
            case CustomerRole.Buyer:  return "돌려보내기";
            default:                  return "거절";
        }
    }

    public override void Interact()
    {
        if (!TradePanel.IsOpen)
        {
            if (GM.night) GM.ShowMessage("밤에는 영업하지 않아요. 내일 아침에 여세요");
            else TradePanel.Instance.Open();
            return;
        }
        var c = Ready();
        if (c == null) return;
        var gm = GM;

        switch (c.role)
        {
            case CustomerRole.Seller:
            {
                bool isMaterial = c.offer.recipe.type == ItemType.Material;
                if (!isMaterial && !gm.CanStock(c.offer.recipe)) { gm.ShowMessage($"가판대와 인벤토리에 {c.offer.recipe.Size.x}×{c.offer.recipe.Size.y}칸 자리가 없어요"); return; }
                if (gm.gold < c.askPrice) { gm.ShowMessage("골드가 부족해요"); return; }
                gm.gold -= c.askPrice;
                c.offer.cost = c.askPrice; // 팔 때 남긴 돈 계산용
                gm.RecordBuy(isMaterial); // 재료는 따로 셈
                if (c.offer.stolen) Reputation.Add(Reputation.Kind.Shady, 3, "도적에게 장물을 샀어요");
                Characters.Change(c, 5, "물건을 사 줬어요");
                if (isMaterial) gm.AddStock(c.offer.recipe.name, c.offer.count); // 재료는 재료 창고로
                else gm.AddToShelf(c.offer); // 산 물건은 가게 재고(가판대)로 (꽉 차면 인벤토리)
                gm.ShowMessage($"{c.offer.Name} 구매! -{c.askPrice} G");
                int worth = c.offer.SellPrice; // 조수의 한마디: 시세보다 싸게·비싸게 샀는가
                if (c.askPrice <= worth * 0.6f) FirstDaysGuide.React(false, "싸게 잘 사셨어요!", "와, 그 값이면 거저예요!");
                else if (c.askPrice >= worth) FirstDaysGuide.React(false, "음... 조금 비싸게 사신 것 같아요.", "시세보다 비싸게 사셨어요. 흥정도 해 보세요!");
                gm.stats.trades++;
                gm.stats.counterBought++;
                CM.Finish("거래 고마워요!");
                break;
            }

            case CustomerRole.Buyer:
            {
                var held = SaleItem(c);
                if (FirstDaysGuide.Reserved(dropped)) { gm.ShowMessage(FirstDaysGuide.ReservedText); return; }
                if (!c.Accepts(held)) { gm.ShowMessage($"손님은 {c.wantText}을(를) 원해요"); return; }
                if (held.fake)
                {
                    Reputation.Add(Reputation.Kind.Trust, -5, "가짜를 팔려다 들켰어요");
                    Characters.Change(c, -5, "가짜를 팔려고 했어요");
                    gm.ShowMessage("가짜를 팔려다 들켰어요");
                    c.Say("이거 가짜잖아요!");
                    CM.Finish("가짜를 팔려고 하다니!");
                    return;
                }
                int pay = c.PayFor(held);
                gm.stats.counterSold++;
                if (held.recipe.type == ItemType.Weapon && held.level > 0 && !gm.stats.soldEnhanced) // 처음 강화 무기를 팔 때: 조수가 등급 높은 물건을 설명
                    FirstDaysGuide.Say($"이건 등급이 높은 아이템이에요! (+{held.level} 강화)\n그냥 {held.recipe.name}보다 더 높은 가격에 팔 수 있어요.\n작업대에서 만들고 모루에서 강화해야 생기는 물건이에요."); // 한 쪽으로
                if (held.recipe.type == ItemType.Weapon) { gm.dayWeaponSold++; if (held.level > 0) gm.stats.soldEnhanced = true; }
                bool knightHint = gm.day == 1 && c.typeName == "기사" && held.recipe.type == ItemType.Weapon && held.level == 0; // 첫날 기사: 강화를 배울 이유
                RepForSale(c, held, pay);
                if (c.display != null) { c.display.Clear(); c.display = null; } // 진열대에서 팔림
                else gm.RemoveItem(held); // 가판대나 인벤토리에서 빠짐
                if (c.royal && !c.haggled)
                {
                    int bonus = Mathf.RoundToInt(Mathf.Min(RoyalBonusMax, held.recipe.sellPrice * RoyalBonus) * Characters.RoyalBonusMul(gm)); // 기본 시세 기준 (강화한 무기로 크게 받지 못하게) · 왕녀 효과
                    gm.gold += pay + bonus;
                    gm.RecordSale(pay + bonus); // 세금 매기는 가게 매출
                    c.Say("사실 나는 이 나라의 왕족이오. 정직한 상인에게 사례를!");
                    gm.ShowMessage($"{held.Name} 판매 + 왕족의 사례! +{pay + bonus} G{gm.RecordDeal(held, pay + bonus)}", 4f);
                    CM.Finish("이 가게는 기억해 두겠소");
                }
                else
                {
                    gm.gold += pay;
                    gm.RecordSale(pay);
                    gm.ShowMessage($"{held.Name} 판매! +{pay} G{gm.RecordDeal(held, pay)}", 3.5f);
                    if (knightHint) c.Say("강화한 검이었으면 두 배는 쳐 줬을 텐데...");
                    // 조수의 한마디: 시세보다 비싸게·싸게 팔았는가
                    if (pay >= held.SellPrice * 1.25f)
                    {
                        if (c.haggled) FirstDaysGuide.React(false, "와, 사장님 흥정 잘하시네요!", "그 값에 팔다니, 대단해요!", "드워프님보다 장사 잘하시는데요?");
                        else FirstDaysGuide.React(false, "손님이 후하게 쳐 주셨네요!", "좋은 값에 파셨어요!"); // 흥정 없이 손님이 원래 비싸게 쳐 준 것
                    }
                    else if (pay < held.SellPrice * 0.9f) FirstDaysGuide.React(false, "조금 싸게 파신 것 같지만... 괜찮아요!", "다음엔 흥정을 더 해 봐요!");
                    if (c.pickup) Reputation.Add(Reputation.Kind.Trust, 1, "마법북 주문을 지켰어요");
                    CM.Finish(knightHint ? "다음엔 강화한 걸로 부탁하오" : "좋은 물건이네요!");
                }
                break;
            }

            case CustomerRole.Pawn:
                if (gm.gold < c.askPrice) { gm.ShowMessage("골드가 부족해요"); return; }
                gm.gold -= c.askPrice;
                var t = CM.AcceptPawn(c);
                if (gm.tutorialStep == FirstDaysGuide.PawnStep)
                {
                    t.willReturn = true; // 튜토리얼 전당 손님은 꼭 찾으러 옴
                    FirstDaysGuide.Say("잘하셨어요! 며칠 뒤에 손님이 이자를 붙여 갚고\n물건을 찾아갈 거예요.", "약속한 날까지 안 오면, 맡긴 물건은 가게 것이 돼요.");
                }
                gm.stats.pawned = true;
                Reputation.Add(Reputation.Kind.Trust, 1, "전당 손님에게 돈을 빌려줬어요");
                gm.ShowMessage($"{c.offer.Name}을(를) 맡고 {c.askPrice} G 빌려줬어요 ({t.dueIn}일 뒤 {t.repay} G에 찾으러 오기로 했어요)");
                CM.Finish("꼭 찾으러 올게요!");
                break;

            case CustomerRole.Redeem:
                gm.gold += c.ticket.repay;
                gm.RecordSale(c.ticket.repay - c.ticket.loan); // 전당 이자만 매출
                CM.tickets.Remove(c.ticket);
                Reputation.Add(Reputation.Kind.Trust, 1, "맡은 물건을 약속대로 돌려줬어요");
                gm.ShowMessage($"{c.ticket.item.Name}을(를) 돌려주고 {c.ticket.repay} G 받았어요");
                CM.Finish("덕분에 살았어요, 고마워요!");
                break;

            case CustomerRole.Guard:
                Inspect(c, 1);
                break;

            case CustomerRole.Beggar:
                if (gm.gold < c.beggarAsk) { gm.ShowMessage("골드가 부족해요"); return; }
                gm.gold -= c.beggarAsk;
                Reputation.Add(Reputation.Kind.Trust, 1, "거지를 도왔어요");
                // 가끔 주워 온 재료로 보답
                if (Random.value < 0.15f)
                {
                    gm.AddStock("나무", 2);
                    c.Say("고맙습니다! 주워 온 나무라도 받아 주세요"); gm.ShowMessage("나무 +2");
                }
                else
                    c.Say("복 받으실 거예요...");
                CM.Finish("고맙습니다!");
                break;

            case CustomerRole.Order:
                CM.AcceptOrder(c);
                gm.ShowMessage($"{c.order.book} 주문을 받았어요. {c.order.dueDay - gm.day}일 뒤에 찾으러 와요 (오른쪽 위 목록)", 3.5f);
                CM.Finish("그럼 그날 뵙죠!");
                break;

            case CustomerRole.Rumor:
                gm.Learn(c.rumorPlace);
                gm.ShowMessage($"{c.rumorPlace}의 존재를 알게 됐어요. 이제 뒷문에서 갈 수 있어요");
                CM.Finish("그럼 행운을 빌지");
                break;
        }
    }

    // 손님에게 물건을 팔 때 평판
    // 신뢰: 흥정·값 부르기로 시세의 150% 이상 받으면 바가지 -3 (손님이 먼저 부른 값·예약 주문 값이면 변화 없음), 150% 미만이면 +1 (하루 HonestPerDay번까지). 왕족에게 정직하게 팔면 +5
    // 명성: 손님 종류 (용사 +4, 수집가 +3, 귀족 +2, 기사·마법사 +1), 왕족 +5
    // 뒷골목: 장물을 팔면 +2
    void RepForSale(Customer c, Item item, int pay)
    {
        float factor = item.SellPrice > 0 ? pay / (float)item.SellPrice : 1f;
        if (c.royal && !c.haggled)
        {
            Reputation.Add(Reputation.Kind.Trust, 5, "변장한 왕족에게 정직하게 팔았어요");
            Reputation.Add(Reputation.Kind.Fame, 5, "왕족이 가게를 기억해요");
        }
        else if (factor >= 1.5f && c.haggled && !c.pickup) Reputation.Add(Reputation.Kind.Trust, -3, $"바가지를 씌웠어요 (시세의 {Mathf.RoundToInt(factor * 100)}%)");
        else if (factor < 1.5f) // 시세의 150% 미만 (손님이 먼저 150% 이상 쳐 준 값·예약 주문 값은 신뢰 변화 없음)
        {
            var gm = GameManager.Instance;
            if (honestDay != gm.day) { honestDay = gm.day; honestCount = 0; }
            if (honestCount++ < HonestPerDay) Reputation.Add(Reputation.Kind.Trust, 1, "정직한 값에 팔았어요");
        }

        int fame = c.typeName switch { "용사" => 4, "수집가" => 3, "귀족" => 2, "기사" => 1, "마법사" => 1, _ => 0 };
        if (fame > 0) Reputation.Add(Reputation.Kind.Fame, fame, $"{c.typeName}에게 물건을 팔았어요");
        if (item.stolen) Reputation.Add(Reputation.Kind.Shady, 2, "장물을 팔았어요");

        // 인물 호감도
        Characters.Change(c, 5, "거래했어요");
        if (factor >= 1.5f) Characters.Change(c, -5, "바가지를 씌웠어요");
        else if (factor <= 1.2f) Characters.Change(c, 3, "정직한 값이었어요");

        // 엔딩 판정 기록
        var s = GM.stats;
        if (c.royal && !c.haggled) s.royalHonest++;
        if (c.typeName == "용사") s.heroSales++;
        else if (c.typeName == "수집가") s.collectorSales++;
        else if (c.typeName == "귀족") s.nobleSales++;
        if (item.recipe.type == ItemType.Weapon && item.level >= 5) s.soldPlus5++;
        if (item.Contraband) s.contrabandSold++;
    }

    // 도적 고발: 조수가 경비대를 불러 와 장물을 팔러 온 도적을 넘김
    // 포상금 + 신뢰 오름, 뒷골목 평판 내려감. 도적들은 배신을 기억함 (뒷골목 평판이 60 이상이면 가게에 불을 지름 → 엔딩)
    public int reportReward = 10;
    public bool CanReport(Customer c) => c != null && c.role == CustomerRole.Seller && c.typeName == "도적";

    public void Report()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (!CanReport(c)) return;
        gm.gold += reportReward;
        gm.stats.betrayedThieves = true;
        Characters.Betrayed(c); // 레이븐이면 다시 오지 않음
        Reputation.Add(Reputation.Kind.Trust, 3, "도적을 경비대에 고발했어요");
        Reputation.Add(Reputation.Kind.Shady, -5, "도적들이 등을 돌렸어요");
        gm.ShowMessage($"{FirstDaysGuide.AssistantName}가 몰래 경비대를 불러 왔어요. {c.displayName}을(를) 넘겼어요. 포상금 +{reportReward} G");
        CM.Finish("두고 보자... 이 일은 잊지 않겠어");
    }

    // 조수에게 물어보기: 손님이 팔거나 맡기려는 물건이 가짜인지 조수가 봐 줌 (하루 AskPerDay번)
    // 말로만 알려 줌: 이름에 [진품]·[가짜]가 붙는 건 길드 감정사에게 감정받아야 함. 손님 한 명당 한 번
    public const int AskPerDay = 2;
    int askDay, askCount;
    public int AsksLeft { get { var gm = GM; if (askDay != gm.day) { askDay = gm.day; askCount = 0; } return AskPerDay - askCount; } }
    public bool CanAskAssistant(Customer c) => c != null && (c.role == CustomerRole.Seller || c.role == CustomerRole.Pawn) && c.offer != null && !c.askedAssistant && GuildAppraiser.CanCheck(c.offer);

    public void AskAssistant()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (!CanAskAssistant(c)) return;
        string who = FirstDaysGuide.AssistantName;
        if (AsksLeft <= 0) { gm.ShowMessage($"{who}: 오늘은 너무 많이 봤어요... 눈이 아파요. 내일 다시 물어봐 주세요"); return; }
        askCount++;
        c.askedAssistant = true; // 이름에 [진품]·[가짜]는 안 붙음 (그건 길드 감정)
        gm.ShowMessage(c.offer.fake ? $"{who}: (속닥) 사장님, 이건 가짜예요!" : $"{who}: (속닥) 진짜예요. 믿어도 돼요", 4f);
    }

    // 구매 손님에게 내가 값을 불러서 팔기. 받아들이면 바로 그 값에 팔림
    public bool CanAsk(Customer c) => c != null && c.role == CustomerRole.Buyer && c.Accepts(SaleItem(c));
    public int CurrentOffer(Customer c) => CanAsk(c) ? c.PayFor(SaleItem(c)) : 0;

    public void AskPrice(int price)
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        var gm = GM;
        if (!CanAsk(c)) { gm.ShowMessage("손님이 원하는 물건이 가판대·인벤토리에 없어요"); return; }
        price = Mathf.Max(1, price);
        if (!c.HaggleLeft && price > c.PayFor(SaleItem(c))) { c.Say("이제 값 얘기는 그만해요. 그 값에 살 거면 사고요"); return; } // 흥정 기회를 다 썼으면 더 올려 부를 수 없음
        var item = SaleItem(c);

        if (c.TryAsk(item, price, out bool walkedOff))
        {
            c.Say($"{price} G라... 좋아요, 사죠");
            Interact(); // 정해진 값으로 판매 (왕족은 올려 부르면 사례 없음)
        }
        else if (walkedOff)
        {
            Reputation.Add(Reputation.Kind.Trust, -2, "바가지에 손님이 화가 나서 떠났어요");
            Characters.Change(c, -8, "바가지에 화가 나서 떠났어요");
            c.Say($"{price} G? 바가지도 정도가 있지!");
            FirstDaysGuide.React(true, "앗, 손님이 가 버렸어요... 너무 세게 부르셨나 봐요.");
            CM.Finish("이런 가게엔 다시 안 와요!");
        }
        else c.Say($"{price} G는 너무 비싸요. 좀 더 낮춰 봐요");
    }

    public override void Haggle()
    {
        if (!TradePanel.IsOpen) return;
        var c = Ready();
        if (c == null) return;
        var gm = GM;
        if (!c.CanHaggle) { gm.ShowMessage("흥정할 수 있는 손님이 아니에요"); return; }
        if (!c.HaggleLeft) { c.Say("이제 값 얘기는 그만해요"); return; }

        var stake = c.role == CustomerRole.Buyer ? SaleItem(c) : c.offer; // 흥정하는 물건 (비쌀수록 손님이 예민함)
        if (c.TryHaggle(stake != null ? stake.SellPrice : 0, out bool walkedOff, out string say))
        {
            string price = c.role == CustomerRole.Buyer
                ? (c.Accepts(SaleItem(c)) ? $"{c.PayFor(SaleItem(c))} G" : $"시세의 {Mathf.RoundToInt(c.priceFactor * 100)}%")
                : $"{c.askPrice} G";
            c.Say(say);
            gm.ShowMessage($"흥정: {price}", 2.5f);
        }
        else if (walkedOff)
        {
            Reputation.Add(Reputation.Kind.Trust, -2, "손님이 화가 나서 떠났어요");
            Characters.Change(c, -8, "화가 나서 떠났어요");
            gm.ShowMessage($"{c.displayName}이(가) 화가 나서 떠났어요!");
            FirstDaysGuide.React(true, "앗, 손님이 가 버렸어요... 너무 세게 미셨나 봐요.");
            c.Say(say); // 떠나면서 한 말 (첫 흥정에 떠날 땐 "흥정이요? 됐어요...")
            CM.Finish("흥, 장사 그렇게 하는 거 아니에요!");
        }
        else c.Say(say);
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
                if (gm.gold < bribe) { gm.ShowMessage("뇌물 줄 골드가 부족해요"); return; }
                gm.gold -= bribe;
                if (Characters.BribeAlwaysWorks(gm) || Random.value < bribeSuccess) // 레이븐 효과
                {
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

            case CustomerRole.Beggar:
                Reputation.Add(Reputation.Kind.Trust, -1, "거지를 쫓아냈어요");
                gm.ShowMessage($"{c.displayName}을(를) 쫓아냈어요");
                CM.Finish("흑흑...");
                return;

            default:
                gm.ShowMessage($"{c.displayName}을(를) 돌려보냈어요");
                if (c.pickup) Reputation.Add(Reputation.Kind.Trust, -OrderFailTrust, "주문한 마법북을 준비하지 못했어요");
                Characters.Change(c, -2, "돌려보냈어요");
                CM.Finish(c.role == CustomerRole.Buyer ? "아쉽네요..." : "쳇, 다른 데 가야지");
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
        gm.RecordSale(price);
        string profit = gm.RecordDeal(item, price);
        gm.ShowMessage(item.fake ? $"도매상: 이건 가짜네요. 1 G밖에 못 드려요" : $"{item.Name} 도매 처분 +{price} G{profit}", 3.5f);
    }

    // 손님이 너무 오래 기다림: 화내며 떠남. 경비병은 바로 검사
    public void TimeOut(Customer c)
    {
        var gm = GM;
        string last = Customer.NagLines(c)[3];
        if (c.role == CustomerRole.Guard)
        {
            c.Say(last);
            Inspect(c, 1);
            return;
        }
        Reputation.Add(Reputation.Kind.Trust, -1, "손님을 너무 오래 기다리게 했어요");
        if (c.pickup) Reputation.Add(Reputation.Kind.Trust, -OrderFailTrust, "주문한 마법북을 준비하지 못했어요");
        Characters.Change(c, -5, "너무 오래 기다렸어요");
        gm.ShowMessage($"{c.displayName}이(가) 기다리다 지쳐 떠났어요");
        CM.Finish(last);
    }

    // 유통 금지 물건 벌금: 기본 벌금과 물건 시세의 60% 중 큰 쪽 (비싼 물건일수록 걸리면 크게 잃음)
    int ContrabandFine(Item it) => Mathf.Max(finePerContraband, Mathf.RoundToInt(it.SellPrice * 0.6f));

    // 경비병 검사 (fineMul배: 뇌물이 들키면 2배)
    // - 장물: 가방에서 압수 + 벌금 (가진 만큼만)
    // - 유통 금지 물건: 가방·진열대에서 압수 + 큰 벌금. 모자란 돈은 빚으로 (월요일 정산에 들어감)
    void Inspect(Customer c, int fineMul)
    {
        var gm = GM;
        // 레이븐 효과: 검사 전에 장물·금지 물건을 숨겨 줌 (7일에 한 번)
        bool hasBad = gm.AnyOwned(i => i.stolen || i.Contraband) || DisplayStand.All.Exists(s => s.item != null && s.item.Contraband && !s.reserved);
        if (hasBad && Characters.RavenHides(gm))
        {
            gm.ShowMessage("레이븐이 미리 물건을 숨겨 줬어요", 4f);
            c.Say("이상 없군. 수고하시오");
            CM.Finish("협조 고맙소");
            return;
        }
        int stolen = 0, banned = 0, bannedFine = 0;
        foreach (var it in gm.AllOwned(i => i.stolen || i.Contraband))
        {
            if (it.Contraband) { banned++; bannedFine += ContrabandFine(it); } else stolen++;
            gm.RemoveItem(it);
        }
        foreach (var s in DisplayStand.All)
            if (s.item != null && s.item.Contraband && !s.reserved) { banned++; bannedFine += ContrabandFine(s.item); s.Clear(); }

        if (stolen == 0 && banned == 0)
        {
            Reputation.Add(Reputation.Kind.Trust, 1, "경비병 검사에서 이상 없었어요");
            c.Say("이상 없군. 수고하시오");
            CM.Finish("협조 고맙소");
            return;
        }

        if (stolen > 0) Reputation.Add(Reputation.Kind.Trust, -3 * stolen, $"장물 {stolen}개가 적발됐어요");
        if (banned > 0) gm.stats.contrabandCaught++;
        if (banned > 0)
        {
            Reputation.Add(Reputation.Kind.Trust, -8 * banned, $"유통 금지 물건 {banned}개가 적발됐어요");
            Reputation.Add(Reputation.Kind.Shady, 2 * banned, "유통 금지 물건을 다뤘어요");
        }
        var parts = new System.Collections.Generic.List<string>();
        if (stolen > 0)
        {
            int fine = Mathf.Min(gm.gold, stolen * finePerStolen * fineMul);
            gm.gold -= fine;
            parts.Add($"장물 {stolen}개 압수, 벌금 -{fine} G");
        }
        if (banned > 0)
        {
            int fine = bannedFine * fineMul;
            int paid = Mathf.Min(gm.gold, fine);
            gm.gold -= paid;
            gm.debt += fine - paid;
            parts.Add(fine > paid ? $"유통 금지 물건 {banned}개 압수, 벌금 {fine} G (-{paid} G, 빚 +{fine - paid} G)"
                                  : $"유통 금지 물건 {banned}개 압수, 벌금 -{fine} G");
        }
        gm.ShowMessage(string.Join(" / ", parts) + "!");
        CM.Finish(banned > 0 ? "유통 금지 물건이라니, 다음엔 가게 문을 닫게 될 거요!" : "다음엔 조심하시오!");
    }
}
