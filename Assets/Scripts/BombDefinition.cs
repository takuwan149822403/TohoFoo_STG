using UnityEngine;

[CreateAssetMenu(fileName = "BombA", menuName = "Game/Bomb Definition")]
public class BombDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string bombName = "BombA";
    [SerializeField] private Sprite cutInSprite;
    [SerializeField] private AudioClip activationSound;

    [Header("Bullets")]
    [SerializeField] private PlayerBullet bulletPrefab;
    [SerializeField] private int wayCount = 3;
    [SerializeField] private int burstCount = 9;
    [SerializeField] private float burstInterval = 0.08f;
    [SerializeField] private float spreadAngle = 24f;
    [SerializeField] private float bulletSpeed = 13f;
    [SerializeField] private float bulletLifeTime = 4f;
    [SerializeField] private float bulletSpawnYOffset = 0.45f;
    [SerializeField] private float bulletSpacing = 0.22f;
    [SerializeField] private int bulletDamage = 2;

    [Header("Defense")]
    [SerializeField] private int invincibleFrames = 240;

    [Header("Cut In")]
    [SerializeField] private int cutInFrames = 30;
    [SerializeField, Range(0f, 1f)] private float cutInAlpha = 0.55f;
    [SerializeField] private int cutInSortingOrder = 1600;

    public string BombName => bombName;
    public Sprite CutInSprite => cutInSprite;
    public AudioClip ActivationSound => activationSound;
    public PlayerBullet BulletPrefab => bulletPrefab;
    public int WayCount => Mathf.Max(1, wayCount);
    public int BurstCount => Mathf.Max(1, burstCount);
    public float BurstInterval => Mathf.Max(0f, burstInterval);
    public float SpreadAngle => spreadAngle;
    public float BulletSpeed => bulletSpeed;
    public float BulletLifeTime => bulletLifeTime;
    public float BulletSpawnYOffset => bulletSpawnYOffset;
    public float BulletSpacing => bulletSpacing;
    public int BulletDamage => Mathf.Max(1, bulletDamage);
    public int InvincibleFrames => Mathf.Max(0, invincibleFrames);
    public int CutInFrames => Mathf.Max(0, cutInFrames);
    public float CutInAlpha => cutInAlpha;
    public int CutInSortingOrder => cutInSortingOrder;
}
