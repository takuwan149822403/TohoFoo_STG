using UnityEngine;

public enum EnemyBulletVisualSize
{
    Small,
    Medium,
    Large,
    Laser
}

[DisallowMultipleComponent]
public sealed class EnemyBulletVariantInfo : MonoBehaviour
{
    [SerializeField] private ushort prefabId;
    [SerializeField] private string displayName;
    [SerializeField] private string sourceTexturePath;
    [SerializeField] private EnemyBulletVisualSize visualSize;

    public ushort PrefabId => prefabId;
    public string DisplayName => displayName;
    public string SourceTexturePath => sourceTexturePath;
    public EnemyBulletVisualSize VisualSize => visualSize;

    public void Configure(ushort id, string label, string texturePath, EnemyBulletVisualSize size)
    {
        prefabId = id;
        displayName = label;
        sourceTexturePath = texturePath;
        visualSize = size;
    }
}
