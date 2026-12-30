using UnityEngine;

// 길드의 떠돌이 모험가 3명. 말을 걸 때마다 다음 이야기를 함 (끝까지 가면 처음부터)
// - 궁수 미라: 장사 소문 (실제로 도움이 되는 정보)
// - 늙은 전사 오르반: 세상 이야기 (몬스터·던전)
// - 신참 마법사 티오: 세상 이야기 (마법·다른 마을)
public class GuildWanderer : Interactable
{
    public enum Who { Archer, Warrior, Mage }

    public Who who;
    int next;

    public string NpcName => who switch
    {
        Who.Archer => "궁수 미라",
        Who.Warrior => "늙은 전사 오르반",
        _ => "신참 마법사 티오",
    };

    static readonly string[] Archer =
    {
        "\"그거 알아? 정체를 숨긴 왕족이 소박한 물건을 찾아다닌대. 흥정 안 하고 팔면 크게 사례한다나.\"",
        "\"귀족은 자존심이 세서 흥정을 너무 하면 그냥 나가 버려. 적당히 해.\"",
        "\"경매장엔 매일 귀한 물건 세 점이 나와. 감정가보다 싸게 받으면 남는 장사지.\"",
        "\"임대료는 3주마다 월요일 아침에 걷어 가. 세금은 달마다 마지막 날, 그달 가게에서 번 돈에 따라 붙고.\"",
    };

    static readonly string[] Warrior =
    {
        "\"숲 늑대는 떼로 다니지. 하나 보이면 열은 숨어 있다고 생각해.\"",
        "\"던전 깊은 곳은 공기부터 달라. 숨 쉴 때마다 쇠 맛이 나.\"",
        "\"젊을 땐 용 비늘 하나 얻겠다고 석 달을 헤맸지. 결국 얻은 건 이 무릎 흉터뿐이야.\"",
        "\"바위 골렘은 망치로 상대해. 칼로 치다간 칼이 먼저 부러져.\"",
        "\"요즘 젊은 것들은 칼보다 장비 자랑만 해. 칼은 써 봐야 아는 거야.\"",
    };

    static readonly string[] Mage =
    {
        "\"도시 마법 학회에선 요즘 번개 계열 연구가 한창이래요.\"",
        "\"기본 무기는 일반 상점에서도 살 수 있대요. 금화만 있으면요.\"",
        "\"저 첫 원정에서 슬라임한테 지팡이를 녹였어요... 비밀이에요.\"",
        "\"강화 모루는 마력이 고르게 퍼져야 안 깨진대요. 근데 높은 단계는 결국 운이래요.\"",
        "\"북쪽 마을엔 겨울마다 얼음 정령이 내려온대요. 그래서 거기선 봄까지 강이 안 녹는대요.\"",
        "\"길드장님 무서워 보여도 착하세요. 의뢰를 잘 끝내면 옛날이야기를 해 주신대요.\"",
    };

    string[] Lines => who switch { Who.Archer => Archer, Who.Warrior => Warrior, _ => Mage };

    public override string GetPrompt() => $"[E] {NpcName}에게 말 걸기";

    public override void Interact()
    {
        var lines = Lines;
        GameManager.Instance.ShowMessage($"{NpcName}: {lines[next % lines.Length]}", 4f);
        next++;
    }
}
