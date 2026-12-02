using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Shrodinger.EditorTools
{
    public static class BuildScript
    {
        private const string MainScene = "Assets/Scenes/SampleScene.unity";
        private const string WindowsPath = "Builds/Windows/Shrodinger.exe";
        private const string AndroidPath = "Builds/Android/Shrodinger.apk";

        [MenuItem("Shrodinger/Build/Windows")]
        public static void BuildWindows()
        {
            ConfigureCommon();
            Build(BuildTarget.StandaloneWindows64, WindowsPath, "Windows");
        }

        [MenuItem("Shrodinger/Build/Android APK")]
        public static void BuildAndroid()
        {
            ConfigureCommon();
            ConfigureAndroid();
            Build(BuildTarget.Android, AndroidPath, "Android");
        }

        public static void BuildAll()
        {
            BuildWindows();
            BuildAndroid();
        }

        private static void ConfigureCommon()
        {
            PlayerSettings.companyName = "Shrodinger";
            PlayerSettings.productName = "Shrodinger";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.shrodinger.game");
        }

        private static void ConfigureAndroid()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.shrodinger.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        private static void Build(BuildTarget target, string outputPath, string label)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroupFor(target), target))
                {
                    Debug.LogError($"[Build] Could not switch active build target to {target}.");
                    if (Application.isBatchMode)
                    {
                        EditorApplication.Exit(2);
                    }

                    return;
                }
            }

            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Build] {label}: {summary.result}; size={summary.totalSize} bytes; errors={summary.totalErrors}; output={outputPath}");

            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                return;
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static BuildTargetGroup BuildTargetGroupFor(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.StandaloneWindows64:
                    return BuildTargetGroup.Standalone;
                case BuildTarget.Android:
                    return BuildTargetGroup.Android;
                default:
                    return BuildTargetGroup.Standalone;
            }
        }
    }
}
