#if UNITY_EDITOR_OSX
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using JonghyunKim.NativeToolkit.Editor.macOS;

/// <summary>
/// Utility to apply macOS XCFramework copy and Xcode project linking
/// to an exported Xcode project, mirroring the post-build macOS steps.
/// </summary>
/// <remarks>
/// It runs the same step as <c>PostBuildProcessor</c> (<see cref="MacXcodeProjectFrameworks"/>): the
/// XCFrameworks pinned by Plugins/macOS/VERSION.txt, in the form the last build left there, copied,
/// linked and embedded.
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
            Debug.Log("[NativeToolkit][macOS] Applying XCFramework & PBXProject edits...");

            IReadOnlyList<string> names = MacXcodeProjectFrameworks.Apply(pathToBuiltProject);

            Debug.Log($"[NativeToolkit][macOS] Added {string.Join(", ", names)} to Xcode project.");
            Debug.Log("[NativeToolkit][macOS] XCFramework added successfully.");
            EditorUtility.DisplayDialog("NativeToolkit (macOS)", "XCFramework was added successfully.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("[NativeToolkit][macOS] Failed to apply XCFramework & PBX edits:\n" + ex);
            EditorUtility.DisplayDialog("NativeToolkit (macOS) - Error", "Failed to add XCFramework:\n" + ex.Message, "OK");
        }
    }
}
#endif
