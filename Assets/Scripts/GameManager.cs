using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    // ゲーム開始時に生成するPlayerのプレハブです。
    [SerializeField] private Player playerPrefab;

    // Playerの開始Y座標です。X座標は仕様どおり-4で固定しています。
    [SerializeField] private float playerStartY = -2.5f;

    // Playerが移動できる矩形範囲です。Scene上のPlayArea/PlayerAreaのBoxCollider2Dを設定します。
    [SerializeField] private Collider2D playerAreaCollider;
    [SerializeField, Tooltip("ビルド解像度でPlayAreaがカメラ外へ出る場合、見えている範囲内へ収めます。")]
    private bool fitPlayAreaToVisibleCamera = true;
    [SerializeField, Range(0.5f, 0.9f), Tooltip("画面左端からPlayArea右端までの画面幅比率です。")]
    private float playAreaViewportWidth = 0.7f;

    [Header("Runtime Timing")]
    [SerializeField, Min(30), Tooltip("フレーム指定のゲーム処理が環境によって変化しないよう、実行FPSを固定します。")]
    private int gameplayTargetFrameRate = 60;

    // Playerの初期Lifeです。Inspectorから変更できます。
    [SerializeField] private int initialLife = 3;

    // Playerの初期Bomb数です。Inspectorから変更できます。
    [SerializeField] private int initialBomb = 1;

    // 最初の1UPに必要なScoreです。
    [SerializeField] private int firstLifeUpScore = 400000;

    // 1UPに必要な追加Scoreが前回の何倍になるかです。
    [SerializeField] private float lifeUpScoreStepMultiplier = 2.5f;

    // 現在Lifeを表示するUIテキストです。
    [SerializeField] private TextMeshProUGUI lifeText;

    // 現在Scoreを表示するUIテキストです。
    [SerializeField] private TextMeshProUGUI scoreText;

    // 現在Powerを表示するUIテキストです。
    [SerializeField] private TextMeshProUGUI powerText;

    // 現在Bomb数を表示するUIテキストです。
    [SerializeField] private TextMeshProUGUI bombText;

    // 被弾してから次のPlayerを再生成するまでの待ち時間です。
    [SerializeField] private float playerRespawnDelay = 0.5f;

    // 復帰後にPlayerが敵弾へ当たらなくなる時間です。
    [SerializeField] private float playerRespawnInvincibleDuration = 2.5f;

    [Header("HUD Layout")]
    [SerializeField] private bool useCompactHudLayout = true;
    [SerializeField] private float compactHudFontSize = 20f;
    [SerializeField] private GameObject lifeIconPrefab;
    [SerializeField] private GameObject bombIconPrefab;
    [SerializeField, Min(1)] private int maxHudIconsBeforeMultiplier = 5;

    // 定期的に生成するEnemyAプレハブです。
    [SerializeField] private EnemyA enemyAPrefab;

    // 定期的に生成するEnemyBプレハブです。
    [SerializeField] private EnemyB enemyBPrefab;

    // 定期的に生成するEnemyCプレハブです。
    [SerializeField] private EnemyC enemyCPrefab;

    // Wave終端で時間を作る中型ザコです。Enemy ID 4〜6で外見と専用弾幕を切り替えます。
    [SerializeField] private MidClassEnemy midClassEnemyPrefab;

    // StageDefinitionのWave指定で出現する中ボスです。
    [SerializeField] private BossA bossAPrefab;
    [SerializeField] private BossA bossBPrefab;
    [SerializeField] private BossA bossCPrefab;
    [SerializeField] private BossA bossEPrefab;

    // Boss出現中にPlayerArea外へ表示するHPバーです。
    [SerializeField] private BossHealthBar bossHealthBar;

    // 会話イベントを表示する担当です。未設定なら実行時にGameManagerへ追加します。
    [SerializeField] private DialogueController dialogueController;

    // 中ボス会話で左側に表示する主人公立ち絵です。
    [SerializeField] private Sprite playerDialoguePortrait;
    [SerializeField] private Sprite player2DialoguePortrait;

    // 中ボス会話で右側に表示するBossA立ち絵です。
    [SerializeField] private Sprite bossADialoguePortrait;

    // 最終Boss会話で右側に表示する立ち絵です。未設定時は従来のBoss立ち絵を使用します。
    [SerializeField] private Sprite finalBossDialoguePortrait;

    // BossA登場時に再生する会話データです。Stage01_AなどのAssetを設定します。
    [SerializeField] private DialogueSequenceAsset bossAIntroDialogueAsset;

    // BossA登場時に再生する会話内容です。Asset未設定時の予備データです。
    [SerializeField] private DialogueLine[] bossAIntroDialogueLines =
    {
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "テスト"),
        new DialogueLine(DialogueSpeakerSide.Right, "BossA", "テスト"),
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "テスト"),
        new DialogueLine(DialogueSpeakerSide.Right, "BossA", "テスト")
    };

    [Header("Final Boss Dialogue")]
    [SerializeField] private DialogueSequenceAsset bossAFinalIntroDialogueAsset;
    [SerializeField] private DialogueSequenceAsset bossADefeatDialogueAsset;
    [SerializeField] private DialogueLine[] bossAFinalIntroDialogueLines =
    {
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "ここが最後みたいね。"),
        new DialogueLine(DialogueSpeakerSide.Right, "BossA", "月が隠れるまで、ここから先へは通さない。"),
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "なら、夜明けまでに終わらせる。")
    };
    [SerializeField] private DialogueLine[] bossADefeatDialogueLines =
    {
        new DialogueLine(DialogueSpeakerSide.Right, "BossA", "黒い羽も、もう残っていないのね。"),
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "約束どおり、道を開けてもらうわ。")
    };

    // Enemyが発射する小さい敵弾プレハブです。
    [SerializeField] private EnemyBullet enemyBulletSmallPrefab;
    [SerializeField] private EnemyBullet enemyBulletMediumPrefab;
    [SerializeField] private EnemyBullet enemyBulletLargePrefab;
    [SerializeField] private EnemyBullet enemyBulletKomePrefab;

    // Enemy撃破時に落とすPowerアイテムプレハブです。
    [SerializeField] private PowerItem powerItemPrefab;

    // Power最大時にPowerアイテムのかわりに落とすScoreアイテムです。
    [SerializeField] private ScoreItem scoreItemPrefab;

    // Stage1中ボス撃破時に確定ドロップするBombアイテムです。
    [SerializeField] private BombItem bombItemPrefab;

    [Header("Mother Arrival")]
    [SerializeField] private MotherArrival motherBluePrefab;
    [SerializeField] private MotherArrival motherOrangePrefab;
    [SerializeField] private MotherArrival motherGreenPrefab;
    [SerializeField] private MotherArrival motherRainbowPrefab;
    [SerializeField, Min(1), Tooltip("カーチャン襲来が発生するGraze増加間隔です。")]
    private int motherArrivalGrazeStep = 30;
    [SerializeField, Min(1f)] private float motherArrivalGrazeMultiplier = 1.5f;
    [SerializeField, Min(0f)] private float motherSpawnEdgeInset = 0.35f;
    [SerializeField] private float motherSpawnYOffset = 0.75f;
    [SerializeField, Min(0f), Tooltip("次回カーチャン枠と画面右端の余白です。")]
    private float motherPreviewRightMargin = 10f;

    // Enemyを生成する間隔です。
    [SerializeField] private float enemySpawnInterval = 2f;

    // シーン開始後、1体目のEnemyを生成するまでの待ち時間です。
    [SerializeField] private float firstEnemySpawnDelay = 2.5f;

    [Header("External Stage")]
    [SerializeField] private bool useExternalStageFile = true;
    [SerializeField] private string stageFileName = "Stage01.bytes";
    [SerializeField] private StageDefinitionAsset fallbackStageDefinition;
    [SerializeField] private float stageDefinitionFramesPerSecond = 60f;
    [Header("Stage Presentation Catalog")]
    [SerializeField] private Texture2D stage01BackgroundTexture;
    [SerializeField] private Texture2D stage02BackgroundTexture;
    [SerializeField] private Texture2D stage03BackgroundTexture;
    [SerializeField] private AudioClip stage01NormalBgm;
    [SerializeField] private AudioClip stage01BossBgm;
    [SerializeField] private AudioClip stage02NormalBgm;
    [SerializeField] private AudioClip stage02BossBgm;
    [SerializeField] private AudioClip stage03NormalBgm;
    [SerializeField] private AudioClip stage03BossBgm;
    [Header("Stage Progression")]
    [SerializeField] private string nextStageSceneName = "";
    [SerializeField] private string demoEndingSceneName = "TaikenbanEnding";
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField, Min(0)] private int nextStageLoadDelayFrames = 240;
    [SerializeField, Min(2)] private int stageTransitionFrames = 120;

    [Header("Debug Preview")]
    [SerializeField] private bool debugPreviewMode;
    [SerializeField] private StageDefinitionAsset debugStageDefinition;
    [SerializeField] private StageDebugRunTarget debugRunTarget = StageDebugRunTarget.FullStage;
    [SerializeField] private ushort debugWaveNumber = 1;
    [SerializeField] private bool debugPlayBossDialogue = true;
    [SerializeField] private bool debugLoopPreview;
    [SerializeField] private float debugTimeScale = 1f;
    [SerializeField] private bool debugPlayerEnemyBulletCollision;

    // Playerの開始X座標です。画面左側から開始するため固定値にしています。
    private const float PlayerStartX = -4f;

    // 明滅の切り替え間隔です。値を大きくするとゆっくり点滅します。
    private const float PlayerBlinkInterval = 0.12f;
    private const ushort LargeEnemyBulletPrefabId = 3;
    private const ushort LargeEnemyBulletFallbackPrefabId = 2;
    private const long LargeBulletIsolationFrames = 300;
    private const long FinalWaveToBossWaitFrames = 60;
    private const int PracticeInitialLife = 3;
    private const int PracticeFullStageBomb = 2;
    private const int PracticeBossBomb = 3;
    private const string Stage01RoadBackgroundVideo = "BackgroundVideos/stage01_road.webm";
    private const string Stage01BossBackgroundVideo = "BackgroundVideos/stage01_boss.webm";
    private const string Stage01SpellBackgroundVideo = "BackgroundVideos/stage01_spell.webm";
    private const string Stage02RoadBackgroundVideo = "BackgroundVideos/stage02_road.webm";
    private const string Stage02BossBackgroundVideo = "BackgroundVideos/stage02_boss.webm";
    private const string Stage02SpellBackgroundVideo = "BackgroundVideos/stage02_spell.webm";
    private const string Stage03RoadBackgroundVideo = "BackgroundVideos/stage03_road.webm";
    private const string Stage03BossBackgroundVideo = "BackgroundVideos/stage03_boss.webm";
    private const string Stage03SpellBackgroundVideo = "BackgroundVideos/stage03_spell.webm";

    // 元GIFで彩度が高い内側矩形の正規化座標です（左下原点）。
    private static readonly Rect Stage01RoadPlayAreaRect = new Rect(32f / 300f, 32f / 533f, 236f / 300f, 469f / 533f);
    private static readonly Rect Stage02RoadPlayAreaRect = new Rect(48f / 360f, 48f / 640f, 264f / 360f, 544f / 640f);
    private static readonly Rect Gif540PlayAreaRect = new Rect(62f / 540f, 62f / 960f, 416f / 540f, 836f / 960f);
    private static readonly Rect FullVideoRect = new Rect(0f, 0f, 1f, 1f);

    private Player currentPlayer;
    // UIに表示する現在値です。Life/Score/Power/Bombの変更時は各Updateメソッドで表示も更新します。
    private int currentLife;
    private int currentScore;
    [SerializeField, Min(0), Tooltip("ステージ中の現在Graze値（実行中の監視用）")]
    private int currentGraze;
    private int nextGrazeEventThreshold = 100;
    private bool grazeEventFlag;
    // カーチャン襲来は同時に1体までとし、活動中は次の1回分だけREADYとして保持します。
    private int motherArrivalCharge;
    private MotherArrival activeMotherArrival;
    private int currentBomb;
    private int playerEnemyBulletHitCount;
    private int bombUseCount;
    private float currentPower;
    private float pendingRespawnPowerRecovery;
    private int nextLifeUpScore;
    private int nextLifeUpScoreStep;
    // Boss戦中かどうかを管理します。
    private bool isBossActive;
    private bool activeBossIsFinalBoss;
    private bool isDialoguePlaying;
    private GameObject stageTitleObject;
    private GameObject bgmTitleObject;
    private Coroutine bgmTitleRoutine;
    private AudioClip lastAnnouncedBgmClip;
    private StageDefinition loadedStageDefinition;
    private readonly List<Enemy> currentWaveEnemies = new List<Enemy>();
    private readonly Dictionary<ushort, EnemyBullet> enemyBulletVariantPrefabCache = new Dictionary<ushort, EnemyBullet>();
    private EnemyBulletVariantCatalog enemyBulletVariantCatalog;
    private Coroutine stageRoutine;
    private StagePauseMenu stagePauseMenu;
    private StageBackgroundScroller stageBackgroundScroller;
    private bool baseBackgroundIsBoss;
    private bool spellCardBackgroundActive;
    private CanvasGroup backgroundWhiteoutCanvasGroup;
    private int pendingSceneFadeInFrames;
    private RectTransform hudPanel;
    private RectTransform lifeIconContainer;
    private RectTransform bombIconContainer;
    private TextMeshProUGUI lifeIconMultiplierText;
    private TextMeshProUGUI bombIconMultiplierText;
    private TextMeshProUGUI grazeText;
    private TextMeshProUGUI hudHeaderText;
    private TextMeshProUGUI scoreLabelText;
    private TextMeshProUGUI powerLabelText;
    private TextMeshProUGUI grazeLabelText;
    private Image powerGaugeFill;
    private Canvas hudCanvas;
    private RectTransform motherPreviewRoot;
    private Image motherPreviewFrame;
    private Image motherPreviewPortrait;
    private TextMeshProUGUI motherPreviewQuestion;
    private TextMeshProUGUI motherPreviewStatusText;
    private Image motherChargeFill;
    private MotherArrival nextMotherArrivalPrefab;
    private bool motherPrefabWarningShown;
    private GameplayNotificationPresenter gameplayNotificationPresenter;
    private bool practiceMode;
    private PracticeRunRequest practiceRequest;

    public bool DebugPreviewMode => debugPreviewMode;
    public StageDebugRunTarget DebugRunTarget => debugRunTarget;
    public ushort DebugWaveNumber => debugWaveNumber;
    public StageDefinitionAsset DebugStageDefinition => debugStageDefinition;
    public bool DebugPlayerEnemyBulletCollision => debugPlayerEnemyBulletCollision;
    public bool DebugPlayBossDialogue => debugPlayBossDialogue;
    public bool DebugLoopPreview => debugLoopPreview;
    public float DebugTimeScale => debugTimeScale;
    public bool CanPlayerBeHitByEnemyBullet => !debugPreviewMode || debugPlayerEnemyBulletCollision;
    public int PlayerEnemyBulletHitCount => playerEnemyBulletHitCount;
    public int CurrentGraze => currentGraze;
    public Player CurrentPlayer => currentPlayer;
    public bool GrazeEventFlag => grazeEventFlag;
    public int BombUseCount => bombUseCount;

    private void Awake()
    {
        ConfigureRuntimeFrameTiming();
        FitPlayAreaToVisibleCamera();
        practiceMode = PracticeRunState.TryGetForStage(GetConfiguredStageNumber(), out practiceRequest);
        if (practiceMode)
        {
            // 開発用Previewの状態が残っていても、製品用Practiceでは被弾・等速・GUIなしを保証します。
            DebugStageSessionState.Reset();
        }
        RestoreDebugStageSession();
        EnsureDebugPreviewController();
        PrepareInitialStageBackground();

        if (StageSceneTransitionState.TryConsume(GetConfiguredStageNumber(), out int fadeInFrames))
        {
            pendingSceneFadeInFrames = fadeInFrames;
            EnsureBackgroundWhiteoutOverlay();
            backgroundWhiteoutCanvasGroup.alpha = 1f;
        }
    }

    private void ConfigureRuntimeFrameTiming()
    {
        // Quality設定のVSyncが有効だとモニターの60/120/144HzによってUpdate回数が変わるため、
        // 本作の「f」指定は共通してInspectorの目標FPSを基準にします。
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Mathf.Max(30, gameplayTargetFrameRate);
    }

    private void PrepareInitialStageBackground()
    {
        ushort stageNumber = GetConfiguredStageNumber();
        if (stageNumber == 0)
        {
            return;
        }

        bool useStage02 = stageNumber == 2;
        bool useStage03 = stageNumber == 3;
        Texture2D background = useStage03
            ? stage03BackgroundTexture
            : (useStage02 ? stage02BackgroundTexture : stage01BackgroundTexture);
        Rect roadRect = useStage03
            ? FullVideoRect
            : (useStage02 ? Stage02RoadPlayAreaRect : Stage01RoadPlayAreaRect);

        stageBackgroundScroller = FindAnyObjectByType<StageBackgroundScroller>();
        if (stageBackgroundScroller != null)
        {
            if (useStage03)
            {
                stageBackgroundScroller.PrepareInitialBackground(background, roadRect);
            }
            else
            {
                // Stage1/2の旧静止画は動画の先頭フレームが届くまで表示しません。
                stageBackgroundScroller.HideInitialBackground();
            }
        }
    }

    private void FitPlayAreaToVisibleCamera()
    {
        if (!fitPlayAreaToVisibleCamera || playerAreaCollider == null)
        {
            return;
        }

        Camera targetCamera = Camera.main;
        BoxCollider2D playAreaBox = playerAreaCollider as BoxCollider2D;
        if (targetCamera == null || playAreaBox == null || !targetCamera.orthographic)
        {
            return;
        }

        float distanceToPlayArea = Mathf.Abs(
            playerAreaCollider.transform.position.z - targetCamera.transform.position.z);
        Vector3 viewportBottomLeft = targetCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, distanceToPlayArea));
        Vector3 viewportTopRight = targetCamera.ViewportToWorldPoint(
            new Vector3(Mathf.Clamp01(playAreaViewportWidth), 1f, distanceToPlayArea));
        float cameraMinX = Mathf.Min(viewportBottomLeft.x, viewportTopRight.x);
        float cameraMaxX = Mathf.Max(viewportBottomLeft.x, viewportTopRight.x);
        float cameraMinY = Mathf.Min(viewportBottomLeft.y, viewportTopRight.y);
        float cameraMaxY = Mathf.Max(viewportBottomLeft.y, viewportTopRight.y);

        float fittedMinX = cameraMinX;
        float fittedMaxX = cameraMaxX;
        float fittedMinY = cameraMinY;
        float fittedMaxY = cameraMaxY;
        if (fittedMaxX <= fittedMinX || fittedMaxY <= fittedMinY)
        {
            return;
        }

        Transform areaTransform = playAreaBox.transform;
        Vector3 worldMinimum = new Vector3(fittedMinX, fittedMinY, areaTransform.position.z);
        Vector3 worldMaximum = new Vector3(fittedMaxX, fittedMaxY, areaTransform.position.z);
        Vector3 localMinimum = areaTransform.InverseTransformPoint(worldMinimum);
        Vector3 localMaximum = areaTransform.InverseTransformPoint(worldMaximum);
        playAreaBox.offset = new Vector2(
            (localMinimum.x + localMaximum.x) * 0.5f,
            (localMinimum.y + localMaximum.y) * 0.5f);
        playAreaBox.size = new Vector2(
            Mathf.Abs(localMaximum.x - localMinimum.x),
            Mathf.Abs(localMaximum.y - localMinimum.y));
    }

    private void Start()
    {
        stagePauseMenu = GetComponent<StagePauseMenu>();
        if (stagePauseMenu == null)
        {
            stagePauseMenu = gameObject.AddComponent<StagePauseMenu>();
        }

        if (PlayerPrefs.GetInt("SelectedPlayer", 0) == 1 && player2DialoguePortrait != null)
        {
            playerDialoguePortrait = player2DialoguePortrait;
        }

        // 新規開始なら初期値、前Stageからの遷移ならStage開始チェックポイントを復元します。
        InitializeStageRunValues();
        GameDifficultyRuntime.Configure(fallbackStageDefinition != null ? fallbackStageDefinition.Data : null);
        playerEnemyBulletHitCount = 0;
        bombUseCount = 0;
        ApplyCompactHudLayout();
        EnsureGameplayNotificationPresenter();
        nextMotherArrivalPrefab = SelectRandomMotherArrivalPrefab();
        UpdateNextMotherPreview();
        UpdateGameUi();

        // シーン開始時にPlayerを生成します。
        SpawnPlayer();

        // BGMの開始権限はGameManagerに集約し、AudioManager.Startとの実行順競合を避けます。
        ushort configuredStageNumber = GetConfiguredStageNumber();
        if (configuredStageNumber > 0)
        {
            ApplyStagePresentation(configuredStageNumber);
        }

        if (pendingSceneFadeInFrames > 0)
        {
            if (currentPlayer != null)
            {
                currentPlayer.SetControlsEnabled(false);
            }

            stageRoutine = StartCoroutine(CompleteIncomingStageTransition());
            return;
        }

        StartStageContent();
    }

    private void LateUpdate()
    {
        UpdateNextMotherPreviewPosition();

        // 終了コールバック内で次の個体を生成するとScene破棄中にも生成され得るため、
        // READY分の連続襲来は次のフレームで開始します。
        if (!isDialoguePlaying
            && activeMotherArrival == null
            && motherArrivalCharge >= Mathf.Max(1, motherArrivalGrazeStep))
        {
            TrySpawnMotherArrival();
        }
    }

    private void StartStageContent()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayStageStartSe();
        }

        if (debugPreviewMode)
        {
            SaveDebugStageSession();
            EnsureDebugPreviewController();

            stageRoutine = StartCoroutine(RunDebugPreview());
            return;
        }

        if (useExternalStageFile)
        {
            stageRoutine = StartCoroutine(LoadStageDefinitionAndRun());
        }
        else if (practiceMode
            && practiceRequest.StartsAtBoss)
        {
            // 外部ファイルを使わないSceneでも、Fallback定義があればBoss Practiceを成立させます。
            StageDefinition practiceStage = fallbackStageDefinition != null
                ? fallbackStageDefinition.Data
                : null;
            stageRoutine = StartCoroutine(RunPracticeBoss(practiceStage));
        }
        else
        {
            // Player生成後、Enemyの定期生成を始めます。
            stageRoutine = StartCoroutine(SpawnEnemyLoop());
        }
    }

    public void ConfigureDebugPreview(
        StageDefinitionAsset stageDefinition,
        StageDebugRunTarget runTarget,
        ushort waveNumber,
        bool loopPreview,
        bool playBossDialogue = true)
    {
        debugPreviewMode = true;
        debugStageDefinition = stageDefinition;
        debugRunTarget = runTarget;
        debugWaveNumber = (ushort)Mathf.Max(1, waveNumber);
        debugLoopPreview = loopPreview;
        debugPlayBossDialogue = playBossDialogue;
        SaveDebugStageSession();
    }

    public void RestartDebugPreview()
    {
        if (!debugPreviewMode)
        {
            return;
        }

        if (stageRoutine != null)
        {
            StopCoroutine(stageRoutine);
        }

        ClearPreviewObjects();
        isBossActive = false;
        isDialoguePlaying = false;
        HideBossHealthBar();

        StageDefinition previewStage = debugStageDefinition != null && debugStageDefinition.Data != null
            ? debugStageDefinition.Data
            : (fallbackStageDefinition != null ? fallbackStageDefinition.Data : null);
        if (previewStage != null)
        {
            // Debug UIのRestartでも背景動画を破棄・再読込し、必ず道中背景から始めます。
            ApplyStagePresentation(previewStage.stageNumber);
        }

        stageRoutine = StartCoroutine(RunDebugPreview());
    }

    public void SetDebugRunTarget(StageDebugRunTarget runTarget)
    {
        debugRunTarget = runTarget;
        SaveDebugStageSession();
    }

    public void SetDebugWaveNumber(ushort waveNumber)
    {
        debugWaveNumber = (ushort)Mathf.Max(1, waveNumber);
        SaveDebugStageSession();
    }

    public void SetDebugPlayerEnemyBulletCollision(bool enabled)
    {
        debugPlayerEnemyBulletCollision = enabled;
        SaveDebugStageSession();
    }

    public void SetDebugPlayBossDialogue(bool enabled)
    {
        debugPlayBossDialogue = enabled;
        SaveDebugStageSession();
    }

    public void SetDebugTimeScale(float timeScale)
    {
        debugTimeScale = Mathf.Max(0.1f, timeScale);
        Time.timeScale = debugTimeScale;
        SaveDebugStageSession();
    }

    private void RestoreDebugStageSession()
    {
        if (!Application.isPlaying
            || !DebugStageSessionState.TryGetSettings(out DebugStageSessionSettings settings))
        {
            return;
        }

        debugPreviewMode = true;
        // 遷移元のStageDefinitionではなく、遷移先Sceneに設定されたStageDefinitionを使います。
        if (fallbackStageDefinition != null)
        {
            debugStageDefinition = fallbackStageDefinition;
        }

        debugRunTarget = settings.RunTarget;
        debugWaveNumber = settings.WaveNumber;
        debugLoopPreview = settings.LoopPreview;
        debugPlayBossDialogue = settings.PlayBossDialogue;
        debugPlayerEnemyBulletCollision = settings.PlayerEnemyBulletCollision;
        debugTimeScale = settings.TimeScale;
    }

    private void SaveDebugStageSession()
    {
        if (!Application.isPlaying || !debugPreviewMode)
        {
            return;
        }

        DebugStageSessionState.SaveSettings(new DebugStageSessionSettings(
            debugRunTarget,
            debugWaveNumber,
            debugLoopPreview,
            debugPlayBossDialogue,
            debugPlayerEnemyBulletCollision,
            debugTimeScale));
    }

    private void EnsureDebugPreviewController()
    {
        if (!Application.isPlaying || !debugPreviewMode)
        {
            return;
        }

        DebugStagePreviewController[] controllers = FindObjectsByType<DebugStagePreviewController>();
        foreach (DebugStagePreviewController controller in controllers)
        {
            if (controller != null && controller.gameObject.scene == gameObject.scene)
            {
                return;
            }
        }

        gameObject.AddComponent<DebugStagePreviewController>();
    }

    private void InitializeStageRunValues()
    {
        ushort stageNumber = GetConfiguredStageNumber();
        if (!practiceMode && StageRunState.TryGetCheckpoint(stageNumber, out StageRunSnapshot snapshot))
        {
            currentScore = snapshot.Score;
            currentGraze = snapshot.Graze;
            nextGrazeEventThreshold = (currentGraze / 100 + 1) * 100;
            grazeEventFlag = (currentGraze / 100) % 2 != 0;
            motherArrivalCharge = Mathf.Clamp(
                snapshot.MotherArrivalCharge,
                0,
                Mathf.Max(1, motherArrivalGrazeStep));
            currentLife = snapshot.Life;
            currentBomb = snapshot.Bomb;
            currentPower = snapshot.Power;
            nextLifeUpScore = snapshot.NextLifeUpScore;
            nextLifeUpScoreStep = snapshot.NextLifeUpScoreStep;
            return;
        }

        currentLife = practiceMode ? PracticeInitialLife : initialLife;
        currentScore = 0;
        currentGraze = 0;
        nextGrazeEventThreshold = 100;
        grazeEventFlag = false;
        motherArrivalCharge = 0;
        currentBomb = practiceMode
            ? (practiceRequest.StartsAtBoss ? PracticeBossBomb : PracticeFullStageBomb)
            : initialBomb;
        currentPower = practiceMode && practiceRequest.StartsAtBoss ? 5f : 0f;
        nextLifeUpScore = Mathf.Max(1, firstLifeUpScore);
        nextLifeUpScoreStep = nextLifeUpScore;
    }

    private void SpawnPlayer()
    {
        // Inspectorでプレハブを設定し忘れた場合は、エラーを避けて警告だけ出します。
        if (playerPrefab == null)
        {
            Debug.LogWarning("Player Prefabが設定されていません。GameManagerのInspectorから設定してください。");
            return;
        }

        // X座標は固定、Y座標はInspectorから調整できる開始位置を作ります。
        Vector3 spawnPosition = new Vector3(PlayerStartX, playerStartY, 0f);
        currentPlayer = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
        currentPlayer.Initialize(this, playerAreaCollider);
        currentPlayer.SetPower(currentPower);
        ApplyMotherGrazeRangeMultiplier();
        currentPlayer.BeginInvincibility(playerRespawnInvincibleDuration);

        // 無敵時間の視覚演出として、Playerを一定時間明滅させます。
        StartCoroutine(BlinkPlayer(currentPlayer));
    }

    public void OnPlayerDestroyedByEnemyBullet(Player player)
    {
        if (player != currentPlayer)
        {
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerHitSe();
        }

        // 被弾した瞬間に通常の敵弾を全消去します。EnemyLaserBulletは別型なので残ります。
        ClearEnemyBullets(includeLasers: false);

        // Playerが敵弾に当たったらPlayerを消滅させ、Lifeを1減らします。
        playerEnemyBulletHitCount++;
        float powerBeforeHit = currentPower;
        currentPower = Mathf.Max(0f, currentPower - 0.5f);
        pendingRespawnPowerRecovery = powerBeforeHit - currentPower;
        UpdatePowerText();
        Destroy(currentPlayer.gameObject);
        currentPlayer = null;
        currentLife = Mathf.Max(0, currentLife - 1);
        UpdateLifeText();

        if (currentLife > 0)
        {
            StartCoroutine(RespawnPlayer());
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameOverSe();
        }

        stagePauseMenu.ShowGameOver();
    }

    private IEnumerator RespawnPlayer()
    {
        yield return new WaitForSeconds(playerRespawnDelay);
        SpawnPlayer();
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerRespawnSe();
        }
        SpawnRespawnPowerItems();
    }

    private void SpawnRespawnPowerItems()
    {
        if (powerItemPrefab == null || currentPlayer == null)
        {
            return;
        }

        Vector3 centerPosition = currentPlayer.transform.position + Vector3.up * 0.25f;
        float powerPerItem = Mathf.Max(0.01f, powerItemPrefab.PowerValue);
        int itemCount = Mathf.FloorToInt(
            (Mathf.Max(0f, pendingRespawnPowerRecovery) + 0.0001f) / powerPerItem);
        pendingRespawnPowerRecovery = 0f;
        if (itemCount <= 0)
        {
            return;
        }

        const float fanRadius = 1.2f;
        const float startAngle = 15f;
        const float endAngle = 165f;
        for (int i = 0; i < itemCount; i++)
        {
            float rate = itemCount == 1 ? 0.5f : i / (float)(itemCount - 1);
            float radians = Mathf.Lerp(startAngle, endAngle, rate) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * fanRadius;
            Instantiate(powerItemPrefab, centerPosition + offset, Quaternion.identity);
        }
    }

    private IEnumerator SpawnEnemyLoop()
    {
        yield return new WaitForSeconds(firstEnemySpawnDelay);

        while (true)
        {
            SpawnEnemy();
            long scaledFrames = GameDifficultyRuntime.ScaleEnemySpawnIntervalFrames(
                Mathf.RoundToInt(enemySpawnInterval * Mathf.Max(1f, stageDefinitionFramesPerSecond)));
            yield return WaitStageFrames(scaledFrames);
        }
    }

    private IEnumerator LoadStageDefinitionAndRun()
    {
        bool loadFinished = false;
        string loadError = null;

        yield return StageFileLoader.Load(
            stageFileName,
            stage =>
            {
                loadedStageDefinition = stage;
                loadFinished = true;
            },
            error =>
            {
                loadError = error;
                loadFinished = true;
            });

        while (!loadFinished)
        {
            yield return null;
        }

        if (loadedStageDefinition == null && fallbackStageDefinition != null)
        {
            loadedStageDefinition = fallbackStageDefinition.Data;
            Debug.LogWarning($"外部ステージファイルを読めなかったため、Fallback StageDefinitionを使用します。{loadError}");
        }

        if (loadedStageDefinition == null)
        {
            if (practiceMode)
            {
                Debug.LogWarning($"Practice用ステージ定義を読めないためTitleへ戻ります。{loadError}");
                yield return ReturnPracticeToTitle(0.75f);
                yield break;
            }

            Debug.LogWarning($"外部ステージファイルを読めませんでした。従来のランダム敵生成に戻します。{loadError}");
            StartCoroutine(SpawnEnemyLoop());
            yield break;
        }

        MergeStagePresentationSettingsFromFallback(loadedStageDefinition);
        ApplyStagePresentation(loadedStageDefinition.stageNumber);
        if (practiceMode && practiceRequest.StartsAtBoss)
        {
            yield return RunPracticeBoss(loadedStageDefinition);
        }
        else
        {
            yield return RunStageDefinition(loadedStageDefinition);
        }
    }

    private IEnumerator RunPracticeBoss(StageDefinition stage)
    {
        if (stage == null || stage.boss == null || !stage.boss.enabled)
        {
            Debug.LogWarning("Boss Practice用のBoss設定がありません。");
            yield return ReturnPracticeToTitle(0.75f);
            yield break;
        }

        GameDifficultyRuntime.Configure(stage);
        currentPower = 5f;
        currentBomb = Mathf.Max(currentBomb, 3);
        if (currentPlayer != null)
        {
            currentPlayer.SetPower(currentPower);
        }
        UpdatePowerText();
        UpdateBombText();

        yield return WaitForPlayerBeforeBoss();
        SpawnStageBoss(stage.boss, playIntroDialogue: false);
        if (!isBossActive)
        {
            Debug.LogWarning("Boss Practice用のBossを生成できないためTitleへ戻ります。");
            yield return ReturnPracticeToTitle(0.75f);
            yield break;
        }

        while (isBossActive || isDialoguePlaying)
        {
            yield return null;
        }
    }

    private void ApplyStagePresentation(ushort stageNumber)
    {
        bool useStage02 = stageNumber == 2;
        bool useStage03 = stageNumber == 3;
        Texture2D background = useStage03
            ? stage03BackgroundTexture
            : (useStage02 ? stage02BackgroundTexture : stage01BackgroundTexture);
        AudioClip normalBgm = useStage03
            ? stage03NormalBgm
            : (useStage02 ? stage02NormalBgm : stage01NormalBgm);
        AudioClip bossBgm = useStage03
            ? stage03BossBgm
            : (useStage02 ? stage02BossBgm : stage01BossBgm);

        stageBackgroundScroller = FindAnyObjectByType<StageBackgroundScroller>();
        baseBackgroundIsBoss = false;
        spellCardBackgroundActive = false;
        if (stageBackgroundScroller != null)
        {
            // Stage2/3は弾の輪郭を優先し、背景動画の明度を抑えます。
            stageBackgroundScroller.SetModeBrightnessMultipliers(
                useStage03 ? 0.82f : (useStage02 ? 0.86f : 1f),
                useStage03 ? 0.82f : (useStage02 ? 0.86f : 1f),
                useStage03 ? 0.9f : 1f);

            if (useStage03)
            {
                stageBackgroundScroller.ConfigureStageVideos(
                    Stage03RoadBackgroundVideo,
                    FullVideoRect,
                    Stage03BossBackgroundVideo,
                    FullVideoRect,
                    Stage03SpellBackgroundVideo,
                    FullVideoRect,
                    background);
            }
            else if (useStage02)
            {
                stageBackgroundScroller.ConfigureStageVideos(
                    Stage02RoadBackgroundVideo,
                    Stage02RoadPlayAreaRect,
                    Stage02BossBackgroundVideo,
                    Gif540PlayAreaRect,
                    Stage02SpellBackgroundVideo,
                    Gif540PlayAreaRect,
                    background,
                    hideFallbackUntilFirstRoadFrame: true);
            }
            else
            {
                stageBackgroundScroller.ConfigureStageVideos(
                    Stage01RoadBackgroundVideo,
                    Stage01RoadPlayAreaRect,
                    Stage01BossBackgroundVideo,
                    Gif540PlayAreaRect,
                    Stage01SpellBackgroundVideo,
                    Gif540PlayAreaRect,
                    background,
                    hideFallbackUntilFirstRoadFrame: true);
            }
        }

        AudioManager audioManager = AudioManager.Instance != null
            ? AudioManager.Instance
            : FindAnyObjectByType<AudioManager>();
        if (audioManager != null)
        {
            audioManager.SetStageBgmClips(normalBgm, bossBgm, playNormalBgm: true);
            ShowBgmTitle(normalBgm);
        }
    }

    public void SetSpellCardBackgroundActive(bool active)
    {
        if (spellCardBackgroundActive == active)
        {
            return;
        }

        spellCardBackgroundActive = active;
        CacheStageBackgroundScroller();
        if (stageBackgroundScroller == null)
        {
            return;
        }

        if (spellCardBackgroundActive)
        {
            stageBackgroundScroller.ShowSpellCardBackground();
        }
        else if (baseBackgroundIsBoss)
        {
            stageBackgroundScroller.ShowBossBackground();
        }
        else
        {
            stageBackgroundScroller.ShowRoadBackground();
        }
    }

    private void SwitchToBossPresentation()
    {
        bool wasBossPresentationActive = baseBackgroundIsBoss;
        baseBackgroundIsBoss = true;
        CacheStageBackgroundScroller();
        if (!spellCardBackgroundActive && stageBackgroundScroller != null)
        {
            stageBackgroundScroller.ShowBossBackground();
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossBgm();
            if (!wasBossPresentationActive)
            {
                ShowBgmTitle(AudioManager.Instance.BossBgm);
            }
        }
    }

    private void CacheStageBackgroundScroller()
    {
        if (stageBackgroundScroller == null)
        {
            stageBackgroundScroller = FindAnyObjectByType<StageBackgroundScroller>();
        }
    }

    private void MergeStagePresentationSettingsFromFallback(StageDefinition targetStage)
    {
        if (targetStage == null || fallbackStageDefinition == null || fallbackStageDefinition.Data == null)
        {
            return;
        }

        MidBossDefinition targetMidBoss = targetStage.midBoss;
        MidBossDefinition fallbackMidBoss = fallbackStageDefinition.Data.midBoss;
        if (targetMidBoss == null || fallbackMidBoss == null || targetMidBoss.bulletPatterns == null || fallbackMidBoss.bulletPatterns == null)
        {
            return;
        }

        int patternCount = Mathf.Min(targetMidBoss.bulletPatterns.Count, fallbackMidBoss.bulletPatterns.Count);
        for (int i = 0; i < patternCount; i++)
        {
            MergePatternPresentationSettings(targetMidBoss.bulletPatterns[i], fallbackMidBoss.bulletPatterns[i]);
        }

        BossDefinition targetBoss = targetStage.boss;
        BossDefinition fallbackBoss = fallbackStageDefinition.Data.boss;
        if (targetBoss == null || fallbackBoss == null || targetBoss.bulletPatterns == null || fallbackBoss.bulletPatterns == null)
        {
            return;
        }

        patternCount = Mathf.Min(targetBoss.bulletPatterns.Count, fallbackBoss.bulletPatterns.Count);
        for (int i = 0; i < patternCount; i++)
        {
            MergePatternPresentationSettings(targetBoss.bulletPatterns[i], fallbackBoss.bulletPatterns[i]);
        }
    }

    private void MergePatternPresentationSettings(MidBossBulletPatternDefinition targetPattern, MidBossBulletPatternDefinition fallbackPattern)
    {
        if (targetPattern == null || fallbackPattern == null)
        {
            return;
        }

        if (targetPattern.spellCutInSprite == null)
        {
            targetPattern.spellCutInSprite = fallbackPattern.spellCutInSprite;
        }

        if (string.IsNullOrEmpty(targetPattern.spellCardName))
        {
            targetPattern.spellCardName = fallbackPattern.spellCardName;
        }
    }

    private IEnumerator RunDebugPreview()
    {
        Time.timeScale = Mathf.Max(0.1f, debugTimeScale);

        StageDefinition stage = debugStageDefinition != null ? debugStageDefinition.Data : null;
        if (stage == null && fallbackStageDefinition != null)
        {
            stage = fallbackStageDefinition.Data;
        }

        if (stage == null)
        {
            Debug.LogWarning("Debug Preview用のStageDefinitionAssetが設定されていません。");
            yield break;
        }

        loadedStageDefinition = stage;
        GameDifficultyRuntime.Configure(stage);

        do
        {
            ClearPreviewObjects();
            yield return RunStageDefinitionPreview(stage);

            if (debugLoopPreview)
            {
                yield return new WaitForSeconds(0.5f);
            }
        }
        while (debugLoopPreview);
    }

    private IEnumerator RunStageDefinition(StageDefinition stage)
    {
        GameDifficultyRuntime.Configure(stage);
        if (stage == null || stage.waves == null || stage.waves.Count == 0)
        {
            yield break;
        }

        foreach (StageWaveDefinition wave in stage.waves)
        {
            if (wave == null)
            {
                continue;
            }

            if (stage.midBoss != null && stage.midBoss.enabled && wave.waveNumber == stage.midBoss.appearWave)
            {
                yield return WaitForPlayerBeforeBoss();
                if (currentLife <= 0)
                {
                    yield break;
                }

                SpawnStageMidBoss(
                    stage.midBoss,
                    playIntroDialogue: !practiceMode && (!debugPreviewMode || debugPlayBossDialogue));
                while (isBossActive || isDialoguePlaying)
                {
                    yield return null;
                }

                continue;
            }

            yield return RunEnemyWave(wave);
        }

        if (stage.boss != null && stage.boss.enabled)
        {
            yield return WaitStageFrames(FinalWaveToBossWaitFrames);
            yield return WaitForPlayerBeforeBoss();
            if (currentLife <= 0)
            {
                yield break;
            }

            SpawnStageBoss(
                stage.boss,
                playIntroDialogue: !practiceMode && (!debugPreviewMode || debugPlayBossDialogue));
            while (isBossActive || isDialoguePlaying)
            {
                yield return null;
            }
        }
    }

    private IEnumerator RunStageDefinitionPreview(StageDefinition stage)
    {
        GameDifficultyRuntime.Configure(stage);
        switch (debugRunTarget)
        {
            case StageDebugRunTarget.SingleWave:
                StageWaveDefinition wave = FindWave(stage, debugWaveNumber);
                if (wave == null)
                {
                    Debug.LogWarning($"Debug Preview Wave {debugWaveNumber} が見つかりません。");
                    yield break;
                }

                yield return RunEnemyWave(wave);
                break;

            case StageDebugRunTarget.MidBossOnly:
                if (stage.midBoss == null || !stage.midBoss.enabled)
                {
                    Debug.LogWarning("Debug Preview用のMidBoss設定がありません。");
                    yield break;
                }

                SpawnStageMidBoss(stage.midBoss, playIntroDialogue: debugPlayBossDialogue);
                while (isBossActive || isDialoguePlaying)
                {
                    yield return null;
                }

                break;

            case StageDebugRunTarget.BossOnly:
                if (stage.boss == null || !stage.boss.enabled)
                {
                    Debug.LogWarning("Debug Preview用のBoss設定がありません。");
                    yield break;
                }

                SpawnStageBoss(stage.boss, playIntroDialogue: debugPlayBossDialogue);
                while (isBossActive || isDialoguePlaying)
                {
                    yield return null;
                }

                break;

            case StageDebugRunTarget.RoadWavesOnly:
                yield return RunRoadWavesOnly(stage);
                break;

            case StageDebugRunTarget.FullStage:
            default:
                yield return RunStageDefinition(stage);
                break;
        }
    }

    private IEnumerator RunRoadWavesOnly(StageDefinition stage)
    {
        if (stage == null || stage.waves == null)
        {
            yield break;
        }

        foreach (StageWaveDefinition wave in stage.waves)
        {
            if (wave == null)
            {
                continue;
            }

            if (stage.midBoss != null && stage.midBoss.enabled && wave.waveNumber == stage.midBoss.appearWave)
            {
                continue;
            }

            yield return RunEnemyWave(wave);
        }
    }

    private StageWaveDefinition FindWave(StageDefinition stage, ushort waveNumber)
    {
        if (stage == null || stage.waves == null)
        {
            return null;
        }

        foreach (StageWaveDefinition wave in stage.waves)
        {
            if (wave != null && wave.waveNumber == waveNumber)
            {
                return wave;
            }
        }

        return null;
    }

    private IEnumerator RunEnemyWave(StageWaveDefinition wave)
    {
        currentWaveEnemies.Clear();

        if (wave.waveNumber == 2 && loadedStageDefinition != null)
        {
            string stageTitle;
            switch (loadedStageDefinition.stageNumber)
            {
                case 2:
                    stageTitle = "Stage2\n蒼穹映す紅葉の湖";
                    break;
                case 3:
                    stageTitle = "Stage3\n冥境を測る蝙蝠の門";
                    break;
                default:
                    stageTitle = "Stage1\n紅葉舞う冥府の森";
                    break;
            }

            StartCoroutine(ShowStageTitle(stageTitle, 240));
        }

        if (wave.enemies != null)
        {
            bool previousEnemyUsesLargeBullet = false;
            bool midClassGroupStarted = false;
            for (int enemyIndex = 0; enemyIndex < wave.enemies.Count; enemyIndex++)
            {
                StageEnemyDefinition enemyDefinition = wave.enemies[enemyIndex];
                if (enemyDefinition == null)
                {
                    continue;
                }

                bool isMidClassEnemy = enemyDefinition.enemyId >= 4 && enemyDefinition.enemyId <= 6;
                int spawnCopies = isMidClassEnemy
                    ? 1
                    : GameDifficultyRuntime.GetEnemySpawnCopies(enemyIndex);
                if (spawnCopies <= 0)
                {
                    continue;
                }

                if (isMidClassEnemy && !midClassGroupStarted)
                {
                    // 通常ザコと中型ザコを同じ出現群に混ぜない。
                    while (HasLivingCurrentWaveRegularEnemies())
                    {
                        yield return null;
                    }

                    yield return WaitStageFrames(60);
                    midClassGroupStarted = true;
                }
                else if (!isMidClassEnemy && midClassGroupStarted)
                {
                    Debug.LogWarning(
                        $"Stage {loadedStageDefinition?.stageNumber} Wave {wave.waveNumber}: "
                        + "中型ザコ群の後に通常ザコが定義されています。通常ザコを先に並べてください。");
                }

                for (int copyIndex = 0; copyIndex < spawnCopies; copyIndex++)
                {
                    bool requestsLargeBullet = IsLargeEnemyBulletPrefab(enemyDefinition.bulletPrefabId);
                    bool largeBulletAllowed = !requestsLargeBullet || IsLargeBulletWaveAllowed(wave.waveNumber);
                    bool usesLargeBullet = requestsLargeBullet && largeBulletAllowed;
                    long waitFrames = GameDifficultyRuntime.ScaleEnemySpawnIntervalFrames(
                        System.Math.Max(0L, enemyDefinition.spawnIntervalFrames));
                    if (usesLargeBullet || previousEnemyUsesLargeBullet)
                    {
                        waitFrames = System.Math.Max(waitFrames, LargeBulletIsolationFrames);
                    }

                    yield return WaitStageFrames(waitFrames);

                    ushort? bulletPrefabOverride = null;
                    if (requestsLargeBullet && !largeBulletAllowed)
                    {
                        bulletPrefabOverride = LargeEnemyBulletFallbackPrefabId;
                        Debug.LogWarning(
                            $"大弾は最終2Wave限定です。Stage {loadedStageDefinition?.stageNumber} Wave {wave.waveNumber} "
                            + $"Enemy {enemyDefinition.enemyId} は中弾へ置換しました。");
                    }

                    SpawnStageEnemy(
                        enemyDefinition,
                        bulletPrefabOverride,
                        copyIndex,
                        spawnCopies);
                    previousEnemyUsesLargeBullet = usesLargeBullet;
                }
            }

            if (previousEnemyUsesLargeBullet)
            {
                // Wave末尾の大弾敵と次Wave／Bossの間にも同じ安全時間を確保します。
                yield return WaitStageFrames(LargeBulletIsolationFrames);
            }
        }

        while (HasLivingCurrentWaveEnemies())
        {
            yield return null;
        }
    }

    private IEnumerator ShowStageTitle(string title, int fadeFrames)
    {
        if (stageTitleObject != null)
        {
            Destroy(stageTitleObject);
        }

        stageTitleObject = new GameObject("StageTitleText");
        Vector3 centerPosition = playerAreaCollider != null ? playerAreaCollider.bounds.center : Vector3.zero;
        stageTitleObject.transform.position = new Vector3(centerPosition.x, centerPosition.y, -0.5f);

        TextMesh titleText = stageTitleObject.AddComponent<TextMesh>();
        titleText.text = title;
        titleText.anchor = TextAnchor.MiddleCenter;
        titleText.alignment = TextAlignment.Center;
        titleText.characterSize = 0.085f;
        titleText.fontSize = 64;
        titleText.lineSpacing = 1.15f;
        titleText.color = Color.white;

        JapaneseFontReference.ApplyDisplayTo(titleText);

        titleText.GetComponent<MeshRenderer>().sortingOrder = 1800;

        int frameCount = Mathf.Max(1, fadeFrames);
        for (int frame = 0; frame < frameCount; frame++)
        {
            float rate = frame / (float)Mathf.Max(1, frameCount - 1);
            Color color = Color.white;
            color.a = 1f - rate;
            titleText.color = color;
            yield return null;
        }

        Destroy(stageTitleObject);
        stageTitleObject = null;
    }

    private void ShowBgmTitle(AudioClip clip)
    {
        if (clip == null || clip == lastAnnouncedBgmClip)
        {
            return;
        }

        lastAnnouncedBgmClip = clip;
        if (bgmTitleRoutine != null)
        {
            StopCoroutine(bgmTitleRoutine);
        }

        if (bgmTitleObject != null)
        {
            Destroy(bgmTitleObject);
        }

        bgmTitleRoutine = StartCoroutine(ShowBgmTitleRoutine($"BGM「{clip.name}」", 180));
    }

    private IEnumerator ShowBgmTitleRoutine(string title, int fadeFrames)
    {
        bgmTitleObject = new GameObject("BgmTitleText");
        Bounds areaBounds = playerAreaCollider != null
            ? playerAreaCollider.bounds
            : new Bounds(Vector3.zero, new Vector3(8f, 10f, 0f));
        bgmTitleObject.transform.position = new Vector3(
            areaBounds.max.x - 0.22f,
            areaBounds.min.y + 0.22f,
            -0.5f);

        TextMesh titleText = bgmTitleObject.AddComponent<TextMesh>();
        titleText.text = title;
        titleText.anchor = TextAnchor.LowerRight;
        titleText.alignment = TextAlignment.Right;
        titleText.characterSize = 0.055f;
        titleText.fontSize = 56;
        titleText.color = Color.white;

        JapaneseFontReference.ApplyDisplayTo(titleText);

        titleText.GetComponent<MeshRenderer>().sortingOrder = 1800;

        int frameCount = Mathf.Max(1, fadeFrames);
        for (int frame = 0; frame < frameCount; frame++)
        {
            float rate = frame / (float)Mathf.Max(1, frameCount - 1);
            Color color = Color.white;
            color.a = 1f - rate;
            titleText.color = color;
            yield return null;
        }

        Destroy(bgmTitleObject);
        bgmTitleObject = null;
        bgmTitleRoutine = null;
    }

    private IEnumerator WaitStageFrames(long frames)
    {
        float fps = Mathf.Max(1f, stageDefinitionFramesPerSecond);
        float seconds = Mathf.Max(0f, frames) / fps;
        if (seconds > 0f)
        {
            yield return new WaitForSeconds(seconds);
        }
    }

    private IEnumerator WaitForPlayerBeforeBoss()
    {
        // 被弾から復帰までの間にBoss Waveへ到達しても、生成処理を空振りさせません。
        while (currentPlayer == null && currentLife > 0)
        {
            yield return null;
        }
    }

    private bool IsLargeBulletWaveAllowed(ushort waveNumber)
    {
        if (loadedStageDefinition == null)
        {
            return false;
        }

        int finalWaveNumber = Mathf.Max(1, loadedStageDefinition.totalWaveCount);
        return waveNumber >= Mathf.Max(1, finalWaveNumber - 1);
    }

    private bool IsLargeEnemyBulletPrefab(ushort bulletPrefabId)
    {
        if (bulletPrefabId == LargeEnemyBulletPrefabId)
        {
            return true;
        }

        EnemyBullet prefab = GetEnemyBulletPrefabById(bulletPrefabId);
        EnemyBulletVariantInfo info = prefab != null ? prefab.GetComponent<EnemyBulletVariantInfo>() : null;
        return info != null && info.VisualSize == EnemyBulletVisualSize.Large;
    }

    private void SpawnStageEnemy(
        StageEnemyDefinition enemyDefinition,
        ushort? bulletPrefabOverride = null,
        int copyIndex = 0,
        int copyCount = 1)
    {
        if (enemyDefinition == null || currentPlayer == null)
        {
            return;
        }

        Enemy enemyPrefab = GetEnemyPrefabById(enemyDefinition.enemyId);
        if (enemyPrefab == null)
        {
            Debug.LogWarning($"Enemy ID {enemyDefinition.enemyId} のPrefabが設定されていません。");
            return;
        }

        ushort bulletPrefabId = bulletPrefabOverride ?? enemyDefinition.bulletPrefabId;
        EnemyBullet bulletPrefab = GetEnemyBulletPrefabById(bulletPrefabId);
        Vector3 playAreaCenter = playerAreaCollider != null
            ? playerAreaCollider.bounds.center
            : Vector3.zero;
        float copyOffsetX = copyCount > 1
            ? (copyIndex - (copyCount - 1) * 0.5f) * 0.42f
            : 0f;
        float spawnX = playAreaCenter.x + enemyDefinition.spawnX + copyOffsetX;
        if (playerAreaCollider != null)
        {
            spawnX = Mathf.Clamp(
                spawnX,
                playerAreaCollider.bounds.min.x + 0.2f,
                playerAreaCollider.bounds.max.x - 0.2f);
        }

        Vector3 spawnPosition = new Vector3(
            spawnX,
            playAreaCenter.y + enemyDefinition.spawnY,
            0f);
        Enemy enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        if (enemy is MidClassEnemy midClassEnemy)
        {
            midClassEnemy.ConfigureVariant(enemyDefinition.enemyId - 4);
        }

        enemy.Initialize(currentPlayer, bulletPrefab, powerItemPrefab, this, playerAreaCollider);
        enemy.ConfigureStageDefinition(enemyDefinition);
        ApplyOpeningPowerHealthAdjustment(enemy);
        currentWaveEnemies.Add(enemy);
    }

    private void SpawnStageMidBoss(MidBossDefinition midBossDefinition, bool playIntroDialogue)
    {
        if (midBossDefinition == null || !midBossDefinition.enabled)
        {
            return;
        }

        SpawnBossA(midBossDefinition, playIntroDialogue);
    }

    private void SpawnStageBoss(BossDefinition bossDefinition, bool playIntroDialogue)
    {
        if (bossDefinition == null || !bossDefinition.enabled)
        {
            return;
        }

        SpawnBossA(bossDefinition, playIntroDialogue);
    }

    private void SpawnEnemy()
    {
        if (isBossActive)
        {
            return;
        }

        if (isDialoguePlaying)
        {
            return;
        }

        if (enemyAPrefab == null || enemyBPrefab == null || enemyCPrefab == null)
        {
            Debug.LogWarning("EnemyA、EnemyB、EnemyC Prefabのいずれかが設定されていません。GameManagerのInspectorから設定してください。");
            return;
        }

        if (enemyBulletKomePrefab == null)
        {
            Debug.LogWarning("EnemyBullet Kome Prefabが設定されていません。GameManagerのInspectorから設定してください。");
            return;
        }

        if (powerItemPrefab == null)
        {
            Debug.LogWarning("Power Item Prefabが設定されていません。GameManagerのInspectorから設定してください。");
            return;
        }

        if (playerAreaCollider == null)
        {
            Debug.LogWarning("PlayerArea Colliderが設定されていません。GameManagerのInspectorから設定してください。");
            return;
        }

        if (currentPlayer == null)
        {
            return;
        }

        Enemy enemyPrefab = GetRandomEnemyPrefab();
        Vector3 spawnPosition = enemyPrefab.GetSpawnPosition(playerAreaCollider.bounds);
        Enemy enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);

        // EnemyにPlayer、弾プレハブ、スコア通知先を渡します。
        enemy.Initialize(currentPlayer, enemyBulletKomePrefab, powerItemPrefab, this, playerAreaCollider);
        ApplyOpeningPowerHealthAdjustment(enemy);
    }

    private void SpawnBossA(MidBossDefinition midBossDefinition, bool playIntroDialogue)
    {
        BossA bossPrefab = GetBossPrefabById(midBossDefinition != null ? midBossDefinition.bossId : 1);
        if (bossPrefab == null)
        {
            Debug.LogWarning($"Boss ID {midBossDefinition?.bossId} のPrefabが設定されていません。");
            return;
        }

        if (playerAreaCollider == null || currentPlayer == null)
        {
            return;
        }

        Vector3 spawnPosition = bossPrefab.GetSpawnPosition(playerAreaCollider.bounds);
        BossA boss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        boss.Initialize(currentPlayer, enemyBulletKomePrefab, powerItemPrefab, this, playerAreaCollider);
        boss.ConfigureStageMidBoss(midBossDefinition);
        ApplyOpeningPowerHealthAdjustment(boss);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossAppearSe();
        }
        ShowBossHealthBar(boss);
        isBossActive = true;
        activeBossIsFinalBoss = false;
        if (playIntroDialogue)
        {
            StartCoroutine(PlayBossAIntroDialogue(boss, CreateBossAIntroDialogue()));
        }
    }

    private void SpawnBossA(BossDefinition bossDefinition, bool playIntroDialogue)
    {
        BossA bossPrefab = GetBossPrefabById(bossDefinition != null ? bossDefinition.bossId : 1);
        if (bossPrefab == null)
        {
            Debug.LogWarning($"Boss ID {bossDefinition?.bossId} のPrefabが設定されていません。");
            return;
        }

        if (playerAreaCollider == null || currentPlayer == null)
        {
            return;
        }

        Vector3 spawnPosition = bossPrefab.GetSpawnPosition(playerAreaCollider.bounds);
        BossA boss = Instantiate(bossPrefab, spawnPosition, Quaternion.identity);
        boss.Initialize(currentPlayer, enemyBulletKomePrefab, powerItemPrefab, this, playerAreaCollider);
        boss.ConfigureStageBoss(bossDefinition);
        ApplyOpeningPowerHealthAdjustment(boss);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossAppearSe();
        }
        ShowBossHealthBar(boss);
        isBossActive = true;
        activeBossIsFinalBoss = true;
        if (playIntroDialogue)
        {
            StartCoroutine(PlayBossAIntroDialogue(boss, CreateBossAFinalIntroDialogue()));
        }
        else
        {
            PlayFinalBossBgm(boss);
        }
    }

    private void ApplyOpeningPowerHealthAdjustment(Enemy enemy)
    {
        if (enemy != null && currentPower < 1f)
        {
            enemy.ApplyHealthMultiplier(0.7f);
        }
    }

    private Enemy GetRandomEnemyPrefab()
    {
        int enemyIndex = Random.Range(0, 3);

        switch (enemyIndex)
        {
            case 0:
                return enemyAPrefab;
            case 1:
                return enemyBPrefab;
            default:
                return enemyCPrefab;
        }
    }

    private BossA GetBossPrefabById(int bossId)
    {
        switch (bossId)
        {
            case 2 when bossBPrefab != null:
                return bossBPrefab;
            case 3 when bossCPrefab != null:
                return bossCPrefab;
            case 5 when bossEPrefab != null:
                return bossEPrefab;
            default:
                return bossAPrefab;
        }
    }

    private Enemy GetEnemyPrefabById(ushort enemyId)
    {
        switch (enemyId)
        {
            case 1:
                return enemyAPrefab;
            case 2:
                return enemyBPrefab;
            case 3:
                return enemyCPrefab;
            case 4:
            case 5:
            case 6:
                return midClassEnemyPrefab;
            default:
                return null;
        }
    }

    private EnemyBullet GetEnemyBulletPrefabById(ushort bulletId)
    {
        switch (bulletId)
        {
            case 0:
                return null;
            case 1:
                return enemyBulletSmallPrefab;
            case 2:
                return enemyBulletMediumPrefab;
            case 3:
                return enemyBulletLargePrefab;
            case 4:
                return enemyBulletKomePrefab;
            default:
                return GetAddedEnemyBulletPrefab(bulletId);
        }
    }

    public EnemyBullet ResolveEnemyBulletPrefab(ushort bulletId)
    {
        return GetEnemyBulletPrefabById(bulletId);
    }

    private EnemyBullet GetAddedEnemyBulletPrefab(ushort bulletId)
    {
        if (enemyBulletVariantPrefabCache.TryGetValue(bulletId, out EnemyBullet cachedPrefab))
        {
            return cachedPrefab;
        }

        if (enemyBulletVariantCatalog == null)
        {
            enemyBulletVariantCatalog = Resources.Load<EnemyBulletVariantCatalog>(EnemyBulletVariantCatalog.ResourceName);
        }

        EnemyBullet prefab = enemyBulletVariantCatalog != null
            ? enemyBulletVariantCatalog.GetPrefab(bulletId)
            : null;
        if (prefab != null)
        {
            enemyBulletVariantPrefabCache[bulletId] = prefab;
        }

        return prefab;
    }

    private bool HasLivingCurrentWaveEnemies()
    {
        for (int i = currentWaveEnemies.Count - 1; i >= 0; i--)
        {
            if (currentWaveEnemies[i] == null)
            {
                currentWaveEnemies.RemoveAt(i);
            }
        }

        return currentWaveEnemies.Count > 0;
    }

    private bool HasLivingCurrentWaveRegularEnemies()
    {
        for (int i = currentWaveEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = currentWaveEnemies[i];
            if (enemy == null)
            {
                currentWaveEnemies.RemoveAt(i);
                continue;
            }

            if (!(enemy is MidClassEnemy))
            {
                return true;
            }
        }

        return false;
    }

    public void AddScore(int score)
    {
        // Enemy撃破などでスコアを加算し、UIへ反映します。
        currentScore += score;
        ApplyScoreLifeUps();
        UpdateScoreText();
    }

    public void AddGraze(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        currentGraze += amount;
        while (currentGraze >= nextGrazeEventThreshold)
        {
            grazeEventFlag = !grazeEventFlag;
            nextGrazeEventThreshold += 100;
        }

        int grazeStep = Mathf.Max(1, motherArrivalGrazeStep);
        motherArrivalCharge = Mathf.Min(grazeStep, motherArrivalCharge + amount);
        if (activeMotherArrival == null && motherArrivalCharge >= grazeStep)
        {
            TrySpawnMotherArrival();
        }

        UpdateGrazeText();
        UpdateMotherArrivalGauge();
    }

    private bool TrySpawnMotherArrival()
    {
        if (activeMotherArrival != null)
        {
            return false;
        }

        MotherArrival selectedPrefab = nextMotherArrivalPrefab != null
            ? nextMotherArrivalPrefab
            : SelectRandomMotherArrivalPrefab();
        if (selectedPrefab == null)
        {
            if (!motherPrefabWarningShown)
            {
                Debug.LogWarning("Mother Arrivalプレハブが設定されていないため、襲来を生成できません。");
                motherPrefabWarningShown = true;
            }

            UpdateMotherArrivalGauge();
            return false;
        }

        motherPrefabWarningShown = false;

        // 予告済みの個体を消費した時点で次を抽選し、表示内容と実際の出現順を一致させます。
        nextMotherArrivalPrefab = SelectRandomMotherArrivalPrefab();
        UpdateNextMotherPreview();

        Vector3 spawnPosition = GetMotherSpawnPosition();
        MotherArrival arrival = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);
        activeMotherArrival = arrival;
        motherArrivalCharge = 0;
        ApplyMotherGrazeRangeMultiplier();
        UpdateMotherArrivalGauge();
        arrival.Initialize(
            this,
            playerAreaCollider,
            scoreItemPrefab,
            powerItemPrefab,
            bombItemPrefab,
            OnMotherArrivalFinished);
        return true;
    }

    private MotherArrival SelectRandomMotherArrivalPrefab()
    {
        MotherArrival[] configuredPrefabs =
        {
            motherBluePrefab,
            motherOrangePrefab,
            motherGreenPrefab,
            motherRainbowPrefab
        };

        int availableCount = 0;
        for (int i = 0; i < configuredPrefabs.Length; i++)
        {
            if (configuredPrefabs[i] != null)
            {
                availableCount++;
            }
        }

        if (availableCount == 0)
        {
            return null;
        }

        int selectedAvailableIndex = UnityEngine.Random.Range(0, availableCount);
        for (int i = 0; i < configuredPrefabs.Length; i++)
        {
            if (configuredPrefabs[i] == null)
            {
                continue;
            }

            if (selectedAvailableIndex == 0)
            {
                return configuredPrefabs[i];
            }

            selectedAvailableIndex--;
        }

        return null;
    }

    private Vector3 GetMotherSpawnPosition()
    {
        if (playerAreaCollider == null)
        {
            return Vector3.zero;
        }

        Bounds bounds = playerAreaCollider.bounds;
        float inset = Mathf.Max(0f, motherSpawnEdgeInset);
        float minX = bounds.min.x + inset;
        float maxX = bounds.max.x - inset;
        float spawnX = UnityEngine.Random.value < 0.5f ? minX : maxX;
        float spawnY = Mathf.Clamp(
            bounds.center.y + motherSpawnYOffset,
            bounds.min.y + inset,
            bounds.max.y - inset);
        return new Vector3(spawnX, spawnY, 0f);
    }

    private void OnMotherArrivalFinished(MotherArrival arrival)
    {
        if (arrival != activeMotherArrival)
        {
            return;
        }

        activeMotherArrival = null;
        ApplyMotherGrazeRangeMultiplier();
        UpdateMotherArrivalGauge();
    }

    private void ApplyMotherGrazeRangeMultiplier()
    {
        if (currentPlayer == null)
        {
            return;
        }

        float multiplier = activeMotherArrival != null ? motherArrivalGrazeMultiplier : 1f;
        currentPlayer.SetGrazeRangeMultiplier(multiplier);
    }

    private void ApplyScoreLifeUps()
    {
        bool gainedLife = false;

        while (currentScore >= nextLifeUpScore)
        {
            currentLife++;
            gainedLife = true;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLifeUpSe();
            }

            nextLifeUpScoreStep = Mathf.Max(1, Mathf.RoundToInt(nextLifeUpScoreStep * lifeUpScoreStepMultiplier));
            nextLifeUpScore += nextLifeUpScoreStep;
        }

        if (gainedLife)
        {
            UpdateLifeText();
            ShowGameplayNotification(GameplayNotificationKind.LifeIncrement);
        }
    }

    public void OnEnemyDefeated(Enemy enemy)
    {
        if (enemy is BossA)
        {
            SetSpellCardBackgroundActive(false);

            if (activeBossIsFinalBoss && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBossDefeatSe();
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMidBossDefeatSe();
            }

            // Boss撃破後はBoss戦状態を解除します。出現タイミングはStageDefinitionのWaveで管理します。
            isBossActive = false;
            HideBossHealthBar();
            if (activeBossIsFinalBoss)
            {
                isDialoguePlaying = true;
                StartCoroutine(PlayBossADefeatDialogueAfterExplosion(
                    !practiceMode && (!debugPreviewMode || debugPlayBossDialogue)));
            }

            activeBossIsFinalBoss = false;
        }
    }

    public ItemBase GetDropItemPrefab(Enemy enemy, ItemBase fallbackItemPrefab, int dropIndex = 0)
    {
        if (enemy is BossA boss)
        {
            return boss.IsFinalBoss
                ? null
                : (bombItemPrefab != null ? bombItemPrefab : fallbackItemPrefab);
        }

        if (!(enemy is BossA) && currentPower < 5f)
        {
            // 3個ドロップの先頭2個をPower、残り1個をScoreにします。
            if (dropIndex < 2)
            {
                return powerItemPrefab != null ? (ItemBase)powerItemPrefab : fallbackItemPrefab;
            }

            return scoreItemPrefab != null ? (ItemBase)scoreItemPrefab : fallbackItemPrefab;
        }

        if (currentPower >= 5f && scoreItemPrefab != null)
        {
            return scoreItemPrefab;
        }

        return fallbackItemPrefab;
    }

    public void SpawnBossGaugeBreakItems(Vector3 centerPosition)
    {
        const int totalCount = 12;
        // Power不足量へ追従しつつ、1ゲージで供給し過ぎない決定的な配分にします。
        float powerPerItem = powerItemPrefab != null
            ? Mathf.Max(0.01f, powerItemPrefab.PowerValue)
            : 0.1f;
        int powerCount = currentPower < 5f
            ? Mathf.Clamp(Mathf.CeilToInt((5f - currentPower) / powerPerItem), 0, 8)
            : 0;

        for (int i = 0; i < totalCount; i++)
        {
            ItemBase itemPrefab = i < powerCount ? (ItemBase)powerItemPrefab : scoreItemPrefab;
            if (itemPrefab == null)
            {
                itemPrefab = powerItemPrefab != null ? (ItemBase)powerItemPrefab : scoreItemPrefab;
            }

            if (itemPrefab == null)
            {
                continue;
            }

            float angle = i / (float)totalCount * Mathf.PI * 2f;
            float radius = 0.35f + 0.18f * (i % 3);
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            Instantiate(itemPrefab, centerPosition + offset, Quaternion.identity);
        }
    }

    public void ClearBossPatternBullets()
    {
        // 弾幕切替用。Player弾やItemには触れず、Bossが使う敵弾だけを消去します。
        ClearEnemyBullets(includeLasers: true);
    }

    private void ClearEnemyBullets(bool includeLasers)
    {
        EnemyBullet[] bullets = FindObjectsByType<EnemyBullet>();
        EnemyLaserBullet[] lasers = includeLasers ? FindObjectsByType<EnemyLaserBullet>() : new EnemyLaserBullet[0];
        CurvedEnemyLaser[] curvedLasers = includeLasers ? FindObjectsByType<CurvedEnemyLaser>() : new CurvedEnemyLaser[0];
        Stage3LaserHazard[] stage3Lasers = includeLasers ? FindObjectsByType<Stage3LaserHazard>() : new Stage3LaserHazard[0];
        if ((bullets.Length > 0 || lasers.Length > 0 || curvedLasers.Length > 0 || stage3Lasers.Length > 0)
            && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBulletDisappearSe();
        }

        foreach (EnemyBullet bullet in bullets)
        {
            if (bullet != null)
            {
                Destroy(bullet.gameObject);
            }
        }

        foreach (EnemyLaserBullet laser in lasers)
        {
            if (laser != null)
            {
                Destroy(laser.gameObject);
            }
        }

        foreach (CurvedEnemyLaser laser in curvedLasers)
        {
            if (laser != null)
            {
                Destroy(laser.gameObject);
            }
        }

        foreach (Stage3LaserHazard laser in stage3Lasers)
        {
            if (laser != null)
            {
                Destroy(laser.gameObject);
            }
        }
    }

    public void AddPower(float power)
    {
        // Powerは0から5の範囲に制限し、Playerのショット強化とUIへ反映します。
        float previousPower = currentPower;
        int previousPowerLevel = Mathf.FloorToInt(currentPower);
        currentPower = Mathf.Clamp(currentPower + power, 0f, 5f);

        if (AudioManager.Instance != null)
        {
            if (Mathf.FloorToInt(currentPower) > previousPowerLevel)
            {
                AudioManager.Instance.PlayPowerLevelUpSe();
            }
            else
            {
                AudioManager.Instance.PlayPowerItemSe();
            }
        }

        if (currentPlayer != null)
        {
            currentPlayer.SetPower(currentPower);
        }

        UpdatePowerText();
        if (previousPower < 5f && currentPower >= 5f)
        {
            ShowGameplayNotification(GameplayNotificationKind.PowerMax);
        }
    }

    public void SetPowerMaxForDebug()
    {
        bool reachedMax = currentPower < 5f;
        currentPower = 5f;

        if (currentPlayer != null)
        {
            currentPlayer.SetPower(currentPower);
        }

        UpdatePowerText();
        if (reachedMax)
        {
            ShowGameplayNotification(GameplayNotificationKind.PowerMax);
        }
    }

    public bool TryConsumeBomb()
    {
        if (currentBomb <= 0)
        {
            return false;
        }

        currentBomb--;
        bombUseCount++;
        UpdateBombText();
        return true;
    }

    public void AddBomb(int bomb)
    {
        currentBomb = Mathf.Max(0, currentBomb + bomb);
        UpdateBombText();
    }

    private IEnumerator BlinkPlayer(Player player)
    {
        // Player本体だけでなく、子オブジェクトのSpriteRendererなどもまとめて対象にします。
        Renderer[] renderers = player.GetComponentsInChildren<Renderer>();
        float elapsedTime = 0f;
        bool isVisible = true;

        // 指定時間が経過するまで、表示/非表示を交互に切り替えます。
        while (elapsedTime < playerRespawnInvincibleDuration)
        {
            isVisible = !isVisible;
            SetRenderersVisible(renderers, isVisible);

            yield return new WaitForSeconds(PlayerBlinkInterval);
            elapsedTime += PlayerBlinkInterval;
        }

        // 明滅終了後は必ず表示状態に戻します。
        SetRenderersVisible(renderers, true);
    }

    private void SetRenderersVisible(Renderer[] renderers, bool isVisible)
    {
        // Renderer.enabledを切り替えることで、当たり判定やPlayer処理は残したまま見た目だけ消します。
        foreach (Renderer playerRenderer in renderers)
        {
            if (playerRenderer == null)
            {
                continue;
            }

            playerRenderer.enabled = isVisible;
        }
    }

    private void UpdateGameUi()
    {
        UpdateScoreText();
        UpdateLifeText();
        UpdatePowerText();
        UpdateBombText();
        UpdateGrazeText();
        UpdateMotherArrivalGauge();
    }

    private void ApplyCompactHudLayout()
    {
        if (!useCompactHudLayout)
        {
            return;
        }

        hudCanvas = scoreText != null
            ? scoreText.GetComponentInParent<Canvas>()
            : null;
        RectTransform canvasTransform = hudCanvas != null
            ? hudCanvas.transform as RectTransform
            : null;
        if (canvasTransform == null)
        {
            return;
        }

        hudPanel = CreateHudPanel(canvasTransform);
        CreateHudDecorations();
        CreateNextMotherPreview(canvasTransform);

        hudHeaderText = CreateHudText("HudHeader");
        ConfigureStretchHudText(
            hudHeaderText,
            5f,
            14f,
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 9f,
            new Color(0.45f, 0.83f, 0.91f, 0.86f));
        hudHeaderText.text = "STATUS  //  PLAYER-01";
        ApplyDigitalTextStyle(hudHeaderText, 2.5f, false);

        scoreLabelText = CreateHudText("ScoreLabel");
        ConfigureHudText(
            scoreLabelText,
            new Vector2(12f, -29f),
            new Vector2(82f, 10f),
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 9f,
            new Color(0.43f, 0.68f, 0.75f, 0.92f));
        scoreLabelText.text = "SCORE //";
        ApplyDigitalTextStyle(scoreLabelText, 2f, false);

        ConfigureStretchHudText(
            scoreText,
            38f,
            20f,
            TextAlignmentOptions.TopRight,
            compactHudFontSize + 1f,
            new Color(0.73f, 0.96f, 1f));
        ApplyDigitalTextStyle(scoreText, 4f, true);
        ConfigureHudText(
            lifeText,
            new Vector2(12f, -64f),
            new Vector2(48f, 20f),
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 7f,
            new Color(0.9f, 0.67f, 0.77f));
        ApplyDigitalTextStyle(lifeText, 2f, false);
        ConfigureHudText(
            bombText,
            new Vector2(12f, -88f),
            new Vector2(48f, 20f),
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 7f,
            new Color(0.63f, 0.86f, 0.73f));
        ApplyDigitalTextStyle(bombText, 2f, false);

        powerLabelText = CreateHudText("PowerLabel");
        ConfigureHudText(
            powerLabelText,
            new Vector2(12f, -113f),
            new Vector2(72f, 18f),
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 7f,
            new Color(0.43f, 0.68f, 0.75f, 0.92f));
        powerLabelText.text = "POWER";
        ApplyDigitalTextStyle(powerLabelText, 2f, false);
        ConfigureStretchHudText(
            powerText,
            108f,
            24f,
            TextAlignmentOptions.TopRight,
            compactHudFontSize - 2f,
            new Color(0.78f, 0.91f, 0.94f));
        ApplyDigitalTextStyle(powerText, 3f, true);

        grazeText = CreateHudText("GrazeText");
        grazeLabelText = CreateHudText("GrazeLabel");
        ConfigureHudText(
            grazeLabelText,
            new Vector2(12f, -150f),
            new Vector2(82f, 18f),
            TextAlignmentOptions.TopLeft,
            compactHudFontSize - 8f,
            new Color(0.5f, 0.59f, 0.78f, 0.94f));
        grazeLabelText.text = "GRAZE //";
        ApplyDigitalTextStyle(grazeLabelText, 2f, false);
        ConfigureStretchHudText(
            grazeText,
            145f,
            25f,
            TextAlignmentOptions.TopRight,
            compactHudFontSize,
            new Color(0.7f, 0.79f, 1f));
        ApplyDigitalTextStyle(grazeText, 4f, true);

        lifeIconContainer = CreateIconContainer("LifeIcons", 62f);
        bombIconContainer = CreateIconContainer("BombIcons", 86f);
        lifeIconMultiplierText = CreateIconMultiplier("LifeMultiplier", lifeIconContainer);
        bombIconMultiplierText = CreateIconMultiplier("BombMultiplier", bombIconContainer);
    }

    private void CreateNextMotherPreview(RectTransform canvasTransform)
    {
        GameObject rootObject = new GameObject("NextMotherPreview", typeof(RectTransform));
        rootObject.layer = canvasTransform.gameObject.layer;
        motherPreviewRoot = rootObject.GetComponent<RectTransform>();
        motherPreviewRoot.SetParent(canvasTransform, false);
        motherPreviewRoot.anchorMin = new Vector2(0.5f, 0.5f);
        motherPreviewRoot.anchorMax = new Vector2(0.5f, 0.5f);
        motherPreviewRoot.pivot = new Vector2(0.5f, 0.5f);
        motherPreviewRoot.sizeDelta = new Vector2(64f, 64f);
        motherPreviewRoot.SetAsLastSibling();

        Image shadow = CreateHudImage("SlotShadow", motherPreviewRoot);
        ConfigureCenteredPreviewImage(shadow, new Vector2(68f, 68f), new Vector2(-2f, -3f));
        shadow.color = new Color(0f, 0f, 0f, 0.72f);

        Image glow = CreateHudImage("SlotGlow", motherPreviewRoot);
        ConfigureCenteredPreviewImage(glow, new Vector2(68f, 68f), Vector2.zero);
        glow.color = new Color(0.44f, 0.88f, 1f, 0.22f);

        motherPreviewFrame = CreateHudImage("SlotFrame", motherPreviewRoot);
        ConfigureCenteredPreviewImage(motherPreviewFrame, new Vector2(64f, 64f), Vector2.zero);

        Image bevel = CreateHudImage("SlotBevel", motherPreviewRoot);
        ConfigureCenteredPreviewImage(bevel, new Vector2(58f, 58f), Vector2.zero);
        bevel.color = new Color(0.9f, 0.96f, 1f, 0.9f);

        Image inner = CreateHudImage("SlotInner", motherPreviewRoot);
        ConfigureCenteredPreviewImage(inner, new Vector2(52f, 52f), Vector2.zero);
        inner.color = new Color(0.015f, 0.028f, 0.055f, 0.94f);

        motherPreviewPortrait = CreateHudImage("MotherPortrait", motherPreviewRoot);
        ConfigureCenteredPreviewImage(motherPreviewPortrait, new Vector2(48f, 48f), new Vector2(0f, -1f));
        motherPreviewPortrait.preserveAspect = true;

        Image badge = CreateHudImage("NextBadge", motherPreviewRoot);
        RectTransform badgeRect = badge.rectTransform;
        badgeRect.anchorMin = Vector2.one;
        badgeRect.anchorMax = Vector2.one;
        badgeRect.pivot = Vector2.one;
        badgeRect.anchoredPosition = new Vector2(3f, 3f);
        badgeRect.sizeDelta = new Vector2(34f, 14f);
        badge.color = new Color(0.02f, 0.09f, 0.14f, 0.96f);

        motherPreviewStatusText = CreatePreviewText("NextLabel", badge.transform);
        RectTransform nextRect = motherPreviewStatusText.rectTransform;
        nextRect.anchorMin = Vector2.zero;
        nextRect.anchorMax = Vector2.one;
        nextRect.offsetMin = Vector2.zero;
        nextRect.offsetMax = Vector2.zero;
        motherPreviewStatusText.text = "NEXT";
        motherPreviewStatusText.fontSize = 9f;
        motherPreviewStatusText.alignment = TextAlignmentOptions.Center;
        motherPreviewStatusText.color = new Color(0.73f, 0.96f, 1f);
        ApplyDigitalTextStyle(motherPreviewStatusText, 1.5f, true);

        motherPreviewQuestion = CreatePreviewText("UnknownMother", motherPreviewRoot);
        RectTransform questionRect = motherPreviewQuestion.rectTransform;
        questionRect.anchorMin = new Vector2(0.5f, 0.5f);
        questionRect.anchorMax = new Vector2(0.5f, 0.5f);
        questionRect.pivot = new Vector2(0.5f, 0.5f);
        questionRect.anchoredPosition = new Vector2(0f, -1f);
        questionRect.sizeDelta = new Vector2(48f, 48f);
        motherPreviewQuestion.text = "?";
        motherPreviewQuestion.fontSize = 28f;
        motherPreviewQuestion.alignment = TextAlignmentOptions.Center;
        motherPreviewQuestion.color = new Color(0.73f, 0.96f, 1f, 0.7f);
        ApplyDigitalTextStyle(motherPreviewQuestion, 0f, true);

        Image chargeTrack = CreateHudImage("MotherChargeTrack", motherPreviewRoot);
        ConfigureCenteredPreviewImage(chargeTrack, new Vector2(58f, 5f), new Vector2(0f, -36f));
        chargeTrack.color = new Color(0.015f, 0.035f, 0.055f, 0.96f);

        motherChargeFill = CreateHudImage("MotherChargeFill", chargeTrack.transform);
        RectTransform chargeFillRect = motherChargeFill.rectTransform;
        chargeFillRect.anchorMin = Vector2.zero;
        chargeFillRect.anchorMax = new Vector2(0f, 1f);
        chargeFillRect.pivot = new Vector2(0f, 0.5f);
        chargeFillRect.offsetMin = Vector2.zero;
        chargeFillRect.offsetMax = Vector2.zero;
        UpdateMotherArrivalGauge();
    }

    private static void ConfigureCenteredPreviewImage(Image image, Vector2 size, Vector2 position)
    {
        RectTransform rectTransform = image.rectTransform;
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = position;
        rectTransform.sizeDelta = size;
    }

    private TextMeshProUGUI CreatePreviewText(string objectName, Transform parent)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = scoreText != null ? scoreText.font : null;
        text.fontWeight = FontWeight.Bold;
        text.raycastTarget = false;
        return text;
    }

    private void UpdateNextMotherPreview()
    {
        if (motherPreviewPortrait == null || motherPreviewFrame == null || motherPreviewQuestion == null)
        {
            return;
        }

        SpriteRenderer previewRenderer = nextMotherArrivalPrefab != null
            ? nextMotherArrivalPrefab.GetComponentInChildren<SpriteRenderer>(true)
            : null;
        Sprite previewSprite = previewRenderer != null ? previewRenderer.sprite : null;
        motherPreviewPortrait.sprite = previewSprite;
        motherPreviewPortrait.enabled = previewSprite != null;
        motherPreviewQuestion.gameObject.SetActive(previewSprite == null);
        motherPreviewFrame.color = GetMotherPreviewColor(nextMotherArrivalPrefab);
        UpdateMotherArrivalGauge();
    }

    private void UpdateMotherArrivalGauge()
    {
        int chargeStep = Mathf.Max(1, motherArrivalGrazeStep);
        float normalizedCharge = Mathf.Clamp01(motherArrivalCharge / (float)chargeStep);
        if (motherChargeFill != null)
        {
            RectTransform fillRect = motherChargeFill.rectTransform;
            fillRect.anchorMax = new Vector2(normalizedCharge, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Color fillColor = GetMotherPreviewColor(nextMotherArrivalPrefab);
            fillColor.a = activeMotherArrival != null || normalizedCharge >= 1f ? 1f : 0.82f;
            motherChargeFill.color = fillColor;
        }

        if (motherPreviewStatusText != null)
        {
            if (activeMotherArrival != null)
            {
                motherPreviewStatusText.text = normalizedCharge >= 1f ? "READY" : "ACTIVE";
            }
            else
            {
                motherPreviewStatusText.text = normalizedCharge >= 1f ? "READY" : "NEXT";
            }

            motherPreviewStatusText.color = normalizedCharge >= 1f
                ? new Color(1f, 0.86f, 0.35f)
                : new Color(0.73f, 0.96f, 1f);
        }
    }

    private static Color GetMotherPreviewColor(MotherArrival mother)
    {
        if (mother == null)
        {
            return new Color(0.23f, 0.47f, 0.58f, 0.96f);
        }

        switch (mother.MotherType)
        {
            case MotherArrivalType.Blue:
                return new Color(0.18f, 0.7f, 0.96f, 0.98f);
            case MotherArrivalType.Orange:
                return new Color(1f, 0.55f, 0.12f, 0.98f);
            case MotherArrivalType.Green:
                return new Color(0.26f, 0.9f, 0.45f, 0.98f);
            case MotherArrivalType.Rainbow:
                return new Color(0.88f, 0.34f, 0.96f, 0.98f);
            default:
                return new Color(0.4f, 0.76f, 0.9f, 0.98f);
        }
    }

    private void UpdateNextMotherPreviewPosition()
    {
        if (motherPreviewRoot == null || hudCanvas == null)
        {
            return;
        }

        RectTransform canvasTransform = hudCanvas.transform as RectTransform;
        Camera worldCamera = Camera.main;
        if (canvasTransform == null || worldCamera == null)
        {
            return;
        }

        if (bossHealthBar == null)
        {
            motherPreviewRoot.anchorMin = new Vector2(1f, 0.5f);
            motherPreviewRoot.anchorMax = new Vector2(1f, 0.5f);
            motherPreviewRoot.anchoredPosition = new Vector2(-38f, 0f);
            return;
        }

        Vector2 screenPoint = worldCamera.WorldToScreenPoint(bossHealthBar.NextPreviewAnchorWorldPosition);
        Camera canvasCamera = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : hudCanvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasTransform,
            screenPoint,
            canvasCamera,
            out Vector2 localPoint))
        {
            motherPreviewRoot.anchorMin = new Vector2(0.5f, 0.5f);
            motherPreviewRoot.anchorMax = new Vector2(0.5f, 0.5f);
            localPoint.x = canvasTransform.rect.xMax
                - motherPreviewRoot.rect.width * 0.5f
                - motherPreviewRightMargin;
            motherPreviewRoot.anchoredPosition = localPoint;
        }
    }

    private RectTransform CreateHudPanel(RectTransform canvasTransform)
    {
        Transform existingPanel = canvasTransform.Find("PlayerStatusHud");
        RectTransform panel;
        Image panelImage;
        if (existingPanel != null && existingPanel.TryGetComponent(out panel))
        {
            panelImage = existingPanel.GetComponent<Image>();
        }
        else
        {
            GameObject panelObject = new GameObject(
                "PlayerStatusHud",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.layer = canvasTransform.gameObject.layer;

            panel = panelObject.GetComponent<RectTransform>();
            panel.SetParent(canvasTransform, false);
            panelImage = panelObject.GetComponent<Image>();
        }

        // PlayAreaの右端と同じ正規化座標から画面右端までをHUD専用領域にします。
        // CanvasScalerの基準解像度やビルド解像度が変わっても固定幅がPlayAreaへ
        // はみ出さないよう、横幅はアンカー間の差から決定します。
        float hudLeftAnchor = Mathf.Clamp(playAreaViewportWidth, 0.5f, 0.9f);
        panel.anchorMin = new Vector2(hudLeftAnchor, 1f);
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -10f);
        // ボスHP・スペル情報が始まる領域を空けるため、右上HUDは画面高の約1/4に収めます。
        float panelHeight = Mathf.Clamp(canvasTransform.rect.height * 0.25f, 176f, 186f);
        panel.sizeDelta = new Vector2(-18f, panelHeight);
        panel.SetAsFirstSibling();

        if (panelImage != null)
        {
            panelImage.color = new Color(0.018f, 0.035f, 0.052f, 0.76f);
            panelImage.raycastTarget = false;
        }

        return panel;
    }

    private void CreateHudDecorations()
    {
        CreateHudDecoration(
            "TopSignal",
            8f,
            8f,
            0f,
            2f,
            new Color(0.2f, 0.78f, 0.9f, 0.88f));
        CreateHudDecoration(
            "LeftSignal",
            0f,
            0f,
            0f,
            0f,
            new Color(0.2f, 0.78f, 0.9f, 0.62f),
            2f,
            168f);
        CreateHudDecoration("HeaderRule", 8f, 8f, 23f, 1f, new Color(0.2f, 0.61f, 0.72f, 0.44f));
        CreateHudDecoration("ScoreField", 8f, 8f, 27f, 31f, new Color(0.06f, 0.16f, 0.21f, 0.48f));
        CreateHudDecoration("ScoreRule", 8f, 8f, 60f, 1f, new Color(0.2f, 0.61f, 0.72f, 0.34f));
        CreateHudDecoration("StatusRule", 8f, 8f, 106f, 1f, new Color(0.2f, 0.61f, 0.72f, 0.24f));
        CreateHudDecoration("GrazeRule", 8f, 8f, 143f, 1f, new Color(0.34f, 0.39f, 0.76f, 0.38f));

        Image powerGaugeTrack = CreateHudDecoration(
            "PowerGaugeTrack",
            12f,
            12f,
            136f,
            4f,
            new Color(0.18f, 0.29f, 0.34f, 0.78f));
        powerGaugeFill = CreateHudImage("PowerGaugeFill", powerGaugeTrack.transform);
        powerGaugeFill.color = new Color(0.31f, 0.83f, 0.88f, 0.9f);
        RectTransform fillRect = powerGaugeFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        for (int tickIndex = 1; tickIndex < 5; tickIndex++)
        {
            Image tick = CreateHudImage($"PowerTick_{tickIndex}", powerGaugeTrack.transform);
            tick.color = new Color(0.02f, 0.07f, 0.1f, 0.92f);
            RectTransform tickRect = tick.rectTransform;
            float anchorX = tickIndex / 5f;
            tickRect.anchorMin = new Vector2(anchorX, 0f);
            tickRect.anchorMax = new Vector2(anchorX, 1f);
            tickRect.pivot = new Vector2(0.5f, 0.5f);
            tickRect.anchoredPosition = Vector2.zero;
            tickRect.sizeDelta = new Vector2(1f, 0f);
        }
    }

    private Image CreateHudDecoration(
        string objectName,
        float leftInset,
        float rightInset,
        float topInset,
        float height,
        Color color,
        float fixedWidth = 0f,
        float fixedHeight = 0f)
    {
        Image image = CreateHudImage(objectName, hudPanel);
        image.color = color;
        RectTransform rectTransform = image.rectTransform;
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = fixedWidth > 0f ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(fixedWidth > 0f ? 0f : 0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(
            fixedWidth > 0f ? leftInset : (leftInset - rightInset) * 0.5f,
            -topInset);
        rectTransform.sizeDelta = new Vector2(
            fixedWidth > 0f ? fixedWidth : -(leftInset + rightInset),
            fixedHeight > 0f ? fixedHeight : height);
        return image;
    }

    private Image CreateHudImage(string objectName, Transform parent)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.layer = hudPanel.gameObject.layer;
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI CreateHudText(string objectName)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.layer = hudPanel.gameObject.layer;
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = scoreText != null ? scoreText.font : null;
        return text;
    }

    private void ConfigureHudText(
        TextMeshProUGUI text,
        Vector2 position,
        Vector2 size,
        TextAlignmentOptions alignment,
        float fontSize,
        Color color)
    {
        if (text == null)
        {
            return;
        }

        text.rectTransform.SetParent(hudPanel, false);
        text.fontSize = fontSize;
        text.enableAutoSizing = false;
        text.alignment = alignment;
        text.fontStyle = FontStyles.Normal;
        text.fontWeight = FontWeight.SemiBold;
        text.characterSpacing = 1f;
        text.color = color;
        text.raycastTarget = false;

        RectTransform rectTransform = text.rectTransform;
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchoredPosition = position;
        rectTransform.sizeDelta = size;
    }

    private void ConfigureStretchHudText(
        TextMeshProUGUI text,
        float topInset,
        float height,
        TextAlignmentOptions alignment,
        float fontSize,
        Color color)
    {
        ConfigureHudText(
            text,
            Vector2.zero,
            new Vector2(0f, height),
            alignment,
            fontSize,
            color);

        if (text == null)
        {
            return;
        }

        const float horizontalInset = 8f;
        RectTransform rectTransform = text.rectTransform;
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(1f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 1f);
        rectTransform.anchoredPosition = new Vector2(0f, -topInset);
        rectTransform.sizeDelta = new Vector2(-horizontalInset * 2f, height);
    }

    private static void ApplyDigitalTextStyle(
        TextMeshProUGUI text,
        float characterSpacing,
        bool useOutline)
    {
        if (text == null)
        {
            return;
        }

        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.fontWeight = FontWeight.Bold;
        text.characterSpacing = characterSpacing;
        text.outlineColor = new Color32(3, 17, 24, 230);
        text.outlineWidth = useOutline ? 0.12f : 0.04f;
    }

    private RectTransform CreateIconContainer(string objectName, float topInset)
    {
        GameObject containerObject = new GameObject(objectName, typeof(RectTransform));
        containerObject.layer = hudPanel.gameObject.layer;
        RectTransform container = containerObject.GetComponent<RectTransform>();
        container.SetParent(hudPanel, false);
        container.anchorMin = new Vector2(0f, 1f);
        container.anchorMax = new Vector2(1f, 1f);
        container.pivot = new Vector2(0.5f, 1f);
        // LIFE/BOMBラベルの右端(58px)から8px空け、アイコンとの重なりを防ぎます。
        const float leftInset = 66f;
        const float rightInset = 8f;
        container.anchoredPosition = new Vector2((leftInset - rightInset) * 0.5f, -topInset);
        container.sizeDelta = new Vector2(-(leftInset + rightInset), 24f);
        return container;
    }

    private TextMeshProUGUI CreateIconMultiplier(string objectName, RectTransform parent)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.layer = parent.gameObject.layer;
        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = new Vector2(0f, 0.5f);
        rectTransform.anchorMax = new Vector2(0f, 0.5f);
        rectTransform.pivot = new Vector2(0f, 0.5f);
        rectTransform.anchoredPosition = new Vector2(35f, 0f);
        rectTransform.sizeDelta = new Vector2(108f, 26f);

        TextMeshProUGUI multiplier = textObject.GetComponent<TextMeshProUGUI>();
        multiplier.font = scoreText != null ? scoreText.font : null;
        multiplier.fontSize = compactHudFontSize - 4f;
        multiplier.fontStyle = FontStyles.Normal;
        multiplier.fontWeight = FontWeight.SemiBold;
        multiplier.alignment = TextAlignmentOptions.Left;
        multiplier.characterSpacing = 1f;
        multiplier.color = new Color(0.92f, 0.91f, 0.88f);
        multiplier.raycastTarget = false;
        multiplier.gameObject.SetActive(false);
        ApplyDigitalTextStyle(multiplier, 2f, true);
        return multiplier;
    }

    private void UpdateScoreText()
    {
        if (scoreText == null)
        {
            return;
        }

        scoreText.text = $"<mspace=0.72em>{currentScore:000000000}</mspace>";
    }

    private void UpdateLifeText()
    {
        if (lifeText == null)
        {
            return;
        }

        lifeText.text = "LIFE";
        UpdateHudIconRow(lifeIconContainer, lifeIconMultiplierText, lifeIconPrefab, currentLife);
    }

    private void UpdatePowerText()
    {
        if (powerText == null)
        {
            return;
        }

        powerText.text = $"<mspace=0.72em>{currentPower:F1}</mspace><color=#66808B> / 5.0</color>";
        if (powerGaugeFill != null)
        {
            RectTransform fillRect = powerGaugeFill.rectTransform;
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(currentPower / 5f), 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
        }
    }

    private void UpdateBombText()
    {
        if (bombText == null)
        {
            return;
        }

        bombText.text = "BOMB";
        UpdateHudIconRow(bombIconContainer, bombIconMultiplierText, bombIconPrefab, currentBomb);
    }

    private void UpdateGrazeText()
    {
        if (grazeText == null)
        {
            return;
        }

        grazeText.text = $"<mspace=0.72em>{currentGraze:000000}</mspace>";
    }

    private void UpdateHudIconRow(
        RectTransform container,
        TextMeshProUGUI multiplierText,
        GameObject iconPrefab,
        int count)
    {
        if (container == null)
        {
            return;
        }

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform child = container.GetChild(i);
            if (multiplierText != null && child == multiplierText.transform)
            {
                continue;
            }

            Destroy(child.gameObject);
        }

        Sprite iconSprite = GetHudIconSprite(iconPrefab);
        int safeCount = Mathf.Max(0, count);
        if (iconSprite == null)
        {
            if (multiplierText != null)
            {
                multiplierText.text = $"× {safeCount}";
                multiplierText.gameObject.SetActive(true);
                multiplierText.rectTransform.anchoredPosition = Vector2.zero;
            }
            return;
        }

        int iconCount = safeCount > maxHudIconsBeforeMultiplier ? 1 : safeCount;
        for (int i = 0; i < iconCount; i++)
        {
            CreateHudIcon(container, iconSprite, i);
        }

        if (multiplierText == null)
        {
            return;
        }

        bool useMultiplier = safeCount == 0 || safeCount > maxHudIconsBeforeMultiplier;
        multiplierText.gameObject.SetActive(useMultiplier);
        if (useMultiplier)
        {
            multiplierText.text = safeCount == 0 ? "—" : $"× {safeCount}";
            multiplierText.rectTransform.anchoredPosition = new Vector2(iconCount > 0 ? 35f : 2f, 0f);
        }
    }

    private static Sprite GetHudIconSprite(GameObject iconPrefab)
    {
        if (iconPrefab == null)
        {
            return null;
        }

        SpriteRenderer spriteRenderer = iconPrefab.GetComponentInChildren<SpriteRenderer>(true);
        return spriteRenderer != null ? spriteRenderer.sprite : null;
    }

    private static void CreateHudIcon(RectTransform parent, Sprite sprite, int index)
    {
        GameObject iconObject = new GameObject(
            $"Icon_{index + 1}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        iconObject.layer = parent.gameObject.layer;
        RectTransform iconTransform = iconObject.GetComponent<RectTransform>();
        iconTransform.SetParent(parent, false);
        iconTransform.anchorMin = new Vector2(0f, 0.5f);
        iconTransform.anchorMax = new Vector2(0f, 0.5f);
        iconTransform.pivot = new Vector2(0f, 0.5f);
        iconTransform.anchoredPosition = new Vector2(index * 25f, 0f);
        iconTransform.sizeDelta = new Vector2(22f, 22f);

        Image image = iconObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private void ShowBossHealthBar(BossA boss)
    {
        if (bossHealthBar == null)
        {
            // Inspector設定が無い場合でも、Scene内のBossHealthBarを探して表示します。
            bossHealthBar = FindAnyObjectByType<BossHealthBar>();
        }

        if (bossHealthBar != null)
        {
            bossHealthBar.Show(boss);
        }
    }

    private void HideBossHealthBar()
    {
        if (bossHealthBar != null)
        {
            bossHealthBar.Hide();
        }
    }

    private IEnumerator PlayBossAIntroDialogue(BossA boss, DialogueSequence sequence)
    {
        if (boss == null)
        {
            yield break;
        }

        while (boss != null && boss.IsIntroPlaying)
        {
            yield return null;
        }

        if (boss == null)
        {
            yield break;
        }

        ClearNonBossEnemiesAndBullets(boss);
        boss.SetBattlePaused(true);

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(false);
        }

        isDialoguePlaying = true;
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        DialogueController controller = GetDialogueController();
        Coroutine backgroundTransition = null;
        if (controller != null)
        {
            int lastLineIndex = sequence != null && sequence.lines != null ? sequence.lines.Length - 1 : -1;
            MotherArrival.SetDialogueAudioSuppressed(true);
            yield return controller.Play(sequence, lineIndex =>
            {
                if (boss != null && boss.IsFinalBoss && lineIndex == lastLineIndex && backgroundTransition == null)
                {
                    backgroundTransition = StartCoroutine(PlayBossBackgroundWhiteout());
                }
            });
            MotherArrival.SetDialogueAudioSuppressed(false);
        }

        if (boss != null && boss.IsFinalBoss)
        {
            if (backgroundTransition != null)
            {
                yield return backgroundTransition;
            }
            else
            {
                // 会話データが空の場合もBoss背景とBGMへ確実に切り替えます。
                SwitchToBossPresentation();
            }
        }

        Time.timeScale = previousTimeScale;
        isDialoguePlaying = false;

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(true);
        }

        if (boss != null)
        {
            boss.SetBattlePaused(false);
        }
    }

    private void PlayFinalBossBgm(BossA boss)
    {
        if (boss != null && boss.IsFinalBoss)
        {
            SwitchToBossPresentation();
        }
    }

    private IEnumerator PlayBossBackgroundWhiteout()
    {
        EnsureBackgroundWhiteoutOverlay();
        yield return FadeBackgroundWhiteout(0f, 1f, 0.12f);

        // 完全に白くなった1フレーム内で、背景とBGMを同時に切り替えます。
        SwitchToBossPresentation();
        yield return new WaitForSecondsRealtime(0.04f);
        yield return FadeBackgroundWhiteout(1f, 0f, 0.18f);
    }

    private IEnumerator FadeBackgroundWhiteout(float from, float to, float duration)
    {
        if (backgroundWhiteoutCanvasGroup == null)
        {
            yield break;
        }

        backgroundWhiteoutCanvasGroup.alpha = from;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            backgroundWhiteoutCanvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        backgroundWhiteoutCanvasGroup.alpha = to;
    }

    private IEnumerator FadeBackgroundWhiteoutByFrames(float from, float to, int frameCount)
    {
        if (backgroundWhiteoutCanvasGroup == null)
        {
            yield break;
        }

        int frames = Mathf.Max(1, frameCount);
        backgroundWhiteoutCanvasGroup.alpha = from;
        for (int frame = 0; frame < frames; frame++)
        {
            float progress = (frame + 1f) / frames;
            backgroundWhiteoutCanvasGroup.alpha = Mathf.Lerp(
                from,
                to,
                Mathf.SmoothStep(0f, 1f, progress));
            yield return null;
        }

        backgroundWhiteoutCanvasGroup.alpha = to;
    }

    private IEnumerator CompleteIncomingStageTransition()
    {
        int fadeInFrames = Mathf.Max(1, pendingSceneFadeInFrames);
        pendingSceneFadeInFrames = 0;
        EnsureBackgroundWhiteoutOverlay();

        AudioManager audioManager = AudioManager.Instance != null
            ? AudioManager.Instance
            : FindAnyObjectByType<AudioManager>();
        Coroutine bgmFade = audioManager != null
            ? StartCoroutine(audioManager.FadeInBgmByFrames(fadeInFrames))
            : null;

        yield return FadeBackgroundWhiteoutByFrames(1f, 0f, fadeInFrames);
        if (bgmFade != null)
        {
            yield return bgmFade;
        }

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(true);
        }

        StartStageContent();
    }

    private IEnumerator LoadNextStageWithTransition(ushort nextStageNumber, string nextStageScene)
    {
        int totalFrames = Mathf.Max(2, stageTransitionFrames);
        int fadeOutFrames = Mathf.Max(1, totalFrames / 2);
        int fadeInFrames = Mathf.Max(1, totalFrames - fadeOutFrames);
        EnsureBackgroundWhiteoutOverlay();

        AudioManager audioManager = AudioManager.Instance != null
            ? AudioManager.Instance
            : FindAnyObjectByType<AudioManager>();
        Coroutine bgmFade = audioManager != null
            ? StartCoroutine(audioManager.FadeOutBgmByFrames(fadeOutFrames))
            : null;

        yield return FadeBackgroundWhiteoutByFrames(0f, 1f, fadeOutFrames);
        if (bgmFade != null)
        {
            yield return bgmFade;
        }

        // 新SceneはAwake中に白オーバーレイを再構築し、残りフレームで白から復帰します。
        StageSceneTransitionState.Prepare(nextStageNumber, fadeInFrames);
        SceneManager.LoadScene(nextStageScene);
    }

    private IEnumerator LoadDemoEndingWithTransition()
    {
        int totalFrames = Mathf.Max(2, stageTransitionFrames);
        int fadeOutFrames = Mathf.Max(1, totalFrames / 2);
        EnsureBackgroundWhiteoutOverlay();

        AudioManager audioManager = AudioManager.Instance != null
            ? AudioManager.Instance
            : FindAnyObjectByType<AudioManager>();
        Coroutine bgmFade = audioManager != null
            ? StartCoroutine(audioManager.FadeOutBgmByFrames(fadeOutFrames))
            : null;

        yield return FadeBackgroundWhiteoutByFrames(0f, 1f, fadeOutFrames);
        if (bgmFade != null)
        {
            yield return bgmFade;
        }

        SceneManager.LoadScene(demoEndingSceneName);
    }

    private void EnsureBackgroundWhiteoutOverlay()
    {
        if (backgroundWhiteoutCanvasGroup != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("BackgroundWhiteout", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        backgroundWhiteoutCanvasGroup = canvasObject.GetComponent<CanvasGroup>();
        backgroundWhiteoutCanvasGroup.alpha = 0f;
        backgroundWhiteoutCanvasGroup.blocksRaycasts = false;
        backgroundWhiteoutCanvasGroup.interactable = false;

        GameObject imageObject = new GameObject("White", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(canvasObject.transform, false);
        RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
    }

    public void ShowGameplayNotification(GameplayNotificationKind kind)
    {
        EnsureGameplayNotificationPresenter();
        gameplayNotificationPresenter.Show(kind);
    }

    private void EnsureGameplayNotificationPresenter()
    {
        if (gameplayNotificationPresenter == null)
        {
            gameplayNotificationPresenter = GetComponent<GameplayNotificationPresenter>();
            if (gameplayNotificationPresenter == null)
            {
                gameplayNotificationPresenter = gameObject.AddComponent<GameplayNotificationPresenter>();
            }
        }

        gameplayNotificationPresenter.Configure(playerAreaCollider);
    }

    private IEnumerator PlayBossADefeatDialogueAfterExplosion(bool playDialogue)
    {
        // 爆発中に旧弾幕を残さず、自機が会話開始前に動き回らないよう固定します。
        ClearNonBossEnemiesAndBullets(null);
        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(false);
        }

        for (int frame = 0; frame < BossDestructionEffect.AnimationDurationFrames; frame++)
        {
            yield return null;
        }

        yield return StartCoroutine(PlayBossADefeatDialogue(playDialogue));
    }

    private IEnumerator PlayBossADefeatDialogue(bool playDialogue)
    {
        ClearNonBossEnemiesAndBullets(null);

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(false);
        }

        if (playDialogue)
        {
            float previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            DialogueController controller = GetDialogueController();
            if (controller != null)
            {
                MotherArrival.SetDialogueAudioSuppressed(true);
                yield return controller.Play(CreateBossADefeatDialogue());
                MotherArrival.SetDialogueAudioSuppressed(false);
            }

            Time.timeScale = previousTimeScale;
        }

        // 会話終了から120フレーム待ってStage Clearを表示します。
        for (int frame = 0; frame < 120; frame++)
        {
            yield return null;
        }

        ShowStageClearText();
        isDialoguePlaying = false;

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(true);
        }

        ushort currentStageNumber = GetConfiguredStageNumber();
        if (practiceMode)
        {
            yield return ReturnPracticeToTitle(1.5f);
            yield break;
        }

        if (!debugPreviewMode
            && currentStageNumber == 3
            && !string.IsNullOrWhiteSpace(demoEndingSceneName)
            && Application.CanStreamedLevelBeLoaded(demoEndingSceneName))
        {
            float endingDelaySeconds =
                nextStageLoadDelayFrames / Mathf.Max(1f, stageDefinitionFramesPerSecond);
            if (endingDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(endingDelaySeconds);
            }

            TaikenbanEndingRunState.Prepare(currentScore, currentLife, currentBomb, currentGraze);
            SaveDebugStageSession();

            if (currentPlayer != null)
            {
                currentPlayer.SetControlsEnabled(false);
            }

            yield return LoadDemoEndingWithTransition();
            yield break;
        }

        if (TryResolveNextStage(out ushort nextStageNumber, out string nextStageScene))
        {
            float delaySeconds = nextStageLoadDelayFrames / Mathf.Max(1f, stageDefinitionFramesPerSecond);
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            StageRunState.SaveCheckpoint(
                nextStageNumber,
                currentScore,
                currentGraze,
                currentLife,
                currentBomb,
                currentPower,
                nextLifeUpScore,
                nextLifeUpScoreStep,
                motherArrivalCharge);
            SaveDebugStageSession();

            if (currentPlayer != null)
            {
                currentPlayer.SetControlsEnabled(false);
            }

            yield return LoadNextStageWithTransition(nextStageNumber, nextStageScene);
        }
    }

    private bool TryResolveNextStage(out ushort nextStageNumber, out string nextStageScene)
    {
        ushort currentStageNumber = GetConfiguredStageNumber();
        nextStageNumber = currentStageNumber < ushort.MaxValue
            ? (ushort)(currentStageNumber + 1)
            : (ushort)0;
        nextStageScene = nextStageNumber > 0 ? $"Stage{nextStageNumber:00}" : string.Empty;

        if (!string.IsNullOrEmpty(nextStageScene) && Application.CanStreamedLevelBeLoaded(nextStageScene))
        {
            return true;
        }

        // 従来のInspector指定は、Scene名が連番でないプロジェクト向けの予備経路として残します。
        if (string.IsNullOrWhiteSpace(nextStageSceneName) || !Application.CanStreamedLevelBeLoaded(nextStageSceneName))
        {
            nextStageScene = string.Empty;
            return false;
        }

        nextStageScene = nextStageSceneName;
        if (TryParseStageNumber(nextStageSceneName, out ushort parsedStageNumber))
        {
            nextStageNumber = parsedStageNumber;
        }

        return true;
    }

    private string GetTitleSceneName()
    {
        return string.IsNullOrWhiteSpace(titleSceneName) ? "Title" : titleSceneName;
    }

    private IEnumerator ReturnPracticeToTitle(float delaySeconds)
    {
        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(false);
        }

        if (delaySeconds > 0f)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);
        }

        PracticeRunState.Clear();
        StageRunState.ResetForNewRun();
        DebugStageSessionState.Reset();
        StageSceneTransitionState.Reset();
        Time.timeScale = 1f;
        SceneManager.LoadScene(GetTitleSceneName());
    }

    private ushort GetConfiguredStageNumber()
    {
        if (loadedStageDefinition != null && loadedStageDefinition.stageNumber > 0)
        {
            return loadedStageDefinition.stageNumber;
        }

        if (debugStageDefinition != null && debugStageDefinition.Data != null && debugStageDefinition.Data.stageNumber > 0)
        {
            return debugStageDefinition.Data.stageNumber;
        }

        if (fallbackStageDefinition != null && fallbackStageDefinition.Data != null && fallbackStageDefinition.Data.stageNumber > 0)
        {
            return fallbackStageDefinition.Data.stageNumber;
        }

        if (TryParseStageNumber(stageFileName, out ushort fileStageNumber))
        {
            return fileStageNumber;
        }

        return TryParseStageNumber(SceneManager.GetActiveScene().name, out ushort sceneStageNumber)
            ? sceneStageNumber
            : (ushort)0;
    }

    private static bool TryParseStageNumber(string value, out ushort stageNumber)
    {
        stageNumber = 0;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        int digitEnd = value.Length;
        int extensionSeparator = value.LastIndexOf('.');
        if (extensionSeparator >= 0)
        {
            digitEnd = extensionSeparator;
        }

        int digitStart = digitEnd;
        while (digitStart > 0 && char.IsDigit(value[digitStart - 1]))
        {
            digitStart--;
        }

        return digitStart < digitEnd
            && ushort.TryParse(value.Substring(digitStart, digitEnd - digitStart), out stageNumber)
            && stageNumber > 0;
    }

    private void ShowStageClearText()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayStageClearSe();
        }

        float centerX = playerAreaCollider != null ? playerAreaCollider.bounds.center.x : 0f;
        GameObject clearObject = new GameObject("StageClearText");
        clearObject.transform.position = new Vector3(centerX, 4.5f, -0.5f);

        TextMesh clearText = clearObject.AddComponent<TextMesh>();
        clearText.text = "Stage Clear";
        clearText.anchor = TextAnchor.MiddleCenter;
        clearText.alignment = TextAlignment.Center;
        clearText.characterSize = 0.11f;
        clearText.fontSize = 72;
        clearText.color = Color.white;
        JapaneseFontReference.ApplyDisplayTo(clearText);
        clearText.GetComponent<MeshRenderer>().sortingOrder = 1900;
    }

    private DialogueSequence CreateBossAIntroDialogue()
    {
        if (bossAIntroDialogueAsset != null)
        {
            return bossAIntroDialogueAsset.CreateSequence(playerDialoguePortrait, bossADialoguePortrait);
        }

        DialogueLine[] lines = bossAIntroDialogueLines;
        if (lines == null || lines.Length == 0)
        {
            lines = new[]
            {
                new DialogueLine(DialogueSpeakerSide.Left, "主人公", "テスト"),
                new DialogueLine(DialogueSpeakerSide.Right, "BossA", "テスト")
            };
        }

        return new DialogueSequence(playerDialoguePortrait, bossADialoguePortrait, lines);
    }

    private DialogueSequence CreateBossAFinalIntroDialogue()
    {
        Sprite bossPortrait = GetFinalBossDialoguePortrait();
        if (bossAFinalIntroDialogueAsset != null)
        {
            return bossAFinalIntroDialogueAsset.CreateSequence(playerDialoguePortrait, bossPortrait);
        }

        return new DialogueSequence(playerDialoguePortrait, bossPortrait, bossAFinalIntroDialogueLines);
    }

    private DialogueSequence CreateBossADefeatDialogue()
    {
        Sprite bossPortrait = GetFinalBossDialoguePortrait();
        if (bossADefeatDialogueAsset != null)
        {
            return bossADefeatDialogueAsset.CreateSequence(playerDialoguePortrait, bossPortrait);
        }

        return new DialogueSequence(playerDialoguePortrait, bossPortrait, bossADefeatDialogueLines);
    }

    private Sprite GetFinalBossDialoguePortrait()
    {
        return finalBossDialoguePortrait != null ? finalBossDialoguePortrait : bossADialoguePortrait;
    }

    private DialogueController GetDialogueController()
    {
        if (dialogueController != null)
        {
            return dialogueController;
        }

        dialogueController = FindAnyObjectByType<DialogueController>();

        if (dialogueController == null)
        {
            dialogueController = gameObject.AddComponent<DialogueController>();
        }

        return dialogueController;
    }

    private void ClearNonBossEnemiesAndBullets(BossA activeBoss)
    {
        Enemy[] enemies = FindObjectsByType<Enemy>();
        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || enemy == activeBoss)
            {
                continue;
            }

            Destroy(enemy.gameObject);
        }

        ClearEnemyBullets(includeLasers: true);
        DestroyAllObjectsOfType<PlayerBullet>();
    }

    private void ClearPreviewObjects()
    {
        currentWaveEnemies.Clear();
        DestroyAllObjectsOfType<Enemy>();
        DestroyAllObjectsOfType<EnemyBullet>();
        DestroyAllObjectsOfType<EnemyLaserBullet>();
        DestroyAllObjectsOfType<CurvedEnemyLaser>();
        DestroyAllObjectsOfType<Stage3LaserHazard>();
        DestroyAllObjectsOfType<PlayerBullet>();
        DestroyAllObjectsOfType<ItemBase>();
    }

    private void DestroyAllObjectsOfType<T>() where T : Component
    {
        T[] targets = FindObjectsByType<T>();
        foreach (T target in targets)
        {
            if (target != null)
            {
                Destroy(target.gameObject);
            }
        }
    }
}

