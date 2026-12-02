#nullable enable

#if UNITY_EDITOR_OSX
namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.Build.Reporting;
    using UnityEngine;

    /// <summary>
    /// Before a macOS build: stops a build that does not create an Xcode project (artifact/topics/macos-c-abi-2,
    /// MU-1; 3-S design v3, 1.2).
    /// </summary>
    /// <remarks>
    /// native-toolkit 2.0.0's frameworks are linked and embedded, and the notification installer is added, in
    /// the exported Xcode project (<see cref="MacXcodeProjectSetup"/>); a build straight to a .app would have
    /// neither. Runs before PreBuildProcessor copies anything. It runs in every macOS build of a project that
    /// has the package, outside the NATIVETOOLKIT_ENABLE_BUILD_STEPS assembly.
    /// </remarks>
    internal sealed class MacXcodeProjectRequirement : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;
            if (UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject) return;

            throw new BuildFailedException(
                "[NativeToolkit][macOS] Native Toolkit for macOS needs \"Create Xcode Project\": its frameworks are " +
                "linked and its notification installer added in the exported Xcode project. Turn it on in " +
                "Build Profiles > macOS, build, then build the app from the exported project in Xcode.");
        }
    }

    /// <summary>
    /// After a macOS export: copies, links and embeds native-toolkit 2.0.0's two XCFrameworks, adds the
    /// notification installer to Main.cpp and, for IL2CPP, links the C ABI into GameAssembly
    /// (artifact/topics/macos-c-abi-2, MU-1 to MU-3; 3-S design v3, 1.2).
    /// </summary>
    /// <remarks>
    /// With NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL the installer is not added, and one an earlier export
    /// added is removed. Everything is idempotent, so an export appended to the same folder ends with one copy
    /// of each. A project that still references native-toolkit 1.x stops the build (a 1.x export; an export
    /// again rewrites the project). Stage 4 removed the Tools menu that applied this to an earlier export: export
    /// again instead. It runs in every macOS build of a project that has the package, outside the
    /// NATIVETOOLKIT_ENABLE_BUILD_STEPS assembly; the paths go through <see cref="Path.GetFullPath(string)"/>,
    /// so the package also works from Library/PackageCache (git URL).
    /// </remarks>
    internal sealed class MacXcodeProjectSetup : IPostprocessBuildWithReport
    {
        private const string LogTag = "[NativeToolkit][macOS][Setup]";

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;
            Apply(report.summary.outputPath);
        }

#if NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL
        internal const bool SkipInstall = true;
#else
        internal const bool SkipInstall = false;
#endif

        /// <summary>
        /// Sets up an exported macOS Xcode project. Throws <see cref="BuildFailedException"/> with what to do
        /// when it cannot.
        /// </summary>
        internal static void Apply(string exportDir)
        {
            string pbxPath = MacXcodeProjectFrameworks.FindPbxprojPath(exportDir)
                             ?? throw new BuildFailedException($"{LogTag} {exportDir} has no Xcode project; turn on \"Create Xcode Project\".");

            string? legacy = MacXcodeProjectPlan.LegacyProblem(File.ReadAllText(pbxPath));
            if (legacy != null) throw new BuildFailedException(legacy);

            IReadOnlyList<string> names = MacXcodeProjectFrameworks.Apply(exportDir);

            string product = PlayerSettings.productName;
            string mainCpp = Path.Combine(exportDir, product, "Main.cpp");
            if (!File.Exists(mainCpp))
                throw new BuildFailedException($"{LogTag} {product}/Main.cpp is not in the exported project.");
            string before = File.ReadAllText(mainCpp);
            string after;
            try
            {
                after = MacMainCppPatch.Apply(before, install: !SkipInstall);
            }
            catch (InvalidOperationException e)
            {
                throw new BuildFailedException(
                    $"{LogTag} Could not add the notification installer to {product}/Main.cpp: {e.Message} Another build " +
                    "step may have changed Main.cpp; let it keep exactly one \"return PlayerMain(argc, argv);\", or set " +
                    "NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL to build without the installer.");
            }
            if (after != before) File.WriteAllText(mainCpp, after);

            int il2cppCalls = 0;
            string gameAssembly = Path.Combine(exportDir, MacXcodeProjectPlan.GameAssemblyProject, "project.pbxproj");
            if (File.Exists(gameAssembly))
            {
                string capi = names.Single(n => n.Contains("-capi-"));
                try
                {
                    (string text, int calls) = MacXcodeProjectPlan.AddCApiLinkerFlags(File.ReadAllText(gameAssembly), capi);
                    File.WriteAllText(gameAssembly, text);
                    il2cppCalls = calls;
                }
                catch (InvalidOperationException e)
                {
                    throw new BuildFailedException(e.Message);
                }
            }

            string project = File.ReadAllText(pbxPath);
            string counts = string.Join(", ", names.Select(n =>
                $"{n} linked {MacXcodeProjectPlan.Count(project, $"{n} in Frameworks */,")} embedded {MacXcodeProjectPlan.Count(project, $"{n} in Embed Frameworks */,")}"));
            int installBlocks = MacXcodeProjectPlan.Count(after, MacMainCppPatch.CallBegin);
            int flags = File.Exists(gameAssembly) ? MacXcodeProjectPlan.CountCApiLinkerFlags(File.ReadAllText(gameAssembly)) : 0;
            Debug.Log($"{LogTag} {counts}; Main.cpp install blocks: {installBlocks} (skip: {SkipInstall}); " +
                      $"il2cpp calls: {il2cppCalls}, C ABI linker flags: {flags}");
        }
    }
}
#endif
