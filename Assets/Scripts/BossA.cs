using UnityEngine;

public class BossA : Enemy
{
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
    private float externalRotatingAngle;
    private float spellCardEndTime;
    private int spellStartHitCount;
    private int spellStartBombUseCount;
    private TextMesh spellTimerText;
    private TextMesh spellNameText;
    private GameObject spellStatusRoot;
    private Coroutine activeBulletPatternCoroutine;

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

    protected override void MoveEnemy()
    {
        if (PlayerAreaCollider == null)
        {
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
            SpawnEnemyBullet(transform.position, AngleToDirection(angle), smallBulletSpeed + 0.8f, smallBulletLifeTime);
            SpawnEnemyBullet(transform.position, AngleToDirection(angle + 180f), smallBulletSpeed + 0.8f, smallBulletLifeTime);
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
            SpawnEnemyBullet(transform.position, direction, speed, smallBulletLifeTime);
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
            SpawnEnemyBullet(transform.position, AngleToDirection(startAngle + angleStep * i), speed, smallBulletLifeTime);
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
            EndActiveSpellCard(completedByTimeout: false);

            if (isChangingFromPreviousPattern)
            {
                ClearPreviousBulletPattern();
            }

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
        spellStartHitCount = GameManager != null ? GameManager.PlayerEnemyBulletHitCount : 0;
        spellStartBombUseCount = GameManager != null ? GameManager.BombUseCount : 0;
        CreateSpellCardTimer(spellPattern);
        StartCoroutine(PlaySpellCardCutIn(spellPattern));
    }

    private void UpdateSpellCard()
    {
        if (activeSpellCardPattern == null)
        {
            return;
        }

        float remainingSeconds = Mathf.Max(0f, spellCardEndTime - Time.time);
        if (spellTimerText != null)
        {
            spellTimerText.text = Mathf.CeilToInt(remainingSeconds).ToString("00");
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
        bool awardBonus = !completedByTimeout
            && GameManager != null
            && GameManager.PlayerEnemyBulletHitCount == spellStartHitCount
            && GameManager.BombUseCount == spellStartBombUseCount;

        DestroySpellCardTimer();
        activeSpellCardPattern = null;

        if (completedByTimeout)
        {
            // タイムアウト経由ではactiveStagePatternが先に解除されるため、ここで旧弾幕を確実に消します。
            ClearPreviousBulletPattern();
        }

        if (awardBonus && endedPattern.spellBonusScore > 0)
        {
            GameManager.AddScore(endedPattern.spellBonusScore);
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
        spellNameText.anchor = TextAnchor.MiddleCenter;
        spellNameText.alignment = TextAlignment.Center;
        spellNameText.characterSize = spellStatusNameCharacterSize;
        spellNameText.fontSize = 64;
        spellNameText.color = new Color(0.82f, 0.95f, 1f, 0.92f);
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
        spellTimerText.anchor = TextAnchor.MiddleCenter;
        spellTimerText.alignment = TextAlignment.Center;
        spellTimerText.characterSize = 0.06f;
        spellTimerText.fontSize = 72;
        spellTimerText.color = new Color(1f, 1f, 1f, 0.88f);
        spellTimerText.GetComponent<MeshRenderer>().sortingOrder = spellPattern.spellCutInSortingOrder + 2;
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
        return new Vector3(bounds.max.x + 1.62f, bounds.min.y + bounds.size.y * 0.21f, -0.5f);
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
        FireRotatingRing(wayCount, angleOffset + externalRotatingAngle, speed);
        externalRotatingAngle += 11f;
    }

    public void FireBossAimedFan(int wayCount, float angleStep, float speed)
    {
        FireAimedFan(wayCount, angleStep, speed);
    }

    public void FireBossSpiralPair(int pairCount, float speed)
    {
        for (int i = 0; i < pairCount; i++)
        {
            float angle = externalRotatingAngle + i * (360f / pairCount);
            SpawnEnemyBullet(transform.position, AngleToDirection(angle), speed, smallBulletLifeTime);
            SpawnEnemyBullet(transform.position, AngleToDirection(angle + 180f), speed, smallBulletLifeTime);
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

    public void FireBossCornerCrossEvenWay(int wayCount, float spreadAngle, float speed, float centerYOffset, float phaseSwing)
    {
        if (PlayerAreaCollider == null)
        {
            return;
        }

        Bounds bounds = PlayerAreaCollider.bounds;
        int evenWayCount = Mathf.Max(2, wayCount + (wayCount % 2));
        Vector3 leftCorner = new Vector3(bounds.min.x + 0.18f, bounds.max.y - 0.18f, 0f);
        Vector3 rightCorner = new Vector3(bounds.max.x - 0.18f, bounds.max.y - 0.18f, 0f);
        Vector3 crossPoint = new Vector3(bounds.center.x, bounds.center.y + centerYOffset, 0f);
        float swing = Mathf.Sin(externalRotatingAngle * Mathf.Deg2Rad) * phaseSwing;

        FireEvenWayFromPoint(leftCorner, crossPoint, evenWayCount, spreadAngle, speed, swing);
        FireEvenWayFromPoint(rightCorner, crossPoint, evenWayCount, spreadAngle, speed, -swing);
        externalRotatingAngle += 17f;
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
        if (PlayerAreaCollider == null || smallBulletPrefab == null || largeBulletPrefab == null)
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

            EnemyBullet smallBullet = Instantiate(smallBulletPrefab, spawnPosition, Quaternion.identity);
            smallBullet.Initialize(smallDirection.normalized, smallSpeed, travelSeconds + pauseSeconds + 2f);
            TransformingEnemyBullet transformingBullet = smallBullet.gameObject.AddComponent<TransformingEnemyBullet>();
            transformingBullet.Configure(smallBullet, largeBulletPrefab, travelSeconds, pauseSeconds, AngleToDirection(largeAngle), largeSpeed, 5.5f);
            if (i == bulletCount / 2)
            {
                // 小弾が大弾へ変化する瞬間に、中央から低速10Way小弾を同期発射します。
                transformingBullet.ConfigureRadialBurst(smallBulletPrefab, 10, 2.4f, 5.5f);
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
        float centerY = bounds.max.y - 0.65f;
        float centerWingWidth = Mathf.Min(1.15f, bounds.extents.x * 0.32f);
        FireEagleShape(bounds.center.x, centerY, pointCount, centerWingWidth, rushSpeed, placementDelay);

        // 正面の大きな鳥に加え、左右上端へ小さな随伴鳥を配置します。
        int sidePointCount = Mathf.Max(5, pointCount - 2);
        float sideWingWidth = centerWingWidth * 0.48f;
        float sideOffset = Mathf.Min(bounds.extents.x * 0.78f, 2.7f);
        FireEagleShape(bounds.center.x - sideOffset, centerY + 0.55f, sidePointCount, sideWingWidth, rushSpeed, placementDelay);
        FireEagleShape(bounds.center.x + sideOffset, centerY + 0.55f, sidePointCount, sideWingWidth, rushSpeed, placementDelay);
    }

    private void FireEagleShape(float formationCenterX, float centerY, int pointCount, float wingHalfWidth, float rushSpeed, float placementDelay)
    {
        for (int wing = 0; wing < 2; wing++)
        {
            float wingCenterX = formationCenterX + (wing == 0 ? -wingHalfWidth * 0.82f : wingHalfWidth * 0.82f);
            for (int i = 0; i < pointCount; i++)
            {
                float t = pointCount <= 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (float)(pointCount - 1));
                float x = wingCenterX + t * wingHalfWidth;
                // 2つの弧を並べ、全体でm字／双翼に見える隊列にします。
                float y = centerY - Mathf.Abs(t) * 0.72f;
                EnemyBullet bullet = SpawnEnemyBullet(new Vector3(x, y, 0f), Vector2.down, 0f, 9f);
                if (bullet != null)
                {
                    // 鳥型を一度見せてから、隊列を保ったまま一気に突入させます。
                    bullet.InitializeDelayed(Vector2.down, rushSpeed, 8f, placementDelay);
                }
            }
        }
    }

    private void FireEvenWayFromPoint(Vector3 spawnPosition, Vector3 targetPosition, int wayCount, float spreadAngle, float speed, float angleOffset)
    {
        Vector2 baseDirection = targetPosition - spawnPosition;
        float baseAngle = DirectionToAngle(baseDirection) + angleOffset;
        float step = wayCount > 1 ? spreadAngle / (wayCount - 1) : 0f;
        float startAngle = baseAngle - spreadAngle * 0.5f;

        for (int i = 0; i < wayCount; i++)
        {
            SpawnEnemyBullet(spawnPosition, AngleToDirection(startAngle + step * i), speed, smallBulletLifeTime);
        }
    }

    private EnemyBullet SpawnFeatherBullet(Vector3 spawnPosition, Vector2 direction, float speed, float lifeTime)
    {
        if (featherBulletPrefab == null)
        {
            // Prefabが未設定でも弾幕自体が欠けないよう、通常弾へフォールバックします。
            return SpawnEnemyBullet(spawnPosition, direction, speed, lifeTime);
        }

        if (direction == Vector2.zero)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(featherBulletPrefab, spawnPosition, Quaternion.identity);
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

        if (GameManager != null)
        {
            GameManager.ClearBossPatternBullets();
        }
    }

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        PlayerBullet playerBullet = other.GetComponent<PlayerBullet>();
        if (playerBullet != null && activeSpellCardPattern != null && CurrentHealth - playerBullet.Damage <= 0)
        {
            EndActiveSpellCard(completedByTimeout: false);
        }

        base.OnTriggerEnter2D(other);
    }

    protected override void TakeDamage(int damage)
    {
        if (activeSpellCardPattern != null && CurrentHealth - damage <= 0)
        {
            EndActiveSpellCard(completedByTimeout: false);
        }

        SetCurrentHealthValue(CurrentHealth - damage);
        if (CurrentHealth > 0)
        {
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
    }

    protected override void Defeat()
    {
        bool shouldEscape = !usesFinalBossDefinition;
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