public enum StageDebugRunTarget
{
    FullStage,
    RoadWavesOnly,
    SingleWave,
    MidBossOnly,
    BossOnly
}

internal readonly struct DebugStageSessionSettings
{
    public StageDebugRunTarget RunTarget { get; }
    public ushort WaveNumber { get; }
    public bool LoopPreview { get; }
    public bool PlayBossDialogue { get; }
    public bool PlayerEnemyBulletCollision { get; }
    public float TimeScale { get; }

    public DebugStageSessionSettings(
        StageDebugRunTarget runTarget,
        ushort waveNumber,
        bool loopPreview,
        bool playBossDialogue,
        bool playerEnemyBulletCollision,
        float timeScale)
    {
        RunTarget = runTarget;
        WaveNumber = (ushort)Mathf.Max(1, waveNumber);
        LoopPreview = loopPreview;
        PlayBossDialogue = playBossDialogue;
        PlayerEnemyBulletCollision = playerEnemyBulletCollision;
        TimeScale = Mathf.Max(0.1f, timeScale);
    }
}

internal readonly struct DebugStageWindowState
{
    public bool ShowOverlay { get; }
    public bool IsMinimized { get; }
    public Rect WindowRect { get; }

    public DebugStageWindowState(bool showOverlay, bool isMinimized, Rect windowRect)
    {
        ShowOverlay = showOverlay;
        IsMinimized = isMinimized;
        WindowRect = windowRect;
    }
}

