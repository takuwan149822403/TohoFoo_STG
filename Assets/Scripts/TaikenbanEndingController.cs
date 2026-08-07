using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TaikenbanEndingController : MonoBehaviour
{
    [Header("Ending Assets")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite[] girlFrames;
    [SerializeField] private Sprite[] girl2Frames;
    [SerializeField] private AudioClip endingBgm;
    [SerializeField] private AudioClip resultSe;
    [SerializeField] private AudioClip returnConfirmSe;
    [SerializeField] private Font japaneseFont;
    [SerializeField] private TextAsset settingsIni;

    [Header("Scene")]
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private string settingsRelativePath =
        "Scenes/TaikenbanEndingSetting/Taikenban_Ending.ini";

    [Header("Fallback Presentation")]
    [SerializeField, Min(0f)] private float whiteFadeSeconds = 1.2f;
    [SerializeField, Min(0f)] private float resultFadeSeconds = 1.1f;
    [SerializeField, Min(0f)] private float animationStartDelaySeconds = 0.8f;
    [SerializeField, Min(0f)] private float titleButtonDelaySeconds = 3f;
    [SerializeField, Min(0.01f)] private float girlFrameSeconds = 0.28f;
    [SerializeField, Min(0.01f)] private float girl2FrameSeconds = 0.24f;
    [SerializeField, Min(0.1f)] private float girlNativeScale = 0.9f;
    [SerializeField, Min(0.1f)] private float girl2NativeScale = 0.82f;

    private const int ReferenceWidth = 1280;
    private const int ReferenceHeight = 720;

    private CanvasGroup whiteoutGroup;
    private CanvasGroup resultGroup;
    private CanvasGroup titleButtonGroup;
    private RectTransform girlRect;
    private RectTransform girl2Rect;
    private Image girlImage;
    private Image girl2Image;
    private AudioSource bgmSource;
    private AudioSource seSource;
    private Font runtimeJapaneseFont;
    private bool returningToTitle;
    private EndingSettings settings;

    private void Awake()
    {
        Time.timeScale = 1f;
        settings = EndingSettings.Load(settingsRelativePath, settingsIni);
        ApplySettings();
        runtimeJapaneseFont = japaneseFont != null ? japaneseFont : CreateJapaneseFont(36);
        EnsureEventSystem();
        EnsureCameraAndAudioListener();
        BuildPresentation();
        PlayEndingBgm();
        seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;
        seSource.loop = false;
        seSource.spatialBlend = 0f;
    }

    private void Start()
    {
        StartCoroutine(PlayEndingSequence());
    }

    public static long CalculateTotalScore(int score, int life, int bomb, int graze)
    {
        long safeScore = Math.Max(0, score);
        long safeLife = Math.Max(0, life);
        long safeBomb = Math.Max(0, bomb);
        long safeGraze = Math.Max(0, graze);
        double total =
            safeScore
            + safeLife * 10000d
            + safeBomb * 3000d
            + safeScore * 0.01d * safeGraze;
        return Math.Max(0L, (long)Math.Round(total, MidpointRounding.AwayFromZero));
    }

    private void ApplySettings()
    {
        whiteFadeSeconds = settings.GetFloat("Timing", "WhiteFadeSeconds", whiteFadeSeconds);
        resultFadeSeconds = settings.GetFloat("Timing", "ResultFadeSeconds", resultFadeSeconds);
        animationStartDelaySeconds = settings.GetFloat(
            "Timing",
            "AnimationStartDelaySeconds",
            animationStartDelaySeconds);
        titleButtonDelaySeconds = settings.GetFloat(
            "Timing",
            "TitleButtonDelaySeconds",
            titleButtonDelaySeconds);
        girlFrameSeconds = settings.GetFloat("Animation", "GirlFrameSeconds", girlFrameSeconds);
        girl2FrameSeconds = settings.GetFloat("Animation", "Girl2FrameSeconds", girl2FrameSeconds);
    }

    private void BuildPresentation()
    {
        GameObject canvasObject = new GameObject(
            "EndingCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("Background", canvas.transform, backgroundSprite);
        Stretch(background.rectTransform);
        background.preserveAspect = false;
        background.raycastTarget = false;

        girlImage = CreateImage("Girl", canvas.transform, FirstFrame(girlFrames));
        girlRect = girlImage.rectTransform;
        SetupCharacterRect(girlRect, girlImage.sprite, girlNativeScale);
        girlRect.pivot = new Vector2(0.5f, 0f);
        girlImage.enabled = false;

        girl2Image = CreateImage("Girl2", canvas.transform, FirstFrame(girl2Frames));
        girl2Rect = girl2Image.rectTransform;
        SetupCharacterRect(girl2Rect, girl2Image.sprite, girl2NativeScale);
        girl2Image.enabled = false;

        resultGroup = CreateResultPanel(canvas.transform);
        resultGroup.alpha = 0f;

        titleButtonGroup = CreateTitleButton(canvas.transform);
        titleButtonGroup.alpha = 0f;
        titleButtonGroup.interactable = false;
        titleButtonGroup.blocksRaycasts = false;

        Image whiteout = CreateImage("Whiteout", canvas.transform, null);
        Stretch(whiteout.rectTransform);
        whiteout.color = Color.white;
        whiteout.raycastTarget = false;
        whiteout.transform.SetAsLastSibling();
        whiteoutGroup = whiteout.gameObject.AddComponent<CanvasGroup>();
        whiteoutGroup.alpha = 1f;
    }

    private CanvasGroup CreateResultPanel(Transform parent)
    {
        GameObject panelObject = new GameObject(
            "Result",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup));
        panelObject.transform.SetParent(parent, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.72f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(620f, 190f);

        Image panel = panelObject.GetComponent<Image>();
        panel.color = new Color(0.025f, 0.035f, 0.06f, 0.7f);
        panel.raycastTarget = false;

        TextMeshProUGUI text = CreateText("ResultText", panelObject.transform);
        SetRect(
            text.rectTransform,
            new Vector2(0f, 0.4f),
            Vector2.one,
            new Vector2(24f, 0f),
            new Vector2(-24f, -12f));
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 37f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(1f, 0.96f, 0.82f, 1f);

        EndingScoreData scoreData;
        if (!TaikenbanEndingRunState.TryConsume(out scoreData))
        {
            scoreData = new EndingScoreData(
                settings.GetInt("Preview", "Score", 100000),
                settings.GetInt("Preview", "Life", 3),
                settings.GetInt("Preview", "Bomb", 2),
                settings.GetInt("Preview", "Graze", 100));
        }

        string evaluation = settings.GetEvaluation(scoreData.TotalScore);
        text.text = $"TOTAL SCORE\n{scoreData.TotalScore:N0}";

        Text evaluationText = CreateJapaneseText("EvaluationText", panelObject.transform);
        SetRect(
            evaluationText.rectTransform,
            Vector2.zero,
            new Vector2(1f, 0.36f),
            new Vector2(16f, 4f),
            new Vector2(-16f, 0f));
        evaluationText.text = $"評価  {evaluation}";
        evaluationText.alignment = TextAnchor.MiddleCenter;
        evaluationText.fontSize = 36;
        evaluationText.fontStyle = FontStyle.Bold;
        evaluationText.color = new Color(0.97f, 0.84f, 0.43f, 1f);
        evaluationText.raycastTarget = false;
        return panelObject.GetComponent<CanvasGroup>();
    }

    private CanvasGroup CreateTitleButton(Transform parent)
    {
        GameObject buttonObject = new GameObject(
            "ReturnToTitleButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(CanvasGroup));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.12f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(320f, 68f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.08f, 0.1f, 0.16f, 0.82f);

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.88f, 0.55f, 1f);
        colors.pressedColor = new Color(0.8f, 0.66f, 0.3f, 1f);
        button.colors = colors;
        button.onClick.AddListener(ReturnToTitle);

        Text text = CreateJapaneseText("Label", buttonObject.transform);
        Stretch(text.rectTransform);
        text.text = settings.GetString("Text", "ReturnToTitle", "タイトルに戻る");
        text.alignment = TextAnchor.MiddleCenter;
        text.fontSize = 27;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.raycastTarget = false;
        return buttonObject.GetComponent<CanvasGroup>();
    }

    private IEnumerator PlayEndingSequence()
    {
        yield return FadeCanvasGroup(whiteoutGroup, 1f, 0f, whiteFadeSeconds);
        yield return new WaitForSeconds(0.25f);
        PlayEndingSe(resultSe);
        yield return FadeCanvasGroup(resultGroup, 0f, 1f, resultFadeSeconds);
        yield return new WaitForSeconds(animationStartDelaySeconds);

        StartCoroutine(AnimateGirl());
        StartCoroutine(AnimateGirl2());

        yield return new WaitForSeconds(titleButtonDelaySeconds);
        titleButtonGroup.interactable = true;
        titleButtonGroup.blocksRaycasts = true;
        yield return FadeCanvasGroup(titleButtonGroup, 0f, 1f, 0.55f);
    }

    private IEnumerator AnimateGirl()
    {
        if (girlImage == null || girlRect == null || girlFrames == null || girlFrames.Length == 0)
        {
            yield break;
        }

        girlImage.enabled = true;
        Vector2 start = new Vector2(-770f, -335f);
        Vector2 destination = new Vector2(-350f, -335f);
        float entranceSeconds = settings.GetFloat("Animation", "GirlEntranceSeconds", 3.4f);
        float elapsed = 0f;
        int walkingStart = girlFrames.Length >= 16 ? 8 : 0;
        int walkingFrameCount = Mathf.Clamp(2, 1, girlFrames.Length - walkingStart);

        while (elapsed < entranceSeconds)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, entranceSeconds));
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            Vector2 position = Vector2.LerpUnclamped(start, destination, eased);
            position.y += Mathf.Abs(Mathf.Sin(elapsed * 11f)) * 10f;
            girlRect.anchoredPosition = position;
            SetAnimationFrame(
                girlImage,
                girlFrames,
                walkingFrameCount,
                elapsed,
                girlFrameSeconds,
                walkingStart,
                girlRect,
                girlNativeScale);
            yield return null;
        }

        int continueSignFrame = Mathf.Min(4, girlFrames.Length - 1);
        int developmentSignFrame = Mathf.Min(5, girlFrames.Length - 1);
        int activeSignFrame = continueSignFrame;
        ApplyFrame(girlImage, girlRect, girlFrames[activeSignFrame], girlNativeScale);
        girlImage.color = Color.white;
        float signHoldSeconds = settings.GetFloat("Animation", "GirlSignHoldSeconds", 2.4f);
        float signFadeSeconds = settings.GetFloat("Animation", "GirlSignFadeSeconds", 0.3f);
        elapsed = 0f;
        while (true)
        {
            float holdElapsed = 0f;
            while (holdElapsed < signHoldSeconds)
            {
                holdElapsed += Time.deltaTime;
                elapsed += Time.deltaTime;
                UpdateGirlSignPose(destination, elapsed);
                yield return null;
            }

            yield return FadeCharacter(girlImage, destination, elapsed, 1f, 0f, signFadeSeconds);
            elapsed += signFadeSeconds;
            activeSignFrame = activeSignFrame == continueSignFrame
                ? developmentSignFrame
                : continueSignFrame;
            ApplyFrame(girlImage, girlRect, girlFrames[activeSignFrame], girlNativeScale);
            yield return FadeCharacter(girlImage, destination, elapsed, 0f, 1f, signFadeSeconds);
            elapsed += signFadeSeconds;
        }
    }

    private void UpdateGirlSignPose(Vector2 destination, float elapsed)
    {
        girlRect.anchoredPosition = destination + Vector2.up * Mathf.Sin(elapsed * 2.4f) * 5f;
        girlRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 2.1f) * 4f);
    }

    private IEnumerator FadeCharacter(
        Image image,
        Vector2 destination,
        float animationElapsed,
        float from,
        float to,
        float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            animationElapsed += Time.deltaTime;
            UpdateGirlSignPose(destination, animationElapsed);
            Color color = image.color;
            color.a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
            image.color = color;
            yield return null;
        }

        Color finalColor = image.color;
        finalColor.a = to;
        image.color = finalColor;
    }

    private IEnumerator AnimateGirl2()
    {
        if (girl2Image == null || girl2Rect == null || girl2Frames == null || girl2Frames.Length == 0)
        {
            yield break;
        }

        girl2Image.enabled = true;
        Vector2 start = new Vector2(760f, 180f);
        Vector2 entranceDestination = new Vector2(330f, 150f);
        float entranceSeconds = settings.GetFloat("Animation", "Girl2EntranceSeconds", 2.5f);
        float elapsed = 0f;

        while (elapsed < entranceSeconds)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / Mathf.Max(0.01f, entranceSeconds)));
            girl2Rect.anchoredPosition = Vector2.LerpUnclamped(start, entranceDestination, progress);
            SetAnimationFrame(
                girl2Image,
                girl2Frames,
                Mathf.Min(4, girl2Frames.Length),
                elapsed,
                girl2FrameSeconds,
                0,
                girl2Rect,
                girl2NativeScale);
            yield return null;
        }

        float orbitSeconds = settings.GetFloat("Animation", "Girl2OrbitSeconds", 8f);
        elapsed = 0f;
        while (true)
        {
            elapsed += Time.deltaTime;
            float phase = Mathf.Repeat(elapsed, orbitSeconds) / Mathf.Max(0.01f, orbitSeconds);
            float angle = phase * Mathf.PI * 2f;
            Vector2 position = new Vector2(
                Mathf.Cos(angle) * 330f,
                145f + Mathf.Sin(angle) * 70f);

            // 周回の後半で画面中央へ急降下し、そのまま上空へ復帰します。
            if (phase >= 0.55f && phase <= 0.78f)
            {
                float dive = (phase - 0.55f) / 0.23f;
                position.x = Mathf.Lerp(position.x, 80f, Mathf.Sin(dive * Mathf.PI));
                position.y -= Mathf.Sin(dive * Mathf.PI) * 350f;
                SetAnimationProgressFrame(
                    girl2Image,
                    girl2Rect,
                    girl2Frames,
                    4,
                    5,
                    dive,
                    girl2NativeScale);
            }
            else if (phase > 0.78f && phase <= 0.95f)
            {
                float recovery = (phase - 0.78f) / 0.17f;
                SetAnimationProgressFrame(
                    girl2Image,
                    girl2Rect,
                    girl2Frames,
                    9,
                    5,
                    recovery,
                    girl2NativeScale);
            }
            else
            {
                SetAnimationFrame(
                    girl2Image,
                    girl2Frames,
                    Mathf.Min(4, girl2Frames.Length),
                    elapsed,
                    girl2FrameSeconds,
                    0,
                    girl2Rect,
                    girl2NativeScale);
            }

            girl2Rect.anchoredPosition = position;
            girl2Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(angle) * 11f);
            yield return null;
        }
    }

    private void ReturnToTitle()
    {
        if (returningToTitle)
        {
            return;
        }

        returningToTitle = true;
        PlayEndingSe(returnConfirmSe);
        titleButtonGroup.interactable = false;
        titleButtonGroup.blocksRaycasts = false;
        StartCoroutine(ReturnToTitleRoutine());
    }

    private IEnumerator ReturnToTitleRoutine()
    {
        yield return FadeCanvasGroup(whiteoutGroup, 0f, 1f, 0.7f);
        TaikenbanEndingRunState.Reset();
        StageRunState.ResetForNewRun();
        SceneManager.LoadScene(titleSceneName);
    }

    private void PlayEndingBgm()
    {
        if (endingBgm == null)
        {
            return;
        }

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = settings.GetFloat("Audio", "BgmVolume", 0.55f);
        bgmSource.clip = endingBgm;
        bgmSource.Play();
    }

    private void PlayEndingSe(AudioClip clip)
    {
        if (clip == null || seSource == null)
        {
            return;
        }

        seSource.PlayOneShot(clip, settings.GetFloat("Audio", "SeVolume", 0.75f));
    }

    private static IEnumerator FadeCanvasGroup(
        CanvasGroup group,
        float from,
        float to,
        float duration)
    {
        if (group == null)
        {
            yield break;
        }

        group.alpha = from;
        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            group.alpha = Mathf.Lerp(from, to, progress);
            yield return null;
        }

        group.alpha = to;
    }

    private static void SetAnimationFrame(
        Image image,
        Sprite[] frames,
        int frameCount,
        float elapsed,
        float frameSeconds,
        int startIndex,
        RectTransform targetRect,
        float nativeScale)
    {
        if (image == null || frames == null || frames.Length == 0)
        {
            return;
        }

        int safeCount = Mathf.Clamp(frameCount, 1, frames.Length - startIndex);
        int index = startIndex + Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, frameSeconds)) % safeCount;
        ApplyFrame(image, targetRect, frames[index], nativeScale);
    }

    private static void SetAnimationProgressFrame(
        Image image,
        RectTransform targetRect,
        Sprite[] frames,
        int startIndex,
        int frameCount,
        float progress,
        float nativeScale)
    {
        if (image == null || frames == null || frames.Length == 0 || startIndex >= frames.Length)
        {
            return;
        }

        int safeCount = Mathf.Clamp(frameCount, 1, frames.Length - startIndex);
        int offset = Mathf.Min(safeCount - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * safeCount));
        ApplyFrame(image, targetRect, frames[startIndex + offset], nativeScale);
    }

    private static void ApplyFrame(Image image, RectTransform targetRect, Sprite frame, float nativeScale)
    {
        if (image == null || frame == null)
        {
            return;
        }

        image.sprite = frame;
        if (targetRect != null)
        {
            targetRect.sizeDelta = frame.rect.size * Mathf.Max(0.1f, nativeScale);
        }
    }

    private static Sprite FirstFrame(Sprite[] frames)
    {
        if (frames == null)
        {
            return null;
        }

        foreach (Sprite frame in frames)
        {
            if (frame != null)
            {
                return frame;
            }
        }

        return null;
    }

    private static Image CreateImage(string objectName, Transform parent, Sprite sprite)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        return image;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private Text CreateJapaneseText(string objectName, Transform parent)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = runtimeJapaneseFont;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void SetupCharacterRect(RectTransform rect, Sprite sprite, float nativeScale)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = sprite != null
            ? sprite.rect.size * Mathf.Max(0.1f, nativeScale)
            : new Vector2(200f, 300f);
        Image image = rect.GetComponent<Image>();
        if (image != null)
        {
            image.preserveAspect = false;
            image.raycastTarget = false;
        }
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void Stretch(RectTransform rect, float horizontalInset = 0f, float verticalInset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalInset, verticalInset);
        rect.offsetMax = new Vector2(-horizontalInset, -verticalInset);
    }

    private static Font CreateJapaneseFont(int size)
    {
        return JapaneseFontReference.GetDisplay(size);
    }

    private static void EnsureCameraAndAudioListener()
    {
        Camera camera = FindAnyObjectByType<Camera>();
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("EndingCamera", typeof(Camera));
            camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        if (FindAnyObjectByType<AudioListener>() == null)
        {
            camera.gameObject.AddComponent<AudioListener>();
        }
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            eventSystem = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
        }

        InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (module == null)
        {
            module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        module.AssignDefaultActions();
    }

    private sealed class EndingSettings
    {
        private readonly Dictionary<string, string> values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static EndingSettings Load(string relativePath, TextAsset settingsAsset)
        {
            EndingSettings result = new EndingSettings();
            string settingsText =
                settingsAsset != null ? settingsAsset.text : string.Empty;

#if UNITY_EDITOR
            string path = Path.Combine(Application.dataPath, relativePath);
            if (File.Exists(path))
            {
                settingsText = File.ReadAllText(path);
            }
#endif

            string section = string.Empty;
            using (StringReader reader = new StringReader(settingsText))
            {
                string rawLine;
                while ((rawLine = reader.ReadLine()) != null)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    {
                        continue;
                    }

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();
                    result.values[section + "." + key] = value;
                }
            }

            return result;
        }

        public string GetString(string section, string key, string fallback)
        {
            return values.TryGetValue(section + "." + key, out string value)
                ? value
                : fallback;
        }

        public int GetInt(string section, string key, int fallback)
        {
            return int.TryParse(
                GetString(section, key, string.Empty),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int value)
                ? value
                : fallback;
        }

        public float GetFloat(string section, string key, float fallback)
        {
            return float.TryParse(
                GetString(section, key, string.Empty),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float value)
                ? Mathf.Max(0f, value)
                : fallback;
        }

        public string GetEvaluation(long totalScore)
        {
            long rankS = GetInt("Evaluation", "S", 1000000);
            long rankA = GetInt("Evaluation", "A", 500000);
            long rankB = GetInt("Evaluation", "B", 250000);
            return totalScore >= rankS
                ? "S"
                : totalScore >= rankA
                    ? "A"
                    : totalScore >= rankB
                        ? "B"
                        : "C";
        }
    }
}

public readonly struct EndingScoreData
{
    public int Score { get; }
    public int Life { get; }
    public int Bomb { get; }
    public int Graze { get; }
    public long TotalScore { get; }

    public EndingScoreData(int score, int life, int bomb, int graze)
    {
        Score = Mathf.Max(0, score);
        Life = Mathf.Max(0, life);
        Bomb = Mathf.Max(0, bomb);
        Graze = Mathf.Max(0, graze);
        TotalScore = TaikenbanEndingController.CalculateTotalScore(Score, Life, Bomb, Graze);
    }
}

public static class TaikenbanEndingRunState
{
    private static bool hasResult;
    private static EndingScoreData result;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnGameStart()
    {
        Reset();
    }

    public static void Prepare(int score, int life, int bomb, int graze)
    {
        result = new EndingScoreData(score, life, bomb, graze);
        hasResult = true;
    }

    public static bool TryConsume(out EndingScoreData scoreData)
    {
        scoreData = result;
        bool available = hasResult;
        hasResult = false;
        return available;
    }

    public static void Reset()
    {
        hasResult = false;
        result = default;
    }
}
