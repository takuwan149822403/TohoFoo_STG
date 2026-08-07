using UnityEngine;

public static class Enemy_Nomal_Bullet_Method
{
    private const int OddRadialWayCount = 9;
    private const int EvenRadialWayCount = 10;
    private const float AimedSpeed = 6f;
    private const float ThreeWaySpeed = 5.5f;
    private const float FiveWaySpeed = 5f;
    private const float RadialSpeed = 4.6f;
    private const float MissAimSpeed = 5.5f;
    private const float MissAimXOffset = 0.8f;
    private const float DelayedFireSeconds = 0.45f;
    // ID 12～22は道中の主軸となる低速弾。速度を抑え、発射間隔を詰めて「見て避ける」密度を作ります。
    private const float SlowSpeedMultiplier = 0.45f;
    private const float SlowFireIntervalMultiplier = 0.75f;
    private const ushort SlowAimedThreeWayLaserMethodId = 23;
    private const ushort AimedOneWayLaserMethodId = 24;
    private const ushort RadialNineWayLaserMethodId = 25;
    private const float SlowLaserSpeed = 2f;
    private const float NormalLaserSpeed = 4f;
    private const float LaserLifeTime = 5f;

    public static bool IsLaserMethod(ushort methodId)
    {
        return methodId >= SlowAimedThreeWayLaserMethodId
            && methodId <= RadialNineWayLaserMethodId;
    }

    public static float GetFireInterval(ushort methodId, float defaultInterval)
    {
        float interval;
        // 全方位レーザーは1体でも密度が高いため、他の弾幕の半分の頻度にします。
        if (methodId == RadialNineWayLaserMethodId)
        {
            interval = Mathf.Max(0.1f, defaultInterval * 2f);
        }
        else if (methodId >= 12 && methodId <= 22)
        {
            interval = Mathf.Max(0.1f, defaultInterval * SlowFireIntervalMultiplier);
        }
        else
        {
            interval = Mathf.Max(0.1f, defaultInterval);
        }

        return GameDifficultyRuntime.ScaleEnemyFireInterval(interval);
    }

    public static bool Fire(Enemy enemy, ushort methodId, Vector3 spawnPosition, EnemyBullet bulletPrefab)
    {
        switch (methodId)
        {
            case 0:
                return false;
            case 1:
                return FireAimed(enemy, spawnPosition, AimedSpeed);
            case 2:
                return FireWay(enemy, spawnPosition, 3, 18f, ThreeWaySpeed);
            case 3:
                return FireWay(enemy, spawnPosition, 5, 16f, FiveWaySpeed);
            case 4:
                return FireRadial(enemy, spawnPosition, OddRadialWayCount, RadialSpeed, 0f);
            case 5:
                return FireRadial(enemy, spawnPosition, EvenRadialWayCount, RadialSpeed, 0f);
            case 6:
                return FireMissAim(enemy, spawnPosition, MissAimXOffset, MissAimSpeed, 0f);
            case 7:
                return FireMissAim(enemy, spawnPosition, -MissAimXOffset, MissAimSpeed, 0f);
            case 8:
                return FireRadial(enemy, spawnPosition, OddRadialWayCount, RadialSpeed, DelayedFireSeconds);
            case 9:
                return FireRadial(enemy, spawnPosition, EvenRadialWayCount, RadialSpeed, DelayedFireSeconds);
            case 10:
                return FireMissAim(enemy, spawnPosition, MissAimXOffset, MissAimSpeed, DelayedFireSeconds);
            case 11:
                return FireMissAim(enemy, spawnPosition, -MissAimXOffset, MissAimSpeed, DelayedFireSeconds);
            case 12:
                return FireAimed(enemy, spawnPosition, AimedSpeed * SlowSpeedMultiplier);
            case 13:
                return FireWay(enemy, spawnPosition, 3, 18f, ThreeWaySpeed * SlowSpeedMultiplier);
            case 14:
                return FireWay(enemy, spawnPosition, 5, 16f, FiveWaySpeed * SlowSpeedMultiplier);
            case 15:
                return FireRadial(enemy, spawnPosition, OddRadialWayCount, RadialSpeed * SlowSpeedMultiplier, 0f);
            case 16:
                return FireRadial(enemy, spawnPosition, EvenRadialWayCount, RadialSpeed * SlowSpeedMultiplier, 0f);
            case 17:
                return FireMissAim(enemy, spawnPosition, MissAimXOffset, MissAimSpeed * SlowSpeedMultiplier, 0f);
            case 18:
                return FireMissAim(enemy, spawnPosition, -MissAimXOffset, MissAimSpeed * SlowSpeedMultiplier, 0f);
            case 19:
                return FireRadial(enemy, spawnPosition, OddRadialWayCount, RadialSpeed * SlowSpeedMultiplier, DelayedFireSeconds);
            case 20:
                return FireRadial(enemy, spawnPosition, EvenRadialWayCount, RadialSpeed * SlowSpeedMultiplier, DelayedFireSeconds);
            case 21:
                return FireMissAim(enemy, spawnPosition, MissAimXOffset, MissAimSpeed * SlowSpeedMultiplier, DelayedFireSeconds);
            case 22:
                return FireMissAim(enemy, spawnPosition, -MissAimXOffset, MissAimSpeed * SlowSpeedMultiplier, DelayedFireSeconds);
            case SlowAimedThreeWayLaserMethodId:
                return FireLaserWay(enemy, spawnPosition, 3, 18f, SlowLaserSpeed);
            case AimedOneWayLaserMethodId:
                return FireLaserWay(enemy, spawnPosition, 1, 0f, NormalLaserSpeed);
            case RadialNineWayLaserMethodId:
                return FireRadialLaser(enemy, spawnPosition, OddRadialWayCount, NormalLaserSpeed);
            default:
                Debug.LogWarning($"Enemy_Nomal_Bullet_Method ID {methodId} is not registered.");
                return false;
        }
    }

