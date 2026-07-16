using UnityEngine;

public class DirectionalSpriteAnimator : MonoBehaviour
{
    // 実際にSpriteを表示するRendererです。未設定なら同じGameObjectか子から自動で探します。
    [SerializeField] private SpriteRenderer targetRenderer;

    // Tools/Animation Managerから管理できる共通アニメーション設定です。
    [SerializeField] private DirectionalSpriteAnimationSet animationSet;

    // 1秒あたり何コマ進めるかです。値を大きくすると歩き/移動アニメが速くなります。
    [SerializeField] private float framesPerSecond = 8f;

    // 停止中もアニメーションするかどうかです。Bossの浮遊感を出したい場合はtrueにします。
    [SerializeField] private bool animateWhenIdle;

    // 左右移動で片側のSpriteを反転利用するときに使います。
    [SerializeField] private bool flipLeftFrames;
    [SerializeField] private bool flipRightFrames;

    // 各方向へ移動したときに使うSprite配列です。
    [SerializeField] private Sprite[] frontFrames;
    [SerializeField] private Sprite[] backFrames;
    [SerializeField] private Sprite[] leftFrames;
    [SerializeField] private Sprite[] rightFrames;

    private Vector2 currentDirection = Vector2.down;
    private Vector2 lastNonZeroDirection = Vector2.down;
    private Sprite[] currentFrames;
    private int currentFrameIndex;
    private float nextFrameTime;

    public void SetMoveDirection(Vector2 direction)
    {
        currentDirection = direction;

        if (direction.sqrMagnitude > 0.0001f)
        {
            lastNonZeroDirection = direction.normalized;
        }
    }

    private void Awake()
    {
        CacheRenderer();
        ApplyDirectionFrame(forceReset: true);
    }

    private void Update()
    {
        ApplyDirectionFrame(forceReset: false);

        if (targetRenderer == null || currentFrames == null || currentFrames.Length == 0)
        {
            return;
        }

        if (!AnimateWhenIdle && currentDirection.sqrMagnitude <= 0.0001f)
        {
            currentFrameIndex = 0;
            targetRenderer.sprite = currentFrames[currentFrameIndex];
            return;
        }

        if (Time.time < nextFrameTime)
        {
            return;
        }

        currentFrameIndex = (currentFrameIndex + 1) % currentFrames.Length;
        targetRenderer.sprite = currentFrames[currentFrameIndex];
        nextFrameTime = Time.time + 1f / Mathf.Max(1f, FramesPerSecond);
    }

    private void CacheRenderer()
    {
        if (targetRenderer != null)
        {
            return;
        }

        targetRenderer = GetComponent<SpriteRenderer>();

        if (targetRenderer == null)
        {
            targetRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void ApplyDirectionFrame(bool forceReset)
    {
        if (targetRenderer == null)
        {
            return;
        }

        Sprite[] nextFrames = GetFramesForDirection(lastNonZeroDirection, out bool flipX);

        if (nextFrames == null || nextFrames.Length == 0)
        {
            return;
        }

        if (forceReset || currentFrames != nextFrames)
        {
            currentFrames = nextFrames;
            currentFrameIndex = 0;
            targetRenderer.sprite = currentFrames[currentFrameIndex];
            nextFrameTime = Time.time + 1f / Mathf.Max(1f, FramesPerSecond);
        }

        targetRenderer.flipX = flipX;
    }

    private Sprite[] GetFramesForDirection(Vector2 direction, out bool flipX)
    {
        flipX = false;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            if (direction.x < 0f && LeftFrames != null && LeftFrames.Length > 0)
            {
                flipX = FlipLeftFrames;
                return LeftFrames;
            }

            if (direction.x > 0f && RightFrames != null && RightFrames.Length > 0)
            {
                flipX = FlipRightFrames;
                return RightFrames;
            }
        }

        if (direction.y > 0f && BackFrames != null && BackFrames.Length > 0)
        {
            return BackFrames;
        }

        if (FrontFrames != null && FrontFrames.Length > 0)
        {
            return FrontFrames;
        }

        if (RightFrames != null && RightFrames.Length > 0)
        {
            flipX = FlipRightFrames;
            return RightFrames;
        }

        if (LeftFrames != null && LeftFrames.Length > 0)
        {
            flipX = FlipLeftFrames;
            return LeftFrames;
        }

        return BackFrames;
    }

    private float FramesPerSecond => animationSet != null ? animationSet.FramesPerSecond : framesPerSecond;
    private bool AnimateWhenIdle => animationSet != null ? animationSet.AnimateWhenIdle : animateWhenIdle;
    private bool FlipLeftFrames => animationSet != null ? animationSet.FlipLeftFrames : flipLeftFrames;
    private bool FlipRightFrames => animationSet != null ? animationSet.FlipRightFrames : flipRightFrames;
    private Sprite[] FrontFrames => animationSet != null ? animationSet.FrontFrames : frontFrames;
    private Sprite[] BackFrames => animationSet != null ? animationSet.BackFrames : backFrames;
    private Sprite[] LeftFrames => animationSet != null ? animationSet.LeftFrames : leftFrames;
    private Sprite[] RightFrames => animationSet != null ? animationSet.RightFrames : rightFrames;
}
