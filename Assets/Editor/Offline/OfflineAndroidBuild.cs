#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using System.IO;

public static class OfflineAndroidBuild
{
    public static void PerformBuild()
    {
        const string scenePath = "Assets/Levels/OfflineMainMenu.unity";
        const string outputDirectory = "Build/Android";
        const string outputPath = outputDirectory + "/ShadowgunDeadzoneOffline.apk";

        try
        {
            Directory.CreateDirectory(outputDirectory);

            // Generate a clean offline entry scene before building.
            OfflineMainMenuSceneBuilder.GenerateScene();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTarget.Android);
            PlayerSettings.bundleIdentifier = "com.offline.shadowgundeadzone";
            PlayerSettings.productName = "Shadowgun DeadZone Offline";

            string[] scenes = new string[] { scenePath };
            string error = BuildPipeline.BuildPlayer(
                scenes,
                outputPath,
                BuildTarget.Android,
                BuildOptions.None
            );

            if (!String.IsNullOrEmpty(error))
                throw new Exception(error);

            if (!File.Exists(outputPath))
                throw new Exception("BuildPlayer returned without creating the APK.");

            Debug.Log("OFFLINE_APK_BUILD_SUCCESS: " + outputPath);
        }
        catch (Exception ex)
        {
            Debug.LogError("OFFLINE_APK_BUILD_FAILED: " + ex);
            throw;
        }
    }
}
#endif
