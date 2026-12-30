using UnityEngine;

// 카운터 옆 벽 월달력: 오늘(GameManager.day)이 든 달을 일~토 칸으로 보여 주고 오늘 칸을 표시함
// 게임 첫날(1일차) = 1년 10월 1일 (일요일). 달 길이는 실제 달력과 같음 (윤년 없음)
// 정해진 끝 없이 계속 장사함 (2026-12-24: 1월 1일 엔딩을 지움)
public class Calendar : Interactable
{
    public static readonly int[] MonthDays = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
    public static readonly string[] WeekNames = { "일", "월", "화", "수", "목", "금", "토" };
    public const int StartMonth = 10;  // 첫날의 달
    public const int StartWeekday = 0; // 첫날(10월 1일)의 요일 (0=일요일). 첫 월요일 = 10월 2일, 첫 임대료 = 10월 23일 월요일

    public Font font;
    public Material fontMaterial;
    public Transform grid;       // 칸 글자들의 부모 (달력 앞면, 글자가 방 안쪽을 보도록 회전돼 있음)
    public Transform todayMark;  // 오늘 칸 뒤에 까는 표시

    const float ColStep = 0.115f, RowStep = 0.09f, HeaderY = 0.27f, FirstRowY = 0.17f, TitleY = 0.375f;
    int shownDay = -1;

    public struct Date { public int year, month, date, weekday; }

    public static Date ToDate(int day)
    {
        int left = day - 1, year = 1, month = StartMonth;
        while (left >= MonthDays[month - 1])
        {
            left -= MonthDays[month - 1];
            if (++month > 12) { month = 1; year++; }
        }
        return new Date { year = year, month = month, date = left + 1, weekday = (StartWeekday + day - 1) % 7 };
    }

    public static bool IsWeekend(int day) { int w = ToDate(day).weekday; return w == 0 || w == 6; }

    public static string DateString(int day)
    {
        var d = ToDate(day);
        return $"{d.year}년 {d.month}월 {d.date}일 ({WeekNames[d.weekday]})";
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.day != shownDay) Refresh(gm.day);
    }

    // 에디터에서도 불러서 미리 그려 둘 수 있음
    public void Refresh(int day)
    {
        shownDay = day;
        var today = ToDate(day);
        int firstWeekday = ((today.weekday - (today.date - 1)) % 7 + 7) % 7;
        int len = MonthDays[today.month - 1];

        Cell("Title", 0, TitleY, $"{today.year}년 {today.month}월", 0.013f, Color.white);
        for (int c = 0; c < 7; c++)
            Cell("H" + c, X(c), HeaderY, WeekNames[c], 0.011f, ColColor(c));

        for (int i = 0; i < 42; i++)
        {
            int r = i / 7, c = i % 7, date = i - firstWeekday + 1;
            bool inMonth = date >= 1 && date <= len;
            bool isToday = date == today.date;
            var col = isToday ? Color.white : ColColor(c);
            Cell($"D{i}", X(c), FirstRowY - r * RowStep, inMonth ? date.ToString() : "", 0.011f, col);
            if (isToday && todayMark != null)
                todayMark.localPosition = new Vector3(X(c), FirstRowY - r * RowStep, 0.004f);
        }
    }

    // 조수가 가리킬 자리: 지금 달의 하루 칸, 달력 전체
    public Bounds DayBounds(int day)
    {
        var d = ToDate(day);
        int i = d.date - 1 + ((d.weekday - (d.date - 1)) % 7 + 7) % 7;
        return Area(X(i % 7) - ColStep / 2, FirstRowY - i / 7 * RowStep - RowStep / 2, X(i % 7) + ColStep / 2, FirstRowY - i / 7 * RowStep + RowStep / 2);
    }
    public Bounds AllBounds => Area(X(0) - ColStep / 2, FirstRowY - 5 * RowStep - RowStep / 2, X(6) + ColStep / 2, TitleY + 0.06f);
    Bounds Area(float x0, float y0, float x1, float y1)
    {
        var b = new Bounds(grid.TransformPoint(new Vector3(x0, y0, 0)), Vector3.zero);
        b.Encapsulate(grid.TransformPoint(new Vector3(x1, y1, 0)));
        return b;
    }

    static float X(int col) => (col - 3) * ColStep;

    static Color ColColor(int col) =>
        col == 0 ? new Color(0.52f, 0.03f, 0.02f) : col == 6 ? new Color(0.04f, 0.1f, 0.44f) : new Color(0.08f, 0.06f, 0.05f);

    void Cell(string name, float x, float y, string text, float size, Color color)
    {
        var t = grid.Find(name);
        TextMesh tm;
        if (t == null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            tm = go.AddComponent<TextMesh>();
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = fontMaterial;
            tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            t = go.transform;
        }
        else tm = t.GetComponent<TextMesh>();
        t.localPosition = new Vector3(x, y, 0);
        tm.characterSize = size;
        tm.text = text;
        tm.color = color;
    }

    public override string GetPrompt()
    {
        var gm = GameManager.Instance;
        return gm == null ? "달력" : $"달력: {DateString(gm.day)} {(gm.night ? "밤" : "낮 " + GameManager.ClockText(gm.clock))} · {gm.day}일차";
    }

    public override void Interact() { }
}
