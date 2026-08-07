using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(LineRenderer))]
public sealed class Stage3LaserHazard : MonoBehaviour
{
    [HideInInspector] public bool isGraze;

    [Header("Visual")]
    [SerializeField] private Color warningColor = new Color(0.68f, 0.3f, 0.95f, 0.28f);
    [SerializeField] private Color activeColor = new Color(0.82f, 0.48f, 1f, 0.94f);
    [SerializeField, Min(0.01f)] private float defaultWidth = 0.28f;
    [SerializeField] private int sortingOrder = 40;
    [SerializeField] private Material laserMaterial;

    [Header("Beam Layers")]
    [SerializeField, Min(1f)] private float glowWidthMultiplier = 1.9f;
    [SerializeField, Min(1f)] private float rimWidthMultiplier = 1.3f;
    [SerializeField, Range(0.05f, 0.8f)] private float coreWidthMultiplier = 0.24f;
    [SerializeField, Min(0.05f)] private float startWidthMultiplier = 1f;
    [SerializeField, Min(0.05f)] private float endWidthMultiplier = 1f;
    [SerializeField, Min(0f)] private float textureScrollSpeed = 0.72f;
    [SerializeField, Min(0f)] private float pulseSpeed = 5.2f;

    [Header("Curved Paths")]
    [Tooltip("Three or more non-collinear control points are smoothed for rendering. Collision keeps the authored polyline.")]
    [SerializeField] private bool smoothCurvedPaths = true;
    [SerializeField, Range(2, 8)] private int curveSubdivisions = 3;

    private const string GlowLayerName = "LaserOuterGlow";
    private const string RimLayerName = "LaserDarkRim";
    private const string CoreLayerName = "LaserBrightCore";
    private const int BeamTextureWidth = 64;
    private const int BeamTextureHeight = 8;
    private const int SoftBeamTextureWidth = 8;
    private const int SoftBeamTextureHeight = 32;
    private const int MasterSparkBodyTextureWidth = 64;
    private const int MasterSparkBodyTextureHeight = 32;

    private static Texture2D sharedBeamTexture;
    private static Texture2D sharedSoftBeamTexture;
    private static Texture2D sharedMasterSparkBodyTexture;
    private static Texture2D sharedMasterSparkBloomTexture;
    private static Sprite sharedMasterSparkBloomSprite;
    private static int nextAnimationPhaseIndex;

    private readonly List<Collider2D> hitSegments = new List<Collider2D>();
    private readonly List<LineRenderer> masterSparkRingRenderers = new List<LineRenderer>();
    private readonly List<LineRenderer> masterSparkRingGlowRenderers = new List<LineRenderer>();
    private LineRenderer lineRenderer;
    private LineRenderer glowRenderer;
    private LineRenderer rimRenderer;
    private LineRenderer coreRenderer;
    private SpriteRenderer masterSparkMuzzleGlowRenderer;
    private SpriteRenderer masterSparkMuzzleCoreRenderer;
    private Material runtimeMaterial;
    private Material solidBeamRuntimeMaterial;
    private Vector2 moveVelocity;
    private float activationTime;
    private float destructionTime;
    private float configuredWidth;
    private Vector3[] authoredCollisionPoints;
    private AnimationCurve beamWidthProfile;
    private float animationPhase;
    private bool isInitialized;
    private bool isActive;

    public bool IsActive => isActive;
    public Vector2 MoveVelocity => moveVelocity;

    public bool TryMarkGrazed()
    {
        if (isGraze)
        {
            return false;
        }

        isGraze = true;
        return true;
    }

    /// <summary>
    /// Creates a warning laser from points expressed in this object's local space.
    /// The laser moves throughout both its warning and active periods.
    /// Curved polylines are smoothed visually, while collision continues to use the
    /// authored points so this visual upgrade does not expand the damage area.
    /// </summary>
    public void Initialize(
        IReadOnlyList<Vector2> localPoints,
        float width,
        float warningSeconds,
        float activeSeconds,
        Vector2 velocity)
    {
        if (localPoints == null || localPoints.Count < 2)
        {
            Debug.LogWarning("Stage3LaserHazard requires at least two polyline points.", this);
            Destroy(gameObject);
            return;
        }

        EnsureRenderers();
        ClearHitSegments();

        configuredWidth = Mathf.Max(0.01f, width > 0f ? width : defaultWidth);
        moveVelocity = velocity;
        activationTime = Time.time + Mathf.Max(0f, warningSeconds);
        destructionTime = activationTime + Mathf.Max(0.01f, activeSeconds);
        animationPhase = Mathf.Repeat(nextAnimationPhaseIndex++ * 0.731f, Mathf.PI * 2f);

        Vector3[] collisionPoints = ConvertToVector3(localPoints);
        authoredCollisionPoints = collisionPoints;
        Vector3[] renderPoints = BuildRenderPath(localPoints, collisionPoints);
        SetRendererPoints(renderPoints);
        BuildHitSegments(collisionPoints);

        isInitialized = true;
        SetActiveState(warningSeconds <= 0f);
    }