internal static class DebugStageSessionState
{
    private static bool isActive;
    private static DebugStageSessionSettings settings;
    private static bool hasWindowState;
    private static DebugStageWindowState windowState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnGameStart()
    {
        Reset();
    }

    public static void Reset()
    {
        isActive = false;
        settings = default;
        hasWindowState = false;
        windowState = default;
    }

    public static void SaveSettings(DebugStageSessionSettings nextSettings)
    {
        settings = nextSettings;
        isActive = true;
    }

    public static bool TryGetSettings(out DebugStageSessionSettings currentSettings)
    {
        currentSettings = settings;
        return isActive;
    }

    public static void SaveWindowState(DebugStageWindowState nextWindowState)
    {
        if (!isActive)
        {
            return;
        }

        windowState = nextWindowState;
        hasWindowState = true;
    }

    public static bool TryGetWindowState(out DebugStageWindowState currentWindowState)
    {
        currentWindowState = windowState;
        return isActive && hasWindowState;
    }
}

internal readonly struct StageRunSnapshot
{
    public int Score { get; }
    public int Graze { get; }
    public int Life { get; }
    public int Bomb { get; }
    public float Power { get; }
    public int NextLifeUpScore { get; }
    public int NextLifeUpScoreStep { get; }
    public int MotherArrivalCharge { get; }

    public StageRunSnapshot(
        int score,
        int graze,
        int life,
        int bomb,
        float power,
        int nextLifeUpScore,
        int nextLifeUpScoreStep,
        int motherArrivalCharge)
    {
        Score = Mathf.Max(0, score);
        Graze = Mathf.Max(0, graze);
        Life = Mathf.Max(0, life);
        Bomb = Mathf.Max(0, bomb);
        Power = Mathf.Clamp(power, 0f, 5f);
        NextLifeUpScore = Mathf.Max(1, nextLifeUpScore);
        NextLifeUpScoreStep = Mathf.Max(1, nextLifeUpScoreStep);
        MotherArrivalCharge = Mathf.Max(0, motherArrivalCharge);
    }
}

