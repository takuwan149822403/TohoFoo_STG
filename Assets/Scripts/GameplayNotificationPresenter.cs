using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameplayNotificationKind
{
    PowerMax,
    LifeIncrement,
    SpellCardCaptured,
    SpellCardFailed
}

/// <summary>
/// PlayArea中央より少し上へ、指定された画像通知を120フレーム表示します。
/// </summary>
public sealed class GameplayNotificationPresenter : MonoBehaviour
{
    public const int DisplayFrames = 120;

    private const string SpriteSheetResourcePath = "UI/UI_Notifications";
    private const int FadeInFrames = 8;
    private const int FadeOutFrames = 12;
    private static readonly Sprite[] NotificationSprites = new Sprite[4];
    private static bool resourcesLoaded;

    private readonly Queue<GameplayNotificationKind> pendingNotifications =
        new Queue<GameplayNotificationKind>();
    private Collider2D playAreaCollider;
    private SpriteRenderer opacityBackingRenderer;
    private SpriteRenderer notificationRenderer;
    private Coroutine displayRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        resourcesLoaded = false;
    }

    public void Configure(Collider2D playerArea)
    {
        playAreaCollider = playerArea;
        EnsureRenderer();
    }

    public void Show(GameplayNotificationKind kind)
    {
        EnsureResources();
        if (NotificationSprites[(int)kind] == null)
        {
            return;
        }

        pendingNotifications.Enqueue(kind);
        if (displayRoutine == null)
        {
            displayRoutine = StartCoroutine(DisplayQueuedNotifications());
        }
    }

    private IEnumerator DisplayQueuedNotifications()
    {
        EnsureRenderer();
        while (pendingNotifications.Count > 0)
        {
            GameplayNotificationKind kind = pendingNotifications.Dequeue();
            Sprite sprite = NotificationSprites[(int)kind];
            opacityBackingRenderer.sprite = sprite;
            opacityBackingRenderer.enabled = true;
            notificationRenderer.sprite = sprite;
            notificationRenderer.enabled = true;
            UpdatePlacement(kind, sprite);

            for (int frame = 0; frame < DisplayFrames; frame++)
            {
                float alpha = 1f;
                if (frame < FadeInFrames)
                {
                    alpha = (frame + 1f) / FadeInFrames;
                }
                else if (frame >= DisplayFrames - FadeOutFrames)
                {
                    alpha = (DisplayFrames - frame) / (float)FadeOutFrames;
                }

                notificationRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                opacityBackingRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * 0.55f));
                yield return null;
            }

            opacityBackingRenderer.enabled = false;
            notificationRenderer.enabled = false;
        }

        displayRoutine = null;
    }

    private void EnsureRenderer()
    {
        if (notificationRenderer != null)
        {
            return;
        }

        GameObject rendererObject = new GameObject("GameplayNotificationImage");
        rendererObject.transform.SetParent(transform, false);
        notificationRenderer = rendererObject.AddComponent<SpriteRenderer>();
        notificationRenderer.sortingOrder = short.MaxValue - 10;
        notificationRenderer.enabled = false;

        GameObject backingObject = new GameObject("OpacityBacking");
        backingObject.transform.SetParent(rendererObject.transform, false);
        opacityBackingRenderer = backingObject.AddComponent<SpriteRenderer>();
        opacityBackingRenderer.sortingOrder = short.MaxValue - 11;
        opacityBackingRenderer.enabled = false;
    }

    private void UpdatePlacement(GameplayNotificationKind kind, Sprite sprite)
    {
        Bounds bounds = playAreaCollider != null
            ? playAreaCollider.bounds
            : new Bounds(Vector3.zero, new Vector3(10f, 8f, 0f));
        notificationRenderer.transform.position = new Vector3(
            bounds.center.x,
            bounds.center.y + bounds.size.y * 0.12f,
            0f);

        float widthRatio;
        switch (kind)
        {
            case GameplayNotificationKind.SpellCardCaptured:
                widthRatio = 0.82f;
                break;
            case GameplayNotificationKind.LifeIncrement:
                widthRatio = 0.66f;
                break;
            case GameplayNotificationKind.SpellCardFailed:
                widthRatio = 0.72f;
                break;
            default:
                widthRatio = 0.74f;
                break;
        }

        float targetWidth = bounds.size.x * widthRatio;
        float spriteWidth = Mathf.Max(0.01f, sprite.bounds.size.x);
        float scale = targetWidth / spriteWidth;
        notificationRenderer.transform.localScale = new Vector3(scale, scale, 1f);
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
            Debug.LogWarning($"通知UI画像を読み込めません: Resources/{SpriteSheetResourcePath}");
            return;
        }

        // 元画像内の4ブロックを、透明な余白ごと分離します（座標は左下原点）。
        NotificationSprites[(int)GameplayNotificationKind.PowerMax] =
            CreateSprite(sheet, 0.035f, 0.765f, 0.93f, 0.22f, "Notification_PowerMax");
        NotificationSprites[(int)GameplayNotificationKind.LifeIncrement] =
            CreateSprite(sheet, 0.055f, 0.565f, 0.89f, 0.205f, "Notification_LifeIncrement");
        NotificationSprites[(int)GameplayNotificationKind.SpellCardCaptured] =
            CreateSprite(sheet, 0.025f, 0.34f, 0.95f, 0.23f, "Notification_SpellCardCaptured");
        NotificationSprites[(int)GameplayNotificationKind.SpellCardFailed] =
            CreateSprite(sheet, 0.035f, 0.045f, 0.93f, 0.27f, "Notification_SpellCardFailed");
    }

    private static Sprite CreateSprite(
        Texture2D sheet,
        float normalizedX,
        float normalizedY,
        float normalizedWidth,
        float normalizedHeight,
        string spriteName)
    {
        Rect rect = new Rect(
            Mathf.RoundToInt(sheet.width * normalizedX),
            Mathf.RoundToInt(sheet.height * normalizedY),
            Mathf.RoundToInt(sheet.width * normalizedWidth),
            Mathf.RoundToInt(sheet.height * normalizedHeight));
        Sprite sprite = Sprite.Create(
            sheet,
            rect,
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        sprite.name = spriteName;
        return sprite;
    }
}
