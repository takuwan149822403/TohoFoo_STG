using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MotherArrivalType
{
    Blue,
    Orange,
    Green,
    Rainbow
}

/// <summary>
/// グレイズをきっかけに出現する「カーチャン襲来」の移動、サークル効果、報酬を管理します。
/// 本体にはColliderを持たせず、弾消去とPlayer接触はサークル半径による判定だけで行います。
/// </summary>
public sealed class MotherArrival : MonoBehaviour
{
    [SerializeField] private MotherArrivalType motherType;
    [SerializeField, Min(1)] private int lifetimeFrames = 540;
    [SerializeField, Min(0.1f)] private float moveSpeed = 2.5f;
    [SerializeField, Min(0.1f)] private float auraRadius = 1.85f;
    [SerializeField, Range(0f, 1f)] private float bulletEraseProbability = 1f / 3f;
    [SerializeField, Min(0.1f)] private float enemyAvoidanceRadius = 0.65f;
    [SerializeField, Min(0f)] private float itemSpawnRadius = 0.7f;
    [SerializeField, Min(0f)] private float itemSpawnTopOffset = 0.25f;
    [SerializeField, Min(1)] private int rewardIntervalFrames = 30;
    [SerializeField, Min(0)] private int maxRewardItemCount = 10;
    [SerializeField, Min(1)] private int approachFrames = 180;
    [SerializeField, Min(0.1f)] private float patrolRadius = 1.1f;
    [SerializeField, Min(1)] private int departureFrames = 90;
    [SerializeField] private AudioClip movementSe;
    [SerializeField, Range(0f, 1f)] private float movementSeVolume = 1f;

    private const int GreenBombRequiredContactFrames = 300;
    private const int ProjectileRetryIntervalFrames = 30;
    private const float ReferenceFramesPerSecond = 60f;
    private const float WaypointArrivalDistance = 0.12f;
    // 敵弾（既定のsortingOrder 0）より背面に置き、弾道を隠さないようにします。
    private const int AuraSortingOrder = -3;

    // 虹カーチャンのScore/Powerが左右どちらかへ偏らない、固定の出現順です。
    private static readonly float[] RewardHorizontalOffsetPattern =
    {
        0f,
        0f,
        -0.35f,
        0.35f,
        0.35f,
        -0.35f,
        -0.75f,
        0.75f,
        0.75f,
        -0.75f
    };

    private static Sprite auraSprite;
    private static AudioSource sharedMovementAudioSource;
    private static int movementAudioUserCount;
    private static bool movementAudioSuppressedForDialogue;

    private readonly Dictionary<MonoBehaviour, float> nextProjectileEvaluationTimes = new Dictionary<MonoBehaviour, float>();
    private readonly List<MonoBehaviour> projectilesToRemove = new List<MonoBehaviour>();
    private GameManager gameManager;
    private AudioManager arrivalAudioManager;
    private Collider2D playAreaCollider;
    private ScoreItem scoreItemPrefab;
    private PowerItem powerItemPrefab;
    private BombItem bombItemPrefab;
    private Action<MotherArrival> finishedCallback;
    private Vector3 waypoint;
    private Vector3 patrolCenter;
    private Vector3 departureStartPosition;
    private Vector3 departureTargetPosition;
    private SpriteRenderer motherRenderer;
    private SpriteRenderer auraRenderer;
    private LineRenderer auraOutlineRenderer;
    private Material auraFillMaterial;
    private Material auraOutlineMaterial;
    private Color initialMotherColor;
    private Color initialAuraColor;
    private Color initialAuraOutlineColor;
    private float elapsedFrames;
    private float departureElapsedFrames;
    private float totalContactFrames;
    private int spawnedRewardItemCount;
    private bool initialized;
    private bool isPatrolling;
    private bool isDeparting;
    private bool isFinishing;
    private bool movementAudioRegistered;
    private bool bgmMixRegistered;

    public MotherArrivalType MotherType => motherType;
    public float AuraRadius => auraRadius;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSharedAudioState()
    {
        sharedMovementAudioSource = null;
        movementAudioUserCount = 0;
        movementAudioSuppressedForDialogue = false;
    }

