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
    [SerializeField] private float dialogueBoxHeight = 130f;
    [SerializeField, Min(8)] private int bodyCharactersPerLine = 24;

    [Header("Colors")]
    [SerializeField] private Color dialogueBoxColor = new Color(0f, 0f, 0f, 0.68f);
    [SerializeField] private Color activePortraitColor = Color.white;
    [SerializeField] private Color inactivePortraitColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);

    private Canvas canvas;
    private Image leftPortraitImage;
    private Image rightPortraitImage;
    private Text speakerNameText;
    private Text bodyText;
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

        leftPortraitImage = CreatePortrait("LeftPortrait", new Vector2(0.02f, 0f), new Vector2(0f, 0f), new Vector2(0f, portraitBottom));
        rightPortraitImage = CreatePortrait("RightPortrait", new Vector2(0.64f, 0f), new Vector2(1f, 0f), new Vector2(0f, portraitBottom));

        Image boxImage = CreateImage("DialogueBox", canvas.transform);
        boxImage.color = dialogueBoxColor;
        RectTransform boxRect = boxImage.rectTransform;
        boxRect.anchorMin = new Vector2(0.12f, 0f);
        boxRect.anchorMax = new Vector2(0.62f, 0f);
        boxRect.pivot = new Vector2(0.5f, 0f);
        boxRect.anchoredPosition = new Vector2(0f, 22f);
        boxRect.sizeDelta = new Vector2(0f, dialogueBoxHeight);

        speakerNameText = CreateText("SpeakerName", boxRect, 24, FontStyle.Bold);
        RectTransform nameRect = speakerNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.anchoredPosition = new Vector2(22f, -14f);
        nameRect.sizeDelta = new Vector2(-44f, 30f);

        bodyText = CreateText("Body", boxRect, 26, FontStyle.Normal);
        RectTransform bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(22f, 18f);
        bodyRect.offsetMax = new Vector2(-22f, -48f);
        bodyText.resizeTextForBestFit = true;
        bodyText.resizeTextMinSize = 18;
        bodyText.resizeTextMaxSize = 26;

        SetViewVisible(false);
    }

    private Image CreatePortrait(string objectName, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition)
    {
        Image portrait = CreateImage(objectName, canvas.transform);
        portrait.preserveAspect = true;
        RectTransform rectTransform = portrait.rectTransform;
        rectTransform.anchorMin = anchor;
        rectTransform.anchorMax = anchor;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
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
        Font font = Font.CreateDynamicFontFromOSFont("Noto Sans CJK JP", fontSize);
        if (font != null)
        {
            return font;
        }

        font = Font.CreateDynamicFontFromOSFont("Droid Sans Fallback", fontSize);
        if (font != null)
        {
            return font;
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private void ShowLine(DialogueSequence sequence, DialogueLine line)
    {
        leftPortraitImage.sprite = line.leftPortraitOverride != null ? line.leftPortraitOverride : sequence.leftPortrait;
        rightPortraitImage.sprite = line.rightPortraitOverride != null ? line.rightPortraitOverride : sequence.rightPortrait;
        speakerNameText.text = line.speakerName;
        bodyText.text = WrapDialogueText(line.text, bodyCharactersPerLine);

        bool leftIsActive = line.speakerSide == DialogueSpeakerSide.Left;
        leftPortraitImage.color = leftIsActive ? activePortraitColor : inactivePortraitColor;
        rightPortraitImage.color = leftIsActive ? inactivePortraitColor : activePortraitColor;
    }

    private static string WrapDialogueText(string source, int maxLineWidth)
    {
        if (string.IsNullOrEmpty(source) || maxLineWidth <= 0)
        {
            return source ?? string.Empty;
        }

        System.Text.StringBuilder builder = new System.Text.StringBuilder(source.Length + source.Length / maxLineWidth);
        float currentWidth = 0f;
        foreach (char character in source)
        {
            if (character == '\n')
            {
                builder.Append(character);
                currentWidth = 0f;
                continue;
            }

            float characterWidth = character <= 0x7f ? 0.55f : 1f;
            if (currentWidth > 0f && currentWidth + characterWidth > maxLineWidth)
            {
                builder.Append('\n');
                currentWidth = 0f;
            }

            builder.Append(character);
            currentWidth += characterWidth;
        }

        return builder.ToString();
    }

    private IEnumerator WaitForAdvanceInput()
    {
        yield return null;

        while (!WasAdvancePressed())
        {
            yield return null;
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

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    private void SetViewVisible(bool isVisible)
    {
        canvas.gameObject.SetActive(isVisible);
    }
}
