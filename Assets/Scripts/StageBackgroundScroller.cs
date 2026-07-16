using UnityEngine;

[ExecuteAlways]
public class StageBackgroundScroller : MonoBehaviour
{
    // 縦にループさせる背景画像です。TextureのWrap Modeは実行時にもRepeatへ設定します。
    [SerializeField] private Texture2D backgroundTexture;

    // 背景を敷く範囲です。Scene上のPlayArea/PlayerAreaを設定します。
    [SerializeField] private Collider2D playerAreaCollider;

    // 横幅と縦幅をPlayerAreaより少し大きくする倍率です。
    [SerializeField] private float widthScale = 1.08f;
    [SerializeField] private float heightScale = 1.18f;

    // 1なら歪みのない矩形です。少しだけ小さくすると軽い奥行き表現になります。
    [SerializeField, Range(0.9f, 1.05f)] private float topWidthRate = 1f;

    // 背景が上から下へ流れる速さです。
    [SerializeField] private float scrollSpeed = 0.08f;

    // 画像を縦に何枚分使うかです。大きいほど模様の繰り返しが細かくなります。
    [SerializeField] private float verticalTiling = 1.35f;

    // 背景の明るさです。弾が見づらいときは小さくします。
    [SerializeField, Range(0.1f, 1f)] private float backgroundBrightness = 0.6f;

    // 他のSpriteより奥に描画するための描画順です。
    [SerializeField] private int sortingOrder = -100;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Material runtimeMaterial;
    private Mesh backgroundMesh;
    private Vector2[] scrollingUvs;
    private Color[] meshColors;
    private float scrollOffset;

    private void Awake()
    {
        CacheComponents();
        BuildBackground();
    }

    private void OnEnable()
    {
        CacheComponents();
        BuildBackground();
    }

    private void OnValidate()
    {
        CacheComponents();
        BuildBackground();
    }

    private void Update()
    {
        if (runtimeMaterial == null)
        {
            BuildBackground();
        }

        if (runtimeMaterial == null)
        {
            return;
        }

        scrollOffset = Mathf.Repeat(scrollOffset + scrollSpeed * Time.deltaTime, 1f);
        ApplyUvScroll();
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
    }

    private void BuildBackground()
    {
        if (meshFilter == null || meshRenderer == null || playerAreaCollider == null || backgroundTexture == null)
        {
            return;
        }

        backgroundTexture.wrapMode = TextureWrapMode.Repeat;

        if (runtimeMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Texture");
            }

            runtimeMaterial = new Material(shader)
            {
                name = "StageBackgroundRuntimeMaterial",
                mainTexture = backgroundTexture,
                hideFlags = HideFlags.DontSave
            };
        }

        runtimeMaterial.mainTexture = backgroundTexture;
        runtimeMaterial.mainTextureScale = Vector2.one;
        runtimeMaterial.mainTextureOffset = Vector2.zero;
        ApplyBrightness();
        meshRenderer.sharedMaterial = runtimeMaterial;
        meshRenderer.sortingOrder = sortingOrder;

        Bounds bounds = playerAreaCollider.bounds;
        float bottomWidth = bounds.size.x * widthScale;
        float topWidth = bottomWidth * topWidthRate;
        float height = bounds.size.y * heightScale;
        float halfHeight = height * 0.5f;
        Vector3 center = bounds.center;

        Mesh mesh = new Mesh
        {
            name = "StageBackgroundPlane",
            hideFlags = HideFlags.DontSave
        };
        mesh.MarkDynamic();

        Vector3 bottomLeft = new Vector3(center.x - bottomWidth * 0.5f, center.y - halfHeight, 0f);
        Vector3 bottomRight = new Vector3(center.x + bottomWidth * 0.5f, center.y - halfHeight, 0f);
        Vector3 topLeft = new Vector3(center.x - topWidth * 0.5f, center.y + halfHeight, 0f);
        Vector3 topRight = new Vector3(center.x + topWidth * 0.5f, center.y + halfHeight, 0f);

        mesh.vertices = new[]
        {
            transform.InverseTransformPoint(bottomLeft),
            transform.InverseTransformPoint(bottomRight),
            transform.InverseTransformPoint(topLeft),
            transform.InverseTransformPoint(topRight)
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateBounds();

        backgroundMesh = mesh;
        meshFilter.sharedMesh = mesh;
        ApplyUvScroll();
        ApplyBrightness();
    }

    public void SetBackgroundTexture(Texture2D texture)
    {
        if (texture == null || backgroundTexture == texture)
        {
            return;
        }

        backgroundTexture = texture;
        scrollOffset = 0f;
        BuildBackground();
    }

    private void ApplyUvScroll()
    {
        if (backgroundMesh == null)
        {
            backgroundMesh = meshFilter != null ? meshFilter.sharedMesh : null;
        }

        if (backgroundMesh == null)
        {
            return;
        }

        if (scrollingUvs == null || scrollingUvs.Length != 4)
        {
            scrollingUvs = new Vector2[4];
        }

        float bottomV = scrollOffset;
        float topV = scrollOffset + verticalTiling;
        scrollingUvs[0] = new Vector2(0f, bottomV);
        scrollingUvs[1] = new Vector2(1f, bottomV);
        scrollingUvs[2] = new Vector2(0f, topV);
        scrollingUvs[3] = new Vector2(1f, topV);
        backgroundMesh.uv = scrollingUvs;
    }

    private void ApplyBrightness()
    {
        float brightness = Mathf.Clamp01(backgroundBrightness);
        Color tint = new Color(brightness, brightness, brightness, 1f);

        if (runtimeMaterial != null && runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.SetColor("_Color", tint);
        }

        if (backgroundMesh == null)
        {
            backgroundMesh = meshFilter != null ? meshFilter.sharedMesh : null;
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
}