    public static void SetDialogueAudioSuppressed(bool suppressed)
    {
        movementAudioSuppressedForDialogue = suppressed;
        if (sharedMovementAudioSource == null)
        {
            return;
        }

        if (suppressed)
        {
            sharedMovementAudioSource.Pause();
            return;
        }

        if (movementAudioUserCount <= 0 || sharedMovementAudioSource.clip == null)
        {
            return;
        }

        // Pause済みなら同じ再生位置から復帰します。会話中に生成されてまだ一度も
        // 再生していない音源の場合は、UnPauseでは始まらないためPlayへフォールバックします。
        sharedMovementAudioSource.UnPause();
        if (!sharedMovementAudioSource.isPlaying)
        {
            sharedMovementAudioSource.Play();
        }
    }

    public void Initialize(
        GameManager ownerGameManager,
        Collider2D playArea,
        ScoreItem scorePrefab,
        PowerItem powerPrefab,
        BombItem bombPrefab,
        Action<MotherArrival> onFinished)
    {
        gameManager = ownerGameManager;
        playAreaCollider = playArea;
        scoreItemPrefab = scorePrefab;
        powerItemPrefab = powerPrefab;
        bombItemPrefab = bombPrefab;
        finishedCallback = onFinished;
        initialized = true;

        BeginMovementAudio();
        if (arrivalAudioManager != null)
        {
            arrivalAudioManager.PlayMotherArrivalSe();
        }
        CreateAuraVisual();
        transform.position = ResolveEnemyOverlap(ClampInsidePlayArea(transform.position));
    }

    private void Update()
    {
        if (!initialized || isFinishing || Time.deltaTime <= 0f)
        {
            return;
        }

        float logicalFrameDelta = Time.deltaTime * ReferenceFramesPerSecond;
        if (isDeparting)
        {
            UpdateDeparture(logicalFrameDelta);
            return;
        }

        elapsedFrames += logicalFrameDelta;
        if (elapsedFrames <= approachFrames)
        {
            MoveTowardPlayer();
        }
        else
        {
            if (!isPatrolling)
            {
                BeginPatrol();
                isPatrolling = true;
            }

            MoveAroundPatrolCenter();
        }

        EvaluateProjectilesInsideAura();
        UpdatePlayerContactRewards(logicalFrameDelta);
        if (elapsedFrames >= lifetimeFrames)
        {
            BeginDeparture();
        }
    }

    private void MoveTowardPlayer()
    {
        Player player = gameManager != null ? gameManager.CurrentPlayer : null;
        Vector3 target = player != null
            ? player.transform.position
            : GetPlayAreaBounds().center;
        target.z = transform.position.z;

        Vector3 nextPosition = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        nextPosition = ClampInsidePlayArea(nextPosition);
        nextPosition = ResolveEnemyOverlap(nextPosition);
        transform.position = nextPosition;
    }

    private void BeginPatrol()
    {
        patrolCenter = transform.position;
        ChooseNewPatrolWaypoint();
    }

    private void MoveAroundPatrolCenter()
    {
        if ((waypoint - transform.position).sqrMagnitude <= WaypointArrivalDistance * WaypointArrivalDistance
            || IsEnemyTooClose(waypoint))
        {
            ChooseNewPatrolWaypoint();
        }

        Vector3 nextPosition = Vector3.MoveTowards(transform.position, waypoint, moveSpeed * Time.deltaTime);
        nextPosition = ClampInsidePlayArea(nextPosition);
        nextPosition = ResolveEnemyOverlap(nextPosition);
        transform.position = nextPosition;
    }

    private void ChooseNewPatrolWaypoint()
    {
        for (int attempt = 0; attempt < 16; attempt++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * patrolRadius;
            Vector3 candidate = ClampInsidePlayArea(patrolCenter + (Vector3)offset);
            if (!IsEnemyTooClose(candidate))
            {
                waypoint = candidate;
                return;
            }
        }

        waypoint = ClampInsidePlayArea(patrolCenter);
    }

