using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

[ExecuteAlways]
public class StageBackgroundScroller : MonoBehaviour
{
#if UNITY_EDITOR
    private const string DefaultFullCameraBackgroundPath =
        "Assets/Materials/BackGroundImages/Game_BackGlound_Image.png";
#endif

    private static readonly Vector2[] FullCameraBackgroundUvs =
    {
        new Vector2(0f, 0f),
        new Vector2(1f, 0f),
        new Vector2(0f, 1f),
        new Vector2(1f, 1f)
    };

    private static readonly int[] FullCameraBackgroundTriangles = { 0, 2, 1, 2, 3, 1 };

    private enum BackgroundMode
    {
        Road,
        Boss,
        SpellCard
    }

    private sealed class VideoSlot
    {
        public Rect playAreaRect;
        public VideoPlayer player;
        public RenderTexture texture;
        public bool hasFirstFrame;
    }

    // 動画の準備中やEditor表示で使う静止画です。
    [SerializeField] private Texture2D backgroundTexture;

    // GIF内の高彩度矩形を合わせる対象です。
    [SerializeField] private Collider2D playerAreaCollider;

    // 背景の明るさです。弾の視認性を保つため動画にも適用します。
    [SerializeField, Range(0.1f, 1f)] private float backgroundBrightness = 1f;
    [SerializeField, Range(0.1f, 1f)] private float roadBrightnessMultiplier = 1f;
    [SerializeField, Range(0.1f, 1f)] private float bossBrightnessMultiplier = 1f;
    [SerializeField, Range(0.1f, 1f)] private float spellCardBrightnessMultiplier = 1f;

    [SerializeField] private int sortingOrder = -100;

    [Header("Full Camera Background")]
    // 全Stageでカメラ描画範囲全体へ敷く共通背景です。
    [SerializeField] private Texture2D fullCameraBackgroundTexture;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private int fullCameraBackgroundSortingOrder = short.MinValue;

    private readonly Dictionary<BackgroundMode, VideoSlot> videoSlots = new Dictionary<BackgroundMode, VideoSlot>();
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Material runtimeMaterial;
    private Mesh backgroundMesh;
    private Color[] meshColors;
    private VideoSlot activeSlot;
    private BackgroundMode activeMode = BackgroundMode.Road;
    private GameObject fullCameraBackgroundObject;
    private MeshFilter fullCameraBackgroundMeshFilter;
    private MeshRenderer fullCameraBackgroundRenderer;
    private Material fullCameraBackgroundMaterial;
    private Mesh fullCameraBackgroundMesh;
    private readonly Vector3[] fullCameraBackgroundVertices = new Vector3[4];
    private bool runtimeBackgroundPrepared;
    private bool hideRoadFallbackUntilFirstFrame;

    private void Awake()
    {
        CacheComponents();
        BuildFullCameraBackground();
        if (Application.isPlaying)
        {
            // GameManagerがStage固有のUV範囲を渡す前に、Scene保存時の旧背景を1フレーム描かないようにします。
            if (!runtimeBackgroundPrepared && meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }

            return;
        }

        BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
    }

    private void OnEnable()
    {
        CacheComponents();
        BuildFullCameraBackground();
        if (!Application.isPlaying)
        {
            BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
        }
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (fullCameraBackgroundTexture == null)
        {
            fullCameraBackgroundTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(
                DefaultFullCameraBackgroundPath);
        }
#endif

        CacheComponents();
        if (!Application.isPlaying)
        {
            BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
        }
    }

    private void LateUpdate()
    {
        // Game Viewのアスペクト変更にも追従し、常にカメラ四隅へぴったり合わせます。
        BuildFullCameraBackground();
    }

    private void OnDestroy()
    {
        ReleaseVideoSlots();
        ReleaseFullCameraBackground();

        if (runtimeMaterial != null)
        {
            if (Application.isPlaying)
            {
                Destroy(runtimeMaterial);
            }
            else
            {
                DestroyImmediate(runtimeMaterial);
            }
        }

        if (backgroundMesh != null)
        {
            if (Application.isPlaying)
            {
                Destroy(backgroundMesh);
            }
            else
            {
                DestroyImmediate(backgroundMesh);
            }
        }
    }

