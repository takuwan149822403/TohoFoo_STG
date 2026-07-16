using UnityEngine;

public static class Boss_Move_Method
{
    public static Vector3 GetNextTarget(ushort methodId, Bounds bounds, Vector3 currentPosition, float topYOffset)
    {
        switch (methodId)
        {
            case 1:
                return RandomTop(bounds, topYOffset);
            case 2:
                return new Vector3(bounds.center.x, bounds.max.y - topYOffset, 0f);
            case 3:
                return RandomSmallMove(bounds, topYOffset);
            default:
                Debug.LogWarning($"Boss_Move_Method ID {methodId} is not registered.");
                return currentPosition;
        }
    }

    private static Vector3 RandomTop(Bounds bounds, float topYOffset)
    {
        float minX = bounds.min.x + 1f;
        float maxX = bounds.max.x - 1f;

        if (minX > maxX)
        {
            minX = bounds.min.x;
            maxX = bounds.max.x;
        }

        return new Vector3(Random.Range(minX, maxX), bounds.max.y - topYOffset, 0f);
    }

    private static Vector3 RandomSmallMove(Bounds bounds, float topYOffset)
    {
        const float xRange = 0.5f;
        const float yRange = 0.7f;
        const float edgeMargin = 0.5f;

        float baseY = bounds.max.y - topYOffset;
        float targetX = Random.Range(bounds.center.x - xRange, bounds.center.x + xRange);
        float targetY = Random.Range(baseY - yRange, baseY + yRange);

        targetX = Mathf.Clamp(targetX, bounds.min.x + edgeMargin, bounds.max.x - edgeMargin);
        targetY = Mathf.Clamp(targetY, bounds.min.y + edgeMargin, bounds.max.y - edgeMargin);
        return new Vector3(targetX, targetY, 0f);
    }
}
