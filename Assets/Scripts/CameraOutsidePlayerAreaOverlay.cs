using UnityEngine;

public class CameraOutsidePlayerAreaOverlay : MonoBehaviour
{
    // 画面範囲を計算する対象カメラです。未設定ならCamera.mainを使います。
    [SerializeField] private Camera targetCamera;
    // プレイ可能範囲です。この外側を暗く塗ります。
    [SerializeField] private Collider2D playerAreaCollider;
    // 範囲外を塗る色です。アルファ値で透け具合を調整できます。
    [SerializeField] private Color fillColor = new Color(0.05f, 0.05f, 0.08f, 0.7f);
    // UIや弾との前後関係を決める描画順です。
    [SerializeField] private int sortingOrder = 1000;
    // オーバーレイを置くZ座標です。
    [SerializeField] private float zPosition = 1f;

    // 上、下、左、右の4枚のパネルでPlayerArea外を覆います。
    private SpriteRenderer[] panels;
    private Sprite panelSprite;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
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

        panelSprite = CreatePanelSprite();
        panels = new SpriteRenderer[4];

        // 毎フレーム生成し直さず、起動時に4枚だけ作って位置とサイズを更新します。
        for (int i = 0; i < panels.Length; i++)
        {
            panels[i] = CreatePanel($"OutsideAreaFill_{i}");
        }
    }

    private void LateUpdate()
    {
        if (targetCamera == null || playerAreaCollider == null)
        {
            SetPanelsVisible(false);
            return;
        }

        Bounds cameraBounds = GetCameraBounds();
        Bounds areaBounds = playerAreaCollider.bounds;

        // 0:上、1:下、2:左、3:右の順で、カメラ内かつPlayerArea外の矩形を作ります。
        SetPanel(0, cameraBounds.min.x, cameraBounds.max.x, areaBounds.max.y, cameraBounds.max.y);
        SetPanel(1, cameraBounds.min.x, cameraBounds.max.x, cameraBounds.min.y, areaBounds.min.y);
        SetPanel(2, cameraBounds.min.x, areaBounds.min.x, areaBounds.min.y, areaBounds.max.y);
        SetPanel(3, areaBounds.max.x, cameraBounds.max.x, areaBounds.min.y, areaBounds.max.y);
    }

    private Bounds GetCameraBounds()
    {
        // Orthographicカメラの表示範囲をワールド座標のBoundsとして計算します。
        float height = targetCamera.orthographicSize * 2f;
        float width = height * targetCamera.aspect;
        Vector3 center = targetCamera.transform.position;
        center.z = zPosition;

        return new Bounds(center, new Vector3(width, height, 0f));
    }

    private SpriteRenderer CreatePanel(string panelName)
    {
        GameObject panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(transform, false);

        SpriteRenderer panel = panelObject.AddComponent<SpriteRenderer>();
        panel.sprite = panelSprite;
        panel.color = fillColor;
        panel.sortingOrder = sortingOrder;

        return panel;
    }

    private Sprite CreatePanelSprite()
    {
        // 単色矩形なので、1x1の白Spriteを拡大して使います。
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }

    private void SetPanel(int index, float minX, float maxX, float minY, float maxY)
    {
        SpriteRenderer panel = panels[index];
        float width = Mathf.Max(0f, maxX - minX);
        float height = Mathf.Max(0f, maxY - minY);
        bool isVisible = width > 0f && height > 0f;

        // 幅または高さが0の場所は表示せず、不要な重なりを避けます。
        panel.enabled = isVisible;
        if (!isVisible)
        {
            return;
        }

        panel.transform.position = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, zPosition);
        panel.transform.localScale = new Vector3(width, height, 1f);
    }

    private void SetPanelsVisible(bool isVisible)
    {
        if (panels == null)
        {
            return;
        }

        foreach (SpriteRenderer panel in panels)
        {
            if (panel != null)
            {
                panel.enabled = isVisible;
            }
        }
    }
}
