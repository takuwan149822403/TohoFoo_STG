#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class EnemyBulletVariantPrefabGenerator
{
    private const string SourceDirectory = "Assets/Materials/BulletVariants";
    private const string PrefabsRoot = "Assets/Prefabs";
    private const string ResourcesRoot = "Assets/Resources";
    private const string OutputDirectory = PrefabsRoot + "/EnemyBulletVariants";
    private const string CatalogAssetPath = ResourcesRoot + "/" + EnemyBulletVariantCatalog.ResourceName + ".asset";
    private const ushort FirstVariantId = 1000;

    private static readonly EnemyBulletVisualSize[] VisualSizes =
    {
        EnemyBulletVisualSize.Small,
        EnemyBulletVisualSize.Medium,
        EnemyBulletVisualSize.Large,
        EnemyBulletVisualSize.Laser
    };

    [MenuItem("Tools/Bullets/Rebuild Added Bullet Prefabs")]
    public static void GenerateAll()
    {
        EnsureFolder(PrefabsRoot);
        EnsureFolder(ResourcesRoot);
        EnsureFolder(OutputDirectory);
        AssetDatabase.Refresh();

        string[] texturePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { SourceDirectory })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        Dictionary<string, ushort> existingIds = LoadExistingIds(out HashSet<ushort> usedIds);
        ushort nextId = FindNextAvailableId(usedIds, FirstVariantId);
        int generatedCount = 0;

        foreach (string texturePath in texturePaths)
        {
            ConfigureTextureImporter(texturePath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            if (sprite == null)
            {
                Debug.LogWarning($"Spriteとして読み込めないためスキップしました: {texturePath}");
                continue;
            }

            string designName = Path.GetFileNameWithoutExtension(texturePath);
            foreach (EnemyBulletVisualSize visualSize in VisualSizes)
            {
                string key = BuildKey(texturePath, visualSize);
                if (!existingIds.TryGetValue(key, out ushort prefabId))
                {
                    prefabId = nextId;
                    usedIds.Add(prefabId);
                    existingIds.Add(key, prefabId);
                    nextId = FindNextAvailableId(usedIds, (ushort)(prefabId + 1));
                }

                CreateOrUpdatePrefab(sprite, texturePath, designName, visualSize, prefabId);
                generatedCount++;
            }
        }

        CreateOrUpdateCatalog();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        int expectedCount = texturePaths.Length * VisualSizes.Length;
        int savedCount = AssetDatabase.FindAssets("t:Prefab", new[] { OutputDirectory }).Length;
        if (generatedCount != expectedCount || savedCount < expectedCount)
        {
            throw new InvalidOperationException(
                $"追加弾Prefabの生成数が不足しています。生成 {generatedCount} / 保存 {savedCount} / 期待 {expectedCount}");
        }

        Debug.Log($"追加弾Prefabを {generatedCount} 件生成しました（素材 {texturePaths.Length} 件 × 4サイズ）。");
    }

    private static void CreateOrUpdateCatalog()
    {
        EnemyBulletVariantCatalog catalog = AssetDatabase.LoadAssetAtPath<EnemyBulletVariantCatalog>(CatalogAssetPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<EnemyBulletVariantCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
        }

        EnemyBullet[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { OutputDirectory })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path))
            .Where(prefab => prefab != null)
            .Select(prefab => prefab.GetComponent<EnemyBullet>())
            .Where(prefab => prefab != null && prefab.GetComponent<EnemyBulletVariantInfo>() != null)
            .OrderBy(prefab => prefab.GetComponent<EnemyBulletVariantInfo>().PrefabId)
            .ToArray();

        catalog.Configure(prefabs);
        EditorUtility.SetDirty(catalog);
    }

    private static void ConfigureTextureImporter(string texturePath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool requiresReimport = importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || !Mathf.Approximately(importer.spritePixelsPerUnit, 100f)
            || importer.filterMode != FilterMode.Point
            || importer.mipmapEnabled
            || !importer.alphaIsTransparency
            || importer.textureCompression != TextureImporterCompression.Uncompressed;

        if (!requiresReimport)
        {
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static Dictionary<string, ushort> LoadExistingIds(out HashSet<ushort> usedIds)
    {
        Dictionary<string, ushort> idsByKey = new Dictionary<string, ushort>(StringComparer.Ordinal);
        usedIds = new HashSet<ushort>();

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { OutputDirectory }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            EnemyBulletVariantInfo info = prefab != null ? prefab.GetComponent<EnemyBulletVariantInfo>() : null;
            if (info == null || info.PrefabId < FirstVariantId)
            {
                continue;
            }

            usedIds.Add(info.PrefabId);
            string key = BuildKey(info.SourceTexturePath, info.VisualSize);
            if (!idsByKey.ContainsKey(key))
            {
                idsByKey.Add(key, info.PrefabId);
            }
        }

        return idsByKey;
    }

    private static ushort FindNextAvailableId(HashSet<ushort> usedIds, ushort startId)
    {
        int candidate = Mathf.Max(FirstVariantId, startId);
        while (candidate <= ushort.MaxValue && usedIds.Contains((ushort)candidate))
        {
            candidate++;
        }

        if (candidate > ushort.MaxValue)
        {
            throw new InvalidOperationException("追加弾Prefab用のIDを確保できませんでした。");
        }

        return (ushort)candidate;
    }

    private static void CreateOrUpdatePrefab(
        Sprite sprite,
        string texturePath,
        string designName,
        EnemyBulletVisualSize visualSize,
        ushort prefabId)
    {
        string sizeLabel = GetSizeLabel(visualSize);
        GameObject root = new GameObject($"{designName}_{visualSize}");
        root.tag = "EnemyBullet";

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;

        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        root.AddComponent<EnemyBullet>();
        ConfigureScaleAndCollider(root, sprite, visualSize);

        EnemyBulletVariantInfo info = root.AddComponent<EnemyBulletVariantInfo>();
        info.Configure(prefabId, $"{designName}/{sizeLabel}", texturePath, visualSize);

        string prefabPath = $"{OutputDirectory}/{prefabId}.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        if (savedPrefab == null)
        {
            throw new InvalidOperationException($"Prefabの保存に失敗しました: {prefabPath}");
        }
    }

    private static void ConfigureScaleAndCollider(GameObject root, Sprite sprite, EnemyBulletVisualSize visualSize)
    {
        Vector2 spriteSize = sprite.bounds.size;
        if (visualSize == EnemyBulletVisualSize.Laser)
        {
            const float targetWidth = 0.18f;
            const float targetLength = 2.8f;
            root.transform.localScale = new Vector3(
                targetWidth / Mathf.Max(0.001f, spriteSize.x),
                targetLength / Mathf.Max(0.001f, spriteSize.y),
                1f);

            CapsuleCollider2D capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.isTrigger = true;
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(spriteSize.x * 0.62f, spriteSize.y * 0.88f);
            return;
        }

        float targetDiameter;
        switch (visualSize)
        {
            case EnemyBulletVisualSize.Small:
                targetDiameter = 0.22f;
                break;
            case EnemyBulletVisualSize.Medium:
                targetDiameter = 0.38f;
                break;
            case EnemyBulletVisualSize.Large:
                targetDiameter = 0.64f;
                break;
            default:
                targetDiameter = 0.38f;
                break;
        }

        float sourceDiameter = Mathf.Max(0.001f, Mathf.Max(spriteSize.x, spriteSize.y));
        float scale = targetDiameter / sourceDiameter;
        root.transform.localScale = new Vector3(scale, scale, 1f);

        CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = sourceDiameter * 0.36f;
    }

    private static string GetSizeLabel(EnemyBulletVisualSize visualSize)
    {
        switch (visualSize)
        {
            case EnemyBulletVisualSize.Small:
                return "小弾";
            case EnemyBulletVisualSize.Medium:
                return "中弾";
            case EnemyBulletVisualSize.Large:
                return "大弾";
            case EnemyBulletVisualSize.Laser:
                return "レーザー";
            default:
                return visualSize.ToString();
        }
    }

    private static string BuildKey(string texturePath, EnemyBulletVisualSize visualSize)
    {
        return $"{texturePath}|{visualSize}";
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(assetPath);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folderName))
        {
            throw new InvalidOperationException($"Assetフォルダを作成できません: {assetPath}");
        }

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
