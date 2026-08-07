using UnityEngine;

public class EnemyC : Enemy
{
    // EnemyBullet_Laserを撃つ間隔です。
    [SerializeField] private float laserFireInterval = 2f;

    // EnemyCが発射するレーザー弾プレハブです。
    [SerializeField] private EnemyLaserBullet laserBulletPrefab;

    // レーザーの移動速度です。
    [SerializeField] private float laserSpeed = 4f;

    // レーザーが自動で消えるまでの時間です。
    [SerializeField] private float laserLifeTime = 4f;

    // EnemyCの中心からどれだけ下にずらしてレーザーを生成するかを決めます。
    [SerializeField] private float laserSpawnYOffset = -0.55f;

    // PlayerAreaの下端から見て、この割合より上に発生します。
    [SerializeField, Range(0f, 1f)] private float spawnMinYRate = 0.65f;

    private float nextLaserFireTime;

    public override Vector3 GetSpawnPosition(Bounds playerAreaBounds)
    {
        float spawnX = Random.Range(playerAreaBounds.min.x, playerAreaBounds.max.x);
        float minY = Mathf.Lerp(playerAreaBounds.min.y, playerAreaBounds.max.y, spawnMinYRate);
        float spawnY = Random.Range(minY, playerAreaBounds.max.y);

        return new Vector3(spawnX, spawnY, 0f);
    }

    protected override void OnInitialized()
    {
        // 生成直後に即レーザーを撃たず、最初の発射まで少し待たせます。
        nextLaserFireTime = Time.time + laserFireInterval;
    }

    protected override void Update()
    {
        base.Update();
        if (UsesStageDefinition)
        {
            return;
        }

        TryFireLaser();
    }

    private void TryFireLaser()
    {
        if (laserBulletPrefab == null)
        {
            return;
        }

        if (Time.time < nextLaserFireTime)
        {
            return;
        }

        FireLaser();
        nextLaserFireTime = Time.time + laserFireInterval;
    }

    private void FireLaser()
    {
        // EnemyCの下側から、まっすぐ下へ進むレーザーを生成します。
        Vector3 spawnPosition = transform.position + Vector3.up * laserSpawnYOffset;
        EnemyLaserBullet laser = Instantiate(laserBulletPrefab, spawnPosition, Quaternion.identity);
        laser.Initialize(Vector2.down, laserSpeed, laserLifeTime);
        PlayEnemyLaserSound();
    }

    public override bool SpawnStageEnemyLaser(
        Vector3 spawnPosition,
        Vector2 direction,
        float speed,
        float lifeTime)
    {
        if (laserBulletPrefab == null)
        {
            return false;
        }

        EnemyLaserBullet laser = Instantiate(laserBulletPrefab, spawnPosition, Quaternion.identity);
        laser.Initialize(direction, speed, lifeTime);
        return true;
    }
}