    /// <summary>
    /// World-space counterpart to Initialize. Existing transform rotation and scale are respected.
    /// </summary>
    public void InitializeWorld(
        IReadOnlyList<Vector2> worldPoints,
        float width,
        float warningSeconds,
        float activeSeconds,
        Vector2 velocity)
    {
        if (worldPoints == null || worldPoints.Count < 2)
        {
            Debug.LogWarning("Stage3LaserHazard requires at least two polyline points.", this);
            Destroy(gameObject);
            return;
        }

        Vector2[] localPoints = new Vector2[worldPoints.Count];
        for (int i = 0; i < worldPoints.Count; i++)
        {
            localPoints[i] = transform.InverseTransformPoint(worldPoints[i]);
        }

        Initialize(localPoints, width, warningSeconds, activeSeconds, velocity);
    }

    /// <summary>
    /// Allows future laser patterns to opt out of smoothing, or raise the visual quality,
    /// before calling Initialize/InitializeWorld.
    /// </summary>
    public void ConfigureCurveSmoothing(bool enabled, int subdivisions = 3)
    {
        smoothCurvedPaths = enabled;
        curveSubdivisions = Mathf.Clamp(subdivisions, 2, 8);
    }

    /// <summary>
    /// Applies a custom warning/active palette without requiring a new material.
    /// </summary>
    public void ConfigurePalette(Color warning, Color active)
    {
        warningColor = warning;
        activeColor = active;
        if (isInitialized)
        {
            ApplyVisualState();
        }
    }

    /// <summary>
    /// Applies the same taper to the rendered beam and its nominal collision shape.
    /// The glow/rim layers remain wider than collision, keeping near-edge dodges forgiving.
    /// </summary>
    public void ConfigureWidthTaper(float startMultiplier, float endMultiplier)
    {
        startWidthMultiplier = Mathf.Max(0.05f, startMultiplier);
        endWidthMultiplier = Mathf.Max(0.05f, endMultiplier);
        if (isInitialized)
        {
            ClearHitSegments();
            BuildHitSegments(authoredCollisionPoints);
            SetHitSegmentsEnabled(isActive);
            ApplyVisualState();
        }
    }

    /// <summary>
    /// Replaces the rail-like laser with a solid, non-linearly expanding Master-Spark-style column.
    /// Width values are multipliers of the initialized base collision width.
    /// </summary>
    public void ConfigureMasterSparkStyle(float sourceWidth, float middleWidth, float endWidth)
    {
        startWidthMultiplier = Mathf.Max(0.05f, sourceWidth);
        endWidthMultiplier = Mathf.Max(0.05f, endWidth);
        float safeMiddleWidth = Mathf.Max(0.05f, middleWidth);
        beamWidthProfile = new AnimationCurve(
            new Keyframe(0f, startWidthMultiplier),
            new Keyframe(0.04f, Mathf.Lerp(startWidthMultiplier, safeMiddleWidth, 0.18f)),
            new Keyframe(0.1f, Mathf.Lerp(startWidthMultiplier, safeMiddleWidth, 0.55f)),
            new Keyframe(0.2f, Mathf.Lerp(startWidthMultiplier, safeMiddleWidth, 0.94f)),
            new Keyframe(0.32f, safeMiddleWidth),
            new Keyframe(0.68f, Mathf.Lerp(safeMiddleWidth, endWidthMultiplier, 0.52f)),
            new Keyframe(1f, endWidthMultiplier));
        for (int keyIndex = 0; keyIndex < beamWidthProfile.length; keyIndex++)
        {
            beamWidthProfile.SmoothTangents(keyIndex, 0.18f);
        }

        glowWidthMultiplier = 1.36f;
        rimWidthMultiplier = 1.12f;
        coreWidthMultiplier = 0.64f;
        pulseSpeed = 7.4f;
        textureScrollSpeed = 0.16f;

        EnsureRenderers();
        SetRendererPoints(BuildMasterSparkRenderPath());
        ApplyWidthProfile(lineRenderer);
        ApplyWidthProfile(glowRenderer);
        ApplyWidthProfile(rimRenderer);
        ApplyWidthProfile(coreRenderer);
        if (runtimeMaterial != null)
        {
            runtimeMaterial.mainTexture = GetOrCreateSoftBeamTexture();
            runtimeMaterial.mainTextureScale = Vector2.one;
            runtimeMaterial.mainTextureOffset = Vector2.zero;
            EnsureSolidBeamMaterial();
            if (solidBeamRuntimeMaterial != null)
            {
                // The opaque body exactly covers the damage polygon. Only rim/glow use soft transparency.
                lineRenderer.sharedMaterial = solidBeamRuntimeMaterial;
                coreRenderer.sharedMaterial = solidBeamRuntimeMaterial;
            }
        }

        if (isInitialized)
        {
            ClearHitSegments();
            BuildHitSegments(authoredCollisionPoints);
            SetHitSegmentsEnabled(isActive);
            BuildMasterSparkRings();
            BuildMasterSparkMuzzle();
            ApplyVisualState();
        }
    }

