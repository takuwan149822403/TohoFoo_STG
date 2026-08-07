using UnityEngine;

public class BossA : Enemy
{
    private enum Stage3LaserPalette
    {
        Violet,
        Rekka,
        Radar,
        Chemistry,
        Spark
    }

    private const int EagleCurveSampleCount = 64;
    private const int PhaseTransitionFrames = 120;
    // 正五角形の左下→右上→左上→右下→中央上を交互に落とし、左右の切り返しを作ります。
    private static readonly int[] EagleDropFormationOrder = { 2, 4, 1, 3, 0 };
    // 等間隔にはせず、短・長・短・長のリズムで発進させます（ID12の基本待機時間へ加算）。
    private static readonly float[] EagleDropDelayOffsets = { 0f, 0.38f, 0.95f, 1.29f, 1.9f };

    // BossAの名前です。UI表示時の参照ように設定。
    [SerializeField] private string bossName = "BossA";

    public string BossName => bossName;

    protected override bool DestroyImmediatelyOnDefeat => usesFinalBossDefinition;
    [Header("Movement")]
    // BossをPlayerArea上端から少し下げて配置するための余白です。
    [SerializeField] private float topAreaYOffset = 0.9f;
    // 戦闘中に横移動するときの速度です。
    [SerializeField] private float horizontalMoveSpeed = 2.2f;
    // Move ID3の小ムーブだけを落ち着いた速度にする倍率です。
    [SerializeField, Range(0.1f, 1f)] private float smallMoveSpeedMultiplier = 0.45f;
    // 目的地にこの距離まで近づいたら次の移動先を選びます。
    [SerializeField] private float targetReachDistance = 0.15f;

    [Header("Intro")]
    // 登場演出にかける秒数です。
    [SerializeField] private float introDuration = 1.4f;
    // 登場開始時に、最終位置よりどれだけ上から入ってくるかを決めます。
    [SerializeField] private float introStartYOffset = 1.3f;
    // 登場中に少し大きく見せる拡大率です。
    [SerializeField] private float introScalePulse = 0.18f;
    [SerializeField] private int midBossEscapeFrames = 90;
    [SerializeField] private Vector2 midBossEscapeOffset = new Vector2(0.8f, 0.8f);

    [Header("Bullets")]
    // 通常弾の速度と寿命です。各フェーズの弾幕で共通利用します。
    [SerializeField] private float smallBulletSpeed = 3.8f;
    [SerializeField] private float smallBulletLifeTime = 6f;
    // スペルカードで使う黒鳥の羽弾です。通常の丸弾とはPrefabを分けて管理します。
    [SerializeField] private EnemyBullet featherBulletPrefab;
    // Stage2の「鳶が鷹を生む」で変化前後に使う弾です。
    [SerializeField] private EnemyBullet smallBulletPrefab;
    [SerializeField] private EnemyBullet largeBulletPrefab;
    // 第3フェーズで使うレーザー弾プレハブです。
    [SerializeField] private EnemyLaserBullet laserBulletPrefab;
    // ID12の左右を区切る、固定軌道の太いへにょりレーザーです。
    [SerializeField] private CurvedEnemyLaser curvedLaserPrefab;
    // Stage3中ボス「パイルドストーン」の設置物です。弾源としてのみ使い、石自体は自機へ突進しません。
    [SerializeField] private EnemyBullet stoneBulletPrefab;
    // Stage3 BossCの索敵蝙蝠端末です。BossC以外のPrefabでは未設定のままで構いません。
    [SerializeField] private Stage3BatFamiliar scoutingFamiliarPrefab;
    [SerializeField, Range(2, 6)] private int scoutingFamiliarCount = 4;
    // レーザー弾の速度と寿命です。
    [SerializeField] private float laserSpeed = 4.5f;
    [SerializeField] private float laserLifeTime = 4f;

    [Header("Phase 1")]
    // 体力が多い間に撃つ円形弾幕の間隔と弾数です。
    [SerializeField] private float phaseOneRingInterval = 0.65f;
    [SerializeField] private int phaseOneRingWayCount = 18;

    [Header("Phase 2")]
    // 体力が減った後に撃つ回転弾幕の間隔と対数です。
    [SerializeField] private float phaseTwoSpiralInterval = 0.12f;
    [SerializeField] private int phaseTwoSpiralPairCount = 2;

    [Header("Phase 3")]
    // 瀕死時に撃つレーザーと花形弾幕の間隔です。
    [SerializeField] private float phaseThreeLaserInterval = 1.8f;
    [SerializeField] private float phaseThreeFlowerInterval = 0.45f;

    [Header("Visual")]
    // BossAのフィールド用ドット絵を移動方向に合わせて切り替える担当です。
    [SerializeField] private DirectionalSpriteAnimator spriteAnimator;
    // 右下のスペル名表示です。HD比率でも情報欄からはみ出さない大きさにします。
    [SerializeField, Range(0.02f, 0.08f)] private float spellStatusNameCharacterSize = 0.05f;
    [SerializeField, Range(0.2f, 0.5f)] private float spellStatusNameMaxWidthRatio = 0.36f;
    // 右上HUD直下へ縦並びに収めるための高さです。
    [SerializeField] private float spellStatusYOffset = 0.05f;

    // 移動、射撃タイマー、登場演出の現在状態です。
    private Vector3 moveTargetPosition;
    private float nextRingTime;
    private float nextSpiralTime;
    private float nextLaserTime;
    private float nextFlowerTime;
    private float rotatingAngle;
    private int currentPhase;
    private bool isIntroPlaying;
    private float introStartTime;
    private Vector3 introStartPosition;
    private Vector3 introEndPosition;
    private Vector3 defaultScale;
    private bool isBattlePaused;
    private MidBossDefinition stageMidBossDefinition;
    private bool usesFinalBossDefinition;
    private int totalHpGaugeCount = 1;
    private int currentHpGaugeNumber = 1;
    private MidBossBulletPatternDefinition activeStagePattern;
    private MidBossBulletPatternDefinition activeSpellCardPattern;
    private float nextStagePatternFireTime;
    private float nextStageLaserTime;
    private CurvedEnemyLaser leftEagleBoundaryLaser;
    private CurvedEnemyLaser rightEagleBoundaryLaser;
    private float externalRotatingAngle;
    private float spellCardEndTime;
    private int lastSpellTimerWarningSecond = -1;
    private int spellStartHitCount;
    private int spellStartBombUseCount;
    private TextMesh spellTimerText;
    private TextMesh spellBonusText;
    private TextMesh spellNameText;
    private GameObject spellStatusRoot;
    private Coroutine activeBulletPatternCoroutine;
    private Coroutine stage3RadarAimedShotCoroutine;
    private Coroutine stage3FrontSparkCoroutine;
    private int activeBulletDesignPatternId = -1;
    private EnemyBullet activePrimaryBulletPrefab;
    private EnemyBullet activeSecondaryBulletPrefab;
    private EnemyBullet activeLargeBulletPrefab;
    private readonly System.Collections.Generic.List<EnemyBullet> stage3StoneSources =
        new System.Collections.Generic.List<EnemyBullet>();
    private readonly System.Collections.Generic.List<Stage3BatFamiliar> stage3Familiars =
        new System.Collections.Generic.List<Stage3BatFamiliar>();
    private int configuredBossId;
    private int stage3VolleyIndex;
    private int stage3RadarWaveIndex;
    private int stage3WinderShotIndex;
    private float nextStage3DifficultyPressureTime;
    private float nextStage3FrontSparkTime;
    private bool stage3PatternMovementOverride;
    private bool stage3FrontSparkMovementLock;
    private bool isPhaseTransitionActive;
    private Coroutine phaseTransitionRoutine;
    private bool hasStartedDefeat;

    public bool IsIntroPlaying => isIntroPlaying;
    public bool IsSpellCardActive => activeSpellCardPattern != null;
    public bool HasSpellCard => GetSpellCardStartHealthRate() > 0f;
    public float SpellCardStartHealthRate => GetSpellCardStartHealthRate();
    public int TotalHpGaugeCount => totalHpGaugeCount;
    public int CurrentHpGaugeNumber => currentHpGaugeNumber;
    public int RemainingExtraHpGaugeCount => Mathf.Max(0, totalHpGaugeCount - currentHpGaugeNumber);
    public bool IsFinalBoss => usesFinalBossDefinition;

    public override Vector3 GetSpawnPosition(Bounds playerAreaBounds)
    {
        // Bossはランダム位置ではなく、PlayerArea上部の中央に出現させます。
        float spawnY = playerAreaBounds.max.y - topAreaYOffset;
        return new Vector3(playerAreaBounds.center.x, spawnY, 0f);
    }

    protected override void OnInitialized()
    {
        // 生成された位置を最終位置として覚え、そこへ上から降りてくる登場演出を作ります。
        CacheSpriteAnimator();
        defaultScale = transform.localScale;
        introEndPosition = transform.position;
        introStartPosition = introEndPosition + Vector3.up * introStartYOffset;
        introStartTime = Time.time;
        isIntroPlaying = introDuration > 0f;

        if (isIntroPlaying)
        {
            transform.position = introStartPosition;
            transform.localScale = defaultScale * (1f + introScalePulse);
        }
        else
        {
            BeginBattle();
        }
    }

    protected override void Update()
    {
        if (isIntroPlaying)
        {
            UpdateIntro();
            return;
        }

        if (isBattlePaused)
        {
            SetAnimationDirection(Vector2.zero);
            return;
        }

        if (isPhaseTransitionActive)
        {
            SetAnimationDirection(Vector2.zero);
            return;
        }

        base.Update();
        if (stageMidBossDefinition != null && stageMidBossDefinition.bulletPatterns != null && stageMidBossDefinition.bulletPatterns.Count > 0)
        {
            FireByStageDefinition();
        }
        else
        {
            FireByHealthPhase();
        }
    }

    public void ConfigureStageMidBoss(MidBossDefinition midBossDefinition)
    {
        stageMidBossDefinition = midBossDefinition;
        usesFinalBossDefinition = false;
        totalHpGaugeCount = 1;
        currentHpGaugeNumber = 1;
        if (midBossDefinition != null)
        {
            SetHealthFromStage(midBossDefinition.hp);
            ConfigureStage3BossIdentity(midBossDefinition.bossId);
        }
    }

    public void ConfigureStageBoss(BossDefinition bossDefinition)
    {
        stageMidBossDefinition = bossDefinition;
        usesFinalBossDefinition = true;
        totalHpGaugeCount = Mathf.Max(1, bossDefinition != null ? bossDefinition.hpGaugeCount : 1);
        currentHpGaugeNumber = 1;
        if (bossDefinition != null)
        {
            SetHealthFromStage(bossDefinition.hp);
            ConfigureStage3BossIdentity(bossDefinition.bossId);
        }
    }

    public void SetBattlePaused(bool paused)
    {
        isBattlePaused = paused;

        if (isBattlePaused)
        {
            SetAnimationDirection(Vector2.zero);
        }
        else
        {
            ResetPhaseTimers();
        }
    }

    public void ConfigureBossBulletDesign(
        int patternId,
        ushort primaryPrefabId,
        ushort secondaryPrefabId,
        ushort largePrefabId = 0)
    {
        if (activeBulletDesignPatternId == patternId)
        {
            return;
        }

        activeBulletDesignPatternId = patternId;
        activePrimaryBulletPrefab = GameManager != null
            ? GameManager.ResolveEnemyBulletPrefab(primaryPrefabId)
            : null;
        activeSecondaryBulletPrefab = GameManager != null
            ? GameManager.ResolveEnemyBulletPrefab(secondaryPrefabId)
            : null;
        activeLargeBulletPrefab = GameManager != null
            ? GameManager.ResolveEnemyBulletPrefab(largePrefabId)
            : null;
    }

