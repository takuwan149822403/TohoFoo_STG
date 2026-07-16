#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class StageDebugPreviewWindow : EditorWindow
{
    private const string DebugScenePath = "Assets/Scenes/DebugScene.unity";
    private StageDefinitionAsset stageAsset;
    private SerializedObject serializedStageAsset;
    private StageDebugRunTarget runTarget = StageDebugRunTarget.BossOnly;
    private ushort waveNumber = 1;
    private bool loopPreview;
    private Vector2 scrollPosition;

    [MenuItem("Tools/Stage Debug Preview")]
    public static void Open()
    {
        GetWindow<StageDebugPreviewWindow>("Stage Debug");
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        stageAsset = (StageDefinitionAsset)EditorGUILayout.ObjectField("Stage Asset", stageAsset, typeof(StageDefinitionAsset), false);
        runTarget = (StageDebugRunTarget)EditorGUILayout.EnumPopup("Run Target", runTarget);
        waveNumber = (ushort)Mathf.Max(1, EditorGUILayout.IntField("Wave Number", waveNumber));
        loopPreview = EditorGUILayout.Toggle("Loop Preview", loopPreview);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Use Stage01 Asset"))
        {
            stageAsset = AssetDatabase.LoadAssetAtPath<StageDefinitionAsset>("Assets/StageDefinitions/StageDefinition01.asset");
            serializedStageAsset = null;
        }

        if (GUILayout.Button("Use Stage02 Asset"))
        {
            stageAsset = AssetDatabase.LoadAssetAtPath<StageDefinitionAsset>("Assets/StageDefinitions/StageDefinition02.asset");
            serializedStageAsset = null;
        }

        using (new EditorGUI.DisabledScope(stageAsset == null))
        {
            if (GUILayout.Button("Save Asset + .bytes"))
            {
                SaveAcceptedSettings();
            }
        }

        EditorGUILayout.EndHorizontal();

        using (new EditorGUI.DisabledScope(stageAsset == null))
        {
            if (GUILayout.Button("Open DebugScene And Apply"))
            {
                OpenDebugSceneAndApply();
            }

            if (GUILayout.Button("Play Debug Preview"))
            {
                OpenDebugSceneAndApply();
                EditorApplication.isPlaying = true;
            }
        }

        DrawStageAssetEditor();
    }

    private void DrawStageAssetEditor()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Stage Definition", EditorStyles.boldLabel);

        if (stageAsset == null)
        {
            EditorGUILayout.HelpBox("StageDefinitionAssetを選択すると、Wave配置や弾幕IDをここで編集できます。", MessageType.Info);
            return;
        }

        if (serializedStageAsset == null || serializedStageAsset.targetObject != stageAsset)
        {
            serializedStageAsset = new SerializedObject(stageAsset);
        }

        serializedStageAsset.Update();
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        EditorGUILayout.PropertyField(serializedStageAsset.FindProperty("data"), true);
        EditorGUILayout.EndScrollView();

        if (serializedStageAsset.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(stageAsset);
        }
    }

    private void OpenDebugSceneAndApply()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(DebugScenePath);
            ApplyToSceneGameManager();
        }
    }

    private void ApplyToSceneGameManager()
    {
        GameManager gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            EditorUtility.DisplayDialog("Apply Failed", "DebugScene内にGameManagerが見つかりません。", "OK");
            return;
        }

        Undo.RecordObject(gameManager, "Apply Stage Debug Preview");
        gameManager.ConfigureDebugPreview(stageAsset, runTarget, waveNumber, loopPreview);
        EditorUtility.SetDirty(gameManager);

        DebugStagePreviewController controller = FindAnyObjectByType<DebugStagePreviewController>();
        if (controller == null)
        {
            GameObject debugObject = new GameObject("DebugStagePreview");
            controller = debugObject.AddComponent<DebugStagePreviewController>();
            Undo.RegisterCreatedObjectUndo(debugObject, "Create Stage Debug Preview");
        }

        SerializedObject serializedController = new SerializedObject(controller);
        serializedController.FindProperty("gameManager").objectReferenceValue = gameManager;
        serializedController.FindProperty("stageDefinition").objectReferenceValue = stageAsset;
        serializedController.ApplyModifiedProperties();
        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(gameManager.gameObject.scene);
    }

    private void SaveAcceptedSettings()
    {
        if (stageAsset == null)
        {
            return;
        }

        EditorUtility.SetDirty(stageAsset);
        AssetDatabase.SaveAssets();

        string directory = Application.streamingAssetsPath;
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string exportFileName = $"Stage{Mathf.Max(1, stageAsset.Data.stageNumber):00}.bytes";
        string path = Path.Combine(directory, exportFileName);
        File.WriteAllBytes(path, StageBinaryCodec.Write(stageAsset.Data));
        AssetDatabase.Refresh();
    }
}
#endif
