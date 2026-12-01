#if UNITY_EDITOR_OSX
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using JonghyunKim.NativeToolkit.Editor.macOS;

/// <summary>
/// Utility to apply the macOS export setup to an exported Xcode project, mirroring the post-build step.
/// </summary>
/// <remarks>
/// It runs everything <see cref="MacXcodeProjectSetup"/> does after a build (artifact/topics/macos-c-abi-2,
/// 3-S design v3, 1.2, C-3): the XCFrameworks pinned by Plugins/macOS/VERSION.txt copied, linked and
/// embedded, the notification installer in Main.cpp, and for IL2CPP the C ABI in GameAssembly. A project
/// that still references native-toolkit 1.x is refused.
/// </remarks>
public static class MacFrameworkPatcher
{
    private const string LogTag = "MacFrameworkPatcher";

    /// <summary>
    /// Apply XCFramework copy and link edits to the specified macOS Xcode project root.
    /// </summary>
    /// <param name="pathToBuiltProject">Xcode project root path (the folder Unity exported to; it holds one .xcodeproj)</param>
    public static void Apply(string pathToBuiltProject)
    {
        Debug.Log($"[{LogTag}][{nameof(Apply)}] pathToBuiltProject: {pathToBuiltProject}");
        if (string.IsNullOrEmpty(pathToBuiltProject) || !Directory.Exists(pathToBuiltProject))
        {
            Debug.LogError("[NativeToolkit][macOS] Invalid Xcode project path.");
            EditorUtility.DisplayDialog("NativeToolkit (macOS) - Error", "Invalid Xcode project path.", "OK");
            return;
        }

        try
        {
            Debug.Log("[NativeToolkit][macOS] Applying the export setup...");

            MacXcodeProjectSetup.Apply(pathToBuiltProject);

            Debug.Log("[NativeToolkit][macOS] The export setup was applied.");
            EditorUtility.DisplayDialog("NativeToolkit (macOS)", "The Xcode project was set up for Native Toolkit.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[NativeToolkit][macOS] Failed to set up the Xcode project:\n" + ex);
            EditorUtility.DisplayDialog("NativeToolkit (macOS) - Error", "Failed to set up the Xcode project:\n" + ex.Message, "OK");
        }
    }
}
#endif