    private void UpdatePlayerContactRewards(float logicalFrameDelta)
    {
        Player player = gameManager != null ? gameManager.CurrentPlayer : null;
        bool playerInside = player != null
            && ((Vector2)(player.transform.position - transform.position)).sqrMagnitude <= auraRadius * auraRadius;

        if (!playerInside)
        {
            return;
        }

        float previousContactFrames = totalContactFrames;
        totalContactFrames += logicalFrameDelta;
        if (motherType == MotherArrivalType.Green)
        {
            return;
        }

        int safeRewardIntervalFrames = Mathf.Max(1, rewardIntervalFrames);
        int safeMaxRewardItemCount = Mathf.Max(0, maxRewardItemCount);
        int previousRewardCount = Mathf.FloorToInt(previousContactFrames / safeRewardIntervalFrames);
        int currentRewardCount = Mathf.FloorToInt(totalContactFrames / safeRewardIntervalFrames);
        for (int rewardIndex = previousRewardCount; rewardIndex < currentRewardCount; rewardIndex++)
        {
            if (spawnedRewardItemCount >= safeMaxRewardItemCount)
            {
                break;
            }

            ItemBase rewardPrefab = null;
            if (motherType == MotherArrivalType.Blue)
            {
                rewardPrefab = scoreItemPrefab;
            }
            else if (motherType == MotherArrivalType.Orange)
            {
                rewardPrefab = powerItemPrefab;
            }
            else if (motherType == MotherArrivalType.Rainbow)
            {
                rewardPrefab = spawnedRewardItemCount % 2 == 0
                    ? scoreItemPrefab
                    : powerItemPrefab;
            }

            SpawnItem(rewardPrefab, spawnedRewardItemCount);
            spawnedRewardItemCount++;
        }
    }

    private void EvaluateProjectilesInsideAura()
    {
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(transform.position, auraRadius);
        for (int i = 0; i < overlaps.Length; i++)
        {
            MonoBehaviour projectile = ResolveHostileProjectile(overlaps[i]);
            if (projectile == null)
            {
                continue;
            }

            if (nextProjectileEvaluationTimes.TryGetValue(projectile, out float nextEvaluationTime))
            {
                if (Time.time < nextEvaluationTime)
                {
                    continue;
                }

                nextProjectileEvaluationTimes[projectile] = Time.time
                    + ProjectileRetryIntervalFrames / ReferenceFramesPerSecond;
            }
            else
            {
                nextProjectileEvaluationTimes.Add(
                    projectile,
                    Time.time + ProjectileRetryIntervalFrames / ReferenceFramesPerSecond);
            }

            if (UnityEngine.Random.value < bulletEraseProbability)
            {
                Destroy(projectile.gameObject);
            }
        }

        projectilesToRemove.Clear();
        foreach (KeyValuePair<MonoBehaviour, float> pair in nextProjectileEvaluationTimes)
        {
            if (pair.Key == null)
            {
                projectilesToRemove.Add(pair.Key);
            }
        }

        for (int i = 0; i < projectilesToRemove.Count; i++)
        {
            nextProjectileEvaluationTimes.Remove(projectilesToRemove[i]);
        }
    }

    private static MonoBehaviour ResolveHostileProjectile(Collider2D other)
    {
        if (other == null)
        {
            return null;
        }

        EnemyBullet enemyBullet = other.GetComponentInParent<EnemyBullet>();
        if (enemyBullet != null)
        {
            return enemyBullet;
        }

        EnemyLaserBullet straightLaser = other.GetComponentInParent<EnemyLaserBullet>();
        if (straightLaser != null)
        {
            return straightLaser;
        }

        CurvedEnemyLaser curvedLaser = other.GetComponentInParent<CurvedEnemyLaser>();
        return curvedLaser;
    }

    private void SpawnItem(ItemBase itemPrefab, int sequenceIndex)
    {
        if (itemPrefab == null)
        {
            return;
        }

        int patternIndex = Mathf.Abs(sequenceIndex) % RewardHorizontalOffsetPattern.Length;
        float horizontalOffset = RewardHorizontalOffsetPattern[patternIndex] * itemSpawnRadius;
        Vector3 spawnPosition = transform.position + new Vector3(
            horizontalOffset,
            auraRadius + itemSpawnTopOffset,
            0f);
        spawnPosition = ClampInsidePlayArea(spawnPosition);
        Instantiate(itemPrefab, spawnPosition, Quaternion.identity);
        if (arrivalAudioManager != null)
        {
            arrivalAudioManager.PlayMotherRewardSe();
        }
    }

