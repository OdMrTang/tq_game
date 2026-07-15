using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SoloBilliardsEditorTools
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Solo Billiards/Prepare Project")]
    public static void PrepareProject()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, MainScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainScenePath, true),
        };

        PlayerSettings.companyName = "Codex";
        PlayerSettings.productName = "单机台球";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.demo.solobilliards");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.Android.forceSDCardPermission = false;

        ConfigureAndroidTools();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Solo Billiards project prepared.");
    }

    [MenuItem("Solo Billiards/Build Android Debug APK")]
    public static void BuildAndroidDebugApk()
    {
        PrepareProject();
        Directory.CreateDirectory("Builds");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { MainScenePath },
            target = BuildTarget.Android,
            options = BuildOptions.None,
            locationPathName = "Builds/单机台球-Unity-debug.apk",
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            throw new Exception("Android debug APK build failed.");
        }
    }

    private static void ConfigureAndroidTools()
    {
        var unityAndroidRoot = EditorApplication.applicationContentsPath + "/PlaybackEngines/AndroidPlayer";
        var jdkCandidates = new[]
        {
            Environment.GetEnvironmentVariable("JDK_HOME"),
            Environment.GetEnvironmentVariable("JAVA_HOME"),
            Path.Combine(unityAndroidRoot, "OpenJDK"),
        };

        foreach (var candidate in jdkCandidates)
        {
            if (string.IsNullOrEmpty(candidate) || !Directory.Exists(candidate))
            {
                continue;
            }

            try
            {
                UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = candidate;
                break;
            }
            catch
            {
                // Try the next available JDK path until Unity accepts one.
            }
        }

        var sdk = Path.Combine(unityAndroidRoot, "SDK");
        if (Directory.Exists(sdk))
        {
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
        }
        else
        {
            var sdkEnvironment = Environment.GetEnvironmentVariable("ANDROID_HOME");
            if (string.IsNullOrEmpty(sdkEnvironment))
            {
                sdkEnvironment = Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT");
            }

            if (Directory.Exists(sdkEnvironment))
            {
                UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdkEnvironment;
            }
        }

        var ndkCandidates = new[]
        {
            Environment.GetEnvironmentVariable("ANDROID_NDK_ROOT"),
            Environment.GetEnvironmentVariable("ANDROID_NDK_HOME"),
            Path.Combine(unityAndroidRoot, "NDK"),
        };

        foreach (var ndk in ndkCandidates)
        {
            if (!Directory.Exists(ndk))
            {
                continue;
            }

            try
            {
                UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
                break;
            }
            catch
            {
                // Keep trying until Unity accepts a local NDK.
            }
        }
    }
}
