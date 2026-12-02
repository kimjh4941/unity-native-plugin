#nullable enable

namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using UnityEditor;
    using UnityEditor.Build;
    using UnityEditor.Build.Reporting;

    /// <summary>
    /// Stops a macOS build whose minimum macOS version is below 15.0, before anything else runs, with a message
    /// that says what to change (artifact/topics/macos-c-abi-2, MU-5; 3-S design v3, 1.5).
    /// </summary>
    /// <remarks>
    /// native-toolkit 2.0.0's macOS frameworks are built for macOS 15.0. The value is read at build time, so an
    /// active build profile's override counts. It runs in every macOS build of a project that has the package,
    /// outside the NATIVETOOLKIT_ENABLE_BUILD_STEPS assembly, like the iOS check.
    /// </remarks>
    internal sealed class MacMinimumVersionCheck : IPreprocessBuildWithReport
    {
        /// <summary>The minimum macOS version of native-toolkit 2.0.0's frameworks.</summary>
        internal static readonly Version Required = new(15, 0);

        /// <summary>
        /// Runs before the other build steps. Unity 6000.4 still calls the later ones after this fails, so the package's
        /// own build steps check again (PreBuildProcessor; stage 3-S result, 2).
        /// </summary>
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneOSX) return;

            string? error = Check(PlayerSettings.macOS.targetOSVersion);
            if (error != null) throw new BuildFailedException(error);
        }

        /// <summary>
        /// The error for a minimum macOS version below <see cref="Required"/> or one that cannot be read, or
        /// <see langword="null"/> when it is high enough. A major version alone ("15") counts as ".0".
        /// </summary>
        internal static string? Check(string? minimum)
        {
            string text = (minimum ?? "").Trim();
            if (text.Length > 0 && !text.Contains(".")) text += ".0";
            if (!Version.TryParse(text, out Version? version))
            {
                return $"[NativeToolkit] The minimum macOS version '{minimum}' in Player Settings > Other Settings > " +
                    "Minimum macOS Version (or in the active build profile) cannot be read. Set it to 15.0 or later.";
            }
            if (version >= Required) return null;

            return $"[NativeToolkit] Native Toolkit for macOS needs macOS {Required.Major}.0 or later; the minimum macOS " +
                $"version is {minimum}. Set Player Settings > Other Settings > Minimum macOS Version (or the active " +
                "build profile's) to 15.0 or later and build again.";
        }
    }
}
