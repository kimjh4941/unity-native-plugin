#nullable enable

using System;
using System.IO;
using NUnit.Framework;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Editor;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// Layer 1 tests for <see cref="XcframeworkPin"/> as the macOS build steps use it: Plugins/macOS/VERSION.txt,
    /// and the names native-toolkit's macOS 2.0.0 is to publish. How the file is read is covered by
    /// <see cref="IosXcframeworkPinTests"/>; these cover what differs for macOS.
    /// </summary>
    public sealed class MacXcframeworkPinTests
    {
        private string tempDir = string.Empty;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MacXcframeworkPinTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }

        // The committed pin and the committed XCFramework move together (Plugins/macOS/VERSION.txt). A
        // development build may have left the -debug form in the working tree, so either form counts.
        [Test]
        public void CommittedPin_ResolvesInPluginsMacOS()
        {
            string pluginsMac = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Packages", "com.jonghyunkim.nativetoolkit", "Plugins", "macOS"));
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);

            Assert.That(pin.ResolvePresentIn(pluginsMac).Count, Is.EqualTo(pin.Xcframeworks.Count));
            Assert.That(Directory.GetDirectories(pluginsMac, "*.xcframework").Length, Is.EqualTo(pin.Xcframeworks.Count),
                "Plugins/macOS holds an XCFramework that VERSION.txt does not name");
        }

        // Stage 3-S of the C ABI migration (artifact/topics/macos-c-abi-2, 3-S design v3, 1.1): native-toolkit
        // 2.0.0's library and C ABI, from dist/1.15.0.
        [Test]
        public void CommittedPin_IsNativeToolkit2_0_0()
        {
            string pluginsMac = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Packages", "com.jonghyunkim.nativetoolkit", "Plugins", "macOS"));
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);

            Assert.That(pin.DistVersion, Is.EqualTo("1.15.0"));
            Assert.That(pin.Xcframeworks, Is.EqualTo(new[] { "mac-native-toolkit-2.0.0.xcframework", "mac-native-toolkit-capi-2.0.0.xcframework" }));
        }

        // The build used to take the highest version folder in dist, whichever OS it was released for.
        // The pin names the folder; a newer one beside it does not move the build.
        [Test]
        public void ResolveIn_UsesThePinnedDistFolder_NotTheNewestOne()
        {
            string pinned = Path.Combine(tempDir, "1.14.0", "mac");
            string newer = Path.Combine(tempDir, "1.15.0", "mac");
            Directory.CreateDirectory(Path.Combine(pinned, "unity-mac-native-toolkit-1.3.0.xcframework"));
            Directory.CreateDirectory(newer);
            XcframeworkPin pin = Pin("unity-mac-native-toolkit-1.3.0.xcframework");

            Assert.That(pin.DistVersion, Is.EqualTo("1.14.0"));
            Assert.That(pin.ResolveIn(Path.Combine(tempDir, pin.DistVersion, "mac"), isDevelopmentBuild: false),
                Is.EqualTo(new[] { "unity-mac-native-toolkit-1.3.0.xcframework" }));
        }

        // A dist without the pinned XCFramework used to log an error and leave the old one in place.
        [Test]
        public void ResolveIn_PinnedXcframeworkNotInDist_ThrowsWithTheMacOSPrefix()
        {
            MakeXcframeworks("mac-native-toolkit-2.0.0", "mac-native-toolkit-capi-2.0.0");
            XcframeworkPin pin = Pin("unity-mac-native-toolkit-1.3.0.xcframework");

            var exception = Assert.Throws<BuildFailedException>(() => pin.ResolveIn(tempDir, isDevelopmentBuild: false));
            Assert.That(exception.Message, Does.StartWith("[Build][macOS]"));
            Assert.That(exception.Message, Does.Contain("unity-mac-native-toolkit-1.3.0.xcframework"));
        }

        // macOS 2.0.0: "mac-native-toolkit-capi-2.0.0" sorts after "mac-native-toolkit-2.0.0", so a prefix
        // lookup would put the C ABI in the library's slot.
        [Test]
        public void ResolveIn_MatchesExactNames_NotTheHighestSortingPrefixMatch()
        {
            MakeXcframeworks("mac-native-toolkit-2.0.0", "mac-native-toolkit-capi-2.0.0", "unity-mac-native-toolkit-1.3.0");
            XcframeworkPin pin = Pin("mac-native-toolkit-2.0.0.xcframework");

            Assert.That(pin.ResolveIn(tempDir, isDevelopmentBuild: false), Is.EqualTo(new[] { "mac-native-toolkit-2.0.0.xcframework" }));
        }

        // dist has never published a -debug XCFramework for macOS: a development build takes the release one.
        [Test]
        public void ResolveIn_DevelopmentBuild_WithoutTheDebugVariant_TakesTheRelease()
        {
            MakeXcframeworks("unity-mac-native-toolkit-1.3.0");
            XcframeworkPin pin = Pin("unity-mac-native-toolkit-1.3.0.xcframework");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"^\[Build\]\[macOS\] No unity-mac-native-toolkit-1\.3\.0-debug\.xcframework"));
            Assert.That(pin.ResolveIn(tempDir, isDevelopmentBuild: true), Is.EqualTo(new[] { "unity-mac-native-toolkit-1.3.0.xcframework" }));
        }

        // What MacXcodeProjectSetup and MacFrameworkPatcher read: the form the last build left in Plugins/macOS.
        // They used to look for the -debug one only (the build step, in a development build) or ignore it
        // (the menu).
        [TestCase("mac-native-toolkit-2.0.0", "mac-native-toolkit-2.0.0.xcframework")]
        [TestCase("mac-native-toolkit-2.0.0-debug", "mac-native-toolkit-2.0.0-debug.xcframework")]
        public void ResolvePresentIn_TakesTheFormThatIsThere(string present, string expected)
        {
            MakeXcframeworks(present, "mac-native-toolkit-capi-2.0.0");
            XcframeworkPin pin = Pin("mac-native-toolkit-2.0.0.xcframework", "mac-native-toolkit-capi-2.0.0.xcframework");

            Assert.That(pin.ResolvePresentIn(tempDir), Is.EqualTo(new[] { expected, "mac-native-toolkit-capi-2.0.0.xcframework" }));
        }

        [Test]
        public void Read_MissingKey_ThrowsWithTheMacOSPrefix()
        {
            var exception = Assert.Throws<BuildFailedException>(() =>
                XcframeworkPin.Read(WritePin("xcframeworks: unity-mac-native-toolkit-1.3.0.xcframework"), XcframeworkPin.MacOS));
            Assert.That(exception.Message, Does.StartWith("[Build][macOS]"));
        }

        private string WritePin(params string[] lines)
        {
            string path = Path.Combine(tempDir, "VERSION.txt");
            File.WriteAllLines(path, lines);
            return path;
        }

        private XcframeworkPin Pin(params string[] xcframeworks) =>
            XcframeworkPin.Read(WritePin("dist_version: 1.14.0", "xcframeworks: " + string.Join(", ", xcframeworks)), XcframeworkPin.MacOS);

        private void MakeXcframeworks(params string[] baseNames)
        {
            foreach (string baseName in baseNames)
                Directory.CreateDirectory(Path.Combine(tempDir, baseName + ".xcframework"));
        }
    }
}
