using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class DebugStagePreviewController : MonoBehaviour
{
    private const int WindowId = 10401;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private StageDefinitionAsset stageDefinition;
    [SerializeField] private bool showOverlay = true;

    private Rect windowRect = new Rect(12f, 12f, 320f, 280f);
    private bool isMinimized;
    private bool toggleWindowSizeRequested;

    private void Awake()
    {
        if (gameManager == null)
        {
            gameManager = FindAnyObjectByType<GameManager>();
        }

        if (stageDefinition == null && gameManager != null)
        {
            stageDefinition = gameManager.DebugStageDefinition;
        }

        if (DebugStageSessionState.TryGetWindowState(out DebugStageWindowState windowState))
        {
            showOverlay = windowState.ShowOverlay;
            isMinimized = windowState.IsMinimized;
            windowRect = windowState.WindowRect;
        }
    }

    private void OnDisable()
    {
        SaveWindowState();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame)
        {
            showOverlay = !showOverlay;
            SaveWindowState();
        }

        if (keyboard.f5Key.wasPressedThisFrame)
        {
            RestartPreview();
        }
    }

    private void OnGUI()
    {
        if (!showOverlay)
        {
            return;
        }

        string windowTitle = isMinimized ? string.Empty : "Stage Debug Preview";
        windowRect = GUILayout.Window(WindowId, windowRect, DrawWindow, windowTitle);

        if (toggleWindowSizeRequested)
        {
            isMinimized = !isMinimized;
            windowRect.size = isMinimized ? new Vector2(48f, 42f) : new Vector2(320f, 280f);
            toggleWindowSizeRequested = false;
        }

        SaveWindowState();
    }

    private void DrawWindow(int windowId)
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button(isMinimized ? "+" : "-", GUILayout.Width(28f), GUILayout.Height(20f)))
        {
            toggleWindowSizeRequested = true;
        }

        GUILayout.EndHorizontal();

        if (isMinimized)
        {
            GUI.DragWindow();
            return;
        }

        if (gameManager == null)
        {
            GUILayout.Label("GameManager is missing.");
            if (GUILayout.Button("Find GameManager"))
            {
                gameManager = FindAnyObjectByType<GameManager>();
            }

            GUI.DragWindow();
            return;
        }

        GUILayout.Label($"Mode: {gameManager.DebugRunTarget}");
        GUILayout.Label($"Wave: {gameManager.DebugWaveNumber}");
        bool collisionEnabled = gameManager.DebugPlayerEnemyBulletCollision;
        bool nextCollisionEnabled = GUILayout.Toggle(collisionEnabled, "Player hit by enemy bullets");
        if (nextCollisionEnabled != collisionEnabled)
        {
            gameManager.SetDebugPlayerEnemyBulletCollision(nextCollisionEnabled);
        }

        bool dialogueEnabled = gameManager.DebugPlayBossDialogue;
        bool nextDialogueEnabled = GUILayout.Toggle(dialogueEnabled, "Play boss dialogue");
        if (nextDialogueEnabled != dialogueEnabled)
        {
            gameManager.SetDebugPlayBossDialogue(nextDialogueEnabled);
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Full Stage"))
        {
            SetTarget(StageDebugRunTarget.FullStage);
        }

        if (GUILayout.Button("Road"))
        {
            SetTarget(StageDebugRunTarget.RoadWavesOnly);
        }

        if (GUILayout.Button("Wave"))
        {
            SetTarget(StageDebugRunTarget.SingleWave);
        }

        if (GUILayout.Button("MidBoss"))
        {
            SetTarget(StageDebugRunTarget.MidBossOnly);
        }

        if (GUILayout.Button("Boss"))
        {
            SetTarget(StageDebugRunTarget.BossOnly);
        }

        GUILayout.EndHorizontal();

        if (GUILayout.Button("Power MAX"))
        {
            gameManager.SetPowerMaxForDebug();
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("- Wave"))
        {
            gameManager.SetDebugWaveNumber((ushort)Mathf.Max(1, gameManager.DebugWaveNumber - 1));
            RestartPreview();
        }

        if (GUILayout.Button("+ Wave"))
        {
            gameManager.SetDebugWaveNumber((ushort)(gameManager.DebugWaveNumber + 1));
            RestartPreview();
        }

        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("x0.5"))
        {
            gameManager.SetDebugTimeScale(0.5f);
        }

        if (GUILayout.Button("x1"))
        {
            gameManager.SetDebugTimeScale(1f);
        }

        if (GUILayout.Button("x2"))
        {
            gameManager.SetDebugTimeScale(2f);
        }

        GUILayout.EndHorizontal();

        if (GUILayout.Button("Restart Preview"))
        {
            RestartPreview();
        }

        if (GUILayout.Button("Save Accepted Settings"))
        {
            SaveAcceptedSettings();
        }

        GUILayout.Label("F1: overlay  F5: restart");
        GUI.DragWindow();
    }

    private void SetTarget(StageDebugRunTarget runTarget)
    {
        gameManager.SetDebugRunTarget(runTarget);
        RestartPreview();
    }

    private void RestartPreview()
    {
        if (gameManager != null)
        {
            gameManager.RestartDebugPreview();
        }
    }

    private void SaveWindowState()
    {
        DebugStageSessionState.SaveWindowState(new DebugStageWindowState(
            showOverlay,
            isMinimized,
            windowRect));
    }

    private void SaveAcceptedSettings()
    {
        if (stageDefinition == null && gameManager != null)
        {
            stageDefinition = gameManager.DebugStageDefinition;
        }

        if (stageDefinition == null)
        {
            Debug.LogWarning("保存するStageDefinitionAssetが設定されていません。");
            return;
        }

        string directory = Application.streamingAssetsPath;
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string resolvedFileName = $"Stage{Mathf.Max(1, stageDefinition.Data.stageNumber):00}.bytes";
        string path = Path.Combine(directory, resolvedFileName);
        File.WriteAllBytes(path, StageBinaryCodec.Write(stageDefinition.Data));
        Debug.Log($"Debug Preview設定を保存しました: {path}");
    }
}
