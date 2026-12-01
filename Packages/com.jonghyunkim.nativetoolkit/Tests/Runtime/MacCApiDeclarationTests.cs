#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// The macOS C ABI declarations against the headers of the C ABI the package links
    /// (artifact/topics/macos-c-abi-2, MU-12; 3-S design v3, 1.4). The headers are read from the package's own
    /// MacLibraryCApi.framework, so the check runs wherever the package is and always against the version that
    /// is linked. It also runs in the iOS and Android profiles: the declarations compile in every Editor.
    /// </summary>
    public sealed class MacCApiDeclarationTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";
        private const string RuntimeMac = "Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS";

        /// <summary>
        /// The <c>__Internal</c> functions declared in the package's macOS namespaces. Extended as each feature
        /// moves to the C ABI (stage 3), with the types, fields and constants of what it adds (R-12).
        /// </summary>
        private static readonly string[] Expected =
        {
            "ntk_version",
        };

        private static IEnumerable<string> DeclaredNames()
        {
            Assembly runtime = typeof(MacNativeToolkitCApi).Assembly;
            const string ns = "JonghyunKim.NativeToolkit.Runtime.macOS";
            foreach (Type type in runtime.GetTypes().Where(t => t.Namespace == ns || (t.Namespace?.StartsWith(ns + ".") ?? false)))
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var import = method.GetCustomAttribute<DllImportAttribute>();
                    if (import == null) continue;
                    Assert.That(import.Value, Is.EqualTo(MacNativeToolkitCApi.LibraryName), $"{type.Name}.{method.Name} is not __Internal");
                    yield return import.EntryPoint ?? method.Name;
                }
            }
        }

        private static string HeadersDirectory()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            return Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC");
        }

        [Test]
        public void TheDeclarationsAreExactlyTheExpectedOnes()
        {
            CollectionAssert.AreEquivalent(Expected, DeclaredNames().ToArray());
        }

        [Test]
        public void EveryDeclarationIsInTheLinkedHeaders()
        {
            string directory = HeadersDirectory();
            Assert.That(Directory.Exists(directory), Is.True, $"no C ABI headers at {directory}");
            string headers = string.Join("\n", Directory.GetFiles(directory, "*.h").Select(File.ReadAllText));
            foreach (string name in DeclaredNames())
                Assert.That(Regex.IsMatch(headers, @"NTK_CALL\s+" + Regex.Escape(name) + @"\s*\("), Is.True, $"{name} is not in {directory}");
        }

        /// <summary>
        /// The source text, because a declaration inside <c>#if !UNITY_EDITOR</c> or <c>#if UNITY_STANDALONE_OSX</c>
        /// is not in the Editor's assembly for the reflection above to see (R-13): every <c>DllImport</c> in
        /// Runtime/macOS must declare a <c>ntk_</c> function. Each attribute is paired with the first
        /// <c>extern</c> after it.
        /// </summary>
        [Test]
        public void TheSourceDeclaresOnlyCApiFunctions()
        {
            var declaration = new Regex(@"\[DllImport\b[^\]]*\]\s*(?:\[[^\]]*\]\s*)*[\w\s]*?\bextern\s+[\w.<>\[\]?]+\s+(\w+)\s*\(", RegexOptions.Singleline);
            var leftovers = new List<string>();
            int count = 0;
            foreach (string file in Directory.GetFiles(Path.GetFullPath(RuntimeMac), "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                int attributes = Regex.Matches(text, @"\[DllImport\b").Count;
                MatchCollection found = declaration.Matches(text);
                Assert.That(found.Count, Is.EqualTo(attributes), $"{Path.GetFileName(file)}: a DllImport this check cannot read");
                foreach (Match match in found)
                {
                    count++;
                    if (!match.Groups[1].Value.StartsWith("ntk_", StringComparison.Ordinal))
                        leftovers.Add($"{Path.GetFileName(file)}: {match.Groups[1].Value}");
                }
            }
            Assert.That(leftovers, Is.Empty, "declarations that are not native-toolkit's C ABI (the 1.x bridge)");
            Assert.That(count, Is.EqualTo(Expected.Length));
        }

        [TestCase(0x020000u, true)]
        [TestCase(0x020103u, true)]
        [TestCase(0x010300u, false)]
        [TestCase(0x030000u, false)]
        public void IsSupportedVersion_ReadsTheMajor(uint packed, bool supported)
        {
            Assert.That(MacNativeToolkitCApi.IsSupportedVersion(packed), Is.EqualTo(supported));
        }

        [Test]
        public void IsAvailable_InTheEditor_False()
        {
            Assert.That(MacNativeToolkitCApi.IsAvailable, Is.False);
        }
    }
}
