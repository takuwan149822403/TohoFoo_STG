using UnityEngine;
using UnityEngine.Serialization;

public class Enemy : MonoBehaviour
{
    protected virtual bool DestroyImmediatelyOnDefeat => true;
    // PlayerBulletが当たるたびに減る体力です。0以下になるとEnemyを削除します。
    [SerializeField] private int health = 3;

    // 撃破されたときに加算するスコアです。
    [SerializeField] private int scoreValue = 100;

    // このEnemyが発射する弾プレハブです。GameManagerから渡された場合はそちらを優先します。
    [SerializeField] private EnemyBullet enemyBulletPrefab;

    // 撃破されたときに落とす通常アイテムです。GameManagerから渡された場合はそちらを優先します。
    [FormerlySerializedAs("powerItemPrefab")]
    [SerializeField] private ItemBase defaultItemPrefab;

    // Enemyが活動できる範囲です。完全に外へ出たら削除します。
    [SerializeField] private Collider2D playerAreaCollider;

    private Player targetPlayer;
    private GameManager gameManager;
    // GameManagerからInitializeされたか、Startで自力初期化されたかを区別します。
    private bool isInitialized;
    // BossのHPバーなどで割合を出すため、開始時の体力を保持します。
    private int initialHealth;
    private bool usesStageDefinition;
    private Vector2 stageMoveDirection;
    private float stageMoveSpeed = 1.8f;
    [SerializeField, Range(0.1f, 1f)] private float middleDownMoveSpeedMultiplier = 0.72f;
    [SerializeField] private float middleDownExitY = 3f;
    private bool usesMiddleDownMove;
    private bool isMiddleDownExitingSide;
    private float middleDownExitDirectionX;
    private ushort stageNormalBulletMethodId;
    private float stageNextBulletTime;
    private float stageBulletInterval = 1.2f;
    private float stageBulletSpawnYOffset = -0.35f;

    // 派生Enemyからだけ使える参照です。publicにしないことで外部からの変更を防ぎます。
    protected Player TargetPlayer => targetPlayer;
    protected EnemyBullet EnemyBulletPrefab => enemyBulletPrefab;
    protected GameManager GameManager => gameManager;
    protected Collider2D PlayerAreaCollider => playerAreaCollider;
    protected float HealthRate => initialHealth > 0 ? Mathf.Clamp01(health / (float)initialHealth) : 0f;
    protected bool UsesStageDefinition => usesStageDefinition;
    public float CurrentHealthRate => HealthRate;
    public int CurrentHealth => health;
    public int InitialHealth => initialHealth;

    public virtual void Initialize(Player player, EnemyBullet bulletPrefab, GameManager ownerGameManager)
    {
        Initialize(player, bulletPrefab, null, ownerGameManager, playerAreaCollider);
    }

    public virtual void Initialize(Player player, EnemyBullet bulletPrefab, ItemBase itemPrefab, GameManager ownerGameManager, Collider2D moveAreaCollider)
    {
        // GameManagerから狙うPlayer、使用する弾/アイテムプレハブ、スコア通知先を受け取ります。
        targetPlayer = player;
        gameManager = ownerGameManager;
        playerAreaCollider = moveAreaCollider;

        if (bulletPrefab != null)
        {
            enemyBulletPrefab = bulletPrefab;
        }

        if (itemPrefab != null)
        {
            defaultItemPrefab = itemPrefab;
        }

        isInitialized = true;
        OnInitialized();
    }

    public virtual Vector3 GetSpawnPosition(Bounds playerAreaBounds)
    {
        return GetRandomPositionInsideBounds(playerAreaBounds);
    }

    public void ConfigureStageDefinition(StageEnemyDefinition enemyDefinition)
    {
        if (enemyDefinition == null)
        {
            return;
        }

        usesStageDefinition = true;
        stageMoveDirection = GetMoveVector(enemyDefinition.moveDirection);
        usesMiddleDownMove = enemyDefinition.moveDirection == StageEnemyMoveDirection.DownMiddleRight
            || enemyDefinition.moveDirection == StageEnemyMoveDirection.DownMiddleLeft;
        middleDownExitDirectionX = enemyDefinition.moveDirection == StageEnemyMoveDirection.DownMiddleLeft ? -1f : 1f;
        isMiddleDownExitingSide = false;
        stageNormalBulletMethodId = enemyDefinition.normalBulletMethodId;
        stageNextBulletTime = Time.time + stageBulletInterval;
    }

    public void SetHealthFromStage(int stageHealth)
    {
        if (stageHealth <= 0)
        {
            return;
        }

        health = stageHealth;
        initialHealth = health;
    }

