#nullable enable
// The disposable project's build (stage 4 item 6, MU-14): the settings the manual asks a user for, then an export.
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class UserBuild
{
    public static void Export()
    {
        string output = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-out").Skip(1).First();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("UserScript").AddComponent<UserScript>();
        EditorSceneManager.SaveScene(scene, "Assets/User.unity");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.example.ntkmu14");
        PlayerSettings.productName = "NtkMu14";
        PlayerSettings.macOS.targetOSVersion = "15.0";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = true;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/User.unity" },
            locationPathName = output,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        });
        Debug.Log("[MU14] result=" + report.summary.result);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
