using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum DialogueSpeakerSide
{
    Left,
    Right
}

[Serializable]
public class DialogueLine
{
    // どちらの立ち絵を話者として強調するかを決めます。
    public DialogueSpeakerSide speakerSide;
    public string speakerName;
    [TextArea(2, 4)] public string text;
    public Sprite leftPortraitOverride;
    public Sprite rightPortraitOverride;

    public DialogueLine(DialogueSpeakerSide speakerSide, string speakerName, string text)
    {
        this.speakerSide = speakerSide;
        this.speakerName = speakerName;
        this.text = text;
    }
}

[Serializable]
public class DialogueSequence
{
    // 左側と右側に表示する立ち絵です。中ボス会話では左が主人公、右が敵です。
    public Sprite leftPortrait;
    public Sprite rightPortrait;
    public DialogueLine[] lines;

    public DialogueSequence(Sprite leftPortrait, Sprite rightPortrait, DialogueLine[] lines)
    {
        this.leftPortrait = leftPortrait;
        this.rightPortrait = rightPortrait;
        this.lines = lines;
    }
}

public class DialogueController : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1280f, 720f);
    [SerializeField] private float portraitHeight = 470f;
    [SerializeField] private float portraitBottom = 70f;
    [SerializeField] private float dialogueBoxHeight = 156f;
    [SerializeField] private float maxDialogueBoxHeight = 230f;
    [SerializeField, Range(16, 32)] private int speakerNameFontSize = 24;
    [SerializeField, Range(16, 32)] private int dialogueBodyFontSize = 24;
    [SerializeField, Range(0f, 0.4f)] private float dialogueBoxLeftInsetRatio = 0.14f;
    [SerializeField, Range(0.2f, 0.5f)] private float portraitMaxWidthRatio = 0.42f;
    [SerializeField, Range(0f, 0.1f)] private float portraitHorizontalInsetRatio = 0.02f;

    [Header("Colors")]
    [SerializeField] private Color dialogueBoxColor = new Color(0f, 0f, 0f, 0.68f);
    [SerializeField] private Color activePortraitColor = Color.white;
    [SerializeField] private Color inactivePortraitColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);

    private Canvas canvas;
    private RectTransform playAreaLayoutRect;
    private RectTransform leftPortraitViewport;
    private RectTransform rightPortraitViewport;
    private Image leftPortraitImage;
    private Image rightPortraitImage;
    private Text speakerNameText;
    private Text bodyText;
    private RectTransform dialogueBoxRect;
    private bool isPlaying;

    public bool IsPlaying => isPlaying;

    public IEnumerator Play(DialogueSequence sequence, Action<int> onLineShown = null)
    {
        if (sequence == null || sequence.lines == null || sequence.lines.Length == 0)
        {
            yield break;
        }

        EnsureView();
        leftPortraitImage.sprite = sequence.leftPortrait;
        rightPortraitImage.sprite = sequence.rightPortrait;
        SetViewVisible(true);
        UpdateDialogueLayout();
        isPlaying = true;

        for (int lineIndex = 0; lineIndex < sequence.lines.Length; lineIndex++)
        {
            DialogueLine line = sequence.lines[lineIndex];
            ShowLine(sequence, line);
            onLineShown?.Invoke(lineIndex);
            yield return WaitForAdvanceInput();
        }

        SetViewVisible(false);
        isPlaying = false;
    }

    private void EnsureView()
    {
        if (canvas != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("DialogueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.SetActive(false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject layoutObject = new GameObject("PlayAreaLayout", typeof(RectTransform));
        layoutObject.transform.SetParent(canvas.transform, false);
        playAreaLayoutRect = layoutObject.GetComponent<RectTransform>();
        SetPlayAreaLayoutAnchors(0f, 0.68f, 0f, 1f);

        leftPortraitImage = CreatePortrait(
            "LeftPortrait",
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            out leftPortraitViewport);
        rightPortraitImage = CreatePortrait(
            "RightPortrait",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            out rightPortraitViewport);

        Image boxImage = CreateImage("DialogueBox", playAreaLayoutRect);
        boxImage.color = dialogueBoxColor;
        dialogueBoxRect = boxImage.rectTransform;
        dialogueBoxRect.anchorMin = new Vector2(dialogueBoxLeftInsetRatio, 0f);
        dialogueBoxRect.anchorMax = new Vector2(1f, 0f);
        dialogueBoxRect.pivot = new Vector2(0.5f, 0f);
        dialogueBoxRect.anchoredPosition = new Vector2(0f, 14f);
        dialogueBoxRect.sizeDelta = new Vector2(0f, dialogueBoxHeight);

        speakerNameText = CreateText("SpeakerName", dialogueBoxRect, speakerNameFontSize, FontStyle.Bold);
        RectTransform nameRect = speakerNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.offsetMin = new Vector2(22f, -50f);
        nameRect.offsetMax = new Vector2(-22f, -10f);
        // 日本語フォントの行高がRectを少し超えても、話者名の行全体を消さないようにします。
        speakerNameText.horizontalOverflow = HorizontalWrapMode.Overflow;
        speakerNameText.verticalOverflow = VerticalWrapMode.Overflow;
        speakerNameText.font = JapaneseFontReference.GetDisplay(speakerNameFontSize);

        bodyText = CreateText("Body", dialogueBoxRect, dialogueBodyFontSize, FontStyle.Normal);
        RectTransform bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(22f, 14f);
        bodyRect.offsetMax = new Vector2(-22f, -56f);
        // 全セリフで同じ文字サイズを使い、長文時は枠の高さを広げて対応します。
        bodyText.resizeTextForBestFit = false;

        SetViewVisible(false);
    }

    private void UpdateDialogueLayout()
    {
        if (playAreaLayoutRect == null || dialogueBoxRect == null)
        {
            return;
        }

        Camera targetCamera = Camera.main;
        GameObject playAreaObject = GameObject.Find("PlayArea");
        if (playAreaObject == null)
        {
            playAreaObject = GameObject.Find("PlayerArea");
        }

        Collider2D playAreaCollider = playAreaObject != null
            ? playAreaObject.GetComponent<Collider2D>()
            : null;
        if (targetCamera == null || playAreaCollider == null)
        {
            SetPlayAreaLayoutAnchors(0f, 0.68f, 0f, 1f);
            UpdatePortraitLayout();
            return;
        }

        Bounds bounds = playAreaCollider.bounds;
        Vector3 minimumScreenPoint = targetCamera.WorldToScreenPoint(bounds.min);
        Vector3 maximumScreenPoint = targetCamera.WorldToScreenPoint(bounds.max);
        float inverseScreenWidth = 1f / Mathf.Max(1f, Screen.width);
        float inverseScreenHeight = 1f / Mathf.Max(1f, Screen.height);
        float playAreaLeft = minimumScreenPoint.x * inverseScreenWidth;
        float playAreaRight = maximumScreenPoint.x * inverseScreenWidth;
        float playAreaBottom = minimumScreenPoint.y * inverseScreenHeight;
        float playAreaTop = maximumScreenPoint.y * inverseScreenHeight;
        playAreaLeft = Mathf.Clamp01(playAreaLeft);
        playAreaRight = Mathf.Clamp01(playAreaRight);
        playAreaBottom = Mathf.Clamp01(playAreaBottom);
        playAreaTop = Mathf.Clamp01(playAreaTop);

        if (playAreaRight <= playAreaLeft || playAreaTop <= playAreaBottom)
        {
            return;
        }

        SetPlayAreaLayoutAnchors(playAreaLeft, playAreaRight, playAreaBottom, playAreaTop);
        UpdatePortraitLayout();
    }

    private void SetPlayAreaLayoutAnchors(float left, float right, float bottom, float top)
    {
        playAreaLayoutRect.anchorMin = new Vector2(left, bottom);
        playAreaLayoutRect.anchorMax = new Vector2(right, top);
        playAreaLayoutRect.offsetMin = Vector2.zero;
        playAreaLayoutRect.offsetMax = Vector2.zero;
        if (dialogueBoxRect != null)
        {
            dialogueBoxRect.anchorMin = new Vector2(dialogueBoxLeftInsetRatio, 0f);
            dialogueBoxRect.anchorMax = new Vector2(1f, 0f);
            dialogueBoxRect.pivot = new Vector2(0.5f, 0f);
            dialogueBoxRect.anchoredPosition = new Vector2(0f, 14f);
            dialogueBoxRect.sizeDelta = new Vector2(0f, dialogueBoxHeight);
        }

        Canvas.ForceUpdateCanvases();
    }

    private void UpdatePortraitLayout()
    {
        if (playAreaLayoutRect == null
            || leftPortraitViewport == null
            || rightPortraitViewport == null
            || leftPortraitImage == null
            || rightPortraitImage == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        Rect playAreaRect = playAreaLayoutRect.rect;
        float referenceHeight = Mathf.Max(1f, referenceResolution.y);
        float maximumHeight = playAreaRect.height * Mathf.Clamp01(portraitHeight / referenceHeight);
        float maximumWidth = playAreaRect.width * portraitMaxWidthRatio;
        float bottomOffset = playAreaRect.height * Mathf.Max(0f, portraitBottom) / referenceHeight;
        float horizontalInset = playAreaRect.width * portraitHorizontalInsetRatio;

        SetPortraitViewportLayout(
            leftPortraitViewport,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(horizontalInset, bottomOffset),
            maximumWidth,
            maximumHeight);
        SetPortraitViewportLayout(
            rightPortraitViewport,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-horizontalInset, bottomOffset),
            maximumWidth,
            maximumHeight);
        SetPortraitSize(leftPortraitImage, maximumWidth, maximumHeight, 0f);
        SetPortraitSize(rightPortraitImage, maximumWidth, maximumHeight, 1f);
    }

    private static void SetPortraitViewportLayout(
        RectTransform viewport,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 position,
        float width,
        float height)
    {
        viewport.anchorMin = anchor;
        viewport.anchorMax = anchor;
        viewport.pivot = pivot;
        viewport.anchoredPosition = position;
        viewport.sizeDelta = new Vector2(width, height);
    }

    private static void SetPortraitSize(
        Image portrait,
        float displayWidth,
        float viewportHeight,
        float horizontalAnchor)
    {
        float aspectRatio = 1f;
        if (portrait.sprite != null && portrait.sprite.rect.height > 0f)
        {
            aspectRatio = portrait.sprite.rect.width / portrait.sprite.rect.height;
        }

        float width = Mathf.Max(1f, displayWidth);
        float height = width / Mathf.Max(0.01f, aspectRatio);
        bool requiresVerticalCrop = height > viewportHeight;
        float verticalAnchor = requiresVerticalCrop ? 1f : 0f;
        RectTransform portraitRect = portrait.rectTransform;
        portraitRect.anchorMin = new Vector2(horizontalAnchor, verticalAnchor);
        portraitRect.anchorMax = new Vector2(horizontalAnchor, verticalAnchor);
        portraitRect.pivot = new Vector2(horizontalAnchor, verticalAnchor);
        portraitRect.anchoredPosition = Vector2.zero;
        portraitRect.sizeDelta = new Vector2(width, height);
    }

    private Image CreatePortrait(
        string objectName,
        Vector2 anchor,
        Vector2 pivot,
        out RectTransform viewport)
    {
        GameObject viewportObject = new GameObject(
            objectName + "Viewport",
            typeof(RectTransform),
            typeof(RectMask2D));
        viewportObject.transform.SetParent(playAreaLayoutRect, false);
        viewport = viewportObject.GetComponent<RectTransform>();
        viewport.anchorMin = anchor;
        viewport.anchorMax = anchor;
        viewport.pivot = pivot;
        viewport.sizeDelta = new Vector2(portraitHeight, portraitHeight);

        Image portrait = CreateImage(objectName, viewport);
        portrait.preserveAspect = true;
        RectTransform rectTransform = portrait.rectTransform;
        rectTransform.anchorMin = anchor;
        rectTransform.anchorMax = anchor;
        rectTransform.pivot = pivot;
        rectTransform.sizeDelta = new Vector2(portraitHeight, portraitHeight);
        return portrait;
    }

    private Image CreateImage(string objectName, Transform parent)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = Color.clear;
        return image;
    }

    private Text CreateText(string objectName, Transform parent, int fontSize, FontStyle fontStyle)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = CreateJapaneseCapableFont(fontSize);
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.supportRichText = true;
        return text;
    }

    private Font CreateJapaneseCapableFont(int fontSize)
    {
        return JapaneseFontReference.Get(fontSize);
    }

    private void ShowLine(DialogueSequence sequence, DialogueLine line)
    {
        leftPortraitImage.sprite = line.leftPortraitOverride != null ? line.leftPortraitOverride : sequence.leftPortrait;
        rightPortraitImage.sprite = line.rightPortraitOverride != null ? line.rightPortraitOverride : sequence.rightPortrait;
        UpdatePortraitLayout();
        speakerNameText.text = string.IsNullOrWhiteSpace(line.speakerName)
            ? "？？？"
            : line.speakerName;
        // 実際の枠幅を使ってUnity UI Text側に折り返させ、固定文字数による不要な改行を避けます。
        bodyText.text = line.text ?? string.Empty;
        ResizeDialogueBoxForCurrentText();

        bool leftIsActive = line.speakerSide == DialogueSpeakerSide.Left;
        leftPortraitImage.color = leftIsActive ? activePortraitColor : inactivePortraitColor;
        rightPortraitImage.color = leftIsActive ? inactivePortraitColor : activePortraitColor;
    }

    private void ResizeDialogueBoxForCurrentText()
    {
        if (dialogueBoxRect == null || bodyText == null)
        {
            return;
        }

        bodyText.fontSize = dialogueBodyFontSize;
        bodyText.resizeTextForBestFit = false;

        // preferredHeightは現在の横幅で折り返した後の必要高を返します。
        Canvas.ForceUpdateCanvases();
        const float nameAndPaddingHeight = 80f;
        float requiredHeight = bodyText.preferredHeight + nameAndPaddingHeight;
        float safeMaximumHeight = Mathf.Max(dialogueBoxHeight, maxDialogueBoxHeight);
        float targetHeight = Mathf.Clamp(requiredHeight, dialogueBoxHeight, safeMaximumHeight);
        dialogueBoxRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        Canvas.ForceUpdateCanvases();
    }

    private IEnumerator WaitForAdvanceInput()
    {
        yield return null;

        while (!WasAdvancePressed())
        {
            yield return null;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDialogueAdvanceSe();
        }
    }

    private bool WasAdvancePressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            bool keyboardPressed = keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.zKey.wasPressedThisFrame;

            if (keyboardPressed)
            {
                return true;
            }
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    private void SetViewVisible(bool isVisible)
    {
        canvas.gameObject.SetActive(isVisible);
    }
}
