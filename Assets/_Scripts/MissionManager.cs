using UnityEngine;

/// <summary>
/// Tracks persistent milestone missions and automatically grants bonus coins
/// when players reach hit, coin, or sector milestones.
/// </summary>
public static class MissionManager
{
    private const string PREF_TOTAL_HITS = "Mission_TotalHits";

    private struct MissionSpec
    {
        public string key;
        public string title;
        public int target;
        public int rewardCoins;
        public int type; // 0 = total hits, 1 = total coins held/earned, 2 = stage cleared
    }

    private static readonly MissionSpec[] Missions =
    {
        new MissionSpec { key = "M_Hit15",   title = "15 BLADE HITS",    target = 15, rewardCoins = 10, type = 0 },
        new MissionSpec { key = "M_Hit50",   title = "50 BLADE HITS",    target = 50, rewardCoins = 25, type = 0 },
        new MissionSpec { key = "M_Hit120",  title = "120 BLADE HITS",   target = 120, rewardCoins = 50, type = 0 },
        new MissionSpec { key = "M_Stage3",  title = "CLEAR SECTOR 03",  target = 3,  rewardCoins = 15, type = 2 },
        new MissionSpec { key = "M_Stage5",  title = "DEFEAT BOSS 05",   target = 5,  rewardCoins = 25, type = 2 },
        new MissionSpec { key = "M_Stage10", title = "DEFEAT BOSS 10",   target = 10, rewardCoins = 45, type = 2 },
    };

    public static void RecordHit(Vector3 worldPos)
    {
        int hits = PlayerPrefs.GetInt(PREF_TOTAL_HITS, 0) + 1;
        PlayerPrefs.SetInt(PREF_TOTAL_HITS, hits);
        CheckMissions(0, hits, worldPos);
    }

    public static void RecordStageCleared(int stageNumber, Vector3 worldPos)
    {
        CheckMissions(2, stageNumber, worldPos);
    }

    private static void CheckMissions(int type, int value, Vector3 worldPos)
    {
        foreach (var m in Missions)
        {
            if (m.type != type || value < m.target) continue;
            if (PlayerPrefs.GetInt(m.key, 0) == 1) continue;

            PlayerPrefs.SetInt(m.key, 1);
            PlayerPrefs.Save();

            GameManager.Instance?.AddShards(m.rewardCoins, playCoinSound: false);
            AudioManager.Instance?.PlayMission();
            CyberVFX.Instance?.SpawnFloatingText(
                worldPos + Vector3.up * 0.6f,
                $"{m.title}\n+{m.rewardCoins} COINS!",
                new Color(1f, 0.85f, 0.15f, 1f),
                0.55f);
        }
    }
}
