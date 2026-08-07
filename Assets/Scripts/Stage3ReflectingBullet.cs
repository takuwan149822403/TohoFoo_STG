using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyBullet))]
public sealed class Stage3ReflectingBullet : MonoBehaviour
{
    private EnemyBullet sourceBullet;
    private Rigidbody2D bulletRigidbody;
    private Vector2 velocity;
    private float minimumX;
    private float maximumX;
    private int remainingReflections;
    private bool isConfigured;

    public Vector2 Velocity => velocity;
    public int RemainingReflections => remainingReflections;
    public EnemyBullet SourceBullet => sourceBullet;

    /// <summary>
    /// Takes movement ownership from EnemyBullet and moves the projectile manually.
    /// reflectionCount is clamped to the Stage 3 rule of zero or one reflection.
    /// Do not call EnemyBullet.Initialize on the same instance.
    /// </summary>
    public void Configure(Vector2 initialVelocity, Bounds movementBounds, int reflectionCount, float lifeTime)
    {
        CacheComponents();
        DisableOriginalMovement();

        velocity = initialVelocity;
        remainingReflections = Mathf.Clamp(reflectionCount, 0, 1);

        float colliderHalfWidth = GetColliderHalfWidth();
        minimumX = movementBounds.min.x + colliderHalfWidth;
        maximumX = movementBounds.max.x - colliderHalfWidth;
        if (minimumX > maximumX)
        {
            minimumX = movementBounds.center.x;
            maximumX = movementBounds.center.x;
        }

        FaceVelocity();
        isConfigured = true;
        Destroy(gameObject, Mathf.Max(0.01f, lifeTime));
    }

    private void Awake()
    {
        CacheComponents();
        DisableOriginalMovement();
    }

    private void Update()
    {
        if (!isConfigured || bulletRigidbody != null)
        {
            return;
        }

        Vector2 nextPosition = StepPosition(transform.position, Time.deltaTime);
        transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);
    }

    private void FixedUpdate()
    {
        if (!isConfigured || bulletRigidbody == null)
        {
            return;
        }

        Vector2 nextPosition = StepPosition(bulletRigidbody.position, Time.fixedDeltaTime);
        bulletRigidbody.MovePosition(nextPosition);
    }

    private void CacheComponents()
    {
        if (sourceBullet == null)
        {
            sourceBullet = GetComponent<EnemyBullet>();
        }

        if (bulletRigidbody == null)
        {
            bulletRigidbody = GetComponent<Rigidbody2D>();
        }
    }

    private void DisableOriginalMovement()
    {
        if (sourceBullet != null)
        {
            sourceBullet.enabled = false;
        }

        if (bulletRigidbody != null)
        {
            bulletRigidbody.gravityScale = 0f;
            bulletRigidbody.linearVelocity = Vector2.zero;
            bulletRigidbody.angularVelocity = 0f;
        }
    }

    private Vector2 StepPosition(Vector2 currentPosition, float deltaTime)
    {
        Vector2 nextPosition = currentPosition + velocity * deltaTime;
        if (remainingReflections <= 0 || Mathf.Abs(velocity.x) <= Mathf.Epsilon)
        {
            return nextPosition;
        }

        if (velocity.x < 0f && nextPosition.x <= minimumX)
        {
            float overshoot = minimumX - nextPosition.x;
            nextPosition.x = minimumX + overshoot;
            velocity.x = Mathf.Abs(velocity.x);
            remainingReflections--;
            FaceVelocity();
        }
        else if (velocity.x > 0f && nextPosition.x >= maximumX)
        {
            float overshoot = nextPosition.x - maximumX;
            nextPosition.x = maximumX - overshoot;
            velocity.x = -Mathf.Abs(velocity.x);
            remainingReflections--;
            FaceVelocity();
        }

        return nextPosition;
    }

    private float GetColliderHalfWidth()
    {
        float halfWidth = 0f;
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D bulletCollider in colliders)
        {
            if (bulletCollider != null && bulletCollider.enabled)
            {
                halfWidth = Mathf.Max(halfWidth, bulletCollider.bounds.extents.x);
            }
        }

        return halfWidth;
    }

    private void FaceVelocity()
    {
        if (velocity.sqrMagnitude > 0.0001f)
        {
            transform.up = velocity.normalized;
        }
    }
}
