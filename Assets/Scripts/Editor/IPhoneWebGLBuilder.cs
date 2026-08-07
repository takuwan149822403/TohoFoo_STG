using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class IPhoneWebGLBuilder
{
    private const string DefaultOutputDirectory = "Builds/WebGL-iPhone";
    private const string OutputArgument = "-webglOutputPath";

    [MenuItem("Build/WebGL/iPhoneテスト用ビルド")]
    public static void BuildFromMenu()
    {
        Build(DefaultOutputDirectory);
    }

    // コマンドライン:
    // Unity -batchmode -quit -projectPath . -executeMethod IPhoneWebGLBuilder.BuildFromCommandLine
    public static void BuildFromCommandLine()
    {
        Build(GetCommandLineOutputDirectory());
    }

    private static void Build(string outputDirectory)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            throw new BuildFailedException(
                "WebGL Build Supportが未導入です。Unity Hubから対象EditorへWebGLモジュールを追加してください。");
        }

        ConfigureForIPhoneSafari();
        SyncEmbeddedStageFiles();
        ValidateEmbeddedStageFiles();
        ValidateRuntimeFont();

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        if (scenes.Length == 0)
        {
            throw new BuildFailedException("Build Settingsに有効なSceneがありません。");
        }

        string absoluteOutput = Path.GetFullPath(
            Path.Combine(Directory.GetCurrentDirectory(), outputDirectory));
        Directory.CreateDirectory(absoluteOutput);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = absoluteOutput,
            targetGroup = BuildTargetGroup.WebGL,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new BuildFailedException(
                $"WebGL build failed: {report.summary.result}, "
                + $"{report.summary.totalErrors} error(s)");
        }

        CopyLoadingBossSprites(absoluteOutput);

        Debug.Log(
            $"IPHONE_WEBGL_BUILD_OK path={absoluteOutput} "
            + $"size={report.summary.totalSize}");
    }

    private static void ValidateEmbeddedStageFiles()
    {
        string[] stageFileNames = { "Stage01.bytes", "Stage02.bytes", "Stage03.bytes" };
        foreach (string stageFileName in stageFileNames)
        {
            if (!StageBinaryCatalog.TryGetBytes(stageFileName, out byte[] bytes))
            {
                throw new BuildFailedException(
                    $"埋め込みStageバイナリを参照できません: {stageFileName}");
            }

            StageDefinition stage = StageBinaryCodec.Read(bytes);
            int enemyCount = stage.waves
                .Where(wave => wave != null && wave.enemies != null)
                .Sum(wave => wave.enemies.Count);
            if (enemyCount == 0)
            {
                throw new BuildFailedException(
                    $"埋め込みStageバイナリに敵データがありません: {stageFileName}");
            }

            Debug.Log(
                $"STAGE_BINARY_EMBED_OK file={stageFileName} "
                + $"waves={stage.waves.Count} enemies={enemyCount}");
        }
    }

    private static void SyncEmbeddedStageFiles()
    {
        string sourceDirectory = Path.Combine(Application.dataPath, "StreamingAssets");
        string destinationDirectory = Path.Combine(
            Application.dataPath,
            "Resources",
            "StageBinaries");
        Directory.CreateDirectory(destinationDirectory);

        string[] stageFileNames = { "Stage01.bytes", "Stage02.bytes", "Stage03.bytes" };
        foreach (string stageFileName in stageFileNames)
        {
            string source = Path.Combine(sourceDirectory, stageFileName);
            if (!File.Exists(source))
            {
                throw new BuildFailedException($"Stageバイナリがありません: {source}");
            }

            string destination = Path.Combine(
                destinationDirectory,
                Path.GetFileNameWithoutExtension(stageFileName) + ".txt");
            byte[] sourceBytes = File.ReadAllBytes(source);
            bool isCurrent = File.Exists(destination)
                && File.ReadAllBytes(destination).SequenceEqual(sourceBytes);
            if (!isCurrent)
            {
                File.WriteAllBytes(destination, sourceBytes);
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static void ValidateRuntimeFont()
    {
        Font font = JapaneseFontReference.Get(64);
        const string requiredCharacters = "♪願符五光蓮華猛禽強食詰石探知聴音発信型";
        if (font == null)
        {
            throw new BuildFailedException("WebGL用日本語フォントを参照できません。");
        }

        foreach (char character in requiredCharacters)
        {
            if (!font.HasCharacter(character))
            {
                throw new BuildFailedException(
                    $"WebGL用日本語フォントに必要な文字がありません: {character}");
            }
        }

        Debug.Log($"WEBGL_FONT_VALIDATION_OK characters={requiredCharacters}");
    }

    private static void CopyLoadingBossSprites(string absoluteOutput)
    {
        string destinationDirectory = Path.Combine(absoluteOutput, "LoadingBossSprites");
        Directory.CreateDirectory(destinationDirectory);

        string[] bossFolders = { "Player", "BossA", "BossB", "BossC", "BossE" };
        string[] sourcePrefixes = { "player", "boss_a", "boss_b", "boss_c", "boss_e" };

        for (int bossIndex = 0; bossIndex < bossFolders.Length; bossIndex++)
        {
            for (int frame = 0; frame < 4; frame++)
            {
                string source = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "Assets",
                    "Sprites",
                    "Field",
                    bossFolders[bossIndex],
                    $"{sourcePrefixes[bossIndex]}_front_{frame}.png");
                if (!File.Exists(source))
                {
                    throw new BuildFailedException($"Loading用Bossドットがありません: {source}");
                }

                string destination = Path.Combine(
                    destinationDirectory,
                    $"{sourcePrefixes[bossIndex]}_{frame}.png");
                File.Copy(source, destination, true);
            }
        }
    }

    private static void ConfigureForIPhoneSafari()
    {
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = false;

        PlayerSettings.WebGL.template = "PROJECT:iPhoneTest";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.maximumMemorySize = 2048;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.WebGL.geometricMemoryGrowthStep = 0.2f;
        PlayerSettings.WebGL.memoryGeometricGrowthCap = 96;
        PlayerSettings.WebGL.exceptionSupport =
            WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.powerPreference =
            WebGLPowerPreference.HighPerformance;
    }

    private static string GetCommandLineOutputDirectory()
    {
        string[] arguments = Environment.GetCommandLineArgs();
        for (int index = 0; index < arguments.Length - 1; index++)
        {
            if (string.Equals(
                    arguments[index],
                    OutputArgument,
                    StringComparison.OrdinalIgnoreCase))
            {
                return arguments[index + 1];
            }
        }

        return DefaultOutputDirectory;
    }
}
