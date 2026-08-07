#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public class StageBinaryEditorWindow : EditorWindow
{
    private const string DefaultStageDefinitionDirectory = "Assets/StageDefinitions";
    private const string StreamingAssetsAssetPath = "Assets/StreamingAssets";

    private StageDefinitionAsset stageAsset;
    private SerializedObject serializedStageAsset;
    private Vector2 scrollPosition;
    private string exportFileName = "Stage01.bytes";

    [MenuItem("Tools/Stage Binary Editor")]
    public static void Open()
    {
        GetWindow<StageBinaryEditorWindow>("Stage Binary");
    }

    [MenuItem("Tools/Stage Binary Editor/Export All Stage Assets")]
    public static void ExportAllStageBinaries()
    {
        if (!Directory.Exists(Application.streamingAssetsPath))
        {
            Directory.CreateDirectory(Application.streamingAssetsPath);
        }

        string[] stageAssetGuids = AssetDatabase.FindAssets(
            "t:StageDefinitionAsset",
            new[] { DefaultStageDefinitionDirectory });
        int exportCount = 0;

        foreach (string guid in stageAssetGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.Equals(
                assetPath,
                DefaultStageDefinitionDirectory + "/StageDefinition.asset",
                StringComparison.Ordinal))
            {
                // 旧テンプレートがStage01の正式データを上書きしないよう、番号なしAssetは一括出力から除外します。
                continue;
            }

            StageDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<StageDefinitionAsset>(assetPath);
            if (asset == null || asset.Data == null)
            {
                continue;
            }

            string fileName = $"Stage{Mathf.Max(1, asset.Data.stageNumber):00}.bytes";
            string outputPath = Path.Combine(Application.streamingAssetsPath, fileName);
            File.WriteAllBytes(outputPath, StageBinaryCodec.Write(asset.Data));
            exportCount++;
        }

        AssetDatabase.Refresh();
        Debug.Log($"Stage binary export completed: {exportCount} file(s).");
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        StageDefinitionAsset selectedStageAsset = (StageDefinitionAsset)EditorGUILayout.ObjectField("Stage Asset", stageAsset, typeof(StageDefinitionAsset), false);
        if (selectedStageAsset != stageAsset)
        {
            stageAsset = selectedStageAsset;
            serializedStageAsset = null;
            if (stageAsset != null && stageAsset.Data != null)
            {
                exportFileName = $"Stage{Mathf.Max(1, stageAsset.Data.stageNumber):00}.bytes";
            }
        }

        bool createAssetRequested = false;
        bool importBinaryRequested = false;
        bool exportBinaryRequested = false;

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Create Asset"))
        {
            createAssetRequested = true;
        }

        if (GUILayout.Button("Import .bytes"))
        {
            importBinaryRequested = true;
        }

        if (GUILayout.Button("Export .bytes"))
        {
            exportBinaryRequested = true;
        }

        EditorGUILayout.EndHorizontal();

        if (createAssetRequested)
        {
            EditorApplication.delayCall += CreateStageAsset;
        }

        if (importBinaryRequested)
        {
            EditorApplication.delayCall += ImportBinary;
        }

        if (exportBinaryRequested)
        {
            EditorApplication.delayCall += ExportBinary;
        }

        exportFileName = EditorGUILayout.TextField("Default Export Name", exportFileName);

        if (stageAsset == null)
        {
            EditorGUILayout.HelpBox("StageDefinitionAssetを作成または選択してください。", MessageType.Info);
            return;
        }

        if (serializedStageAsset == null || serializedStageAsset.targetObject != stageAsset)
        {
            serializedStageAsset = new SerializedObject(stageAsset);
        }

        serializedStageAsset.Update();
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        SerializedProperty dataProperty = serializedStageAsset.FindProperty("data");
        EditorGUILayout.PropertyField(dataProperty, true);
        EditorGUILayout.EndScrollView();

        if (serializedStageAsset.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(stageAsset);
        }
    }

    private void CreateStageAsset()
    {
        CreateStageAsset(CreateDefaultStage());
    }

    private void CreateStageAsset(StageDefinition initialData)
    {
        EnsureDefaultStageDefinitionDirectory();

        string path = EditorUtility.SaveFilePanelInProject(
            "Create Stage Definition",
            "StageDefinition",
            "asset",
            "StageDefinitionAssetの保存先を選択してください。",
            DefaultStageDefinitionDirectory);

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        if (IsInStreamingAssets(path))
        {
            EditorUtility.DisplayDialog(
                "Create Failed",
                "StageDefinitionAssetはStreamingAssets内に作成できません。Assets/StageDefinitionsなど、StreamingAssets以外を選択してください。",
                "OK");
            return;
        }

        string directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
        }

        StageDefinitionAsset asset = CreateInstance<StageDefinitionAsset>();
        asset.SetData(initialData);
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        stageAsset = asset;
        serializedStageAsset = null;
    }

    private void ImportBinary()
    {
        string path = EditorUtility.OpenFilePanel("Import Stage Binary", Application.streamingAssetsPath, "bytes");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StageDefinition importedStage = StageBinaryCodec.Read(File.ReadAllBytes(path));
            if (stageAsset == null)
            {
                CreateStageAsset(importedStage);
                return;
            }

            if (stageAsset == null)
            {
                return;
            }

            Undo.RecordObject(stageAsset, "Import Stage Binary");
            stageAsset.SetData(importedStage);
            EditorUtility.SetDirty(stageAsset);
            serializedStageAsset = null;
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("Import Failed", exception.Message, "OK");
        }
    }

    private void ExportBinary()
    {
        if (stageAsset == null)
        {
            EditorUtility.DisplayDialog("Export Failed", "Stage Assetを選択してください。", "OK");
            return;
        }

        string defaultDirectory = Application.streamingAssetsPath;
        if (!Directory.Exists(defaultDirectory))
        {
            Directory.CreateDirectory(defaultDirectory);
        }

        string path = EditorUtility.SaveFilePanel("Export Stage Binary", defaultDirectory, exportFileName, "bytes");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            File.WriteAllBytes(path, StageBinaryCodec.Write(stageAsset.Data));
            AssetDatabase.Refresh();
        }
        catch (Exception exception)
        {
            EditorUtility.DisplayDialog("Export Failed", exception.Message, "OK");
        }
    }

    private bool IsInStreamingAssets(string assetPath)
    {
        string normalizedPath = assetPath.Replace('\\', '/').TrimEnd('/');
        return normalizedPath == StreamingAssetsAssetPath
            || normalizedPath.StartsWith(StreamingAssetsAssetPath + "/", StringComparison.Ordinal);
    }

    private void EnsureDefaultStageDefinitionDirectory()
    {
        if (Directory.Exists(DefaultStageDefinitionDirectory))
        {
            return;
        }

        Directory.CreateDirectory(DefaultStageDefinitionDirectory);
        AssetDatabase.Refresh();
    }

    private StageDefinition CreateDefaultStage()
    {
        StageDefinition stage = new StageDefinition
        {
            stageNumber = 1,
            totalWaveCount = 2,
            midBoss = new MidBossDefinition
            {
                enabled = true,
                appearWave = 2,
                bossId = 1,
                hp = 1000,
                bulletPatterns =
                {
                    new MidBossBulletPatternDefinition { bulletPatternId = 1, hpGaugeNumber = 1, hpPercentThreshold = 100, movePatternId = 1 },
                    new MidBossBulletPatternDefinition { bulletPatternId = 2, hpGaugeNumber = 1, hpPercentThreshold = 60, movePatternId = 1 },
                    new MidBossBulletPatternDefinition
                    {
                        bulletPatternId = 3,
                        hpGaugeNumber = 1,
                        hpPercentThreshold = 30,
                        movePatternId = 2,
                        isSpellCard = true,
                        spellCardName = "五光の黒蓮",
                        spellTimeLimitSeconds = 99f,
                        spellBonusScore = 100000,
                        spellTimeoutHpPercent = 0
                    }
                }
            },
            boss = new BossDefinition
            {
                enabled = true,
                bossId = 1,
                hp = 1200,
                hpGaugeCount = 2,
                bulletPatterns =
                {
                    new MidBossBulletPatternDefinition { bulletPatternId = 4, hpGaugeNumber = 1, hpPercentThreshold = 100, movePatternId = 1 },
                    new MidBossBulletPatternDefinition
                    {
                        bulletPatternId = 5,
                        hpGaugeNumber = 1,
                        hpPercentThreshold = 20,
                        movePatternId = 1,
                        isSpellCard = true,
                        spellCardName = "黒羽符「月影の羽壁」",
                        spellTimeLimitSeconds = 99f,
                        spellBonusScore = 150000,
                        spellTimeoutHpPercent = 0
                    },
                    new MidBossBulletPatternDefinition
                    {
                        bulletPatternId = 6,
                        hpGaugeNumber = 2,
                        hpPercentThreshold = 100,
                        movePatternId = 3,
                        isSpellCard = true,
                        spellCardName = "夜翼符「零れ星の黒羽」",
                        spellTimeLimitSeconds = 99f,
                        spellBonusScore = 200000,
                        spellTimeoutHpPercent = 0
                    }
                }
            }
        };

        StageWaveDefinition wave1 = new StageWaveDefinition { waveNumber = 1 };
        wave1.enemies.Add(new StageEnemyDefinition
        {
            enemyId = 1,
            spawnIntervalFrames = 30,
            spawnX = -2f,
            spawnY = 4.2f,
            moveDirection = StageEnemyMoveDirection.Down,
            bulletPrefabId = 4,
            normalBulletMethodId = 1
        });
        wave1.enemies.Add(new StageEnemyDefinition
        {
            enemyId = 2,
            spawnIntervalFrames = 45,
            spawnX = 2f,
            spawnY = 4.2f,
            moveDirection = StageEnemyMoveDirection.DownMiddleLeft,
            bulletPrefabId = 4,
            normalBulletMethodId = 2
        });

        stage.waves.Add(wave1);
        stage.waves.Add(new StageWaveDefinition { waveNumber = 2 });
        return stage;
    }
}
#endif
