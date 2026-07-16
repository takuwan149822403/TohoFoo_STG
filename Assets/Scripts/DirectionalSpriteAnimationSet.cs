using UnityEngine;

[CreateAssetMenu(fileName = "DirectionalSpriteAnimationSet", menuName = "Animation/Directional Sprite Animation Set")]
public class DirectionalSpriteAnimationSet : ScriptableObject
{
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private bool animateWhenIdle;
    [SerializeField] private bool flipLeftFrames;
    [SerializeField] private bool flipRightFrames;
    [SerializeField] private Sprite[] frontFrames;
    [SerializeField] private Sprite[] backFrames;
    [SerializeField] private Sprite[] leftFrames;
    [SerializeField] private Sprite[] rightFrames;

    public float FramesPerSecond => framesPerSecond;
    public bool AnimateWhenIdle => animateWhenIdle;
    public bool FlipLeftFrames => flipLeftFrames;
    public bool FlipRightFrames => flipRightFrames;
    public Sprite[] FrontFrames => frontFrames;
    public Sprite[] BackFrames => backFrames;
    public Sprite[] LeftFrames => leftFrames;
    public Sprite[] RightFrames => rightFrames;
}
