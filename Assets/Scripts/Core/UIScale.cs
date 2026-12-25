using UnityEngine;

// IMGUI 크기 맞추기: 1920×1080 기준으로 그린 화면을 실제 화면 크기에 맞게 확대/축소
// 사용: UIScale.Apply() 후 UIScale.W / UIScale.H를 화면 크기로 쓰고, 끝나면 UIScale.Reset()
// 글씨가 흐려지지 않게: GUI.matrix로 그림을 통째로 줄이면 글씨가 뭉개짐. 대신
//  - 그리기: IMGUI의 '픽셀/포인트 배율'(GUIUtility.pixelsPerPoint)을 S로 바꿔 글씨를 실제 화면 크기의 글꼴로 새로 그림
//  - 마우스: 입력 전용 변환(GUIClip 부모 클립, 그리기는 그대로·입력만 S배)을 깔아 버튼·스크롤 클릭 위치를 1920×1080 기준으로 맞춤
// 이 기능들을 못 쓰는 환경이면 예전처럼 GUI.matrix로 줄임 (클릭은 되지만 글씨가 조금 흐림)
public static class UIScale
{
    public static float S => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
    public static float W => Screen.width / S;
    public static float H => Screen.height / S;

    static System.Reflection.PropertyInfo ppp;
    static System.Reflection.MethodInfo push, pop;
    static bool looked, usePpp, pushed;
    static float before = 1f;

    static bool CanUsePpp()
    {
        if (!looked)
        {
            looked = true;
            var bf = (System.Reflection.BindingFlags)(8 | 16 | 32);
            ppp = typeof(GUIUtility).GetProperty("pixelsPerPoint", bf);
            var clip = typeof(GUIUtility).Assembly.GetType("UnityEngine.GUIClip");
            if (clip != null)
            {
                push = clip.GetMethod("Internal_PushParentClip", bf, null, new[] { typeof(Matrix4x4), typeof(Matrix4x4), typeof(Rect) }, null);
                pop = clip.GetMethod("Internal_PopParentClip", bf);
            }
            usePpp = ppp != null && ppp.GetSetMethod(true) != null && push != null && pop != null;
        }
        return usePpp;
    }

    // k: 이 창만 통째로 더 줄이거나 키울 때 (그 안에서는 화면 좌표를 k로 나눠 씀. W·H는 그대로)
    public static void Apply(float k = 1)
    {
        if (CanUsePpp())
        {
            try
            {
                if (pushed) { try { pop.Invoke(null, null); } catch { } pushed = false; } // 다른 창이 오류로 Reset을 못 했어도 계속 씀
                else before = (float)ppp.GetValue(null);
                float s = S * k;
                ppp.SetValue(null, s * before);
                push.Invoke(null, new object[] { Matrix4x4.identity, Matrix4x4.Scale(new Vector3(s, s, 1)), new Rect(0, 0, 100000, 100000) });
                pushed = true;
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            catch { usePpp = false; }
        }
        GUI.matrix = Matrix4x4.Scale(new Vector3(S * k, S * k, 1));
    }

    public static void Reset()
    {
        if (pushed)
        {
            try { pop.Invoke(null, null); } catch { }
            pushed = false;
            try { ppp.SetValue(null, before); } catch { }
        }
        GUI.matrix = Matrix4x4.identity;
    }
}