    private void CacheComponents()
    {
        if (meshFilter == null)
        {
            meshFilter = GetComponent<MeshFilter>();
        }

        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
        }

        if (playerAreaCollider == null)
        {
            GameObject areaObject = GameObject.Find("PlayArea");
            if (areaObject == null)
            {
                areaObject = GameObject.Find("PlayerArea");
            }

            playerAreaCollider = areaObject != null ? areaObject.GetComponent<Collider2D>() : null;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    public void ConfigureStageVideos(
        string roadVideoPath,
        Rect roadPlayAreaRect,
        string bossVideoPath,
        Rect bossPlayAreaRect,
        string spellVideoPath,
        Rect spellPlayAreaRect,
        Texture2D fallbackTexture,
        bool hideFallbackUntilFirstRoadFrame = false)
    {
        backgroundTexture = fallbackTexture != null ? fallbackTexture : backgroundTexture;
        hideRoadFallbackUntilFirstFrame = hideFallbackUntilFirstRoadFrame;
        ReleaseVideoSlots();

        if (!Application.isPlaying)
        {
            BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
            return;
        }

        CreateVideoSlot(BackgroundMode.Road, roadVideoPath, roadPlayAreaRect);
        CreateVideoSlot(BackgroundMode.Boss, bossVideoPath, bossPlayAreaRect);
        CreateVideoSlot(BackgroundMode.SpellCard, spellVideoPath, spellPlayAreaRect);
        ShowMode(BackgroundMode.Road);
    }

    public void ShowRoadBackground()
    {
        ShowMode(BackgroundMode.Road);
    }

    public void ShowBossBackground()
    {
        ShowMode(BackgroundMode.Boss);
    }

    public void ShowSpellCardBackground()
    {
        ShowMode(BackgroundMode.SpellCard);
    }

    public void SetModeBrightnessMultipliers(float road, float boss, float spellCard)
    {
        roadBrightnessMultiplier = Mathf.Clamp(road, 0.1f, 1f);
        bossBrightnessMultiplier = Mathf.Clamp(boss, 0.1f, 1f);
        spellCardBrightnessMultiplier = Mathf.Clamp(spellCard, 0.1f, 1f);
        ApplyBrightness();
    }

    public void SetBackgroundTexture(Texture2D texture)
    {
        if (texture == null)
        {
            return;
        }

        backgroundTexture = texture;
        runtimeBackgroundPrepared = true;
        BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
    }

    public void PrepareInitialBackground(Texture2D texture, Rect playAreaRect)
    {
        if (texture == null)
        {
            return;
        }

        CacheComponents();
        backgroundTexture = texture;
        runtimeBackgroundPrepared = true;
        BuildBackground(playAreaRect, backgroundTexture);
    }

    public void HideInitialBackground()
    {
        CacheComponents();
        runtimeBackgroundPrepared = false;
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }
    }

    private void CreateVideoSlot(BackgroundMode mode, string relativePath, Rect playAreaRect)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        GameObject playerObject = new GameObject($"{mode}BackgroundVideoPlayer")
        {
            hideFlags = HideFlags.DontSave
        };
        playerObject.transform.SetParent(transform, false);

        RenderTexture renderTexture = new RenderTexture(540, 960, 0, RenderTextureFormat.ARGB32)
        {
            name = $"{mode}BackgroundVideoTexture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        renderTexture.Create();

        VideoPlayer player = playerObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = true;
        player.waitForFirstFrame = true;
        player.skipOnDrop = true;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = renderTexture;
        player.source = VideoSource.Url;
        player.url = BuildStreamingAssetsPath(relativePath);
        player.sendFrameReadyEvents = true;

        VideoSlot slot = new VideoSlot
        {
            playAreaRect = SanitizePlayAreaRect(playAreaRect),
            player = player,
            texture = renderTexture
        };
        videoSlots[mode] = slot;

        player.prepareCompleted += _ => HandleVideoPrepared(slot);
        player.frameReady += (_, __) => HandleFirstFrameReady(slot);
        player.errorReceived += (_, message) => HandleVideoError(slot, relativePath, message);
        player.Prepare();
    }

    private void HandleVideoError(VideoSlot slot, string relativePath, string message)
    {
        Debug.LogWarning($"背景動画を再生できませんでした: {relativePath}\n{message}", this);
        if (slot == activeSlot)
        {
            hideRoadFallbackUntilFirstFrame = false;
            BuildBackground(slot.playAreaRect, backgroundTexture);
        }
    }

