#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(StageIdAttribute))]
public class StageIdPropertyDrawer : PropertyDrawer
{
    private readonly struct IdOption
    {
        public readonly int Id;
        public readonly string Label;

        public IdOption(int id, string label)
        {
            Id = id;
            Label = $"ID {id}: {label}";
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
                    new IdOption(2, "Boss B（大鷹）")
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
                    new IdOption(12, "力符・イーグルストライク")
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
                    new IdOption(3, "Enemy C")
                };
            case StageIdKind.EnemyBulletPrefab:
                return new[]
                {
                    new IdOption(0, "弾なし"),
                    new IdOption(1, "小型丸弾（Small）"),
                    new IdOption(2, "中型丸弾（Medium）"),
                    new IdOption(3, "大型丸弾（Large）"),
                    new IdOption(4, "米粒弾（Kome）")
                };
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
                    new IdOption(11, "左自機外し・遅延")
                };
            default:
                return new IdOption[0];
        }
    }
}
#endif
