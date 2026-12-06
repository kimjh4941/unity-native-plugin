#nullable enable

#if UNITY_EDITOR_OSX
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Editor.macOS;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// Layer 1 tests for <see cref="MacFrameworkLinks"/> and <see cref="MacBundleCopy"/>: the symbolic links
    /// of a versioned macOS framework on its way from dist to the exported Xcode project.
    /// </summary>
    public sealed class MacFrameworkLinksTests
    {
        private string tempDir = string.Empty;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MacFrameworkLinksTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDir))
                Run("/bin/rm", "-rf", tempDir);
        }

        // What the Package Manager leaves in Library/PackageCache: Versions/A only.
        [Test]
        public void Repair_LinksDroppedByThePackageManager_ArePutBack()
        {
            string fw = MakeVersionFolder(Path.Combine(tempDir, "x.xcframework", "macos-arm64_x86_64", "Probe.framework"), "Probe");

            int made = MacFrameworkLinks.Repair(Path.Combine(tempDir, "x.xcframework"));

            Assert.That(made, Is.EqualTo(4));
            AssertVersioned(fw, "Probe", "Resources", "Headers");
        }

        // What native-toolkit's dist up to 1.14.0 has (rsync -aL): every link written again as a real copy,
        // with a framework nested inside, copied the same way.
        [Test]
        public void Repair_LinksCopiedAsRealFiles_AreTurnedBackIntoLinks_NestedFrameworksToo()
        {
            string fw = MakeVersionFolder(Path.Combine(tempDir, "Outer.framework"), "Outer");
            string inner = MakeVersionFolder(Path.Combine(fw, "Versions", "A", "Frameworks", "Inner.framework"), "Inner");
            Dereference(inner, "Inner");
            Dereference(fw, "Outer", "Frameworks");

            int made = MacFrameworkLinks.Repair(tempDir);

            AssertVersioned(fw, "Outer", "Resources", "Headers", "Frameworks");
            AssertVersioned(inner, "Inner", "Resources", "Headers");
            Assert.That(made, Is.EqualTo(5 + 4));
        }

        [Test]
        public void Repair_LinksAlreadyThere_ChangesNothing()
        {
            string fw = MakeVersionFolder(Path.Combine(tempDir, "Probe.framework"), "Probe");
            Assert.That(MacFrameworkLinks.Repair(tempDir), Is.EqualTo(4));

            Assert.That(MacFrameworkLinks.Repair(tempDir), Is.Zero);
            AssertVersioned(fw, "Probe", "Resources", "Headers");
        }

        [Test]
        public void Repair_TwoVersionFoldersWithoutCurrent_LeavesItWithAWarning()
        {
            string fw = MakeVersionFolder(Path.Combine(tempDir, "Probe.framework"), "Probe");
            Directory.CreateDirectory(Path.Combine(fw, "Versions", "B"));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"^\[Build\]\[macOS\] Left the links of .*Probe\.framework.*2 version folders"));
            Assert.That(MacFrameworkLinks.Repair(tempDir), Is.Zero);
            Assert.That(MacFrameworkLinks.IsLink(Path.Combine(fw, "Versions", "Current")), Is.False);
        }

        // iOS style: no Versions folder, nothing to link.
        [Test]
        public void Repair_ShallowFramework_ChangesNothing()
        {
            string fw = Path.Combine(tempDir, "Shallow.framework");
            Directory.CreateDirectory(fw);
            File.WriteAllText(Path.Combine(fw, "Shallow"), "binary");

            Assert.That(MacFrameworkLinks.Repair(tempDir), Is.Zero);
            Assert.That(MacFrameworkLinks.IsLink(Path.Combine(fw, "Shallow")), Is.False);
        }

        // ditto copies the links as links; a managed copy would write their targets again.
        [Test]
        public void Copy_KeepsTheLinks_AndReplacesAnEarlierCopy()
        {
            string source = Path.Combine(tempDir, "src.xcframework");
            string fw = MakeVersionFolder(Path.Combine(source, "macos-arm64_x86_64", "Probe.framework"), "Probe");
            MacFrameworkLinks.Repair(source);
            string destination = Path.Combine(tempDir, "dst.xcframework");
            Directory.CreateDirectory(destination);
            File.WriteAllText(Path.Combine(destination, "stale.txt"), "left by an earlier copy");

            MacBundleCopy.Copy(source, destination);

            AssertVersioned(Path.Combine(destination, "macos-arm64_x86_64", "Probe.framework"), "Probe", "Resources", "Headers");
            Assert.That(File.Exists(Path.Combine(destination, "stale.txt")), Is.False);
        }

        // Versions/A with the binary, Resources, Headers and _CodeSignature, and nothing else.
        private static string MakeVersionFolder(string framework, string binary)
        {
            string a = Path.Combine(framework, "Versions", "A");
            Directory.CreateDirectory(Path.Combine(a, "Resources"));
            Directory.CreateDirectory(Path.Combine(a, "Headers"));
            Directory.CreateDirectory(Path.Combine(a, "_CodeSignature"));
            File.WriteAllText(Path.Combine(a, binary), "binary");
            File.WriteAllText(Path.Combine(a, "Resources", "Info.plist"), "plist");
            File.WriteAllText(Path.Combine(a, "Headers", binary + ".h"), "header");
            File.WriteAllText(Path.Combine(a, "_CodeSignature", "CodeResources"), "seal");
            return framework;
        }

        // Writes Versions/Current and the top-level entries as real copies of Versions/A (rsync -aL).
        private static void Dereference(string framework, string binary, params string[] extraDirs)
        {
            string a = Path.Combine(framework, "Versions", "A");
            Run("/bin/cp", "-R", a, Path.Combine(framework, "Versions", "Current"));
            File.Copy(Path.Combine(a, binary), Path.Combine(framework, binary));
            foreach (string dir in new[] { "Resources", "Headers" }.Concat(extraDirs))
                Run("/bin/cp", "-R", Path.Combine(a, dir), Path.Combine(framework, dir));
        }

        private static void AssertVersioned(string framework, string binary, params string[] dirs)
        {
            Assert.That(MacFrameworkLinks.LinkTarget(Path.Combine(framework, "Versions", "Current")), Is.EqualTo("A"));
            Assert.That(MacFrameworkLinks.LinkTarget(Path.Combine(framework, binary)), Is.EqualTo("Versions/Current/" + binary));
            foreach (string dir in dirs)
                Assert.That(MacFrameworkLinks.LinkTarget(Path.Combine(framework, dir)), Is.EqualTo("Versions/Current/" + dir), dir);
            Assert.That(Directory.Exists(Path.Combine(framework, "_CodeSignature")), Is.False, "_CodeSignature belongs in the version folder only");
            Assert.That(File.ReadAllText(Path.Combine(framework, binary)), Is.EqualTo("binary"), "the link resolves");
        }

        private static void Run(string tool, params string[] args)
        {
            var info = new ProcessStartInfo(tool) { UseShellExecute = false, CreateNoWindow = true };
            info.Arguments = string.Join(" ", Array.ConvertAll(args, a => "\"" + a.Replace("\"", "\\\"") + "\""));
            using Process process = Process.Start(info);
            process.WaitForExit();
            Assert.That(process.ExitCode, Is.Zero, $"{tool} {info.Arguments}");
        }
    }
}
#endif
