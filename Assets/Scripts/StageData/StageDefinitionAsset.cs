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
    public MidBossDefinition midBoss = new MidBossDefinition();
    public BossDefinition boss = new BossDefinition();
    public List<StageWaveDefinition> waves = new List<StageWaveDefinition>();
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
    DownMiddleLeft = 9
}
