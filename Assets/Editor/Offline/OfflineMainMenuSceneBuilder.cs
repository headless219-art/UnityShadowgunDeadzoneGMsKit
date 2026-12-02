#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates a clean entry scene containing only the offline menu.
/// This avoids loading the original online frontend and its lobby/login startup.
/// </summary>
public static class OfflineMainMenuSceneBuilder
{
    private const string ScenePath = "Assets/Levels/OfflineMainMenu.unity";

    [MenuItem("Offline/Generate Main Menu Scene")]
    public static void GenerateScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject menuRoot = new GameObject("OfflineMainMenu");
        menuRoot.AddComponent<OfflineMainMenu>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("Offline Main Menu scene generated and set as the only build scene: " + ScenePath);
    }
}
#endif
