#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class AnimationManagerWindow : EditorWindow
{
    private const string DefaultAnimationSetDirectory = "Assets/Animations";

    private GameObject targetObject;
    private DirectionalSpriteAnimator animator;
    private DirectionalSpriteAnimationSet animationSet;
    private SerializedObject serializedAnimator;
    private SerializedObject serializedAnimationSet;
    private Vector2 scrollPosition;
    private bool showAnimatorFallbackFields;

    [MenuItem("Tools/Animation Manager")]
    public static void Open()
    {
        AnimationManagerWindow window = GetWindow<AnimationManagerWindow>("Animation Manager");
        window.SelectFromCurrentSelection();
    }

    private void OnEnable()
    {
        SelectFromCurrentSelection();
    }

    private void OnSelectionChange()
    {
        SelectFromCurrentSelection();
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();
        targetObject = (GameObject)EditorGUILayout.ObjectField("Target Object", targetObject, typeof(GameObject), true);
        if (EditorGUI.EndChangeCheck())
        {
            SetAnimator(targetObject != null ? targetObject.GetComponentInChildren<DirectionalSpriteAnimator>() : null);
        }

        EditorGUI.BeginChangeCheck();
        animator = (DirectionalSpriteAnimator)EditorGUILayout.ObjectField("Animator", animator, typeof(DirectionalSpriteAnimator), true);
        if (EditorGUI.EndChangeCheck())
        {
            targetObject = animator != null ? animator.gameObject : targetObject;
            RefreshSerializedObjects();
        }

        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Use Selection"))
        {
            SelectFromCurrentSelection();
        }

        using (new EditorGUI.DisabledScope(animator == null))
        {
            if (GUILayout.Button("Create Set"))
            {
                EditorApplication.delayCall += CreateAnimationSet;
            }
        }

        using (new EditorGUI.DisabledScope(animator == null || animationSet == null))
        {
            if (GUILayout.Button("Assign Set"))
            {
                AssignAnimationSet();
            }
        }

        using (new EditorGUI.DisabledScope(animator == null || animationSet == null))
        {
            if (GUILayout.Button("Copy Animator To Set"))
            {
                CopyAnimatorSettingsToSet();
            }
        }

        EditorGUILayout.EndHorizontal();

        if (animator == null)
        {
            EditorGUILayout.HelpBox("DirectionalSpriteAnimatorが付いたGameObjectまたはPrefabを選択してください。", MessageType.Info);
            return;
        }

        if (serializedAnimator == null || serializedAnimator.targetObject != animator)
        {
            RefreshSerializedObjects();
        }

        serializedAnimator.Update();
        SerializedProperty animationSetProperty = serializedAnimator.FindProperty("animationSet");

        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(serializedAnimator.FindProperty("targetRenderer"));
        EditorGUILayout.PropertyField(animationSetProperty);
        if (EditorGUI.EndChangeCheck())
        {
            serializedAnimator.ApplyModifiedProperties();
            animationSet = animationSetProperty.objectReferenceValue as DirectionalSpriteAnimationSet;
            serializedAnimationSet = null;
            EditorUtility.SetDirty(animator);
        }

        animationSet = (DirectionalSpriteAnimationSet)EditorGUILayout.ObjectField("Set Asset", animationSet, typeof(DirectionalSpriteAnimationSet), false);

        if (animationSet != animationSetProperty.objectReferenceValue)
        {
            serializedAnimator.Update();
            animationSetProperty.objectReferenceValue = animationSet;
            serializedAnimator.ApplyModifiedProperties();
            EditorUtility.SetDirty(animator);
            serializedAnimationSet = null;
        }

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        DrawAnimationSetEditor();
        DrawAnimatorFallbackEditor();
        EditorGUILayout.EndScrollView();
    }

    private void DrawAnimationSetEditor()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Animation Set", EditorStyles.boldLabel);

        if (animationSet == null)
        {
            EditorGUILayout.HelpBox("Create Setで新規作成するか、既存のDirectionalSpriteAnimationSetを割り当ててください。未割り当ての場合はAnimator内の従来設定が使われます。", MessageType.Info);
            return;
        }

        if (serializedAnimationSet == null || serializedAnimationSet.targetObject != animationSet)
        {
            serializedAnimationSet = new SerializedObject(animationSet);
        }

        serializedAnimationSet.Update();
        DrawAnimationProperties(serializedAnimationSet);
        if (serializedAnimationSet.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(animationSet);
        }
    }

    private void DrawAnimatorFallbackEditor()
    {
        EditorGUILayout.Space();
        showAnimatorFallbackFields = EditorGUILayout.Foldout(showAnimatorFallbackFields, "Animator Fallback Settings", true);
        if (!showAnimatorFallbackFields)
        {
            return;
        }

        EditorGUILayout.HelpBox("Animation Setが未割り当てのときだけ使用される従来設定です。既存Prefabとの互換用に残しています。", MessageType.None);

        serializedAnimator.Update();
        DrawAnimationProperties(serializedAnimator);
        if (serializedAnimator.ApplyModifiedProperties())
        {
            EditorUtility.SetDirty(animator);
        }
    }

    private void DrawAnimationProperties(SerializedObject serializedObject)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty("framesPerSecond"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("animateWhenIdle"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("flipLeftFrames"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("flipRightFrames"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("frontFrames"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("backFrames"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("leftFrames"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rightFrames"), true);
    }

    private void SelectFromCurrentSelection()
    {
        GameObject selectedObject = Selection.activeGameObject;
        if (selectedObject == null)
        {
            return;
        }

        targetObject = selectedObject;
        SetAnimator(selectedObject.GetComponentInChildren<DirectionalSpriteAnimator>());
    }

    private void SetAnimator(DirectionalSpriteAnimator nextAnimator)
    {
        animator = nextAnimator;
        RefreshSerializedObjects();
    }

    private void RefreshSerializedObjects()
    {
        serializedAnimator = animator != null ? new SerializedObject(animator) : null;

        if (serializedAnimator != null)
        {
            animationSet = serializedAnimator.FindProperty("animationSet").objectReferenceValue as DirectionalSpriteAnimationSet;
        }

        serializedAnimationSet = animationSet != null ? new SerializedObject(animationSet) : null;
    }

    private void CreateAnimationSet()
    {
        EnsureDefaultDirectory();

        string defaultName = animator != null ? animator.gameObject.name + "_AnimationSet" : "DirectionalSpriteAnimationSet";
        string path = EditorUtility.SaveFilePanelInProject(
            "Create Directional Sprite Animation Set",
            defaultName,
            "asset",
            "DirectionalSpriteAnimationSetの保存先を選択してください。",
            DefaultAnimationSetDirectory);

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        DirectionalSpriteAnimationSet asset = CreateInstance<DirectionalSpriteAnimationSet>();
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        animationSet = asset;
        serializedAnimationSet = null;
        AssignAnimationSet();
        CopyAnimatorSettingsToSet();
    }

    private void AssignAnimationSet()
    {
        if (animator == null || animationSet == null)
        {
            return;
        }

        Undo.RecordObject(animator, "Assign Animation Set");
        SerializedObject serializedObject = new SerializedObject(animator);
        serializedObject.FindProperty("animationSet").objectReferenceValue = animationSet;
        serializedObject.ApplyModifiedProperties();
        serializedAnimator = serializedObject;
        EditorUtility.SetDirty(animator);
    }

    private void CopyAnimatorSettingsToSet()
    {
        if (animator == null || animationSet == null)
        {
            return;
        }

        Undo.RecordObject(animationSet, "Copy Animator Animation Settings");

        SerializedObject source = new SerializedObject(animator);
        SerializedObject destination = new SerializedObject(animationSet);
        CopyProperty(source, destination, "framesPerSecond");
        CopyProperty(source, destination, "animateWhenIdle");
        CopyProperty(source, destination, "flipLeftFrames");
        CopyProperty(source, destination, "flipRightFrames");
        CopyArrayProperty(source, destination, "frontFrames");
        CopyArrayProperty(source, destination, "backFrames");
        CopyArrayProperty(source, destination, "leftFrames");
        CopyArrayProperty(source, destination, "rightFrames");
        destination.ApplyModifiedProperties();
        EditorUtility.SetDirty(animationSet);
        serializedAnimationSet = destination;
    }

    private void CopyProperty(SerializedObject source, SerializedObject destination, string propertyName)
    {
        SerializedProperty sourceProperty = source.FindProperty(propertyName);
        SerializedProperty destinationProperty = destination.FindProperty(propertyName);

        switch (sourceProperty.propertyType)
        {
            case SerializedPropertyType.Boolean:
                destinationProperty.boolValue = sourceProperty.boolValue;
                break;
            case SerializedPropertyType.Float:
                destinationProperty.floatValue = sourceProperty.floatValue;
                break;
        }
    }

    private void CopyArrayProperty(SerializedObject source, SerializedObject destination, string propertyName)
    {
        SerializedProperty sourceProperty = source.FindProperty(propertyName);
        SerializedProperty destinationProperty = destination.FindProperty(propertyName);
        destinationProperty.arraySize = sourceProperty.arraySize;

        for (int index = 0; index < sourceProperty.arraySize; index++)
        {
            destinationProperty.GetArrayElementAtIndex(index).objectReferenceValue =
                sourceProperty.GetArrayElementAtIndex(index).objectReferenceValue;
        }
    }

    private void EnsureDefaultDirectory()
    {
        if (Directory.Exists(DefaultAnimationSetDirectory))
        {
            return;
        }

        Directory.CreateDirectory(DefaultAnimationSetDirectory);
        AssetDatabase.Refresh();
    }
}
#endif
