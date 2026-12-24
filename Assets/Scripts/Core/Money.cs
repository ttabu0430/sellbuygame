using UnityEngine;

// 돈 표시: 금화 1 = 은화 10. 게임 안의 돈(gold, sellPrice 등)은 모두 은화 개수로 셈
public static class Money
{
    public const int Gold = 10; // 금화 하나 = 은화 몇 개

    // 짧게: "금화 3 은화 9" · "은화 5" · "금화 10"
    public static string T(int v) => Text(v, "");
    // 말할 때: "금화 3개 은화 9개" (뒤에 '를·에·만' 같은 말이 붙는 곳)
    public static string Say(int v) => Text(v, "개");

    static string Text(int v, string unit)
    {
        int a = Mathf.Abs(v), g = a / Gold, s = a % Gold;
        string t = g == 0 ? $"은화 {s}{unit}" : s == 0 ? $"금화 {g}{unit}" : $"금화 {g}{unit} 은화 {s}{unit}";
        return v < 0 ? "-" + t : t;
    }
}