    private void HandleVideoPrepared(VideoSlot slot)
    {
        if (slot == null || slot.player == null)
        {
            return;
        }

        // 非表示の動画も先頭フレームまでデコードし、スペル開始時の黒フレームを防ぎます。
        slot.player.Play();
    }

    private void HandleFirstFrameReady(VideoSlot slot)
    {
        if (slot == null || slot.player == null || slot.hasFirstFrame)
        {
            return;
        }

        slot.hasFirstFrame = true;
        if (slot == activeSlot)
        {
            BuildBackground(slot.playAreaRect, slot.texture);
        }
        else
        {
            slot.player.Pause();
        }
    }

    private void ShowMode(BackgroundMode mode)
    {
        activeMode = mode;
        foreach (VideoSlot slot in videoSlots.Values)
        {
            if (slot.player != null && slot.player.isPlaying)
            {
                slot.player.Pause();
            }
        }

        if (!videoSlots.TryGetValue(mode, out activeSlot) || activeSlot == null)
        {
            activeSlot = null;
            BuildBackground(new Rect(0f, 0f, 1f, 1f), backgroundTexture);
            return;
        }

        Texture texture = activeSlot.hasFirstFrame ? activeSlot.texture : backgroundTexture;
        if (mode == BackgroundMode.Road
            && hideRoadFallbackUntilFirstFrame
            && !activeSlot.hasFirstFrame)
        {
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }

            return;
        }

        BuildBackground(activeSlot.playAreaRect, texture);

