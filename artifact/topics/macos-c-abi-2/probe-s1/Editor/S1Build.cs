// macOS C ABI 2c, stage 1 spike: exports the S1Probe scene as a macOS Xcode project.
//   -executeMethod S1Build.Export -ntkOut <folder> [-ntkXcode 0] [-ntkBackend il2cpp]
//   -executeMethod S1Build.ListMacOSSettings   (prints the PlayerSettings members about the macOS minimum)
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class S1Build
{
    const string ScenePath = "Assets/S1/S1.unity";

    static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    public static void ListMacOSSettings()
    {
        foreach (Type t in new[] { typeof(PlayerSettings) }.Concat(typeof(PlayerSettings).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)))
            foreach (MemberInfo m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                if (m.Name.IndexOf("OSVersion", StringComparison.OrdinalIgnoreCase) >= 0 || m.Name.IndexOf("macOS", StringComparison.Ordinal) >= 0)
                    Debug.Log($"S1SETTING {t.FullName}.{m.Name} ({m.MemberType}, {(m is MethodBase mb && mb.IsPublic ? "public" : m is PropertyInfo p && (p.GetGetMethod()?.IsPublic ?? false) ? "public" : "non-public")})");
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        Debug.Log($"S1SETTING serialized macOSTargetOSVersion={so.FindProperty("macOSTargetOSVersion")?.stringValue}");
        EditorApplication.Exit(0);
    }

    public static void Export()
    {
        string outDir = Arg("-ntkOut");
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        if (Arg("-ntkBackend") == "il2cpp")
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            // Stage 1 only: the package still declares the 1.x bridge, which IL2CPP would link. High stripping
            // drops the 1.x managers the S1 scene never reaches (stage 3-S removes the declarations).
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.High);
        }
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.jonghyunkim.nativetoolkit.stage1");
        PlayerSettings.productName = "NtkStage1";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = Arg("-ntkXcode") != "0";
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = BuildTarget.StandaloneOSX,
            locationPathName = outDir,
            options = BuildOptions.None,
        });
        Debug.Log($"S1EXPORT result={report.summary.result} xcode={UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject} out={outDir}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