    private void ConfigureStage3BossIdentity(int bossId)
    {
        configuredBossId = bossId;
        if (configuredBossId != 3)
        {
            return;
        }

        EnsureScoutingFamiliars();
    }

    private void EnsureScoutingFamiliars()
    {
        stage3Familiars.RemoveAll(familiar => familiar == null);
        if (scoutingFamiliarPrefab == null || stage3Familiars.Count > 0)
        {
            return;
        }

        int familiarCount = Mathf.Clamp(scoutingFamiliarCount, 2, 6);
        for (int i = 0; i < familiarCount; i++)
        {
            Stage3BatFamiliar familiar = Instantiate(scoutingFamiliarPrefab, transform);
            familiar.name = $"ScoutingBatTerminal_{i + 1}";
            familiar.Configure(this, i, familiarCount);
            stage3Familiars.Add(familiar);
        }
    }

    private System.Collections.Generic.List<Vector3> GetStage3FamiliarShotOrigins(float deploySeconds)
    {
        EnsureScoutingFamiliars();
        System.Collections.Generic.List<Vector3> origins = new System.Collections.Generic.List<Vector3>();
        foreach (Stage3BatFamiliar familiar in stage3Familiars)
        {
            if (familiar == null)
            {
                continue;
            }

            familiar.Deploy(deploySeconds);
            origins.Add(familiar.ShotOrigin);
        }

        if (origins.Count == 0)
        {
            origins.Add(transform.position);
        }

        return origins;
    }

    protected override void MoveEnemy()
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        if (stage3PatternMovementOverride || stage3FrontSparkMovementLock)
        {
            SetAnimationDirection(Vector2.zero);
            return;
        }

        Vector3 previousPosition = transform.position;
        float moveSpeedMultiplier = activeStagePattern != null && activeStagePattern.movePatternId == 3
            ? smallMoveSpeedMultiplier
            : 1f;
        transform.position = Vector3.MoveTowards(transform.position, moveTargetPosition, horizontalMoveSpeed * moveSpeedMultiplier * Time.deltaTime);
        SetAnimationDirection(transform.position - previousPosition);

