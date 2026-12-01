#nullable enable

namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// The decisions of the macOS export hook (MacXcodeProjectSetup), apart from the Xcode project API so that
    /// EditMode tests reach them on every platform (artifact/topics/macos-c-abi-2, 3-S design v3, 1.2).
    /// </summary>
    internal static class MacXcodeProjectPlan
    {
        /// <summary>The project an IL2CPP export adds beside the app's (it builds GameAssembly.dylib).</summary>
        internal const string GameAssemblyProject = "GameAssembly.xcodeproj";

        /// <summary>The start of the flag the hook adds to il2cpp: also the marker that it is there.</summary>
        internal const string LinkerFlagMarker = "--linker-flags=\"$PROJECT_DIR/" + FrameworksDir + "/";

        /// <summary>Where the hook copies the frameworks in the export (MacXcodeProjectFrameworks).</summary>
        internal const string FrameworksDir = "unity-native-plugin/Frameworks";

        private const string CompileCpp = "--compile-cpp";

        /// <summary>The 1.x XCFramework and the framework inside it, which must not stay in a 2.0.0 project.</summary>
        private static readonly Regex Legacy =
            new(@"(?<![\w-])(?:unity-mac-native-toolkit-[0-9.]+(?:-debug)?\.xcframework|UnityMacPlugin\.framework)");

        /// <summary>
        /// The app's project among the <c>.xcodeproj</c> folders of an export: the one that is not
        /// <see cref="GameAssemblyProject"/>. Null when there is none (the build was not exported as an Xcode
        /// project). Throws when more than one is left (the folder held another project before the export).
        /// </summary>
        /// <remarks>
        /// Unity names the app's project after the export folder, so its name is not fixed; an IL2CPP export
        /// also has GameAssembly.xcodeproj (stage 1), which used to make the lookup throw.
        /// </remarks>
        internal static string? SelectAppProject(IEnumerable<string> projectDirs, string exportDir)
        {
            string[] apps = projectDirs
                .Where(p => !string.Equals(Path.GetFileName(p.TrimEnd('/', '\\')), GameAssemblyProject, StringComparison.Ordinal))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray();
            if (apps.Length == 0) return null;
            if (apps.Length > 1)
            {
                throw new InvalidOperationException(
                    $"[NativeToolkit][macOS] {exportDir} holds more than one app Xcode project " +
                    $"({string.Join(", ", apps.Select(Path.GetFileName))}); export to an empty folder.");
            }
            return apps[0];
        }

        /// <summary>
        /// The binary of the C ABI framework in the export, as il2cpp's link sees it: an absolute path through
        /// <c>$PROJECT_DIR</c> (GameAssembly's project sits in the export folder too).
        /// </summary>
        internal static string CApiBinary(string capiXcframework) =>
            $"$PROJECT_DIR/{FrameworksDir}/{capiXcframework}/macos-arm64_x86_64/MacLibraryCApi.framework/MacLibraryCApi";

        /// <summary>
        /// Adds <c>--linker-flags="&lt;C ABI binary&gt;"</c> right after each <c>--compile-cpp</c> of
        /// GameAssembly's build script, once (MU-3). Returns the new text and the number of il2cpp calls.
        /// </summary>
        /// <remarks>
        /// il2cpp links GameAssembly.dylib itself, so the project's link phase does not reach it. The script is
        /// one quoted string in the pbxproj, where '"' is written <c>\"</c>. Unity 6000.0 writes
        /// <c>"$IL2CPP" --compile-cpp …</c> once per architecture; 6000.4 builds <c>ARGS=( --compile-cpp … )</c>
        /// and calls <c>"$IL2CPP" "${ARGS[@]}"</c>; adding the flag right after each <c>--compile-cpp</c>
        /// covers both (stage 1). Throws when the script has no <c>--compile-cpp</c>, rather than building a
        /// GameAssembly that cannot find the C ABI.
        /// </remarks>
        internal static (string Text, int Calls) AddCApiLinkerFlags(string pbxprojText, string capiXcframework)
        {
            string marker = LinkerFlagMarker.Replace("\"", "\\\"");
            string flag = (" --linker-flags=\"" + CApiBinary(capiXcframework) + "\"").Replace("\"", "\\\"");
            bool present = pbxprojText.Contains(marker);

            var text = new StringBuilder(pbxprojText.Length + flag.Length * 2);
            int calls = 0;
            int at = 0;
            while (true)
            {
                int i = pbxprojText.IndexOf(CompileCpp, at, StringComparison.Ordinal);
                if (i < 0)
                {
                    text.Append(pbxprojText, at, pbxprojText.Length - at);
                    break;
                }
                int end = i + CompileCpp.Length;
                text.Append(pbxprojText, at, end - at);
                if (!present) text.Append(flag);
                calls++;
                at = end;
            }
            if (calls == 0)
            {
                throw new InvalidOperationException(
                    $"[NativeToolkit][macOS] {GameAssemblyProject} has no il2cpp {CompileCpp} call to link the C ABI into.");
            }
            return (text.ToString(), calls);
        }

        /// <summary>How many times the C ABI flag is in GameAssembly's build script.</summary>
        internal static int CountCApiLinkerFlags(string pbxprojText) =>
            Count(pbxprojText, LinkerFlagMarker.Replace("\"", "\\\""));

        /// <summary>
        /// The error for an app project that still references the 1.x XCFramework (a project exported with 1.x
        /// and patched from the menu), or null.
        /// </summary>
        internal static string? LegacyProblem(string pbxprojText)
        {
            string[] legacy = Legacy.Matches(pbxprojText).Cast<Match>().Select(m => m.Value).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
            if (legacy.Length == 0) return null;
            return "[NativeToolkit][macOS] The Xcode project still references native-toolkit 1.x " +
                $"({string.Join(", ", legacy)}). A project exported with 1.x cannot be updated to 2.0.0: " +
                "build into a new folder.";
        }

        internal static int Count(string text, string needle) =>
            needle.Length == 0 ? 0 : Regex.Matches(text, Regex.Escape(needle)).Count;
    }
}
