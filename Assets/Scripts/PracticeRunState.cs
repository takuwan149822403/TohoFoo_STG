using UnityEngine;

public enum PracticeRunTarget
{
    FullStage,
    BossOnly
}

public readonly struct PracticeRunRequest
{
    public int StageNumber { get; }
    public PracticeRunTarget Target { get; }
    public string SceneName => $"Stage{StageNumber:00}";
    public bool StartsAtBoss => Target == PracticeRunTarget.BossOnly;

    public PracticeRunRequest(int stageNumber, PracticeRunTarget target)
    {
        StageNumber = Mathf.Clamp(stageNumber, 1, 3);
        Target = target;
    }
}

/// <summary>
/// Titleから実Stage SceneへPractice要求を渡す一時状態です。
/// GameManager側はTryGetForStageで要求を参照し、Practice終了またはTitle復帰時にClearします。
/// 一度きりの遷移として扱う場合はTryConsumeForStageを利用できます。
/// </summary>
public static class PracticeRunState
{
    private static bool hasRequest;
    private static PracticeRunRequest request;

    public static bool IsActive => hasRequest;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnGameStart()
    {
        Clear();
    }

    public static PracticeRunRequest Prepare(int stageNumber, PracticeRunTarget target)
    {
        request = new PracticeRunRequest(stageNumber, target);
        hasRequest = true;
        return request;
    }

    public static bool TryPeek(out PracticeRunRequest currentRequest)
    {
        currentRequest = request;
        return hasRequest;
    }

    public static bool TryGetForStage(int stageNumber, out PracticeRunRequest currentRequest)
    {
        currentRequest = request;
        return hasRequest
            && stageNumber >= 1
            && stageNumber <= 3
            && request.StageNumber == stageNumber;
    }

    public static bool TryConsumeForStage(int stageNumber, out PracticeRunRequest currentRequest)
    {
        if (!TryGetForStage(stageNumber, out currentRequest))
        {
            return false;
        }

        Clear();
        return true;
    }

    public static void Clear()
    {
        hasRequest = false;
        request = default;
    }
}
