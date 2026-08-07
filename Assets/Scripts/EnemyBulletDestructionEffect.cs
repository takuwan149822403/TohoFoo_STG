using UnityEngine;

/// <summary>
/// EnemyBulletが破棄された位置へ、弾色・弾サイズに合う消滅アニメーションを表示します。
/// 画像はResources内の5列x3段シートを共有し、色違いは専用Shaderで生成します。
/// </summary>
public sealed class EnemyBulletDestructionEffect : MonoBehaviour
{
    private const string SpriteSheetResourcePath = "BulletEffects/Bullet_Destroy_sheet";
    private const string TintShaderName = "Game/BulletDestroyTint";
    private const int FrameCount = 5;
    private const int SizeCount = 3;
    private const int MaximumConcurrentEffects = 240;
    private const float FrameSeconds = 0.042f;

    private static readonly Sprite[,] Frames = new Sprite[SizeCount, FrameCount];
    private static Material sharedTintMaterial;
    private static bool resourcesLoaded;
    private static bool isQuitting;
    private static int activeEffectCount;

    private SpriteRenderer effectRenderer;
    private Sprite[] animationFrames;
    private int currentFrame;
    private float nextFrameTime;
    private bool countedAsActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        resourcesLoaded = false;
        sharedTintMaterial = null;
        isQuitting = false;
        activeEffectCount = 0;
        Application.quitting -= HandleApplicationQuitting;
        Application.quitting += HandleApplicationQuitting;
    }

    private static void HandleApplicationQuitting()
    {
        isQuitting = true;
    }

    public static void TrySpawn(EnemyBullet sourceBullet)
    {
        // OnDestroy中のUnityEngine.Objectは擬似null判定になる場合があるため、参照そのものを確認します。
        if (object.ReferenceEquals(sourceBullet, null)
            || !Application.isPlaying
            || isQuitting
            || activeEffectCount >= MaximumConcurrentEffects
            || !sourceBullet.gameObject.scene.IsValid()
            || !sourceBullet.gameObject.scene.isLoaded)
        {
            return;
        }

        EnsureResources();
        EnemyBulletVisualSize visualSize = ResolveVisualSize(sourceBullet);
        int sizeRow = GetSizeRow(visualSize);
        if (Frames[sizeRow, 0] == null)
        {
            return;
        }

        SpriteRenderer sourceRenderer = sourceBullet.GetComponentInChildren<SpriteRenderer>();
        Vector3 position = sourceRenderer != null
            ? sourceRenderer.bounds.center
            : sourceBullet.transform.position;
        float sourceDiameter = sourceRenderer != null
            ? Mathf.Max(sourceRenderer.bounds.size.x, sourceRenderer.bounds.size.y)
            : GetFallbackBulletDiameter(visualSize);
        float targetDiameter = ResolveEffectDiameter(visualSize, sourceDiameter);

        GameObject effectObject = new GameObject($"BulletDestroy_{visualSize}");
        effectObject.transform.position = position;
        effectObject.transform.rotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Repeat(position.x * 137f + position.y * 83f + activeEffectCount * 47f, 360f));

        SpriteRenderer renderer = effectObject.AddComponent<SpriteRenderer>();
        renderer.sprite = Frames[sizeRow, 0];
        renderer.color = ResolveBulletColor(sourceBullet, sourceRenderer);
        if (sharedTintMaterial != null)
        {
            renderer.sharedMaterial = sharedTintMaterial;
        }

        if (sourceRenderer != null)
        {
            renderer.sortingLayerID = sourceRenderer.sortingLayerID;
            renderer.sortingOrder = sourceRenderer.sortingOrder + 1;
        }

        float sourceSpriteDiameter = Mathf.Max(
            0.01f,
            Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y));
        float effectScale = targetDiameter / sourceSpriteDiameter;
        effectObject.transform.localScale = new Vector3(effectScale, effectScale, 1f);

        Sprite[] selectedFrames = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            selectedFrames[i] = Frames[sizeRow, i];
        }

        EnemyBulletDestructionEffect effect = effectObject.AddComponent<EnemyBulletDestructionEffect>();
        effect.Initialize(renderer, selectedFrames);
    }

    private void Initialize(SpriteRenderer renderer, Sprite[] frames)
    {
        effectRenderer = renderer;
        animationFrames = frames;
        currentFrame = 0;
        nextFrameTime = Time.unscaledTime + FrameSeconds;
        countedAsActive = true;
        activeEffectCount++;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextFrameTime)
        {
            return;
        }

        currentFrame++;
        if (currentFrame >= FrameCount || effectRenderer == null)
        {
            Destroy(gameObject);
            return;
        }

        effectRenderer.sprite = animationFrames[currentFrame];
        Color color = effectRenderer.color;
        color.a = Mathf.Lerp(1f, 0.42f, currentFrame / (FrameCount - 1f));
        effectRenderer.color = color;
        nextFrameTime += FrameSeconds;
    }

    private void OnDestroy()
    {
        if (countedAsActive)
        {
            activeEffectCount = Mathf.Max(0, activeEffectCount - 1);
            countedAsActive = false;
        }
    }

    private static void EnsureResources()
    {
        if (resourcesLoaded)
        {
            return;
        }

        resourcesLoaded = true;
        Texture2D sheet = Resources.Load<Texture2D>(SpriteSheetResourcePath);
        if (sheet == null)
        {
            Debug.LogWarning($"弾消滅シートを読み込めません: Resources/{SpriteSheetResourcePath}");
            return;
        }

        for (int row = 0; row < SizeCount; row++)
        {
            int bottomY = Mathf.RoundToInt(sheet.height * (SizeCount - row - 1f) / SizeCount);
            int topY = Mathf.RoundToInt(sheet.height * (SizeCount - row) / SizeCount);
            for (int frame = 0; frame < FrameCount; frame++)
            {
                int leftX = Mathf.RoundToInt(sheet.width * frame / (float)FrameCount);
                int rightX = Mathf.RoundToInt(sheet.width * (frame + 1f) / FrameCount);
                Frames[row, frame] = Sprite.Create(
                    sheet,
                    new Rect(leftX, bottomY, rightX - leftX, topY - bottomY),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect);
                Frames[row, frame].name = $"BulletDestroy_{row}_{frame}";
            }
        }

        Shader tintShader = Shader.Find(TintShaderName);
        if (tintShader != null)
        {
            sharedTintMaterial = new Material(tintShader)
            {
                name = "BulletDestroyTint_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
        }
    }

    private static EnemyBulletVisualSize ResolveVisualSize(EnemyBullet sourceBullet)
    {
        EnemyBulletVariantInfo info = sourceBullet.GetComponent<EnemyBulletVariantInfo>();
        if (info != null && info.VisualSize != EnemyBulletVisualSize.Laser)
        {
            return info.VisualSize;
        }

        SpriteRenderer renderer = sourceBullet.GetComponentInChildren<SpriteRenderer>();
        if (renderer == null)
        {
            return EnemyBulletVisualSize.Medium;
        }

        float diameter = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y);
        if (diameter <= 0.3f)
        {
            return EnemyBulletVisualSize.Small;
        }

        return diameter >= 0.55f
            ? EnemyBulletVisualSize.Large
            : EnemyBulletVisualSize.Medium;
    }

    private static int GetSizeRow(EnemyBulletVisualSize visualSize)
    {
        switch (visualSize)
        {
            case EnemyBulletVisualSize.Large:
                return 0;
            case EnemyBulletVisualSize.Medium:
                return 1;
            default:
                return 2;
        }
    }

    private static float GetFallbackBulletDiameter(EnemyBulletVisualSize visualSize)
    {
        switch (visualSize)
        {
            case EnemyBulletVisualSize.Large:
                return 0.64f;
            case EnemyBulletVisualSize.Medium:
                return 0.38f;
            default:
                return 0.22f;
        }
    }

    private static float ResolveEffectDiameter(EnemyBulletVisualSize visualSize, float sourceDiameter)
    {
        float minimumDiameter;
        float sizeMultiplier;
        switch (visualSize)
        {
            case EnemyBulletVisualSize.Large:
                minimumDiameter = 0.82f;
                sizeMultiplier = 1.45f;
                break;
            case EnemyBulletVisualSize.Medium:
                minimumDiameter = 0.52f;
                sizeMultiplier = 1.55f;
                break;
            default:
                minimumDiameter = 0.34f;
                sizeMultiplier = 1.65f;
                break;
        }

        return Mathf.Clamp(Mathf.Max(minimumDiameter, sourceDiameter * sizeMultiplier), 0.3f, 1.35f);
    }

    private static Color ResolveBulletColor(EnemyBullet sourceBullet, SpriteRenderer sourceRenderer)
    {
        if (sourceRenderer != null)
        {
            Color rendererColor = sourceRenderer.color;
            float colorDistanceFromWhite = Mathf.Abs(1f - rendererColor.r)
                + Mathf.Abs(1f - rendererColor.g)
                + Mathf.Abs(1f - rendererColor.b);
            if (colorDistanceFromWhite > 0.12f)
            {
                rendererColor.a = 1f;
                return rendererColor;
            }
        }

        EnemyBulletVariantInfo info = sourceBullet.GetComponent<EnemyBulletVariantInfo>();
        string descriptor = info != null
            ? $"{info.SourceTexturePath} {info.DisplayName}"
            : string.Empty;
        if (sourceRenderer != null && sourceRenderer.sprite != null)
        {
            descriptor += $" {sourceRenderer.sprite.name} {sourceRenderer.sprite.texture.name}";
        }

        descriptor = descriptor.ToLowerInvariant();
        if (descriptor.Contains("crimson") || descriptor.Contains("red"))
        {
            return new Color(1f, 0.2f, 0.16f, 1f);
        }

        if (descriptor.Contains("orange") || descriptor.Contains("stone"))
        {
            return new Color(1f, 0.48f, 0.12f, 1f);
        }

        if (descriptor.Contains("gold") || descriptor.Contains("yellow"))
        {
            return new Color(1f, 0.8f, 0.2f, 1f);
        }

        if (descriptor.Contains("emerald") || descriptor.Contains("green"))
        {
            return new Color(0.2f, 1f, 0.48f, 1f);
        }

        if (descriptor.Contains("cyan") || descriptor.Contains("mint"))
        {
            return new Color(0.18f, 0.92f, 1f, 1f);
        }

        if (descriptor.Contains("blue") || descriptor.Contains("round"))
        {
            return new Color(0.25f, 0.52f, 1f, 1f);
        }

        if (descriptor.Contains("pink"))
        {
            return new Color(1f, 0.36f, 0.78f, 1f);
        }

        if (descriptor.Contains("white") || descriptor.Contains("pearl"))
        {
            return new Color(0.96f, 0.98f, 1f, 1f);
        }

        return new Color(0.76f, 0.34f, 1f, 1f);
    }
}
