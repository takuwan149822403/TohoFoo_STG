using System;
using System.Collections.Generic;
using UnityEngine;

public enum StageIdKind
{
    Boss,
    BossBulletPattern,
    BossMovePattern,
    Enemy,
    EnemyBulletPrefab,
    EnemyBulletPattern
}

public sealed class StageIdAttribute : PropertyAttribute
{
    public StageIdKind Kind { get; }

    public StageIdAttribute(StageIdKind kind)
    {
        Kind = kind;
    }
}

[CreateAssetMenu(fileName = "StageDefinition", menuName = "Game/Stage Definition")]
public class StageDefinitionAsset : ScriptableObject
{
    [SerializeField] private StageDefinition data = new StageDefinition();

    public StageDefinition Data => data;

    public void SetData(StageDefinition stageData)
    {
        data = stageData ?? new StageDefinition();
    }
}

[Serializable]
public class StageDefinition
{
    public ushort stageNumber = 1;
    public ushort totalWaveCount = 1;
    public List<StageDifficultyDefinition> difficulties = StageDifficultyDefinition.CreateDefaultProfiles();
    public MidBossDefinition midBoss = new MidBossDefinition();
    public BossDefinition boss = new BossDefinition();
    public List<StageWaveDefinition> waves = new List<StageWaveDefinition>();
}

public enum GameDifficultyLevel : byte
{
    Easy = 0,
    Normal = 1,
    Hard = 2,
    Lunatic = 3
}

[Serializable]
public class StageDifficultyDefinition
{
    public GameDifficultyLevel difficulty = GameDifficultyLevel.Normal;
    [Tooltip("敵弾とボス弾を含む、敵側の弾速倍率です。")]
    [Min(0.1f)] public float bulletSpeedMultiplier = 1f;
    [Tooltip("Wave内の通常敵数倍率です。中型敵は1体のまま維持します。")]
    [Min(0.1f)] public float enemyCountMultiplier = 1f;
    [Tooltip("通常敵が次に出現するまでのフレーム間隔倍率です。")]
    [Min(0.1f)] public float enemySpawnIntervalMultiplier = 1f;
    [Tooltip("通常敵の弾発射間隔倍率です。小さいほど高頻度になります。")]
    [Min(0.1f)] public float enemyFireIntervalMultiplier = 1f;
    [Tooltip("3Wayや全方位弾などへ加減算するWay数です。")]
    [Range(-8, 16)] public int enemyWayCountBonus;
    [Tooltip("ボス弾幕の発射間隔倍率です。小さいほど高頻度になります。")]
    [Min(0.1f)] public float bossFireIntervalMultiplier = 1f;
    [Tooltip("ボスのリングや扇状弾へ加減算するWay数です。")]
    [Range(-8, 16)] public int bossWayCountBonus;
    [Tooltip("各ボス弾幕へ追加する自機狙い弾数です。")]
    [Range(0, 16)] public int bossAdditionalBulletCount;

    public static List<StageDifficultyDefinition> CreateDefaultProfiles()
    {
        return new List<StageDifficultyDefinition>
        {
            CreateDefault(GameDifficultyLevel.Easy),
            CreateDefault(GameDifficultyLevel.Normal),
            CreateDefault(GameDifficultyLevel.Hard),
            CreateDefault(GameDifficultyLevel.Lunatic)
        };
    }

