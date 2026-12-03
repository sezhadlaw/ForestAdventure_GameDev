using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class Assignment13Build
{
    [MenuItem("Forest Adventure/Build Assignment 13 APK (for Canvas)")]
    public static void Release() => Build("Builds/ForestAdventure_Assignment13.apk", BuildOptions.None);

    // Use this one for the Profiler screenshot: it connects to the Profiler window by itself.
    [MenuItem("Forest Adventure/Build Assignment 13 APK (Profiler)")]
    public static void Profiler() => Build("Builds/ForestAdventure_Profiler.apk", BuildOptions.Development | BuildOptions.ConnectWithProfiler);

    static void Build(string path, BuildOptions options)
    {
        Directory.CreateDirectory("Builds");
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/MainMenu.unity", "Assets/Game.unity" },
            locationPathName = path,
            target = BuildTarget.Android,
            options = options
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Android build failed: " + report.summary.result);
        UnityEngine.Debug.Log("ASSIGNMENT13_ANDROID_OK " + path);
    }
}
