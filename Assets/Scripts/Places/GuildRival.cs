using System.Collections.Generic;
using UnityEngine;

// 길드에 드나드는 경쟁 전당포 주인 (대사만)
// 말을 걸면 내 가게 형편(돈, 빚, 평판, 길드 등급)에 맞는 시비 한마디. 맞는 것 중 하나를 무작위로
public class GuildRival : Interactable
{
    public string npcName = "경쟁 전당포 주인";

    public override string GetPrompt() => $"[E] {npcName}에게 말 걸기";

    public override void Interact()
    {
        var gm = GameManager.Instance;
        var lines = Lines(gm);
        GameManager.Instance.ShowMessage($"{npcName}: {lines[Random.Range(0, lines.Count)]}", 4f);
    }

    static List<string> Lines(GameManager gm)
    {
        var l = new List<string>();
        if (gm.day <= 7)
            l.Add("\"아, 드워프 영감의 낡은 전당포를 넘겨받았다는 모험가가 너로군. 한 달이나 버틸까?\"");
        if (gm.debt > 0)
            l.Add("\"임대료도 못 냈다며? 간판 내릴 때 말해. 물건은 내가 헐값에 쳐 줄 테니.\"");
        if (gm.gold < 50)
            l.Add("\"주머니에서 짤랑 소리도 안 나는군. 장사가 그렇게 어렵나?\"");
        if (gm.gold >= 2000)
            l.Add("\"...요즘 돈 좀 번다며. 운이 좋은 거야. 오래 안 가.\"");
        if (gm.shady >= 30)
            l.Add("\"뒷골목에서 네 이름이 들리더라. 드워프 영감이 알면 고향에서 한달음에 달려오겠어.\"");
        if (gm.trust >= 60)
            l.Add("\"마을 사람들이 네 가게만 찾는다고? 정직한 척은 돈이 안 돼, 두고 봐.\"");
        if (gm.trust < 20)
            l.Add("\"손님들이 네 가게는 못 믿겠다더군. 덕분에 우리 가게가 붐벼. 고맙다.\"");
        if (gm.fame >= 30)
            l.Add("\"모험가들 사이에서 네 얘기가 나오더라. 흥, 칼 몇 자루 잘 갈았다고 우쭐대지 마.\"");
        if (gm.guildRank >= 1)
            l.Add($"\"길드 {GuildMaster.RankNames[gm.guildRank]} 등급? 길드장 비위 맞추는 재주 하나는 타고났군.\"");
        if (gm.guildRank >= 3)
            l.Add("\"미스릴 패라니... 그건 원래 내가 받을 거였어.\"");

        // 언제나 할 수 있는 말
        l.Add("\"여긴 왜 왔어? 의뢰 부스러기라도 주워 먹으려고?\"");
        l.Add("\"우리 가게는 오늘도 손님이 줄을 섰지. 너희 가게는... 아, 조용하겠군.\"");
        l.Add("\"강화 모루 소리가 밤새 들리던데. 부숴 먹은 칼이 몇 자루냐?\"");
        return l;
    }
}