        if (activeSlot.player != null && activeSlot.player.isPrepared)
        {
            activeSlot.player.Play();
        }
    }

    private void BuildBackground(Rect playAreaRect, Texture texture)
    {
        if (meshFilter == null || meshRenderer == null || playerAreaCollider == null || texture == null)
        {
            return;
        }

        EnsureMaterial();
        runtimeMaterial.mainTexture = texture;
        runtimeMaterial.mainTextureScale = Vector2.one;
        runtimeMaterial.mainTextureOffset = Vector2.zero;
        meshRenderer.sharedMaterial = runtimeMaterial;
        meshRenderer.sortingOrder = sortingOrder;
        meshRenderer.enabled = true;

        Rect safeRect = SanitizePlayAreaRect(playAreaRect);
        Bounds playBounds = playerAreaCollider.bounds;

        if (backgroundMesh == null)
        {
            Mesh existingMesh = meshFilter.sharedMesh;
            bool canReuseExistingMesh = existingMesh != null
                && existingMesh.name == "StageBackgroundPlane"
                && (existingMesh.hideFlags & HideFlags.DontSave) != 0;
            backgroundMesh = canReuseExistingMesh
                ? existingMesh
                : new Mesh
                {
                    name = "StageBackgroundPlane",
                    hideFlags = HideFlags.DontSave
                };
        }

        // 高彩度の内側矩形だけをPlayAreaへ投影し、Stage背景がHUD・ロゴ領域へはみ出すのを防ぎます。
        // OnValidate中のDestroyImmediateは禁止されるため、同じMeshの内容だけを更新します。
        backgroundMesh.Clear();
        backgroundMesh.vertices = new[]
        {
            transform.InverseTransformPoint(new Vector3(playBounds.min.x, playBounds.min.y, 0f)),
            transform.InverseTransformPoint(new Vector3(playBounds.max.x, playBounds.min.y, 0f)),
            transform.InverseTransformPoint(new Vector3(playBounds.min.x, playBounds.max.y, 0f)),
            transform.InverseTransformPoint(new Vector3(playBounds.max.x, playBounds.max.y, 0f))
        };
        backgroundMesh.uv = new[]
        {
            new Vector2(safeRect.xMin, safeRect.yMin),
            new Vector2(safeRect.xMax, safeRect.yMin),
            new Vector2(safeRect.xMin, safeRect.yMax),
            new Vector2(safeRect.xMax, safeRect.yMax)
        };
        backgroundMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        backgroundMesh.RecalculateBounds();
        meshFilter.sharedMesh = backgroundMesh;
        ApplyBrightness();
    }

    private void BuildFullCameraBackground()
    {
        if (fullCameraBackgroundTexture == null)
        {
            if (fullCameraBackgroundRenderer != null)
            {
                fullCameraBackgroundRenderer.enabled = false;
            }

            return;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera == null)
        {
            return;
        }

        EnsureFullCameraBackgroundComponents();
        EnsureFullCameraBackgroundMaterial();

        fullCameraBackgroundMaterial.mainTexture = fullCameraBackgroundTexture;
        fullCameraBackgroundMaterial.mainTextureScale = Vector2.one;
        fullCameraBackgroundMaterial.mainTextureOffset = Vector2.zero;
        if (fullCameraBackgroundMaterial.HasProperty("_Color"))
        {
            fullCameraBackgroundMaterial.SetColor("_Color", Color.white);
        }

        fullCameraBackgroundRenderer.sharedMaterial = fullCameraBackgroundMaterial;
        fullCameraBackgroundRenderer.sortingLayerID = 0;
        fullCameraBackgroundRenderer.sortingOrder = fullCameraBackgroundSortingOrder;
        fullCameraBackgroundRenderer.enabled = true;

        float distance = Vector3.Dot(
            transform.position - targetCamera.transform.position,
            targetCamera.transform.forward);
        distance = Mathf.Max(targetCamera.nearClipPlane + 0.01f, distance);

        Transform backgroundTransform = fullCameraBackgroundObject.transform;
        Vector3 bottomLeft = targetCamera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
        Vector3 bottomRight = targetCamera.ViewportToWorldPoint(new Vector3(1f, 0f, distance));
        Vector3 topLeft = targetCamera.ViewportToWorldPoint(new Vector3(0f, 1f, distance));
        Vector3 topRight = targetCamera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));

        fullCameraBackgroundMesh.Clear();
        fullCameraBackgroundVertices[0] = backgroundTransform.InverseTransformPoint(bottomLeft);
        fullCameraBackgroundVertices[1] = backgroundTransform.InverseTransformPoint(bottomRight);
        fullCameraBackgroundVertices[2] = backgroundTransform.InverseTransformPoint(topLeft);
        fullCameraBackgroundVertices[3] = backgroundTransform.InverseTransformPoint(topRight);
        fullCameraBackgroundMesh.vertices = fullCameraBackgroundVertices;
        fullCameraBackgroundMesh.uv = FullCameraBackgroundUvs;
        fullCameraBackgroundMesh.triangles = FullCameraBackgroundTriangles;
        fullCameraBackgroundMesh.RecalculateBounds();
        fullCameraBackgroundMeshFilter.sharedMesh = fullCameraBackgroundMesh;
    }

    private void EnsureFullCameraBackgroundComponents()
    {
        if (fullCameraBackgroundObject == null)
        {
            Transform existingTransform = transform.Find("FullCameraBackground");
            if (existingTransform != null)
            {
                fullCameraBackgroundObject = existingTransform.gameObject;
            }
            else
            {
                fullCameraBackgroundObject = new GameObject("FullCameraBackground")
                {
                    hideFlags = HideFlags.DontSave
                };
                fullCameraBackgroundObject.transform.SetParent(transform, false);
            }
        }

        if (fullCameraBackgroundMeshFilter == null)
        {
            fullCameraBackgroundMeshFilter = fullCameraBackgroundObject.GetComponent<MeshFilter>();
            if (fullCameraBackgroundMeshFilter == null)
            {
                fullCameraBackgroundMeshFilter = fullCameraBackgroundObject.AddComponent<MeshFilter>();
            }
        }

        if (fullCameraBackgroundRenderer == null)
        {
            fullCameraBackgroundRenderer = fullCameraBackgroundObject.GetComponent<MeshRenderer>();
            if (fullCameraBackgroundRenderer == null)
            {
                fullCameraBackgroundRenderer = fullCameraBackgroundObject.AddComponent<MeshRenderer>();
            }
        }

        fullCameraBackgroundRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fullCameraBackgroundRenderer.receiveShadows = false;

        if (fullCameraBackgroundMesh == null)
        {
            Mesh existingMesh = fullCameraBackgroundMeshFilter.sharedMesh;
            bool canReuseExistingMesh = existingMesh != null
                && existingMesh.name == "FullCameraBackgroundPlane"
                && (existingMesh.hideFlags & HideFlags.DontSave) != 0;
            fullCameraBackgroundMesh = canReuseExistingMesh
                ? existingMesh
                : new Mesh
                {
                    name = "FullCameraBackgroundPlane",
                    hideFlags = HideFlags.DontSave
                };
            fullCameraBackgroundMesh.MarkDynamic();
        }
    }

    private void EnsureFullCameraBackgroundMaterial()
    {
        if (fullCameraBackgroundMaterial != null)
        {
            return;
        }

        Material existingMaterial = fullCameraBackgroundRenderer.sharedMaterial;
        bool canReuseExistingMaterial = existingMaterial != null
            && existingMaterial.name == "FullCameraBackgroundRuntimeMaterial"
            && (existingMaterial.hideFlags & HideFlags.DontSave) != 0;
        if (canReuseExistingMaterial)
        {
            fullCameraBackgroundMaterial = existingMaterial;
            return;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Texture");
        }

        fullCameraBackgroundMaterial = new Material(shader)
        {
            name = "FullCameraBackgroundRuntimeMaterial",
            hideFlags = HideFlags.DontSave
        };
    }

    private void ReleaseFullCameraBackground()
    {
        DestroyGeneratedObject(fullCameraBackgroundObject);
        DestroyGeneratedObject(fullCameraBackgroundMaterial);
        DestroyGeneratedObject(fullCameraBackgroundMesh);
        fullCameraBackgroundObject = null;
        fullCameraBackgroundMeshFilter = null;
        fullCameraBackgroundRenderer = null;
        fullCameraBackgroundMaterial = null;
        fullCameraBackgroundMesh = null;
    }

    private static void DestroyGeneratedObject(Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private void EnsureMaterial()
    {
        if (runtimeMaterial != null)
        {
            return;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Texture");
        }

        runtimeMaterial = new Material(shader)
        {
            name = "StageBackgroundRuntimeMaterial",
            hideFlags = HideFlags.DontSave
        };
    }

    private void ApplyBrightness()
    {
        float modeMultiplier;
        switch (activeMode)
        {
            case BackgroundMode.Boss:
                modeMultiplier = bossBrightnessMultiplier;
                break;
            case BackgroundMode.SpellCard:
                modeMultiplier = spellCardBrightnessMultiplier;
                break;
            default:
                modeMultiplier = roadBrightnessMultiplier;
                break;
        }

        float brightness = Mathf.Clamp01(backgroundBrightness * modeMultiplier);
        Color tint = new Color(brightness, brightness, brightness, 1f);

        if (runtimeMaterial != null && runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.SetColor("_Color", tint);
        }

        if (backgroundMesh == null)
        {
            return;
        }

        if (meshColors == null || meshColors.Length != 4)
        {
            meshColors = new Color[4];
        }

        for (int i = 0; i < meshColors.Length; i++)
        {
            meshColors[i] = tint;
        }

        backgroundMesh.colors = meshColors;
    }

    private void ReleaseVideoSlots()
    {
        foreach (VideoSlot slot in videoSlots.Values)
        {
            if (slot.player != null)
            {
                slot.player.Stop();
                if (Application.isPlaying)
                {
                    Destroy(slot.player.gameObject);
                }
                else
                {
                    DestroyImmediate(slot.player.gameObject);
                }
            }

            if (slot.texture != null)
            {
                slot.texture.Release();
                if (Application.isPlaying)
                {
                    Destroy(slot.texture);
                }
                else
                {
                    DestroyImmediate(slot.texture);
                }
            }
        }

        videoSlots.Clear();
        activeSlot = null;
    }

    private static Rect SanitizePlayAreaRect(Rect rect)
    {
        float width = Mathf.Clamp(rect.width, 0.01f, 1f);
        float height = Mathf.Clamp(rect.height, 0.01f, 1f);
        float x = Mathf.Clamp(rect.x, 0f, 1f - width);
        float y = Mathf.Clamp(rect.y, 0f, 1f - height);
        return new Rect(x, y, width, height);
    }

    private static string BuildStreamingAssetsPath(string relativePath)
    {
        string normalizedPath = relativePath.Replace('\\', '/').TrimStart('/');
        return Path.Combine(Application.streamingAssetsPath, normalizedPath).Replace('\\', '/');
    }
}
