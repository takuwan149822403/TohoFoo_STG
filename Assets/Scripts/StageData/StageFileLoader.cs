using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public static class StageFileLoader
{
    public static IEnumerator Load(string fileNameOrPath, Action<StageDefinition> onLoaded, Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrPath))
        {
            onError?.Invoke("Stage file name is empty.");
            yield break;
        }

        string path = Path.IsPathRooted(fileNameOrPath)
            ? fileNameOrPath
            : Path.Combine(Application.streamingAssetsPath, fileNameOrPath);

        byte[] bytes = null;
        string error = null;

        if (CanUseDirectFileRead(path))
        {
            try
            {
                bytes = File.ReadAllBytes(path);
            }
            catch (Exception exception)
            {
                error = exception.Message;
            }
        }

        if (bytes == null)
        {
            string uri = path.Contains("://") ? path : "file://" + path;
            using (UnityWebRequest request = UnityWebRequest.Get(uri))
            {
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    bytes = request.downloadHandler.data;
                }
                else
                {
                    error = request.error;
                }
            }
        }

        if (bytes == null)
        {
            onError?.Invoke($"Stage file load failed: {path} ({error})");
            yield break;
        }

        try
        {
            onLoaded?.Invoke(StageBinaryCodec.Read(bytes));
        }
        catch (Exception exception)
        {
            onError?.Invoke($"Stage file parse failed: {path} ({exception.Message})");
        }
    }

    private static bool CanUseDirectFileRead(string path)
    {
        if (path.Contains("://"))
        {
            return false;
        }

        return File.Exists(path);
    }
}
