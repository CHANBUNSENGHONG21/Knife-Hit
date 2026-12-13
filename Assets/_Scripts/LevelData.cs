using UnityEngine;

public enum RotationMode { Steady, Oscillate, PulseStop, ErraticBoss }

[CreateAssetMenu(fileName = "Level_01", menuName = "CyberBlade/Level Data")]
public class LevelData : ScriptableObject
{
    public int levelNumber = 1;
    public string sectorTitle = "BOOT SECTOR ALPHA";
    public bool isBossLevel = false;

    [Header("Gameplay Counts")]
    [Range(5, 16)] public int knivesRequired = 6;
    [Range(0, 6)] public int preMountedObstacles = 0;
    [Range(0, 5)] public int collectibleShards = 1;

    [Header("Core Rotation Physics")]
    public RotationMode rotationMode = RotationMode.Steady;
    public float baseAngularSpeed = 110f; // Degrees per second
    public Color coreAccentColor = new Color(0f, 0.95f, 1f); // Cyan default
}