internal static class StageRunState
{
    private static bool hasCheckpoint;
    private static ushort checkpointStageNumber;
    private static StageRunSnapshot checkpoint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnGameStart()
    {
        ResetForNewRun();
    }

    public static void ResetForNewRun()
    {
        hasCheckpoint = false;
        checkpointStageNumber = 0;
        checkpoint = default;
    }

    public static void SaveCheckpoint(
        ushort stageNumber,
        int score,
        int graze,
        int life,
        int bomb,
        float power,
        int nextLifeUpScore,
        int nextLifeUpScoreStep,
        int motherArrivalCharge)
    {
        if (stageNumber == 0)
        {
            return;
        }

        checkpointStageNumber = stageNumber;
        checkpoint = new StageRunSnapshot(
            score,
            graze,
            life,
            bomb,
            power,
            nextLifeUpScore,
            nextLifeUpScoreStep,
            motherArrivalCharge);
        hasCheckpoint = true;
    }

    public static bool TryGetCheckpoint(ushort stageNumber, out StageRunSnapshot snapshot)
    {
        if (hasCheckpoint && checkpointStageNumber == stageNumber)
        {
            snapshot = checkpoint;
            return true;
        }

        snapshot = default;
        return false;
    }
}

internal static class StageSceneTransitionState
{
    private static bool hasPendingFadeIn;
    private static ushort destinationStageNumber;
    private static int fadeInFrames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnGameStart()
    {
        Reset();
    }

    public static void Reset()
    {
        hasPendingFadeIn = false;
        destinationStageNumber = 0;
        fadeInFrames = 0;
    }

    public static void Prepare(ushort stageNumber, int frames)
    {
        if (stageNumber == 0)
        {
            Reset();
            return;
        }

        destinationStageNumber = stageNumber;
        fadeInFrames = Mathf.Max(1, frames);
        hasPendingFadeIn = true;
    }

    public static bool TryConsume(ushort stageNumber, out int frames)
    {
        if (!hasPendingFadeIn || stageNumber == 0 || stageNumber != destinationStageNumber)
        {
            frames = 0;
            return false;
        }

        frames = fadeInFrames;
        Reset();
        return true;
    }
}
