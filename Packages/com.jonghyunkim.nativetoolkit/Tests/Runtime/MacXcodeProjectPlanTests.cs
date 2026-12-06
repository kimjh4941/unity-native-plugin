#nullable enable

using System;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor.macOS;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// Layer 1 tests for <see cref="MacXcodeProjectPlan"/>: which project of a macOS export is the app's, the
    /// il2cpp flag that links the C ABI into GameAssembly, and the 1.x check (artifact/topics/macos-c-abi-2,
    /// 3-S design v3, 1.2).
    /// </summary>
    public sealed class MacXcodeProjectPlanTests
    {
        private const string Capi = "mac-native-toolkit-capi-2.0.0.xcframework";

        // GameAssembly's shell script phase as the pbxproj keeps it (one quoted string, '"' written \").
        private const string Il2Cpp6000_4 =
            "shellScript = \"ARGS=( --compile-cpp --platform=MacOSX --architecture=arm64 )\\n\\\"$IL2CPP\\\" \\\"${ARGS[@]}\\\"\\n\";";
        private const string Il2Cpp6000_0 =
            "shellScript = \"\\\"$IL2CPP\\\" --compile-cpp --architecture=x86_64\\n\\\"$IL2CPP\\\" --compile-cpp --architecture=arm64\\n\";";

        [Test]
        public void SelectAppProject_SkipsGameAssembly()
        {
            string? app = MacXcodeProjectPlan.SelectAppProject(new[] { "/e/GameAssembly.xcodeproj", "/e/out.xcodeproj" }, "/e");

            Assert.That(app, Is.EqualTo("/e/out.xcodeproj"));
        }

        [Test]
        public void SelectAppProject_NoneOrOnlyGameAssembly_Null()
        {
            Assert.That(MacXcodeProjectPlan.SelectAppProject(Array.Empty<string>(), "/e"), Is.Null);
            Assert.That(MacXcodeProjectPlan.SelectAppProject(new[] { "/e/GameAssembly.xcodeproj" }, "/e"), Is.Null);
        }

        [Test]
        public void SelectAppProject_TwoAppProjects_Throws()
        {
            Assert.Throws<InvalidOperationException>(() =>
                MacXcodeProjectPlan.SelectAppProject(new[] { "/e/a.xcodeproj", "/e/b.xcodeproj", "/e/GameAssembly.xcodeproj" }, "/e"));
        }

        [Test]
        public void AddCApiLinkerFlags_ArgsArray_AddsOneFlagRightAfterCompileCpp()
        {
            (string text, int calls) = MacXcodeProjectPlan.AddCApiLinkerFlags(Il2Cpp6000_4, Capi);

            Assert.That(calls, Is.EqualTo(1));
            Assert.That(MacXcodeProjectPlan.CountCApiLinkerFlags(text), Is.EqualTo(1));
            // Single-quoted inside the value: il2cpp splits it at whitespace (an export path with a space; 3-S, V-2).
            Assert.That(text, Does.Contain(
                "--compile-cpp --linker-flags=\\\"'$PROJECT_DIR/unity-native-plugin/Frameworks/" + Capi +
                "/macos-arm64_x86_64/MacLibraryCApi.framework/MacLibraryCApi'\\\" --platform"));
        }

        // An export made before the path was quoted, appended to: the old flag is replaced, not kept beside the new one.
        [Test]
        public void AddCApiLinkerFlags_OldUnquotedFlag_IsReplaced()
        {
            string old = Il2Cpp6000_4.Replace("--compile-cpp", "--compile-cpp --linker-flags=\\\"$PROJECT_DIR/unity-native-plugin/Frameworks/" + Capi +
                "/macos-arm64_x86_64/MacLibraryCApi.framework/MacLibraryCApi\\\"");

            (string text, _) = MacXcodeProjectPlan.AddCApiLinkerFlags(old, Capi);

            Assert.That(MacXcodeProjectPlan.CountCApiLinkerFlags(text), Is.EqualTo(1));
            Assert.That(text, Does.Contain("--linker-flags=\\\"'$PROJECT_DIR"));
            Assert.That(text, Is.EqualTo(MacXcodeProjectPlan.AddCApiLinkerFlags(Il2Cpp6000_4, Capi).Text));
        }

        [Test]
        public void AddCApiLinkerFlags_OneCallPerArchitecture_AddsOneFlagPerCall()
        {
            (string text, int calls) = MacXcodeProjectPlan.AddCApiLinkerFlags(Il2Cpp6000_0, Capi);

            Assert.That(calls, Is.EqualTo(2));
            Assert.That(MacXcodeProjectPlan.CountCApiLinkerFlags(text), Is.EqualTo(2));
        }

        [Test]
        public void AddCApiLinkerFlags_Twice_DoesNotAddAgain()
        {
            (string once, _) = MacXcodeProjectPlan.AddCApiLinkerFlags(Il2Cpp6000_4, Capi);
            (string twice, int calls) = MacXcodeProjectPlan.AddCApiLinkerFlags(once, Capi);

            Assert.That(twice, Is.EqualTo(once));
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void AddCApiLinkerFlags_NoCompileCpp_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => MacXcodeProjectPlan.AddCApiLinkerFlags("shellScript = \"echo\";", Capi));
        }

        [Test]
        public void LegacyProblem_NamesThe1xFrameworks()
        {
            string project = "/* unity-mac-native-toolkit-1.3.0.xcframework in Frameworks */\n/* UnityMacPlugin.framework */";

            string? problem = MacXcodeProjectPlan.LegacyProblem(project);

            Assert.That(problem, Does.Contain("unity-mac-native-toolkit-1.3.0.xcframework"));
            Assert.That(problem, Does.Contain("UnityMacPlugin.framework"));
        }

        [Test]
        public void LegacyProblem_Only2_0_0_None()
        {
            string project = "/* mac-native-toolkit-2.0.0.xcframework in Frameworks */\n/* " + Capi + " in Embed Frameworks */";

            Assert.That(MacXcodeProjectPlan.LegacyProblem(project), Is.Null);
        }
    }
}
