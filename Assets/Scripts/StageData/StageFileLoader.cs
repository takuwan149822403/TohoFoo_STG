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

#if !UNITY_EDITOR
        // WebGL、とくにMobile SafariではStreamingAssetsへの個別リクエストが開始されない場合があるため、
        // PlayerビルドではResourcesから同じバイナリを直接取得します。
        if (StageBinaryCatalog.TryGetBytes(fileNameOrPath, out byte[] embeddedBytes))
        {
            try
            {
                onLoaded?.Invoke(StageBinaryCodec.Read(embeddedBytes));
            }
            catch (Exception exception)
            {
                onError?.Invoke(
                    $"Embedded stage file parse failed: {fileNameOrPath} ({exception.Message})");
            }

            yield break;
        }

        // Playerビルドでは通信待ちへ戻さず、呼び出し側のStageDefinitionAssetへ即座に
        // フォールバックさせます。これで埋め込み設定に不備があっても敵生成が停止しません。
        onError?.Invoke($"Embedded stage file was not found: {fileNameOrPath}");
        yield break;
#endif

        string path = ResolvePath(fileNameOrPath);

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
            string uri = ResolveRequestUri(path);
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
#if UNITY_WEBGL && !UNITY_EDITOR
        return false;
#else
        if (path.Contains("://"))
        {
            return false;
        }

        return File.Exists(path);
#endif
    }

    private static string ResolvePath(string fileNameOrPath)
    {
        if (Path.IsPathRooted(fileNameOrPath)
            || Uri.TryCreate(fileNameOrPath, UriKind.Absolute, out _))
        {
            return fileNameOrPath.Replace('\\', '/');
        }

        string streamingAssetsPath =
            Application.streamingAssetsPath.Replace('\\', '/').TrimEnd('/');
        return streamingAssetsPath + "/" + fileNameOrPath.TrimStart('/', '\\');
    }

    private static string ResolveRequestUri(string path)
    {
        if (Uri.TryCreate(path, UriKind.Absolute, out Uri absoluteUri)
            && (absoluteUri.Scheme == Uri.UriSchemeHttp
                || absoluteUri.Scheme == Uri.UriSchemeHttps
                || absoluteUri.Scheme == Uri.UriSchemeFile))
        {
            return absoluteUri.AbsoluteUri;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out Uri pageUri))
        {
            return new Uri(pageUri, path).AbsoluteUri;
        }
#endif

        return "file://" + path;
    }
}
