// macOS C ABI 1a-9: exports the check scene as a macOS Xcode project (unity-native-plugin side).
//   Unity -batchmode -projectPath <copy> -buildTarget OSXUniversal -executeMethod Ntk1a9Build.Export
//         -ntkOut <folder> [-ntkPatch 1] [-ntkBackend il2cpp]
// Release (no Development), Mono or IL2CPP as the project has it, Create Xcode Project, only the check
// scene, bundle id com.jonghyunkim.nativetoolkit.probe1a9, product name NtkProbe1a9, windowed.
// -ntkPatch 1 runs MacFrameworkPatcher afterwards (the menu route, for projects without the build steps).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Ntk1a9Build
{
    const string ScenePath = "Assets/Ntk1a9/Ntk1a9.unity";
    const string BundleId = "com.jonghyunkim.nativetoolkit.probe1a9";
    const string Product = "NtkProbe1a9";

    static string Arg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    public static void Export()
    {
        string outDir = Arg("-ntkOut");
        bool patch = Arg("-ntkPatch") == "1";
        if (Arg("-ntkBackend") == "il2cpp")
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);

        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("Ntk1a9Probe");
            var type = Type.GetType("Ntk1a9Probe, Assembly-CSharp");
            // The probe type only exists in the player (#if UNITY_STANDALONE_OSX && !UNITY_EDITOR), so
            // the scene adds it at run time through the bootstrap below instead.
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);
        PlayerSettings.productName = Product;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = true;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = BuildTarget.StandaloneOSX,
            locationPathName = outDir,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"NTK1A9 export result={report.summary.result} backend={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone)} out={outDir}");
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
            return;
        }
        if (patch)
        {
            var patcher = Type.GetType("MacFrameworkPatcher, NativeToolkit.BuildTools.Editor");
            patcher?.GetMethod("Apply")?.Invoke(null, new object[] { outDir });
            Debug.Log($"NTK1A9 patcher={(patcher != null)}");
        }
        EditorApplication.Exit(0);
    }
}
