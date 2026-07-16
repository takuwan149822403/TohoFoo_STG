public class ScoreItem : ItemBase
{
    [UnityEngine.SerializeField] private int scoreValue = 500;

    // 1つ取得したときに増えるScore量です。
    public int ScoreValue => scoreValue;

    protected override void Collect(Player player)
    {
        player.CollectScoreItem(this);
    }
}
