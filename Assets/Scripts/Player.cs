using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class Player : MonoBehaviour
{
    private const string SelectedPlayerKey = "SelectedPlayer";
    private const float MaximumPower = 5f;

    // キーボードやゲームパッドで移動するときの速度です。
    [SerializeField] private float moveSpeed = 5f;

    // ゲームパッドのスティックが少しだけ倒れている状態を無視するためのしきい値です。
    [SerializeField] private float gamepadDeadZone = 0.15f;

    // 低速モード中の移動速度倍率です。
    [SerializeField] private float slowMoveMultiplier = 0.6f;

    // Playerが発射する弾のプレハブです。InspectorからPlayerBulletプレハブを設定します。
    [SerializeField] private PlayerBullet playerBulletPrefab;

    // 弾を撃ってから次の弾を撃てるようになるまでの時間です。
    [SerializeField] private float bulletFireInterval = 0.12f;

    // 弾が上方向へ進む速度です。
    [SerializeField] private float bulletSpeed = 12f;

    // Playerの中心からどれだけ上にずらして弾を生成するかを決めます。
    [SerializeField] private float bulletSpawnYOffset = 0.35f;

    // 2way弾の左右の間隔です。値を大きくすると左右の弾が離れて出ます。
    [SerializeField] private float bulletTwoWaySpacing = 0.25f;

    // Power0時点のWay数です。今のショットをPower0の基準にします。
    [SerializeField] private int baseWayCount = 2;

    // Power最大時に追加されるWay数です。
    [SerializeField] private int maxPowerWayBonus = 5;

    // 高速モード中にPower追加Wayが広がる最大射角です。
    [SerializeField] private float fastShotSpreadAngle = 24f;

    // 生成した弾が自動で消えるまでの時間です。
    [SerializeField] private float bulletLifeTime = 3f;

    // Enemyの自機狙い弾が狙う位置です。未設定なら子オブジェクトのHitBoxを自動で探します。
    [SerializeField] private Transform hitBoxTransform;

    // Playerが移動できる範囲です。GameManagerから渡されない場合はPlayArea/PlayerAreaを探します。
    [SerializeField] private Collider2D playerAreaCollider;

    // この高さ以上にPlayerのHitBoxが入ると、PlayerArea内の未取得アイテムを自動回収します。
    [SerializeField] private float itemAutoCollectY = 5f;

    // Playerのフィールド用ドット絵を移動方向に合わせて切り替える担当です。
    [SerializeField] private DirectionalSpriteAnimator spriteAnimator;

    // 現在装備しているボムです。BombDefinitionを差し替えると別ボムにできます。
    [SerializeField] private BombDefinition equippedBomb;

    // タッチ座標をワールド座標へ変換するために使うメインカメラです。
    private Camera mainCamera;

    // タッチ操作中かどうかを覚えて、タッチ開始時の処理を一度だけ行うために使います。
    private bool isTouchMoving;
    private int movementTouchId = -1;

    // タッチ開始時の「指の位置」と「Playerの位置」の差です。これによりタッチ時のワープを防ぎます。
    private Vector3 touchOffset;

    // PlayerAreaから計算したPlayerの移動可能範囲です。
    private bool hasMoveBounds;
    private float moveMinX;
    private float moveMaxX;
    private float moveMinY;
    private float moveMaxY;

    // Playerの見た目や当たり判定の大きさを考慮して、壁にめり込まないようにするための値です。
    private Vector2 playerBoundsOffset;
    private Vector2 playerHalfSize;

    // 次に弾を撃てる時刻です。押しっぱなし時の連射間隔を管理します。
    private float nextBulletFireTime;

    private GameManager gameManager;
    // 被弾処理や復帰直後の無敵時間を管理する状態です。
    private bool isDead;
    private bool isInvincible;
    private bool controlsEnabled = true;
    private bool isBombActive;
    private float invincibleEndTime;
    // GameManagerから渡される現在Powerです。ショットのWay数計算に使います。
    private float currentPower;
    private PlayerGraze playerGraze;

    public PlayerShotType ActiveShotType { get; private set; }

    // Enemyの自機狙い弾が参照する座標です。HitBox未設定時はPlayer中心を返します。
    public Vector3 AimTargetPosition => hitBoxTransform != null ? hitBoxTransform.position : transform.position;
    // EnemyBulletに当たってよい状態かどうかを、HitBox側から確認します。
    public bool CanBeHit => !isDead && !isInvincible && (gameManager == null || gameManager.CanPlayerBeHitByEnemyBullet);

    public void Initialize(GameManager ownerGameManager, Collider2D moveAreaCollider)
    {
        // 被弾時にLifeを減らすため、生成元のGameManagerを覚えておきます。
        gameManager = ownerGameManager;
        playerAreaCollider = moveAreaCollider;
        CachePlayerAreaMoveBounds();
    }

    public void Initialize(GameManager ownerGameManager)
    {
        Initialize(ownerGameManager, playerAreaCollider);
    }

    public void OnHitByEnemyBullet()
    {
        if (!CanBeHit)
        {
            return;
        }

        isDead = true;

        if (gameManager != null)
        {
            gameManager.OnPlayerDestroyedByEnemyBullet(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetPower(float power)
    {
        currentPower = Mathf.Clamp(power, 0f, MaximumPower);
    }

    public void BeginInvincibility(float duration)
    {
        if (duration <= 0f)
        {
            isInvincible = false;
            return;
        }

        // 現在時刻から終了時刻を計算し、Updateで期限切れを確認します。
        isInvincible = true;
        invincibleEndTime = Time.time + duration;
    }

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;

        if (!controlsEnabled)
        {
            isTouchMoving = false;
            SetAnimationDirection(Vector2.zero);
        }
    }

    public void CollectPowerItem(PowerItem powerItem)
    {
        if (powerItem == null || gameManager == null)
        {
            return;
        }

        gameManager.AddPower(powerItem.PowerValue);
    }

    public void CollectBombItem(BombItem bombItem)
    {
        if (bombItem == null || gameManager == null)
        {
            return;
        }

        gameManager.AddBomb(1);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBombItemSe();
        }
    }

    public void CollectScoreItem(ScoreItem scoreItem)
    {
        if (scoreItem == null || gameManager == null)
        {
            return;
        }

        gameManager.AddScore(scoreItem.ScoreValue);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayScoreItemSe();
        }
    }

    public void AddGraze()
    {
        if (gameManager != null)
        {
            gameManager.AddGraze(1);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGrazeSe();
        }
    }

    public void SetGrazeRangeMultiplier(float multiplier)
    {
        if (playerGraze == null)
        {
            playerGraze = GetComponentInChildren<PlayerGraze>(true);
        }

        if (playerGraze != null)
        {
            playerGraze.SetRangeMultiplier(multiplier);
        }
    }

    private void Awake()
    {
        ApplySelectedShotType();

        // 毎フレームCamera.mainを探すと負荷になるため、起動時に一度だけ取得します。
        mainCamera = Camera.main;

        // 自機狙い弾はPlayer本体ではなく、できるだけHitBoxの中心を狙わせます。
        CacheHitBoxTransform();

        // Player自身の大きさを起動時に調べて、移動制限に使います。
        CachePlayerBounds();

        // Prefab側で未設定でも、子オブジェクトのVisualから自動で探します。
        CacheSpriteAnimator();

        playerGraze = GetComponentInChildren<PlayerGraze>(true);
    }

    private void Start()
    {
        if (!hasMoveBounds)
        {
            CachePlayerAreaMoveBounds();
        }
    }

    private void Update()
    {
        UpdateInvincibility();

        if (!controlsEnabled)
        {
            return;
        }

        HandleBomb();

        // 移動方法に関係なく、射撃ボタン押下中は一定間隔で弾を撃ちます。
        HandleShooting();

        // タッチ中は指の現在位置を優先し、差分加算による遅れを避けます。
        if (TryMoveByTouch())
        {
            ClampPositionInsidePlayerArea();
            UpdateItemAutoCollect();
            return;
        }

        // キーボードとゲームパッド入力を毎フレーム取得して、すぐ移動へ反映します。
        Vector2 moveInput = GetKeyboardInput() + GetGamepadInput();

        // 斜め移動が速くなりすぎないように、入力ベクトルの長さを最大1に制限します。
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        SetAnimationDirection(moveInput);

        float currentMoveSpeed = moveSpeed;

        if (moveInput != Vector2.zero && IsSlowModePressed())
        {
            currentMoveSpeed *= slowMoveMultiplier;
        }

        // Time.deltaTimeを掛けることで、フレームレートが変わっても移動速度を一定にします。
        transform.position += (Vector3)(moveInput * currentMoveSpeed * Time.deltaTime);

        // 入力方法に関係なく、最後にPlayerAreaの内側へ収めます。
        ClampPositionInsidePlayerArea();
        UpdateItemAutoCollect();
    }

    private void UpdateItemAutoCollect()
    {
        if (GetPlayerTopY() < itemAutoCollectY)
        {
            return;
        }

        Transform collectTarget = hitBoxTransform != null ? hitBoxTransform : transform;
        ItemBase[] items = FindObjectsByType<ItemBase>();
        foreach (ItemBase item in items)
        {
            if (item == null || item.IsCollected || !IsInsidePlayerArea(item.transform.position))
            {
                continue;
            }

            item.StartAttracting(collectTarget);
        }
    }

    private bool IsInsidePlayerArea(Vector3 worldPosition)
    {
        if (playerAreaCollider == null)
        {
            playerAreaCollider = FindPlayerAreaCollider();
        }

        if (playerAreaCollider == null)
        {
            return true;
        }

        return playerAreaCollider.bounds.Contains(worldPosition);
    }

    private float GetPlayerTopY()
    {
        if (TryGetObjectBounds(gameObject, out Bounds playerBounds))
        {
            return playerBounds.max.y;
        }

        return transform.position.y;
    }

    private Vector2 GetKeyboardInput()
    {
        Keyboard keyboard = Keyboard.current;

        // キーボードが接続されていない環境では入力なしとして扱います。
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        Vector2 input = Vector2.zero;

        // Aキーは射撃に使うため、左移動は左矢印キーで行います。
        if (keyboard.leftArrowKey.isPressed)
        {
            input.x -= 1f;
        }

        if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
        {
            input.x += 1f;
        }

        // Sキーはボムに使うため、下移動は下矢印キーで行います。
        if (keyboard.downArrowKey.isPressed)
        {
            input.y -= 1f;
        }

        // Wキーと上矢印キーのどちらでも上移動できるようにします。
        if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed)
        {
            input.y += 1f;
        }

        return input;
    }

    private void UpdateInvincibility()
    {
        if (!isInvincible || Time.time < invincibleEndTime)
        {
            return;
        }

        isInvincible = false;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayInvincibilityEndSe();
        }
    }

    private void HandleShooting()
    {
        if (!IsShootingPressed())
        {
            return;
        }

        if (Time.time < nextBulletFireTime)
        {
            return;
        }

        // 発射間隔を過ぎたときだけ弾を生成し、押しっぱなしの連射速度を一定にします。
        FirePowerBullets();
        nextBulletFireTime = Time.time + bulletFireInterval;
    }

    private bool IsShootingPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        // Zは一般的な弾幕STG配置、Aは従来配置としてどちらも利用できます。
        bool keyboardPressed = keyboard != null
            && (keyboard.zKey.isPressed || keyboard.aKey.isPressed);
        bool gamepadPressed = gamepad != null && gamepad.buttonSouth.isPressed;

        return keyboardPressed || gamepadPressed || MobileTouchControls.ShootHeld;
    }

    private void HandleBomb()
    {
        if (equippedBomb == null || isBombActive || !WasBombPressedThisFrame())
        {
            return;
        }

        if (gameManager == null || !gameManager.TryConsumeBomb())
        {
            return;
        }

        StartCoroutine(UseBomb(equippedBomb));
    }

    private bool WasBombPressedThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        // Xは一般的な弾幕STG配置、Sは従来配置としてどちらも利用できます。
        bool keyboardPressed = keyboard != null
            && (keyboard.xKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame);
        bool gamepadPressed = gamepad != null && gamepad.buttonWest.wasPressedThisFrame;

        return keyboardPressed || gamepadPressed || MobileTouchControls.ConsumeBombPressed();
    }

    private bool IsSlowModePressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        // Shiftは一般的な低速キー、Spaceは従来配置としてどちらも利用できます。
        bool keyboardPressed = keyboard != null
            && (keyboard.leftShiftKey.isPressed
                || keyboard.rightShiftKey.isPressed
                || keyboard.spaceKey.isPressed);
        bool gamepadPressed = gamepad != null && gamepad.leftShoulder.isPressed;

        return keyboardPressed || gamepadPressed || MobileTouchControls.SlowHeld;
    }

    private void FirePowerBullets()
    {
        if (playerBulletPrefab == null)
        {
            Debug.LogWarning("Player Bullet Prefabが設定されていません。PlayerのInspectorから設定してください。");
            return;
        }

        // Power0ではShot Typeごとの基本Way数で発射します。
        int powerWayBonus = GetPowerWayBonus();
        Vector3 basePosition = transform.position + Vector3.up * bulletSpawnYOffset;

        if (IsSlowModePressed())
        {
            // 低速モード中は追加弾も正面へ集め、狙いやすいショットにします。
            int focusedWayCount = baseWayCount + powerWayBonus;
            if (ActiveShotType == PlayerShotType.Wide)
            {
                // WIDEの最大8Wayは広範囲時の強みとし、低速集中時は6Wayへ抑えます。
                // Bossへ全弾を重ねた場合もFOCUSの正面火力が上回る役割分担です。
                focusedWayCount = Mathf.Min(focusedWayCount, 6);
            }

            FireStraightBullets(basePosition, focusedWayCount);
            PlayShotSound();
            return;
        }

        // 通常移動中は基本Wayに加え、Power分の拡散弾を追加します。
        FireStraightBullets(basePosition, baseWayCount);

        if (powerWayBonus <= 0)
        {
            PlayShotSound();
            return;
        }

        FireAdditionalSpreadBullets(basePosition, powerWayBonus);
        PlayShotSound();
    }

    private int GetPowerWayBonus()
    {
        // Shot Typeごとの最大Way数へ、0.0～5.0のPowerを段階的に割り当てます。
        float normalizedPower = Mathf.Clamp01(currentPower / MaximumPower);
        return Mathf.Clamp(
            Mathf.RoundToInt(normalizedPower * maxPowerWayBonus),
            0,
            maxPowerWayBonus);
    }

    private void ApplySelectedShotType()
    {
        int selectedPlayer = Mathf.Clamp(PlayerPrefs.GetInt(SelectedPlayerKey, 0), 0, 1);
        if (selectedPlayer == 0)
        {
            ActiveShotType = PlayerShotType.Focus;
            bulletFireInterval = 0.10f;
            baseWayCount = 2;
            maxPowerWayBonus = 4;
            fastShotSpreadAngle = 8f;
            return;
        }

        ActiveShotType = PlayerShotType.Wide;
        bulletFireInterval = 0.15f;
        baseWayCount = 3;
        maxPowerWayBonus = 5;
        fastShotSpreadAngle = 38f;
    }

    private void FireStraightBullets(Vector3 basePosition, int wayCount)
    {
        // wayCountが偶数/奇数どちらでも、中心を基準に左右対称へ並べます。
        for (int i = 0; i < wayCount; i++)
        {
            float offsetIndex = i - (wayCount - 1) * 0.5f;
            Vector3 bulletPosition = basePosition + Vector3.right * (offsetIndex * bulletTwoWaySpacing);
            SpawnBullet(bulletPosition, Vector2.up);
        }
    }

    private void FireAdditionalSpreadBullets(Vector3 basePosition, int powerWayBonus)
    {
        // 追加Wayは左右に角度を散らし、Powerが増えるほど広い範囲を攻撃します。
        for (int i = 0; i < powerWayBonus; i++)
        {
            float angle = GetSpreadAngle(i, powerWayBonus);
            Vector2 direction = AngleToDirection(angle);
            float offsetIndex = i - (powerWayBonus - 1) * 0.5f;
            Vector3 bulletPosition = basePosition + Vector3.right * (offsetIndex * bulletTwoWaySpacing);
            SpawnBullet(bulletPosition, direction);
        }
    }

    private float GetSpreadAngle(int index, int wayCount)
    {
        if (wayCount <= 1)
        {
            return 0f;
        }

        float t = index / (float)(wayCount - 1);
        return Mathf.Lerp(-fastShotSpreadAngle, fastShotSpreadAngle, t);
    }

    private Vector2 AngleToDirection(float angle)
    {
        float radians = (90f - angle) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)).normalized;
    }

    private void SpawnBullet(Vector3 spawnPosition, Vector2 direction)
    {
        // 弾の速度や寿命はPlayer側でまとめて管理し、Prefab側は直進処理に集中させます。
        PlayerBullet bullet = Instantiate(playerBulletPrefab, spawnPosition, Quaternion.identity);
        bullet.Initialize(direction, bulletSpeed, bulletLifeTime);
    }

    private void PlayShotSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerBulletSe();
        }
    }

    private System.Collections.IEnumerator UseBomb(BombDefinition bomb)
    {
        isBombActive = true;
        int startFrame = Time.frameCount;
        BeginInvincibility(bomb.InvincibleFrames / 60f);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBombSe(bomb.ActivationSound);
        }

        StartCoroutine(PlayBombCutIn(bomb));
        yield return StartCoroutine(FireBombBursts(bomb));

        while (Time.frameCount - startFrame < bomb.InvincibleFrames)
        {
            yield return null;
        }

        isBombActive = false;
    }

    private System.Collections.IEnumerator FireBombBursts(BombDefinition bomb)
    {
        for (int burstIndex = 0; burstIndex < bomb.BurstCount; burstIndex++)
        {
            FireBombWave(bomb);

            if (burstIndex < bomb.BurstCount - 1 && bomb.BurstInterval > 0f)
            {
                yield return new WaitForSeconds(bomb.BurstInterval);
            }
            else
            {
                yield return null;
            }
        }
    }

    private void FireBombWave(BombDefinition bomb)
    {
        if (bomb.BulletPrefab == null)
        {
            Debug.LogWarning($"{bomb.BombName}の弾Prefabが設定されていません。BombDefinitionを確認してください。");
            return;
        }

        Vector3 basePosition = transform.position + Vector3.up * bomb.BulletSpawnYOffset;
        int wayCount = bomb.WayCount;

        for (int i = 0; i < wayCount; i++)
        {
            float t = wayCount == 1 ? 0.5f : i / (float)(wayCount - 1);
            float angle = Mathf.Lerp(-bomb.SpreadAngle * 0.5f, bomb.SpreadAngle * 0.5f, t);
            float offsetIndex = i - (wayCount - 1) * 0.5f;
            Vector3 bulletPosition = basePosition + Vector3.right * (offsetIndex * bomb.BulletSpacing);
            PlayerBullet bullet = Instantiate(bomb.BulletPrefab, bulletPosition, Quaternion.identity);
            bullet.Initialize(AngleToDirection(angle), bomb.BulletSpeed, bomb.BulletLifeTime, bomb.BulletDamage, true);
        }
    }

    private System.Collections.IEnumerator PlayBombCutIn(BombDefinition bomb)
    {
        if (bomb.CutInSprite == null || playerAreaCollider == null || bomb.CutInFrames <= 0)
        {
            yield break;
        }

        Bounds areaBounds = playerAreaCollider.bounds;
        GameObject root = new GameObject($"{bomb.BombName}CutIn");
        SpriteRenderer portraitRenderer = root.AddComponent<SpriteRenderer>();
        portraitRenderer.sprite = bomb.CutInSprite;
        portraitRenderer.sortingOrder = bomb.CutInSortingOrder;

        TextMesh nameText = new GameObject("BombName").AddComponent<TextMesh>();
        nameText.transform.SetParent(root.transform, false);
        nameText.text = bomb.BombName;
        nameText.anchor = TextAnchor.MiddleCenter;
        nameText.alignment = TextAlignment.Center;
        nameText.characterSize = 0.32f;
        nameText.fontSize = 64;
        nameText.color = new Color(1f, 1f, 1f, 0f);
        JapaneseFontReference.ApplyDisplayTo(nameText);
        MeshRenderer textRenderer = nameText.GetComponent<MeshRenderer>();
        textRenderer.sortingOrder = bomb.CutInSortingOrder + 1;

        float targetHeight = areaBounds.size.y * 0.9f;
        float targetWidth = areaBounds.size.x * 0.5f;
        Vector3 spriteSize = bomb.CutInSprite.bounds.size;
        float scale = Mathf.Min(targetHeight / spriteSize.y, targetWidth / spriteSize.x);
        root.transform.localScale = Vector3.one * scale;

        Vector3 endPosition = new Vector3(areaBounds.center.x + areaBounds.size.x * 0.25f, areaBounds.center.y, -0.5f);
        Vector3 startPosition = endPosition + Vector3.right * 1.2f;
        nameText.transform.localPosition = new Vector3(0f, -spriteSize.y * 0.32f, 0f);

        for (int frame = 0; frame < bomb.CutInFrames; frame++)
        {
            float t = bomb.CutInFrames <= 1 ? 1f : frame / (float)(bomb.CutInFrames - 1);
            float easedT = 1f - Mathf.Pow(1f - t, 3f);
            float fade = t < 0.75f ? Mathf.Clamp01(t / 0.2f) : Mathf.Clamp01((1f - t) / 0.25f);
            Color portraitColor = new Color(1f, 1f, 1f, bomb.CutInAlpha * fade);
            Color textColor = new Color(1f, 1f, 1f, 0.95f * fade);

            root.transform.position = Vector3.Lerp(startPosition, endPosition, easedT);
            portraitRenderer.color = portraitColor;
            nameText.color = textColor;
            yield return null;
        }

        Destroy(root);
    }

    private Vector2 GetGamepadInput()
    {
        Gamepad gamepad = Gamepad.current;

        // ゲームパッドが接続されていない環境では入力なしとして扱います。
        if (gamepad == null)
        {
            return Vector2.zero;
        }

        // 左スティックとD-padのうち、より強く入力されている方を採用します。
        Vector2 stickInput = gamepad.leftStick.ReadValue();
        Vector2 dpadInput = gamepad.dpad.ReadValue();
        Vector2 input = stickInput.sqrMagnitude > dpadInput.sqrMagnitude ? stickInput : dpadInput;

        // スティックの微小な傾きによる勝手な移動を防ぎます。
        return input.magnitude < gamepadDeadZone ? Vector2.zero : input;
    }

    private bool TryMoveByTouch()
    {
        Touchscreen touchscreen = Touchscreen.current;

        if (!MobileTouchControls.IsEnabled || touchscreen == null)
        {
            isTouchMoving = false;
            movementTouchId = -1;
            return false;
        }

        TouchControl movementTouch = FindMovementTouch(touchscreen);
        if (movementTouch == null)
        {
            isTouchMoving = false;
            movementTouchId = -1;
            return false;
        }

        Vector2 screenPosition = movementTouch.position.ReadValue();
        Vector3 targetPosition = GetTouchWorldPosition(screenPosition);
        UnityEngine.InputSystem.TouchPhase touchPhase = movementTouch.phase.ReadValue();

        // タッチ開始時のズレを覚えておくと、指の位置へ急にワープしません。
        if (!isTouchMoving
            || movementTouchId != movementTouch.touchId.ReadValue()
            || touchPhase == UnityEngine.InputSystem.TouchPhase.Began)
        {
            isTouchMoving = true;
            movementTouchId = movementTouch.touchId.ReadValue();
            touchOffset = transform.position - targetPosition;
        }

        // 指の現在位置にオフセットを足した場所へ直接移動させ、操作の遅れを減らします。
        Vector3 nextPosition = targetPosition + touchOffset;
        SetAnimationDirection(nextPosition - transform.position);
        transform.position = nextPosition;
        return true;
    }

    private TouchControl FindMovementTouch(Touchscreen touchscreen)
    {
        foreach (TouchControl touch in touchscreen.touches)
        {
            if (!touch.press.isPressed)
            {
                continue;
            }

            int touchId = touch.touchId.ReadValue();
            if (touchId == movementTouchId)
            {
                return touch;
            }

            Vector2 screenPosition = touch.position.ReadValue();
            bool isInMovementArea = screenPosition.x <= Screen.width * 0.72f;
            bool isOverUi = EventSystem.current != null
                && EventSystem.current.IsPointerOverGameObject(touchId);
            if (movementTouchId < 0 && isInMovementArea && !isOverUi)
            {
                return touch;
            }
        }

        return null;
    }

    private Vector3 GetTouchWorldPosition(Vector2 screenPosition)
    {
        if (mainCamera == null)
        {
            return transform.position;
        }

        // ScreenToWorldPointはZ距離が必要なので、カメラからPlayerまでの距離を渡します。
        Vector3 screenPoint = screenPosition;
        screenPoint.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);

        // 変換後のZ座標はPlayerのZ座標に戻して、2D平面上だけを移動させます。
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(screenPoint);
        worldPosition.z = transform.position.z;

        return worldPosition;
    }

    private void CacheHitBoxTransform()
    {
        if (hitBoxTransform != null)
        {
            return;
        }

        Transform foundHitBox = transform.Find("HitBox");

        if (foundHitBox != null)
        {
            hitBoxTransform = foundHitBox;
        }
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
            spriteAnimator.SetMoveDirection(direction);
        }
    }

    private void CachePlayerBounds()
    {
        if (!TryGetObjectBounds(gameObject, out Bounds playerBounds))
        {
            playerBoundsOffset = Vector2.zero;
            playerHalfSize = Vector2.zero;
            return;
        }

        // Pivotが中心からずれているPlayerでも、実際の見た目/当たり判定が壁を越えないよう補正します。
        Vector3 centerOffset = playerBounds.center - transform.position;
        playerBoundsOffset = centerOffset;
        playerHalfSize = playerBounds.extents;
    }

    private void CachePlayerAreaMoveBounds()
    {
        hasMoveBounds = false;

        if (playerAreaCollider == null)
        {
            playerAreaCollider = FindPlayerAreaCollider();
        }

        if (playerAreaCollider == null)
        {
            Debug.LogWarning("PlayerAreaのCollider2Dが見つからないため、Playerの移動範囲制限を行いません。");
            return;
        }

        Bounds areaBounds = playerAreaCollider.bounds;
        moveMinX = areaBounds.min.x;
        moveMaxX = areaBounds.max.x;
        moveMinY = areaBounds.min.y;
        moveMaxY = areaBounds.max.y;
        hasMoveBounds = true;
    }

    private Collider2D FindPlayerAreaCollider()
    {
        GameObject areaObject = GameObject.Find("PlayArea");
        if (areaObject == null)
        {
            areaObject = GameObject.Find("PlayerArea");
        }

        return areaObject != null ? areaObject.GetComponent<Collider2D>() : null;
    }

    private bool TryGetObjectBounds(GameObject targetObject, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;

        // ColliderとRendererの両方を見ることで、見た目だけ/当たり判定だけの子にも対応します。
        Collider2D[] colliders2D = targetObject.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D targetCollider in colliders2D)
        {
            AddBounds(targetCollider.bounds, ref bounds, ref hasBounds);
        }

        Collider[] colliders = targetObject.GetComponentsInChildren<Collider>();
        foreach (Collider targetCollider in colliders)
        {
            AddBounds(targetCollider.bounds, ref bounds, ref hasBounds);
        }

        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>();
        foreach (Renderer targetRenderer in renderers)
        {
            AddBounds(targetRenderer.bounds, ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private void AddBounds(Bounds newBounds, ref Bounds currentBounds, ref bool hasBounds)
    {
        if (!hasBounds)
        {
            currentBounds = newBounds;
            hasBounds = true;
            return;
        }

        currentBounds.Encapsulate(newBounds);
    }

    private void ClampPositionInsidePlayerArea()
    {
        if (!hasMoveBounds)
        {
            return;
        }

        Vector3 position = transform.position;

        // Playerの端がPlayerAreaの内側を越えないよう、中心座標ではなく実際の大きさ込みで制限します。
        float minX = moveMinX - playerBoundsOffset.x + playerHalfSize.x;
        float maxX = moveMaxX - playerBoundsOffset.x - playerHalfSize.x;
        float minY = moveMinY - playerBoundsOffset.y + playerHalfSize.y;
        float maxY = moveMaxY - playerBoundsOffset.y - playerHalfSize.y;

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);
        transform.position = position;
    }
}

public enum PlayerShotType
{
    Focus,
    Wide
}
