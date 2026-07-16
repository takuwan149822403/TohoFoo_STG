using UnityEngine;

[CreateAssetMenu(fileName = "Stage01_A", menuName = "Game/Dialogue Sequence")]
public class DialogueSequenceAsset : ScriptableObject
{
    // 会話全体の左側デフォルト立ち絵です。空なら呼び出し元のデフォルトを使います。
    [SerializeField] private Sprite leftPortrait;

    // 会話全体の右側デフォルト立ち絵です。空なら呼び出し元のデフォルトを使います。
    [SerializeField] private Sprite rightPortrait;

    // セリフ一覧です。各行で話者、名前、本文、立ち絵差し替えを設定できます。
    [SerializeField] private DialogueLine[] lines =
    {
        new DialogueLine(DialogueSpeakerSide.Left, "主人公", "テスト"),
        new DialogueLine(DialogueSpeakerSide.Right, "BossA", "テスト")
    };

    public DialogueSequence CreateSequence(Sprite fallbackLeftPortrait, Sprite fallbackRightPortrait)
    {
        bool useSelectedPlayerPortrait = PlayerPrefs.GetInt("SelectedPlayer", 0) == 1 && fallbackLeftPortrait != null;
        Sprite resolvedLeftPortrait = useSelectedPlayerPortrait ? fallbackLeftPortrait : (leftPortrait != null ? leftPortrait : fallbackLeftPortrait);
        Sprite resolvedRightPortrait = rightPortrait != null ? rightPortrait : fallbackRightPortrait;
        return new DialogueSequence(resolvedLeftPortrait, resolvedRightPortrait, lines);
    }
}