    protected void SetCurrentHealthFromPercent(int healthPercent)
    {
        if (initialHealth <= 0)
        {
            return;
        }

        health = Mathf.Clamp(Mathf.CeilToInt(initialHealth * Mathf.Clamp01(healthPercent / 100f)), 0, initialHealth);
    }

    public bool TryGetAimDirection(Vector3 spawnPosition, out Vector2 direction)
    {
        direction = Vector2.down;
        if (!HasTargetPlayer())
        {
            return false;
        }

        direction = TargetPlayer.AimTargetPosition - spawnPosition;
        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        return true;
    }

    public EnemyBullet SpawnStageEnemyBullet(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime)
    {
        return SpawnEnemyBullet(spawnPosition, direction, speed, lifeTime);
    }

    public EnemyBullet SpawnStageEnemyBulletDelayed(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime, float delaySeconds)
    {
        if (EnemyBulletPrefab == null)
        {
            return null;
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(EnemyBulletPrefab, spawnPosition, Quaternion.identity);
        bullet.InitializeDelayed(direction, speed, lifeTime, delaySeconds);
        return bullet;
    }

    protected virtual void Awake()
    {
        initialHealth = health;
        Rigidbody2D enemyRigidbody = GetComponent<Rigidbody2D>();

        if (enemyRigidbody != null)
        {
            // スポーン位置に留まって射撃する敵なので、重力の影響を受けないようにします。
            enemyRigidbody.gravityScale = 0f;
        }
    }

    protected virtual void Update()
    {
        MoveEnemy();
        UpdateStageDefinitionBullet();

        if (ShouldDestroyOutsidePlayerArea())
        {
            DestroyIfCompletelyOutsidePlayerArea();
        }
    }

    protected virtual void Start()
    {
        if (isInitialized)
        {
            return;
        }

        // Prefab単体でSceneに置いた場合でも最低限動くよう、PlayerAreaを自力で探します。
        if (playerAreaCollider == null)
        {
            playerAreaCollider = FindPlayerAreaCollider();
        }

        isInitialized = true;
        OnInitialized();
    }

    protected virtual void OnInitialized()
    {
        // 派生クラスが初期化後のタイマー設定などを差し込むための空メソッドです。
    }

    protected virtual void MoveEnemy()
    {
        if (!usesStageDefinition)
        {
            return;
        }

        if (usesMiddleDownMove && !isMiddleDownExitingSide && transform.position.y <= middleDownExitY)
        {
            // Y=3付近へ到達した後は下降を止め、PlayerAreaの左右側面から退出します。
            Vector3 exitStartPosition = transform.position;
            exitStartPosition.y = middleDownExitY;
            transform.position = exitStartPosition;
            stageMoveDirection = new Vector2(middleDownExitDirectionX, 0f);
            isMiddleDownExitingSide = true;
        }

        float speedMultiplier = usesMiddleDownMove ? middleDownMoveSpeedMultiplier : 1f;
        transform.position += (Vector3)(stageMoveDirection * stageMoveSpeed * speedMultiplier * Time.deltaTime);
    }

    protected virtual bool ShouldDestroyOutsidePlayerArea()
    {
        // 通常Enemyは画面外へ完全に出たら削除します。Bossはfalseに上書きしています。
        return true;
    }

    protected bool HasTargetPlayer()
    {
        if (targetPlayer == null)
        {
            // Playerが被弾で再生成された後も、既存のEnemyが新しいPlayerを狙えるようにします。
            targetPlayer = FindAnyObjectByType<Player>();
        }

        return targetPlayer != null;
    }

    protected EnemyBullet SpawnEnemyBullet(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime)
    {
        if (enemyBulletPrefab == null)
        {
            return null;
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(enemyBulletPrefab, spawnPosition, Quaternion.identity);
        bullet.Initialize(direction, speed, lifeTime);
        return bullet;
    }

    protected void PlayEnemyBulletSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyBulletSe();
        }
    }

    public void PlayStageEnemyBulletSound()
    {
        PlayEnemyBulletSound();
    }

