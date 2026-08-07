#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(StageIdAttribute))]
public class StageIdPropertyDrawer : PropertyDrawer
{
    private const string VariantPrefabDirectory = "Assets/Prefabs/EnemyBulletVariants";
    private static IReadOnlyList<IdOption> cachedEnemyBulletPrefabOptions;

    private readonly struct IdOption
    {
        public readonly int Id;
        public readonly string Label;

        public IdOption(int id, string label)
        {
            Id = id;
            Label = label.Contains("/") ? $"{label} (ID {id})" : $"ID {id}: {label}";
        }
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        StageIdAttribute idAttribute = (StageIdAttribute)attribute;
        IReadOnlyList<IdOption> options = GetOptions(idAttribute.Kind);
        int currentId = property.intValue;
        int selectedIndex = -1;
        string[] labels = new string[options.Count + 1];

        for (int i = 0; i < options.Count; i++)
        {
            labels[i] = options[i].Label;
            if (options[i].Id == currentId)
            {
                selectedIndex = i;
            }
        }

        int optionCount = options.Count;
        if (selectedIndex < 0)
        {
            selectedIndex = optionCount;
            labels[optionCount] = $"未登録 (ID {currentId})";
        }
        else
        {
            System.Array.Resize(ref labels, optionCount);
        }

        EditorGUI.BeginProperty(position, label, property);
        int nextIndex = EditorGUI.Popup(position, label.text, selectedIndex, labels);
        if (nextIndex >= 0 && nextIndex < optionCount)
        {
            property.intValue = options[nextIndex].Id;
        }
        EditorGUI.EndProperty();
    }

    private static IReadOnlyList<IdOption> GetOptions(StageIdKind kind)
    {
        switch (kind)
        {
            case StageIdKind.Boss:
                return new[]
                {
                    new IdOption(1, "Boss A（黒鳥）"),
                    new IdOption(2, "Boss B（大鷹）"),
                    new IdOption(3, "Boss C（山紫響）"),
                    new IdOption(5, "Boss E（久石烈華）")
                };
            case StageIdKind.BossBulletPattern:
                return new[]
                {
                    new IdOption(1, "回転リング＋3Way自機狙い"),
                    new IdOption(2, "2対螺旋弾"),
                    new IdOption(3, "花形弾幕＋レーザー"),
                    new IdOption(4, "20Wayリング＋5Way自機狙い"),
                    new IdOption(5, "黒羽符・月影の羽壁"),
                    new IdOption(6, "夜翼符・零れ星の黒羽"),
                    new IdOption(7, "左右上端・交差8Way"),
                    new IdOption(8, "左右上端・交差10Way"),
                    new IdOption(9, "猛禽・強食の翼"),
                    new IdOption(10, "左右上端・交差12Way"),
                    new IdOption(11, "豪符・鳶が鷹を生む"),
                    new IdOption(12, "力符・イーグルストライク"),
                    new IdOption(13, "通常・極太レーザー米粒豪雨"),
                    new IdOption(14, "詰石「パイルドストーン」"),
                    new IdOption(15, "通常・反射超音波円環"),
                    new IdOption(16, "探知「聴音発信型レーダー MK-1」"),
                    new IdOption(17, "通常・高速反射超音波円環"),
                    new IdOption(18, "探知「八一式 電信探信儀」"),
                    new IdOption(19, "通常・米粒ワインダー"),
                    new IdOption(20, "化学「復活液の即席レシピ」"),
                    new IdOption(21, "畏怖「病原菌の運び」")
                };
            case StageIdKind.BossMovePattern:
                return new[]
                {
                    new IdOption(1, "上部ランダム横移動"),
                    new IdOption(2, "上部中央固定"),
                    new IdOption(3, "上部小範囲・低速移動")
                };
            case StageIdKind.Enemy:
                return new[]
                {
                    new IdOption(1, "Enemy A"),
                    new IdOption(2, "Enemy B"),
                    new IdOption(3, "Enemy C"),
                    new IdOption(4, "中型・日輪"),
                    new IdOption(5, "中型・月輪"),
                    new IdOption(6, "中型・宴")
                };
            case StageIdKind.EnemyBulletPrefab:
                return GetEnemyBulletPrefabOptions();
            case StageIdKind.EnemyBulletPattern:
                return new[]
                {
                    new IdOption(0, "発射なし"),
                    new IdOption(1, "自機狙い1Way"),
                    new IdOption(2, "自機狙い3Way"),
                    new IdOption(3, "自機狙い5Way"),
                    new IdOption(4, "全方位奇数9Way・即時"),
                    new IdOption(5, "全方位偶数10Way・即時"),
                    new IdOption(6, "右自機外し・即時"),
                    new IdOption(7, "左自機外し・即時"),
                    new IdOption(8, "全方位奇数9Way・遅延"),
                    new IdOption(9, "全方位偶数10Way・遅延"),
                    new IdOption(10, "右自機外し・遅延"),
                    new IdOption(11, "左自機外し・遅延"),
                    new IdOption(12, "低速・自機狙い1Way"),
                    new IdOption(13, "低速・自機狙い3Way"),
                    new IdOption(14, "低速・自機狙い5Way"),
                    new IdOption(15, "低速・全方位奇数9Way・即時"),
                    new IdOption(16, "低速・全方位偶数10Way・即時"),
                    new IdOption(17, "低速・右自機外し・即時"),
                    new IdOption(18, "低速・左自機外し・即時"),
                    new IdOption(19, "低速・全方位奇数9Way・遅延"),
                    new IdOption(20, "低速・全方位偶数10Way・遅延"),
                    new IdOption(21, "低速・右自機外し・遅延"),
                    new IdOption(22, "低速・左自機外し・遅延"),
                    new IdOption(23, "レーザー・低速自機狙い3Way（Enemy C専用）"),
                    new IdOption(24, "レーザー・通常速自機狙い1Way（Enemy C専用）"),
                    new IdOption(25, "レーザー・通常速全方位9Way（Enemy C専用・単体推奨）")
                };
            default:
                return new IdOption[0];
        }
    }

