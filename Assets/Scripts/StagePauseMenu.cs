using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StagePauseMenu : MonoBehaviour
{
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private Color overlayColor = new Color(0.015f, 0.01f, 0.025f, 0.88f);
    [SerializeField] private Color panelColor = new Color(0.12f, 0.025f, 0.04f, 0.97f);
    [SerializeField] private Color buttonColor = new Color(0.38f, 0.055f, 0.07f, 0.96f);
    [SerializeField] private Color buttonHighlightColor = new Color(0.72f, 0.16f, 0.12f, 1f);

    private GameObject menuRoot;
    private TextMeshProUGUI headingText;
    private Button resumeButton;
    private Button retryButton;
    private bool isOpen;
    private bool isGameOver;
    private bool suppressNextSelectionSe;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool pausePressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

        if (!pausePressed)
        {
            return;
        }

        if (isOpen)
        {
            if (!isGameOver)
            {
                CloseMenu();
            }

            return;
        }

        ShowPause();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    public void ShowPause()
    {
        ShowMenu(gameOver: false);
    }

    public void ShowGameOver()
    {
        ShowMenu(gameOver: true);
    }

    private void ShowMenu(bool gameOver)
    {
        EnsureMenuCreated();
        isOpen = true;
        isGameOver = gameOver;
        headingText.text = gameOver ? "GAME OVER" : "PAUSE";
        resumeButton.gameObject.SetActive(!gameOver);
        menuRoot.SetActive(true);
        Time.timeScale = 0f;

        if (!gameOver && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPauseOpenSe();
        }

        if (EventSystem.current != null)
        {
            suppressNextSelectionSe = true;
            EventSystem.current.SetSelectedGameObject(gameOver ? retryButton.gameObject : resumeButton.gameObject);
        }
    }

    private void CloseMenu()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPauseCloseSe();
        }

        isOpen = false;
        menuRoot.SetActive(false);
        Time.timeScale = 1f;
    }

    private void RetryStage()
    {
        Time.timeScale = 1f;
        StageSceneTransitionState.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToTitle()
    {
        Time.timeScale = 1f;
        PracticeRunState.Clear();
        StageRunState.ResetForNewRun();
        DebugStageSessionState.Reset();
        StageSceneTransitionState.Reset();
        SceneManager.LoadScene(string.IsNullOrWhiteSpace(titleSceneName) ? "Title" : titleSceneName);
    }

    private void EnsureMenuCreated()
    {
        if (menuRoot != null)
        {
            return;
        }

        EnsureEventSystem();

        menuRoot = new GameObject("StagePauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = menuRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = menuRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        Image overlay = CreateImage("Overlay", menuRoot.transform, overlayColor);
        Stretch(overlay.rectTransform);

        Image panel = CreateImage("Panel", overlay.transform, panelColor);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(520f, 410f);

        headingText = CreateText("Heading", panel.transform, "PAUSE", 50);
        SetRect(headingText.rectTransform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.94f));

        resumeButton = CreateButton(panel.transform, "RESUME", new Vector2(0.5f, 0.57f), CloseMenu);
        retryButton = CreateButton(panel.transform, "RETRY STAGE", new Vector2(0.5f, 0.37f), RetryStage);
        CreateButton(panel.transform, "RETURN TO TITLE", new Vector2(0.5f, 0.17f), ReturnToTitle);

        menuRoot.SetActive(false);
    }

    private Button CreateButton(Transform parent, string label, Vector2 anchor, UnityEngine.Events.UnityAction action)
    {
        Image image = CreateImage(label + "Button", parent, buttonColor);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(390f, 62f);

        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = buttonHighlightColor;
        colors.selectedColor = buttonHighlightColor;
        colors.pressedColor = new Color(0.85f, 0.45f, 0.35f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMenuConfirmSe();
            }

            action.Invoke();
        });

        EventTrigger eventTrigger = image.gameObject.AddComponent<EventTrigger>();
        AddAudioEvent(eventTrigger, EventTriggerType.Select);
        AddAudioEvent(eventTrigger, EventTriggerType.PointerEnter);

        TextMeshProUGUI text = CreateText("Label", image.transform, label, 25);
        Stretch(text.rectTransform);
        return button;
    }

    private void AddAudioEvent(EventTrigger trigger, EventTriggerType eventType)
    {
        if (trigger.triggers == null)
        {
            trigger.triggers = new System.Collections.Generic.List<EventTrigger.Entry>();
        }

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(_ => PlayMenuSelectSe());
        trigger.triggers.Add(entry);
    }

    private void PlayMenuSelectSe()
    {
        if (suppressNextSelectionSe)
        {
            suppressNextSelectionSe = false;
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuSelectSe();
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        target.transform.SetParent(parent, false);
        Image image = target.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string value, float fontSize)
    {
        GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        target.transform.SetParent(parent, false);
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.92f, 0.78f, 1f);
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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
