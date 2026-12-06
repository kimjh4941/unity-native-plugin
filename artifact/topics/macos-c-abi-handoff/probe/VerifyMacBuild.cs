using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Throwaway: exports a macOS Xcode project, optionally runs MacFrameworkPatcher on it.
public static class VerifyMacBuild
{
    private static string Arg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    public static void Export()
    {
        string outDir = Arg("-vmOut");
        bool dev = Arg("-vmDev") == "1";
        bool patch = Arg("-vmPatch") == "1";
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = true;

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/VerifyMac.unity");
            scenes = new[] { "Assets/Scenes/VerifyMac.unity" };
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            target = BuildTarget.StandaloneOSX,
            locationPathName = outDir,
            options = dev ? BuildOptions.Development : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"VMB result={report.summary.result} dev={dev} out={outDir}");
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }
        if (patch)
            MacFrameworkPatcher.Apply(outDir);
        Debug.Log("VMB done");
        EditorApplication.Exit(0);
    }
}
