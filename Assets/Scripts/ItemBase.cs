using UnityEngine;

public abstract class ItemBase : MonoBehaviour
{
    // アイテムが下方向へ落ちる速度です。
    [SerializeField] private float fallSpeed = 1.2f;

    // 上部回収時にPlayerのHitBoxへ引き寄せられる速度です。
    [SerializeField] private float attractSpeed = 12f;

    private Transform attractTarget;
    private bool isAttracting;

    public bool IsCollected { get; private set; }

    public void StartAttracting(Transform target)
    {
        if (target == null || IsCollected)
        {
            return;
        }

        attractTarget = target;
        isAttracting = true;
    }

    protected virtual void Update()
    {
        if (isAttracting && attractTarget != null)
        {
            transform.position = Vector3.MoveTowards(transform.position, attractTarget.position, attractSpeed * Time.deltaTime);
            return;
        }

        transform.position += Vector3.down * fallSpeed * Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null || IsCollected)
        {
            return;
        }

        IsCollected = true;
        Collect(player);
        Destroy(gameObject);
    }

    protected abstract void Collect(Player player);
}
