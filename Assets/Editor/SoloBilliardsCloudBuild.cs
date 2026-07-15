using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SoloBilliardsCloudBuild
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";
    private const string DefaultApplicationId = "com.demo.solobilliards";

    [MenuItem("Solo Billiards/Build Cloud APK")]
    public static void BuildAndroidApk()
    {
        BuildAndroid(false);
    }

    [MenuItem("Solo Billiards/Build Cloud AAB")]
    public static void BuildAndroidAab()
    {
        BuildAndroid(true);
    }

    // Unity Build Automation can call this method as the custom build method.
    public static void Build()
    {
        string format = Environment.GetEnvironmentVariable("UNITY_BUILD_FORMAT");
        bool appBundle = string.Equals(format, "aab", StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, "appbundle", StringComparison.OrdinalIgnoreCase);
        BuildAndroid(appBundle);
    }

    private static void BuildAndroid(bool appBundle)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            throw new InvalidOperationException("Android Build Support is not installed in this Unity editor.");
        }

        var scenes = GetBuildScenes();
        ConfigurePlayerSettings();
        EditorUserBuildSettings.buildAppBundle = appBundle;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        string outputPath = GetOutputPath(appBundle);
        string outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            target = BuildTarget.Android,
            locationPathName = outputPath,
            options = BuildOptions.None,
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException($"Android cloud build failed: {report.summary.result}");
        }

        Debug.Log($"Android cloud build completed: {outputPath}");
    }

    private static List<string> GetBuildScenes()
    {
        var scenes = new List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrEmpty(scene.path))
            {
                scenes.Add(scene.path);
            }
        }

        if (scenes.Count == 0 && File.Exists(MainScenePath))
        {
            scenes.Add(MainScenePath);
        }

        if (scenes.Count == 0)
        {
            throw new InvalidOperationException("No enabled Unity scenes were found for the Android build.");
        }

        return scenes;
    }

    private static void ConfigurePlayerSettings()
    {
        string applicationId = Environment.GetEnvironmentVariable("UNITY_APPLICATION_ID");
        if (string.IsNullOrEmpty(applicationId))
        {
            applicationId = DefaultApplicationId;
        }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, applicationId);

        string version = Environment.GetEnvironmentVariable("UNITY_BUNDLE_VERSION");
        if (!string.IsNullOrEmpty(version))
        {
            PlayerSettings.bundleVersion = version;
        }

        string versionCode = Environment.GetEnvironmentVariable("UNITY_BUNDLE_VERSION_CODE");
        if (int.TryParse(versionCode, out var parsedVersionCode) && parsedVersionCode > 0)
        {
            PlayerSettings.Android.bundleVersionCode = parsedVersionCode;
        }
    }

    private static string GetOutputPath(bool appBundle)
    {
        string configuredPath = Environment.GetEnvironmentVariable("UNITY_BUILD_PATH");
        if (string.IsNullOrEmpty(configuredPath))
        {
            configuredPath = appBundle
                ? "Builds/单机台球-cloud.aab"
                : "Builds/单机台球-cloud.apk";
        }

        string extension = appBundle ? ".aab" : ".apk";
        if (!configuredPath.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
        {
            configuredPath = Path.Combine(configuredPath, "单机台球-cloud" + extension);
        }

        return configuredPath;
    }
}