        if (Vector3.Distance(transform.position, moveTargetPosition) <= targetReachDistance)
        {
            PickNextMoveTarget();
        }
    }

    protected override bool ShouldDestroyOutsidePlayerArea()
    {
        return false;
    }

    private void UpdateIntro()
    {
        float rate = Mathf.Clamp01((Time.time - introStartTime) / introDuration);
        float easedRate = rate * rate * (3f - 2f * rate);
        float scalePulse = 1f + Mathf.Sin(rate * Mathf.PI) * introScalePulse;

        transform.position = Vector3.Lerp(introStartPosition, introEndPosition, easedRate);
        transform.localScale = defaultScale * scalePulse;

        if (rate < 1f)
        {
            return;
        }

        transform.position = introEndPosition;
        transform.localScale = defaultScale;
        isIntroPlaying = false;
        BeginBattle();
    }

    private void BeginBattle()
    {
        PickNextMoveTarget();
        ResetPhaseTimers();
    }

    private void CacheSpriteAnimator()
    {
        if (spriteAnimator != null)
        {
            return;
        }

        spriteAnimator = GetComponentInChildren<DirectionalSpriteAnimator>();
    }

    private void SetAnimationDirection(Vector2 direction)
    {
        if (spriteAnimator != null)
        {
            // 固定位置へ到着した後も最後の横向きが残らないよう、
            // BossAの停止中は正面（下向き）アニメーションへ戻します。
            Vector2 animationDirection = direction.sqrMagnitude > 0.0001f
                ? direction
                : Vector2.down;
            spriteAnimator.SetMoveDirection(animationDirection);
        }
    }

    private void FireByHealthPhase()
    {
        // 体力割合から現在フェーズを決め、フェーズ変更時だけタイマー調整を行います。
        int nextPhase = GetHealthPhase();

        if (currentPhase != nextPhase)
        {
            OnPhaseChanged(nextPhase);
        }

        if (currentPhase == 1)
        {
            FirePhaseOne();
        }
        else if (currentPhase == 2)
        {
            FirePhaseTwo();
        }
        else
        {
            FirePhaseThree();
        }
    }

    private int GetHealthPhase()
    {
        if (HealthRate > 0.66f)
        {
            return 1;
        }

        if (HealthRate > 0.33f)
        {
            return 2;
        }

        return 3;
    }

    private void OnPhaseChanged(int nextPhase)
    {
        currentPhase = nextPhase;

        if (currentPhase == 3)
        {
            nextLaserTime = Time.time;
            nextFlowerTime = Time.time;
        }
    }

    private void FirePhaseOne()
    {
        if (Time.time < nextRingTime)
        {
            return;
        }

        // 第1フェーズは回転する円形弾幕に、Player狙いの扇弾を混ぜます。
        FireRotatingRing(phaseOneRingWayCount, rotatingAngle, smallBulletSpeed);
        FireAimedFan(3, 12f, smallBulletSpeed + 1.1f);
        PlayEnemyBulletSound();
        rotatingAngle += 11f;
        nextRingTime = Time.time + phaseOneRingInterval;
    }

    private void FirePhaseTwo()
    {
        if (Time.time < nextSpiralTime)
        {
            return;
        }

        // 第2フェーズは反対方向にも弾を出し、回転角を少しずつ進めて螺旋にします。
        for (int i = 0; i < phaseTwoSpiralPairCount; i++)
        {
            float angle = rotatingAngle + i * (360f / phaseTwoSpiralPairCount);
            SpawnBossBullet(transform.position, AngleToDirection(angle), smallBulletSpeed + 0.8f, smallBulletLifeTime, false);
            SpawnBossBullet(transform.position, AngleToDirection(angle + 180f), smallBulletSpeed + 0.8f, smallBulletLifeTime, true);
        }

        rotatingAngle += 18f;
        PlayEnemyBulletSound();
        nextSpiralTime = Time.time + phaseTwoSpiralInterval;
    }

    private void FirePhaseThree()
    {
        // 第3フェーズは通常弾幕とレーザーを別タイマーで管理します。
        if (Time.time >= nextFlowerTime)
        {
            FireRotatingRing(24, -rotatingAngle, smallBulletSpeed + 0.6f);
            FireAimedFan(5, 20f, smallBulletSpeed + 1.6f);
            PlayEnemyBulletSound();
            rotatingAngle += 17f;
            nextFlowerTime = Time.time + phaseThreeFlowerInterval;
        }

        if (Time.time >= nextLaserTime)
        {
            FireLaserCurtain();
            nextLaserTime = Time.time + phaseThreeLaserInterval;
        }
    }

    private void FireRotatingRing(int wayCount, float angleOffset, float speed)
    {
        // 360度をwayCountで割り、全方向へ均等に弾を配置します。
        float angleStep = 360f / wayCount;

        for (int i = 0; i < wayCount; i++)
        {
            Vector2 direction = AngleToDirection(angleOffset + angleStep * i);
            SpawnBossBullet(transform.position, direction, speed, smallBulletLifeTime, i % 2 != 0);
        }
    }

    private void FireAimedFan(int wayCount, float angleStep, float speed)
    {
        if (!HasTargetPlayer())
        {
            return;
        }

        // Player方向を中心角にして、左右へ少し広げた扇状の弾を撃ちます。
        Vector2 baseDirection = TargetPlayer.AimTargetPosition - transform.position;
        float baseAngle = DirectionToAngle(baseDirection);
        float startAngle = baseAngle - angleStep * (wayCount - 1) * 0.5f;

        for (int i = 0; i < wayCount; i++)
        {
            SpawnBossBullet(transform.position, AngleToDirection(startAngle + angleStep * i), speed, smallBulletLifeTime, i % 2 != 0);
        }
    }

    private void FireLaserCurtain()
    {
        if (laserBulletPrefab == null || PlayerAreaCollider == null)
        {
            return;
        }

        // PlayerAreaの横幅に沿って複数本のレーザーを並べます。
        Bounds bounds = PlayerAreaCollider.bounds;
        int laserCount = 5;
        float spawnY = Mathf.Min(transform.position.y - 0.35f, bounds.max.y - 0.65f);

        for (int i = 0; i < laserCount; i++)
        {
            float t = laserCount == 1 ? 0.5f : i / (float)(laserCount - 1);
            float x = Mathf.Lerp(bounds.min.x + 0.5f, bounds.max.x - 0.5f, t);
            Vector3 spawnPosition = new Vector3(x, spawnY, 0f);
            EnemyLaserBullet laser = Instantiate(laserBulletPrefab, spawnPosition, Quaternion.identity);
            laser.Initialize(Vector2.down, laserSpeed, laserLifeTime);
        }

        PlayEnemyLaserSound();
    }

    private void PickNextMoveTarget()
    {
        if (PlayerAreaCollider == null)
        {
            moveTargetPosition = transform.position;
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        if (activeStagePattern != null)
        {
            moveTargetPosition = Boss_Move_Method.GetNextTarget(activeStagePattern.movePatternId, bounds, transform.position, topAreaYOffset);
            return;
        }

        float minX = bounds.min.x + 1f;
        float maxX = bounds.max.x - 1f;

        if (minX > maxX)
        {
            minX = bounds.min.x;
            maxX = bounds.max.x;
        }

        // 端ぎりぎりを避けつつ、PlayerArea上部のランダムなX座標を次の目的地にします。
        float targetX = Random.Range(minX, maxX);
        float targetY = bounds.max.y - topAreaYOffset;
        moveTargetPosition = new Vector3(targetX, targetY, 0f);
    }

    private void ResetPhaseTimers()
    {
        // 戦闘開始直後に全弾幕が同時発射されないよう、初回発射時刻を少しずらします。
        nextRingTime = Time.time + 0.7f;
        nextSpiralTime = Time.time + 0.4f;
        nextLaserTime = Time.time + 1.1f;
        nextFlowerTime = Time.time + 0.5f;
        rotatingAngle = 0f;
        externalRotatingAngle = 0f;
        currentPhase = GetHealthPhase();
    }

    private void FireByStageDefinition()
    {
        MidBossBulletPatternDefinition nextPattern = GetStagePatternForHealth();
        if (nextPattern != activeStagePattern)
        {
            bool isChangingFromPreviousPattern = activeStagePattern != null;
            if (isChangingFromPreviousPattern)
            {
                BeginPhaseTransition();
                return;
            }

            EndActiveSpellCard(completedByTimeout: false);

            activeStagePattern = nextPattern;
            nextStagePatternFireTime = Time.time + 0.25f;
            nextStageLaserTime = Time.time;
            PickNextMoveTarget();

            if (activeStagePattern != null && activeStagePattern.isSpellCard)
            {
                BeginSpellCard(activeStagePattern);
            }
        }

        if (activeStagePattern == null || Time.time < nextStagePatternFireTime)
        {
            UpdateSpellCard();
            return;
        }

        UpdateSpellCard();
        Boss_Bullet_Method.Fire(this, activeStagePattern.bulletPatternId);
        nextStagePatternFireTime = Time.time + Boss_Bullet_Method.GetFireInterval(activeStagePattern.bulletPatternId);
    }

    private void BeginSpellCard(MidBossBulletPatternDefinition spellPattern)
    {
        activeSpellCardPattern = spellPattern;
        spellCardEndTime = Time.time + Mathf.Max(1f, spellPattern.spellTimeLimitSeconds);
        lastSpellTimerWarningSecond = -1;
        spellStartHitCount = GameManager != null ? GameManager.PlayerEnemyBulletHitCount : 0;
        spellStartBombUseCount = GameManager != null ? GameManager.BombUseCount : 0;
        if (GameManager != null)
        {
            GameManager.SetSpellCardBackgroundActive(true);
        }

        CreateSpellCardTimer(spellPattern);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySpellStartSe();
        }
        StartCoroutine(PlaySpellCardCutIn(spellPattern));
    }

    private void UpdateSpellCard()
    {
        if (activeSpellCardPattern == null)
        {
            return;
        }

        float remainingSeconds = Mathf.Max(0f, spellCardEndTime - Time.time);
        int displayedSeconds = Mathf.CeilToInt(remainingSeconds);
        if (spellTimerText != null)
        {
            spellTimerText.text = displayedSeconds.ToString("00");
        }

        if (spellBonusText != null)
        {
            bool captureEligible = IsActiveSpellCaptureEligible();
            spellBonusText.text = captureEligible
                ? $"BONUS  {CalculateSpellCaptureBonus(activeSpellCardPattern):N0}"
                : "BONUS  FAILED";
            spellBonusText.color = captureEligible
                ? new Color(0.46f, 0.86f, 0.94f, 0.82f)
                : new Color(1f, 0.34f, 0.3f, 0.9f);
        }

        if (displayedSeconds > 0
            && displayedSeconds <= 5
            && displayedSeconds != lastSpellTimerWarningSecond)
        {
            lastSpellTimerWarningSecond = displayedSeconds;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySpellTimerWarningSe();
            }
        }

        if (remainingSeconds > 0f)
        {
            return;
        }

        EndActiveSpellCard(completedByTimeout: true);
    }

    private void EndActiveSpellCard(bool completedByTimeout)
    {
        if (activeSpellCardPattern == null)
        {
            return;
        }

        MidBossBulletPatternDefinition endedPattern = activeSpellCardPattern;
        bool awardBonus = !completedByTimeout && IsActiveSpellCaptureEligible();

        if (AudioManager.Instance != null)
        {
            if (awardBonus)
            {
                AudioManager.Instance.PlaySpellCaptureSe();
            }
            else
            {
                AudioManager.Instance.PlaySpellFailSe();
            }
        }

        if (GameManager != null)
        {
            GameManager.ShowGameplayNotification(
                awardBonus
                    ? GameplayNotificationKind.SpellCardCaptured
                    : GameplayNotificationKind.SpellCardFailed);
        }

        DestroySpellCardTimer();
        activeSpellCardPattern = null;
        if (GameManager != null)
        {
            GameManager.SetSpellCardBackgroundActive(false);
        }

        if (completedByTimeout)
        {
            // タイムアウト経由ではactiveStagePatternが先に解除されるため、ここで旧弾幕を確実に消します。
            ClearPreviousBulletPattern();
        }

        if (awardBonus && endedPattern.spellBonusScore > 0)
        {
            GameManager.AddScore(CalculateSpellCaptureBonus(endedPattern));
        }

        if (!completedByTimeout)
        {
            return;
        }

        if (endedPattern.spellTimeoutHpPercent <= 0)
        {
            TakeDamage(Mathf.Max(1, CurrentHealth));
            return;
        }

        SetCurrentHealthFromPercent(endedPattern.spellTimeoutHpPercent);
        activeStagePattern = null;
    }

    private int CalculateSpellCaptureBonus(MidBossBulletPatternDefinition spellPattern)
    {
        if (spellPattern == null || spellPattern.spellBonusScore <= 0)
        {
            return 0;
        }

        float timeLimit = Mathf.Max(1f, spellPattern.spellTimeLimitSeconds);
        float remainingRatio = Mathf.Clamp01((spellCardEndTime - Time.time) / timeLimit);
        float speedRewardMultiplier = 0.25f + remainingRatio * 0.75f;
        int roundedBonus = Mathf.RoundToInt(
            spellPattern.spellBonusScore * speedRewardMultiplier / 100f) * 100;
        return Mathf.Clamp(roundedBonus, 0, spellPattern.spellBonusScore);
    }

    private bool IsActiveSpellCaptureEligible()
    {
        return GameManager != null
            && GameManager.PlayerEnemyBulletHitCount == spellStartHitCount
            && GameManager.BombUseCount == spellStartBombUseCount;
    }

    private void CreateSpellCardTimer(MidBossBulletPatternDefinition spellPattern)
    {
        DestroySpellCardTimer();

        GameObject root = new GameObject("SpellCardStatus");
        spellStatusRoot = root;
        root.transform.position = GetSpellStatusPosition();

        spellNameText = new GameObject("SpellCardName").AddComponent<TextMesh>();
        spellNameText.transform.SetParent(root.transform, false);
        spellNameText.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        spellNameText.text = spellPattern.spellCardName;
        spellNameText.anchor = TextAnchor.MiddleLeft;
        spellNameText.alignment = TextAlignment.Left;
        spellNameText.characterSize = spellStatusNameCharacterSize;
        spellNameText.fontSize = 64;
        spellNameText.color = new Color(0.86f, 0.87f, 0.88f, 0.84f);
        JapaneseFontReference.ApplyDisplayTo(spellNameText);
        spellNameText.GetComponent<MeshRenderer>().sortingOrder = spellPattern.spellCutInSortingOrder + 2;

        if (PlayerAreaCollider != null)
        {
            // 右側のBoss情報欄から長いスペル名がはみ出さないようにします。
            FitTextMeshToWidth(spellNameText, PlayerAreaCollider.bounds.size.x * spellStatusNameMaxWidthRatio);
            StartCoroutine(KeepSpellStatusOutsidePlayerArea());
        }

        spellTimerText = new GameObject("SpellCardTimer").AddComponent<TextMesh>();
        spellTimerText.transform.SetParent(root.transform, false);
        spellTimerText.transform.localPosition = new Vector3(0f, -0.28f, 0f);
        spellTimerText.anchor = TextAnchor.MiddleLeft;
        spellTimerText.alignment = TextAlignment.Left;
        spellTimerText.characterSize = 0.06f;
        spellTimerText.fontSize = 72;
        spellTimerText.color = new Color(0.94f, 0.91f, 0.86f, 0.86f);
        JapaneseFontReference.ApplyTo(spellTimerText);
        spellTimerText.GetComponent<MeshRenderer>().sortingOrder = spellPattern.spellCutInSortingOrder + 2;

        spellBonusText = new GameObject("SpellCardBonus").AddComponent<TextMesh>();
        spellBonusText.transform.SetParent(root.transform, false);
        spellBonusText.transform.localPosition = new Vector3(0f, -0.58f, 0f);
        spellBonusText.anchor = TextAnchor.MiddleLeft;
        spellBonusText.alignment = TextAlignment.Left;
        spellBonusText.characterSize = 0.035f;
        spellBonusText.fontSize = 56;
        spellBonusText.color = new Color(0.46f, 0.86f, 0.94f, 0.82f);
        JapaneseFontReference.ApplyTo(spellBonusText);
        spellBonusText.GetComponent<MeshRenderer>().sortingOrder = spellPattern.spellCutInSortingOrder + 2;
        spellBonusText.text = $"BONUS  {spellPattern.spellBonusScore:N0}";
    }

    private void DestroySpellCardTimer()
    {
        if (spellStatusRoot != null)
        {
            Destroy(spellStatusRoot);
        }

        spellStatusRoot = null;
        spellNameText = null;
        spellTimerText = null;
        spellBonusText = null;
    }

    private System.Collections.IEnumerator KeepSpellStatusOutsidePlayerArea()
    {
        // TextMeshの実幅は生成の次フレームに確定するため、その後でもう一度幅と左端を補正します。
        yield return null;
        if (spellNameText == null || spellStatusRoot == null || PlayerAreaCollider == null)
        {
            yield break;
        }

        Bounds areaBounds = PlayerAreaCollider.bounds;
        FitTextMeshToWidth(spellNameText, areaBounds.size.x * spellStatusNameMaxWidthRatio);
        MeshRenderer renderer = spellNameText.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            yield break;
        }

        const float margin = 0.18f;
        float minimumLeftX = areaBounds.max.x + margin;
        if (renderer.bounds.min.x < minimumLeftX)
        {
            spellStatusRoot.transform.position += Vector3.right * (minimumLeftX - renderer.bounds.min.x);
        }
    }

    private Vector3 GetSpellStatusPosition()
    {
        if (PlayerAreaCollider == null)
        {
            return transform.position + Vector3.right * 2.4f;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        return new Vector3(bounds.max.x + 0.28f, bounds.center.y + spellStatusYOffset, -0.5f);
    }

    private System.Collections.IEnumerator PlaySpellCardCutIn(MidBossBulletPatternDefinition spellPattern)
    {
        if (PlayerAreaCollider == null || spellPattern.spellCutInFrames <= 0)
        {
            yield break;
        }

        Bounds areaBounds = PlayerAreaCollider.bounds;
        GameObject root = new GameObject($"{spellPattern.spellCardName}SpellCutIn");
        SpriteRenderer portraitRenderer = root.AddComponent<SpriteRenderer>();
        portraitRenderer.sprite = spellPattern.spellCutInSprite;
        portraitRenderer.sortingOrder = spellPattern.spellCutInSortingOrder;

        TextMesh nameText = new GameObject("SpellCardName").AddComponent<TextMesh>();
        nameText.transform.SetParent(root.transform, false);
        nameText.text = spellPattern.spellCardName;
        nameText.anchor = TextAnchor.MiddleCenter;
        nameText.alignment = TextAlignment.Center;
        nameText.characterSize = 0.2f;
        nameText.fontSize = 64;
        nameText.color = new Color(1f, 1f, 1f, 0f);
        JapaneseFontReference.ApplyDisplayTo(nameText);
        nameText.GetComponent<MeshRenderer>().sortingOrder = spellPattern.spellCutInSortingOrder + 1;

        float targetHeight = areaBounds.size.y * 0.72f;
        float targetWidth = areaBounds.size.x * 0.4f;
        Vector3 spriteSize = spellPattern.spellCutInSprite != null ? spellPattern.spellCutInSprite.bounds.size : new Vector3(1f, 2f, 1f);
        float scale = Mathf.Min(targetHeight / Mathf.Max(0.01f, spriteSize.y), targetWidth / Mathf.Max(0.01f, spriteSize.x));
        root.transform.localScale = Vector3.one * scale;

        Vector3 endPosition = new Vector3(areaBounds.center.x - areaBounds.size.x * 0.25f, areaBounds.center.y, -0.5f);
        Vector3 startPosition = endPosition + Vector3.left * 1.2f;
        // 最終位置では文字の中心がPlayArea中央へ来るよう、portraitとは独立して横位置を補正します。
        float textLocalX = (areaBounds.center.x - endPosition.x) / Mathf.Max(0.01f, scale);
        nameText.transform.localPosition = new Vector3(textLocalX, -spriteSize.y * 0.32f, 0f);

        // portrait用のroot拡大率に文字が巻き込まれても、PlayArea内に収まる幅へ戻します。
        root.transform.position = endPosition;
        // 左からスライドしている途中も含め、両端がPlayAreaを越えない幅にします。
        FitTextMeshToWidth(nameText, areaBounds.size.x * 0.5f);

        for (int frame = 0; frame < spellPattern.spellCutInFrames; frame++)
        {
            float t = spellPattern.spellCutInFrames <= 1 ? 1f : frame / (float)(spellPattern.spellCutInFrames - 1);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);
            float fade = t < 0.75f ? Mathf.Clamp01(t / 0.2f) : Mathf.Clamp01((1f - t) / 0.25f);
            Color portraitColor = new Color(1f, 1f, 1f, spellPattern.spellCutInAlpha * fade);
            Color textColor = new Color(1f, 1f, 1f, 0.95f * fade);

            root.transform.position = Vector3.Lerp(startPosition, endPosition, easedT);
            portraitRenderer.color = portraitColor;
            nameText.color = textColor;
            yield return null;
        }

        Destroy(root);
    }

    private static void FitTextMeshToWidth(TextMesh textMesh, float maxWorldWidth)
    {
        if (textMesh == null || maxWorldWidth <= 0f)
        {
            return;
        }

        MeshRenderer renderer = textMesh.GetComponent<MeshRenderer>();
        float renderedWidth = renderer != null ? renderer.bounds.size.x : 0f;
        if (renderedWidth <= maxWorldWidth || renderedWidth <= 0.001f)
        {
            return;
        }

        float widthScale = maxWorldWidth / renderedWidth;
        textMesh.transform.localScale = new Vector3(widthScale, widthScale, 1f);
    }

    private MidBossBulletPatternDefinition GetStagePatternForHealth()
    {
        if (stageMidBossDefinition == null || stageMidBossDefinition.bulletPatterns == null || stageMidBossDefinition.bulletPatterns.Count == 0)
        {
            return null;
        }

        float healthPercent = HealthRate * 100f;
        MidBossBulletPatternDefinition fallback = null;
        MidBossBulletPatternDefinition selected = null;

        foreach (MidBossBulletPatternDefinition pattern in stageMidBossDefinition.bulletPatterns)
        {
            if (pattern == null)
            {
                continue;
            }

            int patternGaugeNumber = Mathf.Max(1, pattern.hpGaugeNumber);
            if (patternGaugeNumber != currentHpGaugeNumber)
            {
                continue;
            }

            if (fallback == null)
            {
                fallback = pattern;
            }

            if (healthPercent <= pattern.hpPercentThreshold)
            {
                selected = pattern;
            }
        }

        return selected ?? fallback;
    }

    private float GetSpellCardStartHealthRate()
    {
        if (stageMidBossDefinition == null || stageMidBossDefinition.bulletPatterns == null)
        {
            return 0f;
        }

        float spellStartRate = 0f;
        foreach (MidBossBulletPatternDefinition pattern in stageMidBossDefinition.bulletPatterns)
        {
            if (pattern != null && pattern.isSpellCard && Mathf.Max(1, pattern.hpGaugeNumber) == currentHpGaugeNumber)
            {
                spellStartRate = Mathf.Max(spellStartRate, Mathf.Clamp01(pattern.hpPercentThreshold / 100f));
            }
        }

        return spellStartRate;
    }

    public void FireBossRotatingRing(int wayCount, float angleOffset, float speed)
    {
        wayCount = GameDifficultyRuntime.AdjustBossWayCount(wayCount);
        FireRotatingRing(wayCount, angleOffset + externalRotatingAngle, speed);
        externalRotatingAngle += 11f;
    }

    public void FireBossAimedFan(int wayCount, float angleStep, float speed)
    {
        wayCount = GameDifficultyRuntime.AdjustBossWayCount(wayCount);
        FireAimedFan(wayCount, angleStep, speed);
    }

    public void FireBossDifficultyAddition(int methodId, int additionalBulletCount)
    {
        switch (methodId)
        {
            // Stage3 BossCはパターン内部で難易度を調整します。特にID21へ
            // 高速自機狙いを足すと回避不能になるため、専用の低速障害弾へ振り分けます。
            case 15:
            case 17:
            case 18:
            case 19:
            case 20:
                return;
            case 21:
                FireBossPathogenDifficultyPressure(additionalBulletCount);
                return;
            default:
                FireBossDifficultyExtraAimedFan(additionalBulletCount);
                return;
        }
    }

    // Stage3 / BossC共通の正面制圧レーザーです。Normal以上だけで使用し、
    // 細い予告線を十分に見せてからBoss正面のYマイナス方向を太い光線で塞ぎます。
    public void TryFireBossCFrontRestrictionSpark(int methodId)
    {
        if (configuredBossId != 3
            || (methodId != 15 && methodId != 17)
            || !GameDifficultyRuntime.IsNormalOrHigher
            || PlayerAreaCollider == null
            || stage3FrontSparkCoroutine != null
            || Time.time < nextStage3FrontSparkTime)
        {
            return;
        }

        float width;
        float warningSeconds;
        float activeSeconds;
        float repeatSeconds;
        float shakeAmplitude;
        switch (GameDifficultyRuntime.SelectedDifficulty)
        {
            case GameDifficultyLevel.Hard:
                width = 2.45f;
                warningSeconds = 1.16f;
                activeSeconds = 0.86f;
                repeatSeconds = 5.8f;
                shakeAmplitude = 0.16f;
                break;
            case GameDifficultyLevel.Lunatic:
                width = 2.75f;
                warningSeconds = 0.94f;
                activeSeconds = 0.96f;
                repeatSeconds = 5f;
                shakeAmplitude = 0.19f;
                break;
            default:
                width = 2.15f;
                warningSeconds = 1.4f;
                activeSeconds = 0.78f;
                repeatSeconds = 6.8f;
                shakeAmplitude = 0.13f;
                break;
        }

        nextStage3FrontSparkTime = Time.time + repeatSeconds;
        stage3FrontSparkCoroutine = StartCoroutine(
            FireBossCFrontRestrictionSparkRoutine(width, warningSeconds, activeSeconds, shakeAmplitude));
    }

    private System.Collections.IEnumerator FireBossCFrontRestrictionSparkRoutine(
        float width,
        float warningSeconds,
        float activeSeconds,
        float shakeAmplitude)
    {
        stage3FrontSparkMovementLock = true;
        SetAnimationDirection(Vector2.down);

        Bounds bounds = PlayerAreaCollider.bounds;
        float beamX = transform.position.x;
        float beamStartY = Mathf.Min(transform.position.y - 0.04f, bounds.max.y - 0.04f);
        Stage3LaserHazard sparkLaser = CreateStage3Laser(
            "BossCFrontRestrictionSpark",
            new[]
            {
                new Vector2(beamX, beamStartY),
                new Vector2(beamX, bounds.min.y - 0.65f)
            },
            width,
            warningSeconds,
            activeSeconds,
            Vector2.zero,
            Stage3LaserPalette.Spark);
        if (sparkLaser != null)
        {
            // 汎用レーザーの棒状表現ではなく、弾源から急拡大する紫色の極太光柱へ切り替えます。
            // Normalでは発射直後にPlayArea幅の約51%まで膨らみ、その後は円柱状を保ちます。
            sparkLaser.ConfigureMasterSparkStyle(0.12f, 3.45f, 3.75f);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossCFrontSparkChargeSe();
        }

        yield return new WaitForSeconds(warningSeconds);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossCFrontSparkFireSe();
        }

        CameraShakeController.Shake(Camera.main, activeSeconds, shakeAmplitude, 31f);

        yield return new WaitForSeconds(activeSeconds);
        stage3FrontSparkMovementLock = false;
        PickNextMoveTarget();
        stage3FrontSparkCoroutine = null;
    }

    private void FireBossDifficultyExtraAimedFan(int additionalBulletCount)
    {
        int wayCount = Mathf.Max(1, additionalBulletCount);
        FireAimedFan(wayCount, 10f, 4.2f);
    }

    public void FireBossSpiralPair(int pairCount, float speed)
    {
        pairCount = Mathf.Max(1, pairCount + GameDifficultyRuntime.BossWayCountBonus / 2);
        for (int i = 0; i < pairCount; i++)
        {
            float angle = externalRotatingAngle + i * (360f / pairCount);
            SpawnBossBullet(transform.position, AngleToDirection(angle), speed, smallBulletLifeTime, false);
            SpawnBossBullet(transform.position, AngleToDirection(angle + 180f), speed, smallBulletLifeTime, true);
        }

        externalRotatingAngle += 18f;
    }

    public void FireBossLaserCurtain()
    {
        FireLaserCurtain();
    }

    public void TryFireBossLaserCurtain(float interval)
    {
        if (Time.time < nextStageLaserTime)
        {
            return;
        }

        FireLaserCurtain();
        nextStageLaserTime = Time.time + interval;
    }

    public void PlayBossBulletSound()
    {
        PlayEnemyBulletSound();
    }

    public void FireBossRandomScatter(int count, float minSpeed, float maxSpeed)
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = new Vector3(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.center.y, bounds.max.y), 0f);
            Vector2 direction = AngleToDirection(Random.Range(210f, 330f));
            SpawnFeatherBullet(spawnPosition, direction, Random.Range(minSpeed, maxSpeed), smallBulletLifeTime);
        }
    }

    public void FireBossOddWayWallBurst(int wayCount, int burstCount, float angleStep, float speed, float burstSpacingSeconds)
    {
        if (activeBulletPatternCoroutine != null)
        {
            StopCoroutine(activeBulletPatternCoroutine);
        }

        wayCount = GameDifficultyRuntime.AdjustBossWayCount(wayCount);
        activeBulletPatternCoroutine = StartCoroutine(FireOddWayWallBurstRoutine(Mathf.Max(3, wayCount | 1), Mathf.Max(1, burstCount), angleStep, speed, burstSpacingSeconds));
    }

    public void FireBossFeatherField(int count, float delaySeconds, float fallSpeed, float swaySpeed)
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(bounds.min.x + 0.3f, bounds.max.x - 0.3f);
            float y = Random.Range(bounds.center.y - 0.1f, bounds.max.y - 0.25f);
            EnemyBullet bullet = SpawnFeatherBullet(new Vector3(x, y, 0f), Vector2.down, 0f, smallBulletLifeTime + delaySeconds);
            if (bullet == null)
            {
                continue;
            }

            float phase = Random.Range(0f, Mathf.PI * 2f);
            bullet.InitializeDelayedSway(Vector2.down, fallSpeed, smallBulletLifeTime + delaySeconds, delaySeconds + Random.Range(0f, 0.45f), swaySpeed, 1.8f, phase);
            // ID6の羽は左右へ舞うため、縦向きではなく横向きを基準に少しだけ傾けます。
            bullet.transform.rotation = Quaternion.Euler(0f, 0f, 90f + Random.Range(-18f, 18f));
        }
    }

    public void FireBossCornerCrossEvenWay(int wayCount, float spreadAngle, float speed, float centerYOffset)
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        wayCount = GameDifficultyRuntime.AdjustBossWayCount(wayCount);
        int evenWayCount = Mathf.Max(2, wayCount + (wayCount % 2));
        Vector3 leftCorner = new Vector3(bounds.min.x + 0.18f, bounds.max.y - 0.18f, 0f);
        Vector3 rightCorner = new Vector3(bounds.max.x - 0.18f, bounds.max.y - 0.18f, 0f);
        Vector3 crossPoint = new Vector3(bounds.center.x, bounds.center.y + centerYOffset, 0f);

        // ミシャグジさま風に、左右対称の薄い交差網を毎波同じ軌道へ通します。
        // 交差後に生まれた隙間が次の波でも再現されるため、観察と反復で安定して避けられます。
        FireEvenWayFromPoint(leftCorner, crossPoint, evenWayCount, spreadAngle, speed, 0f, false);
        FireEvenWayFromPoint(rightCorner, crossPoint, evenWayCount, spreadAngle, speed, 0f, true);
    }

    public void TryFireBossDiagonalLaserVolley(float interval, int count, float speed)
    {
        if (Time.time < nextStageLaserTime || PlayerAreaCollider == null || laserBulletPrefab == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        Vector2 direction = new Vector2(-1f, -1.15f).normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        Vector3 center = new Vector3(bounds.max.x - 0.8f, bounds.max.y - 0.45f, 0f);
        int laserCount = Mathf.Max(1, count);

        for (int i = 0; i < laserCount; i++)
        {
            float offset = (i - (laserCount - 1) * 0.5f) * 0.52f;
            Vector3 spawnPosition = center + (Vector3)(perpendicular * offset);
            EnemyLaserBullet laser = Instantiate(laserBulletPrefab, spawnPosition, Quaternion.identity);
            laser.Initialize(direction, speed, 5.5f);
        }

        PlayEnemyLaserSound();
        nextStageLaserTime = Time.time + Mathf.Max(0.1f, interval);
    }

    public void FireBossTransformingHawks(int count, float smallSpeed, float pauseSeconds, float largeSpeed)
    {
        EnemyBullet designedSmallPrefab = activePrimaryBulletPrefab != null ? activePrimaryBulletPrefab : smallBulletPrefab;
        EnemyBullet designedLargePrefab = largeBulletPrefab;
        SpriteRenderer largeVisualSourceRenderer = activeLargeBulletPrefab != null
            ? activeLargeBulletPrefab.GetComponentInChildren<SpriteRenderer>()
            : null;
        Sprite designedLargeVisual = largeVisualSourceRenderer != null
            ? largeVisualSourceRenderer.sprite
            : null;
        EnemyBullet designedBurstPrefab = activeSecondaryBulletPrefab != null ? activeSecondaryBulletPrefab : designedSmallPrefab;
        if (PlayerAreaCollider == null || designedSmallPrefab == null || designedLargePrefab == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        int bulletCount = Mathf.Max(3, count);
        for (int i = 0; i < bulletCount; i++)
        {
            float rate = bulletCount <= 1 ? 0.5f : i / (float)(bulletCount - 1);
            Vector3 spawnPosition = new Vector3(Mathf.Lerp(bounds.min.x + 0.45f, bounds.max.x - 0.45f, rate), bounds.max.y - 0.25f, 0f);
            Vector3 targetPosition = new Vector3(bounds.center.x + Mathf.Lerp(-0.7f, 0.7f, rate), bounds.center.y + 0.25f, 0f);
            Vector2 smallDirection = targetPosition - spawnPosition;
            float travelSeconds = smallDirection.magnitude / Mathf.Max(0.1f, smallSpeed);
            float largeAngle = Mathf.Lerp(225f, 315f, rate);

            EnemyBullet smallBullet = Instantiate(designedSmallPrefab, spawnPosition, Quaternion.identity);
            smallBullet.Initialize(smallDirection.normalized, smallSpeed, travelSeconds + pauseSeconds + 2f);
            TransformingEnemyBullet transformingBullet = smallBullet.gameObject.AddComponent<TransformingEnemyBullet>();
            transformingBullet.Configure(
                smallBullet,
                designedLargePrefab,
                travelSeconds,
                pauseSeconds,
                AngleToDirection(largeAngle),
                largeSpeed,
                5.5f,
                designedLargeVisual);
            if (i == bulletCount / 2)
            {
                // 小弾が大弾へ変化する瞬間に、中央から低速10Way小弾を同期発射します。
                transformingBullet.ConfigureRadialBurst(designedBurstPrefab, 10, 2.4f, 5.5f);
            }
        }
    }

    public void FireBossEagleFormation(int pointsPerWing, float rushSpeed, float placementDelay)
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        int pointCount = Mathf.Max(5, pointsPerWing);
        float formationRadius = Mathf.Min(2.1f, Mathf.Min(bounds.extents.x * 0.56f, bounds.size.y * 0.27f));
        float formationCenterY = bounds.max.y - formationRadius - 0.3f;
        float wingHalfWidth = Mathf.Min(0.52f, bounds.extents.x * 0.13f);
        EnsureEagleBoundaryLasers(bounds);

        // 5羽は規則的な正五角形として同時に見せ、団体単位の発進時刻だけをずらします。
        // 左右交互の順番と不均等な時間差により、Playerはジグザグに切り返して回避できます。
        for (int dropIndex = 0; dropIndex < EagleDropFormationOrder.Length; dropIndex++)
        {
            int formationIndex = EagleDropFormationOrder[dropIndex];
            float angle = 90f + formationIndex * (360f / EagleDropFormationOrder.Length);
            Vector2 offset = AngleToDirection(angle) * formationRadius;
            float groupPlacementDelay = placementDelay + EagleDropDelayOffsets[dropIndex];
            FireEagleShape(
                bounds.center.x + offset.x,
                formationCenterY + offset.y,
                pointCount,
                wingHalfWidth,
                rushSpeed,
                groupPlacementDelay);
        }
    }

    private void EnsureEagleBoundaryLasers(Bounds bounds)
    {
        if (curvedLaserPrefab == null)
        {
            return;
        }

        float boundaryOffset = Mathf.Min(3.25f, Mathf.Max(0.8f, bounds.extents.x - 0.45f));
        float spawnY = bounds.max.y + 0.4f;
        float laserLength = bounds.size.y + 0.8f;
        bool spawnedLaser = false;

        if (leftEagleBoundaryLaser == null)
        {
            Vector3 leftPosition = new Vector3(bounds.center.x - boundaryOffset, spawnY, 0f);
            leftEagleBoundaryLaser = Instantiate(curvedLaserPrefab, leftPosition, Quaternion.identity);
            leftEagleBoundaryLaser.InitializeVerticalBoundary(laserLength, 0.32f, 1.15f, 0.35f, 0.7f);
            spawnedLaser = true;
        }

        if (rightEagleBoundaryLaser == null)
        {
            Vector3 rightPosition = new Vector3(bounds.center.x + boundaryOffset, spawnY, 0f);
            rightEagleBoundaryLaser = Instantiate(curvedLaserPrefab, rightPosition, Quaternion.identity);
            // 振幅を反転し、中央回廊の左右を鏡映対称にします。
            rightEagleBoundaryLaser.InitializeVerticalBoundary(laserLength, -0.32f, 1.15f, 0.35f, 0.7f);
            spawnedLaser = true;
        }

        if (spawnedLaser)
        {
            PlayEnemyLaserSound();
        }
    }

    private void FireEagleShape(float formationCenterX, float centerY, int pointCount, float wingHalfWidth, float rushSpeed, float placementDelay)
    {
        int bulletCount = Mathf.Max(9, pointCount * 2 - 1);
        float halfWidth = wingHalfWidth * 1.82f;
        float wingDrop = wingHalfWidth * 0.63f;
        Vector2[] curveSamples = new Vector2[EagleCurveSampleCount + 1];
        float[] cumulativeLengths = new float[EagleCurveSampleCount + 1];

        // 滑らかなM字曲線を細かく測り、その弧長を等分します。
        // X座標の単純な等分と違い、翼の傾斜部分でも弾同士の距離が詰まりません。
        for (int sampleIndex = 0; sampleIndex <= EagleCurveSampleCount; sampleIndex++)
        {
            float rate = sampleIndex / (float)EagleCurveSampleCount;
            float x = Mathf.Lerp(-halfWidth, halfWidth, rate);
            float y = -wingDrop * (Mathf.Cos(rate * Mathf.PI * 4f) + 1f) * 0.5f;
            curveSamples[sampleIndex] = new Vector2(x, y);

            if (sampleIndex > 0)
            {
                cumulativeLengths[sampleIndex] = cumulativeLengths[sampleIndex - 1]
                    + Vector2.Distance(curveSamples[sampleIndex - 1], curveSamples[sampleIndex]);
            }
        }

        float totalLength = cumulativeLengths[EagleCurveSampleCount];
        int curveIndex = 1;
        for (int i = 0; i < bulletCount; i++)
        {
            float targetLength = totalLength * i / (bulletCount - 1f);
            while (curveIndex < EagleCurveSampleCount && cumulativeLengths[curveIndex] < targetLength)
            {
                curveIndex++;
            }

            float segmentStartLength = cumulativeLengths[curveIndex - 1];
            float segmentLength = cumulativeLengths[curveIndex] - segmentStartLength;
            float segmentRate = segmentLength > Mathf.Epsilon
                ? (targetLength - segmentStartLength) / segmentLength
                : 0f;
            Vector2 localPosition = Vector2.Lerp(curveSamples[curveIndex - 1], curveSamples[curveIndex], segmentRate);
            Vector3 spawnPosition = new Vector3(formationCenterX + localPosition.x, centerY + localPosition.y, 0f);
            EnemyBullet bullet = SpawnBossBullet(spawnPosition, Vector2.down, 0f, 9f, i % 2 != 0);
            if (bullet != null)
            {
                // 鳥型を一度見せてから、隊列を保ったまま一気に突入させます。
                bullet.InitializeDelayed(Vector2.down, rushSpeed, 8f, placementDelay);
            }
        }
    }

    // Stage3 / BossE 通常弾幕。上端の太い予告レーザーを弾源として見せた後、
    // 同じ判定線から低速の米粒弾を時間差で降らせます。
    public void FireBossRekkaRainLaser()
    {
        if (activeBulletPatternCoroutine != null || PlayerAreaCollider == null)
        {
            return;
        }

        activeBulletPatternCoroutine = StartCoroutine(FireRekkaRainLaserRoutine());
    }

    private System.Collections.IEnumerator FireRekkaRainLaserRoutine()
    {
        Bounds bounds = PlayerAreaCollider.bounds;
        float laserY = bounds.max.y - 0.38f;
        Stage3LaserHazard laser = CreateStage3Laser(
            "RekkaRainSourceLaser",
            new[]
            {
                new Vector2(bounds.min.x + 0.12f, laserY),
                new Vector2(bounds.max.x - 0.12f, laserY)
            },
            0.72f,
            0.9f,
            2.9f,
            Vector2.zero,
            Stage3LaserPalette.Rekka);
        if (laser != null)
        {
            PlayEnemyLaserSound();
        }

        yield return new WaitForSeconds(0.9f);
        const int rainWaveCount = 7;
        const int bulletsPerWave = 8;
        for (int wave = 0; wave < rainWaveCount; wave++)
        {
            for (int i = 0; i < bulletsPerWave; i++)
            {
                float laneRate = (i + Random.Range(0.08f, 0.92f)) / bulletsPerWave;
                float x = Mathf.Lerp(bounds.min.x + 0.16f, bounds.max.x - 0.16f, laneRate);
                Vector2 direction = new Vector2(Random.Range(-0.13f, 0.13f), -1f).normalized;
                SpawnBossBullet(
                    new Vector3(x, laserY - 0.18f, 0f),
                    direction,
                    Random.Range(0.82f, 1.28f),
                    12f,
                    (i + wave) % 3 == 0);
            }

            PlayEnemyBulletSound();
            yield return new WaitForSeconds(0.23f);
        }

        activeBulletPatternCoroutine = null;
    }

    // Stage3 / BossE 詰石「パイルドストーン」。左右へ5基ずつ石を縦置きし、
    // 石そのものではなく各石を弾源とした低速全方位弾を展開します。
    public void FireBossPiledStone()
    {
        if (activeBulletPatternCoroutine != null || PlayerAreaCollider == null)
        {
            return;
        }

        activeBulletPatternCoroutine = StartCoroutine(FirePiledStoneRoutine());
    }

    private System.Collections.IEnumerator FirePiledStoneRoutine()
    {
        bool placedNow = EnsurePiledStoneSources();
        yield return new WaitForSeconds(placedNow ? 0.72f : 0.12f);

        int sourceIndex = 0;
        foreach (EnemyBullet source in stage3StoneSources)
        {
            if (source == null)
            {
                continue;
            }

            const int wayCount = 18;
            float baseAngle = (stage3VolleyIndex * 7f) + (sourceIndex % 2 == 0 ? 0f : 10f);
            for (int way = 0; way < wayCount; way++)
            {
                float angle = baseAngle + way * (360f / wayCount);
                SpawnBossBullet(source.transform.position, AngleToDirection(angle), 1.18f, 10f, way % 2 != 0);
            }

            sourceIndex++;
            if (sourceIndex % 2 == 0)
            {
                yield return new WaitForSeconds(0.06f);
            }
        }

        stage3VolleyIndex++;
        PlayEnemyBulletSound();
        activeBulletPatternCoroutine = null;
    }

    private bool EnsurePiledStoneSources()
    {
        stage3StoneSources.RemoveAll(source => source == null);
        if (stage3StoneSources.Count > 0 || PlayerAreaCollider == null)
        {
            return false;
        }

        EnemyBullet sourcePrefab = stoneBulletPrefab != null
            ? stoneBulletPrefab
            : (activeLargeBulletPrefab != null ? activeLargeBulletPrefab : largeBulletPrefab);
        if (sourcePrefab == null)
        {
            return false;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        float horizontalOffset = Mathf.Min(2.15f, bounds.extents.x * 0.52f);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int row = 0; row < 5; row++)
            {
                float rowRate = row / 4f;
                float y = Mathf.Lerp(bounds.center.y - 1.55f, bounds.max.y - 0.72f, rowRate);
                Vector3 position = new Vector3(bounds.center.x + side * horizontalOffset, y, 0f);
                EnemyBullet source = Instantiate(sourcePrefab, position, Quaternion.identity);
                source.name = $"PiledStone_{(side < 0 ? "L" : "R")}_{row + 1}";
                source.gameObject.tag = "Untagged";
                // スペル制限時間より長く保持し、フェーズ切替時の一括消去へ任せます。
                source.Initialize(Vector2.down, 0f, 90f);
                // Initializeは進行方向へSpriteを回すため、停止した石まで上下反転してしまいます。
                // 石は正立へ戻し、左右列は中央を向くよう鏡像にします。
                source.transform.rotation = Quaternion.identity;
                SpriteRenderer stoneRenderer = source.GetComponentInChildren<SpriteRenderer>();
                if (stoneRenderer != null)
                {
                    stoneRenderer.flipX = side > 0;
                }
                source.enabled = false;
                stage3StoneSources.Add(source);
            }
        }

        return true;
    }

    // Stage3 / BossC 通常1・2。円形の団体弾を端末から一塊として射出し、
    // 左右壁では一度だけ反射させます。第2通常は呼び出し間隔と群速度が速くなります。
    public void FireBossUltrasonicRing(bool fast)
    {
        if (activeBulletPatternCoroutine != null || PlayerAreaCollider == null)
        {
            return;
        }

        activeBulletPatternCoroutine = StartCoroutine(FireUltrasonicRingRoutine(fast));
    }

    private System.Collections.IEnumerator FireUltrasonicRingRoutine(bool fast)
    {
        // 端末を先に左右へ開き、弾が端末から離れて突然現れないよう短い展開時間を見せます。
        GetStage3FamiliarShotOrigins(fast ? 1.1f : 1.55f);
        yield return new WaitForSeconds(fast ? 0.14f : 0.18f);

        Bounds bounds = PlayerAreaCollider.bounds;
        System.Collections.Generic.List<Vector3> origins = GetStage3FamiliarShotOrigins(fast ? 1.1f : 1.55f);
        int groupCount = Mathf.Min(fast ? 3 : 2, origins.Count);
        for (int group = 0; group < groupCount; group++)
        {
            int originIndex = (stage3VolleyIndex + group * Mathf.Max(1, origins.Count / groupCount)) % origins.Count;
            Vector3 center = origins[originIndex] + Vector3.down * 0.12f;
            int bulletCount = GameDifficultyRuntime.AdjustBossWayCount(fast ? 16 : 14);
            float ringRadius = fast ? 0.38f : 0.34f;
            // 必ず最寄りの側壁へ向け、浅い角度で一度反射してから画面内へ戻します。
            float relativeX = center.x - bounds.center.x;
            float horizontalSign = Mathf.Abs(relativeX) > 0.05f
                ? Mathf.Sign(relativeX)
                : (((stage3VolleyIndex + group) & 1) == 0 ? -1f : 1f);
            int difficultyRank = GameDifficultyRuntime.DifficultyRank;
            float horizontalBoost = difficultyRank >= 1
                ? 0.34f + (difficultyRank - 1) * 0.24f
                : 0f;
            float verticalRate = difficultyRank >= 1
                ? Mathf.Max(0.66f, 0.86f - (difficultyRank - 1) * 0.09f)
                : 1f;
            Vector2 groupVelocity = new Vector2(
                horizontalSign * ((fast ? 2.65f : 2.3f) + horizontalBoost),
                (fast ? -1.55f : -1.35f) * verticalRate);

            for (int i = 0; i < bulletCount; i++)
            {
                Vector2 ringOffset = AngleToDirection(i * (360f / bulletCount)) * ringRadius;
                SpawnStage3ReflectingBullet(
                    center + (Vector3)ringOffset,
                    groupVelocity,
                    bounds,
                    1,
                    8f,
                    i % 2 != 0);
            }
        }

        stage3VolleyIndex++;
        PlayEnemyBulletSound();
        activeBulletPatternCoroutine = null;
    }

    // Stage3 / 探知「聴音発信型レーダー MK-1」。横長の正弦波を隙間で二分し、
    // ストライプを保ったまま下へ送ります。隙間は波ごとに左右へ移ります。
    public void FireBossWaveformRadar()
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        float[] gapRates = { 0.24f, 0.67f, 0.4f, 0.78f, 0.31f, 0.57f };
        float gapCenter = Mathf.Lerp(
            bounds.min.x + 0.55f,
            bounds.max.x - 0.55f,
            gapRates[stage3RadarWaveIndex % gapRates.Length]);
        // 波形同士の切れ目を広げ、レーダーを横切る余裕を少し増やします。
        float gapHalfWidth = 0.55f;
        float y = bounds.max.y - 0.46f;
        float phase = stage3RadarWaveIndex * 0.85f;
        const float travelSpeed = 0.82f;
        float activeSeconds = (bounds.size.y + 1.1f) / travelSpeed;

        CreateStage3Laser(
            $"WaveRadarLeft_{stage3RadarWaveIndex}",
            BuildWaveformPoints(bounds.min.x + 0.08f, gapCenter - gapHalfWidth, y, phase),
            0.2f,
            0.78f,
            activeSeconds,
            new Vector2(0f, -travelSpeed),
            Stage3LaserPalette.Radar);
        CreateStage3Laser(
            $"WaveRadarRight_{stage3RadarWaveIndex}",
            BuildWaveformPoints(gapCenter + gapHalfWidth, bounds.max.x - 0.08f, y, phase),
            0.2f,
            0.78f,
            activeSeconds,
            new Vector2(0f, -travelSpeed),
            Stage3LaserPalette.Radar);

        GetStage3FamiliarShotOrigins(0.85f);
        stage3RadarWaveIndex++;
        PlayEnemyLaserSound();
    }

    private System.Collections.Generic.List<Vector2> BuildWaveformPoints(float startX, float endX, float centerY, float phase)
    {
        // 適度な制御点をCatmull-Rom補間し、Collider数を抑えながら連続した曲線にします。
        const int pointCount = 24;
        System.Collections.Generic.List<Vector2> points = new System.Collections.Generic.List<Vector2>(pointCount);
        for (int i = 0; i < pointCount; i++)
        {
            float rate = i / (float)(pointCount - 1);
            float x = Mathf.Lerp(startX, endX, rate);
            float y = centerY + Mathf.Sin(rate * Mathf.PI * 4f + phase) * 0.2f;
            points.Add(new Vector2(x, y));
        }

        return points;
    }

    // Stage3 / 探知「八一式 電信探信儀」。長い予告時間を取った直交グリッドを
    // PlayAreaへ描き、初波からBoss本体による自機狙い1Wayを重ねます。
    public void FireBossRadarGrid()
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        float cellSize;
        float warningSeconds;
        switch (GameDifficultyRuntime.SelectedDifficulty)
        {
            case GameDifficultyLevel.Easy:
                cellSize = 1.28f;
                warningSeconds = 1.72f;
                break;
            case GameDifficultyLevel.Hard:
                cellSize = 0.86f;
                warningSeconds = 0.98f;
                break;
            case GameDifficultyLevel.Lunatic:
                cellSize = 0.72f;
                warningSeconds = 0.76f;
                break;
            default:
                cellSize = 1.05f;
                warningSeconds = 1.3f;
                break;
        }

        float phaseOffset = cellSize * ((stage3RadarWaveIndex & 1) == 0 ? 0.25f : 0.75f);
        int verticalIndex = 0;
        for (float x = bounds.min.x + phaseOffset; x < bounds.max.x; x += cellSize)
        {
            CreateStage3Laser(
                $"RadarGridVertical_{stage3RadarWaveIndex}_{verticalIndex++}",
                new[]
                {
                    new Vector2(x, bounds.min.y),
                    new Vector2(x, bounds.max.y)
                },
                0.13f,
                warningSeconds,
                0.95f,
                Vector2.zero,
                Stage3LaserPalette.Radar);
        }

        int horizontalIndex = 0;
        for (float y = bounds.min.y + phaseOffset; y < bounds.max.y; y += cellSize)
        {
            CreateStage3Laser(
                $"RadarGridHorizontal_{stage3RadarWaveIndex}_{horizontalIndex++}",
                new[]
                {
                    new Vector2(bounds.min.x, y),
                    new Vector2(bounds.max.x, y)
                },
                0.13f,
                warningSeconds,
                0.95f,
                Vector2.zero,
                Stage3LaserPalette.Radar);
        }

        if (HasTargetPlayer())
        {
            GetStage3FamiliarShotOrigins(1.8f);
            if (stage3RadarAimedShotCoroutine == null)
            {
                stage3RadarAimedShotCoroutine = StartCoroutine(FireRadarAimedShotsRoutine());
            }
        }

        stage3RadarWaveIndex++;
        PlayEnemyLaserSound();
    }

    private System.Collections.IEnumerator FireRadarAimedShotsRoutine()
    {
        // 初弾を従来より早く出し、以降はグリッドの周期とは独立して狙撃を続けます。
        yield return new WaitForSeconds(1.25f);
        while (activeStagePattern != null && activeStagePattern.bulletPatternId == 18)
        {
            if (HasTargetPlayer())
            {
                Vector3 origin = transform.position;
                Vector2 direction = TargetPlayer.AimTargetPosition - origin;
                SpawnBossBullet(origin, direction, 3.25f, 7f, false);
                PlayEnemyBulletSound();
            }

            yield return new WaitForSeconds(3.2f);
        }

        stage3RadarAimedShotCoroutine = null;
    }

    // Stage3 / BossC 通常3。PlayArea全幅へ5本のワインダーを均等に通し、
    // 一定周期だけ一本を止めて列移動用の切れ目を作ります。
    public void FireBossRiceWinder()
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        GetStage3FamiliarShotOrigins(0.35f);
        Vector3 origin = transform.position;
        Bounds bounds = PlayerAreaCollider.bounds;
        int laneCount = GameDifficultyRuntime.DifficultyRank >= 3
            ? 9
            : (GameDifficultyRuntime.DifficultyRank >= 2 ? 7 : 5);
        float horizontalMargin = bounds.size.x * 0.04f;
        float drift = Mathf.PingPong(stage3WinderShotIndex * 0.018f, 0.7f) - 0.35f;
        int laneChangeFrame = stage3WinderShotIndex % 84;
        bool openLaneWindow = laneChangeFrame >= 68 && laneChangeFrame < 77;
        int openLane = (stage3WinderShotIndex / 84) % laneCount;
        if (GameDifficultyRuntime.IsNormalOrHigher && openLane == laneCount / 2)
        {
            // Boss正面の列を丸ごと空け続けず、前安置の固定化を防ぎます。
            openLane = (openLane + 1) % laneCount;
        }
        for (int lane = 0; lane < laneCount; lane++)
        {
            // 9連射だけ一本を止め、隣のワインダー列へ横切れる明確な切れ目を作ります。
            if (openLaneWindow && lane == openLane)
            {
                continue;
            }

            float laneRate = lane / (float)(laneCount - 1);
            float targetX = Mathf.Lerp(
                bounds.min.x + horizontalMargin,
                bounds.max.x - horizontalMargin,
                laneRate);
            targetX = Mathf.Clamp(
                targetX + drift,
                bounds.min.x + horizontalMargin,
                bounds.max.x - horizontalMargin);
            Vector3 target = new Vector3(targetX, bounds.min.y - 0.5f, origin.z);
            Vector2 direction = target - origin;
            SpawnBossBullet(origin, direction, 2.65f, 8.5f, lane % 2 != 0);
        }

        if (stage3WinderShotIndex % 6 == 0)
        {
            PlayEnemyBulletSound();
        }

        stage3WinderShotIndex++;
    }

    // Stage3 / 化学「復活液の即席レシピ」。暗い中弾を下部へ設置し、Bossが
    // Y位置を保ったまま一基ずつ同じXへ移動して照射し、発光した弾源から低速上方弾を撒きます。
    public void FireBossRevivalRecipe()
    {
        if (activeBulletPatternCoroutine != null || PlayerAreaCollider == null)
        {
            return;
        }

        activeBulletPatternCoroutine = StartCoroutine(FireRevivalRecipeRoutine());
    }

    private System.Collections.IEnumerator FireRevivalRecipeRoutine()
    {
        Bounds bounds = PlayerAreaCollider.bounds;
        EnemyBullet orbPrefab = activeLargeBulletPrefab != null
            ? activeLargeBulletPrefab
            : (activePrimaryBulletPrefab != null ? activePrimaryBulletPrefab : largeBulletPrefab);
        if (orbPrefab == null)
        {
            activeBulletPatternCoroutine = null;
            yield break;
        }

        const int orbCount = 5;
        EnemyBullet[] orbs = new EnemyBullet[orbCount];
        for (int i = 0; i < orbCount; i++)
        {
            float rate = (i + 0.5f) / orbCount;
            Vector3 position = new Vector3(
                Mathf.Lerp(bounds.min.x + 0.32f, bounds.max.x - 0.32f, rate),
                bounds.min.y,
                0f);
            EnemyBullet orb = Instantiate(orbPrefab, position, Quaternion.identity);
            orb.name = $"RevivalSolution_{i + 1}";
            orb.gameObject.tag = "Untagged";
            orb.Initialize(Vector2.up, 0f, 16f);
            orb.enabled = false;
            SpriteRenderer renderer = orb.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = new Color(0.2f, 0.13f, 0.3f, 0.68f);
            }
            orbs[i] = orb;
        }

        GetStage3FamiliarShotOrigins(orbCount * 1.15f);
        yield return new WaitForSeconds(0.65f);
        stage3PatternMovementOverride = true;
        float activationY = transform.position.y;

        for (int i = 0; i < orbs.Length; i++)
        {
            EnemyBullet orb = orbs[i];
            if (orb == null)
            {
                continue;
            }

            Vector3 target = new Vector3(
                orb.transform.position.x,
                activationY,
                transform.position.z);
            yield return MoveStage3BossTo(target, 0.54f);

            CreateStage3Laser(
                $"RevivalActivationLaser_{i + 1}",
                new[]
                {
                    (Vector2)transform.position,
                    (Vector2)orb.transform.position
                },
                0.24f,
                0.28f,
                0.38f,
                Vector2.zero,
                Stage3LaserPalette.Chemistry);
            PlayEnemyLaserSound();
            yield return new WaitForSeconds(0.29f);

            orb.gameObject.tag = "EnemyBullet";
            SpriteRenderer renderer = orb.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = new Color(0.78f, 0.92f, 1f, 1f);
            }

            int wayCount = GameDifficultyRuntime.AdjustBossWayCount(24);
            for (int way = 0; way < wayCount; way++)
            {
                float angle = Mathf.Lerp(12f, 168f, way / (wayCount - 1f));
                float speed = 0.68f + (way % 4) * 0.12f;
                SpawnBossBullet(orb.transform.position, AngleToDirection(angle), speed, 12f, way % 2 != 0);
            }

            PlayEnemyBulletSound();
            // 各調合を一つのリズムとして読めるよう、次の球へ移る前に余白を取ります。
            yield return new WaitForSeconds(0.82f);
        }

        Vector3 returnTarget = new Vector3(bounds.center.x, activationY, transform.position.z);
        yield return MoveStage3BossTo(returnTarget, 0.72f);
        stage3PatternMovementOverride = false;
        PickNextMoveTarget();
        activeBulletPatternCoroutine = null;
        if (activeStagePattern != null && activeStagePattern.bulletPatternId == 20)
        {
            // 外側の発射タイマーが実行中ルーチンを空振りしていても、次巡をすぐ再予約します。
            nextStagePatternFireTime = Time.time + GameDifficultyRuntime.ScaleBossFireInterval(0.65f);
        }
    }

    private System.Collections.IEnumerator MoveStage3BossTo(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        float safeDuration = Mathf.Max(0.05f, duration);
        float elapsed = 0f;
        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float rate = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / safeDuration));
            Vector3 previous = transform.position;
            transform.position = Vector3.Lerp(start, target, rate);
            SetAnimationDirection(transform.position - previous);
            yield return null;
        }

        transform.position = target;
    }

    // Stage3 / 畏怖「病原菌の運び」。左右へ展開した索敵端末が蛇行する保菌弾を運び、
    // 一定時間後に低速の胞子弾へ分裂させる最終スペルです。
    public void FireBossPathogenCarriers()
    {
        if (activeBulletPatternCoroutine != null)
        {
            return;
        }

        activeBulletPatternCoroutine = StartCoroutine(FirePathogenCarriersRoutine());
    }

    private System.Collections.IEnumerator FirePathogenCarriersRoutine()
    {
        // 展開指示と同時に周回位置から弾が現れないよう、端末の移動を短く見せてから発射します。
        GetStage3FamiliarShotOrigins(1.2f);
        yield return new WaitForSeconds(0.14f);
        System.Collections.Generic.List<Vector3> origins = GetStage3FamiliarShotOrigins(1.2f);
        // 全端末は展開させつつ弾源は交互の2体に絞り、分裂後も視認できる密度を保ちます。
        int sourceCount = Mathf.Min(2, origins.Count);
        for (int sourceIndex = 0; sourceIndex < sourceCount; sourceIndex++)
        {
            Vector3 origin = origins[(sourceIndex + stage3VolleyIndex) % origins.Count];
            for (int lane = -1; lane <= 1; lane++)
            {
                Vector2 direction = new Vector2(lane * 0.2f, -1f).normalized;
                float seedLifeTime = ResolvePatternBulletLifeTime(6f);
                EnemyBullet seed = SpawnBossBullet(origin, direction, 1.42f, seedLifeTime, (sourceIndex + lane) % 2 != 0);
                if (seed == null)
                {
                    continue;
                }

                seed.InitializeDelayedSway(
                    direction,
                    1.42f,
                    seedLifeTime,
                    lane == 0 ? 0.12f : 0f,
                    0.58f + sourceIndex * 0.08f,
                    3.4f,
                    stage3VolleyIndex * 0.55f + sourceIndex);
                StartCoroutine(BurstPathogenSeed(seed, 1.35f + lane * 0.08f));
            }
        }

        stage3VolleyIndex++;
        PlayEnemyBulletSound();
        activeBulletPatternCoroutine = null;
    }

    private System.Collections.IEnumerator BurstPathogenSeed(EnemyBullet seed, float delay)
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, delay));
        if (seed == null || activeStagePattern == null || activeStagePattern.bulletPatternId != 21)
        {
            yield break;
        }

        Vector3 burstPosition = seed.transform.position;
        Destroy(seed.gameObject);
        const int wayCount = 8;
        float angleOffset = stage3VolleyIndex * 9f;
        for (int i = 0; i < wayCount; i++)
        {
            float angle = angleOffset + i * (360f / wayCount);
            SpawnBossBullet(burstPosition, AngleToDirection(angle), 0.92f, 7.5f, i % 2 != 0);
        }
    }

    private void FireBossPathogenDifficultyPressure(int additionalBulletCount)
    {
        if (PlayerAreaCollider == null || Time.time < nextStage3DifficultyPressureTime)
        {
            return;
        }

        int hazardCount = Mathf.Clamp(additionalBulletCount, 1, 4);
        EnemyBullet mediumPrefab = GameManager != null
            ? GameManager.ResolveEnemyBulletPrefab(1209)
            : null;
        EnemyBullet largePrefab = activeLargeBulletPrefab != null
            ? activeLargeBulletPrefab
            : (GameManager != null ? GameManager.ResolveEnemyBulletPrefab(1142) : null);
        if (mediumPrefab == null && largePrefab == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        float margin = Mathf.Min(0.72f, bounds.size.x * 0.1f);
        float phaseShift = Mathf.PingPong(stage3VolleyIndex * 0.19f, 0.42f) - 0.21f;
        for (int i = 0; i < hazardCount; i++)
        {
            float rate = (i + 0.5f) / hazardCount;
            float x = Mathf.Clamp(
                Mathf.Lerp(bounds.min.x + margin, bounds.max.x - margin, rate) + phaseShift,
                bounds.min.x + margin,
                bounds.max.x - margin);
            Vector3 position = new Vector3(x, bounds.max.y - 0.18f, transform.position.z);
            bool useLarge = (i & 1) != 0;
            EnemyBullet prefab = useLarge && largePrefab != null ? largePrefab : mediumPrefab;
            if (prefab == null)
            {
                prefab = largePrefab;
            }

            EnemyBullet pressureBullet = Instantiate(prefab, position, Quaternion.identity);
            pressureBullet.name = useLarge ? "PathogenPressureLarge" : "PathogenPressureMedium";
            Vector2 direction = new Vector2(((i & 1) == 0 ? 1f : -1f) * 0.1f, -1f);
            pressureBullet.Initialize(direction, useLarge ? 0.48f : 0.72f, 13f);
        }

        nextStage3DifficultyPressureTime = Time.time + (hazardCount >= 4 ? 1.9f : 2.4f);
        PlayEnemyBulletSound();
    }

    private Stage3LaserHazard CreateStage3Laser(
        string objectName,
        System.Collections.Generic.IReadOnlyList<Vector2> worldPoints,
        float width,
        float warningSeconds,
        float activeSeconds,
        Vector2 velocity,
        Stage3LaserPalette palette = Stage3LaserPalette.Violet)
    {
        if (worldPoints == null || worldPoints.Count < 2)
        {
            return null;
        }

        GameObject laserObject = new GameObject(objectName);
        Stage3LaserHazard laser = laserObject.AddComponent<Stage3LaserHazard>();
        ConfigureStage3LaserPalette(laser, palette);
        laser.InitializeWorld(worldPoints, width, warningSeconds, activeSeconds, velocity);
        return laser;
    }

    private static void ConfigureStage3LaserPalette(Stage3LaserHazard laser, Stage3LaserPalette palette)
    {
        if (laser == null)
        {
            return;
        }

        switch (palette)
        {
            case Stage3LaserPalette.Rekka:
                laser.ConfigurePalette(
                    new Color(1f, 0.46f, 0.08f, 0.3f),
                    new Color(1f, 0.12f, 0.025f, 0.98f));
                break;
            case Stage3LaserPalette.Radar:
                laser.ConfigurePalette(
                    new Color(0.16f, 0.72f, 1f, 0.3f),
                    new Color(0.38f, 0.84f, 1f, 0.98f));
                break;
            case Stage3LaserPalette.Chemistry:
                laser.ConfigurePalette(
                    new Color(0.34f, 0.95f, 0.74f, 0.28f),
                    new Color(0.5f, 1f, 0.86f, 0.98f));
                break;
            case Stage3LaserPalette.Spark:
                laser.ConfigurePalette(
                    new Color(0.68f, 0.3f, 0.95f, 0.34f),
                    new Color(0.82f, 0.48f, 1f, 1f));
                break;
            default:
                laser.ConfigurePalette(
                    new Color(0.68f, 0.3f, 0.95f, 0.28f),
                    new Color(0.82f, 0.48f, 1f, 0.94f));
                break;
        }
    }

    private EnemyBullet SpawnStage3ReflectingBullet(
        Vector3 spawnPosition,
        Vector2 velocity,
        Bounds bounds,
        int reflectionCount,
        float lifeTime,
        bool useSecondary)
    {
        lifeTime = ResolvePatternBulletLifeTime(lifeTime);
        EnemyBullet prefab = useSecondary && activeSecondaryBulletPrefab != null
            ? activeSecondaryBulletPrefab
            : (activePrimaryBulletPrefab != null ? activePrimaryBulletPrefab : EnemyBulletPrefab);
        if (prefab == null)
        {
            return null;
        }

        EnemyBullet bullet = Instantiate(prefab, spawnPosition, Quaternion.identity);
        Stage3ReflectingBullet reflectingBullet = bullet.gameObject.AddComponent<Stage3ReflectingBullet>();
        reflectingBullet.Configure(velocity * GameDifficultyRuntime.BulletSpeedMultiplier, bounds, reflectionCount, lifeTime);
        return bullet;
    }

    private void FireEvenWayFromPoint(
        Vector3 spawnPosition,
        Vector3 targetPosition,
        int wayCount,
        float spreadAngle,
        float speed,
        float angleOffset,
        bool startWithSecondary)
    {
        Vector2 baseDirection = targetPosition - spawnPosition;
        float baseAngle = DirectionToAngle(baseDirection) + angleOffset;
        float step = wayCount > 1 ? spreadAngle / (wayCount - 1) : 0f;
        float startAngle = baseAngle - spreadAngle * 0.5f;

        for (int i = 0; i < wayCount; i++)
        {
            SpawnBossBullet(
                spawnPosition,
                AngleToDirection(startAngle + step * i),
                speed,
                smallBulletLifeTime,
                startWithSecondary ? i % 2 == 0 : i % 2 != 0);
        }
    }

    private EnemyBullet SpawnBossBullet(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime, bool useSecondary)
    {
        lifeTime = ResolvePatternBulletLifeTime(lifeTime);
        bool useFeatherDesign = activeBulletDesignPatternId == 6;
        EnemyBullet prefab = useFeatherDesign
            ? featherBulletPrefab
            : (useSecondary && activeSecondaryBulletPrefab != null
                ? activeSecondaryBulletPrefab
                : activePrimaryBulletPrefab);
        if (prefab == null)
        {
            return SpawnEnemyBullet(spawnPosition, direction, speed, lifeTime);
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(prefab, spawnPosition, Quaternion.identity);
        bullet.Initialize(direction, speed, lifeTime);
        return bullet;
    }

    private float ResolvePatternBulletLifeTime(float fallbackLifeTime)
    {
        if (activeStagePattern != null && activeStagePattern.overrideBulletLifetime)
        {
            return Mathf.Max(0.1f, activeStagePattern.bulletLifetimeSeconds);
        }

        return Mathf.Max(0.1f, fallbackLifeTime);
    }

    private EnemyBullet SpawnFeatherBullet(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime)
    {
        lifeTime = ResolvePatternBulletLifeTime(lifeTime);
        bool useOriginalFeather = activeBulletDesignPatternId == 5
            || activeBulletDesignPatternId == 6
            || activeBulletDesignPatternId == 9;
        EnemyBullet designedPrefab = !useOriginalFeather && activeSecondaryBulletPrefab != null
            ? activeSecondaryBulletPrefab
            : featherBulletPrefab;
        if (designedPrefab == null)
        {
            // Prefabが未設定でも弾幕自体が欠けないよう、通常弾へフォールバックします。
            return SpawnEnemyBullet(spawnPosition, direction, speed, lifeTime);
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(designedPrefab, spawnPosition, Quaternion.identity);
        bullet.Initialize(direction, speed, lifeTime);
        return bullet;
    }

    private System.Collections.IEnumerator FireOddWayWallBurstRoutine(int wayCount, int burstCount, float angleStep, float speed, float burstSpacingSeconds)
    {
        for (int burstIndex = 0; burstIndex < burstCount; burstIndex++)
        {
            FireAimedFan(wayCount, angleStep, speed);
            PlayEnemyBulletSound();
            if (burstIndex < burstCount - 1 && burstSpacingSeconds > 0f)
            {
                yield return new WaitForSeconds(burstSpacingSeconds);
            }
        }

        activeBulletPatternCoroutine = null;
    }

    private void ClearPreviousBulletPattern()
    {
        if (activeBulletPatternCoroutine != null)
        {
            StopCoroutine(activeBulletPatternCoroutine);
            activeBulletPatternCoroutine = null;
        }

        if (stage3RadarAimedShotCoroutine != null)
        {
            StopCoroutine(stage3RadarAimedShotCoroutine);
            stage3RadarAimedShotCoroutine = null;
        }

        if (stage3FrontSparkCoroutine != null)
        {
            StopCoroutine(stage3FrontSparkCoroutine);
            stage3FrontSparkCoroutine = null;
        }

        stage3PatternMovementOverride = false;
        stage3FrontSparkMovementLock = false;
        stage3StoneSources.Clear();
        stage3VolleyIndex = 0;
        stage3RadarWaveIndex = 0;
        stage3WinderShotIndex = 0;
        nextStage3DifficultyPressureTime = 0f;
        nextStage3FrontSparkTime = 0f;

        if (GameManager != null)
        {
            GameManager.ClearBossPatternBullets();
        }
    }

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        PlayerBullet playerBullet = other.GetComponent<PlayerBullet>();
        if (!isPhaseTransitionActive
            && playerBullet != null
            && activeSpellCardPattern != null
            && CurrentHealth - playerBullet.Damage <= 0)
        {
            EndActiveSpellCard(completedByTimeout: false);
        }

        base.OnTriggerEnter2D(other);
    }

    protected override void TakeDamage(int damage)
    {
        if (isPhaseTransitionActive)
        {
            return;
        }

        if (activeSpellCardPattern != null && CurrentHealth - damage <= 0)
        {
            EndActiveSpellCard(completedByTimeout: false);
        }

        SetCurrentHealthValue(CurrentHealth - damage);
        if (CurrentHealth > 0)
        {
            if (activeStagePattern != null && GetStagePatternForHealth() != activeStagePattern)
            {
                BeginPhaseTransition();
            }

            return;
        }

        if (usesFinalBossDefinition && currentHpGaugeNumber < totalHpGaugeCount)
        {
            OnHpGaugeBroken();
            return;
        }

        Defeat();
    }

    private void OnHpGaugeBroken()
    {
        if (GameManager != null)
        {
            GameManager.SpawnBossGaugeBreakItems(transform.position);
        }

        ClearPreviousBulletPattern();
        currentHpGaugeNumber++;
        SetCurrentHealthValue(InitialHealth);
        activeStagePattern = null;
        EndActiveSpellCard(completedByTimeout: false);
        ResetPhaseTimers();
        PickNextMoveTarget();
        BeginPhaseTransition();
    }

    private void BeginPhaseTransition()
    {
        if (isPhaseTransitionActive)
        {
            return;
        }

        EndActiveSpellCard(completedByTimeout: false);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBossPhaseSe();
        }
        ClearPreviousBulletPattern();
        activeStagePattern = null;
        isPhaseTransitionActive = true;
        phaseTransitionRoutine = StartCoroutine(WaitForPhaseTransition());
    }

    private System.Collections.IEnumerator WaitForPhaseTransition()
    {
        for (int frame = 0; frame < PhaseTransitionFrames; frame++)
        {
            yield return null;
        }

        isPhaseTransitionActive = false;
        phaseTransitionRoutine = null;
        ResetPhaseTimers();
        PickNextMoveTarget();
    }

    protected override void Defeat()
    {
        if (hasStartedDefeat)
        {
            return;
        }

        hasStartedDefeat = true;
        bool shouldEscape = !usesFinalBossDefinition;
        if (usesFinalBossDefinition)
        {
            BossDestructionEffect.TrySpawn(this);
        }

        if (usesFinalBossDefinition && GameManager != null)
        {
            GameManager.SpawnBossGaugeBreakItems(transform.position);
        }

        base.Defeat();

        if (shouldEscape)
        {
            StartCoroutine(EscapeAfterMidBossDefeat());
        }
    }

    private System.Collections.IEnumerator EscapeAfterMidBossDefeat()
    {
        isBattlePaused = true;
        ClearPreviousBulletPattern();

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D bossCollider in colliders)
        {
            bossCollider.enabled = false;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        Color[] initialColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            initialColors[i] = renderers[i].color;
        }

        Vector3 startPosition = transform.position;
        Vector3 endPosition = startPosition + new Vector3(midBossEscapeOffset.x, midBossEscapeOffset.y, 0f);
        if (PlayerAreaCollider != null)
        {
            Bounds bounds = PlayerAreaCollider.bounds;
            endPosition = new Vector3(bounds.max.x + midBossEscapeOffset.x, bounds.max.y + midBossEscapeOffset.y, startPosition.z);
        }

        int frameCount = Mathf.Max(1, midBossEscapeFrames);
        for (int frame = 0; frame < frameCount; frame++)
        {
            float rate = frame / (float)Mathf.Max(1, frameCount - 1);
            float easedRate = rate * rate * (3f - 2f * rate);
            transform.position = Vector3.Lerp(startPosition, endPosition, easedRate);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }

                Color color = initialColors[i];
                color.a *= 1f - rate;
                renderers[i].color = color;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private float DirectionToAngle(Vector2 direction)
    {
        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
