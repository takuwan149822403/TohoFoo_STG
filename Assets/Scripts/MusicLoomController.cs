using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MusicLoomController : MonoBehaviour
{
    private const string SelectedTrackKey = "MusicLoomSelectedTrack";

    [Header("Scene")]
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Texture2D objectSheet;
    [SerializeField] private AudioClip[] trackClips;
    [SerializeField] private TextAsset trackInfoIni;
    [SerializeField] private AudioClip menuSelectSe;
    [SerializeField] private AudioClip menuConfirmSe;

    [Header("Audio")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.72f;
    [SerializeField, Range(0f, 1f)] private float seVolume = 0.75f;
    [SerializeField, Min(0.05f)] private float crossFadeSeconds = 0.45f;

    [Header("Animation")]
    [SerializeField, Min(1f)] private float objectFramesPerSecond = 7.5f;
    [SerializeField] private float objectBobAmount = 7f;
    [SerializeField] private float objectBobSpeed = 1.15f;

    // INIを読み込めない場合だけ使う予備データです。通常表示はDisplay_Music_Info.iniから生成します。
    private static readonly string[] TrackTitles =
    {
        "霊魂たちの夜明け",
        "天高く欲望肥ゆる秋の空",
        "願わくば黒より出でて白より白し",
        "鳥心あれば空心",
        "Queen of The Sky",
        "魔樹海の調べ",
        "黒翼の山門",
        "来年のことに笑うのは鬼か己か"
    };

    private static readonly string[] TrackDescriptions =
    {
        "タイトルテーマです。一般的な人間の夜明けというと朝5時から6時位だと思いますが、霊魂にとっては丑三つ時明け3時位なのかもしれません。少し不気味だけど明るくなれるような立ち取るテーマソングです。ニートのたかしは無事「この世」へ戻ってこれるのか？戻った生活に救いはあるのか？",
        "1面道中テーマです。冥界の鳥類エリアは秋真っ盛りのようです。天高く馬肥ゆる秋と言いますが、秋は人間の私欲の開放期なのではないかと言わんばかりに熟語が並びますよね。読書、食欲、睡眠、、、etc　そんな秋の欲望たっぷりの鳥の霊魂たちが機器として跳ね回っているそんなある晴れた日のことです。鳥貴族はずいぶん高くなりましたね。戦争反対！",
        "黒羽蛍のテーマです。彼女は生前黒鳥だったため白鳥もとい純白の姿にとても引かれています。転生後は素敵な男性と結婚して純白のウエディングドレスを纏い笑顔でブーケトスをすることが夢だそうです。なんと健気な。そのために善行を積んでおり、場違いな主人公を正しく導こうと戦闘を仕掛けます。この曲では真面目かつアクティブな彼女の側面を明るく表現しています。ベースのパートは国鳥を意識したちょっとダークな雰囲気。彼女、好きな男性の職業はお医者さんだそうです。ところでカラスって意外と可愛いですよね。",
        "2面倒中道中のテーマです。たかしは鳥類の管理者と邂逅するため湖に向かいます。そこには大きな湖面と鮮やかなコントラストを見せる青空、そして沢山の鳥の群れ。魚心あれば水心とは言いますが、鳥にとって空もそうなのではないでしょうか？トランペットの荘厳な旋律はどこか懐かしい夏休みの空を思い出しますね。カブトムシを取ったり釣りをしたり、お天道様はいつでも偉そうに上からものを見ていましたね。",
        "鷹野碧のテーマソングです。鳥類界の管理者とは鷹の化身でした。まぁ納得ですね。彼女はめちゃくちゃ強いですが、たかしに対しては小蛇と対峙している感覚で遊んでいたそうです。力強いドラムとベースが生み出すビートは彼女が空の覇者たる所以ですね。ちなみに最近はヴィーガン志向に心打たれたようで兎より小さい生き物は捕食しなくなったそうです。そもそも冥界のそれも鳥類界に兎の霊が居るのかは不明ですが",
        "3面道中のテーマです。鳥類界と哺乳界の分水嶺たる不知の山の麓にそびえる大樹海をたかしが命かながら彷徨う、そんなシチュエーションですね。ほとんど光が届かないその森では、木々の木漏れ日が漂う魔力の結晶を乱反射させ美しい光を見せます。現し世ではチンダル現象と呼ばれるものです。魔力の森というと洋風なイメージを持ちますが、ここを彷徨っていたナマハゲの使いのせいで富士の樹海をイメージした和風チックなメロディになっています。",
        "山紫響のテーマです。鳥類界と哺乳界の分水嶺たる不知の山の門番の門番の命を受けている彼女は日々不確定分子の流入がないか耳を立てています。彼女がこのポジションなのは哺乳類で唯一羽を持っているからでしょう。毎朝6時に起き、ヨガストレッチをしアサイーを食べ経済新盆を読み漁っている私生活などコウモリという種族のせいで想像もつかないでしょう。事実は小説より奇なりということです。そんな真面目な一面を反映した思いメロディ主体の曲と鳴っています。",
        "体験版のエンディングテーマです。心のまま僕は行くのさ〜誰も知ることのない明日へ〜♪"
    };

    private readonly List<Sprite> animationFrames = new List<Sprite>();
    private readonly List<Texture2D> generatedTextures = new List<Texture2D>();
    private AudioSource[] musicSources;
    private AudioSource seSource;
    private Image animatedObjectImage;
    private RectTransform animatedObjectRect;
    private Text numberText;
    private Text titleText;
    private Text descriptionText;
    private Text timeText;
    private Image progressFill;
    private Font uiFont;
    private int selectedTrack;
    private int activeSourceIndex;
    private float animationClock;
    private int animationFrameIndex;
    private Vector2 objectBasePosition;
    private Coroutine crossFadeRoutine;
    private bool isLeaving;
    private readonly List<MusicTrackInfo> trackMetadata = new List<MusicTrackInfo>();

    private void Awake()
    {
        DestroyPersistentFrontEndAudio();
        LoadTrackMetadata();
        uiFont = CreateJapaneseFont(32);
        EnsureEventSystem();
        CreateAudioSources();
        BuildScreen();
        CreateAnimationFrames();

        selectedTrack = Mathf.Clamp(
            PlayerPrefs.GetInt(SelectedTrackKey, 0),
            0,
            Mathf.Max(0, AvailableTrackCount - 1));
        ShowTrack(selectedTrack, false);
    }

    private void Update()
    {
        UpdateKeyboardAndGamepad();
        UpdateObjectAnimation();
        UpdatePlaybackProgress();
    }

    private void OnDestroy()
    {
        foreach (Sprite frame in animationFrames)
        {
            if (frame != null)
            {
                Destroy(frame);
            }
        }

        foreach (Texture2D texture in generatedTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }

    private int AvailableTrackCount
    {
        get
        {
            int metadataCount = trackMetadata.Count > 0
                ? trackMetadata.Count
                : Mathf.Min(TrackTitles.Length, TrackDescriptions.Length);
            return Mathf.Min(trackClips != null ? trackClips.Length : 0, metadataCount);
        }
    }

    private void UpdateKeyboardAndGamepad()
    {
        if (isLeaving)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool previous = (keyboard != null
                && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame))
            || (gamepad != null
                && (gamepad.dpad.left.wasPressedThisFrame || gamepad.leftStick.left.wasPressedThisFrame));
        bool next = (keyboard != null
                && (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame))
            || (gamepad != null
                && (gamepad.dpad.right.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame));
        bool togglePause = (keyboard != null
                && (keyboard.spaceKey.wasPressedThisFrame || keyboard.zKey.wasPressedThisFrame))
            || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
        bool back = (keyboard != null
                && (keyboard.escapeKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame))
            || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);

        if (previous)
        {
            ChangeTrack(-1);
        }
        else if (next)
        {
            ChangeTrack(1);
        }

        if (togglePause)
        {
            TogglePause();
        }

        if (back)
        {
            ReturnToTitle();
        }
    }

    private void CreateAudioSources()
    {
        musicSources = new AudioSource[2];
        for (int i = 0; i < musicSources.Length; i++)
        {
            musicSources[i] = gameObject.AddComponent<AudioSource>();
            musicSources[i].loop = true;
            musicSources[i].playOnAwake = false;
            musicSources[i].spatialBlend = 0f;
            musicSources[i].volume = 0f;
        }

        seSource = gameObject.AddComponent<AudioSource>();
        seSource.loop = false;
        seSource.playOnAwake = false;
        seSource.spatialBlend = 0f;
    }

    private void BuildScreen()
    {
        GameObject canvasObject = new GameObject(
            "MusicLoomCanvas",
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
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("Background", canvas.transform, Color.white);
        Stretch(background.rectTransform);
        background.sprite = backgroundSprite;
        background.preserveAspect = true;
        AspectRatioFitter backgroundFitter = background.gameObject.AddComponent<AspectRatioFitter>();
        backgroundFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        backgroundFitter.aspectRatio = backgroundSprite != null
            ? backgroundSprite.rect.width / backgroundSprite.rect.height
            : 4f / 3f;

        Image veil = CreateImage("CenterVeil", canvas.transform, new Color(0.015f, 0.008f, 0.035f, 0.62f));
        SetRect(veil.rectTransform, new Vector2(0.19f, 0.04f), new Vector2(0.81f, 0.96f), Vector2.zero, Vector2.zero);

        Text roomLabel = CreateText("RoomLabel", canvas.transform, "MUSIC  LOOM", 18, FontStyle.Normal, TextAnchor.MiddleCenter);
        SetRect(roomLabel.rectTransform, new Vector2(0.3f, 0.91f), new Vector2(0.7f, 0.96f), Vector2.zero, Vector2.zero);
        roomLabel.color = new Color(0.9f, 0.7f, 1f, 0.75f);

        Image upperRule = CreateImage("UpperRule", canvas.transform, new Color(0.85f, 0.42f, 1f, 0.55f));
        SetRect(upperRule.rectTransform, new Vector2(0.35f, 0.9f), new Vector2(0.65f, 0.903f), Vector2.zero, Vector2.zero);

        animatedObjectImage = CreateImage("AnimatedGramophone", canvas.transform, Color.white);
        animatedObjectImage.preserveAspect = true;
        animatedObjectImage.raycastTarget = false;
        animatedObjectRect = animatedObjectImage.rectTransform;
        animatedObjectRect.anchorMin = animatedObjectRect.anchorMax = new Vector2(0.5f, 0.64f);
        animatedObjectRect.pivot = new Vector2(0.5f, 0.5f);
        animatedObjectRect.sizeDelta = new Vector2(390f, 390f);
        objectBasePosition = Vector2.zero;

        numberText = CreateText("TrackNumber", canvas.transform, string.Empty, 17, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetRect(numberText.rectTransform, new Vector2(0.35f, 0.415f), new Vector2(0.65f, 0.455f), Vector2.zero, Vector2.zero);
        numberText.color = new Color(0.84f, 0.52f, 1f, 0.9f);

        titleText = CreateText("TrackTitle", canvas.transform, string.Empty, 31, FontStyle.Bold, TextAnchor.MiddleCenter);
        SetRect(titleText.rectTransform, new Vector2(0.22f, 0.35f), new Vector2(0.78f, 0.42f), Vector2.zero, Vector2.zero);
        titleText.color = new Color(1f, 0.96f, 1f, 1f);

        Image titleRule = CreateImage("TitleRule", canvas.transform, new Color(0.95f, 0.55f, 1f, 0.7f));
        SetRect(titleRule.rectTransform, new Vector2(0.31f, 0.342f), new Vector2(0.69f, 0.345f), Vector2.zero, Vector2.zero);

        Image descriptionPanel = CreateImage(
            "DescriptionPanel",
            canvas.transform,
            new Color(0.025f, 0.015f, 0.055f, 0.78f));
        SetRect(descriptionPanel.rectTransform, new Vector2(0.16f, 0.07f), new Vector2(0.84f, 0.34f), Vector2.zero, Vector2.zero);

        descriptionText = CreateText(
            "Description",
            descriptionPanel.transform,
            string.Empty,
            15,
            FontStyle.Normal,
            TextAnchor.MiddleLeft);
        SetRect(descriptionText.rectTransform, new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.945f), Vector2.zero, Vector2.zero);
        descriptionText.color = new Color(0.94f, 0.9f, 0.98f, 0.88f);
        descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
        descriptionText.verticalOverflow = VerticalWrapMode.Truncate;
        descriptionText.lineSpacing = 1.18f;

        CreateProgressBar(canvas.transform);
        CreateNavigationButton(canvas.transform, "PreviousTrack", "◀", new Vector2(0.075f, 0.52f), () => ChangeTrack(-1));
        CreateNavigationButton(canvas.transform, "NextTrack", "▶", new Vector2(0.925f, 0.52f), () => ChangeTrack(1));

        Button backButton = CreateTextButton(
            canvas.transform,
            "BackButton",
            "BACK",
            new Vector2(0.085f, 0.065f),
            new Vector2(150f, 48f),
            18);
        backButton.onClick.AddListener(ReturnToTitle);

        Text guide = CreateText(
            "ControlGuide",
            canvas.transform,
            "← → / LEFT STICK : SELECT　　Z / A : PLAY・PAUSE　　ESC / B : BACK",
            14,
            FontStyle.Normal,
            TextAnchor.MiddleCenter);
        // 直上の再生時間表示(下端0.03)とRectが交差しない高さに収めます。
        SetRect(guide.rectTransform, new Vector2(0.25f, 0.002f), new Vector2(0.75f, 0.027f), Vector2.zero, Vector2.zero);
        guide.color = new Color(1f, 1f, 1f, 0.48f);
    }

    private void CreateProgressBar(Transform parent)
    {
        Image track = CreateImage("ProgressTrack", parent, new Color(1f, 1f, 1f, 0.16f));
        SetRect(track.rectTransform, new Vector2(0.25f, 0.045f), new Vector2(0.7f, 0.049f), Vector2.zero, Vector2.zero);

        progressFill = CreateImage("ProgressFill", track.transform, new Color(0.83f, 0.35f, 1f, 0.92f));
        progressFill.rectTransform.anchorMin = Vector2.zero;
        progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        progressFill.rectTransform.offsetMin = Vector2.zero;
        progressFill.rectTransform.offsetMax = Vector2.zero;

        timeText = CreateText("Time", parent, "00:00 / 00:00", 13, FontStyle.Normal, TextAnchor.MiddleRight);
        SetRect(timeText.rectTransform, new Vector2(0.71f, 0.03f), new Vector2(0.84f, 0.065f), Vector2.zero, Vector2.zero);
        timeText.color = new Color(1f, 1f, 1f, 0.55f);
    }

    private void CreateAnimationFrames()
    {
        if (objectSheet == null || !objectSheet.isReadable)
        {
            Debug.LogWarning("MusicLoom_Objects is not readable. Enable Read/Write on its TextureImporter.");
            return;
        }

        const int columns = 4;
        const int rows = 2;
        int frameWidth = objectSheet.width / columns;
        int frameHeight = objectSheet.height / rows;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int sourceX = column * frameWidth;
                int sourceY = objectSheet.height - (row + 1) * frameHeight;
                Color[] pixels = objectSheet.GetPixels(sourceX, sourceY, frameWidth, frameHeight);
                RemoveDarkMatte(pixels);

                Texture2D frameTexture = new Texture2D(frameWidth, frameHeight, TextureFormat.RGBA32, false);
                frameTexture.name = $"MusicLoomObjectFrame_{row * columns + column:00}";
                frameTexture.filterMode = FilterMode.Point;
                frameTexture.wrapMode = TextureWrapMode.Clamp;
                frameTexture.SetPixels(pixels);
                frameTexture.Apply(false, false);
                generatedTextures.Add(frameTexture);

                Sprite frame = Sprite.Create(
                    frameTexture,
                    new Rect(0f, 0f, frameWidth, frameHeight),
                    new Vector2(0.5f, 0.5f),
                    100f);
                frame.name = frameTexture.name;
                animationFrames.Add(frame);
            }
        }

        if (animationFrames.Count > 0)
        {
            animatedObjectImage.sprite = animationFrames[0];
        }
    }

    private static void RemoveDarkMatte(Color[] pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            Color color = pixels[i];
            float maximum = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            float minimum = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
            float chroma = maximum - minimum;

            if (maximum <= 0.055f && chroma <= 0.025f)
            {
                color.a = 0f;
            }
            else if (maximum < 0.12f && chroma < 0.05f)
            {
                color.a *= Mathf.InverseLerp(0.055f, 0.12f, maximum);
            }

            pixels[i] = color;
        }
    }

    private void UpdateObjectAnimation()
    {
        if (animationFrames.Count > 0 && IsPlaying)
        {
            animationClock += Time.unscaledDeltaTime * objectFramesPerSecond;
            int nextFrame = Mathf.FloorToInt(animationClock) % animationFrames.Count;
            if (nextFrame != animationFrameIndex)
            {
                animationFrameIndex = nextFrame;
                animatedObjectImage.sprite = animationFrames[animationFrameIndex];
            }
        }

        if (animatedObjectRect != null)
        {
            float bob = Mathf.Sin(Time.unscaledTime * objectBobSpeed * Mathf.PI * 2f) * objectBobAmount;
            animatedObjectRect.anchoredPosition = objectBasePosition + Vector2.up * bob;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 1.7f) * 0.012f;
            animatedObjectRect.localScale = Vector3.one * pulse;
        }
    }

    private void ChangeTrack(int direction)
    {
        if (AvailableTrackCount <= 0 || isLeaving)
        {
            return;
        }

        int nextTrack = (selectedTrack + direction + AvailableTrackCount) % AvailableTrackCount;
        PlaySe(menuSelectSe);
        ShowTrack(nextTrack, true);
    }

    private void ShowTrack(int index, bool crossFade)
    {
        if (AvailableTrackCount <= 0)
        {
            numberText.text = "NO MUSIC DATA";
            titleText.text = "楽曲が登録されていません";
            descriptionText.text = "MusicLoomシーンのTrack Clipsを確認してください。";
            return;
        }

        selectedTrack = Mathf.Clamp(index, 0, AvailableTrackCount - 1);
        PlayerPrefs.SetInt(SelectedTrackKey, selectedTrack);
        PlayerPrefs.Save();

        numberText.text = $"MUSIC  {selectedTrack + 1:00}  /  {AvailableTrackCount:00}";
        titleText.text = GetTrackTitle(selectedTrack);
        descriptionText.text = GetTrackDescription(selectedTrack);
        animationClock = 0f;
        animationFrameIndex = 0;

        if (animationFrames.Count > 0)
        {
            animatedObjectImage.sprite = animationFrames[0];
        }

        PlayTrack(trackClips[selectedTrack], crossFade);
    }

    private void LoadTrackMetadata()
    {
        trackMetadata.Clear();
        string iniText = trackInfoIni != null ? trackInfoIni.text : string.Empty;

        // Editorではファイルを直接優先し、保存直後のINIも次回Scene開始時に必ず反映します。
#if UNITY_EDITOR
        string sourcePath = Path.Combine(
            Application.dataPath,
            "Scenes/MusicLoomSetting/Display_Music_Info.ini");
        if (File.Exists(sourcePath))
        {
            iniText = File.ReadAllText(sourcePath);
        }
#endif

        if (string.IsNullOrWhiteSpace(iniText))
        {
            LoadFallbackTrackMetadata();
            return;
        }

        MusicTrackInfo current = null;
        using (StringReader reader = new StringReader(iniText))
        {
            string rawLine;
            while ((rawLine = reader.ReadLine()) != null)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                {
                    continue;
                }

                if (line.StartsWith("[BGM") && line.EndsWith("]"))
                {
                    if (current != null)
                    {
                        AddParsedTrack(current);
                    }

                    current = new MusicTrackInfo();
                    continue;
                }

                if (current == null)
                {
                    continue;
                }

                int separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, separator).Trim();
                string value = UnquoteIniValue(line.Substring(separator + 1).Trim());
                switch (key.ToLowerInvariant())
                {
                    case "path":
                        current.Path = value;
                        break;
                    case "title":
                        current.Title = value;
                        break;
                    case "exception":
                        current.Description = value;
                        break;
                }
            }
        }

        if (current != null)
        {
            AddParsedTrack(current);
        }

        if (trackMetadata.Count == 0)
        {
            LoadFallbackTrackMetadata();
        }
    }

    private void AddParsedTrack(MusicTrackInfo track)
    {
        if (track == null || string.IsNullOrWhiteSpace(track.Title))
        {
            return;
        }

        trackMetadata.Add(track);
    }

    private void LoadFallbackTrackMetadata()
    {
        int count = Mathf.Min(TrackTitles.Length, TrackDescriptions.Length);
        for (int i = 0; i < count; i++)
        {
            trackMetadata.Add(new MusicTrackInfo
            {
                Title = TrackTitles[i],
                Description = TrackDescriptions[i]
            });
        }
    }

    private string GetTrackTitle(int index)
    {
        return index >= 0 && index < trackMetadata.Count
            ? trackMetadata[index].Title
            : string.Empty;
    }

    private string GetTrackDescription(int index)
    {
        return index >= 0 && index < trackMetadata.Count
            ? trackMetadata[index].Description
            : string.Empty;
    }

    private static string UnquoteIniValue(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
        {
            return value.Substring(1, value.Length - 2);
        }

        return value;
    }

    private sealed class MusicTrackInfo
    {
        public string Path;
        public string Title;
        public string Description;
    }

    private void PlayTrack(AudioClip clip, bool crossFade)
    {
        if (clip == null)
        {
            return;
        }

        if (crossFadeRoutine != null)
        {
            StopCoroutine(crossFadeRoutine);
            crossFadeRoutine = null;
        }

        int nextSourceIndex = crossFade ? 1 - activeSourceIndex : activeSourceIndex;
        AudioSource nextSource = musicSources[nextSourceIndex];
        nextSource.Stop();
        nextSource.clip = clip;
        nextSource.time = 0f;
        nextSource.volume = crossFade ? 0f : musicVolume;
        nextSource.Play();

        if (crossFade)
        {
            AudioSource previousSource = musicSources[activeSourceIndex];
            activeSourceIndex = nextSourceIndex;
            crossFadeRoutine = StartCoroutine(CrossFade(previousSource, nextSource));
        }
        else
        {
            AudioSource otherSource = musicSources[1 - activeSourceIndex];
            otherSource.Stop();
            otherSource.volume = 0f;
        }
    }

    private IEnumerator CrossFade(AudioSource previousSource, AudioSource nextSource)
    {
        float previousVolume = previousSource.isPlaying ? previousSource.volume : 0f;
        float elapsed = 0f;
        while (elapsed < crossFadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / crossFadeSeconds);
            previousSource.volume = Mathf.Lerp(previousVolume, 0f, progress);
            nextSource.volume = Mathf.Lerp(0f, musicVolume, progress);
            yield return null;
        }

        previousSource.Stop();
        previousSource.volume = 0f;
        nextSource.volume = musicVolume;
        crossFadeRoutine = null;
    }

    private void TogglePause()
    {
        AudioSource activeSource = musicSources[activeSourceIndex];
        if (activeSource.clip == null)
        {
            return;
        }

        PlaySe(menuConfirmSe);
        if (activeSource.isPlaying)
        {
            foreach (AudioSource source in musicSources)
            {
                source.Pause();
            }
        }
        else
        {
            foreach (AudioSource source in musicSources)
            {
                if (source.clip != null)
                {
                    source.UnPause();
                }
            }
        }
    }

    private bool IsPlaying =>
        musicSources != null
        && musicSources.Length > activeSourceIndex
        && musicSources[activeSourceIndex] != null
        && musicSources[activeSourceIndex].isPlaying;

    private void UpdatePlaybackProgress()
    {
        if (musicSources == null || musicSources.Length == 0)
        {
            return;
        }

        AudioSource source = musicSources[activeSourceIndex];
        float duration = source.clip != null ? source.clip.length : 0f;
        float current = duration > 0f ? source.time : 0f;
        float progress = duration > 0f ? Mathf.Clamp01(current / duration) : 0f;

        if (progressFill != null)
        {
            progressFill.rectTransform.anchorMax = new Vector2(progress, 1f);
        }

        if (timeText != null)
        {
            timeText.text = $"{FormatTime(current)} / {FormatTime(duration)}";
        }
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }

    private void ReturnToTitle()
    {
        if (isLeaving)
        {
            return;
        }

        isLeaving = true;
        PlaySe(menuConfirmSe);
        SceneManager.LoadScene(titleSceneName);
    }

    private void PlaySe(AudioClip clip)
    {
        if (seSource != null && clip != null)
        {
            seSource.PlayOneShot(clip, seVolume);
        }
    }

    private void CreateNavigationButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 anchor,
        UnityEngine.Events.UnityAction action)
    {
        Image glow = CreateImage(objectName, parent, new Color(0.38f, 0.08f, 0.52f, 0.42f));
        RectTransform rect = glow.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(100f, 150f);

        Button button = glow.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.8f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);

        Text arrow = CreateText("Arrow", glow.transform, label, 52, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(arrow.rectTransform);
        arrow.color = new Color(1f, 0.86f, 1f, 0.95f);
        arrow.raycastTarget = false;
    }

    private Button CreateTextButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 anchor,
        Vector2 size,
        int fontSize)
    {
        Image hitArea = CreateImage(objectName, parent, new Color(0.15f, 0.04f, 0.22f, 0.65f));
        RectTransform rect = hitArea.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Button button = hitArea.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.8f, 1f);
        button.colors = colors;

        Text text = CreateText("Label", hitArea.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        text.color = new Color(1f, 0.9f, 1f, 0.9f);
        text.raycastTarget = false;
        return button;
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject target = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        target.transform.SetParent(parent, false);
        Image image = target.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private Text CreateText(
        string objectName,
        Transform parent,
        string content,
        int fontSize,
        FontStyle style,
        TextAnchor alignment)
    {
        GameObject target = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        target.transform.SetParent(parent, false);
        Text text = target.GetComponent<Text>();
        text.font = uiFont;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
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

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Font CreateJapaneseFont(int size)
    {
        return JapaneseFontReference.GetDisplay(size);
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject target = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystem = target.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        inputModule.AssignDefaultActions();
    }

    private static void DestroyPersistentFrontEndAudio()
    {
        GameObject audioRoot = GameObject.Find("FrontEndAudio");
        if (audioRoot != null)
        {
            Destroy(audioRoot);
        }
    }
}
