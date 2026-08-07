using UnityEngine;

public sealed class CurvedEnemyLaser : MonoBehaviour
{
    // Grazeエリアへ一度でも触れたレーザーかどうかです。
    [HideInInspector] public bool isGraze;

    [SerializeField, Min(8)] private int pointCount = 32;
    [SerializeField, Min(0.05f)] private float laserWidth = 0.34f;
    [SerializeField] private Color warningColor = new Color(0.25f, 0.9f, 1f, 0.28f);
    [SerializeField] private Color activeColor = new Color(0.2f, 0.72f, 1f, 0.92f);
    [SerializeField] private int sortingOrder = 35;
    [SerializeField] private Material laserMaterial;

    private LineRenderer lineRenderer;
    private CapsuleCollider2D[] collisionSegments;
    private Material runtimeMaterial;
    private float activationTime;
    private bool isInitialized;
    private bool isActive;

    public void InitializeVerticalBoundary(float length, float waveAmplitude, float waveCycles, float phase, float warningSeconds)
    {
        EnsureLineRenderer();

        int safePointCount = Mathf.Max(8, pointCount);
        float safeLength = Mathf.Max(1f, length);
        Vector3[] points = new Vector3[safePointCount];
        for (int i = 0; i < safePointCount; i++)
        {
            float rate = i / (float)(safePointCount - 1);
            float x = Mathf.Sin(rate * Mathf.PI * 2f * waveCycles + phase) * waveAmplitude;
            points[i] = new Vector3(x, -safeLength * rate, 0f);
        }

        lineRenderer.positionCount = points.Length;
        lineRenderer.SetPositions(points);
        BuildCollisionSegments(points);

        activationTime = Time.time + Mathf.Max(0f, warningSeconds);
        isInitialized = true;
        SetActiveState(false);
    }

    private void Awake()
    {
        EnsureLineRenderer();
    }

    private void Update()
    {
        if (isInitialized && !isActive && Time.time >= activationTime)
        {
            SetActiveState(true);
        }
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }

    private void EnsureLineRenderer()
    {
        if (lineRenderer != null)
        {
            return;
        }

        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        if (laserMaterial != null)
        {
            lineRenderer.sharedMaterial = laserMaterial;
        }
        else
        {
            Shader spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (spriteShader == null)
            {
                spriteShader = Shader.Find("Sprites/Default");
            }

            if (spriteShader != null)
            {
                runtimeMaterial = new Material(spriteShader);
                lineRenderer.sharedMaterial = runtimeMaterial;
            }
        }

        lineRenderer.useWorldSpace = false;
        lineRenderer.alignment = LineAlignment.TransformZ;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 3;
        lineRenderer.startWidth = laserWidth;
        lineRenderer.endWidth = laserWidth;
        lineRenderer.sortingOrder = sortingOrder;
    }

    private void BuildCollisionSegments(Vector3[] points)
    {
        collisionSegments = new CapsuleCollider2D[Mathf.Max(0, points.Length - 1)];
        for (int i = 0; i < collisionSegments.Length; i++)
        {
            Vector2 start = points[i];
            Vector2 end = points[i + 1];
            Vector2 direction = end - start;

            GameObject segmentObject = new GameObject($"CurvedLaserHitSegment_{i + 1}");
            segmentObject.tag = "EnemyBullet";
            segmentObject.layer = gameObject.layer;
            segmentObject.transform.SetParent(transform, false);
            segmentObject.transform.localPosition = (start + end) * 0.5f;
            segmentObject.transform.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));

            CapsuleCollider2D segmentCollider = segmentObject.AddComponent<CapsuleCollider2D>();
            segmentCollider.isTrigger = true;
            segmentCollider.direction = CapsuleDirection2D.Vertical;
            segmentCollider.size = new Vector2(laserWidth, direction.magnitude + laserWidth * 0.35f);
            collisionSegments[i] = segmentCollider;
        }
    }

    private void SetActiveState(bool active)
    {
        isActive = active;
        Color color = active ? activeColor : warningColor;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;
        lineRenderer.startWidth = active ? laserWidth : laserWidth * 0.32f;
        lineRenderer.endWidth = lineRenderer.startWidth;

        if (collisionSegments == null)
        {
            return;
        }

        foreach (CapsuleCollider2D segment in collisionSegments)
        {
            if (segment != null)
            {
                segment.enabled = active;
            }
        }
    }
}
