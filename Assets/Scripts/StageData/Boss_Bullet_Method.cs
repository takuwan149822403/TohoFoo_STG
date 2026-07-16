using UnityEngine;

public static class Boss_Bullet_Method
{
    public static float GetFireInterval(int methodId)
    {
        switch (methodId)
        {
            case 1:
                return 0.65f;
            case 2:
                return 0.12f;
            case 3:
                return 0.45f;
            case 4:
                return 0.58f;
            case 5:
                return 1.25f;
            case 6:
                return 0.75f;
            case 7:
                return 1.1f;
            case 8:
                return 0.9f;
            case 9:
                return 0.7f;
            case 10:
                return 0.72f;
            case 11:
                return 4.5f;
            case 12:
                return 3f;
            default:
                return 0.7f;
        }
    }

    public static void Fire(BossA boss, int methodId)
    {
        switch (methodId)
        {
            case 1:
                boss.FireBossRotatingRing(18, 0f, 3.8f);
                boss.FireBossAimedFan(3, 12f, 4.9f);
                boss.PlayBossBulletSound();
                break;
            case 2:
                boss.FireBossSpiralPair(2, 4.6f);
                boss.PlayBossBulletSound();
                break;
            case 3:
                boss.FireBossRotatingRing(24, 0f, 4.4f);
                boss.FireBossAimedFan(5, 20f, 5.4f);
                boss.TryFireBossLaserCurtain(1.8f);
                break;
            case 4:
                boss.FireBossRotatingRing(20, 0f, 3.7f);
                boss.FireBossAimedFan(5, 10f, 4.7f);
                boss.PlayBossBulletSound();
                break;
            case 5:
                boss.FireBossOddWayWallBurst(7, 4, 9f, 3.9f, 0.09f);
                boss.FireBossRandomScatter(12, 2.1f, 3.6f);
                boss.PlayBossBulletSound();
                break;
            case 6:
                boss.FireBossFeatherField(4, 0.45f, 1.45f, 1.65f);
                boss.PlayBossBulletSound();
                break;
            case 7:
                boss.FireBossCornerCrossEvenWay(8, 42f, 3f, 0f, 0f);
                boss.PlayBossBulletSound();
                break;
            case 8:
                boss.FireBossCornerCrossEvenWay(10, 48f, 3.3f, 0.15f, 5f);
                boss.PlayBossBulletSound();
                break;
            case 9:
                boss.FireBossRandomScatter(8, 1.7f, 2.8f);
                boss.TryFireBossDiagonalLaserVolley(3.4f, 4, 3.5f);
                boss.PlayBossBulletSound();
                break;
            case 10:
                boss.FireBossCornerCrossEvenWay(12, 56f, 3.6f, -0.12f, 9f);
                boss.PlayBossBulletSound();
                break;
            case 11:
                boss.FireBossTransformingHawks(7, 2.8f, 0.38f, 3f);
                boss.PlayBossBulletSound();
                break;
            case 12:
                boss.FireBossEagleFormation(7, 3.2f, 0.85f);
                boss.PlayBossBulletSound();
                break;
            default:
                Debug.LogWarning($"Boss_Bullet_Method ID {methodId} is not registered.");
                break;
        }
    }
}
