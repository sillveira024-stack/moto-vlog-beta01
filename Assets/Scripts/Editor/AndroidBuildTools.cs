#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MotoVlogBeta.Editor
{
    public static class AndroidBuildTools
    {
        private static readonly string[] BuildScenes =
        {
            "Assets/Scenes/00_Intro.unity",
            "Assets/Scenes/01_MainMenu.unity",
            "Assets/Scenes/02_CidadeBrasil.unity"
        };

        [MenuItem("MotoVlog Beta/Configurar Android Landscape & Icone")]
        public static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "MotoVlog Studio";
            PlayerSettings.productName = "MOTOVLOG BETA";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.motovlogbeta.game");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Icons/MotoVlogBeta_AndroidIcon.png")
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/UI/MotoVlogBeta_OfficialIcon.png");
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Android, new[] { iconTex }, IconKind.Application);
            }

            EditorBuildSettings.scenes = Array.ConvertAll(BuildScenes, s => new EditorBuildSettingsScene(s, true));
            AssetDatabase.SaveAssets();
            Debug.Log("[MotoVlogBeta] Configurações Android Landscape & Ícone Oficial aplicadas com sucesso.");
        }

        [MenuItem("MotoVlog Beta/Compilar APK (Build\\MotoVlogBeta.apk)")]
        public static void BuildAndroidAPK()
        {
            ConfigureAndroidPlayerSettings();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Build");
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "MotoVlogBeta.apk");

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[MotoVlogBeta] APK gerado com sucesso em: {apkPath} ({mb:F1} MB)");
            }
            else
            {
                throw new Exception($"[MotoVlogBeta] Falha na compilação do APK: {summary.result} ({summary.totalErrors} erros)");
            }
        }
    }
}
#endif
