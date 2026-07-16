public class BombItem : ItemBase
{
    protected override void Collect(Player player)
    {
        player.CollectBombItem(this);
    }
}
