using UnityEngine;

public class PowerItem : ItemBase
{
    // 1つ取得したときに増えるPower量です。
    [SerializeField] private float powerValue = 0.1f;

    public float PowerValue => powerValue;

    protected override void Collect(Player player)
    {
        player.CollectPowerItem(this);
    }
}
