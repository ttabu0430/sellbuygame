using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 게임에서 쓰는 키를 모아 둔 곳. 환경설정의 키 설정 목록도 여기서 나옴
// 정해진 키는 그대로 두고, 동작마다 키나 마우스 버튼을 하나 더 넣을 수 있음 (PlayerPrefs에 저장). 그래서 화면의 "[E]" 같은 안내 글은 늘 맞음
// 꺼 둔 기능의 키(F 흥정, G 안내서, 모루와 오프닝)는 여기 없음
public static class Keys
{
    // 키를 쓰는 때. 때가 안 겹치면 같은 키를 넣을 수 있음 (E: 걸을 때는 상호작용, 거래할 때는 거래한다)
    [Flags] public enum When { Walk = 1, Trade = 2, Talk = 4, Window = 8, Always = 15 }

    public class Act
    {
        public readonly string name, set; // 키 효과, 설정된 키 (화면에 적는 글)
        public readonly string[] keys;
        readonly string id;               // 저장할 이름. 없으면 바꿀 수 없는 동작
        readonly When when;
        readonly InputAction input;

        public Act(string id, string name, When when, string set, params string[] keys)
        {
            this.id = id; this.name = name; this.when = when; this.set = set; this.keys = keys;
            if (id == null) return;
            input = new InputAction(id, InputActionType.Button);
            foreach (var k in keys) if (k.StartsWith(K)) input.AddBinding(k); // 클릭과 휠은 화면(OnGUI)이 직접 받음
            input.AddBinding(PlayerPrefs.GetString("key_" + id));              // 맨 끝이 더 넣은 키
            input.Enable();
        }

        public bool CanAdd => id != null;
        public bool Down => input.WasPressedThisFrame();
        public bool Held => input.IsPressed();

        // 더 넣은 키 (없으면 "")
        public string Added
        {
            get => input == null ? "" : input.bindings[input.bindings.Count - 1].effectivePath;
            set
            {
                input.ApplyBindingOverride(input.bindings.Count - 1, value);
                PlayerPrefs.SetString("key_" + id, value);
                PlayerPrefs.Save();
            }
        }

        // 이 키를 더 넣으면 부딪히는 동작 (없으면 null)
        public Act Clash(string key) =>
            Array.Find(All, a => (a == this || (a.when & when) != 0) && (Array.IndexOf(a.keys, key) >= 0 || a.Added == key));
    }

    const string K = "<Keyboard>/", M = "<Mouse>/";

    public static readonly Act
        Forward = new Act("Forward", "앞으로 걷기", When.Walk, "W", K + "w"),
        Back    = new Act("Back", "뒤로 걷기", When.Walk, "S", K + "s"),
        Left    = new Act("Left", "왼쪽으로 걷기", When.Walk, "A", K + "a"),
        Right   = new Act("Right", "오른쪽으로 걷기", When.Walk, "D", K + "d"),
        Use     = new Act("Use", "상호작용 (카운터 · 가판대 · 빈 병)", When.Walk, "E", K + "e"),
        Trade   = new Act("Trade", "거래한다 (거래 중)", When.Trade, "E", K + "e"),
        Refuse  = new Act("Refuse", "거절 · 돌려보내기 (거래 중)", When.Trade, "Q", K + "q"),
        Raise   = new Act("Raise", "값 올리기 (금화 · 은화 칸 위에서)", When.Trade, "휠 위로"),
        Lower   = new Act("Lower", "값 내리기 (금화 · 은화 칸 위에서)", When.Trade, "휠 아래로"),
        Next    = new Act("Next", "대화 넘기기", When.Talk, "E, Space, Enter", K + "e", K + "space", K + "enter"),
        Bag     = new Act("Bag", "인벤토리 열기 · 닫기", When.Walk | When.Window, "Tab, I", K + "tab", K + "i"),
        Turn    = new Act("Turn", "물건 돌리기 (끄는 동안)", When.Trade | When.Window, "R", K + "r"),
        Sort    = new Act("Sort", "정리 메뉴 (인벤토리 창 위에서)", When.Trade | When.Window, "마우스 오른쪽", M + "rightButton"),
        Fame    = new Act("Fame", "평판 창 열기 · 닫기", When.Always, "C", K + "c"),
        Feats   = new Act("Feats", "업적 창 열기 · 닫기", When.Walk | When.Talk | When.Window, "J", K + "j"),
        Menu    = new Act("Menu", "창 닫기 · 일시정지 메뉴", When.Always, "Esc", K + "escape"),
        Click   = new Act(null, "버튼 누르기 · 대화 넘기기 · 물건 끌기", When.Trade | When.Talk | When.Window, "마우스 왼쪽", M + "leftButton"),
        Look    = new Act(null, "시점 돌리기", 0, "마우스 움직이기");

    // 키 설정 화면에 나오는 순서
    public static readonly Act[] All = { Forward, Back, Left, Right, Use, Trade, Refuse, Raise, Lower, Next, Bag, Turn, Sort, Fame, Feats, Menu, Click, Look };

    // 새 동작을 넣다가 같은 때에 같은 키를 두 번 쓰면 콘솔에 알림
    static Keys() { foreach (var a in All) foreach (var k in a.keys) Debug.Assert(a.Clash(k) == a, $"키가 겹침: {a.name} {k}"); }

    // 더 넣은 키를 화면에 적을 글로 ("<Keyboard>/leftShift" → "왼쪽 Shift")
    public static string Label(string key) => key switch
    {
        "" => "",
        M + "leftButton" => "마우스 왼쪽",
        M + "rightButton" => "마우스 오른쪽",
        M + "middleButton" => "마우스 휠 누르기",
        M + "forwardButton" => "마우스 앞 버튼",
        M + "backButton" => "마우스 뒤 버튼",
        _ => InputControlPath.ToHumanReadableString(key, InputControlPath.HumanReadableStringOptions.OmitDevice)
            .Replace("Left ", "왼쪽 ").Replace("Right ", "오른쪽 ").Replace("Up ", "위쪽 ").Replace("Down ", "아래쪽 ").Replace("Arrow", "화살표").Replace("Numpad", "숫자패드").Replace("Control", "Ctrl"),
    };
}
