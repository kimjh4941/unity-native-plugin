#nullable enable

#if UNITY_EDITOR_OSX
namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.Build.Reporting;
    using UnityEngine;

    /// <summary>
    /// Stage 1 spike of MU-1: runs in every macOS build of a project that has the package (outside the
    /// NATIVETOOLKIT_ENABLE_BUILD_STEPS assembly). Before the build it stops a build that does not create
    /// an Xcode project; after it, it embeds the two frameworks (MacXcodeProjectFrameworks), puts the
    /// notification installer into Main.cpp (MacMainCppPatch) and, for IL2CPP, links the C ABI into
    /// GameAssembly through il2cpp --linker-flags.
    /// </summary>
    internal sealed class MacXcodeProjectSetup : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string LogTag = "[NativeToolkit][macOS][Setup]";
        internal const string LinkerFlagMarker = "--linker-flags=\"$PROJECT_DIR/unity-native-plugin/Frameworks/";

        public int callbackOrder => 100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;
            bool xcode = UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject;
            Debug.Log($"{LogTag} pre-build: createXcodeProject={xcode} options={report.summary.options} " +
                      $"backend={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone)} " +
                      $"testAssemblies={(report.summary.options & BuildOptions.IncludeTestAssemblies) != 0}");
            if (!xcode)
            {
                throw new BuildFailedException(
                    $"{LogTag} native-toolkit needs \"Create Xcode Project\" for macOS: its frameworks are linked and its " +
                    "notification installer added in the exported Xcode project. Turn it on in Build Profiles > macOS.");
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;
            Apply(report.summary.outputPath);
        }

        internal static void Apply(string exportDir)
        {
            var names = MacXcodeProjectFrameworks.Apply(exportDir);

            string product = PlayerSettings.productName;
            string mainCpp = Path.Combine(exportDir, product, "Main.cpp");
            if (!File.Exists(mainCpp))
                throw new BuildFailedException($"{LogTag} {product}/Main.cpp not found in the export.");
#if NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL
            const bool install = false;
#else
            const bool install = true;
#endif
            string before = File.ReadAllText(mainCpp);
            string after = MacMainCppPatch.Apply(before, install);
            if (after != before) File.WriteAllText(mainCpp, after);

            string gameAssembly = Path.Combine(exportDir, "GameAssembly.xcodeproj", "project.pbxproj");
            int il2cppCalls = 0;
            if (File.Exists(gameAssembly))
                il2cppCalls = AddCApiToIl2Cpp(gameAssembly, names.First(n => n.Contains("-capi-")));

            Debug.Log($"{LogTag} embedded {string.Join(", ", names)}; Main.cpp install={install} changed={after != before}; " +
                      $"il2cpp calls with the C ABI: {il2cppCalls}");
        }

        /// <summary>
        /// Adds the C ABI binary to every "il2cpp --compile-cpp" call of GameAssembly's build script (its link
        /// phase is not used: il2cpp links GameAssembly.dylib itself). Idempotent. Returns the number of calls.
        /// </summary>
        internal static int AddCApiToIl2Cpp(string pbxprojPath, string capiXcframework)
        {
            // pbxproj keeps the script as one quoted string: '"' is written \" there. Unity 6000.0 calls
            // `"$IL2CPP" --compile-cpp ...` once per architecture; 6000.4 builds `ARGS=( --compile-cpp ... )`
            // and calls `"$IL2CPP" "${ARGS[@]}"`. Adding the flag right after each --compile-cpp covers both.
            string text = File.ReadAllText(pbxprojPath);
            const string token = "--compile-cpp";
            string flag = " " + (LinkerFlagMarker + capiXcframework + "/macos-arm64_x86_64/MacLibraryCApi.framework/MacLibraryCApi\"").Replace("\"", "\\\"");
            string marker = LinkerFlagMarker.Replace("\"", "\\\"");
            int calls = 0;
            var sb = new System.Text.StringBuilder();
            int at = 0;
            bool present = text.Contains(marker);
            while (true)
            {
                int i = text.IndexOf(token, at, StringComparison.Ordinal);
                if (i < 0) { sb.Append(text, at, text.Length - at); break; }
                calls++;
                int end = i + token.Length;
                sb.Append(text, at, end - at);
                if (!present) sb.Append(flag);
                at = end;
            }
            if (calls == 0) throw new BuildFailedException($"{LogTag} no il2cpp --compile-cpp in GameAssembly's script.");
            File.WriteAllText(pbxprojPath, sb.ToString());
            return calls;
        }
    }
}
#endif
