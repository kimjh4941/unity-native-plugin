#nullable enable

#if UNITY_EDITOR_OSX
namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Text;
    using UnityEditor.Build;
    using UnityEngine;

    /// <summary>
    /// Puts back the symbolic links of the versioned macOS frameworks in a folder.
    /// </summary>
    /// <remarks>
    /// A versioned framework keeps its files in <c>Versions/A</c>; <c>Versions/Current</c> is a link to
    /// <c>A</c>, and the binary, <c>Resources</c>, <c>Headers</c> and the rest at the top are links into
    /// <c>Versions/Current</c>. Without them it is not a framework to <c>codesign</c> or the linker. The
    /// links get lost on the way from native-toolkit to the exported Xcode project in two ways:
    /// <list type="bullet">
    /// <item>A copy that follows them writes each target again as a real file or folder. native-toolkit's
    /// macOS dist up to 1.14.0 is copied that way (<c>rsync -aL</c>): <c>codesign --verify --strict</c>
    /// fails on <c>UnityMacPlugin.framework</c> in the built .app with "bundle format is ambiguous (could
    /// be app or framework)".</item>
    /// <item>Unity's Package Manager drops them when it puts a git package into <c>Library/PackageCache</c>
    /// (6000.4.2f1): git has them (mode 120000), the cache has only <c>Versions/A</c>, and the linker
    /// stops with "framework not found". So committing the links in the package does not get them to a
    /// user who installs it from its git URL.</item>
    /// </list>
    /// <see cref="Repair"/> turns both forms back into links, in the copy made for the Xcode project. A
    /// framework with more than one version folder, or whose top-level entries do not match
    /// <c>Versions/&lt;version&gt;</c>, is left as it is with a warning.
    /// </remarks>
    internal static class MacFrameworkLinks
    {
        private const string LibSystem = "/usr/lib/libSystem.B.dylib";
        private const string CodeSignature = "_CodeSignature";

        [DllImport(LibSystem, SetLastError = true)]
        private static extern int symlink(string target, string linkPath);

        [DllImport(LibSystem, SetLastError = true)]
        private static extern IntPtr readlink(string path, byte[] buffer, UIntPtr size);

        /// <summary>
        /// Repairs every versioned framework under <paramref name="root"/>, nested ones included, without
        /// following links. Returns the number of links it made (0 when they were all there).
        /// </summary>
        internal static int Repair(string root)
        {
            int made = 0;
            foreach (string sub in Directory.GetDirectories(root))
            {
                if (IsLink(sub))
                    continue;
                if (sub.EndsWith(".framework", StringComparison.OrdinalIgnoreCase))
                    made += RepairFramework(sub);
                made += Repair(sub);
            }
            return made;
        }

        /// <summary>True when <paramref name="path"/> is a symbolic link (not followed).</summary>
        internal static bool IsLink(string path) =>
            readlink(path, new byte[1], (UIntPtr)1).ToInt64() >= 0;

        /// <summary>The target of the link at <paramref name="path"/>, or null when it is not a link.</summary>
        internal static string? LinkTarget(string path)
        {
            var buffer = new byte[4096];
            long length = readlink(path, buffer, (UIntPtr)buffer.Length).ToInt64();
            return length < 0 ? null : Encoding.UTF8.GetString(buffer, 0, (int)length);
        }

        private static int RepairFramework(string framework)
        {
            string versions = Path.Combine(framework, "Versions");
            if (!Directory.Exists(versions) || IsLink(versions))
                return 0; // a shallow framework (iOS style) has no links to repair

            string current = Path.Combine(versions, "Current");
            bool currentIsLink = IsLink(current);
            string[] real = Directory.GetDirectories(versions)
                .Where(d => !IsLink(d) && Path.GetFileName(d) != "Current")
                .ToArray();
            if (real.Length != 1)
            {
                if (!currentIsLink)
                    Warn(framework, $"it has {real.Length} version folders and no Versions/Current link");
                return 0;
            }

            string version = real[0];
            int made = 0;
            if (!currentIsLink)
            {
                if (Directory.Exists(current))
                {
                    // A copy that followed the link: the same entries as the version folder.
                    if (!SameEntries(current, version))
                    {
                        Warn(framework, "Versions/Current is a folder that differs from " + Path.GetFileName(version));
                        return 0;
                    }
                    Directory.Delete(current, true);
                }
                else if (File.Exists(current))
                {
                    Warn(framework, "Versions/Current is a file");
                    return 0;
                }
                MakeLink(Path.GetFileName(version), current);
                made++;
            }

            foreach (string entry in Directory.GetFileSystemEntries(version))
            {
                string name = Path.GetFileName(entry);
                if (name == CodeSignature)
                    continue; // only inside the version folder

                string top = Path.Combine(framework, name);
                if (IsLink(top))
                    continue;
                if (Directory.Exists(top))
                {
                    if (!Directory.Exists(entry))
                    {
                        Warn(framework, $"{name} is a folder at the top and a file in the version folder");
                        continue;
                    }
                    Directory.Delete(top, true);
                }
                else if (File.Exists(top))
                {
                    if (!File.Exists(entry))
                    {
                        Warn(framework, $"{name} is a file at the top and a folder in the version folder");
                        continue;
                    }
                    File.Delete(top);
                }
                MakeLink("Versions/Current/" + name, top);
                made++;
            }
            return made;
        }

        private static bool SameEntries(string a, string b)
        {
            string[] Names(string dir) => Directory.GetFileSystemEntries(dir).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            return Names(a).SequenceEqual(Names(b));
        }

        private static void MakeLink(string target, string linkPath)
        {
            if (symlink(target, linkPath) != 0)
            {
                throw new BuildFailedException(
                    $"[Build][macOS] Could not link {linkPath} to {target} (errno {Marshal.GetLastWin32Error()}).");
            }
        }

        private static void Warn(string framework, string reason) =>
            Debug.LogWarning($"[Build][macOS] Left the links of {framework} as they are: {reason}.");
    }
}
#endif