    private void Awake()
    {
        EnsureRenderers();
    }

    private void Update()
    {
        if (!isInitialized)
        {
            return;
        }

        transform.position += (Vector3)(moveVelocity * Time.deltaTime);

        if (!isActive && Time.time >= activationTime)
        {
            SetActiveState(true);
        }

        ApplyVisualState();
        ScrollBeamTexture();

        if (Time.time >= destructionTime)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Application.isPlaying)
        {
            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
            }

            if (solidBeamRuntimeMaterial != null)
            {
                Destroy(solidBeamRuntimeMaterial);
            }
        }
        else
        {
            if (runtimeMaterial != null)
            {
                DestroyImmediate(runtimeMaterial);
            }

            if (solidBeamRuntimeMaterial != null)
            {
                DestroyImmediate(solidBeamRuntimeMaterial);
            }
        }
    }

    private void EnsureRenderers()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
        }

        EnsureRuntimeMaterial();
        ConfigureRenderer(lineRenderer, sortingOrder);

        glowRenderer = GetOrCreateLayerRenderer(GlowLayerName, sortingOrder - 2);
        rimRenderer = GetOrCreateLayerRenderer(RimLayerName, sortingOrder - 1);
        coreRenderer = GetOrCreateLayerRenderer(CoreLayerName, sortingOrder + 1);
    }

    private void EnsureRuntimeMaterial()
    {
        if (runtimeMaterial != null)
        {
            return;
        }

        if (laserMaterial != null)
        {
            runtimeMaterial = new Material(laserMaterial);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader != null)
            {
                runtimeMaterial = new Material(shader);
            }
            else if (lineRenderer.sharedMaterial != null)
            {
                runtimeMaterial = new Material(lineRenderer.sharedMaterial);
            }
        }

        if (runtimeMaterial == null)
        {
            return;
        }

        runtimeMaterial.name = "Stage3LayeredLaserRuntimeMaterial";
        runtimeMaterial.hideFlags = HideFlags.DontSave;
        // A small generated texture gives the beam soft edges and repeating energy bands.
        // It avoids a flat, single-colour rectangle without adding an imported asset.
        if (laserMaterial == null)
        {
            runtimeMaterial.mainTexture = GetOrCreateBeamTexture();
            runtimeMaterial.mainTextureScale = new Vector2(1.35f, 1f);
        }
    }

    private void EnsureSolidBeamMaterial()
    {
        if (solidBeamRuntimeMaterial != null || runtimeMaterial == null)
        {
            return;
        }

        solidBeamRuntimeMaterial = new Material(runtimeMaterial)
        {
            name = "Stage3MasterSparkSolidRuntimeMaterial",
            hideFlags = HideFlags.DontSave,
            mainTexture = GetOrCreateMasterSparkBodyTexture()
        };
        solidBeamRuntimeMaterial.mainTextureScale = new Vector2(2.4f, 1f);
        solidBeamRuntimeMaterial.mainTextureOffset = Vector2.zero;
    }

    private LineRenderer GetOrCreateLayerRenderer(string layerName, int layerSortingOrder)
    {
        Transform layerTransform = transform.Find(layerName);
        GameObject layerObject;
        if (layerTransform == null)
        {
            layerObject = new GameObject(layerName);
            layerObject.transform.SetParent(transform, false);
        }
        else
        {
            layerObject = layerTransform.gameObject;
        }

        LineRenderer renderer = layerObject.GetComponent<LineRenderer>();
        if (renderer == null)
        {
            renderer = layerObject.AddComponent<LineRenderer>();
        }

        ConfigureRenderer(renderer, layerSortingOrder);
        return renderer;
    }

    private void ConfigureRenderer(LineRenderer renderer, int layerSortingOrder)
    {
        renderer.sharedMaterial = runtimeMaterial;
        renderer.useWorldSpace = false;
        renderer.alignment = LineAlignment.TransformZ;
        renderer.textureMode = LineTextureMode.Tile;
        renderer.numCapVertices = 8;
        renderer.numCornerVertices = 6;
        renderer.sortingLayerID = lineRenderer.sortingLayerID;
        renderer.sortingOrder = layerSortingOrder;
    }

    private static Texture2D GetOrCreateBeamTexture()
    {
        if (sharedBeamTexture != null)
        {
            return sharedBeamTexture;
        }

        sharedBeamTexture = new Texture2D(BeamTextureWidth, BeamTextureHeight, TextureFormat.RGBA32, false)
        {
            name = "Stage3GeneratedLaserBands",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[BeamTextureWidth * BeamTextureHeight];
        for (int y = 0; y < BeamTextureHeight; y++)
        {
            float verticalRate = y / (float)(BeamTextureHeight - 1);
            float distanceFromCenter = Mathf.Abs(verticalRate * 2f - 1f);
            float softEdge = 1f - Mathf.SmoothStep(0.48f, 1f, distanceFromCenter);

            for (int x = 0; x < BeamTextureWidth; x++)
            {
                float horizontalRate = x / (float)BeamTextureWidth;
                float energyBand = 0.72f + 0.28f * Mathf.Cos(horizontalRate * Mathf.PI * 4f);
                float thinSpark = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(horizontalRate * Mathf.PI * 8f)), 10f) * 0.18f;
                float alpha = Mathf.Clamp01(softEdge * (energyBand + thinSpark));
                pixels[y * BeamTextureWidth + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        sharedBeamTexture.SetPixels(pixels);
        sharedBeamTexture.Apply(false, true);
        return sharedBeamTexture;
    }

    private static Texture2D GetOrCreateSoftBeamTexture()
    {
        if (sharedSoftBeamTexture != null)
        {
            return sharedSoftBeamTexture;
        }

        sharedSoftBeamTexture = new Texture2D(
            SoftBeamTextureWidth,
            SoftBeamTextureHeight,
            TextureFormat.RGBA32,
            false)
        {
            name = "Stage3MasterSparkSoftColumn",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[SoftBeamTextureWidth * SoftBeamTextureHeight];
        for (int y = 0; y < SoftBeamTextureHeight; y++)
        {
            float verticalRate = y / (float)(SoftBeamTextureHeight - 1);
            float distanceFromCenter = Mathf.Abs(verticalRate * 2f - 1f);
            float alpha = 1f - Mathf.SmoothStep(0.72f, 1f, distanceFromCenter);
            for (int x = 0; x < SoftBeamTextureWidth; x++)
            {
                pixels[y * SoftBeamTextureWidth + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        sharedSoftBeamTexture.SetPixels(pixels);
        sharedSoftBeamTexture.Apply(false, true);
        return sharedSoftBeamTexture;
    }

    private static Texture2D GetOrCreateMasterSparkBodyTexture()
    {
        if (sharedMasterSparkBodyTexture != null)
        {
            return sharedMasterSparkBodyTexture;
        }

        sharedMasterSparkBodyTexture = new Texture2D(
            MasterSparkBodyTextureWidth,
            MasterSparkBodyTextureHeight,
            TextureFormat.RGBA32,
            false)
        {
            name = "Stage3MasterSparkLivingBody",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[MasterSparkBodyTextureWidth * MasterSparkBodyTextureHeight];
        for (int y = 0; y < MasterSparkBodyTextureHeight; y++)
        {
            float widthRate = y / (float)(MasterSparkBodyTextureHeight - 1);
            float distanceFromCenter = Mathf.Abs(widthRate * 2f - 1f);
            // Alpha remains fully opaque: this texture fills the entire damage polygon.
            float radialEnergy = Mathf.Lerp(0.58f, 1f, Mathf.Pow(1f - distanceFromCenter, 0.72f));
            for (int x = 0; x < MasterSparkBodyTextureWidth; x++)
            {
                float lengthRate = x / (float)MasterSparkBodyTextureWidth;
                float slowBand = 0.94f + 0.06f * Mathf.Sin(lengthRate * Mathf.PI * 4f);
                float fineEnergy = 0.97f + 0.03f * Mathf.Sin(lengthRate * Mathf.PI * 14f + widthRate * 5.1f);
                float brightness = Mathf.Clamp01(radialEnergy * slowBand * fineEnergy);
                pixels[y * MasterSparkBodyTextureWidth + x] = new Color(
                    brightness,
                    brightness,
                    brightness,
                    1f);
            }
        }

        sharedMasterSparkBodyTexture.SetPixels(pixels);
        sharedMasterSparkBodyTexture.Apply(false, true);
        return sharedMasterSparkBodyTexture;
    }

    private Vector3[] BuildMasterSparkRenderPath()
    {
        if (authoredCollisionPoints == null || authoredCollisionPoints.Length < 2)
        {
            return authoredCollisionPoints ?? new Vector3[0];
        }

        const int sampleCount = 32;
        Vector3 start = authoredCollisionPoints[0];
        Vector3 end = authoredCollisionPoints[authoredCollisionPoints.Length - 1];
        Vector3[] points = new Vector3[sampleCount + 1];
        for (int sampleIndex = 0; sampleIndex <= sampleCount; sampleIndex++)
        {
            points[sampleIndex] = Vector3.Lerp(start, end, sampleIndex / (float)sampleCount);
        }

        return points;
    }

    private static Sprite GetOrCreateMasterSparkBloomSprite()
    {
        if (sharedMasterSparkBloomSprite != null)
        {
            return sharedMasterSparkBloomSprite;
        }

        const int textureSize = 64;
        sharedMasterSparkBloomTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false)
        {
            name = "Stage3MasterSparkSourceBloom",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[textureSize * textureSize];
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                Vector2 centered = new Vector2(
                    (x + 0.5f) / textureSize * 2f - 1f,
                    (y + 0.5f) / textureSize * 2f - 1f);
                float distance = centered.magnitude;
                float alpha = 1f - Mathf.SmoothStep(0.12f, 1f, distance);
                float brightness = Mathf.Lerp(0.72f, 1f, 1f - Mathf.Clamp01(distance));
                pixels[y * textureSize + x] = new Color(brightness, brightness, brightness, alpha);
            }
        }

        sharedMasterSparkBloomTexture.SetPixels(pixels);
        sharedMasterSparkBloomTexture.Apply(false, true);
        sharedMasterSparkBloomSprite = Sprite.Create(
            sharedMasterSparkBloomTexture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            textureSize);
        sharedMasterSparkBloomSprite.name = "Stage3MasterSparkSourceBloomSprite";
        sharedMasterSparkBloomSprite.hideFlags = HideFlags.HideAndDontSave;
        return sharedMasterSparkBloomSprite;
    }

    private static Vector3[] ConvertToVector3(IReadOnlyList<Vector2> points)
    {
        Vector3[] converted = new Vector3[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            converted[i] = new Vector3(points[i].x, points[i].y, 0f);
        }

        return converted;
    }

    private Vector3[] BuildRenderPath(IReadOnlyList<Vector2> points, Vector3[] fallback)
    {
        if (!smoothCurvedPaths || points.Count < 3 || !HasMeaningfulCurve(points))
        {
            return fallback;
        }

        int subdivisions = Mathf.Clamp(curveSubdivisions, 2, 8);
        List<Vector3> smoothed = new List<Vector3>((points.Count - 1) * subdivisions + 1);
        for (int segment = 0; segment < points.Count - 1; segment++)
        {
            Vector2 p0 = points[Mathf.Max(0, segment - 1)];
            Vector2 p1 = points[segment];
            Vector2 p2 = points[segment + 1];
            Vector2 p3 = points[Mathf.Min(points.Count - 1, segment + 2)];

            for (int step = 0; step < subdivisions; step++)
            {
                float t = step / (float)subdivisions;
                Vector2 point = EvaluateCatmullRom(p0, p1, p2, p3, t);
                smoothed.Add(new Vector3(point.x, point.y, 0f));
            }
        }

        Vector2 last = points[points.Count - 1];
        smoothed.Add(new Vector3(last.x, last.y, 0f));
        return smoothed.ToArray();
    }

    private static bool HasMeaningfulCurve(IReadOnlyList<Vector2> points)
    {
        for (int i = 1; i < points.Count - 1; i++)
        {
            Vector2 incoming = points[i] - points[i - 1];
            Vector2 outgoing = points[i + 1] - points[i];
            float magnitudeProduct = incoming.magnitude * outgoing.magnitude;
            if (magnitudeProduct <= Mathf.Epsilon)
            {
                continue;
            }

            float normalizedCross = Mathf.Abs(incoming.x * outgoing.y - incoming.y * outgoing.x) / magnitudeProduct;
            if (normalizedCross > 0.002f)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2 EvaluateCatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            2f * p1
            + (-p0 + p2) * t
            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
            + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private void SetRendererPoints(Vector3[] points)
    {
        SetRendererPoints(lineRenderer, points);
        SetRendererPoints(glowRenderer, points);
        SetRendererPoints(rimRenderer, points);
        SetRendererPoints(coreRenderer, points);
    }

    private static void SetRendererPoints(LineRenderer renderer, Vector3[] points)
    {
        renderer.positionCount = points.Length;
        renderer.SetPositions(points);
    }

    private void BuildHitSegments(IReadOnlyList<Vector3> points)
    {
        if (points == null || points.Count < 2)
        {
            return;
        }

        if (points.Count == 2
            && (beamWidthProfile != null
                || !Mathf.Approximately(startWidthMultiplier, endWidthMultiplier)))
        {
            BuildTaperedHitSegment(points[0], points[1]);
            return;
        }

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 start = points[i];
            Vector2 end = points[i + 1];
            Vector2 segmentDirection = end - start;
            if (segmentDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                continue;
            }

            GameObject segmentObject = new GameObject($"Stage3LaserHitSegment_{i + 1}");
            segmentObject.tag = "EnemyBullet";
            segmentObject.layer = gameObject.layer;
            segmentObject.transform.SetParent(transform, false);
            segmentObject.transform.localPosition = (start + end) * 0.5f;
            segmentObject.transform.localRotation = Quaternion.Euler(
                0f,
                0f,
                Vector2.SignedAngle(Vector2.up, segmentDirection));

            CapsuleCollider2D segmentCollider = segmentObject.AddComponent<CapsuleCollider2D>();
            segmentCollider.isTrigger = true;
            segmentCollider.direction = CapsuleDirection2D.Vertical;
            float segmentRate = (i + 0.5f) / (points.Count - 1f);
            float segmentWidth = configuredWidth * EvaluateWidthMultiplier(segmentRate);
            segmentCollider.size = new Vector2(
                segmentWidth,
                segmentDirection.magnitude + segmentWidth * 0.35f);
            segmentCollider.enabled = false;
            hitSegments.Add(segmentCollider);
        }
    }

    private void BuildTaperedHitSegment(Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;

        GameObject segmentObject = new GameObject("Stage3LaserTaperedHitSegment");
        segmentObject.tag = "EnemyBullet";
        segmentObject.layer = gameObject.layer;
        segmentObject.transform.SetParent(transform, false);

        PolygonCollider2D segmentCollider = segmentObject.AddComponent<PolygonCollider2D>();
        segmentCollider.isTrigger = true;
        int sampleCount = beamWidthProfile != null ? 18 : 1;
        List<Vector2> polygonPoints = new List<Vector2>((sampleCount + 1) * 2);
        for (int sampleIndex = 0; sampleIndex <= sampleCount; sampleIndex++)
        {
            float rate = sampleIndex / (float)sampleCount;
            Vector2 center = Vector2.Lerp(start, end, rate);
            float halfWidth = configuredWidth * EvaluateWidthMultiplier(rate) * 0.5f;
            polygonPoints.Add(center + perpendicular * halfWidth);
        }

        for (int sampleIndex = sampleCount; sampleIndex >= 0; sampleIndex--)
        {
            float rate = sampleIndex / (float)sampleCount;
            Vector2 center = Vector2.Lerp(start, end, rate);
            float halfWidth = configuredWidth * EvaluateWidthMultiplier(rate) * 0.5f;
            polygonPoints.Add(center - perpendicular * halfWidth);
        }

        segmentCollider.points = polygonPoints.ToArray();
        segmentCollider.enabled = false;
        hitSegments.Add(segmentCollider);
    }

    private float EvaluateWidthMultiplier(float rate)
    {
        return beamWidthProfile != null
            ? Mathf.Max(0.05f, beamWidthProfile.Evaluate(Mathf.Clamp01(rate)))
            : Mathf.Lerp(startWidthMultiplier, endWidthMultiplier, Mathf.Clamp01(rate));
    }

    private void ApplyWidthProfile(LineRenderer renderer)
    {
        if (renderer != null && beamWidthProfile != null)
        {
            renderer.widthCurve = beamWidthProfile;
        }
    }

    private void BuildMasterSparkRings()
    {
        if (beamWidthProfile == null
            || authoredCollisionPoints == null
            || authoredCollisionPoints.Length < 2
            || masterSparkRingRenderers.Count > 0)
        {
            return;
        }

        const int ringCount = 4;
        for (int ringIndex = 0; ringIndex < ringCount; ringIndex++)
        {
            GameObject glowObject = new GameObject($"MasterSparkEnergyRingGlow_{ringIndex + 1}");
            glowObject.transform.SetParent(transform, false);
            LineRenderer glowRenderer = glowObject.AddComponent<LineRenderer>();
            ConfigureRenderer(glowRenderer, sortingOrder + 2 + ringIndex * 2);
            glowRenderer.textureMode = LineTextureMode.Stretch;
            glowRenderer.loop = true;

            GameObject ringObject = new GameObject($"MasterSparkEnergyRing_{ringIndex + 1}");
            ringObject.transform.SetParent(transform, false);
            LineRenderer ringRenderer = ringObject.AddComponent<LineRenderer>();
            ConfigureRenderer(ringRenderer, sortingOrder + 3 + ringIndex * 2);
            ringRenderer.textureMode = LineTextureMode.Stretch;
            ringRenderer.loop = true;
            const int ringPointCount = 48;
            glowRenderer.positionCount = ringPointCount;
            ringRenderer.positionCount = ringPointCount;
            masterSparkRingGlowRenderers.Add(glowRenderer);
            masterSparkRingRenderers.Add(ringRenderer);
        }
    }

    private void BuildMasterSparkMuzzle()
    {
        if (masterSparkMuzzleGlowRenderer != null
            || authoredCollisionPoints == null
            || authoredCollisionPoints.Length < 2)
        {
            return;
        }

        Sprite bloomSprite = GetOrCreateMasterSparkBloomSprite();
        Vector3 sourcePosition = authoredCollisionPoints[0];

        GameObject glowObject = new GameObject("MasterSparkSourceGlow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = sourcePosition;
        masterSparkMuzzleGlowRenderer = glowObject.AddComponent<SpriteRenderer>();
        masterSparkMuzzleGlowRenderer.sprite = bloomSprite;
        masterSparkMuzzleGlowRenderer.sortingLayerID = lineRenderer.sortingLayerID;
        masterSparkMuzzleGlowRenderer.sortingOrder = sortingOrder + 8;

        GameObject coreObject = new GameObject("MasterSparkSourceCore");
        coreObject.transform.SetParent(transform, false);
        coreObject.transform.localPosition = sourcePosition;
        masterSparkMuzzleCoreRenderer = coreObject.AddComponent<SpriteRenderer>();
        masterSparkMuzzleCoreRenderer.sprite = bloomSprite;
        masterSparkMuzzleCoreRenderer.sortingLayerID = lineRenderer.sortingLayerID;
        masterSparkMuzzleCoreRenderer.sortingOrder = sortingOrder + 9;
    }

    private void ClearHitSegments()
    {
        foreach (Collider2D segment in hitSegments)
        {
            if (segment == null)
            {
                continue;
            }

            segment.enabled = false;
            if (Application.isPlaying)
            {
                Destroy(segment.gameObject);
            }
            else
            {
                DestroyImmediate(segment.gameObject);
            }
        }

        hitSegments.Clear();
    }

    private void SetActiveState(bool active)
    {
        isActive = active;
        ApplyVisualState();

        SetHitSegmentsEnabled(active);
    }

    private void SetHitSegmentsEnabled(bool enabled)
    {
        foreach (Collider2D segment in hitSegments)
        {
            if (segment != null)
            {
                segment.enabled = enabled;
            }
        }
    }

    private void ApplyVisualState()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + animationPhase);
        if (isActive)
        {
            float widthPulse = Mathf.Lerp(0.98f, 1.04f, pulse);
            SetLayerVisual(glowRenderer, configuredWidth * glowWidthMultiplier * widthPulse,
                TintWithAlpha(activeColor, Color.white, 0.08f, Mathf.Lerp(0.13f, 0.21f, pulse)));
            SetLayerVisual(rimRenderer, configuredWidth * rimWidthMultiplier * widthPulse,
                TintWithAlpha(activeColor, Color.black, 0.62f, 0.9f));
            SetLayerVisual(lineRenderer, configuredWidth * widthPulse,
                TintWithAlpha(activeColor, Color.white, 0.05f, Mathf.Max(0.82f, activeColor.a)));
            SetLayerVisual(coreRenderer, configuredWidth * coreWidthMultiplier * Mathf.Lerp(0.88f, 1.12f, pulse),
                TintWithAlpha(activeColor, Color.white, 0.82f, Mathf.Lerp(0.84f, 1f, pulse)));
        }
        else
        {
            float warningPulse = Mathf.Lerp(0.78f, 1.08f, pulse);
            SetLayerVisual(glowRenderer, configuredWidth * 0.58f * warningPulse,
                TintWithAlpha(warningColor, Color.white, 0.08f, Mathf.Lerp(0.07f, 0.16f, pulse)));
            SetLayerVisual(rimRenderer, configuredWidth * 0.37f * warningPulse,
                TintWithAlpha(warningColor, Color.black, 0.55f, Mathf.Lerp(0.22f, 0.42f, pulse)));
            SetLayerVisual(lineRenderer, configuredWidth * 0.27f * warningPulse,
                TintWithAlpha(warningColor, Color.white, 0.18f, Mathf.Lerp(0.34f, 0.58f, pulse)));
            SetLayerVisual(coreRenderer, configuredWidth * 0.075f * warningPulse,
                TintWithAlpha(warningColor, Color.white, 0.86f, Mathf.Lerp(0.42f, 0.72f, pulse)));
        }

        ApplyMasterSparkRingVisuals(pulse);
        ApplyMasterSparkMuzzleVisuals(pulse);
    }

    private void SetLayerVisual(LineRenderer renderer, float width, Color color)
    {
        if (beamWidthProfile != null)
        {
            renderer.widthMultiplier = width;
            SetLayerColor(renderer, color);
            return;
        }

        SetLayerVisual(renderer, width * startWidthMultiplier, width * endWidthMultiplier, color);
    }

    private static void SetLayerVisual(
        LineRenderer renderer,
        float startWidth,
        float endWidth,
        Color color)
    {
        if (renderer == null)
        {
            return;
        }

        renderer.startWidth = startWidth;
        renderer.endWidth = endWidth;
        SetLayerColor(renderer, color);
    }

    private static void SetLayerColor(LineRenderer renderer, Color color)
    {
        renderer.startColor = color;
        Color endColor = Color.Lerp(color, Color.white, 0.08f);
        endColor.a = color.a;
        renderer.endColor = endColor;
    }

    private void ApplyMasterSparkRingVisuals(float pulse)
    {
        if (authoredCollisionPoints == null || authoredCollisionPoints.Length < 2)
        {
            return;
        }

        Vector2 start = authoredCollisionPoints[0];
        Vector2 end = authoredCollisionPoints[authoredCollisionPoints.Length - 1];
        float flowTime = Time.time * 0.24f + animationPhase / (Mathf.PI * 2f);
        for (int ringIndex = 0; ringIndex < masterSparkRingRenderers.Count; ringIndex++)
        {
            LineRenderer ringRenderer = masterSparkRingRenderers[ringIndex];
            LineRenderer ringGlowRenderer = ringIndex < masterSparkRingGlowRenderers.Count
                ? masterSparkRingGlowRenderers[ringIndex]
                : null;
            if (ringRenderer == null)
            {
                continue;
            }

            ringRenderer.enabled = isActive;
            if (ringGlowRenderer != null)
            {
                ringGlowRenderer.enabled = isActive;
            }
            if (!isActive)
            {
                continue;
            }

            float rawRate = Mathf.Repeat(
                flowTime + ringIndex / (float)masterSparkRingRenderers.Count,
                1f);
            float beamRate = Mathf.Lerp(0.055f, 0.96f, rawRate);
            Vector2 center = Vector2.Lerp(start, end, beamRate);
            float beamWidth = configuredWidth * EvaluateWidthMultiplier(beamRate);
            float radiusX = Mathf.Max(0.68f, beamWidth * 0.59f);
            float radiusY = Mathf.Clamp(radiusX * 0.105f, 0.17f, 0.56f);
            center.x += Mathf.Sin(flowTime * 8.4f + ringIndex * 1.7f) * radiusX * 0.055f;
            float tilt = Mathf.Sin(flowTime * 5.2f + ringIndex * 1.25f) * 0.11f;
            float cosTilt = Mathf.Cos(tilt);
            float sinTilt = Mathf.Sin(tilt);
            for (int pointIndex = 0; pointIndex < ringRenderer.positionCount; pointIndex++)
            {
                float angle = pointIndex * Mathf.PI * 2f / ringRenderer.positionCount;
                Vector2 ellipsePoint = new Vector2(
                    Mathf.Cos(angle) * radiusX,
                    Mathf.Sin(angle) * radiusY);
                Vector2 tiltedPoint = new Vector2(
                    ellipsePoint.x * cosTilt - ellipsePoint.y * sinTilt,
                    ellipsePoint.x * sinTilt + ellipsePoint.y * cosTilt);
                ringRenderer.SetPosition(pointIndex, center + tiltedPoint);
                if (ringGlowRenderer != null)
                {
                    ringGlowRenderer.SetPosition(pointIndex, center + tiltedPoint);
                }
            }

            float flowEnvelope = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(rawRate / 0.12f))
                * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - rawRate) / 0.12f));
            float phasePulse = 0.82f + 0.18f * Mathf.Sin(
                Time.time * (8.8f + ringIndex * 0.7f) + animationPhase + ringIndex * 1.4f);
            float ringWidth = Mathf.Lerp(0.14f, 0.23f, pulse) * phasePulse;
            ringRenderer.startWidth = ringWidth;
            ringRenderer.endWidth = ringWidth;
            Color ringColor = Color.Lerp(
                new Color(0.66f, 0.16f, 0.96f, 0.74f),
                new Color(1f, 0.55f, 1f, 0.94f),
                pulse);
            ringColor.a *= flowEnvelope;
            SetLayerColor(ringRenderer, ringColor);
            if (ringGlowRenderer != null)
            {
                ringGlowRenderer.startWidth = ringWidth * 2.8f;
                ringGlowRenderer.endWidth = ringWidth * 2.8f;
                Color glowColor = new Color(0.72f, 0.24f, 1f, 0.24f * flowEnvelope);
                SetLayerColor(ringGlowRenderer, glowColor);
            }
        }
    }

    private void ApplyMasterSparkMuzzleVisuals(float pulse)
    {
        if (masterSparkMuzzleGlowRenderer == null || masterSparkMuzzleCoreRenderer == null)
        {
            return;
        }

        float activeScale = configuredWidth * Mathf.Lerp(1.08f, 1.34f, pulse);
        float warningScale = configuredWidth * Mathf.Lerp(0.32f, 0.48f, pulse);
        float glowScale = isActive ? activeScale : warningScale;
        masterSparkMuzzleGlowRenderer.transform.localScale = Vector3.one * glowScale;
        masterSparkMuzzleCoreRenderer.transform.localScale = Vector3.one * glowScale * (isActive ? 0.46f : 0.28f);

        if (isActive)
        {
            masterSparkMuzzleGlowRenderer.color = new Color(0.7f, 0.25f, 1f, Mathf.Lerp(0.48f, 0.68f, pulse));
            masterSparkMuzzleCoreRenderer.color = new Color(1f, 0.88f, 1f, Mathf.Lerp(0.86f, 1f, pulse));
        }
        else
        {
            masterSparkMuzzleGlowRenderer.color = new Color(0.62f, 0.2f, 0.95f, Mathf.Lerp(0.18f, 0.34f, pulse));
            masterSparkMuzzleCoreRenderer.color = new Color(0.94f, 0.72f, 1f, Mathf.Lerp(0.36f, 0.58f, pulse));
        }
    }

    private static Color TintWithAlpha(Color source, Color tint, float tintAmount, float alpha)
    {
        Color result = Color.Lerp(new Color(source.r, source.g, source.b, 1f), tint, tintAmount);
        result.a = Mathf.Clamp01(alpha);
        return result;
    }

    private void ScrollBeamTexture()
    {
        if (runtimeMaterial == null || textureScrollSpeed <= 0f)
        {
            return;
        }

        float direction = isActive ? 1f : -0.45f;
        runtimeMaterial.mainTextureOffset = new Vector2(
            Mathf.Repeat(Time.time * textureScrollSpeed * direction + animationPhase, 1f),
            0f);
        if (solidBeamRuntimeMaterial != null)
        {
            solidBeamRuntimeMaterial.mainTextureOffset = new Vector2(
                Mathf.Repeat(Time.time * (textureScrollSpeed + 0.28f) * direction + animationPhase, 1f),
                0f);
        }
    }
}
