using UnityEngine;

[DisallowMultipleComponent]
public sealed class Stage3BatFamiliar : MonoBehaviour
{
    [Header("Orbit")]
    [SerializeField] private Vector2 orbitCenterOffset = new Vector2(0f, 0.7f);
    [SerializeField] private Vector2 orbitRadius = new Vector2(0.86f, 0.24f);
    [SerializeField, Min(0.01f)] private float orbitAngularSpeed = 1.8f;

    [Header("Deployment")]
    [SerializeField, Min(0.1f)] private float deployHalfWidth = 2.05f;
    [SerializeField] private float deployYOffset = 0.05f;
    [SerializeField, Min(0f)] private float deployArcHeight = 0.16f;
    [SerializeField, Min(0.1f)] private float positionSharpness = 9f;
    [SerializeField] private Transform shotOrigin;

    [Header("Slot")]
    [SerializeField, Range(0, 5)] private int familiarIndex;
    [SerializeField, Range(2, 6)] private int familiarCount = 2;

    private BossA ownerBoss;
    private float orbitPhase;
    private float deployUntilTime;

    public Transform ShotOriginTransform => shotOrigin != null ? shotOrigin : transform;
    public Vector3 ShotOrigin => ShotOriginTransform.position;
    public Vector3 ShotPosition => ShotOrigin;
    public bool IsDeployed => Time.time < deployUntilTime;
    public int FamiliarIndex => familiarIndex;
    public int FamiliarCount => familiarCount;

    /// <summary>
    /// Assigns this familiar to a stable slot in a two-to-six bat formation and parents it to BossA.
    /// </summary>
    public void Configure(BossA boss, int index, int count)
    {
        ownerBoss = boss;
        familiarCount = Mathf.Clamp(count, 2, 6);
        familiarIndex = Mathf.Clamp(index, 0, familiarCount - 1);
        orbitPhase = Mathf.PI * 2f * familiarIndex / familiarCount;

        if (ownerBoss != null && transform.parent != ownerBoss.transform)
        {
            transform.SetParent(ownerBoss.transform, false);
        }

        transform.localPosition = GetOrbitPosition(Time.time);
    }

    /// <summary>
    /// Spreads the familiar formation across the boss's left and right sides for the requested time.
    /// Repeated calls extend the current deployment.
    /// </summary>
    public void Deploy(float duration)
    {
        deployUntilTime = Mathf.Max(deployUntilTime, Time.time + Mathf.Max(0.01f, duration));
    }

    public void Recall()
    {
        deployUntilTime = 0f;
    }

    private void Awake()
    {
        ownerBoss = GetComponentInParent<BossA>();
        familiarCount = Mathf.Clamp(familiarCount, 2, 6);
        familiarIndex = Mathf.Clamp(familiarIndex, 0, familiarCount - 1);
        orbitPhase = Mathf.PI * 2f * familiarIndex / familiarCount;
    }

    private void Update()
    {
        if (ownerBoss == null)
        {
            ownerBoss = GetComponentInParent<BossA>();
            if (ownerBoss == null)
            {
                return;
            }
        }

        Vector3 targetPosition = IsDeployed
            ? GetDeployedPosition()
            : GetOrbitPosition(Time.time);
        float interpolation = 1f - Mathf.Exp(-positionSharpness * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, interpolation);
    }

    private Vector3 GetOrbitPosition(float time)
    {
        float angle = time * orbitAngularSpeed + orbitPhase;
        float x = orbitCenterOffset.x + Mathf.Cos(angle) * orbitRadius.x;
        // orbitCenterOffset keeps the complete ellipse behind (above) the downward-facing boss.
        float y = orbitCenterOffset.y + Mathf.Sin(angle) * orbitRadius.y;
        return new Vector3(x, y, transform.localPosition.z);
    }

    private Vector3 GetDeployedPosition()
    {
        float slotRate = familiarCount <= 1
            ? 0f
            : familiarIndex / (float)(familiarCount - 1);
        float horizontalRate = Mathf.Lerp(-1f, 1f, slotRate);
        float y = deployYOffset + (1f - Mathf.Abs(horizontalRate)) * deployArcHeight;
        return new Vector3(horizontalRate * deployHalfWidth, y, transform.localPosition.z);
    }

    private void OnValidate()
    {
        familiarCount = Mathf.Clamp(familiarCount, 2, 6);
        familiarIndex = Mathf.Clamp(familiarIndex, 0, familiarCount - 1);
        orbitRadius.x = Mathf.Max(0f, orbitRadius.x);
        orbitRadius.y = Mathf.Max(0f, orbitRadius.y);
    }
}
