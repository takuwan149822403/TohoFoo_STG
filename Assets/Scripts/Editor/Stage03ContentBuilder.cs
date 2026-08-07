#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Stage03ContentBuilder
{
    private const string AutoBuildSessionKey = "Stage03ContentBuilder.AutoBuildAttempted";
    private const string Stage03ScenePath = "Assets/Scenes/Stage03.unity";
    private const string Stage03DefinitionPath = "Assets/StageDefinitions/StageDefinition03.asset";
    private const string Stage03BinaryPath = "Assets/StreamingAssets/Stage03.bytes";
    private const string BossCPrefabPath = "Assets/Prefabs/Boss_C.prefab";
    private const string BossEPrefabPath = "Assets/Prefabs/Boss_E.prefab";
    private const string FamiliarPrefabPath = "Assets/Prefabs/BossC_ScoutingBatTerminal.prefab";
    private const string BossBasePrefabPath = "Assets/Prefabs/Boss_B.prefab";
    private const string StonePrefabPath = "Assets/Prefabs/EnemyBullet_Stone.prefab";

    private static readonly string[] RequiredGeneratedAssetPaths =
    {
        Stage03ScenePath,
        Stage03DefinitionPath,
        Stage03BinaryPath,
        BossCPrefabPath,
        BossEPrefabPath,
        FamiliarPrefabPath,
        "Assets/Dialogues/Stage03_A.asset",
        "Assets/Dialogues/Stage03_BossBefore.asset",
        "Assets/Dialogues/Stage03_BossAfter.asset"
    };

    private static readonly string[] ExpressionNames =
    {
        "neutral",
        "angry",
        "surprised",
        "smug",
        "smile",
        "defeated"
    };

    [InitializeOnLoadMethod]
    private static void ScheduleInitialBuild()
    {
        if (HasCompleteGeneratedContent()
            || SessionState.GetBool(AutoBuildSessionKey, false))
        {
            return;
        }

        EditorApplication.delayCall += TryBuildMissingContent;
    }

    private static void TryBuildMissingContent()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryBuildMissingContent;
            return;
        }

        if (HasCompleteGeneratedContent())
        {
            return;
        }

        SessionState.SetBool(AutoBuildSessionKey, true);
        try
        {
            Build();
            if (!HasCompleteGeneratedContent())
            {
                // 保存確認のキャンセルや部分生成時は、次のdomain reloadで再試行できるようにします。
                SessionState.SetBool(AutoBuildSessionKey, false);
            }
        }
        catch (Exception exception)
        {
            SessionState.SetBool(AutoBuildSessionKey, false);
            Debug.LogException(exception);
            Debug.LogError("Stage03の自動生成に失敗しました。素材を確認後、Tools/Build Stage03 Content を実行してください。");
        }
    }

    private static bool HasCompleteGeneratedContent()
    {
        foreach (string path in RequiredGeneratedAssetPaths)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
            {
                return false;
            }
        }

        bool hasEnabledBuildScene = false;
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && scene.path == Stage03ScenePath)
            {
                hasEnabledBuildScene = true;
                break;
            }
        }

        if (!hasEnabledBuildScene)
        {
            return false;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string stage02Path = Path.Combine(projectRoot, "Assets/Scenes/Stage02.unity");
        if (!File.Exists(stage02Path)
            || !File.ReadAllText(stage02Path).Contains("nextStageSceneName: Stage03"))
        {
            return false;
        }

        return true;
    }

    private readonly struct DialogueEntry
    {
        public readonly DialogueSpeakerSide Side;
        public readonly string Speaker;
        public readonly string Text;
        public readonly string Expression;

        public DialogueEntry(DialogueSpeakerSide side, string speaker, string text, string expression = null)
        {
            Side = side;
            Speaker = speaker;
            Text = text;
            Expression = expression;
        }
    }

    [MenuItem("Tools/Build Stage03 Content")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("未保存Sceneを保護するため、Stage03生成を中止しました。");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureGeneratedSpriteImports();

        Stage3BatFamiliar familiarPrefab = BuildFamiliarPrefab();
        BossA bossCPrefab = BuildBossPrefab(
            BossCPrefabPath,
            "Boss_C",
            "HIBIKI YAMASHI",
            "BossC",
            familiarPrefab,
            useBackFrames: true);
        BossA bossEPrefab = BuildBossPrefab(
            BossEPrefabPath,
            "Boss_E",
            "REKKA KUISHI",
            "BossE",
            null,
            useBackFrames: false);

        Dictionary<string, Sprite> bossCPortraits = LoadPortraits("BossC", "boss_c");
        Dictionary<string, Sprite> bossEPortraits = LoadPortraits("BossE", "boss_e");
        DialogueSequenceAsset midBossDialogue = BuildDialogueAsset(
            "Assets/Dialogues/Stage03_A.asset",
            bossEPortraits,
            new[]
            {
                new DialogueEntry(DialogueSpeakerSide.Right, "？？？", "……ここは五社堂への道ではない。なぜ私は境界洞にいる？", "surprised"),
                new DialogueEntry(DialogueSpeakerSide.Left, "主人公", "こっちが聞きたい。あんた、門番の仲間？"),
                new DialogueEntry(DialogueSpeakerSide.Right, "久石 烈華", "久石烈華。生前の縁で、今はなまはげ様に仕えている。", "neutral"),
                new DialogueEntry(DialogueSpeakerSide.Right, "久石 烈華", "ここに来た理由は私にも分からない。だが、道を荒らす者かどうかは確かめられる。", "smug"),
                new DialogueEntry(DialogueSpeakerSide.Left, "主人公", "また問答より先に弾幕ってわけね。"),
                new DialogueEntry(DialogueSpeakerSide.Right, "久石 烈華", "石段は一段足りずとも、弾幕は最後まで積み上げる！", "angry")
            });
        DialogueSequenceAsset bossBeforeDialogue = BuildDialogueAsset(
            "Assets/Dialogues/Stage03_BossBefore.asset",
            bossCPortraits,
            new[]
            {
                new DialogueEntry(DialogueSpeakerSide.Right, "？？？", "止まってください。これより先は哺乳類管理区域です。", "neutral"),
                new DialogueEntry(DialogueSpeakerSide.Left, "主人公", "鷹野碧から話は届いているはずだけど。"),
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "はい。あなたが境界を目指していることも、事情も聞いています。", "smile"),
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "ですが、素性不明者を照会だけで通すわけにはいきません。門番の職務ですから。", "smug"),
                new DialogueEntry(DialogueSpeakerSide.Left, "主人公", "真面目なのか融通が利かないのか……。"),
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "山紫響。探知記録と戦闘記録、両方を提出させてもらいます！", "angry")
            });
        DialogueSequenceAsset bossAfterDialogue = BuildDialogueAsset(
            "Assets/Dialogues/Stage03_BossAfter.asset",
            bossCPortraits,
            new[]
            {
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "照合完了……危険ですが、少なくとも侵入目的ではないようですね。", "defeated"),
                new DialogueEntry(DialogueSpeakerSide.Left, "主人公", "最初から碧の連絡を信じてくれれば早かったのに。"),
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "規則は規則です。それと、先ほどの軍鶏がここにいた記録はありません。", "surprised"),
                new DialogueEntry(DialogueSpeakerSide.Right, "山紫 響", "あの転移も含めて上へ報告します。あなたは通ってください。", "neutral")
            });

        StageDefinitionAsset stageAsset = BuildStageDefinition(
            bossEPortraits["neutral"],
            bossCPortraits["neutral"]);
        ExportStageBinary(stageAsset);
        ConfigurePreviousStageScene();
        BuildStage03Scene(
            stageAsset,
            bossCPrefab,
            bossEPrefab,
            midBossDialogue,
            bossBeforeDialogue,
            bossAfterDialogue,
            bossCPortraits["neutral"],
            bossEPortraits["neutral"]);
        ConfigureDebugScene(bossCPrefab, bossEPrefab);
        AddStage03ToBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.OpenScene(Stage03ScenePath, OpenSceneMode.Single);
        Debug.Log("Stage03 content build completed.");
    }

    private static void ConfigureGeneratedSpriteImports()
    {
        // フィールド上の見かけの高さを既存Boss（約1.1 world units）へ揃えます。
        ConfigureSpriteDirectory("Assets/Sprites/Field/BossC", 300f, FilterMode.Point);
        ConfigureSpriteDirectory("Assets/Sprites/Field/BossE", 225f, FilterMode.Point);
        ConfigureSpriteDirectory("Assets/Sprites/Dialog/BossC", 100f, FilterMode.Bilinear);
        ConfigureSpriteDirectory("Assets/Sprites/Dialog/BossE", 100f, FilterMode.Bilinear);
        ConfigureSpriteDirectory("Assets/Sprites/Field/BossC/Familiar", 512f, FilterMode.Bilinear);

        ConfigureTexture("Assets/Materials/Stage03_BGI.png", TextureImporterType.Default, 100f, FilterMode.Bilinear);
    }

    private static void ConfigureSpriteDirectory(string directory, float pixelsPerUnit, FilterMode filterMode)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Stage03 generated sprite directory is missing: {directory}");
        }

        foreach (string absolutePath in Directory.GetFiles(directory, "*.png", SearchOption.TopDirectoryOnly))
        {
            string assetPath = absolutePath.Replace('\\', '/');
            if (Path.IsPathRooted(assetPath))
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
                assetPath = assetPath.Substring(projectRoot.Length + 1);
            }

            ConfigureTexture(assetPath, TextureImporterType.Sprite, pixelsPerUnit, filterMode);
        }
    }

    private static void ConfigureTexture(
        string assetPath,
        TextureImporterType textureType,
        float pixelsPerUnit,
        FilterMode filterMode)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool changed = importer.textureType != textureType
            || importer.mipmapEnabled
            || importer.filterMode != filterMode
            || importer.textureCompression != TextureImporterCompression.Uncompressed;
        importer.textureType = textureType;
        importer.mipmapEnabled = false;
        importer.filterMode = filterMode;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        if (textureType == TextureImporterType.Sprite)
        {
            changed |= importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static Stage3BatFamiliar BuildFamiliarPrefab()
    {
        Sprite familiarSprite = LoadRequired<Sprite>(
            "Assets/Sprites/Field/BossC/Familiar/BossC_Tukaima_0.png");
        GameObject root = new GameObject("BossC_ScoutingBatTerminal");
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = familiarSprite;
        renderer.sortingOrder = 8;
        Stage3BatFamiliar familiar = root.AddComponent<Stage3BatFamiliar>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FamiliarPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab.GetComponent<Stage3BatFamiliar>();
    }

    private static BossA BuildBossPrefab(
        string destinationPath,
        string objectName,
        string bossName,
        string spriteFolder,
        Stage3BatFamiliar familiarPrefab,
        bool useBackFrames)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossBasePrefabPath);
        try
        {
            root.name = objectName;
            BossA boss = root.GetComponent<BossA>();
            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            DirectionalSpriteAnimator animator = root.GetComponent<DirectionalSpriteAnimator>();
            if (boss == null || renderer == null || animator == null)
            {
                throw new InvalidOperationException($"{BossBasePrefabPath} does not have the expected Boss components.");
            }

            string prefix = spriteFolder == "BossC" ? "boss_c" : "boss_e";
            Sprite[] front = LoadFrameSet(spriteFolder, $"{prefix}_front", 4);
            Sprite[] left = LoadFrameSet(spriteFolder, $"{prefix}_side_left", 4);
            Sprite[] back = useBackFrames
                ? LoadFrameSet(spriteFolder, $"{prefix}_back", 4)
                : front;
            renderer.sprite = front[0];

            SerializedObject bossObject = new SerializedObject(boss);
            bossObject.FindProperty("bossName").stringValue = bossName;
            bossObject.FindProperty("stoneBulletPrefab").objectReferenceValue =
                LoadRequired<GameObject>(StonePrefabPath).GetComponent<EnemyBullet>();
            bossObject.FindProperty("scoutingFamiliarPrefab").objectReferenceValue = familiarPrefab;
            bossObject.FindProperty("scoutingFamiliarCount").intValue = 4;
            bossObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject animatorObject = new SerializedObject(animator);
            animatorObject.FindProperty("targetRenderer").objectReferenceValue = renderer;
            animatorObject.FindProperty("animationSet").objectReferenceValue = null;
            animatorObject.FindProperty("framesPerSecond").floatValue = 6f;
            animatorObject.FindProperty("animateWhenIdle").boolValue = true;
            animatorObject.FindProperty("flipLeftFrames").boolValue = false;
            animatorObject.FindProperty("flipRightFrames").boolValue = true;
            SetSpriteArray(animatorObject.FindProperty("frontFrames"), front);
            SetSpriteArray(animatorObject.FindProperty("backFrames"), back);
            SetSpriteArray(animatorObject.FindProperty("leftFrames"), left);
            SetSpriteArray(animatorObject.FindProperty("rightFrames"), left);
            animatorObject.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, destinationPath);
            return prefab.GetComponent<BossA>();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Sprite[] LoadFrameSet(string folder, string prefix, int count)
    {
        Sprite[] frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = LoadRequired<Sprite>($"Assets/Sprites/Field/{folder}/{prefix}_{i}.png");
        }

        return frames;
    }

    private static Dictionary<string, Sprite> LoadPortraits(string folder, string prefix)
    {
        Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();
        foreach (string expression in ExpressionNames)
        {
            portraits[expression] = LoadRequired<Sprite>(
                $"Assets/Sprites/Dialog/{folder}/{prefix}_dialog_{expression}.png");
        }

        return portraits;
    }

    private static DialogueSequenceAsset BuildDialogueAsset(
        string path,
        Dictionary<string, Sprite> portraits,
        DialogueEntry[] entries)
    {
        DialogueSequenceAsset asset = AssetDatabase.LoadAssetAtPath<DialogueSequenceAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<DialogueSequenceAsset>();
            AssetDatabase.CreateAsset(asset, path);
        }

        SerializedObject serializedAsset = new SerializedObject(asset);
        serializedAsset.FindProperty("leftPortrait").objectReferenceValue = null;
        serializedAsset.FindProperty("rightPortrait").objectReferenceValue = portraits["neutral"];
        SerializedProperty lines = serializedAsset.FindProperty("lines");
        lines.arraySize = entries.Length;
        for (int i = 0; i < entries.Length; i++)
        {
            DialogueEntry entry = entries[i];
            SerializedProperty line = lines.GetArrayElementAtIndex(i);
            line.FindPropertyRelative("speakerSide").enumValueIndex = (int)entry.Side;
            line.FindPropertyRelative("speakerName").stringValue = entry.Speaker;
            line.FindPropertyRelative("text").stringValue = entry.Text;
            line.FindPropertyRelative("leftPortraitOverride").objectReferenceValue = null;
            line.FindPropertyRelative("rightPortraitOverride").objectReferenceValue =
                entry.Side == DialogueSpeakerSide.Right && !string.IsNullOrEmpty(entry.Expression)
                    ? portraits[entry.Expression]
                    : null;
        }

        serializedAsset.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static StageDefinitionAsset BuildStageDefinition(Sprite bossECutIn, Sprite bossCCutIn)
    {
        StageDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<StageDefinitionAsset>(Stage03DefinitionPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<StageDefinitionAsset>();
            AssetDatabase.CreateAsset(asset, Stage03DefinitionPath);
        }

        StageDefinition stage = new StageDefinition
        {
            stageNumber = 3,
            totalWaveCount = 7,
            midBoss = new MidBossDefinition
            {
                enabled = true,
                appearWave = 3,
                bossId = 5,
                hp = 420,
                bulletPatterns = new List<MidBossBulletPatternDefinition>
                {
                    Pattern(13, 1, 100, 2),
                    Spell(14, 1, 30, 2, "詰石「パイルドストーン」", 72f, 220000, bossECutIn)
                }
            },
            boss = new BossDefinition
            {
                enabled = true,
                appearWave = 0,
                bossId = 3,
                hp = 560,
                hpGaugeCount = 4,
                bulletPatterns = new List<MidBossBulletPatternDefinition>
                {
                    Pattern(15, 1, 100, 3),
                    Spell(16, 1, 30, 2, "探知「聴音発信型レーダー MK-1」", 76f, 240000, bossCCutIn),
                    Pattern(17, 2, 100, 3),
                    Spell(18, 2, 30, 2, "探知「八一式 電信探信儀」", 78f, 280000, bossCCutIn),
                    Pattern(19, 3, 100, 3),
                    Spell(20, 3, 30, 2, "化学「復活液の即席レシピ」", 82f, 320000, bossCCutIn),
                    Spell(21, 4, 100, 2, "畏怖「病原菌の運び」", 88f, 380000, bossCCutIn, true, 13f)
                }
            },
            waves = BuildRoadWaves()
        };

        asset.SetData(stage);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static MidBossBulletPatternDefinition Pattern(int id, ushort gauge, int threshold, ushort move)
    {
        return new MidBossBulletPatternDefinition
        {
            bulletPatternId = id,
            hpGaugeNumber = gauge,
            hpPercentThreshold = threshold,
            movePatternId = move,
            isSpellCard = false,
            spellTimeLimitSeconds = 99f,
            spellBonusScore = 0,
            spellTimeoutHpPercent = 0,
            overrideBulletLifetime = false,
            bulletLifetimeSeconds = 8f,
            spellCutInFrames = 45,
            spellCutInAlpha = 0.72f,
            spellCutInSortingOrder = 1700
        };
    }

    private static MidBossBulletPatternDefinition Spell(
        int id,
        ushort gauge,
        int threshold,
        ushort move,
        string name,
        float timeLimit,
        int bonus,
        Sprite cutIn,
        bool overrideBulletLifetime = false,
        float bulletLifetimeSeconds = 8f)
    {
        MidBossBulletPatternDefinition pattern = Pattern(id, gauge, threshold, move);
        pattern.isSpellCard = true;
        pattern.spellCardName = name;
        pattern.spellTimeLimitSeconds = timeLimit;
        pattern.spellBonusScore = bonus;
        pattern.spellCutInSprite = cutIn;
        pattern.overrideBulletLifetime = overrideBulletLifetime;
        pattern.bulletLifetimeSeconds = Mathf.Max(0.1f, bulletLifetimeSeconds);
        return pattern;
    }

    private static List<StageWaveDefinition> BuildRoadWaves()
    {
        return new List<StageWaveDefinition>
        {
            // 低速の自機狙い／多way。紫の小弾に統一し、弾速と密度を最初に学習させます。
            Wave(1,
                Enemy(1, 60, -1f, 5.2f, StageEnemyMoveDirection.DownStop, 1060, 12),
                Enemy(2, 18, 1f, 5.2f, StageEnemyMoveDirection.DownStop, 1060, 13),
                Enemy(3, 300, -2.6f, 5.1f, StageEnemyMoveDirection.DownMiddleLeft, 1060, 14),
                Enemy(1, 18, 2.6f, 5.1f, StageEnemyMoveDirection.DownMiddleRight, 1060, 13),
                Enemy(2, 300, -1.2f, 5f, StageEnemyMoveDirection.Down, 1060, 14),
                Enemy(3, 18, 1.2f, 5f, StageEnemyMoveDirection.Down, 1060, 13),
                Enemy(6, 0, -0.8f, 5.2f, StageEnemyMoveDirection.Down, 1060, 0),
                Enemy(6, 20, 0.8f, 5.2f, StageEnemyMoveDirection.Down, 1060, 0)),
            // 低速の放射／外し狙い。同じ紫系の小弾で形状の変化に集中させます。
            Wave(2,
                Enemy(2, 600, -3.7f, 5.1f, StageEnemyMoveDirection.DownMiddleRight, 1092, 15),
                Enemy(2, 0, 3.7f, 5.1f, StageEnemyMoveDirection.DownMiddleLeft, 1092, 16),
                Enemy(1, 300, -4f, 4.3f, StageEnemyMoveDirection.Parallel, 1092, 17),
                Enemy(3, 22, -3.5f, 4.9f, StageEnemyMoveDirection.DownRight, 1092, 18),
                Enemy(3, 0, 3.5f, 4.9f, StageEnemyMoveDirection.DownLeft, 1092, 17),
                Enemy(1, 300, -2.2f, -4.7f, StageEnemyMoveDirection.UpRight, 1092, 18),
                Enemy(2, 0, 2.2f, -4.7f, StageEnemyMoveDirection.UpLeft, 1092, 16),
                Enemy(3, 300, 0f, 5.2f, StageEnemyMoveDirection.Down, 1092, 15),
                Enemy(1, 24, -3.6f, 5f, StageEnemyMoveDirection.DownMiddleRight, 1092, 15),
                Enemy(4, 0, 3.6f, 5f, StageEnemyMoveDirection.DownMiddleLeft, 1092, 0)),
            Wave(3),
            // 遅延発射を含む低速弾Wave。赤の小弾と左右対称の手順に統一します。
            Wave(4,
                Enemy(1, 600, -3.8f, 5.2f, StageEnemyMoveDirection.DownMiddleRight, 1100, 19),
                Enemy(1, 0, 3.8f, 5.2f, StageEnemyMoveDirection.DownMiddleLeft, 1100, 20),
                Enemy(2, 300, -2.7f, 5f, StageEnemyMoveDirection.DownMiddleRight, 1100, 21),
                Enemy(2, 0, 2.7f, 5f, StageEnemyMoveDirection.DownMiddleLeft, 1100, 22),
                Enemy(3, 300, -4f, 4.4f, StageEnemyMoveDirection.Parallel, 1100, 19),
                Enemy(3, 0, 4f, 3.8f, StageEnemyMoveDirection.Parallel, 1100, 20),
                Enemy(1, 300, -1.4f, -4.7f, StageEnemyMoveDirection.UpRight, 1100, 21),
                Enemy(2, 0, 1.4f, -4.7f, StageEnemyMoveDirection.UpLeft, 1100, 22),
                Enemy(3, 300, -3.4f, 5.1f, StageEnemyMoveDirection.DownMiddleRight, 1100, 19),
                Enemy(5, 0, 3.4f, 5.1f, StageEnemyMoveDirection.DownMiddleLeft, 1100, 0)),
            // 高速弾をこのWaveだけに集約。赤小弾の9/10way放射を交互に覚える構成です。
            Wave(5,
                Enemy(1, 540, -3.8f, 5.2f, StageEnemyMoveDirection.DownMiddleRight, 1136, 4),
                Enemy(1, 0, 3.8f, 5.2f, StageEnemyMoveDirection.DownMiddleLeft, 1136, 5),
                Enemy(2, 300, -3.2f, -4.6f, StageEnemyMoveDirection.UpRight, 1136, 4),
                Enemy(2, 0, 3.2f, -4.6f, StageEnemyMoveDirection.UpLeft, 1136, 5),
                Enemy(3, 300, -3.4f, 4.9f, StageEnemyMoveDirection.DownMiddleRight, 1136, 4),
                Enemy(3, 0, 3.4f, 4.9f, StageEnemyMoveDirection.DownMiddleLeft, 1136, 5),
                Enemy(1, 300, -2.2f, 5f, StageEnemyMoveDirection.Down, 1136, 4),
                Enemy(2, 0, 2.2f, 5f, StageEnemyMoveDirection.Down, 1136, 5),
                Enemy(3, 300, -4f, 4.1f, StageEnemyMoveDirection.Parallel, 1136, 4),
                Enemy(1, 0, 4f, 3.7f, StageEnemyMoveDirection.Parallel, 1136, 5),
                Enemy(2, 300, 0f, -4.7f, StageEnemyMoveDirection.Up, 1136, 4),
                Enemy(6, 36, 0f, 5.2f, StageEnemyMoveDirection.Down, 1136, 0)),
            // 少し大きなReal中弾の低速Wave。色と手順を2種類に限定します。
            Wave(6,
                Enemy(1, 540, -3.7f, 5.1f, StageEnemyMoveDirection.DownMiddleRight, 1209, 21),
                Enemy(1, 0, 3.7f, 5.1f, StageEnemyMoveDirection.DownMiddleLeft, 1197, 22),
                Enemy(2, 300, -3.2f, -4.6f, StageEnemyMoveDirection.UpRight, 1209, 19),
                Enemy(2, 0, 3.2f, -4.6f, StageEnemyMoveDirection.UpLeft, 1197, 20),
                Enemy(3, 300, -3.4f, 4.8f, StageEnemyMoveDirection.DownMiddleRight, 1209, 21),
                Enemy(3, 0, 3.4f, 4.8f, StageEnemyMoveDirection.DownMiddleLeft, 1197, 22),
                Enemy(1, 300, -2.1f, -4.7f, StageEnemyMoveDirection.UpRight, 1209, 19),
                Enemy(2, 0, 2.1f, -4.7f, StageEnemyMoveDirection.UpLeft, 1197, 20),
                Enemy(3, 600, -3.6f, 5.2f, StageEnemyMoveDirection.Parallel, 1209, 21),
                Enemy(1, 0, 3.6f, 4.4f, StageEnemyMoveDirection.Parallel, 1197, 22),
                Enemy(2, 300, 0f, 5.2f, StageEnemyMoveDirection.Down, 1209, 19),
                Enemy(4, 300, 0f, -4.7f, StageEnemyMoveDirection.Up, 1197, 0)),
            // レーザー専用Wave。EnemyCだけが低速3wayを撃ち、他は無弾の護衛として動きます。
            Wave(7,
                Enemy(1, 540, -4f, 4.8f, StageEnemyMoveDirection.Parallel, 0, 0),
                Enemy(2, 32, -3.3f, -4.6f, StageEnemyMoveDirection.UpRight, 0, 0),
                Enemy(3, 0, 3.3f, -4.6f, StageEnemyMoveDirection.UpLeft, 0, 23),
                Enemy(1, 38, -3.6f, 5.1f, StageEnemyMoveDirection.DownRight, 0, 0),
                Enemy(2, 0, 3.6f, 5.1f, StageEnemyMoveDirection.DownLeft, 0, 0),
                Enemy(3, 300, 0f, 5.2f, StageEnemyMoveDirection.Down, 0, 23),
                Enemy(1, 36, 0f, -4.7f, StageEnemyMoveDirection.Up, 0, 0),
                Enemy(2, 32, -3.8f, 5f, StageEnemyMoveDirection.DownMiddleRight, 0, 0),
                Enemy(3, 0, 3.8f, 5f, StageEnemyMoveDirection.DownMiddleLeft, 0, 23),
                Enemy(1, 38, -3.5f, 4.7f, StageEnemyMoveDirection.DownRight, 0, 0),
                Enemy(2, 0, 3.5f, 4.7f, StageEnemyMoveDirection.DownLeft, 0, 0),
                Enemy(3, 300, -4f, 3.9f, StageEnemyMoveDirection.Parallel, 0, 23),
                Enemy(1, 30, -2.5f, -4.6f, StageEnemyMoveDirection.UpRight, 0, 0),
                Enemy(5, 0, 2.5f, -4.6f, StageEnemyMoveDirection.UpLeft, 1164, 0))
        };
    }

    private static StageWaveDefinition Wave(ushort number, params StageEnemyDefinition[] enemies)
    {
        return new StageWaveDefinition
        {
            waveNumber = number,
            enemies = new List<StageEnemyDefinition>(enemies ?? Array.Empty<StageEnemyDefinition>())
        };
    }

    private static StageEnemyDefinition Enemy(
        ushort id,
        long delayFrames,
        float x,
        float y,
        StageEnemyMoveDirection direction,
        ushort bulletId,
        ushort methodId)
    {
        return new StageEnemyDefinition
        {
            enemyId = id,
            spawnIntervalFrames = delayFrames,
            spawnX = x,
            spawnY = y,
            moveDirection = direction,
            bulletPrefabId = bulletId,
            normalBulletMethodId = methodId
        };
    }

    private static void ExportStageBinary(StageDefinitionAsset asset)
    {
        byte[] bytes = StageBinaryCodec.Write(asset.Data);
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        File.WriteAllBytes(Path.Combine(projectRoot, Stage03BinaryPath), bytes);
        AssetDatabase.ImportAsset(Stage03BinaryPath, ImportAssetOptions.ForceSynchronousImport);
    }

    private static void ConfigurePreviousStageScene()
    {
        const string stage02ScenePath = "Assets/Scenes/Stage02.unity";
        Scene scene = EditorSceneManager.OpenScene(stage02ScenePath, OpenSceneMode.Single);
        GameManager gameManager = FindInScene<GameManager>(scene);
        SerializedObject managerObject = new SerializedObject(gameManager);
        managerObject.FindProperty("nextStageSceneName").stringValue = "Stage03";
        managerObject.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, stage02ScenePath);
    }

    private static void BuildStage03Scene(
        StageDefinitionAsset stageAsset,
        BossA bossCPrefab,
        BossA bossEPrefab,
        DialogueSequenceAsset midBossDialogue,
        DialogueSequenceAsset bossBeforeDialogue,
        DialogueSequenceAsset bossAfterDialogue,
        Sprite bossCPortrait,
        Sprite bossEPortrait)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Stage03ScenePath) == null
            && !AssetDatabase.CopyAsset("Assets/Scenes/Stage02.unity", Stage03ScenePath))
        {
            throw new InvalidOperationException("Could not create Stage03 scene from the current Stage02 scene.");
        }

        Scene scene = EditorSceneManager.OpenScene(Stage03ScenePath, OpenSceneMode.Single);
        GameManager gameManager = FindInScene<GameManager>(scene);
        AudioManager audioManager = FindInScene<AudioManager>(scene);
        StageBackgroundScroller background = FindInScene<StageBackgroundScroller>(scene);
        Texture2D fallbackBackground = LoadRequired<Texture2D>("Assets/Materials/Stage03_BGI.png");
        AudioClip normalBgm = LoadRequired<AudioClip>("Assets/Audio/魔樹海の調べ.mp3");
        AudioClip bossBgm = LoadRequired<AudioClip>("Assets/Audio/黒翼の山門.mp3");
        AudioClip frontSparkChargeSe = LoadRequired<AudioClip>("Assets/Audio/se_boss_c_spark_charge.wav");
        AudioClip frontSparkFireSe = LoadRequired<AudioClip>("Assets/Audio/se_boss_c_spark_fire.wav");

        SerializedObject managerObject = new SerializedObject(gameManager);
        managerObject.FindProperty("bossCPrefab").objectReferenceValue = bossCPrefab;
        managerObject.FindProperty("bossEPrefab").objectReferenceValue = bossEPrefab;
        managerObject.FindProperty("bossADialoguePortrait").objectReferenceValue = bossEPortrait;
        managerObject.FindProperty("finalBossDialoguePortrait").objectReferenceValue = bossCPortrait;
        managerObject.FindProperty("bossAIntroDialogueAsset").objectReferenceValue = midBossDialogue;
        managerObject.FindProperty("bossAFinalIntroDialogueAsset").objectReferenceValue = bossBeforeDialogue;
        managerObject.FindProperty("bossADefeatDialogueAsset").objectReferenceValue = bossAfterDialogue;
        managerObject.FindProperty("stageFileName").stringValue = "Stage03.bytes";
        managerObject.FindProperty("fallbackStageDefinition").objectReferenceValue = stageAsset;
        managerObject.FindProperty("stage03BackgroundTexture").objectReferenceValue = fallbackBackground;
        managerObject.FindProperty("stage03NormalBgm").objectReferenceValue = normalBgm;
        managerObject.FindProperty("stage03BossBgm").objectReferenceValue = bossBgm;
        managerObject.FindProperty("nextStageSceneName").stringValue = string.Empty;
        managerObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject audioObject = new SerializedObject(audioManager);
        audioObject.FindProperty("stageBgm").objectReferenceValue = normalBgm;
        audioObject.FindProperty("bossBgm").objectReferenceValue = bossBgm;
        audioObject.FindProperty("bossCFrontSparkChargeSe").objectReferenceValue = frontSparkChargeSe;
        audioObject.FindProperty("bossCFrontSparkFireSe").objectReferenceValue = frontSparkFireSe;
        audioObject.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject backgroundObject = new SerializedObject(background);
        backgroundObject.FindProperty("backgroundTexture").objectReferenceValue = fallbackBackground;
        backgroundObject.FindProperty("roadBrightnessMultiplier").floatValue = 0.82f;
        backgroundObject.FindProperty("bossBrightnessMultiplier").floatValue = 0.82f;
        backgroundObject.FindProperty("spellCardBrightnessMultiplier").floatValue = 0.9f;
        backgroundObject.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, Stage03ScenePath);
    }

    private static void ConfigureDebugScene(BossA bossCPrefab, BossA bossEPrefab)
    {
        const string debugScenePath = "Assets/Scenes/DebugScene.unity";
        Scene scene = EditorSceneManager.OpenScene(debugScenePath, OpenSceneMode.Single);
        GameManager gameManager = FindInScene<GameManager>(scene);
        SerializedObject managerObject = new SerializedObject(gameManager);
        managerObject.FindProperty("bossCPrefab").objectReferenceValue = bossCPrefab;
        managerObject.FindProperty("bossEPrefab").objectReferenceValue = bossEPrefab;
        managerObject.FindProperty("stage03BackgroundTexture").objectReferenceValue =
            LoadRequired<Texture2D>("Assets/Materials/Stage03_BGI.png");
        managerObject.FindProperty("stage03NormalBgm").objectReferenceValue =
            LoadRequired<AudioClip>("Assets/Audio/魔樹海の調べ.mp3");
        managerObject.FindProperty("stage03BossBgm").objectReferenceValue =
            LoadRequired<AudioClip>("Assets/Audio/黒翼の山門.mp3");
        managerObject.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, debugScenePath);
    }

    private static void AddStage03ToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int existingIndex = scenes.FindIndex(entry => entry.path == Stage03ScenePath);
        if (existingIndex >= 0)
        {
            scenes[existingIndex] = new EditorBuildSettingsScene(Stage03ScenePath, true);
        }
        else
        {
            scenes.Add(new EditorBuildSettingsScene(Stage03ScenePath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
            {
                return component;
            }
        }

        throw new InvalidOperationException($"{typeof(T).Name} was not found in {scene.path}.");
    }

    private static void SetSpriteArray(SerializedProperty property, Sprite[] sprites)
    {
        property.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static T LoadRequired<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new FileNotFoundException($"Required Stage03 asset was not found: {path}");
        }

        return asset;
    }
}
#endif