    private static bool FireAimed(Enemy enemy, Vector3 spawnPosition, float speed)
    {
        if (!enemy.TryGetAimDirection(spawnPosition, out Vector2 direction))
        {
            return false;
        }

        enemy.SpawnStageEnemyBullet(spawnPosition, direction, speed, 5f);
        return true;
    }

    private static bool FireWay(Enemy enemy, Vector3 spawnPosition, int wayCount, float angleStep, float speed)
    {
        wayCount = GameDifficultyRuntime.AdjustEnemyWayCount(wayCount);
        if (!enemy.TryGetAimDirection(spawnPosition, out Vector2 baseDirection))
        {
            baseDirection = Vector2.down;
        }

        float baseAngle = DirectionToAngle(baseDirection);
        float startAngle = baseAngle - angleStep * (wayCount - 1) * 0.5f;

        for (int i = 0; i < wayCount; i++)
        {
            enemy.SpawnStageEnemyBullet(spawnPosition, AngleToDirection(startAngle + angleStep * i), speed, 5f);
        }

        return true;
    }

    private static bool FireRadial(Enemy enemy, Vector3 spawnPosition, int wayCount, float speed, float delaySeconds)
    {
        wayCount = GameDifficultyRuntime.AdjustEnemyWayCount(wayCount);
        float angleStep = 360f / Mathf.Max(1, wayCount);
        // 奇数wayは真下に1発、偶数wayは真下を2発の間に置き、見た目の差を明確にします。
        float startAngle = wayCount % 2 == 0 ? -90f + angleStep * 0.5f : -90f;

        for (int i = 0; i < wayCount; i++)
        {
            Vector2 direction = AngleToDirection(startAngle + angleStep * i);
            SpawnBullet(enemy, spawnPosition, direction, speed, delaySeconds);
        }

        return true;
    }

    private static bool FireMissAim(Enemy enemy, Vector3 spawnPosition, float targetXOffset, float speed, float delaySeconds)
    {
        if (!enemy.TryGetAimDirection(spawnPosition, out Vector2 playerDirection))
        {
            return false;
        }

        // TryGetAimDirectionで得たPlayer位置にXオフセットを加え、発射時点の自機位置を外します。
        Vector2 direction = playerDirection + Vector2.right * targetXOffset;
        SpawnBullet(enemy, spawnPosition, direction.normalized, speed, delaySeconds);
        return true;
    }

    private static void SpawnBullet(Enemy enemy, Vector3 spawnPosition, Vector2 direction, float speed, float delaySeconds)
    {
        if (delaySeconds > 0f)
        {
            enemy.SpawnStageEnemyBulletDelayed(spawnPosition, direction, speed, 5f, delaySeconds);
            return;
        }

        enemy.SpawnStageEnemyBullet(spawnPosition, direction, speed, 5f);
    }

    private static bool FireLaserWay(
        Enemy enemy,
        Vector3 spawnPosition,
        int wayCount,
        float angleStep,
        float speed)
    {
        wayCount = GameDifficultyRuntime.AdjustEnemyWayCount(wayCount);
        if (!enemy.TryGetAimDirection(spawnPosition, out Vector2 baseDirection))
        {
            baseDirection = Vector2.down;
        }

        float baseAngle = DirectionToAngle(baseDirection);
        float startAngle = baseAngle - angleStep * (wayCount - 1) * 0.5f;
        bool fired = false;
        for (int i = 0; i < wayCount; i++)
        {
            Vector2 direction = AngleToDirection(startAngle + angleStep * i);
            fired |= enemy.SpawnStageEnemyLaser(spawnPosition, direction, speed, LaserLifeTime);
        }

        return fired;
    }

    private static bool FireRadialLaser(
        Enemy enemy,
        Vector3 spawnPosition,
        int wayCount,
        float speed)
    {
        wayCount = GameDifficultyRuntime.AdjustEnemyWayCount(wayCount);
        float angleStep = 360f / Mathf.Max(1, wayCount);
        bool fired = false;
        for (int i = 0; i < wayCount; i++)
        {
            Vector2 direction = AngleToDirection(-90f + angleStep * i);
            fired |= enemy.SpawnStageEnemyLaser(spawnPosition, direction, speed, LaserLifeTime);
        }

        return fired;
    }

    private static Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private static float DirectionToAngle(Vector2 direction)
    {
        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
