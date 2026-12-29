using UnityEngine;

// 길드 감정사
// - 가짜 확인: 시세의 10% (최소 3 G). 이름에 [진품] 또는 [가짜]가 붙음
// - 감정서: 시세의 5% (최소 5 G). 값 +10%. 보물, +3 이상 무기만
//   감정서를 붙이면서 가짜인지도 같이 확인함 (가짜면 감정서 없이 [가짜]만 붙고 수수료는 냄)
//   무기를 다시 강화하면 감정서는 떨어짐
// - 시간은 안 듦
public class GuildAppraiser : PanelStation
{
    public override string Title => "모험가 길드 · 감정사";
    public override string GetPrompt() => "[E] 감정사에게 물건 보이기";

    public const float CertBonus = 1.1f;
    const float CheckRate = 0.10f, CertRate = 0.05f;
    const int CheckMin = 3, CertMin = 5;

    public static int CheckFee(Item i) => Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(CheckMin, i.SellPrice * CheckRate) * GuildMaster.FeeMul));
    public static int CertFee(Item i) => Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(CertMin, i.SellPrice * CertRate) * GuildMaster.FeeMul));

    public static bool CanCheck(Item i) => i.recipe.type != ItemType.Material && !i.appraised;
    public static bool CanCertify(Item i) =>
        !i.certified && !(i.appraised && i.fake) &&
        (i.recipe.type == ItemType.Treasure
         || (i.recipe.type == ItemType.Loot && i.recipe.tier >= 2)
         || (i.recipe.type == ItemType.Weapon && i.level >= 3));

    Vector2 scroll;

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        GUI.Label(new Rect(x, y, w, 50),
            $"<i>\"진짜는 진짜답게, 가짜는 가짜답게 말해 주지요.\"</i>\n<size=16>가짜 확인 시세의 10% · 감정서 시세의 5% (값 +10%, 보물·+3 이상 무기)</size>", Label(18));
        y += 60;

        var mine = gm.bag.FindAll(i => i.recipe.type != ItemType.Material);
        if (mine.Count == 0)
        {
            GUI.Label(new Rect(x, y, w, 60), "보여 줄 물건이 없어요.", Label(17));
            return;
        }

        float rowH = 58;
        var view = new Rect(x, y, w, 380);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20, mine.Count * (rowH + 6)));
        float ry = 0;
        foreach (var it in mine)
        {
            GUI.color = new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(0, ry, w - 20, rowH), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(8, ry + 4, w - 330, 50), $"{it.Name}\n<size=14>시세 {Money.T(it.SellPrice)}</size>", Label(16));

            var certBtn = new Rect(w - 170, ry + 9, 140, 40);
            var checkBtn = new Rect(w - 320, ry + 9, 140, 40);
            bool acted = false;
            if (CanCheck(it))
            {
                int fee = CheckFee(it);
                GUI.enabled = gm.gold >= fee;
                if (GUI.Button(checkBtn, $"가짜 확인 {Money.T(fee)}", Button(16))) { Check(it); acted = true; }
                GUI.enabled = true;
            }
            if (!acted && CanCertify(it))
            {
                int fee = CertFee(it);
                GUI.enabled = gm.gold >= fee;
                if (GUI.Button(certBtn, $"감정서 {Money.T(fee)}", Button(16))) { Certify(it); acted = true; }
                GUI.enabled = true;
            }
            if (acted) break;
            ry += rowH + 6;
        }
        GUI.EndScrollView();
    }

    public void Check(Item it)
    {
        var gm = GameManager.Instance;
        int fee = CheckFee(it);
        if (gm.gold < fee) { Note("돈이 모자라요", false); return; }
        gm.gold -= fee;
        it.appraised = true;
        if (it.fake) Note($"\"...안타깝지만 가짜예요.\" {Josa.Eun(it.recipe.name)} 가짜예요", false);
        else Note($"\"틀림없는 진품이에요.\" {it.recipe.name} 확인 (-{Money.T(fee)})", true);
    }

    public void Certify(Item it)
    {
        var gm = GameManager.Instance;
        int fee = CertFee(it);
        if (gm.gold < fee) { Note("돈이 모자라요", false); return; }
        gm.gold -= fee;
        it.appraised = true;
        if (it.fake) { Note($"\"이건 감정서를 써 줄 수 없어요. 가짜예요.\" {Josa.Eun(it.recipe.name)} 가짜예요", false); return; }
        it.certified = true;
        Note($"감정서를 붙였어요 → {it.Name} · 시세 {Money.T(it.SellPrice)}", true);
    }
}
