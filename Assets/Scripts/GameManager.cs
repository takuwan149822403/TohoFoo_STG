using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // ゲーム開始時に生成するPlayerのプレハブです。
    [SerializeField] private Player playerPrefab;

    // Playerの開始Y座標です。X座標は仕様どおり-4で固定しています。
    [SerializeField] private float playerStartY = -2.5f;

    // Playerが移動できる矩形範囲です。Scene上のPlayArea/PlayerAreaのBoxCollider2Dを設定します。
    [SerializeField] private Collider2D playerAreaCollider;

    // Playerの初期Lifeです。Inspectorから変更できます。
    [SerializeField] private int initialLife = 3;

    // Playerの初期Bomb数です。Inspectorから変更できます。
    [SerializeField] private int initialBomb = 1;

    // 最初の1UPに必要なScoreです。
    [SerializeField] private int firstLifeUpScore = 15000;

    // 1UPに必要な追加Scoreが前回の何倍になるかです。
    [SerializeField] private float lifeUpScoreStepMultiplier = 1.5f;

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

    // 定期的に生成するEnemyAプレハブです。
    [SerializeField] private EnemyA enemyAPrefab;

    // 定期的に生成するEnemyBプレハブです。
    [SerializeField] private EnemyB enemyBPrefab;

    // 定期的に生成するEnemyCプレハブです。
    [SerializeField] private EnemyC enemyCPrefab;

    // StageDefinitionのWave指定で出現する中ボスです。
    [SerializeField] private BossA bossAPrefab;
    [SerializeField] private BossA bossBPrefab;

    // Boss出現中にPlayerArea外へ表示するHPバーです。
    [SerializeField] private BossHealthBar bossHealthBar;

    // 会話イベントを表示する担当です。未設定なら実行時にGameManagerへ追加します。
    [SerializeField] private DialogueController dialogueController;

    // 中ボス会話で左側に表示する主人公立ち絵です。
    [SerializeField] private Sprite playerDialoguePortrait;
    [SerializeField] private Sprite player2DialoguePortrait;

    // 中ボス会話で右側に表示するBossA立ち絵です。
    [SerializeField] private Sprite bossADialoguePortrait;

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
    [SerializeField] private AudioClip stage01NormalBgm;
    [SerializeField] private AudioClip stage01BossBgm;
    [SerializeField] private AudioClip stage02NormalBgm;
    [SerializeField] private AudioClip stage02BossBgm;
    [Header("Stage Progression")]
    [SerializeField] private string nextStageSceneName = "";
    [SerializeField, Min(0)] private int nextStageLoadDelayFrames = 240;

    [Header("Debug Preview")]
    [SerializeField] private bool debugPreviewMode;
    [SerializeField] private StageDefinitionAsset debugStageDefinition;
    [SerializeField] private StageDebugRunTarget debugRunTarget = StageDebugRunTarget.FullStage;
    [SerializeField] private ushort debugWaveNumber = 1;
    [SerializeField] private bool debugSkipBossDialogue = true;
    [SerializeField] private bool debugLoopPreview;
    [SerializeField] private float debugTimeScale = 1f;
    [SerializeField] private bool debugPlayerEnemyBulletCollision;

    // Playerの開始X座標です。画面左側から開始するため固定値にしています。
    private const float PlayerStartX = -4f;

    // 明滅の切り替え間隔です。値を大きくするとゆっくり点滅します。
    private const float PlayerBlinkInterval = 0.12f;

    private Player currentPlayer;
    // UIに表示する現在値です。Life/Score/Power/Bombの変更時は各Updateメソッドで表示も更新します。
    private int currentLife;
    private int currentScore;
    private int currentBomb;
    private int playerEnemyBulletHitCount;
    private int bombUseCount;
    private float currentPower;
    private int nextLifeUpScore;
    private int nextLifeUpScoreStep;
    // Boss戦中かどうかを管理します。
    private bool isBossActive;
    private bool activeBossIsFinalBoss;
    private bool isDialoguePlaying;
    private GameObject stageTitleObject;
    private StageDefinition loadedStageDefinition;
    private readonly List<Enemy> currentWaveEnemies = new List<Enemy>();
    private Coroutine stageRoutine;
    private StagePauseMenu stagePauseMenu;

    public bool DebugPreviewMode => debugPreviewMode;
    public StageDebugRunTarget DebugRunTarget => debugRunTarget;
    public ushort DebugWaveNumber => debugWaveNumber;
    public StageDefinitionAsset DebugStageDefinition => debugStageDefinition;
    public bool DebugPlayerEnemyBulletCollision => debugPlayerEnemyBulletCollision;
    public bool CanPlayerBeHitByEnemyBullet => !debugPreviewMode || debugPlayerEnemyBulletCollision;
    public int PlayerEnemyBulletHitCount => playerEnemyBulletHitCount;
    public int BombUseCount => bombUseCount;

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

        // ゲーム開始時にLifeとScoreを初期化し、UIへ反映します。
        currentLife = initialLife;
        currentScore = 0;
        currentBomb = initialBomb;
        currentPower = 0f;
        playerEnemyBulletHitCount = 0;
        bombUseCount = 0;
        nextLifeUpScore = Mathf.Max(1, firstLifeUpScore);
        nextLifeUpScoreStep = nextLifeUpScore;
        UpdateGameUi();
        ApplyCompactHudLayout();

        // シーン開始時にPlayerを生成します。
        SpawnPlayer();

        if (debugPreviewMode)
        {
            if (debugStageDefinition != null && debugStageDefinition.Data != null)
            {
                ApplyStagePresentation(debugStageDefinition.Data.stageNumber);
            }

            stageRoutine = StartCoroutine(RunDebugPreview());
            return;
        }

        if (useExternalStageFile)
        {
            stageRoutine = StartCoroutine(LoadStageDefinitionAndRun());
        }
        else
        {
            // Player生成後、Enemyの定期生成を始めます。
            stageRoutine = StartCoroutine(SpawnEnemyLoop());
        }
    }

    public void ConfigureDebugPreview(StageDefinitionAsset stageDefinition, StageDebugRunTarget runTarget, ushort waveNumber, bool loopPreview)
    {
        debugPreviewMode = true;
        debugStageDefinition = stageDefinition;
        debugRunTarget = runTarget;
        debugWaveNumber = (ushort)Mathf.Max(1, waveNumber);
        debugLoopPreview = loopPreview;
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
        stageRoutine = StartCoroutine(RunDebugPreview());
    }

    public void SetDebugRunTarget(StageDebugRunTarget runTarget)
    {
        debugRunTarget = runTarget;
    }

    public void SetDebugWaveNumber(ushort waveNumber)
    {
        debugWaveNumber = (ushort)Mathf.Max(1, waveNumber);
    }

    public void SetDebugPlayerEnemyBulletCollision(bool enabled)
    {
        debugPlayerEnemyBulletCollision = enabled;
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

        // 被弾した瞬間に通常の敵弾を全消去します。EnemyLaserBulletは別型なので残ります。
        ClearEnemyBullets(includeLasers: false);

        // Playerが敵弾に当たったらPlayerを消滅させ、Lifeを1減らします。
        playerEnemyBulletHitCount++;
        currentPower = Mathf.Max(0f, currentPower - 0.5f);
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

        stagePauseMenu.ShowGameOver();
    }

    private IEnumerator RespawnPlayer()
    {
        yield return new WaitForSeconds(playerRespawnDelay);
        SpawnPlayer();
        SpawnRespawnPowerItems();
    }

    private void SpawnRespawnPowerItems()
    {
        if (powerItemPrefab == null || currentPlayer == null)
        {
            return;
        }

        Vector3 centerPosition = currentPlayer.transform.position + Vector3.up * 0.25f;
        const int itemCount = 10;
        const float fanRadius = 1.2f;
        const float startAngle = 15f;
        const float endAngle = 165f;
        for (int i = 0; i < itemCount; i++)
        {
            float rate = i / (float)(itemCount - 1);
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
            yield return new WaitForSeconds(enemySpawnInterval);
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
            Debug.LogWarning($"外部ステージファイルを読めませんでした。従来のランダム敵生成に戻します。{loadError}");
            StartCoroutine(SpawnEnemyLoop());
            yield break;
        }

        MergeStagePresentationSettingsFromFallback(loadedStageDefinition);
        ApplyStagePresentation(loadedStageDefinition.stageNumber);
        yield return RunStageDefinition(loadedStageDefinition);
    }

    private void ApplyStagePresentation(ushort stageNumber)
    {
        bool useStage02 = stageNumber == 2;
        Texture2D background = useStage02 ? stage02BackgroundTexture : stage01BackgroundTexture;
        AudioClip normalBgm = useStage02 ? stage02NormalBgm : stage01NormalBgm;
        AudioClip bossBgm = useStage02 ? stage02BossBgm : stage01BossBgm;

        StageBackgroundScroller backgroundScroller = FindAnyObjectByType<StageBackgroundScroller>();
        if (backgroundScroller != null)
        {
            backgroundScroller.SetBackgroundTexture(background);
        }

        AudioManager audioManager = AudioManager.Instance != null
            ? AudioManager.Instance
            : FindAnyObjectByType<AudioManager>();
        if (audioManager != null)
        {
            audioManager.SetStageBgmClips(normalBgm, bossBgm, playNormalBgm: true);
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

                SpawnStageMidBoss(stage.midBoss, playIntroDialogue: !debugPreviewMode || !debugSkipBossDialogue);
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
            yield return WaitForPlayerBeforeBoss();
            if (currentLife <= 0)
            {
                yield break;
            }

            SpawnStageBoss(stage.boss, playIntroDialogue: !debugPreviewMode || !debugSkipBossDialogue);
            while (isBossActive || isDialoguePlaying)
            {
                yield return null;
            }
        }
    }

    private IEnumerator RunStageDefinitionPreview(StageDefinition stage)
    {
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

                SpawnStageMidBoss(stage.midBoss, playIntroDialogue: !debugSkipBossDialogue);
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

                SpawnStageBoss(stage.boss, playIntroDialogue: !debugSkipBossDialogue);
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
            string stageTitle = loadedStageDefinition.stageNumber == 2
                ? "Stage2\n蒼穹映す紅葉の湖"
                : "Stage1\n紅葉舞う冥府の森";
            StartCoroutine(ShowStageTitle(stageTitle, 240));
        }

        if (wave.enemies != null)
        {
            foreach (StageEnemyDefinition enemyDefinition in wave.enemies)
            {
                yield return WaitStageFrames(enemyDefinition.spawnIntervalFrames);
                SpawnStageEnemy(enemyDefinition);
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

        Font japaneseFont = Font.CreateDynamicFontFromOSFont("Noto Sans CJK JP", titleText.fontSize);
        if (japaneseFont == null)
        {
            japaneseFont = Font.CreateDynamicFontFromOSFont("Droid Sans Fallback", titleText.fontSize);
        }

        if (japaneseFont != null)
        {
            titleText.font = japaneseFont;
            titleText.GetComponent<MeshRenderer>().sharedMaterial = japaneseFont.material;
        }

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

    private void SpawnStageEnemy(StageEnemyDefinition enemyDefinition)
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

        EnemyBullet bulletPrefab = GetEnemyBulletPrefabById(enemyDefinition.bulletPrefabId);
        Vector3 spawnPosition = new Vector3(enemyDefinition.spawnX, enemyDefinition.spawnY, 0f);
        Enemy enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        enemy.Initialize(currentPlayer, bulletPrefab, powerItemPrefab, this, playerAreaCollider);
        enemy.ConfigureStageDefinition(enemyDefinition);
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
        ShowBossHealthBar(boss);
        isBossActive = true;
        activeBossIsFinalBoss = true;
        if (playIntroDialogue)
        {
            StartCoroutine(PlayBossAIntroDialogue(boss, CreateBossAFinalIntroDialogue()));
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
        if (bossId == 2 && bossBPrefab != null)
        {
            return bossBPrefab;
        }

        return bossAPrefab;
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
                return null;
        }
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

    public void AddScore(int score)
    {
        // Enemy撃破などでスコアを加算し、UIへ反映します。
        currentScore += score;
        ApplyScoreLifeUps();
        UpdateScoreText();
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
        }
    }

    public void OnEnemyDefeated(Enemy enemy)
    {
        if (enemy is BossA)
        {
            if (activeBossIsFinalBoss && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBossDefeatSe();
            }

            // Boss撃破後はBoss戦状態を解除します。出現タイミングはStageDefinitionのWaveで管理します。
            isBossActive = false;
            HideBossHealthBar();
            if (activeBossIsFinalBoss && (!debugPreviewMode || !debugSkipBossDialogue))
            {
                isDialoguePlaying = true;
                StartCoroutine(PlayBossADefeatDialogue());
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
            // 10個ドロップの先頭7個をPower、残り3個をScoreにします。
            if (dropIndex < 7)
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
        int totalCount = 20;
        int powerCount = Random.Range(0, totalCount + 1);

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

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(0.1f, 0.9f);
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
        if ((bullets.Length > 0 || lasers.Length > 0) && AudioManager.Instance != null)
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
    }

    public void AddPower(float power)
    {
        // Powerは0から5の範囲に制限し、Playerのショット強化とUIへ反映します。
        int previousPowerLevel = Mathf.FloorToInt(currentPower);
        currentPower = Mathf.Clamp(currentPower + power, 0f, 5f);

        if (Mathf.FloorToInt(currentPower) > previousPowerLevel && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPowerLevelUpSe();
        }

        if (currentPlayer != null)
        {
            currentPlayer.SetPower(currentPower);
        }

        UpdatePowerText();
    }

    public void SetPowerMaxForDebug()
    {
        currentPower = 5f;

        if (currentPlayer != null)
        {
            currentPlayer.SetPower(currentPower);
        }

        UpdatePowerText();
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
    }

    private void ApplyCompactHudLayout()
    {
        if (!useCompactHudLayout)
        {
            return;
        }

        ConfigureHudText(scoreText, -16f, -14f);
        ConfigureHudText(lifeText, -16f, -40f);
        ConfigureHudText(powerText, -16f, -66f);
        ConfigureHudText(bombText, -16f, -92f);
    }

    private void ConfigureHudText(TextMeshProUGUI text, float x, float y)
    {
        if (text == null)
        {
            return;
        }

        text.fontSize = compactHudFontSize;
        text.enableAutoSizing = false;
        text.alignment = TextAlignmentOptions.Right;

        RectTransform rectTransform = text.rectTransform;
        rectTransform.anchorMin = Vector2.one;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = Vector2.one;
        rectTransform.anchoredPosition = new Vector2(x, y);
        rectTransform.sizeDelta = new Vector2(250f, 24f);
    }

    private void UpdateScoreText()
    {
        if (scoreText == null)
        {
            return;
        }

        scoreText.text = $"Score : {currentScore}";
    }

    private void UpdateLifeText()
    {
        if (lifeText == null)
        {
            return;
        }

        lifeText.text = $"Life : {currentLife}";
    }

    private void UpdatePowerText()
    {
        if (powerText == null)
        {
            return;
        }

        powerText.text = $"Power : {currentPower:F1}";
    }

    private void UpdateBombText()
    {
        if (bombText == null)
        {
            return;
        }

        bombText.text = $"Bomb : {currentBomb}";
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
        if (controller != null)
        {
            int lastLineIndex = sequence != null && sequence.lines != null ? sequence.lines.Length - 1 : -1;
            yield return controller.Play(sequence, lineIndex =>
            {
                if (boss != null && boss.IsFinalBoss && lineIndex == lastLineIndex && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayBossBgm();
                }
            });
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

    private IEnumerator PlayBossADefeatDialogue()
    {
        ClearNonBossEnemiesAndBullets(null);

        if (currentPlayer != null)
        {
            currentPlayer.SetControlsEnabled(false);
        }

        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        DialogueController controller = GetDialogueController();
        if (controller != null)
        {
            yield return controller.Play(CreateBossADefeatDialogue());
        }

        Time.timeScale = previousTimeScale;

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

        if (!string.IsNullOrWhiteSpace(nextStageSceneName))
        {
            float delaySeconds = nextStageLoadDelayFrames / Mathf.Max(1f, stageDefinitionFramesPerSecond);
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            SceneManager.LoadScene(nextStageSceneName);
        }
    }

    private void ShowStageClearText()
    {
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
        if (bossAFinalIntroDialogueAsset != null)
        {
            return bossAFinalIntroDialogueAsset.CreateSequence(playerDialoguePortrait, bossADialoguePortrait);
        }

        return new DialogueSequence(playerDialoguePortrait, bossADialoguePortrait, bossAFinalIntroDialogueLines);
    }

    private DialogueSequence CreateBossADefeatDialogue()
    {
        if (bossADefeatDialogueAsset != null)
        {
            return bossADefeatDialogueAsset.CreateSequence(playerDialoguePortrait, bossADialoguePortrait);
        }

        return new DialogueSequence(playerDialoguePortrait, bossADialoguePortrait, bossADefeatDialogueLines);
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
