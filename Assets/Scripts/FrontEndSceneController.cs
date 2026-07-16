using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FrontEndSceneController : MonoBehaviour
{
    private enum FrontEndMode
    {
        Title,
        PlayerSelect
    }

    [SerializeField] private FrontEndMode mode;

    [Header("Scene Navigation")]
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private string playerSelectSceneName = "PlayerSelect";
    [SerializeField] private string gameSceneName = "Stage01";

    [Header("Canvas / Font")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1280f, 720f);
    [SerializeField, Range(0f, 1f)] private float screenMatch = 0.5f;
    [SerializeField] private string primaryFontName = "Noto Serif CJK JP";
    [SerializeField] private string fallbackFontName = "Noto Sans CJK JP";
    [SerializeField] private int baseFontSize = 42;

    [Header("Front End Audio")]
    [SerializeField] private AudioClip frontEndBgm;
    [SerializeField] private AudioClip menuConfirmSe;
    [SerializeField] private AudioClip menuSelectSe;
    [SerializeField, Range(0f, 1f)] private float frontEndBgmVolume = 0.65f;
    [SerializeField, Range(0f, 1f)] private float menuSeVolume = 0.8f;
    [SerializeField, Min(0f)] private float gameStartDelayAfterConfirm = 0.12f;

    [Header("Common Visuals")]
    [SerializeField] private Color backgroundColor = new Color(0.035f, 0.025f, 0.055f, 1f);
    [SerializeField] private Color crimsonGlowColor = new Color(0.28f, 0.025f, 0.035f, 0.72f);
    [SerializeField] private float crimsonGlowWidth = 0.54f;
    [SerializeField] private Color goldRuleColor = new Color(0.95f, 0.68f, 0.25f, 0.7f);
    [SerializeField] private float goldRuleAnchorX = 0.58f;
    [SerializeField] private bool showMoon = true;
    [SerializeField] private Vector2 moonAnchor = new Vector2(0.83f, 0.76f);
    [SerializeField] private float moonSize = 220f;
    [SerializeField] private Color moonColor = new Color(1f, 0.91f, 0.68f, 0.88f);
    [SerializeField] private bool showMapleDecorations = true;
    [SerializeField] private Vector2 leafSize = new Vector2(38f, 18f);
    [SerializeField] private Color mapleRedColor = new Color(0.9f, 0.16f, 0.08f, 0.62f);
    [SerializeField] private Color mapleOrangeColor = new Color(0.95f, 0.48f, 0.08f, 0.5f);
    [SerializeField] private Vector2[] maplePositions =
    {
        new Vector2(90f, -85f), new Vector2(170f, -145f), new Vector2(265f, -95f),
        new Vector2(1030f, -560f), new Vector2(1120f, -620f), new Vector2(1190f, -535f)
    };

    [Header("Button Style")]
    [SerializeField] private Vector2 buttonSize = new Vector2(310f, 62f);
    [SerializeField] private int buttonFontSize = 26;
    [SerializeField] private Color buttonColor = new Color(0.34f, 0.045f, 0.06f, 0.92f);
    [SerializeField] private Color buttonTextColor = new Color(1f, 0.93f, 0.8f, 1f);
    [SerializeField] private Color buttonHighlightColor = new Color(1f, 0.72f, 0.45f, 1f);
    [SerializeField] private Color buttonPressedColor = new Color(0.8f, 0.4f, 0.3f, 1f);

    [Header("Title Screen")]
    [SerializeField] private string titleText = "冥府紅葉奇譚";
    [SerializeField] private int titleFontSize = 76;
    [SerializeField] private Color titleColor = new Color(1f, 0.91f, 0.76f, 1f);
    [SerializeField] private Vector2 titleAnchorMin = new Vector2(0.07f, 0.52f);
    [SerializeField] private Vector2 titleAnchorMax = new Vector2(0.57f, 0.82f);
    [SerializeField] private string subtitleText = "AUTUMNAL NETHERWORLD CHRONICLE";
    [SerializeField] private int subtitleFontSize = 20;
    [SerializeField] private Color subtitleColor = new Color(1f, 0.66f, 0.35f, 0.9f);
    [SerializeField] private Vector2 subtitleAnchorMin = new Vector2(0.075f, 0.47f);
    [SerializeField] private Vector2 subtitleAnchorMax = new Vector2(0.55f, 0.55f);
    [SerializeField] private string catchCopyText = "紅葉が舞う夜、境界はふたたび開く。";
    [SerializeField] private int catchCopyFontSize = 24;
    [SerializeField] private Color catchCopyColor = new Color(0.9f, 0.83f, 0.79f, 0.88f);
    [SerializeField] private Vector2 catchCopyAnchorMin = new Vector2(0.075f, 0.35f);
    [SerializeField] private Vector2 catchCopyAnchorMax = new Vector2(0.55f, 0.45f);
    [SerializeField] private string startButtonText = "GAME START";
    [SerializeField] private Vector2 startButtonAnchor = new Vector2(0.73f, 0.36f);
    [SerializeField] private string quitButtonText = "QUIT";
    [SerializeField] private Vector2 quitButtonAnchor = new Vector2(0.73f, 0.23f);
    [SerializeField] private string titleGuideText = "ENTER / Z : 決定";
    [SerializeField] private int titleGuideFontSize = 18;
    [SerializeField] private Color titleGuideColor = new Color(1f, 1f, 1f, 0.55f);

    [Header("Player Select Screen")]
    [SerializeField] private string playerSelectHeading = "PLAYER SELECT";
    [SerializeField] private int playerSelectHeadingFontSize = 48;
    [SerializeField] private Color playerSelectHeadingColor = new Color(1f, 0.9f, 0.7f, 1f);
    [SerializeField] private string playerSelectSubheading = "幻想の森へ踏み入る者を選択してください";
    [SerializeField] private int playerSelectSubheadingFontSize = 20;
    [SerializeField] private Color playerSelectSubheadingColor = new Color(0.9f, 0.8f, 0.78f, 0.8f);
    [SerializeField] private Sprite player1Portrait;
    [SerializeField] private Sprite player2Portrait;
    [SerializeField] private string player1Label = "PLAYER 1";
    [SerializeField] private string player1Name = "紅葉の巫女";
    [SerializeField] private string player1SelectionText = "紅葉の巫女を選択中　　← → で変更";
    [SerializeField] private string player2Label = "PLAYER 2";
    [SerializeField] private string player2Name = "冥府の案内鳥";
    [SerializeField] private string player2SelectionText = "冥府の案内鳥を選択中　　← → で変更";
    [SerializeField] private Vector2 player1CardAnchor = new Vector2(0.29f, 0.43f);
    [SerializeField] private Vector2 player2CardAnchor = new Vector2(0.68f, 0.43f);
    [SerializeField] private Vector2 playerCardSize = new Vector2(370f, 360f);
    [SerializeField] private float selectedCardScale = 1.04f;
    [SerializeField] private Color selectedCardColor = new Color(0.62f, 0.12f, 0.09f, 0.96f);
    [SerializeField] private Color unselectedCardColor = new Color(0.12f, 0.06f, 0.1f, 0.82f);
    [SerializeField] private Color playerLabelColor = new Color(1f, 0.55f, 0.25f, 0.9f);
    [SerializeField] private Color playerNameColor = new Color(1f, 0.92f, 0.78f, 1f);
    [SerializeField] private int playerLabelFontSize = 18;
    [SerializeField] private int playerNameFontSize = 29;
    [SerializeField] private int selectionGuideFontSize = 20;
    [SerializeField] private Color selectionGuideColor = new Color(1f, 0.9f, 0.75f, 1f);
    [SerializeField] private string confirmButtonText = "決定 / START";
    [SerializeField] private Vector2 confirmButtonAnchor = new Vector2(0.68f, 0.08f);
    [SerializeField] private string backButtonText = "戻る";
    [SerializeField] private Vector2 backButtonAnchor = new Vector2(0.29f, 0.08f);

    private const string SelectedPlayerKey = "SelectedPlayer";
    private static GameObject frontEndAudioRoot;
    private static AudioSource frontEndBgmSource;
    private static AudioSource frontEndSeSource;
    private static AudioListener frontEndAudioListener;
    private Font uiFont;
    private int selectedPlayer;
    private Image[] playerFrames;
    private Text selectionGuide;
    private bool isTransitioning;

    private void Awake()
    {
        uiFont = CreateJapaneseFont(baseFontSize);
        EnsureFrontEndAudio();
        EnsureEventSystem();
        BuildScreen();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (mode == FrontEndMode.Title)
        {
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.zKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                OpenPlayerSelect();
            }

            return;
        }

        if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
        {
            SelectPlayer(0, true);
        }
        else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
        {
            SelectPlayer(1, true);
        }

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.zKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
        {
            ConfirmPlayer();
        }
        else if (keyboard.escapeKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame)
        {
            ReturnToTitle();
        }
    }

    private void BuildScreen()
    {
        Canvas canvas = CreateCanvas();
        CreateBackground(canvas.transform);
        if (showMoon)
        {
            CreateMoon(canvas.transform);
        }

        if (showMapleDecorations)
        {
            CreateMapleDecoration(canvas.transform);
        }

        if (mode == FrontEndMode.Title)
        {
            BuildTitleScreen(canvas.transform);
        }
        else
        {
            BuildPlayerSelectScreen(canvas.transform);
        }
    }

    private Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("FrontEndCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = screenMatch;
        return canvas;
    }

    private void CreateBackground(Transform parent)
    {
        Image background = CreateImage("Background", parent, backgroundColor);
        SetStretch(background.rectTransform);

        Image redGlow = CreateImage("CrimsonGlow", parent, crimsonGlowColor);
        RectTransform glowRect = redGlow.rectTransform;
        glowRect.anchorMin = new Vector2(0f, 0f);
        glowRect.anchorMax = new Vector2(crimsonGlowWidth, 1f);
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;

        Image verticalLine = CreateImage("GoldRule", parent, goldRuleColor);
        RectTransform lineRect = verticalLine.rectTransform;
        lineRect.anchorMin = new Vector2(goldRuleAnchorX, 0.08f);
        lineRect.anchorMax = new Vector2(goldRuleAnchorX, 0.92f);
        lineRect.sizeDelta = new Vector2(2f, 0f);
    }

    private void CreateMoon(Transform parent)
    {
        Image moon = CreateImage("Moon", parent, moonColor);
        moon.sprite = CreateCircleSprite(128);
        RectTransform rect = moon.rectTransform;
        rect.anchorMin = rect.anchorMax = moonAnchor;
        rect.sizeDelta = Vector2.one * moonSize;
        rect.anchoredPosition = Vector2.zero;
    }

    private void CreateMapleDecoration(Transform parent)
    {
        if (maplePositions == null)
        {
            return;
        }

        for (int i = 0; i < maplePositions.Length; i++)
        {
            Image leaf = CreateImage($"MapleLeaf{i + 1}", parent, i % 2 == 0
                ? mapleRedColor
                : mapleOrangeColor);
            RectTransform rect = leaf.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = maplePositions[i];
            rect.sizeDelta = leafSize;
            rect.localRotation = Quaternion.Euler(0f, 0f, -35f + i * 19f);
        }
    }

    private void BuildTitleScreen(Transform parent)
    {
        Text japaneseTitle = CreateText("JapaneseTitle", parent, titleText, titleFontSize, FontStyle.Bold, TextAnchor.MiddleLeft);
        SetRect(japaneseTitle.rectTransform, titleAnchorMin, titleAnchorMax, Vector2.zero, Vector2.zero);
        japaneseTitle.color = titleColor;

        Text subTitle = CreateText("Subtitle", parent, subtitleText, subtitleFontSize, FontStyle.Normal, TextAnchor.UpperLeft);
        SetRect(subTitle.rectTransform, subtitleAnchorMin, subtitleAnchorMax, Vector2.zero, Vector2.zero);
        subTitle.color = subtitleColor;

        Text catchCopy = CreateText("CatchCopy", parent, catchCopyText, catchCopyFontSize, FontStyle.Normal, TextAnchor.UpperLeft);
        SetRect(catchCopy.rectTransform, catchCopyAnchorMin, catchCopyAnchorMax, Vector2.zero, Vector2.zero);
        catchCopy.color = catchCopyColor;

        Button startButton = CreateButton("StartButton", parent, startButtonText, startButtonAnchor);
        startButton.onClick.AddListener(OpenPlayerSelect);
        Button quitButton = CreateButton("QuitButton", parent, quitButtonText, quitButtonAnchor);
        quitButton.onClick.AddListener(QuitGame);

        Text guide = CreateText("Guide", parent, titleGuideText, titleGuideFontSize, FontStyle.Normal, TextAnchor.LowerRight);
        SetRect(guide.rectTransform, new Vector2(0.62f, 0.03f), new Vector2(0.96f, 0.1f), Vector2.zero, Vector2.zero);
        guide.color = titleGuideColor;
    }

    private void BuildPlayerSelectScreen(Transform parent)
    {
        Text heading = CreateText("Heading", parent, playerSelectHeading, playerSelectHeadingFontSize, FontStyle.Bold, TextAnchor.MiddleLeft);
        SetRect(heading.rectTransform, new Vector2(0.07f, 0.83f), new Vector2(0.72f, 0.96f), Vector2.zero, Vector2.zero);
        heading.color = playerSelectHeadingColor;

        Text subHeading = CreateText("SubHeading", parent, playerSelectSubheading, playerSelectSubheadingFontSize, FontStyle.Normal, TextAnchor.MiddleLeft);
        SetRect(subHeading.rectTransform, new Vector2(0.075f, 0.76f), new Vector2(0.72f, 0.84f), Vector2.zero, Vector2.zero);
        subHeading.color = playerSelectSubheadingColor;

        playerFrames = new Image[2];
        CreatePlayerCard(parent, 0, player1CardAnchor, player1Portrait, player1Label, player1Name);
        CreatePlayerCard(parent, 1, player2CardAnchor, player2Portrait, player2Label, player2Name);

        selectionGuide = CreateText("SelectionGuide", parent, string.Empty, selectionGuideFontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetRect(selectionGuide.rectTransform, new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.2f), Vector2.zero, Vector2.zero);
        selectionGuide.color = selectionGuideColor;

        Button confirmButton = CreateButton("ConfirmButton", parent, confirmButtonText, confirmButtonAnchor);
        confirmButton.onClick.AddListener(ConfirmPlayer);
        Button backButton = CreateButton("BackButton", parent, backButtonText, backButtonAnchor);
        backButton.onClick.AddListener(ReturnToTitle);

        selectedPlayer = Mathf.Clamp(PlayerPrefs.GetInt(SelectedPlayerKey, 0), 0, 1);
        SelectPlayer(selectedPlayer, false);
    }

    private void CreatePlayerCard(Transform parent, int index, Vector2 anchor, Sprite portrait, string playerLabel, string playerName)
    {
        Image frame = CreateImage($"Player{index + 1}Frame", parent, unselectedCardColor);
        playerFrames[index] = frame;
        RectTransform frameRect = frame.rectTransform;
        frameRect.anchorMin = frameRect.anchorMax = anchor;
        frameRect.sizeDelta = playerCardSize;

        Button cardButton = frame.gameObject.AddComponent<Button>();
        int capturedIndex = index;
        cardButton.onClick.AddListener(() => SelectPlayer(capturedIndex, true));
        AddPointerSelectSound(frame.gameObject);

        Image portraitImage = CreateImage("Portrait", frame.transform, Color.white);
        portraitImage.sprite = portrait;
        portraitImage.preserveAspect = true;
        RectTransform portraitRect = portraitImage.rectTransform;
        portraitRect.anchorMin = new Vector2(0.08f, 0.25f);
        portraitRect.anchorMax = new Vector2(0.92f, 0.94f);
        portraitRect.offsetMin = Vector2.zero;
        portraitRect.offsetMax = Vector2.zero;

        Text label = CreateText("PlayerLabel", frame.transform, playerLabel, playerLabelFontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
        SetRect(label.rectTransform, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.24f), Vector2.zero, Vector2.zero);
        label.color = playerLabelColor;

        Text name = CreateText("PlayerName", frame.transform, playerName, playerNameFontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetRect(name.rectTransform, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.14f), Vector2.zero, Vector2.zero);
        name.color = playerNameColor;
    }

    private void SelectPlayer(int index, bool playSound)
    {
        int nextPlayer = Mathf.Clamp(index, 0, 1);
        if (playSound && nextPlayer != selectedPlayer)
        {
            PlayMenuSelectSe();
        }

        selectedPlayer = nextPlayer;
        if (playerFrames == null)
        {
            return;
        }

        for (int i = 0; i < playerFrames.Length; i++)
        {
            bool selected = i == selectedPlayer;
            playerFrames[i].color = selected ? selectedCardColor : unselectedCardColor;
            playerFrames[i].rectTransform.localScale = selected ? Vector3.one * selectedCardScale : Vector3.one;
        }

        if (selectionGuide != null)
        {
            selectionGuide.text = selectedPlayer == 0 ? player1SelectionText : player2SelectionText;
        }
    }

    private void ConfirmPlayer()
    {
        if (isTransitioning)
        {
            return;
        }

        PlayerPrefs.SetInt(SelectedPlayerKey, selectedPlayer);
        PlayerPrefs.Save();
        StartCoroutine(LoadGameAfterConfirm());
    }

    private void OpenPlayerSelect()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        PlayMenuConfirmSe();
        SceneManager.LoadScene(playerSelectSceneName);
    }

    private void ReturnToTitle()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        PlayMenuConfirmSe();
        SceneManager.LoadScene(titleSceneName);
    }

    private void QuitGame()
    {
        PlayMenuConfirmSe();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator LoadGameAfterConfirm()
    {
        isTransitioning = true;
        PlayMenuConfirmSe();

        if (gameStartDelayAfterConfirm > 0f)
        {
            yield return new WaitForSecondsRealtime(gameStartDelayAfterConfirm);
        }

        StopFrontEndAudio();
        SceneManager.LoadScene(gameSceneName);
    }

    private void EnsureFrontEndAudio()
    {
        if (frontEndAudioRoot == null)
        {
            frontEndAudioRoot = new GameObject("FrontEndAudio");
            DontDestroyOnLoad(frontEndAudioRoot);

            frontEndAudioListener = frontEndAudioRoot.AddComponent<AudioListener>();

            frontEndBgmSource = frontEndAudioRoot.AddComponent<AudioSource>();
            frontEndBgmSource.loop = true;
            frontEndBgmSource.playOnAwake = false;
            frontEndBgmSource.spatialBlend = 0f;

            frontEndSeSource = frontEndAudioRoot.AddComponent<AudioSource>();
            frontEndSeSource.loop = false;
            frontEndSeSource.playOnAwake = false;
            frontEndSeSource.spatialBlend = 0f;
        }

        if (frontEndAudioListener == null)
        {
            frontEndAudioListener = frontEndAudioRoot.GetComponent<AudioListener>();
            if (frontEndAudioListener == null)
            {
                frontEndAudioListener = frontEndAudioRoot.AddComponent<AudioListener>();
            }
        }

        frontEndAudioListener.enabled = true;

        frontEndBgmSource.volume = frontEndBgmVolume;
        frontEndSeSource.volume = 1f;
        if (frontEndBgm != null && (frontEndBgmSource.clip != frontEndBgm || !frontEndBgmSource.isPlaying))
        {
            frontEndBgmSource.clip = frontEndBgm;
            frontEndBgmSource.Play();
        }
    }

    private void PlayMenuConfirmSe()
    {
        if (frontEndSeSource != null && menuConfirmSe != null)
        {
            frontEndSeSource.PlayOneShot(menuConfirmSe, menuSeVolume);
        }
    }

    private void PlayMenuSelectSe()
    {
        if (frontEndSeSource != null && menuSelectSe != null)
        {
            frontEndSeSource.PlayOneShot(menuSelectSe, menuSeVolume);
        }
    }

    private void AddPointerSelectSound(GameObject target)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = target.AddComponent<EventTrigger>();
        }

        if (trigger.triggers == null)
        {
            trigger.triggers = new List<EventTrigger.Entry>();
        }

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => PlayMenuSelectSe());
        trigger.triggers.Add(entry);
    }

    private static void StopFrontEndAudio()
    {
        if (frontEndAudioListener != null)
        {
            frontEndAudioListener.enabled = false;
        }

        if (frontEndAudioRoot != null)
        {
            Destroy(frontEndAudioRoot);
        }

        frontEndAudioRoot = null;
        frontEndBgmSource = null;
        frontEndSeSource = null;
        frontEndAudioListener = null;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private Text CreateText(string objectName, Transform parent, string content, int fontSize, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = content;
        return text;
    }

    private Button CreateButton(string objectName, Transform parent, string label, Vector2 anchor)
    {
        Image image = CreateImage(objectName, parent, buttonColor);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = buttonSize;
        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = buttonHighlightColor;
        colors.pressedColor = buttonPressedColor;
        button.colors = colors;
        AddPointerSelectSound(image.gameObject);

        Text buttonText = CreateText("Label", image.transform, label, buttonFontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetStretch(buttonText.rectTransform);
        buttonText.color = buttonTextColor;
        return button;
    }

    private Font CreateJapaneseFont(int size)
    {
        Font font = Font.CreateDynamicFontFromOSFont(primaryFontName, size);
        if (font == null)
        {
            font = Font.CreateDynamicFontFromOSFont(fallbackFontName, size);
        }

        return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private Sprite CreateCircleSprite(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "FrontEndMoonTexture";
        float center = (size - 1) * 0.5f;
        float radius = size * 0.49f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static void SetStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
