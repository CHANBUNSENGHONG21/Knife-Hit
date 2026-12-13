using UnityEngine;

public enum GameDifficulty
{
    Easy   = 0,
    Medium = 1,
    Hard   = 2
}

/// <summary>
/// Manages Easy / Medium / Hard difficulty modes, persistence,
/// and gameplay modifiers (core speed, knife count, obstacle count, score multiplier).
/// </summary>
public static class DifficultyManager
{
    private const string PREF_DIFFICULTY = "GameDifficulty";

    public static GameDifficulty CurrentDifficulty => GetDifficulty();

    public static GameDifficulty GetDifficulty()
    {
        int raw = PlayerPrefs.GetInt(PREF_DIFFICULTY, (int)GameDifficulty.Medium);
        return (GameDifficulty)Mathf.Clamp(raw, 0, 2);
    }

    public static void SetDifficulty(GameDifficulty difficulty)
    {
        PlayerPrefs.SetInt(PREF_DIFFICULTY, (int)difficulty);
        PlayerPrefs.Save();
    }

    public static GameDifficulty CycleDifficulty()
    {
        int next = ((int)GetDifficulty() + 1) % 3;
        GameDifficulty mode = (GameDifficulty)next;
        SetDifficulty(mode);
        return mode;
    }

    public static string GetDisplayName()
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return "EASY";
            case GameDifficulty.Hard:   return "HARD";
            default:                    return "MEDIUM";
        }
    }

    public static Color GetThemeColor()
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return new Color(0.20f, 1.00f, 0.58f, 1f); // Emerald
            case GameDifficulty.Hard:   return new Color(1.00f, 0.22f, 0.42f, 1f); // Crimson
            default:                    return new Color(0.00f, 0.95f, 1.00f, 1f); // Cyan
        }
    }

    public static float GetEffectiveSpeed(float baseAngularSpeed)
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return baseAngularSpeed * 0.72f;
            case GameDifficulty.Hard:   return baseAngularSpeed * 1.40f;
            default:                    return baseAngularSpeed;
        }
    }

    public static int GetEffectiveKnifeCount(int baseKnives)
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return Mathf.Max(4, baseKnives - 1);
            case GameDifficulty.Hard:   return Mathf.Min(15, baseKnives + 2);
            default:                    return baseKnives;
        }
    }

    public static int GetEffectiveObstacleCount(int baseObstacles)
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return Mathf.Max(0, baseObstacles - 1);
            case GameDifficulty.Hard:   return Mathf.Min(6, baseObstacles + 1);
            default:                    return baseObstacles;
        }
    }

    public static int GetEffectiveScorePerHit(int basePoints)
    {
        switch (GetDifficulty())
        {
            case GameDifficulty.Easy:   return basePoints;
            case GameDifficulty.Hard:   return basePoints * 2;
            default:                    return Mathf.RoundToInt(basePoints * 1.5f);
        }
    }
}
