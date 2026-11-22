#nullable enable

namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System.Diagnostics;
    using Debug = UnityEngine.Debug;
    using System.IO;
    using UnityEditor.Build;
    using UnityEngine;

    /// <summary>
    /// Copies an XCFramework folder and keeps the symbolic links inside it.
    /// </summary>
    /// <remarks>
    /// A macOS framework is a versioned bundle: <c>Versions/Current</c> is a link to <c>A</c>, and the
    /// binary, <c>Resources</c> and <c>Headers</c> at the top are links into <c>Versions/Current</c>. A
    /// managed copy (<see cref="Directory.GetFiles(string)"/> and <see cref="File.Copy(string, string)"/>)
    /// follows the links and writes each target again as a real file or folder. The result is no longer
    /// a framework to <c>codesign</c> ("bundle format is ambiguous (could be app or framework)"), so
    /// signing it when Xcode embeds it, or checking the signature of the .app, fails. <c>ditto</c> copies
    /// the links as links (and keeps extended attributes).
    /// <para>
    /// Used by every copy on the macOS path: <c>PreBuildProcessor</c> (dist to Plugins/macOS) and
    /// <see cref="MacXcodeProjectFrameworks"/> (Plugins/macOS to the exported Xcode project, for
    /// <c>PostBuildProcessor</c> and <c>MacFrameworkPatcher</c>). Links that were already lost before the
    /// copy (native-toolkit's dist up to 1.14.0, or the Package Manager's copy of a git package) are put
    /// back by <c>MacFrameworkLinks</c> in the Xcode project's copy.
    /// </para>
    /// </remarks>
    internal static class MacBundleCopy
    {
        private const string Ditto = "/usr/bin/ditto";

        /// <summary>
        /// Replaces <paramref name="destDir"/> with a copy of <paramref name="sourceDir"/>. Throws
        /// <see cref="BuildFailedException"/> when the copy fails. Outside macOS, where there is no
        /// <c>ditto</c>, it copies the files and warns that the links were not kept.
        /// </summary>
        internal static void Copy(string sourceDir, string destDir)
        {
            if (!Directory.Exists(sourceDir))
                throw new BuildFailedException($"[Build][macOS] Nothing to copy: {sourceDir} does not exist.");

            // ditto merges into an existing folder; a file left from an earlier copy must not survive.
            if (Directory.Exists(destDir))
                Directory.Delete(destDir, true);

            if (Application.platform != RuntimePlatform.OSXEditor)
            {
                Debug.LogWarning($"[Build][macOS] Copying {Path.GetFileName(sourceDir)} without ditto (not a macOS Editor): " +
                                 "symbolic links inside it are copied as files, and a versioned framework will not pass codesign.");
                CopyFollowingLinks(sourceDir, destDir);
                return;
            }

            var startInfo = new ProcessStartInfo(Ditto)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            // ProcessStartInfo.ArgumentList is not in .NET Standard 2.1; quote for the Mono argument parser.
            startInfo.Arguments = $"{Quote(sourceDir)} {Quote(destDir)}";

            using Process process = Process.Start(startInfo);
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new BuildFailedException(
                    $"[Build][macOS] ditto failed ({process.ExitCode}) copying {sourceDir} to {destDir}: {error}{output}");
            }
        }

        private static string Quote(string path) => "\"" + path.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        private static void CopyFollowingLinks(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
            foreach (string dir in Directory.GetDirectories(sourceDir))
                CopyFollowingLinks(dir, Path.Combine(destDir, Path.GetFileName(dir)));
        }
    }
}
