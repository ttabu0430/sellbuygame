using UnityEngine;

// 화면이 어두운 데서 밝아짐 (장면이 뚝 끊기지 않게). 오프닝이 끝나 가게 안으로 넘어갈 때 씀
public class ScreenFade : MonoBehaviour
{
    const float Duration = 0.8f;
    float alpha;

    // from: 시작할 때 어두운 정도 (0~1)
    public static void In(float from)
    {
        var f = new GameObject("ScreenFade").AddComponent<ScreenFade>();
        f.alpha = Mathf.Clamp01(from);
    }

    void Update()
    {
        alpha -= Time.unscaledDeltaTime / Duration;
        if (alpha <= 0f) Destroy(gameObject);
    }

    void OnGUI()
    {
        if (alpha <= 0f) return;
        GUI.depth = -200; // 다른 화면보다 위
        GUI.color = new Color(0, 0, 0, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
