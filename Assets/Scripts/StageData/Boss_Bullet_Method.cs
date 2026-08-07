using UnityEngine;

public static class Boss_Bullet_Method
{
    public readonly struct BulletDesign
    {
        public readonly ushort PrimaryPrefabId;
        public readonly ushort SecondaryPrefabId;
        public readonly ushort LargePrefabId;

        public BulletDesign(ushort primaryPrefabId, ushort secondaryPrefabId, ushort largePrefabId = 0)
        {
            PrimaryPrefabId = primaryPrefabId;
            SecondaryPrefabId = secondaryPrefabId;
            LargePrefabId = largePrefabId;
        }
    }

    public static float GetFireInterval(int methodId)
    {
        float interval;
        switch (methodId)
        {
            case 1:
                interval = 0.65f;
                break;
            case 2:
                interval = 0.12f;
                break;
            case 3:
                interval = 0.45f;
                break;
            case 4:
                interval = 0.58f;
                break;
            case 5:
                interval = 1.25f;
                break;
            case 6:
                interval = 0.75f;
                break;
            case 7:
                interval = 1.1f;
                break;
            case 8:
                interval = 0.9f;
                break;
            case 9:
                interval = 0.7f;
                break;
            case 10:
                interval = 0.72f;
                break;
            case 11:
                interval = 4.5f;
                break;
            case 12:
                interval = 3f;
                break;
            case 13:
                interval = 4.6f;
                break;
            case 14:
                interval = 4.2f;
                break;
            case 15:
                interval = 1.25f;
                break;
            case 16:
                // 画面内に残る波形レーザーの本数を従来の約75%へ抑えます。
                interval = 1.92f;
                break;
            case 17:
                interval = 0.82f;
                break;
            case 18:
                interval = 4.8f;
                break;
            case 19:
                // 7発で作る弾壁同士の間隔を従来の1.5倍に広げます。
                interval = 0.165f;
                break;
            case 20:
                // 5球の調合ルーチン（約9.6秒）が終わってから次巡を開始します。
                interval = 10.2f;
                break;
            case 21:
                interval = 0.78f;
                break;
            default:
                interval = 0.7f;
                break;
        }

        return GameDifficultyRuntime.ScaleBossFireInterval(interval);
    }

    public static void Fire(BossA boss, int methodId)
    {
        BulletDesign design = GetBulletDesign(methodId);
        boss.ConfigureBossBulletDesign(
            methodId,
            design.PrimaryPrefabId,
            design.SecondaryPrefabId,
            design.LargePrefabId);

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
                boss.FireBossCornerCrossEvenWay(8, 42f, 3f, 0f);
                boss.PlayBossBulletSound();
                break;
            case 8:
                boss.FireBossCornerCrossEvenWay(10, 48f, 3.3f, 0.15f);
                boss.PlayBossBulletSound();
                break;
            case 9:
                boss.FireBossRandomScatter(8, 1.7f, 2.8f);
                boss.TryFireBossDiagonalLaserVolley(3.4f, 4, 3.5f);
                boss.PlayBossBulletSound();
                break;
            case 10:
                boss.FireBossCornerCrossEvenWay(12, 56f, 3.6f, -0.12f);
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
            case 13:
                boss.FireBossRekkaRainLaser();
                break;
            case 14:
                boss.FireBossPiledStone();
                break;
            case 15:
                boss.FireBossUltrasonicRing(false);
                break;
            case 16:
                boss.FireBossWaveformRadar();
                break;
            case 17:
                boss.FireBossUltrasonicRing(true);
                break;
            case 18:
                boss.FireBossRadarGrid();
                break;
            case 19:
                boss.FireBossRiceWinder();
                break;
            case 20:
                boss.FireBossRevivalRecipe();
                break;
            case 21:
                boss.FireBossPathogenCarriers();
                break;
            default:
                Debug.LogWarning($"Boss_Bullet_Method ID {methodId} is not registered.");
                break;
        }

        boss.TryFireBossCFrontRestrictionSpark(methodId);

        int additionalBulletCount = GameDifficultyRuntime.BossAdditionalBulletCount;
        if (additionalBulletCount > 0)
        {
            boss.FireBossDifficultyAddition(methodId, additionalBulletCount);
        }
    }

    public static BulletDesign GetBulletDesign(int methodId)
    {
        switch (methodId)
        {
            // Stage1（秋山）：小弾は暗い赤を避け、金・橙・桃・真珠色を中心にします。
            case 1:
                return new BulletDesign(1072, 1052);
            case 2:
                return new BulletDesign(1088, 1124);
            case 3:
                return new BulletDesign(1116, 1160);
            case 4:
                return new BulletDesign(1148, 1056);
            case 5:
                // 壁状7Wayは羽ではなく、輪郭が読みやすい金・赤のReal中弾を交互に使います。
                return new BulletDesign(1189, 1201);
            case 6:
                // ID6は羽が舞う弾幕なので、Bossに設定した羽弾を維持します。
                return new BulletDesign(0, 0);

            // Stage2（湖）：小弾でも輪郭が沈まないシアン・ミント・白を中心にします。
            case 7:
                return new BulletDesign(1040, 1048);
            case 8:
                return new BulletDesign(1068, 1104);
            case 9:
                return new BulletDesign(1084, 1212);
            case 10:
                return new BulletDesign(1104, 1120);
            case 11:
                // 小弾・変化時の放射弾・変化後の大弾を分け、変化後は装飾付きシアン大弾にします。
                return new BulletDesign(1140, 1048, 1142);
            case 12:
                return new BulletDesign(1176, 1212);

            // Stage3中ボス・久石烈華。石柱は専用Prefab、降下弾は暖色の米粒系を使います。
            case 13:
                return new BulletDesign(1188, 1200);
            case 14:
                return new BulletDesign(1192, 1204);

            // Stage3 BossC・山紫響。超音波と通信機器の紫を基調に、
            // 復活液だけ暗色→発光色へ切り替えられる組み合わせにします。
            case 15:
                return new BulletDesign(1060, 1040);
            case 16:
                return new BulletDesign(1164, 1128);
            case 17:
                return new BulletDesign(1076, 1060);
            case 18:
                // 碁盤レーザーへ重ねる自機狙いは輪郭の明瞭なReal中弾を使います。
                return new BulletDesign(1209, 1208);
            case 19:
                // 7Wayでも列を追いやすいよう、両色とも小弾からReal中弾へ上げます。
                return new BulletDesign(1197, 1209);
            case 20:
                return new BulletDesign(1208, 1140, 1209);
            case 21:
                // 基本弾は小弾のまま維持し、難易度追加分だけ大玉へ差し替えます。
                return new BulletDesign(1136, 1164, 1142);
            default:
                return new BulletDesign(0, 0);
        }
    }
}
