using UnityEngine;

public enum MidClassEnemyPatternId
{
    SolarFan = 1,
    LunarRing = 2,
    FeastBurst = 3
}

// 通常ザコ用Enemy_Nomal_Bullet_Methodとは独立した、中型ザコ専用の弾幕管理です。
public static class MidClassEnemyBulletPattern
{
    public static float GetFireInterval(MidClassEnemyPatternId patternId)
    {
        switch (patternId)
        {
            case MidClassEnemyPatternId.SolarFan:
                return 1.35f;
            case MidClassEnemyPatternId.LunarRing:
                return 1.55f;
            case MidClassEnemyPatternId.FeastBurst:
                return 1.75f;
            default:
                return 1.5f;
        }
    }

    public static void Fire(MidClassEnemy enemy, MidClassEnemyPatternId patternId, int volleyIndex)
    {
        if (enemy == null)
        {
            return;
        }

        switch (patternId)
        {
            case MidClassEnemyPatternId.SolarFan:
                FireSolarFan(enemy, volleyIndex);
                break;
            case MidClassEnemyPatternId.LunarRing:
                FireLunarRing(enemy, volleyIndex);
                break;
            case MidClassEnemyPatternId.FeastBurst:
                FireFeastBurst(enemy, volleyIndex);
                break;
        }

        enemy.PlayStageEnemyBulletSound();
    }

    private static void FireSolarFan(MidClassEnemy enemy, int volleyIndex)
    {
        if (!enemy.TryGetAimDirection(enemy.BulletOrigin, out Vector2 aimedDirection))
        {
            return;
        }

        float sway = Mathf.Sin(volleyIndex * 0.7f) * 5f;
        for (int lane = -3; lane <= 3; lane++)
        {
            Vector2 direction = Rotate(aimedDirection, sway + lane * 9f);
            float speed = 2.25f + (Mathf.Abs(lane) % 2) * 0.28f;
            enemy.SpawnStageEnemyBullet(enemy.BulletOrigin, direction, speed, 8f);
        }
    }

    private static void FireLunarRing(MidClassEnemy enemy, int volleyIndex)
    {
        const int wayCount = 12;
        float angleOffset = volleyIndex * 11f;
        for (int way = 0; way < wayCount; way++)
        {
            float angle = angleOffset + way * (360f / wayCount);
            float speed = way % 2 == 0 ? 1.75f : 2.05f;
            enemy.SpawnStageEnemyBullet(
                enemy.BulletOrigin,
                AngleToDirection(angle),
                speed,
                8.5f);
        }

        if (volleyIndex % 2 == 1
            && enemy.TryGetAimDirection(enemy.BulletOrigin, out Vector2 aimedDirection))
        {
            enemy.SpawnStageEnemyBullet(enemy.BulletOrigin, aimedDirection, 2.7f, 7f);
        }
    }

    private static void FireFeastBurst(MidClassEnemy enemy, int volleyIndex)
    {
        if (enemy.TryGetAimDirection(enemy.BulletOrigin, out Vector2 aimedDirection))
        {
            for (int lane = -2; lane <= 2; lane++)
            {
                Vector2 direction = Rotate(aimedDirection, lane * 12f);
                enemy.SpawnStageEnemyBullet(enemy.BulletOrigin, direction, 2.2f, 8f);
                enemy.SpawnStageEnemyBullet(enemy.BulletOrigin, direction, 3.05f, 6.5f);
            }
        }

        if (volleyIndex % 3 != 2)
        {
            return;
        }

        const int wayCount = 8;
        float angleOffset = volleyIndex * 7f;
        for (int way = 0; way < wayCount; way++)
        {
            enemy.SpawnStageEnemyBullet(
                enemy.BulletOrigin,
                AngleToDirection(angleOffset + way * (360f / wayCount)),
                1.65f,
                9f);
        }
    }

    private static Vector2 Rotate(Vector2 direction, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float cosine = Mathf.Cos(radians);
        float sine = Mathf.Sin(radians);
        return new Vector2(
            direction.x * cosine - direction.y * sine,
            direction.x * sine + direction.y * cosine).normalized;
    }

    private static Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }
}