    public static StageDifficultyDefinition CreateDefault(GameDifficultyLevel difficulty)
    {
        switch (difficulty)
        {
            case GameDifficultyLevel.Easy:
                return new StageDifficultyDefinition
                {
                    difficulty = difficulty,
                    bulletSpeedMultiplier = 0.88f,
                    enemyCountMultiplier = 0.82f,
                    enemySpawnIntervalMultiplier = 1.08f,
                    enemyFireIntervalMultiplier = 1.1f,
                    enemyWayCountBonus = -2,
                    bossFireIntervalMultiplier = 1.12f,
                    bossWayCountBonus = -2,
                    bossAdditionalBulletCount = 0
                };
            case GameDifficultyLevel.Hard:
                return new StageDifficultyDefinition
                {
                    difficulty = difficulty,
                    bulletSpeedMultiplier = 1.1f,
                    enemyCountMultiplier = 1.18f,
                    enemySpawnIntervalMultiplier = 0.94f,
                    enemyFireIntervalMultiplier = 0.92f,
                    enemyWayCountBonus = 2,
                    bossFireIntervalMultiplier = 0.92f,
                    bossWayCountBonus = 2,
                    bossAdditionalBulletCount = 2
                };
            case GameDifficultyLevel.Lunatic:
                return new StageDifficultyDefinition
                {
                    difficulty = difficulty,
                    bulletSpeedMultiplier = 1.22f,
                    enemyCountMultiplier = 1.38f,
                    enemySpawnIntervalMultiplier = 0.86f,
                    enemyFireIntervalMultiplier = 0.82f,
                    enemyWayCountBonus = 4,
                    bossFireIntervalMultiplier = 0.82f,
                    bossWayCountBonus = 4,
                    bossAdditionalBulletCount = 4
                };
            default:
                return new StageDifficultyDefinition
                {
                    difficulty = GameDifficultyLevel.Normal
                };
        }
    }
}

[Serializable]
public class MidBossDefinition
{
    public bool enabled;
    public ushort appearWave = 1;
    [StageId(StageIdKind.Boss)] public int bossId = 1;
    public int hp = 1000;
    public List<MidBossBulletPatternDefinition> bulletPatterns = new List<MidBossBulletPatternDefinition>();
}

[Serializable]
public class MidBossBulletPatternDefinition
{
    [StageId(StageIdKind.BossBulletPattern)] public int bulletPatternId = 1;
    public ushort hpGaugeNumber = 1;
    [Range(0, 100)] public int hpPercentThreshold = 60;
    [StageId(StageIdKind.BossMovePattern)] public ushort movePatternId = 1;
    public bool isSpellCard;
    public string spellCardName = "";
    public float spellTimeLimitSeconds = 99f;
    public int spellBonusScore = 100000;
    [Range(0, 100)] public int spellTimeoutHpPercent = 0;
    // 弾が低速なスペルだけ、通常のBoss共通寿命とは別の生存時間を指定できます。
    public bool overrideBulletLifetime;
    [Min(0.1f)] public float bulletLifetimeSeconds = 8f;
    public Sprite spellCutInSprite;
    public int spellCutInFrames = 45;
    [Range(0f, 1f)] public float spellCutInAlpha = 0.72f;
    public int spellCutInSortingOrder = 1700;
}

[Serializable]
public class BossDefinition : MidBossDefinition
{
    [Min(1)] public ushort hpGaugeCount = 1;
}

[Serializable]
public class StageWaveDefinition
{
    public ushort waveNumber = 1;
    public List<StageEnemyDefinition> enemies = new List<StageEnemyDefinition>();
}

[Serializable]
public class StageEnemyDefinition
{
    [StageId(StageIdKind.Enemy)] public ushort enemyId = 1;
    public long spawnIntervalFrames = 60;
    public float spawnX = 0f;
    public float spawnY = 0f;
    public StageEnemyMoveDirection moveDirection = StageEnemyMoveDirection.Down;
    [StageId(StageIdKind.EnemyBulletPrefab)] public ushort bulletPrefabId = 4;
    [StageId(StageIdKind.EnemyBulletPattern)] public ushort normalBulletMethodId = 1;
}

public enum StageEnemyMoveDirection : ushort
{
    Parallel = 1,
    UpRight = 2,
    UpLeft = 3,
    DownRight = 4,
    DownLeft = 5,
    Down = 6,
    Up = 7,
    DownMiddleRight = 8,
    DownMiddleLeft = 9,
    DownStop = 10
}