    private bool IsEnemyTooClose(Vector3 position)
    {
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(position, enemyAvoidanceRadius);
        for (int i = 0; i < overlaps.Length; i++)
        {
            if (overlaps[i] != null && overlaps[i].GetComponentInParent<Enemy>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 ResolveEnemyOverlap(Vector3 position, bool clampVerticallyInsidePlayArea = true)
    {
        Vector3 resolved = position;
        for (int pass = 0; pass < 4; pass++)
        {
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(resolved, enemyAvoidanceRadius);
            bool moved = false;
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D enemyCollider = overlaps[i];
                if (enemyCollider == null || enemyCollider.GetComponentInParent<Enemy>() == null)
                {
                    continue;
                }

                Bounds enemyBounds = enemyCollider.bounds;
                float left = enemyBounds.min.x - enemyAvoidanceRadius;
                float right = enemyBounds.max.x + enemyAvoidanceRadius;
                float bottom = enemyBounds.min.y - enemyAvoidanceRadius;
                float top = enemyBounds.max.y + enemyAvoidanceRadius;

                float distanceLeft = Mathf.Abs(resolved.x - left);
                float distanceRight = Mathf.Abs(right - resolved.x);
                float distanceBottom = Mathf.Abs(resolved.y - bottom);
                float distanceTop = Mathf.Abs(top - resolved.y);
                float nearest = Mathf.Min(distanceLeft, distanceRight, distanceBottom, distanceTop);

                if (nearest == distanceLeft)
                {
                    resolved.x = left - 0.02f;
                }
                else if (nearest == distanceRight)
                {
                    resolved.x = right + 0.02f;
                }
                else if (nearest == distanceBottom)
                {
                    resolved.y = bottom - 0.02f;
                }
                else
                {
                    resolved.y = top + 0.02f;
                }

                resolved = clampVerticallyInsidePlayArea
                    ? ClampInsidePlayArea(resolved)
                    : ClampDeparturePosition(resolved);
                moved = true;
            }

            if (!moved)
            {
                break;
            }
        }

        return resolved;
    }

    private Vector3 ClampDeparturePosition(Vector3 position)
    {
        Bounds bounds = GetPlayAreaBounds();
        position.x = Mathf.Clamp(position.x, bounds.min.x + 0.15f, bounds.max.x - 0.15f);
        return position;
    }

    private Vector3 ClampInsidePlayArea(Vector3 position)
    {
        Bounds bounds = GetPlayAreaBounds();
        float inset = 0.15f;
        position.x = Mathf.Clamp(position.x, bounds.min.x + inset, bounds.max.x - inset);
        position.y = Mathf.Clamp(position.y, bounds.min.y + inset, bounds.max.y - inset);
        return position;
    }

    private Bounds GetPlayAreaBounds()
    {
        if (playAreaCollider != null)
        {
            return playAreaCollider.bounds;
        }

        return new Bounds(transform.position, new Vector3(10f, 10f, 1f));
    }

    private void CreateAuraVisual()
    {
        GameObject auraObject = new GameObject("MotherAura");
        auraObject.transform.SetParent(transform, false);

        auraRenderer = auraObject.AddComponent<SpriteRenderer>();
        auraRenderer.sprite = GetOrCreateAuraSprite();
        auraRenderer.color = GetAuraColor();

        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader == null)
        {
            spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }

        if (spriteShader != null)
        {
            auraFillMaterial = new Material(spriteShader)
            {
                name = "MotherAuraFillMaterial",
                hideFlags = HideFlags.DontSave
            };
            auraRenderer.sharedMaterial = auraFillMaterial;
        }

        motherRenderer = GetComponent<SpriteRenderer>();
        if (motherRenderer != null)
        {
            auraRenderer.sortingLayerID = motherRenderer.sortingLayerID;
            auraRenderer.sortingOrder = AuraSortingOrder;
            motherRenderer.sortingOrder = AuraSortingOrder + 2;
        }

        Vector3 worldScale = transform.lossyScale;
        float diameter = auraRadius * 2f;
        auraObject.transform.localScale = new Vector3(
            diameter / Mathf.Max(0.0001f, Mathf.Abs(worldScale.x)),
            diameter / Mathf.Max(0.0001f, Mathf.Abs(worldScale.y)),
            1f);

        CreateAuraOutline(auraObject, spriteShader);

        initialAuraColor = auraRenderer.color;
        initialMotherColor = motherRenderer != null ? motherRenderer.color : Color.white;
    }

    private void CreateAuraOutline(GameObject auraObject, Shader spriteShader)
    {
        GameObject outlineObject = new GameObject("MotherAuraOutline");
        outlineObject.transform.SetParent(auraObject.transform, false);
        auraOutlineRenderer = outlineObject.AddComponent<LineRenderer>();
        auraOutlineRenderer.useWorldSpace = false;
        auraOutlineRenderer.loop = true;
        auraOutlineRenderer.positionCount = 96;
        auraOutlineRenderer.startWidth = 0.022f;
        auraOutlineRenderer.endWidth = 0.022f;
        auraOutlineRenderer.numCornerVertices = 2;
        auraOutlineRenderer.numCapVertices = 2;

        Color outlineColor = GetAuraColor();
        outlineColor.a = 0.82f;
        auraOutlineRenderer.startColor = outlineColor;
        auraOutlineRenderer.endColor = outlineColor;
        initialAuraOutlineColor = outlineColor;

        if (spriteShader != null)
        {
            auraOutlineMaterial = new Material(spriteShader)
            {
                name = "MotherAuraOutlineMaterial",
                hideFlags = HideFlags.DontSave
            };
            auraOutlineRenderer.sharedMaterial = auraOutlineMaterial;
        }

        auraOutlineRenderer.sortingLayerID = auraRenderer.sortingLayerID;
        auraOutlineRenderer.sortingOrder = auraRenderer.sortingOrder + 1;
        for (int i = 0; i < auraOutlineRenderer.positionCount; i++)
        {
            float angle = i / (float)auraOutlineRenderer.positionCount * Mathf.PI * 2f;
            auraOutlineRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.5f, Mathf.Sin(angle) * 0.5f, 0f));
        }
    }

    private Color GetAuraColor()
    {
        switch (motherType)
        {
            case MotherArrivalType.Blue:
                return new Color(0.28f, 0.7f, 1f, 0.52f);
            case MotherArrivalType.Orange:
                return new Color(1f, 0.55f, 0.2f, 0.52f);
            case MotherArrivalType.Green:
                return new Color(0.35f, 1f, 0.5f, 0.52f);
            default:
                return new Color(0.88f, 0.55f, 1f, 0.52f);
        }
    }

    private void BeginDeparture()
    {
        if (isDeparting || isFinishing)
        {
            return;
        }

        isDeparting = true;
        if (arrivalAudioManager != null)
        {
            arrivalAudioManager.PlayMotherDepartSe();
        }
        departureElapsedFrames = 0;
        departureStartPosition = transform.position;
        Bounds bounds = GetPlayAreaBounds();
        departureTargetPosition = new Vector3(
            transform.position.x,
            bounds.max.y + 1.25f,
            transform.position.z);

        if (motherType == MotherArrivalType.Green
            && totalContactFrames >= GreenBombRequiredContactFrames)
        {
            SpawnItem(bombItemPrefab, 0);
        }
    }

    private void UpdateDeparture(float logicalFrameDelta)
    {
        departureElapsedFrames += logicalFrameDelta;
        float progress = Mathf.Clamp01(departureElapsedFrames / (float)Mathf.Max(1, departureFrames));
        float smoothedProgress = Mathf.SmoothStep(0f, 1f, progress);
        Vector3 desiredPosition = Vector3.Lerp(departureStartPosition, departureTargetPosition, smoothedProgress);
        transform.position = ResolveEnemyOverlap(desiredPosition, false);
        SetVisualAlpha(1f - smoothedProgress);

        if (departureElapsedFrames >= departureFrames)
        {
            FinishArrival();
        }
    }

    private void SetVisualAlpha(float alphaMultiplier)
    {
        if (motherRenderer != null)
        {
            Color color = initialMotherColor;
            color.a *= Mathf.Clamp01(alphaMultiplier);
            motherRenderer.color = color;
        }

        if (auraRenderer != null)
        {
            Color color = initialAuraColor;
            color.a *= Mathf.Clamp01(alphaMultiplier);
            auraRenderer.color = color;
        }

        if (auraOutlineRenderer != null)
        {
            Color color = initialAuraOutlineColor;
            color.a *= Mathf.Clamp01(alphaMultiplier);
            auraOutlineRenderer.startColor = color;
            auraOutlineRenderer.endColor = color;
        }
    }

    private void BeginMovementAudio()
    {
        arrivalAudioManager = AudioManager.Instance;
        if (arrivalAudioManager != null)
        {
            arrivalAudioManager.BeginMotherArrivalMix();
            bgmMixRegistered = true;
        }

        if (movementSe == null)
        {
            Debug.LogWarning($"{name}: movementSeにse_mother_moveが設定されていません。");
            return;
        }

        if (sharedMovementAudioSource == null)
        {
            movementAudioUserCount = 0;
            GameObject audioObject = new GameObject("MotherMovementAudio");
            if (gameManager != null)
            {
                audioObject.transform.SetParent(gameManager.transform, false);
            }

            sharedMovementAudioSource = audioObject.AddComponent<AudioSource>();
            sharedMovementAudioSource.playOnAwake = false;
            sharedMovementAudioSource.loop = true;
            sharedMovementAudioSource.spatialBlend = 0f;
            sharedMovementAudioSource.volume = movementSeVolume;
            sharedMovementAudioSource.priority = 32;
            sharedMovementAudioSource.mute = false;
        }

        movementAudioUserCount++;
        movementAudioRegistered = true;
        if (sharedMovementAudioSource.isPlaying)
        {
            return;
        }

        sharedMovementAudioSource.clip = movementSe;
        sharedMovementAudioSource.volume = movementSeVolume;
        if (movementSe.loadState == AudioDataLoadState.Unloaded)
        {
            movementSe.LoadAudioData();
        }

        if (movementAudioSuppressedForDialogue)
        {
            return;
        }

        sharedMovementAudioSource.Play();
        StartCoroutine(EnsureMovementAudioPlayback(movementSe));
        Debug.Log($"カーチャン移動SEを再生開始: {movementSe.name}");
    }

    private IEnumerator EnsureMovementAudioPlayback(AudioClip clip)
    {
        while (clip != null && clip.loadState == AudioDataLoadState.Loading)
        {
            yield return null;
        }

        if (!movementAudioRegistered
            || movementAudioUserCount <= 0
            || sharedMovementAudioSource == null
            || clip == null
            || movementAudioSuppressedForDialogue)
        {
            yield break;
        }

        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogError($"カーチャン移動SEを読み込めませんでした: {clip.name} ({clip.loadState})");
            yield break;
        }

        if (!sharedMovementAudioSource.isPlaying)
        {
            sharedMovementAudioSource.clip = clip;
            sharedMovementAudioSource.Play();
        }

        yield return null;
        if (sharedMovementAudioSource != null && !sharedMovementAudioSource.isPlaying)
        {
            Debug.LogError("カーチャン移動SEのAudioSourceが再生状態になりませんでした。");
        }
    }

    private void EndMovementAudio()
    {
        if (bgmMixRegistered)
        {
            if (arrivalAudioManager != null)
            {
                arrivalAudioManager.EndMotherArrivalMix();
            }

            bgmMixRegistered = false;
        }

        if (!movementAudioRegistered)
        {
            return;
        }

        movementAudioRegistered = false;
        movementAudioUserCount = Mathf.Max(0, movementAudioUserCount - 1);
        if (movementAudioUserCount > 0 || sharedMovementAudioSource == null)
        {
            return;
        }

        sharedMovementAudioSource.Stop();
        Destroy(sharedMovementAudioSource.gameObject);
        sharedMovementAudioSource = null;
    }

    private static Sprite GetOrCreateAuraSprite()
    {
        if (auraSprite != null)
        {
            return auraSprite;
        }

        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "MotherAuraTexture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float normalizedDistance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = 1f - Mathf.SmoothStep(0.82f, 1f, normalizedDistance);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        auraSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        auraSprite.name = "MotherAuraSprite";
        auraSprite.hideFlags = HideFlags.DontSave;
        return auraSprite;
    }

    private void FinishArrival()
    {
        if (isFinishing)
        {
            return;
        }

        isFinishing = true;
        NotifyFinished();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        NotifyFinished();

        if (auraFillMaterial != null)
        {
            Destroy(auraFillMaterial);
        }

        if (auraOutlineMaterial != null)
        {
            Destroy(auraOutlineMaterial);
        }
    }

    private void NotifyFinished()
    {
        EndMovementAudio();

        if (finishedCallback == null)
        {
            return;
        }

        Action<MotherArrival> callback = finishedCallback;
        finishedCallback = null;
        callback.Invoke(this);
    }
}
