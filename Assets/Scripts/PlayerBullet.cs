using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    // 進行方向は変えず、見た目とColliderだけへ加えるZ軸回転角です。
    [SerializeField] private float rotationOffsetDegrees;

    private Vector2 moveDirection = Vector2.up;
    private float moveSpeed = 12f;
    private int damage = 1;
    private bool destroysEnemyBullets;
    private Rigidbody2D bulletRigidbody;
    public int Damage => damage;

    public void Initialize(Vector2 direction, float speed, float lifeTime)
    {
        Initialize(direction, speed, lifeTime, 1, false);
    }

    public void Initialize(Vector2 direction, float speed, float lifeTime, int bulletDamage, bool canDestroyEnemyBullets)
    {
        // 生成元のPlayerから弾の進行方向、速度、生存時間を受け取ります。
        moveDirection = direction.normalized;
        moveSpeed = speed;
        damage = Mathf.Max(1, bulletDamage);
        destroysEnemyBullets = canDestroyEnemyBullets;
        transform.up = moveDirection;
        transform.Rotate(0f, 0f, rotationOffsetDegrees, Space.Self);

        // 画面外に出た弾が残り続けないよう、一定時間後に自動で削除します。
        Destroy(gameObject, lifeTime);
    }

    private void Awake()
    {
        bulletRigidbody = GetComponent<Rigidbody2D>();

        if (bulletRigidbody != null)
        {
            // 垂直にまっすぐ飛ばしたいので、重力の影響を受けないようにします。
            bulletRigidbody.gravityScale = 0f;
        }
    }

    private void Update()
    {
        // Rigidbody2Dが無い弾でも動くように、Transform移動を保険として用意します。
        if (bulletRigidbody == null)
        {
            transform.position += (Vector3)(moveDirection * moveSpeed * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (bulletRigidbody == null)
        {
            return;
        }

        // 物理更新に合わせて一定速度を設定し、弾を直線的に移動させます。
        bulletRigidbody.linearVelocity = moveDirection * moveSpeed;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!destroysEnemyBullets)
        {
            return;
        }

        EnemyBullet enemyBullet = other.GetComponent<EnemyBullet>();
        if (enemyBullet == null || other.GetComponent<EnemyLaserBullet>() != null)
        {
            return;
        }

        Destroy(enemyBullet.gameObject);
    }
}
