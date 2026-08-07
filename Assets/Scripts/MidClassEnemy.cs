using UnityEngine;

public class MidClassEnemy : Enemy
{
    [Header("Mid Class Visual")]
    [SerializeField] private Texture2D spriteSheet;
    [SerializeField, Range(0, 2)] private int variantIndex;
    [SerializeField, Min(1f)] private float spritePixelsPerUnit = 220f;
    [SerializeField, Min(0.05f)] private float animationFrameSeconds = 0.22f;

    [Header("Mid Class Movement")]
    [SerializeField, Min(0.1f)] private float entrySpeed = 0.8f;
    [SerializeField, Min(0f)] private float hoverWidth = 0.65f;
    [SerializeField, Min(0.1f)] private float hoverFrequency = 0.75f;
    [SerializeField, Min(0.1f)] private float topInset = 1.25f;

    private SpriteRenderer spriteRenderer;
    private readonly Sprite[] animationFrames = new Sprite[2];
    private MidClassEnemyPatternId patternId = MidClassEnemyPatternId.SolarFan;
    private float nextAnimationFrameTime;
    private float nextPatternFireTime;
    private float hoverCenterX;
    private float hoverPhase;
    private int animationFrameIndex;
    private int volleyIndex;

    public Vector3 BulletOrigin => transform.position + Vector3.down * 0.32f;

    protected override void Awake()
    {
        base.Awake();
        spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyVariantVisual();
    }

    public void ConfigureVariant(int requestedVariantIndex)
    {
        variantIndex = Mathf.Clamp(requestedVariantIndex, 0, 2);
        patternId = (MidClassEnemyPatternId)(variantIndex + 1);
        SetHealthFromStage(GetVariantHealth(variantIndex));
        ApplyVariantVisual();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        hoverCenterX = transform.position.x;
        hoverPhase = variantIndex * 1.9f;
        volleyIndex = 0;
        nextPatternFireTime = Time.time + 0.9f;
        nextAnimationFrameTime = Time.time + animationFrameSeconds;
    }

    protected override void Update()
    {
        base.Update();
        UpdateAnimation();

        if (Time.time < nextPatternFireTime)
        {
            return;
        }

        MidClassEnemyBulletPattern.Fire(this, patternId, volleyIndex);
        volleyIndex++;
        nextPatternFireTime = Time.time + MidClassEnemyBulletPattern.GetFireInterval(patternId);
    }

    protected override void MoveEnemy()
    {
        if (!UsesStageDefinition || PlayerAreaCollider == null)
        {
            base.MoveEnemy();
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        float targetY = bounds.max.y - topInset;
        float nextY = Mathf.MoveTowards(transform.position.y, targetY, entrySpeed * Time.deltaTime);
        float nextX = hoverCenterX + Mathf.Sin(Time.time * hoverFrequency + hoverPhase) * hoverWidth;
        nextX = Mathf.Clamp(nextX, bounds.min.x + 0.55f, bounds.max.x - 0.55f);
        transform.position = new Vector3(nextX, nextY, transform.position.z);
    }

    private void ApplyVariantVisual()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer == null || spriteSheet == null)
        {
            return;
        }

        DestroyRuntimeFrames();
        float sourceScaleX = spriteSheet.width / 1535f;
        float[] frameLeftEdges = { 0f, 300f };
        float[] frameWidths = { 300f, 240f };
        float rowBottom = spriteSheet.height * (2 - variantIndex) / 3f;
        float rowTop = spriteSheet.height * (3 - variantIndex) / 3f;
        const float verticalInset = 8f;
        rowBottom += verticalInset;
        float cellHeight = rowTop - rowBottom - verticalInset;
        for (int frame = 0; frame < animationFrames.Length; frame++)
        {
            Rect rect = new Rect(
                frameLeftEdges[frame] * sourceScaleX,
                rowBottom,
                frameWidths[frame] * sourceScaleX,
                cellHeight);
            animationFrames[frame] = Sprite.Create(
                spriteSheet,
                rect,
                new Vector2(0.5f, 0.5f),
                spritePixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            animationFrames[frame].name = $"MidClass_{variantIndex}_{frame}";
        }

        spriteRenderer.sprite = animationFrames[0];
    }

    private void UpdateAnimation()
    {
        if (spriteRenderer == null || animationFrames[0] == null || Time.time < nextAnimationFrameTime)
        {
            return;
        }

        animationFrameIndex = (animationFrameIndex + 1) % animationFrames.Length;
        spriteRenderer.sprite = animationFrames[animationFrameIndex];
        nextAnimationFrameTime = Time.time + animationFrameSeconds;
    }

    private static int GetVariantHealth(int index)
    {
        switch (index)
        {
            case 0:
                return 140;
            case 1:
                return 150;
            default:
                return 160;
        }
    }

    private void OnDestroy()
    {
        DestroyRuntimeFrames();
    }

    private void DestroyRuntimeFrames()
    {
        for (int i = 0; i < animationFrames.Length; i++)
        {
            if (animationFrames[i] != null)
            {
                Destroy(animationFrames[i]);
                animationFrames[i] = null;
            }
        }
    }
}