    [InitializeOnLoadMethod]
    private static void RegisterProjectChangeCallback()
    {
        EditorApplication.projectChanged -= ClearEnemyBulletPrefabCache;
        EditorApplication.projectChanged += ClearEnemyBulletPrefabCache;
    }

    private static void ClearEnemyBulletPrefabCache()
    {
        cachedEnemyBulletPrefabOptions = null;
    }

    private static IReadOnlyList<IdOption> GetEnemyBulletPrefabOptions()
    {
        if (cachedEnemyBulletPrefabOptions != null)
        {
            return cachedEnemyBulletPrefabOptions;
        }

        List<IdOption> options = new List<IdOption>
        {
            new IdOption(0, "標準/弾なし"),
            new IdOption(1, "標準/小型丸弾（Small）"),
            new IdOption(2, "標準/中型丸弾（Medium）"),
            new IdOption(3, "標準/大型丸弾（Large）"),
            new IdOption(4, "標準/米粒弾（Kome）")
        };

        IEnumerable<EnemyBulletVariantInfo> variantInfos = AssetDatabase
            .FindAssets("t:Prefab", new[] { VariantPrefabDirectory })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path))
            .Where(prefab => prefab != null)
            .Select(prefab => prefab.GetComponent<EnemyBulletVariantInfo>())
            .Where(info => info != null)
            // ID 1000～1031は縦長のレーザー素材です。通常弾へ指定すると極端に
            // 小さく見えるため、通常弾Prefabの候補から除外します。
            .Where(info => info.PrefabId < 1000 || info.PrefabId > 1031)
            .OrderBy(info => info.SourceTexturePath, StringComparer.Ordinal)
            .ThenBy(info => info.VisualSize);

        foreach (EnemyBulletVariantInfo info in variantInfos)
        {
            options.Add(new IdOption(info.PrefabId, $"追加弾/{info.DisplayName}"));
        }

        cachedEnemyBulletPrefabOptions = options;
        return cachedEnemyBulletPrefabOptions;
    }
}
#endif
