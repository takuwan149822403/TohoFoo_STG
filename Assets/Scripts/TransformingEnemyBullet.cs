using System.Collections;
using UnityEngine;

public class TransformingEnemyBullet : MonoBehaviour
{
    private EnemyBullet sourceBullet;
    private EnemyBullet evolvedPrefab;
    private float travelSeconds;
    private float pauseSeconds;
    private Vector2 evolvedDirection;
    private float evolvedSpeed;
    private float evolvedLifeTime;
    private Sprite evolvedVisualSprite;
    private EnemyBullet radialBurstPrefab;
    private int radialBurstWayCount;
    private float radialBurstSpeed;
    private float radialBurstLifeTime;

    public void Configure(
        EnemyBullet source,
        EnemyBullet largePrefab,
        float travelDuration,
        float pauseDuration,
        Vector2 largeDirection,
        float largeSpeed,
        float largeLifeTime,
        Sprite largeVisualSprite = null)
    {
        sourceBullet = source;
        evolvedPrefab = largePrefab;
        travelSeconds = Mathf.Max(0f, travelDuration);
        pauseSeconds = Mathf.Max(0f, pauseDuration);
        evolvedDirection = largeDirection.sqrMagnitude > 0.0001f ? largeDirection.normalized : Vector2.down;
        evolvedSpeed = Mathf.Max(0f, largeSpeed);
        evolvedLifeTime = Mathf.Max(0.1f, largeLifeTime);
        evolvedVisualSprite = largeVisualSprite;
        StartCoroutine(TransformRoutine());
    }

    public void ConfigureRadialBurst(EnemyBullet bulletPrefab, int wayCount, float speed, float lifeTime)
    {
        radialBurstPrefab = bulletPrefab;
        radialBurstWayCount = Mathf.Max(2, wayCount);
        radialBurstSpeed = Mathf.Max(0f, speed);
        radialBurstLifeTime = Mathf.Max(0.1f, lifeTime);
    }

    private IEnumerator TransformRoutine()
    {
        if (travelSeconds > 0f)
        {
            yield return new WaitForSeconds(travelSeconds);
        }

        if (sourceBullet == null)
        {
            yield break;
        }

        sourceBullet.enabled = false;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
        }

        if (pauseSeconds > 0f)
        {
            yield return new WaitForSeconds(pauseSeconds);
        }

        if (evolvedPrefab != null)
        {
            EnemyBullet evolvedBullet = Instantiate(evolvedPrefab, transform.position, Quaternion.identity);
            if (evolvedVisualSprite != null)
            {
                SpriteRenderer evolvedRenderer = evolvedBullet.GetComponentInChildren<SpriteRenderer>();
                if (evolvedRenderer != null)
                {
                    // 大弾PrefabのTransform、DrawMode、表示寸法、Colliderはそのまま維持し、画像だけ替えます。
                    evolvedRenderer.sprite = evolvedVisualSprite;
                }
            }

            evolvedBullet.Initialize(evolvedDirection, evolvedSpeed, evolvedLifeTime);
        }

        FireRadialBurst();

        Destroy(gameObject);
    }

    private void FireRadialBurst()
    {
        if (radialBurstPrefab == null || radialBurstWayCount <= 0)
        {
            return;
        }

        float angleStep = 360f / radialBurstWayCount;
        // 偶数Wayなので真下を2発の間に置き、隙間を明確にします。
        float startAngle = -90f + angleStep * 0.5f;
        for (int i = 0; i < radialBurstWayCount; i++)
        {
            float radians = (startAngle + angleStep * i) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            EnemyBullet bullet = Instantiate(radialBurstPrefab, transform.position, Quaternion.identity);
            bullet.Initialize(direction, radialBurstSpeed, radialBurstLifeTime);
        }
    }
}
