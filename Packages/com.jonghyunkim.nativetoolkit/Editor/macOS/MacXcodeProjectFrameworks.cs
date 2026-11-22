#nullable enable

#if UNITY_EDITOR_OSX
namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System.Collections.Generic;
    using System.IO;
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

        /// <summary>The path of the project file in an exported macOS Xcode project.</summary>
        internal static string PbxprojPath(string xcodeProjectDir) =>
            Path.Combine(xcodeProjectDir, "Mac.xcodeproj", "project.pbxproj");

        /// <summary>
        /// Copies, links and embeds the pinned XCFrameworks. Returns their folder names. Throws
        /// <see cref="BuildFailedException"/> when the pin does not resolve, and
        /// <see cref="FileNotFoundException"/> when there is no <c>Mac.xcodeproj</c>.
        /// </summary>
        internal static IReadOnlyList<string> Apply(string xcodeProjectDir)
        {
            string pbxprojPath = PbxprojPath(xcodeProjectDir);
            if (!File.Exists(pbxprojPath))
                throw new FileNotFoundException("[Build][macOS] Xcode project file not found: " + pbxprojPath, pbxprojPath);

            // Through Path.GetFullPath, so the package also works from Library/PackageCache (git URL).
            string pluginsMacDir = Path.GetFullPath($"{PackageRoot}/Plugins/macOS");
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMacDir, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            IReadOnlyList<string> names = pin.ResolvePresentIn(pluginsMacDir);

            var proj = new PBXProject();
            proj.ReadFromFile(pbxprojPath);
            string targetGuid = proj.GetUnityMainTargetGuid();

            string frameworksDir = Path.Combine(xcodeProjectDir, FrameworksDir);
            Directory.CreateDirectory(frameworksDir);

            foreach (string name in names)
            {
                // Replace an earlier copy (a project exported again, or patched twice).
                string destination = Path.Combine(frameworksDir, name);
                if (Directory.Exists(destination))
                    Directory.Delete(destination, true);
                CopyDirectory(Path.Combine(pluginsMacDir, name), destination);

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

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
            foreach (string dir in Directory.GetDirectories(sourceDir))
                CopyDirectory(dir, Path.Combine(destDir, Path.GetFileName(dir)));
        }
    }
}
#endif
