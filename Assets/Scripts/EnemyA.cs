using UnityEngine;

public class EnemyA : Enemy
{
    // EnemyBullet_Smallを撃つ間隔です。
    [SerializeField] private float bulletFireInterval = 1.2f;

    // Playerの移動速度を考慮して、遅すぎない程度にしたEnemyAの弾速です。
    [SerializeField] private float bulletSpeed = 7.5f;

    // 弾をEnemyの中心からどれだけ下にずらして生成するかを決めます。
    [SerializeField] private float bulletSpawnYOffset = -0.35f;

    // EnemyBulletが自動で消えるまでの時間です。
    [SerializeField] private float bulletLifeTime = 5f;

    // EnemyAが1秒ごとに上下左右へ移動する距離です。
    [SerializeField] private float enemyMoveStep = 1f;

    // EnemyAがランダム移動する間隔です。
    [SerializeField] private float enemyMoveInterval = 1f;

    // EnemyAをPlayerArea内のこのY座標以上に生成します。
    [SerializeField] private float spawnMinY = 3f;

    private float nextBulletFireTime;
    private float nextMoveTime;

    public override Vector3 GetSpawnPosition(Bounds playerAreaBounds)
    {
        float spawnX = Random.Range(playerAreaBounds.min.x, playerAreaBounds.max.x);
        float minY = Mathf.Min(Mathf.Max(spawnMinY, playerAreaBounds.min.y), playerAreaBounds.max.y);
        float spawnY = Random.Range(minY, playerAreaBounds.max.y);

        return new Vector3(spawnX, spawnY, 0f);
    }

    protected override void OnInitialized()
    {
        nextMoveTime = Time.time + enemyMoveInterval;
    }

    protected override void Update()
    {
        base.Update();
        if (UsesStageDefinition)
        {
            return;
        }

        TryFireAimedBullet();
    }

    protected override void MoveEnemy()
    {
        if (UsesStageDefinition)
        {
            base.MoveEnemy();
            return;
        }

        if (Time.time < nextMoveTime)
        {
            return;
        }

        transform.position += (Vector3)(GetRandomCardinalDirection() * enemyMoveStep);
        nextMoveTime = Time.time + enemyMoveInterval;
    }

    private void TryFireAimedBullet()
    {
        if (!HasTargetPlayer() || EnemyBulletPrefab == null)
        {
            return;
        }

        if (Time.time < nextBulletFireTime)
        {
            return;
        }

        FireAimedBullet();
        nextBulletFireTime = Time.time + bulletFireInterval;
    }

    private void FireAimedBullet()
    {
        // 発射した瞬間のPlayer HitBox位置へ向かう方向を計算します。
        Vector3 spawnPosition = transform.position + Vector3.up * bulletSpawnYOffset;
        Vector2 direction = TargetPlayer.AimTargetPosition - spawnPosition;

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        SpawnEnemyBullet(spawnPosition, direction, bulletSpeed, bulletLifeTime);
        PlayEnemyBulletSound();
    }

    private Vector2 GetRandomCardinalDirection()
    {
        int directionIndex = Random.Range(0, 4);

        switch (directionIndex)
        {
            case 0:
                return Vector2.up;
            case 1:
                return Vector2.down;
            case 2:
                return Vector2.left;
            default:
                return Vector2.right;
        }
    }
}
