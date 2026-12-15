using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TickerTown.EditorTools
{
    /// <summary>
    /// One-time project configuration for Android (runs automatically the first time the project is
    /// opened, and is available from the "Ticker Town" menu), plus a one-click APK build.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ApkPath = "Builds/Android/TickerTown.apk";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath) || PlayerSettings.productName != "Ticker Town") Configure(false);
            };
        }

        [MenuItem("Ticker Town/Configure Project")]
        public static void ConfigureMenu() => Configure(true);

        public static void Configure(bool interactive)
        {
            PlayerSettings.companyName = "Ticker Town Games";
            PlayerSettings.productName = "Ticker Town";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.tickertown.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            EnsureLegacyInput();
            bool sceneOk = EnsureScene();
            AssetDatabase.SaveAssets();
            string msg = "Ticker Town is configured for Android (landscape, IL2CPP, ARM64).";
            if (!sceneOk) msg += "\n\nSave or close your current scene, then run Ticker Town > Configure Project again to create " + ScenePath + ".";
            Debug.Log(msg);
            if (interactive) EditorUtility.DisplayDialog("Ticker Town", msg, "OK");
        }

        /// <summary>The game reads input through UnityEngine.Input, so the legacy input manager must be enabled.</summary>
        static void EnsureLegacyInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue == 1)
            {
                p.intValue = 2; // Both
                so.ApplyModifiedProperties();
                Debug.LogWarning("Ticker Town: Active Input Handling set to 'Both'. Restart the editor for this to take effect.");
            }
        }

        static bool EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var active = SceneManager.GetActiveScene();
                bool untitled = string.IsNullOrEmpty(active.path);
                if (untitled && active.isDirty) return false;
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, untitled ? NewSceneMode.Single : NewSceneMode.Additive);

                var camGo = new GameObject("Main Camera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(24, 20, 37, 255);
                cam.cullingMask = 0;
                cam.orthographic = true;
                camGo.tag = "MainCamera";
                SceneManager.MoveGameObjectToScene(camGo, scene);

                var host = new GameObject("Ticker Town");
                host.AddComponent<TickerTown.UnityShell.GameHost>();
                SceneManager.MoveGameObjectToScene(host, scene);

                EditorSceneManager.SaveScene(scene, ScenePath);
                if (!untitled) EditorSceneManager.CloseScene(scene, true);
            }
            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == ScenePath) listed = true;
            if (!listed) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return true;
        }

        [MenuItem("Ticker Town/Build Android APK")]
        public static void BuildApk()
        {
            Configure(false);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUtility.DisplayDialog("Ticker Town", "Switch the build target to Android? (Requires the Android Build Support module.)", "Switch", "Cancel")) return;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(ApkPath);
                Debug.Log("Ticker Town: built " + ApkPath + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            }
            else Debug.LogError("Ticker Town: Android build failed: " + report.summary.result);
        }
    }
}
