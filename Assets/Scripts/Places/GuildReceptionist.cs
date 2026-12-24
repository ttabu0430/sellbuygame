using UnityEngine;

// 길드 접수원: 의뢰 게시판 보기, 의뢰 받기(3개까지), 납품하기
public class GuildReceptionist : PanelStation
{
    public override string Title => "모험가 길드 · 의뢰 접수";
    public override string GetPrompt() => "[E] 접수원에게 의뢰 보기";

    Vector2 scroll;

    protected override void OnOpen() => GuildQuests.RefreshBoard(GameManager.Instance);

    protected override void DrawBody(float x, float y, float w)
    {
        var gm = GameManager.Instance;
        var quests = gm.quests;
        int accepted = quests.FindAll(q => q.accepted && !q.special).Count; // 특별 의뢰는 안 셈

        GUI.Label(new Rect(x, y, w, 50),
            $"<i>\"어서 오세요. 오늘 올라온 의뢰예요.\"</i>\n<size=16>받은 의뢰 {accepted}/{GuildQuests.MaxAccepted} · 기한을 넘기면 신뢰가 내려가요</size>", Label(18));
        y += 60;

        var view = new Rect(x, y, w, 400);
        float rowH = 76;
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, w - 20, quests.Count * (rowH + 8)));
        float ry = 0;
        foreach (var q in quests.ToArray())
        {
            GUI.color = q.accepted ? new Color(0.3f, 0.6f, 0.3f, 0.25f) : new Color(1, 1, 1, 0.08f);
            GUI.DrawTexture(new Rect(0, ry, w - 20, rowH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            int left = q.dueDay - gm.day;
            string due = left <= 0 ? "<color=#f99>오늘까지</color>" : $"{left}일 남음";
            string have = q.accepted ? $" · 가진 것 {GuildQuests.Have(gm, q)}/{q.count}" : "";
            GUI.Label(new Rect(10, ry + 6, w - 200, 30), $"<b>{q.Title}</b>", Label(19));
            GUI.Label(new Rect(10, ry + 38, w - 200, 30), $"{(q.special ? "<color=#fc6>특별</color> · " : "")}보상 {Money.T(GuildMaster.Reward(q))} · 명성 +{q.fame} · {due}{have}", Label(15));

            var btn = new Rect(w - 170, ry + 16, 140, 44);
            if (!q.accepted)
            {
                GUI.enabled = accepted < GuildQuests.MaxAccepted;
                if (GUI.Button(btn, "받기", Button(19)))
                {
                    q.accepted = true;
                    Note($"'{q.Title}' 의뢰를 받았어요", true);
                }
                GUI.enabled = true;
            }
            else
            {
                GUI.enabled = GuildQuests.CanDeliver(gm, q);
                if (GUI.Button(btn, "납품", Button(19)))
                {
                    string msg = GuildQuests.Deliver(gm, q, out bool good);
                    Note(msg, good);
                }
                GUI.enabled = true;
            }
            ry += rowH + 8;
        }
        GUI.EndScrollView();
    }
}
