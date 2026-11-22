#nullable enable

#if UNITY_EDITOR_OSX
namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.iOS.Xcode;
    using UnityEditor.iOS.Xcode.Extensions;
    using UnityEngine;

    /// <summary>
    /// Copies the XCFrameworks pinned by <c>Plugins/macOS/VERSION.txt</c> into an exported macOS Xcode
    /// project, and links and embeds them in the main target.
    /// </summary>
    /// <remarks>
    /// Shared by <c>PostBuildProcessor</c> (after a build, with NATIVETOOLKIT_ENABLE_BUILD_STEPS) and
    /// <c>MacFrameworkPatcher</c> (the Tools menu, on a project exported earlier). They used to pick the
    /// XCFramework each in their own way - the highest-sorting folder starting with
    /// <c>unity-mac-native-toolkit-</c>; the build step looked only for the <c>-debug</c> one in a
    /// development build and returned without embedding when it was not there, and the menu ignored the
    /// <c>-debug</c> one and only linked, without embedding - and now both use
    /// <see cref="XcframeworkPin.ResolvePresentIn"/>: the form <c>PreBuildProcessor</c> left in
    /// Plugins/macOS, which is the <c>-debug</c> one only when dist published it.
    /// </remarks>
    internal static class MacXcodeProjectFrameworks
    {
        private const string PackageRoot = "Packages/com.jonghyunkim.nativetoolkit";
        internal const string FrameworksDir = "unity-native-plugin/Frameworks";

        /// <summary>
        /// The project file of an exported macOS Xcode project, or null when the folder holds no
        /// <c>.xcodeproj</c> (a build that was not exported as an Xcode project: the path is the .app).
        /// </summary>
        /// <remarks>
        /// Unity names the project after the folder it exports to (a folder named <c>out-release</c> holds
        /// <c>out-release.xcodeproj</c>; 6000.4.2f1), so the name is not fixed. This used to look for <c>Mac.xcodeproj</c> only, and embedded nothing in a project
        /// exported to a folder with any other name.
        /// </remarks>
        internal static string? FindPbxprojPath(string xcodeProjectDir)
        {
            if (!Directory.Exists(xcodeProjectDir))
                return null;

            string[] projects = Directory.GetDirectories(xcodeProjectDir, "*.xcodeproj");
            if (projects.Length == 0)
                return null;
            if (projects.Length > 1)
            {
                throw new BuildFailedException(
                    $"[Build][macOS] {xcodeProjectDir} holds more than one Xcode project ({string.Join(", ", projects.Select(Path.GetFileName))}); " +
                    "export to an empty folder.");
            }
            return Path.Combine(projects[0], "project.pbxproj");
        }

        /// <summary>
        /// Copies, links and embeds the pinned XCFrameworks. Returns their folder names. Throws
        /// <see cref="BuildFailedException"/> when the pin does not resolve or the project has no target
        /// named after the product, and <see cref="FileNotFoundException"/> when there is no Xcode project.
        /// </summary>
        internal static IReadOnlyList<string> Apply(string xcodeProjectDir)
        {
            string pbxprojPath = FindPbxprojPath(xcodeProjectDir)
                                 ?? throw new FileNotFoundException("[Build][macOS] No .xcodeproj in " + xcodeProjectDir);

            // Through Path.GetFullPath, so the package also works from Library/PackageCache (git URL).
            string pluginsMacDir = Path.GetFullPath($"{PackageRoot}/Plugins/macOS");
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMacDir, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            IReadOnlyList<string> names = pin.ResolvePresentIn(pluginsMacDir);

            var proj = new PBXProject();
            proj.ReadFromFile(pbxprojPath);
            // The exported project's app target is named after the product (6000.4.2f1).
            string targetGuid = proj.TargetGuidByName(PlayerSettings.productName)
                                ?? throw new BuildFailedException(
                                    $"[Build][macOS] {pbxprojPath} has no target named '{PlayerSettings.productName}' (the product name).");

            string frameworksDir = Path.Combine(xcodeProjectDir, FrameworksDir);
            Directory.CreateDirectory(frameworksDir);

            foreach (string name in names)
            {
                // Replaces an earlier copy (a project exported again, or patched twice), and keeps the
                // symbolic links of a versioned framework. Then puts back the links that were lost before
                // this copy: in native-toolkit's dist up to 1.14.0, or by the Package Manager for a git
                // URL install (MacFrameworkLinks).
                string destination = Path.Combine(frameworksDir, name);
                MacBundleCopy.Copy(Path.Combine(pluginsMacDir, name), destination);
                int relinked = MacFrameworkLinks.Repair(destination);
                if (relinked > 0)
                    Debug.Log($"[Build][macOS] Put back {relinked} symbolic links in the copy of {name}.");

                // Link and embed. Linking alone leaves the binary asking for
                // @rpath/UnityMacPlugin.framework with nothing at that path inside the bundle: Xcode
                // resolves it from its own build products directory, so Run works and the .app fails
                // to launch anywhere else with a dyld "Library not loaded" abort.
                string relativePath = $"{FrameworksDir}/{name}";
                string fileGuid = proj.FindFileGuidByProjectPath(relativePath)
                                  ?? proj.AddFile(relativePath, relativePath, PBXSourceTree.Source);
                proj.AddFileToBuild(targetGuid, fileGuid);
                PBXProjectExtensions.AddFileToEmbedFrameworks(proj, targetGuid, fileGuid);
                Debug.Log($"[Build][macOS] Linked and embedded {name}.");
            }

            proj.AddBuildProperty(targetGuid, "FRAMEWORK_SEARCH_PATHS", "$(inherited)");
            proj.AddBuildProperty(targetGuid, "FRAMEWORK_SEARCH_PATHS", $"$(PROJECT_DIR)/{FrameworksDir}");
            proj.AddBuildProperty(targetGuid, "LD_RUNPATH_SEARCH_PATHS", "$(inherited)");
            proj.AddBuildProperty(targetGuid, "LD_RUNPATH_SEARCH_PATHS", "@executable_path/../Frameworks");
            proj.AddBuildProperty(targetGuid, "LD_RUNPATH_SEARCH_PATHS", "@loader_path/../Frameworks");

            proj.WriteToFile(pbxprojPath);
            return names;
        }
    }
}
#endif
