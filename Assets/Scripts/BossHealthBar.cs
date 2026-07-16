using UnityEngine;

public class BossHealthBar : MonoBehaviour
{
    private enum AnchorPosition
    {
        TopCenter,
        RightBottom
    }

    // HPバーをPlayerAreaの外へ配置するために参照するColliderです。
    [SerializeField] private Collider2D playerAreaCollider;
    // HPバー全体の横幅と高さです。
    [SerializeField] private Vector2 size = new Vector2(2.25f, 0.08f);
    // HPバーをどの位置へ出すかです。右下に置くと背景や弾幕と重なりにくくなります。
    [SerializeField] private AnchorPosition anchorPosition = AnchorPosition.RightBottom;
    // PlayerArea外側の右端からHPバーまでの距離です。
    [SerializeField] private float rightOffset = 0.24f;
    // PlayerArea下端からHPバーまでの距離です。
    [SerializeField] private float bottomOffset = 0.62f;
    // TopCenter配置を使う場合のPlayerArea上端からHPバーまでの距離です。
    [SerializeField] private float topOffset = 0.24f;
    // Playerや弾より前面に描画するための描画順です。
    [SerializeField] private int sortingOrder = 1200;
    // 背景部分と残りHP部分の色です。
    [SerializeField] private Color backgroundColor = new Color(0.12f, 0.12f, 0.16f, 1f);
    [SerializeField] private Color fillColor = new Color(0.9f, 0.15f, 0.25f, 1f);
    [SerializeField] private Color spellFillColor = new Color(0.3f, 0.72f, 1f, 1f);
    [SerializeField] private Color extraGaugeStarColor = new Color(1f, 0.9f, 0.25f, 1f);
    [SerializeField] private float extraGaugeStarSize = 0.195f;
    [SerializeField] private float extraGaugeStarSpacing = 0.17f;
    [SerializeField] private float extraGaugeStarYOffset = -0.18f;

    // 表示対象のBossと、実際に描画するSpriteRenderer群です。
    private BossA targetBoss;
    private SpriteRenderer backgroundRenderer;
    private SpriteRenderer fillRenderer;
    private SpriteRenderer spellRangeRenderer;
    private Transform fillTransform;
    private Transform spellRangeTransform;
    private Sprite barSprite;
    private Sprite starSprite;
    private readonly System.Collections.Generic.List<SpriteRenderer> extraGaugeStarRenderers = new System.Collections.Generic.List<SpriteRenderer>();

    private void Awake()
    {
        CreateRenderers();
        Layout();
        Hide();
    }

    private void LateUpdate()
    {
        if (targetBoss == null)
        {
            Hide();
            return;
        }

        // BossのHP変化に合わせて、毎フレーム表示位置と残量を更新します。
        Layout();
        UpdateFillColor();
        SetFillRate(targetBoss.CurrentHealthRate);
        SetSpellRangeRate(targetBoss.CurrentHealthRate);
        UpdateExtraGaugeStars();
    }

    public void Show(BossA boss)
    {
        // GameManagerからBoss出現時に呼ばれ、HPバー表示を開始します。
        targetBoss = boss;
        gameObject.SetActive(true);
        Layout();
        SetRenderersVisible(true);
        UpdateFillColor();
        SetFillRate(1f);
        SetSpellRangeRate(1f);
        UpdateExtraGaugeStars();
    }

    public void Hide()
    {
        targetBoss = null;

        SetRenderersVisible(false);
    }

