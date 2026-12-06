#nullable enable

using System;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor.macOS;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// Layer 1 tests for <see cref="MacMainCppPatch"/>: the notification installer in an exported macOS
    /// Main.cpp (artifact/topics/macos-c-abi-2, MU-2; 3-S design v3, 1.2 and V-4, V-6).
    /// </summary>
    public sealed class MacMainCppPatchTests
    {
        // The Main.cpp of a macOS export (6000.4.2f1).
        private const string Exported =
            "// Copyright © 2018 Unity Technologies. All rights reserved.\n" +
            "\n" +
            "int PlayerMain(int argc, const char *argv[]);\n" +
            "\n" +
            "#if UNITY_ASAN\n" +
            "extern \"C\"\n" +
            "{\n" +
            "    extern void unity_asan_configure();\n" +
            "}\n" +
            "#endif\n" +
            "\n" +
            "int main(int argc, const char *argv[])\n" +
            "{\n" +
            "#if UNITY_ASAN\n" +
            "    unity_asan_configure();\n" +
            "#endif\n" +
            "\n" +
            "    return PlayerMain(argc, argv);\n" +
            "}\n";

        private static int Count(string text, string needle) =>
            text.Split(new[] { needle }, StringSplitOptions.None).Length - 1;

        [Test]
        public void Apply_Install_DeclaresAtFileScopeAndCallsRightBeforePlayerMain()
        {
            string patched = MacMainCppPatch.Apply(Exported, install: true);

            Assert.That(Count(patched, "extern \"C\" int ntk_notification_install(void);"), Is.EqualTo(1));
            Assert.That(Count(patched, "(void)ntk_notification_install();"), Is.EqualTo(1));
            int decl = patched.IndexOf(MacMainCppPatch.DeclBegin, StringComparison.Ordinal);
            int main = patched.IndexOf("int main(", StringComparison.Ordinal);
            int call = patched.IndexOf("(void)ntk_notification_install();", StringComparison.Ordinal);
            int player = patched.IndexOf("return PlayerMain(argc, argv);", StringComparison.Ordinal);
            Assert.That(decl, Is.LessThan(main), "the declaration is at file scope, before main");
            Assert.That(main, Is.LessThan(call));
            Assert.That(call, Is.LessThan(player), "installed before PlayerMain starts NSApplication");
            Assert.That(patched.Substring(call, player - call), Does.Not.Contain("#endif"), "not inside the ASAN block");
        }

        [Test]
        public void Apply_Twice_LeavesOneBlock()
        {
            string once = MacMainCppPatch.Apply(Exported, install: true);
            string twice = MacMainCppPatch.Apply(once, install: true);

            Assert.That(twice, Is.EqualTo(once));
            Assert.That(Count(twice, MacMainCppPatch.CallBegin), Is.EqualTo(1));
            Assert.That(Count(twice, MacMainCppPatch.DeclBegin), Is.EqualTo(1));
        }

        [Test]
        public void Apply_NoInstall_RemovesAnEarlierBlockAndRestoresTheExport()
        {
            string installed = MacMainCppPatch.Apply(Exported, install: true);

            Assert.That(MacMainCppPatch.Apply(installed, install: false), Is.EqualTo(Exported));
            Assert.That(MacMainCppPatch.Apply(Exported, install: false), Is.EqualTo(Exported));
        }

        [Test]
        public void Apply_NoPlayerMainCall_Throws()
        {
            string changed = Exported.Replace("return PlayerMain(argc, argv);", "return MyMain(argc, argv);");

            Assert.Throws<InvalidOperationException>(() => MacMainCppPatch.Apply(changed, install: true));
        }

        [Test]
        public void Apply_TwoPlayerMainCalls_Throws()
        {
            string changed = Exported.Replace("    return PlayerMain(argc, argv);", "    if (argc < 0) return PlayerMain(argc, argv);\n    return PlayerMain(argc, argv);");

            Assert.Throws<InvalidOperationException>(() => MacMainCppPatch.Apply(changed, install: true));
        }

        [Test]
        public void Apply_BeginMarkerWithoutEnd_Throws()
        {
            string broken = MacMainCppPatch.Apply(Exported, install: true).Replace(MacMainCppPatch.CallEnd, "");

            Assert.Throws<InvalidOperationException>(() => MacMainCppPatch.Apply(broken, install: true));
        }
    }
}
