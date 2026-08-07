using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum MobileTouchAction
{
    Shoot,
    Bomb,
    Slow,
    Pause
}

public sealed class MobileTouchControls : MonoBehaviour
{
    public const string EnabledPlayerPrefsKey = "MobileTouchControlsEnabled";

    private static bool bombPressed;
    private static Font buttonFont;

    public static bool ShootHeld { get; private set; }
    public static bool SlowHeld { get; private set; }
    public static bool IsEnabled
    {
        get
        {
            bool mobileDevice = Application.isMobilePlatform;
#if UNITY_WEBGL
            // Mobile SafariではApplication.isMobilePlatformが環境によってfalseになるため、
            // WebGL上でTouchscreenを検出できた場合も初期値をONにします。
            mobileDevice |= Touchscreen.current != null;
#endif
            return PlayerPrefs.GetInt(EnabledPlayerPrefsKey, mobileDevice ? 1 : 0) != 0;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ShootHeld = false;
        SlowHeld = false;
        bombPressed = false;
        buttonFont = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (!IsEnabled
            || (!scene.name.StartsWith("Stage") && scene.name != "DebugScene")
            || FindAnyObjectByType<MobileTouchControls>() != null)
        {
            return;
        }

        new GameObject("MobileTouchControls").AddComponent<MobileTouchControls>();
    }

    public static bool ConsumeBombPressed()
    {
        if (!bombPressed)
        {
            return false;
        }

        bombPressed = false;
        return true;
    }

    public static void SetAction(MobileTouchAction action, bool pressed)
    {
        switch (action)
        {
            case MobileTouchAction.Shoot:
                ShootHeld = pressed;
                break;
            case MobileTouchAction.Slow:
                if (pressed)
                {
                    SlowHeld = !SlowHeld;
                }
                break;
            case MobileTouchAction.Bomb:
                if (pressed)
                {
                    bombPressed = true;
                }
                break;
            case MobileTouchAction.Pause:
                if (pressed)
                {
                    StagePauseMenu pauseMenu = FindAnyObjectByType<StagePauseMenu>();
                    if (pauseMenu != null)
                    {
                        pauseMenu.ShowPause();
                    }
                }
                break;
        }
    }

    private void Awake()
    {
        if (!IsEnabled)
        {
            Destroy(gameObject);
            return;
        }

        EnsureEventSystem();
        BuildControls();
    }

    private void OnDisable()
    {
        ShootHeld = false;
        SlowHeld = false;
        bombPressed = false;
    }

    private void BuildControls()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4200;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        Sprite circle = CreateCircleSprite(128);
        Sprite spaceKey = CreateRoundedRectangleSprite(224, 72, 16f);
        CreateButton(
            canvas.transform,
            "SHOT",
            MobileTouchAction.Shoot,
            new Vector2(0.91f, 0.19f),
            new Vector2(138f, 138f),
            circle,
            new Color(0.92f, 0.08f, 0.08f, 0.38f),
            new Color(1f, 0.25f, 0.2f, 0.68f));
        CreateButton(
            canvas.transform,
            "BOMB",
            MobileTouchAction.Bomb,
            new Vector2(0.79f, 0.12f),
            new Vector2(104f, 104f),
            circle,
            new Color(0.08f, 0.78f, 0.2f, 0.38f),
            new Color(0.2f, 1f, 0.35f, 0.68f));
        CreateButton(
            canvas.transform,
            "SPACE\n低速",
            MobileTouchAction.Slow,
            new Vector2(0.79f, 0.31f),
            new Vector2(176f, 64f),
            spaceKey,
            new Color(0.2f, 0.24f, 0.32f, 0.42f),
            new Color(0.3f, 0.66f, 1f, 0.76f));
        CreateButton(
            canvas.transform,
            "Ⅱ",
            MobileTouchAction.Pause,
            new Vector2(0.96f, 0.92f),
            new Vector2(64f, 64f),
            circle,
            new Color(0.75f, 0.75f, 0.82f, 0.3f),
            new Color(1f, 1f, 1f, 0.58f));
    }

    private static void CreateButton(
        Transform parent,
        string label,
        MobileTouchAction action,
        Vector2 anchor,
        Vector2 size,
        Sprite sprite,
        Color normalColor,
        Color activeColor)
    {
        GameObject target = new GameObject(
            action + "TouchButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(MobileTouchButton));
        target.transform.SetParent(parent, false);

        Image image = target.GetComponent<Image>();
        image.sprite = sprite;
        image.color = normalColor;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        MobileTouchButton handler = target.GetComponent<MobileTouchButton>();
        handler.Initialize(action, image, normalColor, activeColor);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelObject.transform.SetParent(target.transform, false);
        Text text = labelObject.GetComponent<Text>();
        text.font = GetButtonFont();
        text.text = label;
        text.fontSize = action == MobileTouchAction.Pause
            ? 24
            : action == MobileTouchAction.Slow
                ? 16
                : 20;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 1f, 1f, 0.82f);
        text.raycastTarget = false;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private static Font GetButtonFont()
    {
        if (buttonFont != null)
        {
            return buttonFont;
        }

        buttonFont = JapaneseFontReference.Get(20);
        return buttonFont;
    }

    private static Sprite CreateCircleSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "MobileControlCircle";
        float center = (size - 1) * 0.5f;
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float edge = Mathf.Clamp01(radius - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
    }

    private static Sprite CreateRoundedRectangleSprite(int width, int height, float cornerRadius)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "MobileControlSpaceKey";
        Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
        Vector2 halfSize = new Vector2(width, height) * 0.5f - Vector2.one * cornerRadius;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 offset = new Vector2(
                    Mathf.Abs(x - center.x),
                    Mathf.Abs(y - center.y)) - halfSize;
                Vector2 outside = new Vector2(Mathf.Max(0f, offset.x), Mathf.Max(0f, offset.y));
                float signedDistance =
                    outside.magnitude + Mathf.Min(Mathf.Max(offset.x, offset.y), 0f) - cornerRadius;
                float alpha = Mathf.Clamp01(1f - signedDistance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            Vector2.one * 0.5f,
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius));
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        inputModule.AssignDefaultActions();
    }
}

public sealed class MobileTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private MobileTouchAction action;
    private Image image;
    private Color normalColor;
    private Color activeColor;

    public void Initialize(
        MobileTouchAction targetAction,
        Image targetImage,
        Color targetNormalColor,
        Color targetActiveColor)
    {
        action = targetAction;
        image = targetImage;
        normalColor = targetNormalColor;
        activeColor = targetActiveColor;
        RefreshVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        MobileTouchControls.SetAction(action, true);
        if (action == MobileTouchAction.Slow)
        {
            RefreshVisual();
            return;
        }

        if (image != null)
        {
            image.color = activeColor;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (action == MobileTouchAction.Slow)
        {
            RefreshVisual();
            return;
        }

        Release();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (action == MobileTouchAction.Slow)
        {
            RefreshVisual();
            return;
        }

        Release();
    }

    private void Release()
    {
        if (image != null)
        {
            image.color = normalColor;
        }

        MobileTouchControls.SetAction(action, false);
    }

    private void RefreshVisual()
    {
        if (image != null)
        {
            image.color = action == MobileTouchAction.Slow && MobileTouchControls.SlowHeld
                ? activeColor
                : normalColor;
        }
    }
}
