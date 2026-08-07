using UnityEngine;

public class EnemyLaserBullet : MonoBehaviour
{
    // Grazeエリアへ一度でも触れたレーザーかどうかです。
    [HideInInspector] public bool isGraze;

    // レーザーの見た目の太さです。
    [SerializeField] private float laserWidth = 0.12f;

    // レーザーの見た目の長さです。
    [SerializeField] private float laserLength = 3.5f;

    private Vector2 moveDirection = Vector2.down;
    private float moveSpeed = 5f;
    // Rigidbody2Dが付いているPrefabでは物理更新、無いPrefabではTransform移動に切り替えます。
    private Rigidbody2D laserRigidbody;

    public void Initialize(Vector2 direction, float speed, float lifeTime)
    {
        // Enemy側で決めた方向と速度で直進するレーザーとして初期化します。
        moveDirection = direction.normalized;
        moveSpeed = GameDifficultyRuntime.ScaleBulletSpeed(speed);

        if (moveDirection == Vector2.zero)
        {
            moveDirection = Vector2.down;
        }

        transform.up = moveDirection;
        // Prefabの見た目を、Inspectorで指定した太さと長さに合わせます。
        transform.localScale = new Vector3(laserWidth, laserLength, transform.localScale.z);

        // 画面外に出たレーザーが残り続けないよう、一定時間後に自動で削除します。
        Destroy(gameObject, lifeTime);
    }

    private void Awake()
    {
        laserRigidbody = GetComponent<Rigidbody2D>();

        if (laserRigidbody != null)
        {
            // Enemy側で決めた挙動を重力で崩さないようにします。
            laserRigidbody.gravityScale = 0f;
        }
    }

    private void Update()
    {
        // Rigidbody2Dが無いレーザーでも動くように、Transform移動を保険として用意します。
        if (laserRigidbody == null)
        {
            transform.position += (Vector3)(moveDirection * moveSpeed * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (laserRigidbody == null)
        {
            return;
        }

        // 物理更新に合わせて一定速度を設定し、レーザーを直線的に移動させます。
        laserRigidbody.linearVelocity = moveDirection * moveSpeed;
    }
}