    private void CreateRenderers()
    {
        if (barSprite == null)
        {
            // 1x1の白いSpriteを作り、色とスケール変更だけでバーを表現します。
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            barSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        backgroundRenderer = CreateRenderer("BossHpBarBackground", backgroundColor, sortingOrder);
        fillRenderer = CreateRenderer("BossHpBarFill", fillColor, sortingOrder + 1);
        spellRangeRenderer = CreateRenderer("BossHpBarSpellRange", spellFillColor, sortingOrder + 2);
        fillTransform = fillRenderer.transform;
        spellRangeTransform = spellRangeRenderer.transform;
        starSprite = CreateStarSprite();
    }

    private SpriteRenderer CreateRenderer(string objectName, Color color, int order)
    {
        GameObject barObject = new GameObject(objectName);
        barObject.transform.SetParent(transform, false);

        SpriteRenderer spriteRenderer = barObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = barSprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = order;
        return spriteRenderer;
    }

    private void Layout()
    {
        if (playerAreaCollider == null)
        {
            return;
        }

        // PlayerAreaが動いたりサイズ変更されても、指定された外側位置に追従するようにします。
        Bounds bounds = playerAreaCollider.bounds;
        transform.position = GetBarPosition(bounds);

        if (backgroundRenderer != null)
        {
            backgroundRenderer.enabled = targetBoss != null;
            backgroundRenderer.transform.localPosition = Vector3.zero;
            backgroundRenderer.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        if (fillRenderer != null)
        {
            fillRenderer.enabled = targetBoss != null;
        }

        if (spellRangeRenderer != null)
        {
            spellRangeRenderer.enabled = targetBoss != null && targetBoss.HasSpellCard;
        }

        LayoutExtraGaugeStars();
    }

    private void SetRenderersVisible(bool isVisible)
    {
        if (backgroundRenderer != null)
        {
            backgroundRenderer.enabled = isVisible;
        }

        if (fillRenderer != null)
        {
            fillRenderer.enabled = isVisible;
        }

        if (spellRangeRenderer != null)
        {
            spellRangeRenderer.enabled = isVisible && targetBoss != null && targetBoss.HasSpellCard;
        }

        if (!isVisible)
        {
            for (int i = 0; i < extraGaugeStarRenderers.Count; i++)
            {
                if (extraGaugeStarRenderers[i] != null)
                {
                    extraGaugeStarRenderers[i].enabled = false;
                }
            }
        }
    }

    private Vector3 GetBarPosition(Bounds bounds)
    {
        if (anchorPosition == AnchorPosition.TopCenter)
        {
            return new Vector3(bounds.center.x, bounds.max.y + topOffset, 0f);
        }

        float x = bounds.max.x + rightOffset + size.x * 0.5f;
        float y = bounds.min.y + bottomOffset;
        return new Vector3(x, y, 0f);
    }

    private void SetFillRate(float rate)
    {
        if (fillTransform == null)
        {
            return;
        }

        // 左端を固定したまま右側だけ伸び縮みするよう、スケールと位置を同時に調整します。
        float clampedRate = Mathf.Clamp01(rate);
        fillTransform.localScale = new Vector3(size.x * clampedRate, size.y, 1f);
        fillTransform.localPosition = new Vector3((clampedRate - 1f) * size.x * 0.5f, 0f, -0.01f);
    }

    private void SetSpellRangeRate(float currentRate)
    {
        if (spellRangeTransform == null || targetBoss == null || !targetBoss.HasSpellCard)
        {
            return;
        }

        float clampedRate = Mathf.Clamp01(Mathf.Min(currentRate, targetBoss.SpellCardStartHealthRate));
        spellRangeTransform.localScale = new Vector3(size.x * clampedRate, size.y, 1f);
        spellRangeTransform.localPosition = new Vector3((clampedRate - 1f) * size.x * 0.5f, 0f, -0.02f);
    }

    private void UpdateFillColor()
    {
        if (fillRenderer == null)
        {
            return;
        }

        fillRenderer.color = fillColor;

        if (spellRangeRenderer != null)
        {
            spellRangeRenderer.color = spellFillColor;
        }
    }

    private void UpdateExtraGaugeStars()
    {
        int totalExtraGaugeCount = targetBoss != null ? Mathf.Max(0, targetBoss.TotalHpGaugeCount - 1) : 0;
        EnsureExtraGaugeStarCount(totalExtraGaugeCount);
        LayoutExtraGaugeStars();

        int remainingExtraGaugeCount = targetBoss != null ? targetBoss.RemainingExtraHpGaugeCount : 0;
        for (int i = 0; i < extraGaugeStarRenderers.Count; i++)
        {
            SpriteRenderer starRenderer = extraGaugeStarRenderers[i];
            if (starRenderer == null)
            {
                continue;
            }

            bool hasGauge = i < remainingExtraGaugeCount;
            starRenderer.enabled = targetBoss != null && i < totalExtraGaugeCount;
            starRenderer.color = hasGauge ? extraGaugeStarColor : new Color(extraGaugeStarColor.r, extraGaugeStarColor.g, extraGaugeStarColor.b, 0.28f);
        }
    }

    private void EnsureExtraGaugeStarCount(int count)
    {
        while (extraGaugeStarRenderers.Count < count)
        {
            SpriteRenderer starRenderer = CreateRenderer($"BossHpExtraGaugeStar{extraGaugeStarRenderers.Count + 1}", extraGaugeStarColor, sortingOrder + 3);
            starRenderer.sprite = starSprite;
            extraGaugeStarRenderers.Add(starRenderer);
        }
    }

    private void LayoutExtraGaugeStars()
    {
        int count = targetBoss != null ? Mathf.Max(0, targetBoss.TotalHpGaugeCount - 1) : 0;
        // 参考UIのように、残りゲージ表示をバー中央ではなく左端から並べます。
        float startX = -size.x * 0.5f + extraGaugeStarSize * 0.5f;

        for (int i = 0; i < extraGaugeStarRenderers.Count; i++)
        {
            SpriteRenderer starRenderer = extraGaugeStarRenderers[i];
            if (starRenderer == null)
            {
                continue;
            }

            starRenderer.transform.localPosition = new Vector3(startX + i * extraGaugeStarSpacing, extraGaugeStarYOffset, -0.03f);
            starRenderer.transform.localScale = Vector3.one * extraGaugeStarSize;
        }
    }

    private Sprite CreateStarSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < texture.height; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                texture.SetPixel(x, y, clear);
            }
        }

        Vector2 center = new Vector2(15.5f, 15.5f);
        Vector2[] points = new Vector2[10];
        for (int i = 0; i < points.Length; i++)
        {
            float radius = i % 2 == 0 ? 14f : 6f;
            float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        for (int y = 0; y < texture.height; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                if (IsPointInPolygon(new Vector2(x + 0.5f, y + 0.5f), points))
                {
                    texture.SetPixel(x, y, Color.white);
                }
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
    }

    private bool IsPointInPolygon(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            bool intersects = (polygon[i].y > point.y) != (polygon[j].y > point.y)
                && point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x;
            if (intersects)
            {
                inside = !inside;
            }
        }

        return inside;
    }
}
