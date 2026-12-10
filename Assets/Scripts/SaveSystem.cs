using UnityEngine;

// 간단한 저장: 골드·날짜·낮밤·알게 된 장소·재료 창고만 PlayerPrefs에 저장 (인벤토리 아이템은 아직 저장 안 함)
public static class SaveSystem
{
    const string KeyExists = "save_exists", KeyGold = "save_gold", KeyDay = "save_day", KeyNight = "save_night", KeyKnown = "save_known", KeyMat = "save_mat_";

    public static bool HasSave => PlayerPrefs.GetInt(KeyExists, 0) == 1;

    public static void Save(GameManager gm)
    {
        PlayerPrefs.SetInt(KeyExists, 1);
        PlayerPrefs.SetInt(KeyGold, gm.gold);
        PlayerPrefs.SetInt(KeyDay, gm.day);
        PlayerPrefs.SetInt(KeyNight, gm.night ? 1 : 0);
        PlayerPrefs.SetString(KeyKnown, string.Join("|", gm.knownPlaces));
        for (int i = 0; i < gm.materialTypes.Count; i++)
            PlayerPrefs.SetInt(KeyMat + gm.materialTypes[i].name, gm.stock[i]);
        PlayerPrefs.Save();
    }

    public static void Load(GameManager gm)
    {
        if (!HasSave) return;
        gm.gold = PlayerPrefs.GetInt(KeyGold, gm.gold);
        gm.day = PlayerPrefs.GetInt(KeyDay, gm.day);
        gm.night = PlayerPrefs.GetInt(KeyNight, 0) == 1;
        gm.knownPlaces.Clear();
        foreach (var p in PlayerPrefs.GetString(KeyKnown, "").Split('|')) if (p != "") gm.knownPlaces.Add(p);
        for (int i = 0; i < gm.materialTypes.Count; i++)
            gm.stock[i] = PlayerPrefs.GetInt(KeyMat + gm.materialTypes[i].name, 0);
    }

    // 새 게임: 저장 기록 전체 삭제
    public static void Delete()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
