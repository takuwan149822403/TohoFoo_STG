using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = ResourceName, menuName = "Stage/Enemy Bullet Variant Catalog")]
public sealed class EnemyBulletVariantCatalog : ScriptableObject
{
    public const string ResourceName = "EnemyBulletVariantCatalog";

    [SerializeField] private EnemyBullet[] prefabs = new EnemyBullet[0];

    private Dictionary<ushort, EnemyBullet> prefabsById;

    public EnemyBullet GetPrefab(ushort prefabId)
    {
        EnsureLookup();
        return prefabsById.TryGetValue(prefabId, out EnemyBullet prefab) ? prefab : null;
    }

    public void Configure(EnemyBullet[] bulletPrefabs)
    {
        prefabs = bulletPrefabs ?? new EnemyBullet[0];
        prefabsById = null;
    }

    private void EnsureLookup()
    {
        if (prefabsById != null)
        {
            return;
        }

        prefabsById = new Dictionary<ushort, EnemyBullet>();
        foreach (EnemyBullet prefab in prefabs)
        {
            EnemyBulletVariantInfo info = prefab != null ? prefab.GetComponent<EnemyBulletVariantInfo>() : null;
            if (info != null)
            {
                prefabsById[info.PrefabId] = prefab;
            }
        }
    }
}
