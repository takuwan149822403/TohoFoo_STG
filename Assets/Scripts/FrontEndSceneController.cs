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

    private enum TitleScreenState
    {
        MainMenu,
        Options,
        Practice
    }

    [SerializeField] private FrontEndMode mode;

    [Header("Scene Navigation")]
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private string playerSelectSceneName = "PlayerSelect";
    [SerializeField] private string musicLoomSceneName = "MusicLoom";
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
    [SerializeField] private Sprite titleBackground;
    [SerializeField] private Sprite playerSelectBackground;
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
    [SerializeField] private Color buttonTextColor = new Color(1f, 0.93f, 0.8f, 1f);

    [Header("Title Screen")]
    [SerializeField] private int titleGuideFontSize = 18;
    [SerializeField] private Color titleGuideColor = new Color(1f, 1f, 1f, 0.55f);
    [SerializeField] private Vector2 titleMenuAnchor = new Vector2(0.79f, 0.36f);
    [SerializeField] private float titleMenuSpacing = 62f;
    [SerializeField] private Color titleMenuSelectedColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color titleMenuUnselectedColor = new Color(0.82f, 0.82f, 0.88f, 0.42f);
    [SerializeField] private Color titleMenuLockedColor = new Color(0.92f, 0.08f, 0.08f, 0.7f);

    [Header("Player Select Screen")]
    [SerializeField] private Sprite player1Portrait;
    [SerializeField] private Sprite player2Portrait;
    [SerializeField] private string player1Name = "FOCUS TYPE";
    [SerializeField] private string player2Name = "WIDE TYPE";
    [SerializeField, TextArea(2, 4)] private string player1Description = "集中型ショット。発射間隔0.10秒・最大6Way。\n拡散8°で正面火力に優れます。";
    [SerializeField, TextArea(2, 4)] private string player2Description = "広範囲型ショット。発射間隔0.15秒・最大8Way。\n拡散38°で道中の敵を捉えやすいタイプです。";
    [SerializeField] private Color playerNameColor = new Color(1f, 0.92f, 0.78f, 1f);
    [SerializeField] private int playerNameFontSize = 29;

    [Header("Difficulty Select Screen")]
    [SerializeField] private Color easyDifficultyColor = new Color(0.45f, 0.95f, 0.55f, 1f);
    [SerializeField] private Color normalDifficultyColor = new Color(0.42f, 0.72f, 1f, 1f);
    [SerializeField] private Color hardDifficultyColor = new Color(1f, 0.38f, 0.3f, 1f);
    [SerializeField] private Color lunaticDifficultyColor = new Color(0.8f, 0.42f, 1f, 1f);

    private const string SelectedPlayerKey = "SelectedPlayer";
    private const string MasterVolumeKey = "MasterVolume";
    private const float DefaultMasterVolume = 0.8f;
    private static GameObject frontEndAudioRoot;
    private static AudioSource frontEndBgmSource;
    private static AudioSource frontEndSeSource;
    private static AudioListener frontEndAudioListener;
    private Font uiFont;
    private int selectedPlayer;
    private Image selectedPlayerPortraitImage;
    private Text selectedPlayerNameText;
    private Text selectedPlayerDescriptionText;
    private Text[] titleMenuTexts;
    private Toggle mobileModeToggle;
    private int selectedTitleMenuIndex;
    private bool isTransitioning;
    private bool isDifficultySelectionActive;
    private int selectedDifficulty;
    private GameObject difficultyScreenRoot;
    private GameObject playerScreenRoot;
    private RectTransform[] difficultyRows;
    private Text[] difficultyNameTexts;
    private Text[] difficultyRankTexts;
    private Text[] difficultyDescriptionTexts;
    private Image[] difficultyMarkers;
    private TitleScreenState titleScreenState;
    private GameObject titleMenuRoot;
    private GameObject optionsScreenRoot;
    private GameObject practiceScreenRoot;
    private Slider masterVolumeSlider;
    private Text masterVolumeValueText;
    private int selectedPracticeStage = 1;
    private PracticeRunTarget selectedPracticeTarget = PracticeRunTarget.FullStage;
    private Text practiceStageText;
    private Text practiceTargetText;
    private Text practiceLoadoutText;
    private Text[] practiceTargetButtonTexts;

    private static readonly int[] SelectableTitleMenuIndices = { 0, 1, 2, 3, 4 };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedMasterVolume()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticAudioReferences()
    {
        frontEndAudioRoot = null;
        frontEndBgmSource = null;
        frontEndSeSource = null;
        frontEndAudioListener = null;
    }

    private void Awake()
    {
        if (mode == FrontEndMode.Title)
        {
            // PracticeからTitleへ戻った場合に、次の通常プレイへ要求を持ち越しません。
            PracticeRunState.Clear();
        }

        ApplySavedMasterVolume();
        uiFont = CreateJapaneseFont(baseFontSize);
        EnsureFrontEndAudio();
        EnsureEventSystem();
        BuildScreen();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool confirmPressed = (keyboard != null
                && (keyboard.enterKey.wasPressedThisFrame
                    || keyboard.zKey.wasPressedThisFrame
                    || keyboard.spaceKey.wasPressedThisFrame))
            || (gamepad != null
                && (gamepad.buttonSouth.wasPressedThisFrame
                    || gamepad.startButton.wasPressedThisFrame));
        bool backPressed = (keyboard != null
                && (keyboard.escapeKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame))
            || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);

        if (mode == FrontEndMode.Title)
        {
            bool upPressed = (keyboard != null
                    && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame))
                || (gamepad != null
                    && (gamepad.dpad.up.wasPressedThisFrame || gamepad.leftStick.up.wasPressedThisFrame));
            bool downPressed = (keyboard != null
                    && (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame))
                || (gamepad != null
                    && (gamepad.dpad.down.wasPressedThisFrame || gamepad.leftStick.down.wasPressedThisFrame));
            bool titleLeftPressed = (keyboard != null && keyboard.leftArrowKey.wasPressedThisFrame)
                || (gamepad != null
                    && (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame));
            bool titleRightPressed = (keyboard != null && keyboard.rightArrowKey.wasPressedThisFrame)
                || (gamepad != null
                    && (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame));
            bool titleToggleMobilePressed = (keyboard != null && keyboard.tKey.wasPressedThisFrame)
                || (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame);

            if (titleScreenState == TitleScreenState.Options)
            {
                if (titleLeftPressed)
                {
                    AdjustMasterVolume(-0.05f);
                }
                else if (titleRightPressed)
                {
                    AdjustMasterVolume(0.05f);
                }

                if (titleToggleMobilePressed && mobileModeToggle != null)
                {
                    mobileModeToggle.isOn = !mobileModeToggle.isOn;
                }

                if (backPressed)
                {
                    ShowTitleMainMenu(true);
                }

                return;
            }

            if (titleScreenState == TitleScreenState.Practice)
            {
                if (upPressed)
                {
                    ChangePracticeStage(-1, true);
                }
                else if (downPressed)
                {
                    ChangePracticeStage(1, true);
                }

                if (titleLeftPressed)
                {
                    SelectPracticeTarget(PracticeRunTarget.FullStage, true);
                }
                else if (titleRightPressed)
                {
                    SelectPracticeTarget(PracticeRunTarget.BossOnly, true);
                }

                if (confirmPressed)
                {
                    StartPractice();
                }
                else if (backPressed)
                {
                    ShowTitleMainMenu(true);
                }

                return;
            }

            if (upPressed)
            {
                MoveTitleSelection(-1);
            }
            else if (downPressed)
            {
                MoveTitleSelection(1);
            }

            if (confirmPressed)
            {
                ActivateSelectedTitleMenu();
            }

            return;
        }

        if (isDifficultySelectionActive)
        {
            bool upPressed = (keyboard != null
                    && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame))
                || (gamepad != null
                    && (gamepad.dpad.up.wasPressedThisFrame || gamepad.leftStick.up.wasPressedThisFrame));
            bool downPressed = (keyboard != null
                    && (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame))
                || (gamepad != null
                    && (gamepad.dpad.down.wasPressedThisFrame || gamepad.leftStick.down.wasPressedThisFrame));

            if (upPressed)
            {
                SelectDifficulty(selectedDifficulty - 1, true);
            }
            else if (downPressed)
            {
                SelectDifficulty(selectedDifficulty + 1, true);
            }

            if (confirmPressed)
            {
                ConfirmDifficulty();
            }
            else if (backPressed)
            {
                ReturnToTitle();
            }

            return;
        }

        bool leftPressed = (keyboard != null
                && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame))
            || (gamepad != null
                && (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame));
        bool rightPressed = (keyboard != null
                && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame))
            || (gamepad != null
                && (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame));
        bool toggleMobilePressed = (keyboard != null && keyboard.tKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame);

        if (leftPressed)
        {
            SelectPlayer(0, true);
        }
        else if (rightPressed)
        {
            SelectPlayer(1, true);
        }

        if (toggleMobilePressed && mobileModeToggle != null)
        {
            mobileModeToggle.isOn = !mobileModeToggle.isOn;
        }

        if (confirmPressed)
        {
            ConfirmPlayer();
        }
        else if (backPressed)
        {
            ShowDifficultySelection(true);
        }
    }

    private void BuildScreen()
    {
        Canvas canvas = CreateCanvas();
        CreateBackground(canvas.transform);
        bool usesBackgroundArtwork = GetCurrentBackgroundSprite() != null;
        if (!usesBackgroundArtwork && showMoon)
        {
            CreateMoon(canvas.transform);
        }

        if (!usesBackgroundArtwork && showMapleDecorations)
        {
            CreateMapleDecoration(canvas.transform);
        }

        if (mode == FrontEndMode.Title)
        {
            titleMenuRoot = CreateScreenRoot("TitleMainMenuScreen", canvas.transform);
            optionsScreenRoot = CreateScreenRoot("OptionsScreen", canvas.transform);
            practiceScreenRoot = CreateScreenRoot("PracticeScreen", canvas.transform);
            BuildTitleScreen(titleMenuRoot.transform);
            BuildOptionsScreen(optionsScreenRoot.transform);
            BuildPracticeScreen(practiceScreenRoot.transform);
            ShowTitleMainMenu(false);
        }
        else
        {
            difficultyScreenRoot = CreateScreenRoot("DifficultySelectScreen", canvas.transform);
            playerScreenRoot = CreateScreenRoot("PlayerSelectScreen", canvas.transform);
            BuildDifficultySelectScreen(difficultyScreenRoot.transform);
            BuildPlayerSelectScreen(playerScreenRoot.transform);
            ShowDifficultySelection(false);
        }
    }

    private static GameObject CreateScreenRoot(string objectName, Transform parent)
    {
        GameObject root = new GameObject(objectName, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        SetStretch(root.GetComponent<RectTransform>());
        return root;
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
        Sprite backgroundSprite = GetCurrentBackgroundSprite();
        if (backgroundSprite != null)
        {
            background.sprite = backgroundSprite;
            background.color = Color.white;
            background.preserveAspect = true;
            AspectRatioFitter fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = backgroundSprite.rect.width / Mathf.Max(1f, backgroundSprite.rect.height);
            return;
        }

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

    private Sprite GetCurrentBackgroundSprite()
    {
        return mode == FrontEndMode.Title ? titleBackground : playerSelectBackground;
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
        string[] labels = { "GAME START", "OPTIONS", "PRACTICE", "MUSIC LOOM", "EXIT" };
        titleMenuTexts = new Text[labels.Length];
        for (int index = 0; index < labels.Length; index++)
        {
            Vector2 anchor = titleMenuAnchor;
            float centerOffset = (labels.Length - 1) * 0.5f;
            anchor.y += (centerOffset - index) * titleMenuSpacing / referenceResolution.y;
            bool locked = false;
            Button button = CreateTitleMenuButton(parent, labels[index], anchor, locked, index);
            titleMenuTexts[index] = button.GetComponentInChildren<Text>();
        }

        Text guide = CreateText(
            "Guide",
            parent,
            "↑ ↓ / LEFT STICK : SELECT　　Z / ENTER / A : OK",
            titleGuideFontSize,
            FontStyle.Normal,
            TextAnchor.LowerRight);
        SetRect(guide.rectTransform, new Vector2(0.45f, 0.025f), new Vector2(0.97f, 0.09f), Vector2.zero, Vector2.zero);
        guide.color = titleGuideColor;

        selectedTitleMenuIndex = 0;
        RefreshTitleMenuVisuals();
    }

    private void BuildOptionsScreen(Transform parent)
    {
        Image veil = CreateImage("OptionsVeil", parent, new Color(0.01f, 0.008f, 0.025f, 0.82f));
        SetStretch(veil.rectTransform);

        Image panel = CreateImage("OptionsPanel", parent, new Color(0.045f, 0.025f, 0.075f, 0.95f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 500f);

        Text title = CreateText(
            "OptionsTitle",
            panel.transform,
            "OPTIONS",
            42,
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.1f, 0.82f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero);
        title.color = new Color(1f, 0.93f, 0.76f, 1f);

        Text volumeLabel = CreateText(
            "MasterVolumeLabel",
            panel.transform,
            "MASTER VOLUME",
            23,
            FontStyle.Bold,
            TextAnchor.MiddleLeft);
        SetRect(volumeLabel.rectTransform, new Vector2(0.12f, 0.66f), new Vector2(0.72f, 0.77f), Vector2.zero, Vector2.zero);
        volumeLabel.color = buttonTextColor;

        masterVolumeValueText = CreateText(
            "MasterVolumeValue",
            panel.transform,
            string.Empty,
            22,
            FontStyle.Bold,
            TextAnchor.MiddleRight);
        SetRect(masterVolumeValueText.rectTransform, new Vector2(0.7f, 0.66f), new Vector2(0.88f, 0.77f), Vector2.zero, Vector2.zero);
        masterVolumeValueText.color = new Color(1f, 0.82f, 0.35f, 1f);

        masterVolumeSlider = CreateMasterVolumeSlider(panel.transform);
        masterVolumeSlider.SetValueWithoutNotify(
            Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume)));
        SetMasterVolume(masterVolumeSlider.value, false);

        Text controls = CreateText(
            "ControlsGuide",
            panel.transform,
            "操作方法\n移動：方向キー / 左スティック　　ショット：Z または A\nボム：X または S　　低速移動：SHIFT または SPACE　　ポーズ：ESC",
            18,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        SetRect(controls.rectTransform, new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.59f), Vector2.zero, Vector2.zero);
        controls.color = new Color(1f, 1f, 1f, 0.84f);

        mobileModeToggle = CreateMobileModeToggle(
            panel.transform,
            new Vector2(0.5f, 0.27f),
            new Vector2(430f, 54f));

        Button backButton = CreateTextOnlyButton(
            "OptionsBackButton",
            panel.transform,
            "BACK",
            new Vector2(0.5f, 0.09f),
            new Vector2(220f, 58f),
            25);
        backButton.onClick.AddListener(() => ShowTitleMainMenu(true));

        Text guide = CreateText(
            "OptionsInputGuide",
            parent,
            "← → : VOLUME　　T / RB : MOBILE　　X / ESC / B : BACK",
            17,
            FontStyle.Normal,
            TextAnchor.LowerCenter);
        SetRect(guide.rectTransform, new Vector2(0.18f, 0.015f), new Vector2(0.82f, 0.07f), Vector2.zero, Vector2.zero);
        guide.color = titleGuideColor;
    }

    private void BuildPracticeScreen(Transform parent)
    {
        Image veil = CreateImage("PracticeVeil", parent, new Color(0.01f, 0.008f, 0.025f, 0.82f));
        SetStretch(veil.rectTransform);

        Image panel = CreateImage("PracticePanel", parent, new Color(0.045f, 0.025f, 0.075f, 0.95f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 500f);

        Text title = CreateText(
            "PracticeTitle",
            panel.transform,
            "PRACTICE",
            42,
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.1f, 0.82f), new Vector2(0.9f, 0.96f), Vector2.zero, Vector2.zero);
        title.color = new Color(1f, 0.93f, 0.76f, 1f);

        practiceStageText = CreateText(
            "PracticeStage",
            panel.transform,
            string.Empty,
            34,
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        SetRect(practiceStageText.rectTransform, new Vector2(0.24f, 0.63f), new Vector2(0.76f, 0.77f), Vector2.zero, Vector2.zero);
        practiceStageText.color = Color.white;

        Button previousStage = CreateTextOnlyButton(
            "PreviousPracticeStage",
            panel.transform,
            "〈",
            new Vector2(0.18f, 0.7f),
            new Vector2(100f, 78f),
            48);
        previousStage.onClick.AddListener(() => ChangePracticeStage(-1, true));
        Button nextStage = CreateTextOnlyButton(
            "NextPracticeStage",
            panel.transform,
            "〉",
            new Vector2(0.82f, 0.7f),
            new Vector2(100f, 78f),
            48);
        nextStage.onClick.AddListener(() => ChangePracticeStage(1, true));

        practiceTargetText = CreateText(
            "PracticeTarget",
            panel.transform,
            "MODE SELECT",
            18,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        SetRect(practiceTargetText.rectTransform, new Vector2(0.24f, 0.51f), new Vector2(0.76f, 0.6f), Vector2.zero, Vector2.zero);
        practiceTargetText.color = new Color(1f, 1f, 1f, 0.72f);

        practiceTargetButtonTexts = new Text[2];
        Button fullStageButton = CreateTextOnlyButton(
            "FullStagePractice",
            panel.transform,
            "FULL STAGE",
            new Vector2(0.34f, 0.43f),
            new Vector2(250f, 62f),
            24);
        fullStageButton.onClick.AddListener(() => SelectPracticeTarget(PracticeRunTarget.FullStage, true));
        practiceTargetButtonTexts[0] = fullStageButton.GetComponentInChildren<Text>();

        Button bossButton = CreateTextOnlyButton(
            "BossPractice",
            panel.transform,
            "BOSS",
            new Vector2(0.66f, 0.43f),
            new Vector2(250f, 62f),
            24);
        bossButton.onClick.AddListener(() => SelectPracticeTarget(PracticeRunTarget.BossOnly, true));
        practiceTargetButtonTexts[1] = bossButton.GetComponentInChildren<Text>();

        practiceLoadoutText = CreateText(
            "PracticeLoadout",
            panel.transform,
            string.Empty,
            17,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        SetRect(practiceLoadoutText.rectTransform, new Vector2(0.12f, 0.26f), new Vector2(0.88f, 0.35f), Vector2.zero, Vector2.zero);
        practiceLoadoutText.color = new Color(1f, 1f, 1f, 0.72f);

        Button startButton = CreateTextOnlyButton(
            "PracticeStartButton",
            panel.transform,
            "START",
            new Vector2(0.64f, 0.1f),
            new Vector2(230f, 58f),
            25);
        startButton.onClick.AddListener(StartPractice);
        Button backButton = CreateTextOnlyButton(
            "PracticeBackButton",
            panel.transform,
            "BACK",
            new Vector2(0.36f, 0.1f),
            new Vector2(190f, 58f),
            25);
        backButton.onClick.AddListener(() => ShowTitleMainMenu(true));

        Text guide = CreateText(
            "PracticeInputGuide",
            parent,
            "↑ ↓ : STAGE　　← → : MODE　　Z / ENTER / A : START　　X / ESC / B : BACK",
            17,
            FontStyle.Normal,
            TextAnchor.LowerCenter);
        SetRect(guide.rectTransform, new Vector2(0.12f, 0.015f), new Vector2(0.88f, 0.07f), Vector2.zero, Vector2.zero);
        guide.color = titleGuideColor;

        RefreshPracticeSelection();
    }

    private Slider CreateMasterVolumeSlider(Transform parent)
    {
        Image track = CreateImage("MasterVolumeTrack", parent, new Color(1f, 1f, 1f, 0.2f));
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = trackRect.anchorMax = new Vector2(0.5f, 0.64f);
        trackRect.pivot = new Vector2(0.5f, 0.5f);
        trackRect.sizeDelta = new Vector2(570f, 18f);

        Image fill = CreateImage("Fill", track.transform, new Color(1f, 0.68f, 0.2f, 0.92f));
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image handle = CreateImage("Handle", track.transform, new Color(1f, 0.94f, 0.76f, 1f));
        RectTransform handleRect = handle.rectTransform;
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(30f, 42f);

        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.onValueChanged.AddListener(value => SetMasterVolume(value, true));
        AddPointerSelectSound(slider.gameObject);
        return slider;
    }

    private void SetMasterVolume(float value, bool save)
    {
        float clampedValue = Mathf.Clamp01(value);
        AudioListener.volume = clampedValue;

        if (masterVolumeSlider != null
            && !Mathf.Approximately(masterVolumeSlider.value, clampedValue))
        {
            masterVolumeSlider.SetValueWithoutNotify(clampedValue);
        }

        if (masterVolumeValueText != null)
        {
            masterVolumeValueText.text = $"{Mathf.RoundToInt(clampedValue * 100f)}%";
        }

        if (!save)
        {
            return;
        }

        PlayerPrefs.SetFloat(MasterVolumeKey, clampedValue);
        PlayerPrefs.Save();
    }

    private void AdjustMasterVolume(float delta)
    {
        float currentValue = masterVolumeSlider != null
            ? masterVolumeSlider.value
            : AudioListener.volume;
        SetMasterVolume(currentValue + delta, true);
        PlayMenuSelectSe();
    }

    private void ShowOptionsScreen()
    {
        titleScreenState = TitleScreenState.Options;
        SetTitleScreenRoots(mainMenu: false, options: true, practice: false);
        PlayMenuConfirmSe();
    }

    private void ShowPracticeScreen()
    {
        titleScreenState = TitleScreenState.Practice;
        SetTitleScreenRoots(mainMenu: false, options: false, practice: true);
        RefreshPracticeSelection();
        PlayMenuConfirmSe();
    }

    private void ShowTitleMainMenu(bool playSound)
    {
        titleScreenState = TitleScreenState.MainMenu;
        SetTitleScreenRoots(mainMenu: true, options: false, practice: false);
        if (playSound)
        {
            PlayMenuConfirmSe();
        }
    }

    private void SetTitleScreenRoots(bool mainMenu, bool options, bool practice)
    {
        if (titleMenuRoot != null)
        {
            titleMenuRoot.SetActive(mainMenu);
        }

        if (optionsScreenRoot != null)
        {
            optionsScreenRoot.SetActive(options);
        }

        if (practiceScreenRoot != null)
        {
            practiceScreenRoot.SetActive(practice);
        }
    }

    private void ChangePracticeStage(int direction, bool playSound)
    {
        selectedPracticeStage = (selectedPracticeStage - 1 + direction + 3) % 3 + 1;
        if (playSound)
        {
            PlayMenuSelectSe();
        }

        RefreshPracticeSelection();
    }

    private void SelectPracticeTarget(PracticeRunTarget target, bool playSound)
    {
        if (playSound && selectedPracticeTarget != target)
        {
            PlayMenuSelectSe();
        }

        selectedPracticeTarget = target;
        RefreshPracticeSelection();
    }

    private void RefreshPracticeSelection()
    {
        if (practiceStageText != null)
        {
            practiceStageText.text = $"STAGE {selectedPracticeStage:00}";
        }

        if (practiceTargetButtonTexts != null && practiceTargetButtonTexts.Length >= 2)
        {
            practiceTargetButtonTexts[0].color = selectedPracticeTarget == PracticeRunTarget.FullStage
                ? titleMenuSelectedColor
                : titleMenuUnselectedColor;
            practiceTargetButtonTexts[1].color = selectedPracticeTarget == PracticeRunTarget.BossOnly
                ? titleMenuSelectedColor
                : titleMenuUnselectedColor;
        }

        if (practiceLoadoutText != null)
        {
            int selectedType = Mathf.Clamp(PlayerPrefs.GetInt(SelectedPlayerKey, 0), 0, 1);
            string shotType = selectedType == 0 ? "FOCUS TYPE" : "WIDE TYPE";
            string difficulty = GameDifficultyRuntime.SelectedDifficulty.ToString().ToUpperInvariant();
            practiceLoadoutText.text = $"{difficulty} / {shotType}";
        }
    }

    private void StartPractice()
    {
        if (isTransitioning)
        {
            return;
        }

        PracticeRunRequest request = PracticeRunState.Prepare(
            selectedPracticeStage,
            selectedPracticeTarget);
        if (!Application.CanStreamedLevelBeLoaded(request.SceneName))
        {
            Debug.LogWarning($"Practice用Sceneをロードできません: {request.SceneName}");
            PracticeRunState.Clear();
            return;
        }

        isTransitioning = true;
        PlayMenuConfirmSe();
        StageRunState.ResetForNewRun();
        DebugStageSessionState.Reset();
        StageSceneTransitionState.Reset();
        StopFrontEndAudio();
        SceneManager.LoadScene(request.SceneName);
    }

    private void BuildDifficultySelectScreen(Transform parent)
    {
        Image veil = CreateImage("DifficultyVeil", parent, new Color(0.02f, 0.015f, 0.035f, 0.34f));
        SetStretch(veil.rectTransform);

        Text title = CreateText(
            "RankSelectTitle",
            parent,
            "Rank Select",
            42,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.2f, 0.86f), new Vector2(0.8f, 0.98f), Vector2.zero, Vector2.zero);
        title.color = new Color(1f, 0.96f, 0.88f, 0.96f);

        Text subtitle = CreateText(
            "RankSelectSubtitle",
            parent,
            "難易度を選択してください",
            18,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        SetRect(subtitle.rectTransform, new Vector2(0.25f, 0.82f), new Vector2(0.75f, 0.88f), Vector2.zero, Vector2.zero);
        subtitle.color = new Color(1f, 1f, 1f, 0.78f);

        string[] names = { "Easy", "Normal", "Hard", "Lunatic" };
        string[] ranks =
        {
            "Suica10万級",
            "フルパワー閉扉級",
            "都内タワマン85階級",
            "ちな中学の頃級"
        };
        string[] descriptions =
        {
            "弾速と弾数を抑えた、初めての方向け",
            "現在のゲームバランスそのままの標準難度",
            "Way数と追加弾が増える、上級者向け",
            "最速・最多の弾幕へ挑む、狂気の難度"
        };

        difficultyRows = new RectTransform[names.Length];
        difficultyNameTexts = new Text[names.Length];
        difficultyRankTexts = new Text[names.Length];
        difficultyDescriptionTexts = new Text[names.Length];
        difficultyMarkers = new Image[names.Length];

        for (int index = 0; index < names.Length; index++)
        {
            int capturedIndex = index;
            Image row = CreateImage(
                $"Difficulty_{names[index]}",
                parent,
                new Color(0.02f, 0.015f, 0.045f, 0.32f));
            RectTransform rowRect = row.rectTransform;
            rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(-135f + index * 90f, 165f - index * 105f);
            rowRect.sizeDelta = new Vector2(660f, 90f);
            difficultyRows[index] = rowRect;

            Button rowButton = row.gameObject.AddComponent<Button>();
            rowButton.transition = Selectable.Transition.None;
            rowButton.onClick.AddListener(() => SelectDifficulty(capturedIndex, true));
            AddPointerSelectSound(rowButton.gameObject);

            EventTrigger trigger = row.gameObject.GetComponent<EventTrigger>();
            EventTrigger.Entry pointerEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            pointerEntry.callback.AddListener(_ => SelectDifficulty(capturedIndex, false));
            trigger.triggers.Add(pointerEntry);

            Image marker = CreateImage("SelectionMarker", row.transform, Color.white);
            RectTransform markerRect = marker.rectTransform;
            markerRect.anchorMin = new Vector2(0f, 0.16f);
            markerRect.anchorMax = new Vector2(0f, 0.84f);
            markerRect.pivot = new Vector2(0f, 0.5f);
            markerRect.anchoredPosition = new Vector2(10f, 0f);
            markerRect.sizeDelta = new Vector2(5f, 0f);
            marker.raycastTarget = false;
            difficultyMarkers[index] = marker;

            Text nameText = CreateText(
                "DifficultyName",
                row.transform,
                names[index].ToUpperInvariant() + " MODE",
                24,
                FontStyle.Bold,
                TextAnchor.MiddleLeft);
            SetRect(nameText.rectTransform, new Vector2(0.04f, 0.53f), new Vector2(0.42f, 0.94f), Vector2.zero, Vector2.zero);
            nameText.raycastTarget = false;
            difficultyNameTexts[index] = nameText;

            Text rankText = CreateText(
                "DifficultyRank",
                row.transform,
                ranks[index],
                23,
                FontStyle.Bold,
                TextAnchor.MiddleLeft);
            SetRect(rankText.rectTransform, new Vector2(0.41f, 0.44f), new Vector2(0.97f, 0.94f), Vector2.zero, Vector2.zero);
            rankText.raycastTarget = false;
            difficultyRankTexts[index] = rankText;

            Text descriptionText = CreateText(
                "DifficultyDescription",
                row.transform,
                descriptions[index],
                14,
                FontStyle.Normal,
                TextAnchor.MiddleLeft);
            SetRect(descriptionText.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.97f, 0.47f), Vector2.zero, Vector2.zero);
            descriptionText.raycastTarget = false;
            difficultyDescriptionTexts[index] = descriptionText;
        }

        Button confirmButton = CreateTextOnlyButton(
            "DifficultyConfirmButton",
            parent,
            "SHOT TYPE SELECT",
            new Vector2(0.62f, 0.065f),
            new Vector2(270f, 58f),
            24);
        confirmButton.onClick.AddListener(ConfirmDifficulty);

        Button backButton = CreateTextOnlyButton(
            "DifficultyBackButton",
            parent,
            "BACK",
            new Vector2(0.38f, 0.065f),
            new Vector2(190f, 58f),
            25);
        backButton.onClick.AddListener(ReturnToTitle);

        selectedDifficulty = Mathf.Clamp(
            PlayerPrefs.GetInt(
                GameDifficultyRuntime.SelectedDifficultyKey,
                (int)GameDifficultyLevel.Normal),
            (int)GameDifficultyLevel.Easy,
            (int)GameDifficultyLevel.Lunatic);
        RefreshDifficultyVisuals();
    }

    private void BuildPlayerSelectScreen(Transform parent)
    {
        Text title = CreateText(
            "ShotTypeSelectTitle",
            parent,
            "SHOT TYPE SELECT",
            38,
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.2f, 0.83f), new Vector2(0.8f, 0.95f), Vector2.zero, Vector2.zero);
        title.color = new Color(1f, 0.96f, 0.86f, 0.96f);

        Image selectionPanel = CreateImage(
            "SelectionPanel",
            parent,
            new Color(0.025f, 0.02f, 0.055f, 0.46f));
        RectTransform panelRect = selectionPanel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.25f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(650f, 320f);

        selectedPlayerPortraitImage = CreateImage("SelectedPortrait", selectionPanel.transform, Color.white);
        selectedPlayerPortraitImage.preserveAspect = true;
        SetRect(
            selectedPlayerPortraitImage.rectTransform,
            new Vector2(0.34f, 0.55f),
            new Vector2(0.66f, 0.96f),
            Vector2.zero,
            Vector2.zero);

        Button leftButton = CreateTextOnlyButton(
            "PreviousPlayer",
            selectionPanel.transform,
            "〈",
            new Vector2(0.14f, 0.56f),
            new Vector2(120f, 150f),
            70);
        leftButton.onClick.AddListener(() => SelectPlayer(0, true));
        Button rightButton = CreateTextOnlyButton(
            "NextPlayer",
            selectionPanel.transform,
            "〉",
            new Vector2(0.86f, 0.56f),
            new Vector2(120f, 150f),
            70);
        rightButton.onClick.AddListener(() => SelectPlayer(1, true));

        selectedPlayerNameText = CreateText(
            "SelectedPlayerName",
            selectionPanel.transform,
            string.Empty,
            playerNameFontSize,
            FontStyle.Bold,
            TextAnchor.MiddleCenter);
        SetRect(
            selectedPlayerNameText.rectTransform,
            new Vector2(0.08f, 0.41f),
            new Vector2(0.92f, 0.54f),
            Vector2.zero,
            Vector2.zero);
        selectedPlayerNameText.color = playerNameColor;

        selectedPlayerDescriptionText = CreateText(
            "SelectedPlayerDescription",
            selectionPanel.transform,
            string.Empty,
            18,
            FontStyle.Normal,
            TextAnchor.UpperCenter);
        SetRect(
            selectedPlayerDescriptionText.rectTransform,
            new Vector2(0.08f, 0.24f),
            new Vector2(0.92f, 0.39f),
            Vector2.zero,
            Vector2.zero);
        selectedPlayerDescriptionText.color = new Color(1f, 1f, 1f, 0.82f);
        selectedPlayerDescriptionText.resizeTextForBestFit = true;
        selectedPlayerDescriptionText.resizeTextMinSize = 14;
        selectedPlayerDescriptionText.resizeTextMaxSize = 18;
        selectedPlayerDescriptionText.verticalOverflow = VerticalWrapMode.Truncate;

        Button confirmButton = CreateTextOnlyButton(
            "ConfirmButton",
            parent,
            "GAME START",
            new Vector2(0.62f, 0.065f),
            new Vector2(260f, 58f),
            25);
        confirmButton.onClick.AddListener(ConfirmPlayer);
        Button backButton = CreateTextOnlyButton(
            "BackButton",
            parent,
            "BACK",
            new Vector2(0.38f, 0.065f),
            new Vector2(190f, 58f),
            25);
        backButton.onClick.AddListener(() => ShowDifficultySelection(true));

        mobileModeToggle = CreateMobileModeToggle(
            parent,
            new Vector2(0.84f, 0.07f),
            new Vector2(300f, 54f));
        selectedPlayer = Mathf.Clamp(PlayerPrefs.GetInt(SelectedPlayerKey, 0), 0, 1);
        SelectPlayer(selectedPlayer, false);
    }

    private void SelectDifficulty(int index, bool playSound)
    {
        int difficultyCount = (int)GameDifficultyLevel.Lunatic + 1;
        int nextDifficulty = (index % difficultyCount + difficultyCount) % difficultyCount;
        if (playSound && nextDifficulty != selectedDifficulty)
        {
            PlayMenuSelectSe();
        }

        selectedDifficulty = nextDifficulty;
        RefreshDifficultyVisuals();
    }

    private void RefreshDifficultyVisuals()
    {
        if (difficultyRows == null)
        {
            return;
        }

        for (int index = 0; index < difficultyRows.Length; index++)
        {
            bool selected = index == selectedDifficulty;
            Color difficultyColor = GetDifficultyColor(index);
            Color subduedColor = difficultyColor;
            subduedColor.a = 0.34f;

            if (difficultyRows[index] != null)
            {
                difficultyRows[index].localScale = selected ? Vector3.one * 1.045f : Vector3.one;
                Image rowImage = difficultyRows[index].GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = selected
                        ? new Color(difficultyColor.r * 0.18f, difficultyColor.g * 0.18f, difficultyColor.b * 0.18f, 0.8f)
                        : new Color(0.02f, 0.015f, 0.045f, 0.25f);
                }
            }

            if (difficultyMarkers[index] != null)
            {
                difficultyMarkers[index].color = selected ? difficultyColor : subduedColor;
                difficultyMarkers[index].rectTransform.sizeDelta = new Vector2(selected ? 8f : 3f, 0f);
            }

            if (difficultyNameTexts[index] != null)
            {
                difficultyNameTexts[index].color = selected ? difficultyColor : subduedColor;
            }

            if (difficultyRankTexts[index] != null)
            {
                difficultyRankTexts[index].color = selected
                    ? new Color(1f, 0.96f, 0.86f, 1f)
                    : new Color(0.82f, 0.82f, 0.84f, 0.34f);
            }

            if (difficultyDescriptionTexts[index] != null)
            {
                difficultyDescriptionTexts[index].color = selected
                    ? new Color(1f, 1f, 1f, 0.86f)
                    : new Color(1f, 1f, 1f, 0.24f);
            }
        }
    }

    private Color GetDifficultyColor(int index)
    {
        switch ((GameDifficultyLevel)Mathf.Clamp(index, 0, 3))
        {
            case GameDifficultyLevel.Easy:
                return easyDifficultyColor;
            case GameDifficultyLevel.Hard:
                return hardDifficultyColor;
            case GameDifficultyLevel.Lunatic:
                return lunaticDifficultyColor;
            default:
                return normalDifficultyColor;
        }
    }

    private void ConfirmDifficulty()
    {
        GameDifficultyRuntime.SetSelectedDifficulty((GameDifficultyLevel)selectedDifficulty);
        PlayMenuConfirmSe();
        ShowPlayerSelection();
    }

    private void ShowDifficultySelection(bool playSound)
    {
        isDifficultySelectionActive = true;
        if (difficultyScreenRoot != null)
        {
            difficultyScreenRoot.SetActive(true);
        }

        if (playerScreenRoot != null)
        {
            playerScreenRoot.SetActive(false);
        }

        if (playSound)
        {
            PlayMenuConfirmSe();
        }
    }

    private void ShowPlayerSelection()
    {
        isDifficultySelectionActive = false;
        if (difficultyScreenRoot != null)
        {
            difficultyScreenRoot.SetActive(false);
        }

        if (playerScreenRoot != null)
        {
            playerScreenRoot.SetActive(true);
        }
    }

    private void SelectPlayer(int index, bool playSound)
    {
        int nextPlayer = Mathf.Clamp(index, 0, 1);
        if (playSound && nextPlayer != selectedPlayer)
        {
            PlayMenuSelectSe();
        }

        selectedPlayer = nextPlayer;
        if (selectedPlayerPortraitImage != null)
        {
            selectedPlayerPortraitImage.sprite = selectedPlayer == 0 ? player1Portrait : player2Portrait;
        }

        if (selectedPlayerNameText != null)
        {
            selectedPlayerNameText.text = selectedPlayer == 0 ? player1Name : player2Name;
        }

        if (selectedPlayerDescriptionText != null)
        {
            selectedPlayerDescriptionText.text = selectedPlayer == 0
                ? player1Description
                : player2Description;
        }
    }

    private Button CreateTitleMenuButton(
        Transform parent,
        string label,
        Vector2 anchor,
        bool locked,
        int menuIndex)
    {
        Button button = CreateTextOnlyButton(
            "TitleMenu" + menuIndex,
            parent,
            label,
            anchor,
            new Vector2(390f, 54f),
            30);
        button.interactable = !locked;
        if (locked)
        {
            Text labelText = button.GetComponentInChildren<Text>();
            labelText.color = titleMenuLockedColor;
            CreateLockCross(button.transform, 1f);
            CreateLockCross(button.transform, -1f);
            return button;
        }

        button.onClick.AddListener(() =>
        {
            SetTitleSelection(menuIndex, true);
            ActivateSelectedTitleMenu();
        });

        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = button.gameObject.AddComponent<EventTrigger>();
        }

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => SetTitleSelection(menuIndex, true));
        trigger.triggers.Add(entry);
        return button;
    }

    private void CreateLockCross(Transform parent, float direction)
    {
        Image line = CreateImage("LockedCross", parent, new Color(0.95f, 0.02f, 0.02f, 0.88f));
        RectTransform rect = line.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(300f, 4f);
        rect.localRotation = Quaternion.Euler(0f, 0f, direction * 8f);
        line.raycastTarget = false;
    }

    private void MoveTitleSelection(int direction)
    {
        int currentSelectableIndex = System.Array.IndexOf(
            SelectableTitleMenuIndices,
            selectedTitleMenuIndex);
        if (currentSelectableIndex < 0)
        {
            currentSelectableIndex = 0;
        }

        int nextSelectableIndex = (
            currentSelectableIndex
            + direction
            + SelectableTitleMenuIndices.Length)
            % SelectableTitleMenuIndices.Length;
        SetTitleSelection(SelectableTitleMenuIndices[nextSelectableIndex], true);
    }

    private void SetTitleSelection(int menuIndex, bool playSound)
    {
        if (playSound && selectedTitleMenuIndex != menuIndex)
        {
            PlayMenuSelectSe();
        }

        selectedTitleMenuIndex = menuIndex;
        RefreshTitleMenuVisuals();
    }

    private void RefreshTitleMenuVisuals()
    {
        if (titleMenuTexts == null)
        {
            return;
        }

        for (int index = 0; index < titleMenuTexts.Length; index++)
        {
            if (titleMenuTexts[index] == null)
            {
                continue;
            }

            titleMenuTexts[index].color = index == selectedTitleMenuIndex
                ? titleMenuSelectedColor
                : titleMenuUnselectedColor;
        }
    }

    private void ActivateSelectedTitleMenu()
    {
        switch (selectedTitleMenuIndex)
        {
            case 0:
                OpenPlayerSelect();
                break;
            case 1:
                ShowOptionsScreen();
                break;
            case 2:
                ShowPracticeScreen();
                break;
            case 3:
                OpenMusicLoom();
                break;
            case 4:
                QuitGame();
                break;
        }
    }

    private Button CreateTextOnlyButton(
        string objectName,
        Transform parent,
        string label,
        Vector2 anchor,
        Vector2 size,
        int fontSize)
    {
        Image hitArea = CreateImage(objectName, parent, new Color(0f, 0f, 0f, 0.001f));
        RectTransform rect = hitArea.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Button button = hitArea.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        AddPointerSelectSound(button.gameObject);

        Text text = CreateText("Label", hitArea.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetStretch(text.rectTransform);
        text.color = buttonTextColor;
        text.raycastTarget = false;
        return button;
    }

    private Toggle CreateMobileModeToggle(Transform parent, Vector2 anchor, Vector2 size)
    {
        GameObject root = new GameObject("MobileModeToggle", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = anchor;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = size;

        Text label = CreateText(
            "Label",
            root.transform,
            "スマホ・タブレット",
            18,
            FontStyle.Bold,
            TextAnchor.MiddleRight);
        SetRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(0.72f, 1f), Vector2.zero, Vector2.zero);
        label.color = new Color(1f, 1f, 1f, 0.85f);

        Image background = CreateImage("Background", root.transform, new Color(1f, 1f, 1f, 0.22f));
        RectTransform backgroundRect = background.rectTransform;
        backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.86f, 0.5f);
        backgroundRect.pivot = new Vector2(0.5f, 0.5f);
        backgroundRect.sizeDelta = new Vector2(76f, 36f);

        Image checkmark = CreateImage("Knob", background.transform, new Color(1f, 0.82f, 0.35f, 0.95f));
        RectTransform checkmarkRect = checkmark.rectTransform;
        checkmarkRect.anchorMin = new Vector2(0.54f, 0.12f);
        checkmarkRect.anchorMax = new Vector2(0.94f, 0.88f);
        checkmarkRect.offsetMin = Vector2.zero;
        checkmarkRect.offsetMax = Vector2.zero;

        Toggle toggle = background.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = checkmark;
        toggle.SetIsOnWithoutNotify(MobileTouchControls.IsEnabled);
        toggle.onValueChanged.AddListener(SetMobileModeEnabled);
        return toggle;
    }

    private void SetMobileModeEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(MobileTouchControls.EnabledPlayerPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        PlayMenuSelectSe();
    }

    private void ConfirmPlayer()
    {
        if (isTransitioning)
        {
            return;
        }

        PlayerPrefs.SetInt(SelectedPlayerKey, selectedPlayer);
        PlayerPrefs.Save();
        PracticeRunState.Clear();
        StageRunState.ResetForNewRun();
        DebugStageSessionState.Reset();
        StageSceneTransitionState.Reset();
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

    private void OpenMusicLoom()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        PlayMenuConfirmSe();
        SceneManager.LoadScene(musicLoomSceneName);
    }

    private void ReturnToTitle()
    {
        if (isTransitioning)
        {
            return;
        }

        isTransitioning = true;
        PlayMenuConfirmSe();
        SceneManager.LoadScene(string.IsNullOrWhiteSpace(titleSceneName) ? "Title" : titleSceneName);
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
        if (frontEndBgmSource != null)
        {
            frontEndBgmSource.Stop();
        }

        if (frontEndSeSource != null)
        {
            frontEndSeSource.Stop();
        }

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
        // FrontEndの方向・決定・取消はUpdate内で一元処理します。
        // UI Module側にも同じActionを残すと、クリック後に選択されたButtonへSubmitが入り、
        // PracticeのStage変更と開始などが同一フレームで二重実行されます。
        inputModule.move = null;
        inputModule.submit = null;
        inputModule.cancel = null;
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

    private Font CreateJapaneseFont(int size)
    {
        return JapaneseFontReference.GetDisplay(size);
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
