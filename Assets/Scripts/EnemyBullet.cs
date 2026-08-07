using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    // Grazeエリアへ一度でも触れた通常弾かどうかです。
    [HideInInspector] public bool isGraze;

    public bool TryMarkGrazed()
    {
        if (isGraze)
        {
            return false;
        }

        isGraze = true;
        return true;
    }

    // Initialize前でも下方向に動くよう、デフォルト値を持たせています。
    private Vector2 moveDirection = Vector2.down;
    private float moveSpeed = 7.5f;
    private float moveStartTime;
    private float swayAmplitude;
    private float swayFrequency;
    private float swayPhase;
    // Rigidbody2Dが付いているPrefabでは物理更新、無いPrefabではTransform移動に切り替えます。
    private Rigidbody2D bulletRigidbody;

    public void Initialize(Vector2 direction, float speed, float lifeTime)
    {
        // Enemy側で決めた方向と速度で直進する弾として初期化します。
        moveDirection = direction.normalized;
        moveSpeed = GameDifficultyRuntime.ScaleBulletSpeed(speed);
        moveStartTime = Time.time;
        swayAmplitude = 0f;
        swayFrequency = 0f;
        swayPhase = 0f;
        transform.up = moveDirection;

        // 画面外に出た弾が残り続けないよう、一定時間後に自動で削除します。
        Destroy(gameObject, lifeTime);
    }

    public void InitializeDelayedSway(Vector2 direction, float speed, float lifeTime, float delaySeconds, float amplitude, float frequency, float phase)
    {
        Initialize(direction, speed, lifeTime);
        moveStartTime = Time.time + Mathf.Max(0f, delaySeconds);
        swayAmplitude = amplitude;
        swayFrequency = frequency;
        swayPhase = phase;
    }

    public void InitializeDelayed(Vector2 direction, float speed, float lifeTime, float delaySeconds)
    {
        // 設置後しばらく停止してから、指定方向へ直進する通常弾です。
        Initialize(direction, speed, lifeTime + Mathf.Max(0f, delaySeconds));
        moveStartTime = Time.time + Mathf.Max(0f, delaySeconds);
    }

    private void Awake()
    {
        bulletRigidbody = GetComponent<Rigidbody2D>();

        if (bulletRigidbody != null)
        {
            // Enemy側で決めた挙動を重力で崩さないようにします。
            bulletRigidbody.gravityScale = 0f;
        }
    }

    private void Update()
    {
        // Rigidbody2Dが無い弾でも動くように、Transform移動を保険として用意します。
        if (bulletRigidbody == null)
        {
            transform.position += (Vector3)(GetVelocity() * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (bulletRigidbody == null)
        {
            return;
        }

        // 物理更新に合わせて一定速度を設定し、弾を直線的に移動させます。
        bulletRigidbody.linearVelocity = GetVelocity();
    }

    private Vector2 GetVelocity()
    {
        if (Time.time < moveStartTime)
        {
            return Vector2.zero;
        }

        Vector2 velocity = moveDirection * moveSpeed;
        if (swayAmplitude != 0f && swayFrequency != 0f)
        {
            float wave = Mathf.Sin((Time.time - moveStartTime) * swayFrequency + swayPhase);
            velocity.x += wave * swayAmplitude;
        }

        return velocity;
    }

    private void OnDestroy()
    {
        EnemyBulletDestructionEffect.TrySpawn(this);
    }
}
