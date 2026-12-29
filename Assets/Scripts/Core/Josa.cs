using System.Text.RegularExpressions;

// 조사: 앞말의 마지막 글자에 받침이 있는지 보고 알맞은 쪽을 붙임. Josa.Eul("검") → "검을", Josa.Eul("도끼") → "도끼를"
// 색 태그와 괄호·따옴표는 건너뜀 ("검 [나쁨]" → "쁨"을 보고 "을"). 영어로 끝나면 받침이 없는 것으로 봄
public static class Josa
{
    public static string Eul(string w) => w + Pick(w, "을", "를");
    public static string I(string w) => w + Pick(w, "이", "가");
    public static string Eun(string w) => w + Pick(w, "은", "는");
    public static string Gwa(string w) => w + Pick(w, "과", "와");
    public static string Ro(string w) => w + (Final(w) == 8 ? "로" : Pick(w, "으로", "로")); // ㄹ 받침은 "로"

    public static string Pick(string w, string closed, string open) => Final(w) > 0 ? closed : open;

    // 마지막 글자의 받침 번호 (0이면 없음, 8이면 ㄹ)
    static int Final(string w)
    {
        w = Regex.Replace(w ?? "", "<[^>]*>", "");
        for (int i = w.Length - 1; i >= 0; i--)
        {
            char c = w[i];
            if (c >= '가' && c <= '힣') return (c - '가') % 28;
            if (c >= '0' && c <= '9') return "\x15\x08\0\x10\0\0\x01\x08\x08\0"[c - '0']; // 영 일 이 삼 사 오 육 칠 팔 구
            if (char.IsLetter(c)) return 0;
        }
        return 0;
    }
}
