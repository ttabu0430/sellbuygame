using UnityEditor;
using UnityEditor.SceneManagement;

// 에디터에서 Play를 누르면 어떤 씬을 열어 두었든 타이틀 씬(새 게임·이어하기·환경설정·종료)부터 시작
// (Game 씬을 열어 둔 채 Play하면 타이틀을 건너뛰던 문제)
[InitializeOnLoad]
static class StartFromTitle
{
    const string TitlePath = "Assets/Scenes/Title.unity";

    static StartFromTitle()
    {
        Apply();
        EditorApplication.delayCall += Apply;                                       // 처음 열 때 에셋이 아직 안 읽혔으면 한 번 더
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Apply(); };
    }

    static void Apply() => EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitlePath);
}
