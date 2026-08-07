using System.IO;
using UnityEngine;

public static class StageBinaryCatalog
{
    private const string ResourceDirectory = "StageBinaries";

    public static bool TryGetBytes(string fileNameOrPath, out byte[] bytes)
    {
        bytes = null;
        if (string.IsNullOrWhiteSpace(fileNameOrPath))
        {
            return false;
        }

        string stageName = Path.GetFileNameWithoutExtension(fileNameOrPath);
        TextAsset embeddedStage = Resources.Load<TextAsset>(
            $"{ResourceDirectory}/{stageName}");
        if (embeddedStage == null)
        {
            return false;
        }

        bytes = embeddedStage.bytes;
        return bytes != null && bytes.Length > 0;
    }
}
