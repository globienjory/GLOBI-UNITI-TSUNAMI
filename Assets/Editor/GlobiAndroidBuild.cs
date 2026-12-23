using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class GlobiAndroidBuild
{
    [MenuItem("GLOBI/Build Android APK")]
    public static void BuildAndroid()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        PlayerSettings.productName = "GLOBI TEAM — ПОБЕГ ОТ ЦУНАМИ";
        PlayerSettings.companyName = "GLOBI TEAM";
        PlayerSettings.applicationIdentifier = "com.globiteam.tsunamirun";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion = Android最低();
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        Directory.CreateDirectory("Builds/Android");
        var scenes = new[] { "Assets/Scenes/Main.unity" };
        foreach (var scene in scenes)
            if (!File.Exists(scene)) throw new BuildFailedException("Missing scene: " + scene);
        var options = new BuildPlayerOptions {
            scenes = scenes,
            locationPathName = "Builds/Android/GLOBI_TEAM.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Android build failed: " + report.summary.result);
        Debug.Log("GLOBI APK built: " + options.locationPathName);
    }

    static AndroidSdkVersions Android最低() => AndroidSdkVersions.AndroidApiLevel23;
}