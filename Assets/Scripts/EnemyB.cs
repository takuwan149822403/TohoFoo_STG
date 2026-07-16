using UnityEngine;

public class EnemyB : Enemy
{
    // 全方位弾を撃つ間隔です。
    [SerializeField] private float bulletFireInterval = 1.5f;

    // 360度に均等配置する弾数です。奇数が指定された場合は偶数へ補正します。
    [SerializeField] private int bulletWayCount = 8;

    // EnemyBが発射する弾速です。
    [SerializeField] private float bulletSpeed = 5f;

    // EnemyBulletが自動で消えるまでの時間です。
    [SerializeField] private float bulletLifeTime = 5f;

    // 弾幕全体の角度をずらすための値です。
    [SerializeField] private float bulletAngleOffset = 0f;

    // EnemyBが決めた方向へ進む速度です。
    [SerializeField] private float moveSpeed = 1.5f;

    // Sinカーブの横揺れ幅です。
    [SerializeField] private float sineAmplitude = 0.7f;

    // Sinカーブの揺れの速さです。
    [SerializeField] private float sineFrequency = 2f;

    // PlayerAreaの下端から見て、この割合より上に発生します。
    [SerializeField, Range(0f, 1f)] private float spawnMinYRate = 0.55f;

    private float nextBulletFireTime;
    // 生成時の位置と進行方向を基準に、直進+横揺れ移動を計算します。
    private Vector3 moveStartPosition;
    private Vector2 moveDirection;
    private Vector2 sineDirection;
    private float moveStartTime;

    protected override void OnInitialized()
    {
        moveStartPosition = transform.position;
        moveStartTime = Time.time;
        moveDirection = Random.insideUnitCircle.normalized;

        if (moveDirection == Vector2.zero)
        {
            moveDirection = Vector2.down;
        }

        // 進行方向に対して直角の方向を作り、Sinカーブの横揺れに使います。
        sineDirection = new Vector2(-moveDirection.y, moveDirection.x);
    }

    public override Vector3 GetSpawnPosition(Bounds playerAreaBounds)
    {
        float spawnX = Random.Range(playerAreaBounds.min.x, playerAreaBounds.max.x);
        float minY = Mathf.Lerp(playerAreaBounds.min.y, playerAreaBounds.max.y, spawnMinYRate);
        float spawnY = Random.Range(minY, playerAreaBounds.max.y);

        return new Vector3(spawnX, spawnY, 0f);
    }

    protected override void Update()
    {
        base.Update();
        if (UsesStageDefinition)
        {
            return;
        }

        TryFireCircleBullets();
    }

    protected override void MoveEnemy()
    {
        if (UsesStageDefinition)
        {
            base.MoveEnemy();
            return;
        }

        // 開始位置からの経過時間で現在位置を再計算するため、フレーム落ちしても軌道が安定します。
        float elapsedTime = Time.time - moveStartTime;
        Vector2 forwardOffset = moveDirection * (moveSpeed * elapsedTime);
        Vector2 sineOffset = sineDirection * (Mathf.Sin(elapsedTime * sineFrequency) * sineAmplitude);

        transform.position = moveStartPosition + (Vector3)(forwardOffset + sineOffset);
    }

    private void TryFireCircleBullets()
    {
        if (EnemyBulletPrefab == null)
        {
            return;
        }

        if (Time.time < nextBulletFireTime)
        {
            return;
        }

        FireCircleBullets();
        nextBulletFireTime = Time.time + bulletFireInterval;
    }

    private void FireCircleBullets()
    {
        // 弾数を偶数にして、上下左右に対称な全方位弾にします。
        int wayCount = GetEvenWayCount();
        float angleStep = 360f / wayCount;
        Vector3 spawnPosition = transform.position;

        for (int i = 0; i < wayCount; i++)
        {
            float angle = bulletAngleOffset + angleStep * i;
            Vector2 direction = AngleToDirection(angle);
            SpawnEnemyBullet(spawnPosition, direction, bulletSpeed, bulletLifeTime);
        }

        PlayEnemyBulletSound();
    }

    private int GetEvenWayCount()
    {
        int wayCount = Mathf.Max(2, bulletWayCount);
        return wayCount % 2 == 0 ? wayCount : wayCount + 1;
    }

    private Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private void OnValidate()
    {
        // Inspectorで値を変更した瞬間に、最低値と偶数制約を反映します。
        bulletWayCount = Mathf.Max(2, bulletWayCount);

        if (bulletWayCount % 2 != 0)
        {
            bulletWayCount++;
        }
    }
}
