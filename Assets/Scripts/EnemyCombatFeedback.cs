using UnityEngine;

/// <summary>
/// 通常・中型敵の短い被弾フラッシュと、撃破時のSprite残光を担当します。
/// 敌ごとのMaterial生成は行わず、残光も同時数を制限します。
/// </summary>
public sealed class EnemyCombatFeedback : MonoBehaviour
{
    public const float HitFlashDurationSeconds = 0.065f;

    private const float AfterimageDurationSeconds = 0.2f;
    private const float AfterimageEndScale = 1.42f;
    private const int MaximumConcurrentAfterimages = 48;
    private static readonly Color HitFlashColor = new Color(1.75f, 1.35f, 0.65f, 1f);

    private static int activeAfterimageCount;

    private SpriteRenderer effectRenderer;
    private Sprite spriteSnapshot;
    private Vector3 startScale;
    private Color startColor;
    private float elapsedSeconds;
    private bool countedAsActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        activeAfterimageCount = 0;
    }

    public static Color EvaluateHitFlash(Color baseColor, float strength)
    {
        float clampedStrength = Mathf.Clamp01(strength);
        Color flashColor = HitFlashColor;
        flashColor.a = baseColor.a;
        return Color.Lerp(baseColor, flashColor, clampedStrength);
    }

    public static bool TrySpawnDefeatAfterimage(SpriteRenderer[] candidates)
    {
        if (!Application.isPlaying || activeAfterimageCount >= MaximumConcurrentAfterimages)
        {
            return false;
        }

        SpriteRenderer sourceRenderer = FindPrimaryRenderer(candidates);
        if (sourceRenderer == null || sourceRenderer.sprite == null)
        {
            return false;
        }

        // MidClassEnemyのように、元オブジェクトのOnDestroyで動的Spriteを破棄する敵にも
        // 対応するため、Materialではなく現在のSpriteだけを短時間用にスナップショットします。
        Sprite snapshot = Object.Instantiate(sourceRenderer.sprite);
        snapshot.name = $"{sourceRenderer.sprite.name}_DefeatAfterimage";
        snapshot.hideFlags = HideFlags.HideAndDontSave;

        GameObject effectObject = new GameObject("EnemyDefeatAfterimage");
        effectObject.transform.position = sourceRenderer.transform.position;
        effectObject.transform.rotation = sourceRenderer.transform.rotation;
        effectObject.transform.localScale = sourceRenderer.transform.lossyScale;

        SpriteRenderer renderer = effectObject.AddComponent<SpriteRenderer>();
        renderer.sprite = snapshot;
        renderer.color = EvaluateHitFlash(sourceRenderer.color, 0.82f);
        renderer.flipX = sourceRenderer.flipX;
        renderer.flipY = sourceRenderer.flipY;
        renderer.drawMode = sourceRenderer.drawMode;
        renderer.size = sourceRenderer.size;
        renderer.tileMode = sourceRenderer.tileMode;
        renderer.maskInteraction = sourceRenderer.maskInteraction;
        renderer.spriteSortPoint = sourceRenderer.spriteSortPoint;
        renderer.sortingLayerID = sourceRenderer.sortingLayerID;
        renderer.sortingOrder = sourceRenderer.sortingOrder + 1;
        // sharedMaterialの参照だけを共有し、renderer.materialによる複製は行いません。
        renderer.sharedMaterial = sourceRenderer.sharedMaterial;

        EnemyCombatFeedback effect = effectObject.AddComponent<EnemyCombatFeedback>();
        effect.Initialize(renderer, snapshot);
        return true;
    }

    private void Initialize(SpriteRenderer renderer, Sprite snapshot)
    {
        effectRenderer = renderer;
        spriteSnapshot = snapshot;
        startScale = transform.localScale;
        startColor = renderer.color;
        countedAsActive = true;
        activeAfterimageCount++;
    }

    private void Update()
    {
        elapsedSeconds += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedSeconds / AfterimageDurationSeconds);
        float easedProgress = 1f - (1f - progress) * (1f - progress);
        transform.localScale = startScale * Mathf.Lerp(1f, AfterimageEndScale, easedProgress);

        if (effectRenderer != null)
        {
            Color color = startColor;
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, progress);
            effectRenderer.color = color;
        }

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (spriteSnapshot != null)
        {
            Destroy(spriteSnapshot);
            spriteSnapshot = null;
        }

        if (countedAsActive)
        {
            activeAfterimageCount = Mathf.Max(0, activeAfterimageCount - 1);
            countedAsActive = false;
        }
    }

    private static SpriteRenderer FindPrimaryRenderer(SpriteRenderer[] candidates)
    {
        if (candidates == null)
        {
            return null;
        }

        SpriteRenderer primary = null;
        float largestArea = -1f;
        for (int i = 0; i < candidates.Length; i++)
        {
            SpriteRenderer candidate = candidates[i];
            if (candidate == null
                || !candidate.enabled
                || !candidate.gameObject.activeInHierarchy
                || candidate.sprite == null)
            {
                continue;
            }

            Vector3 size = candidate.bounds.size;
            float area = size.x * size.y;
            if (area <= largestArea)
            {
                continue;
            }

            primary = candidate;
            largestArea = area;
        }

        return primary;
    }
}
