using UnityEngine;

/// <summary>
/// 最終Boss専用の撃破爆発です。中Bossの退場アニメーションには使用しません。
/// </summary>
public sealed class BossDestructionEffect : MonoBehaviour
{
    public const int AnimationFrameCount = 22;
    public const int FramesPerSprite = 4;
    public const int AnimationDurationFrames = AnimationFrameCount * FramesPerSprite;

    private const string SpriteSheetResourcePath = "Effects/Boss_Destroy_sheet";
    private static readonly Sprite[] Frames = new Sprite[AnimationFrameCount];
    private static bool resourcesLoaded;

    private SpriteRenderer effectRenderer;
    private int elapsedFrames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        resourcesLoaded = false;
    }

    public static bool TrySpawn(BossA boss)
    {
        if (boss == null || !Application.isPlaying)
        {
            return false;
        }

        EnsureResources();
        if (Frames[0] == null)
        {
            return false;
        }

        SpriteRenderer bossRenderer = boss.GetComponentInChildren<SpriteRenderer>();
        Vector3 position = bossRenderer != null ? bossRenderer.bounds.center : boss.transform.position;
        float bossDiameter = bossRenderer != null
            ? Mathf.Max(bossRenderer.bounds.size.x, bossRenderer.bounds.size.y)
            : 0.8f;
        float targetDiameter = Mathf.Clamp(bossDiameter * 3.4f, 2.5f, 4.4f);

        GameObject effectObject = new GameObject("FinalBossDestructionEffect");
        effectObject.transform.position = position;

        SpriteRenderer renderer = effectObject.AddComponent<SpriteRenderer>();
        renderer.sprite = Frames[0];
        renderer.color = Color.white;
        if (bossRenderer != null)
        {
            renderer.sortingLayerID = bossRenderer.sortingLayerID;
            renderer.sortingOrder = bossRenderer.sortingOrder + 30;
        }
        else
        {
            renderer.sortingOrder = 300;
        }

        float firstFrameDiameter = Mathf.Max(
            0.01f,
            Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y));
        float effectScale = targetDiameter / firstFrameDiameter;
        effectObject.transform.localScale = new Vector3(effectScale, effectScale, 1f);

        BossDestructionEffect effect = effectObject.AddComponent<BossDestructionEffect>();
        effect.effectRenderer = renderer;
        return true;
    }

    private void Update()
    {
        elapsedFrames++;
        int frameIndex = elapsedFrames / FramesPerSprite;
        if (frameIndex >= AnimationFrameCount || effectRenderer == null)
        {
            Destroy(gameObject);
            return;
        }

        effectRenderer.sprite = Frames[frameIndex];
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
            Debug.LogWarning($"Boss撃破画像を読み込めません: Resources/{SpriteSheetResourcePath}");
            return;
        }

        int frameIndex = 0;
        CreateTopRowSprites(sheet, ref frameIndex);
        CreateRowSprites(sheet, 1, 5, ref frameIndex);
        CreateRowSprites(sheet, 2, 5, ref frameIndex);
        CreateRowSprites(sheet, 3, 5, ref frameIndex);
    }

    private static void CreateTopRowSprites(Texture2D sheet, ref int frameIndex)
    {
        // 拡大途中の先頭7コマは等間隔ではないため、各爆発の中間位置で分割します。
        float[] normalizedBoundaries =
        {
            0f,
            130f / 1536f,
            260f / 1536f,
            425f / 1536f,
            650f / 1536f,
            915f / 1536f,
            1200f / 1536f,
            1f
        };
        int bottomY = Mathf.RoundToInt(sheet.height * 0.75f);
        for (int column = 0; column < 7; column++)
        {
            int leftX = Mathf.RoundToInt(sheet.width * normalizedBoundaries[column]);
            int rightX = Mathf.RoundToInt(sheet.width * normalizedBoundaries[column + 1]);
            CreateFrameSprite(sheet, leftX, bottomY, rightX - leftX, sheet.height - bottomY, ref frameIndex);
        }
    }

    private static void CreateRowSprites(Texture2D sheet, int rowFromTop, int columnCount, ref int frameIndex)
    {
        int bottomY = Mathf.RoundToInt(sheet.height * (3 - rowFromTop) / 4f);
        int topY = Mathf.RoundToInt(sheet.height * (4 - rowFromTop) / 4f);
        for (int column = 0; column < columnCount && frameIndex < AnimationFrameCount; column++)
        {
            int leftX = Mathf.RoundToInt(sheet.width * column / (float)columnCount);
            int rightX = Mathf.RoundToInt(sheet.width * (column + 1f) / columnCount);
            CreateFrameSprite(sheet, leftX, bottomY, rightX - leftX, topY - bottomY, ref frameIndex);
        }
    }

    private static void CreateFrameSprite(
        Texture2D sheet,
        int x,
        int y,
        int width,
        int height,
        ref int frameIndex)
    {
        Sprite frame = Sprite.Create(
            sheet,
            new Rect(x, y, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        frame.name = $"BossDestroy_{frameIndex:00}";
        Frames[frameIndex++] = frame;
    }
}