    protected void PlayEnemyLaserSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyLaserSe();
        }
    }

    private void DestroyIfCompletelyOutsidePlayerArea()
    {
        if (playerAreaCollider == null)
        {
            playerAreaCollider = FindPlayerAreaCollider();
        }

        if (playerAreaCollider == null)
        {
            return;
        }

        Bounds areaBounds = playerAreaCollider.bounds;

        // 見た目やCollider全体がPlayerAreaと交差しなくなったら削除します。
        if (TryGetOwnBounds(out Bounds enemyBounds))
        {
            if (!enemyBounds.Intersects(areaBounds))
            {
                Destroy(gameObject);
            }

            return;
        }

        if (!areaBounds.Contains(transform.position))
        {
            Destroy(gameObject);
        }
    }

    private bool TryGetOwnBounds(out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;

        // ColliderとRendererの両方を見ることで、当たり判定だけ/見た目だけのPrefabにも対応します。
        Collider2D[] colliders2D = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D targetCollider in colliders2D)
        {
            AddBounds(targetCollider.bounds, ref bounds, ref hasBounds);
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer targetRenderer in renderers)
        {
            AddBounds(targetRenderer.bounds, ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private Collider2D FindPlayerAreaCollider()
    {
        GameObject areaObject = GameObject.Find("PlayArea");
        if (areaObject == null)
        {
            areaObject = GameObject.Find("PlayerArea");
        }

        return areaObject != null ? areaObject.GetComponent<Collider2D>() : null;
    }

    protected Vector3 GetRandomPositionInsideBounds(Bounds bounds)
    {
        // PlayerArea内のランダムな場所を返します。派生クラスの出現位置計算でも使えます。
        float spawnX = Random.Range(bounds.min.x, bounds.max.x);
        float spawnY = Random.Range(bounds.min.y, bounds.max.y);

        return new Vector3(spawnX, spawnY, 0f);
    }

    private void UpdateStageDefinitionBullet()
    {
        if (!usesStageDefinition || stageNormalBulletMethodId == 0 || enemyBulletPrefab == null)
        {
            return;
        }

        if (Time.time < stageNextBulletTime)
        {
            return;
        }

        Vector3 spawnPosition = transform.position + Vector3.up * stageBulletSpawnYOffset;
        if (Enemy_Nomal_Bullet_Method.Fire(this, stageNormalBulletMethodId, spawnPosition, enemyBulletPrefab))
        {
            PlayEnemyBulletSound();
        }

        stageNextBulletTime = Time.time + stageBulletInterval;
    }

    private Vector2 GetMoveVector(StageEnemyMoveDirection direction)
    {
        switch (direction)
        {
            case StageEnemyMoveDirection.Parallel:
                return Vector2.right;
            case StageEnemyMoveDirection.UpRight:
                return new Vector2(1f, 1f).normalized;
            case StageEnemyMoveDirection.UpLeft:
                return new Vector2(-1f, 1f).normalized;
            case StageEnemyMoveDirection.DownRight:
                return new Vector2(1f, -1f).normalized;
            case StageEnemyMoveDirection.DownLeft:
                return new Vector2(-1f, -1f).normalized;
            case StageEnemyMoveDirection.DownMiddleRight:
                return new Vector2(0.45f, -1f).normalized;
            case StageEnemyMoveDirection.DownMiddleLeft:
                return new Vector2(-0.45f, -1f).normalized;
            case StageEnemyMoveDirection.Up:
                return Vector2.up;
            case StageEnemyMoveDirection.Down:
            default:
                return Vector2.down;
        }
    }

    private void AddBounds(Bounds newBounds, ref Bounds currentBounds, ref bool hasBounds)
    {
        if (!hasBounds)
        {
            currentBounds = newBounds;
            hasBounds = true;
            return;
        }

        currentBounds.Encapsulate(newBounds);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        PlayerBullet playerBullet = other.GetComponent<PlayerBullet>();

        if (playerBullet == null)
        {
            return;
        }

        // PlayerBulletが当たったら弾を消し、弾ごとの威力でEnemyの体力を減らします。
        Destroy(playerBullet.gameObject);
        TakeDamage(playerBullet.Damage);
    }

    protected virtual void TakeDamage(int damage)
    {
        health -= damage;

        if (health <= 0)
        {
            Defeat();
        }
    }

    protected virtual void Defeat()
    {
        if (!(this is BossA) && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyDefeatSe();
        }

        if (gameManager != null)
        {
            gameManager.AddScore(scoreValue);
            gameManager.OnEnemyDefeated(this);
        }

        DropItem();
        if (DestroyImmediatelyOnDefeat)
        {
            Destroy(gameObject);
        }
    }

    private void DropItem()
    {
        int dropCount = this is BossA ? 1 : 10;
        for (int i = 0; i < dropCount; i++)
        {
            ItemBase itemPrefab = gameManager != null
                ? gameManager.GetDropItemPrefab(this, defaultItemPrefab, i)
                : defaultItemPrefab;
            if (itemPrefab == null)
            {
                continue;
            }

            float angle = dropCount <= 1 ? 0f : Mathf.PI * 2f * i / dropCount;
            float radius = dropCount <= 1 ? 0f : (0.12f + 0.04f * (i % 3)) * 1.1f;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            Instantiate(itemPrefab, transform.position + offset, Quaternion.identity);
        }
    }

    protected void SetCurrentHealthValue(int nextHealth)
    {
        health = Mathf.Max(0, nextHealth);
    }
}
