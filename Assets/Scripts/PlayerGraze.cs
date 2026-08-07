using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerGraze : MonoBehaviour
{
    private const int LaserGrazeIntervalFrames = 10;

    private sealed class LaserContact
    {
        public MonoBehaviour Target;
        public readonly HashSet<Collider2D> Colliders = new HashSet<Collider2D>();
        public int NextGrazeFrame;
    }

    private readonly Dictionary<MonoBehaviour, LaserContact> laserContacts = new Dictionary<MonoBehaviour, LaserContact>();
    private readonly List<MonoBehaviour> contactsToRemove = new List<MonoBehaviour>();
    private Player ownerPlayer;
    private Vector3 baseLocalScale;

    private void Awake()
    {
        ownerPlayer = GetComponentInParent<Player>();
        baseLocalScale = transform.localScale;
    }

    public void SetRangeMultiplier(float multiplier)
    {
        transform.localScale = baseLocalScale * Mathf.Max(1f, multiplier);
    }

    private void FixedUpdate()
    {
        contactsToRemove.Clear();

        foreach (KeyValuePair<MonoBehaviour, LaserContact> pair in laserContacts)
        {
            LaserContact contact = pair.Value;
            contact.Colliders.RemoveWhere(collider => collider == null);
            if (contact.Target == null || contact.Colliders.Count == 0)
            {
                contactsToRemove.Add(pair.Key);
                continue;
            }

            while (Time.frameCount >= contact.NextGrazeFrame)
            {
                AddGraze();
                contact.NextGrazeFrame += LaserGrazeIntervalFrames;
            }
        }

        foreach (MonoBehaviour target in contactsToRemove)
        {
            laserContacts.Remove(target);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        RegisterContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // Graze生成時点ですでに重なっていた弾も取りこぼさないようにします。
        RegisterContact(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!TryGetLaser(other, out MonoBehaviour laser))
        {
            return;
        }

        if (!laserContacts.TryGetValue(laser, out LaserContact contact))
        {
            return;
        }

        contact.Colliders.Remove(other);
        if (contact.Colliders.Count == 0)
        {
            laserContacts.Remove(laser);
        }
    }

    private void RegisterContact(Collider2D other)
    {
        if (other == null || !other.CompareTag("EnemyBullet"))
        {
            return;
        }

        EnemyBullet bullet = other.GetComponentInParent<EnemyBullet>();
        if (bullet != null)
        {
            if (bullet.TryMarkGrazed())
            {
                AddGraze();
            }

            return;
        }

        if (!TryGetLaser(other, out MonoBehaviour laser))
        {
            return;
        }

        MarkLaserGrazed(laser);
        if (!laserContacts.TryGetValue(laser, out LaserContact contact))
        {
            contact = new LaserContact
            {
                Target = laser,
                NextGrazeFrame = Time.frameCount + LaserGrazeIntervalFrames
            };
            laserContacts.Add(laser, contact);
            AddGraze();
        }

        contact.Colliders.Add(other);
    }

    private static bool TryGetLaser(Collider2D other, out MonoBehaviour laser)
    {
        EnemyLaserBullet straightLaser = other.GetComponentInParent<EnemyLaserBullet>();
        if (straightLaser != null)
        {
            laser = straightLaser;
            return true;
        }

        CurvedEnemyLaser curvedLaser = other.GetComponentInParent<CurvedEnemyLaser>();
        if (curvedLaser != null)
        {
            laser = curvedLaser;
            return true;
        }

        Stage3LaserHazard stage3Laser = other.GetComponentInParent<Stage3LaserHazard>();
        if (stage3Laser != null)
        {
            laser = stage3Laser;
            return true;
        }

        laser = null;
        return false;
    }

    private static void MarkLaserGrazed(MonoBehaviour laser)
    {
        if (laser is EnemyLaserBullet straightLaser)
        {
            straightLaser.isGraze = true;
        }
        else if (laser is CurvedEnemyLaser curvedLaser)
        {
            curvedLaser.isGraze = true;
        }
        else if (laser is Stage3LaserHazard stage3Laser)
        {
            stage3Laser.TryMarkGrazed();
        }
    }

    private void AddGraze()
    {
        if (ownerPlayer != null)
        {
            ownerPlayer.AddGraze();
        }
    }
}
