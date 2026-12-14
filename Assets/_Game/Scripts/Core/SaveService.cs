using UnityEngine;

public static class SaveService
{
    const string HighestUnlockedKey = "highest_unlocked_level";

    public static int Level
    {
        get => PlayerPrefs.GetInt("level", 0);
        set { PlayerPrefs.SetInt("level", value); PlayerPrefs.Save(); }
    }

    public static int KO
    {
        get => PlayerPrefs.GetInt("ko", 0);
        set => PlayerPrefs.SetInt("ko", value);
    }

    public static int GetHighestUnlockedLevel(int levelCount)
    {
        int maxLevel = Mathf.Max(1, levelCount);
        return Mathf.Clamp(PlayerPrefs.GetInt(HighestUnlockedKey, 1), 1, maxLevel);
    }

    public static bool IsLevelUnlocked(int levelNumber, int levelCount)
    {
        return levelNumber >= 1 && levelNumber <= GetHighestUnlockedLevel(levelCount);
    }

    public static int GetBestKOs(int levelNumber)
    {
        if (levelNumber < 1) return 0;
        return PlayerPrefs.GetInt("best_ko_level_" + levelNumber, 0);
    }

    public static void RecordLevelComplete(int levelNumber, int koCount, int levelCount)
    {
        if (levelCount < 1 || levelNumber < 1 || levelNumber > levelCount) return;

        string bestKey = "best_ko_level_" + levelNumber;
        if (koCount > PlayerPrefs.GetInt(bestKey, 0))
            PlayerPrefs.SetInt(bestKey, Mathf.Max(0, koCount));

        int highestUnlocked = GetHighestUnlockedLevel(levelCount);
        int nextUnlocked = Mathf.Min(levelCount, levelNumber + 1);
        if (nextUnlocked > highestUnlocked)
            PlayerPrefs.SetInt(HighestUnlockedKey, nextUnlocked);

        PlayerPrefs.Save();
    }

    public static bool GetToggle(string key) => PlayerPrefs.GetInt(key, 1) == 1;
    public static void SetToggle(string key, bool on)
    {
        PlayerPrefs.SetInt(key, on ? 1 : 0);
        PlayerPrefs.Save();
    }
}
