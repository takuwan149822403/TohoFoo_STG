using UnityEngine;

public class PlayerHitBox : MonoBehaviour
{
    // 被弾したことをPlayer本体へ通知するための参照です。
    private Player ownerPlayer;

    private void Awake()
    {
        // HitBoxはPlayerの子オブジェクトなので、親からPlayerスクリプトを取得します。
        ownerPlayer = GetComponentInParent<Player>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 敵弾以外には反応しません。Prefab側のTag設定が必要です。
        if (!other.CompareTag("EnemyBullet"))
        {
            return;
        }

        if (ownerPlayer != null && ownerPlayer.CanBeHit)
        {
            // レーザーは被弾後も残し、通常弾だけ接触した瞬間に削除します。
            if (other.GetComponent<EnemyLaserBullet>() == null
                && other.GetComponentInParent<CurvedEnemyLaser>() == null
                && other.GetComponentInParent<Stage3LaserHazard>() == null)
            {
                Destroy(other.gameObject);
            }

            ownerPlayer.OnHitByEnemyBullet();
        }
    }
}
