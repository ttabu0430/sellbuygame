using UnityEngine;

// IMGUI 크기 맞추기: 1920×1080 기준으로 그린 화면을 실제 화면 크기에 맞게 확대/축소
// 사용: UIScale.Apply() 후 UIScale.W / UIScale.H를 화면 크기로 쓰고, 끝나면 UIScale.Reset()
public static class UIScale
{
    public static float S => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
    public static float W => Screen.width / S;
    public static float H => Screen.height / S;

    public static void Apply() => GUI.matrix = Matrix4x4.Scale(new Vector3(S, S, 1));
    public static void Reset() => GUI.matrix = Matrix4x4.identity;
}
