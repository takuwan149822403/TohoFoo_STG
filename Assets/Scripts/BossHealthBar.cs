using UnityEngine;
using UnityEngine.Serialization;

public class BossHealthBar : MonoBehaviour
{
    private enum AnchorPosition
    {
        TopCenter,
        RightCenter
    }

    // HPバーをPlayerAreaの外へ配置するために参照するColliderです。
    [SerializeField] private Collider2D playerAreaCollider;
    // HPバー全体の横幅と高さです。
    [SerializeField] private Vector2 size = new Vector2(4.6f, 0.055f);
    // HPバーをどの位置へ出すかです。右中央は右上HUDと右下ロゴの間へ配置します。
    [SerializeField] private AnchorPosition anchorPosition = AnchorPosition.RightCenter;
    // PlayerArea外側の右端からHPバーまでの距離です。
    [SerializeField] private float rightOffset = 0.22f;
    // 右端は次回カーチャン表示へ譲り、HPバーと予告枠が同じ横幅内で重ならないようにします。
    [SerializeField, Min(0f)] private float rightReservedWidth = 1.08f;
    [SerializeField, Min(0f)] private float rightReservedGap = 0.12f;
    // PlayerArea中央から上方向へずらす量です。
    [FormerlySerializedAs("bottomOffset")]
    [SerializeField] private float rightSideYOffset = -0.72f;
    // TopCenter配置を使う場合のPlayerArea上端からHPバーまでの距離です。
    [SerializeField] private float topOffset = 0.24f;
    // Playerや弾より前面に描画するための描画順です。
    [SerializeField] private int sortingOrder = 1200;
    // 背景部分と残りHP部分の色です。
    [SerializeField] private Color backgroundColor = new Color(0.035f, 0.045f, 0.06f, 0.62f);
    [SerializeField] private Color fillColor = new Color(0.72f, 0.28f, 0.4f, 0.92f);
    [SerializeField] private Color spellFillColor = new Color(0.38f, 0.58f, 0.72f, 0.86f);
    [SerializeField] private Color extraGaugeStarColor = new Color(0.86f, 0.79f, 0.6f, 0.86f);
    [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.24f);
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 1f, 0.18f);
    [SerializeField] private float extraGaugeStarSize = 0.22f;
    [SerializeField] private float extraGaugeStarSpacing = 0.25f;
    [SerializeField] private float extraGaugeStarYOffset = -0.19f;
    [SerializeField, Range(0f, 1f)] private float defeatedGaugeStarAlpha = 0.07f;
    [SerializeField, Range(0.5f, 1f)] private float defeatedGaugeStarScale = 0.78f;
    [SerializeField] private Color bossNameColor = new Color(0.86f, 0.86f, 0.84f, 0.86f);
    [SerializeField] private float bossNameCharacterSize = 0.045f;
    [SerializeField] private float bossNameYOffset = -0.48f;

    // 表示対象のBossと、実際に描画するSpriteRenderer群です。
    private BossA targetBoss;
    private SpriteRenderer backgroundRenderer;
    private SpriteRenderer shadowRenderer;
    private SpriteRenderer fillRenderer;
    private SpriteRenderer spellRangeRenderer;
    private SpriteRenderer highlightRenderer;
    private Transform fillTransform;
    private Transform spellRangeTransform;
    private Transform highlightTransform;
    private TextMesh bossNameText;
    private MeshRenderer bossNameRenderer;
    private Sprite barSprite;
    private Sprite starSprite;
    private readonly System.Collections.Generic.List<SpriteRenderer> extraGaugeStarRenderers = new System.Collections.Generic.List<SpriteRenderer>();

    public Vector3 NextPreviewAnchorWorldPosition
    {
        get
        {
            if (playerAreaCollider == null)
            {
                return transform.position;
            }

            Bounds bounds = playerAreaCollider.bounds;
            if (anchorPosition == AnchorPosition.TopCenter)
            {
                return new Vector3(
                    bounds.center.x + EffectiveBarWidth * 0.5f + rightReservedGap + rightReservedWidth * 0.5f,
                    bounds.max.y + topOffset,
                    0f);
            }

            return new Vector3(
                bounds.max.x + rightOffset + EffectiveBarWidth + rightReservedGap + rightReservedWidth * 0.5f,
                bounds.center.y + rightSideYOffset,
                0f);
        }
    }

    private float EffectiveBarWidth => anchorPosition == AnchorPosition.RightCenter
        ? Mathf.Max(0.8f, size.x - rightReservedWidth - rightReservedGap)
        : size.x;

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

        shadowRenderer = CreateRenderer("BossHpBarShadow", shadowColor, sortingOrder - 1);
        backgroundRenderer = CreateRenderer("BossHpBarBackground", backgroundColor, sortingOrder);
        fillRenderer = CreateRenderer("BossHpBarFill", fillColor, sortingOrder + 1);
        spellRangeRenderer = CreateRenderer("BossHpBarSpellRange", spellFillColor, sortingOrder + 2);
        highlightRenderer = CreateRenderer("BossHpBarHighlight", highlightColor, sortingOrder + 3);
        fillTransform = fillRenderer.transform;
        spellRangeTransform = spellRangeRenderer.transform;
        highlightTransform = highlightRenderer.transform;
        starSprite = CreateStarSprite();
        CreateBossNameText();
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

    private void CreateBossNameText()
    {
        GameObject textObject = new GameObject("BossName");
        textObject.transform.SetParent(transform, false);
        bossNameText = textObject.AddComponent<TextMesh>();
        bossNameText.anchor = TextAnchor.MiddleLeft;
        bossNameText.alignment = TextAlignment.Left;
        bossNameText.fontSize = 64;
        bossNameText.characterSize = bossNameCharacterSize;
        bossNameText.color = bossNameColor;
        JapaneseFontReference.ApplyDisplayTo(bossNameText);

        bossNameRenderer = textObject.GetComponent<MeshRenderer>();
        if (bossNameRenderer != null)
        {
            bossNameRenderer.sortingOrder = sortingOrder + 4;
            bossNameRenderer.enabled = false;
        }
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
        float barWidth = EffectiveBarWidth;

        if (backgroundRenderer != null)
        {
            backgroundRenderer.enabled = targetBoss != null;
            backgroundRenderer.transform.localPosition = Vector3.zero;
            backgroundRenderer.transform.localScale = new Vector3(barWidth, size.y, 1f);
        }

        if (shadowRenderer != null)
        {
            shadowRenderer.enabled = targetBoss != null;
            shadowRenderer.transform.localPosition = new Vector3(0f, -0.025f, 0.02f);
            shadowRenderer.transform.localScale = new Vector3(barWidth + 0.08f, size.y + 0.06f, 1f);
        }

        if (fillRenderer != null)
        {
            fillRenderer.enabled = targetBoss != null;
        }

        if (spellRangeRenderer != null)
        {
            spellRangeRenderer.enabled = targetBoss != null && targetBoss.HasSpellCard;
        }

        if (highlightRenderer != null)
        {
            highlightRenderer.enabled = targetBoss != null;
        }

        if (bossNameText != null)
        {
            bossNameText.transform.localPosition = new Vector3(-barWidth * 0.5f, bossNameYOffset, -0.04f);
            bossNameText.characterSize = bossNameCharacterSize;
            bossNameText.color = bossNameColor;
            bossNameText.text = targetBoss != null ? targetBoss.BossName : string.Empty;
        }

        if (bossNameRenderer != null)
        {
            bossNameRenderer.enabled = targetBoss != null;
        }

        LayoutExtraGaugeStars();
    }

    private void SetRenderersVisible(bool isVisible)
    {
        if (backgroundRenderer != null)
        {
            backgroundRenderer.enabled = isVisible;
        }

        if (shadowRenderer != null)
        {
            shadowRenderer.enabled = isVisible;
        }

        if (fillRenderer != null)
        {
            fillRenderer.enabled = isVisible;
        }

        if (spellRangeRenderer != null)
        {
            spellRangeRenderer.enabled = isVisible && targetBoss != null && targetBoss.HasSpellCard;
        }

        if (highlightRenderer != null)
        {
            highlightRenderer.enabled = isVisible;
        }

        if (bossNameRenderer != null)
        {
            bossNameRenderer.enabled = isVisible;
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

        float x = bounds.max.x + rightOffset + EffectiveBarWidth * 0.5f;
        float y = bounds.center.y + rightSideYOffset;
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
        float barWidth = EffectiveBarWidth;
        fillTransform.localScale = new Vector3(barWidth * clampedRate, size.y, 1f);
        fillTransform.localPosition = new Vector3((clampedRate - 1f) * barWidth * 0.5f, 0f, -0.01f);

        if (highlightTransform != null)
        {
            highlightTransform.localScale = new Vector3(barWidth * clampedRate, size.y * 0.18f, 1f);
            highlightTransform.localPosition = new Vector3(
                (clampedRate - 1f) * barWidth * 0.5f,
                size.y * 0.28f,
                -0.03f);
        }
    }

    private void SetSpellRangeRate(float currentRate)
    {
        if (spellRangeTransform == null || targetBoss == null || !targetBoss.HasSpellCard)
        {
            return;
        }

        float clampedRate = Mathf.Clamp01(Mathf.Min(currentRate, targetBoss.SpellCardStartHealthRate));
        float barWidth = EffectiveBarWidth;
        spellRangeTransform.localScale = new Vector3(barWidth * clampedRate, size.y, 1f);
        spellRangeTransform.localPosition = new Vector3((clampedRate - 1f) * barWidth * 0.5f, 0f, -0.02f);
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
            if (hasGauge)
            {
                starRenderer.color = extraGaugeStarColor;
                starRenderer.transform.localScale = Vector3.one * extraGaugeStarSize;
            }
            else
            {
                // 撃破済みゲージは色味・明るさ・大きさをまとめて落とし、残ゲージと明確に区別します。
                Color defeatedColor = Color.Lerp(extraGaugeStarColor, backgroundColor, 0.78f);
                defeatedColor.a = defeatedGaugeStarAlpha;
                starRenderer.color = defeatedColor;
                starRenderer.transform.localScale = Vector3.one * extraGaugeStarSize * defeatedGaugeStarScale;
            }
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
        float startX = -EffectiveBarWidth * 0.5f + extraGaugeStarSize * 0.5f;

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
