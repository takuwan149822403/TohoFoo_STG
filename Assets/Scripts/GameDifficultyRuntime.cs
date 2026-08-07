using System.Collections.Generic;
using UnityEngine;

public static class GameDifficultyRuntime
{
    public const string SelectedDifficultyKey = "SelectedDifficulty";

    private static StageDifficultyDefinition activeProfile =
        StageDifficultyDefinition.CreateDefault(GameDifficultyLevel.Normal);

    public static GameDifficultyLevel SelectedDifficulty => (GameDifficultyLevel)Mathf.Clamp(
        PlayerPrefs.GetInt(SelectedDifficultyKey, (int)GameDifficultyLevel.Normal),
        (int)GameDifficultyLevel.Easy,
        (int)GameDifficultyLevel.Lunatic);

    public static int DifficultyRank => (int)SelectedDifficulty;
    public static bool IsNormalOrHigher => SelectedDifficulty >= GameDifficultyLevel.Normal;

    public static float BulletSpeedMultiplier => Mathf.Max(0.1f, activeProfile.bulletSpeedMultiplier);
    public static int EnemyWayCountBonus => activeProfile.enemyWayCountBonus;
    public static int BossWayCountBonus => activeProfile.bossWayCountBonus;
    public static int BossAdditionalBulletCount => Mathf.Max(0, activeProfile.bossAdditionalBulletCount);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeProfile()
    {
        activeProfile = StageDifficultyDefinition.CreateDefault(SelectedDifficulty);
    }

    public static void SetSelectedDifficulty(GameDifficultyLevel difficulty)
    {
        int clampedValue = Mathf.Clamp(
            (int)difficulty,
            (int)GameDifficultyLevel.Easy,
            (int)GameDifficultyLevel.Lunatic);
        PlayerPrefs.SetInt(SelectedDifficultyKey, clampedValue);
        PlayerPrefs.Save();
        activeProfile = StageDifficultyDefinition.CreateDefault((GameDifficultyLevel)clampedValue);
    }

    public static void Configure(StageDefinition stage)
    {
        GameDifficultyLevel selected = SelectedDifficulty;
        StageDifficultyDefinition resolved = FindProfile(stage != null ? stage.difficulties : null, selected);
        activeProfile = resolved ?? StageDifficultyDefinition.CreateDefault(selected);
    }

    public static float ScaleBulletSpeed(float speed)
    {
        return speed * BulletSpeedMultiplier;
    }

    public static float ScaleEnemyFireInterval(float interval)
    {
        return Mathf.Max(0.05f, interval * Mathf.Max(0.1f, activeProfile.enemyFireIntervalMultiplier));
    }

    public static float ScaleBossFireInterval(float interval)
    {
        return Mathf.Max(0.05f, interval * Mathf.Max(0.1f, activeProfile.bossFireIntervalMultiplier));
    }

    public static long ScaleEnemySpawnIntervalFrames(long frames)
    {
        double scaled = System.Math.Max(0L, frames) * System.Math.Max(0.1f, activeProfile.enemySpawnIntervalMultiplier);
        return (long)System.Math.Round(scaled);
    }

    public static int GetEnemySpawnCopies(int enemyIndex)
    {
        float multiplier = Mathf.Max(0.1f, activeProfile.enemyCountMultiplier);
        int before = Mathf.RoundToInt(Mathf.Max(0, enemyIndex) * multiplier);
        int after = Mathf.RoundToInt((Mathf.Max(0, enemyIndex) + 1) * multiplier);
        return Mathf.Max(0, after - before);
    }

    public static int AdjustEnemyWayCount(int baseCount)
    {
        return Mathf.Max(1, baseCount + EnemyWayCountBonus);
    }

    public static int AdjustBossWayCount(int baseCount)
    {
        return Mathf.Max(1, baseCount + BossWayCountBonus);
    }

    private static StageDifficultyDefinition FindProfile(
        List<StageDifficultyDefinition> profiles,
        GameDifficultyLevel difficulty)
    {
        if (profiles == null)
        {
            return null;
        }

        for (int i = 0; i < profiles.Count; i++)
        {
            StageDifficultyDefinition profile = profiles[i];
            if (profile != null && profile.difficulty == difficulty)
            {
                return profile;
            }
        }

        return null;
    }
}
