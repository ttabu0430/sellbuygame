using UnityEditor;

// 메뉴 Game2 > 시험 플레이 자동 저장: 에디터에서 ▶로 시험할 때 save_auto.json에 저장할지 (기본은 꺼짐)
// 직접 저장(ESC 메뉴 1~5번 칸)은 이 설정과 상관없이 늘 됨
static class SaveMenu
{
    const string Path = "Game2/시험 플레이 자동 저장";

    [MenuItem(Path)]
    static void Toggle() => EditorPrefs.SetBool(SaveSystem.EditorAutoSaveKey, !SaveSystem.EditorAutoSave);

    [MenuItem(Path, true)]
    static bool Validate()
    {
        Menu.SetChecked(Path, SaveSystem.EditorAutoSave);
        return true;
    }
}
