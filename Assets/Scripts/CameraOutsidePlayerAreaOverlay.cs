using UnityEngine;

public class CameraOutsidePlayerAreaOverlay : MonoBehaviour
{
    private const int PanelCount = 4;
    private static readonly int[] PanelTriangles = { 0, 2, 1, 2, 3, 1 };

    // 画面範囲を計算する対象カメラです。未設定ならCamera.mainを使います。
    [SerializeField] private Camera targetCamera;
    // この範囲内では敵・弾を通常どおり表示します。
    [SerializeField] private Collider2D playerAreaCollider;
    // 最背面と同じ画像を範囲外だけへ再描画し、敵・弾を削除せず視覚的に隠します。
    [SerializeField] private Texture2D coverTexture;
    // 敵・弾より前、ボスHP・スペルUIより後ろになる描画順です。
    [SerializeField] private int sortingOrder = 1000;
    [SerializeField] private float zPosition = 1f;

    private MeshRenderer[] panels;
    private Mesh[] panelMeshes;
    private Vector3[][] panelVertices;
    private Vector2[][] panelUvs;
    private Material coverMaterial;

    private void Awake()
    {
        CacheReferences();
        CreatePanels();
    }

    private void LateUpdate()
    {
        CacheReferences();
        if (targetCamera == null || playerAreaCollider == null || coverTexture == null)
        {
            SetPanelsVisible(false);
            return;
        }

        EnsureMaterial();
        coverMaterial.mainTexture = coverTexture;

        Bounds cameraBounds = GetCameraBounds();
        Bounds areaBounds = playerAreaCollider.bounds;

        // 上下左右の範囲外だけへ、最背面画像の同じ位置を継ぎ目なく再描画します。
        SetPanel(0, cameraBounds.min.x, cameraBounds.max.x, areaBounds.max.y, cameraBounds.max.y, cameraBounds);
        SetPanel(1, cameraBounds.min.x, cameraBounds.max.x, cameraBounds.min.y, areaBounds.min.y, cameraBounds);
        SetPanel(2, cameraBounds.min.x, areaBounds.min.x, areaBounds.min.y, areaBounds.max.y, cameraBounds);
        SetPanel(3, areaBounds.max.x, cameraBounds.max.x, areaBounds.min.y, areaBounds.max.y, cameraBounds);
    }

    private void OnDestroy()
    {
        if (panelMeshes != null)
        {
            foreach (Mesh panelMesh in panelMeshes)
            {
                DestroyGeneratedObject(panelMesh);
            }
        }

        DestroyGeneratedObject(coverMaterial);
    }

    private void CacheReferences()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (playerAreaCollider != null)
        {
            return;
        }

        GameObject areaObject = GameObject.Find("PlayArea");
        if (areaObject == null)
        {
            areaObject = GameObject.Find("PlayerArea");
        }

        playerAreaCollider = areaObject != null ? areaObject.GetComponent<Collider2D>() : null;
    }

    private void CreatePanels()
    {
        panels = new MeshRenderer[PanelCount];
        panelMeshes = new Mesh[PanelCount];
        panelVertices = new Vector3[PanelCount][];
        panelUvs = new Vector2[PanelCount][];

        for (int i = 0; i < PanelCount; i++)
        {
            GameObject panelObject = new GameObject($"OutsideAreaCover_{i}");
            panelObject.transform.SetParent(transform, false);

            MeshFilter meshFilter = panelObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = panelObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.sortingLayerID = 0;
            meshRenderer.sortingOrder = sortingOrder;

            Mesh mesh = new Mesh
            {
                name = $"OutsideAreaCoverMesh_{i}",
                hideFlags = HideFlags.DontSave
            };
            mesh.MarkDynamic();
            meshFilter.sharedMesh = mesh;

            panels[i] = meshRenderer;
            panelMeshes[i] = mesh;
            panelVertices[i] = new Vector3[4];
            panelUvs[i] = new Vector2[4];
        }
    }

    private void EnsureMaterial()
    {
        if (coverMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Texture");
            }

            coverMaterial = new Material(shader)
            {
                name = "OutsidePlayerAreaCoverMaterial",
                hideFlags = HideFlags.DontSave
            };
        }

        if (coverMaterial.HasProperty("_Color"))
        {
            coverMaterial.SetColor("_Color", Color.white);
        }

        foreach (MeshRenderer panel in panels)
        {
            if (panel != null)
            {
                panel.sharedMaterial = coverMaterial;
                panel.sortingOrder = sortingOrder;
            }
        }
    }

    private Bounds GetCameraBounds()
    {
        float height = targetCamera.orthographicSize * 2f;
        float width = height * targetCamera.aspect;
        Vector3 center = targetCamera.transform.position;
        center.z = zPosition;
        return new Bounds(center, new Vector3(width, height, 0f));
    }

    private void SetPanel(
        int index,
        float minX,
        float maxX,
        float minY,
        float maxY,
        Bounds cameraBounds)
    {
        minX = Mathf.Clamp(minX, cameraBounds.min.x, cameraBounds.max.x);
        maxX = Mathf.Clamp(maxX, cameraBounds.min.x, cameraBounds.max.x);
        minY = Mathf.Clamp(minY, cameraBounds.min.y, cameraBounds.max.y);
        maxY = Mathf.Clamp(maxY, cameraBounds.min.y, cameraBounds.max.y);

        bool isVisible = maxX > minX && maxY > minY;
        panels[index].enabled = isVisible;
        if (!isVisible)
        {
            return;
        }

        Transform panelTransform = panels[index].transform;
        Vector3[] vertices = panelVertices[index];
        vertices[0] = panelTransform.InverseTransformPoint(new Vector3(minX, minY, zPosition));
        vertices[1] = panelTransform.InverseTransformPoint(new Vector3(maxX, minY, zPosition));
        vertices[2] = panelTransform.InverseTransformPoint(new Vector3(minX, maxY, zPosition));
        vertices[3] = panelTransform.InverseTransformPoint(new Vector3(maxX, maxY, zPosition));

        float uMin = Mathf.InverseLerp(cameraBounds.min.x, cameraBounds.max.x, minX);
        float uMax = Mathf.InverseLerp(cameraBounds.min.x, cameraBounds.max.x, maxX);
        float vMin = Mathf.InverseLerp(cameraBounds.min.y, cameraBounds.max.y, minY);
        float vMax = Mathf.InverseLerp(cameraBounds.min.y, cameraBounds.max.y, maxY);
        Vector2[] uvs = panelUvs[index];
        uvs[0] = new Vector2(uMin, vMin);
        uvs[1] = new Vector2(uMax, vMin);
        uvs[2] = new Vector2(uMin, vMax);
        uvs[3] = new Vector2(uMax, vMax);

        Mesh mesh = panelMeshes[index];
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = PanelTriangles;
        mesh.RecalculateBounds();
    }

    private void SetPanelsVisible(bool isVisible)
    {
        if (panels == null)
        {
            return;
        }

        foreach (MeshRenderer panel in panels)
        {
            if (panel != null)
            {
                panel.enabled = isVisible;
            }
        }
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
}
