#nullable enable

using System;
using System.Text.RegularExpressions;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The decisions of the VM-only guard (VM test harness design v3, HM-8), as pure functions so EditMode can
    /// check the paths that refuse. The player reads the values (sysctl, Info.plist) and asks these.
    /// </summary>
    public static class MacHarnessGuard
    {
        /// <summary>The reason the player stops when this is not a VM.</summary>
        public const string NotAVm = "not-a-vm";

        /// <summary>The reason the player stops when the build token of the arguments is not the app's.</summary>
        public const string TokenMismatch = "token-mismatch";

        private static readonly Regex s_token = new(
            @"<key>NTKTestBuildToken</key>\s*<string>([0-9a-f]{32})</string>", RegexOptions.CultureInvariant);

        /// <summary>
        /// Whether the values say "a macOS VM on Apple silicon": <c>kern.hv_vmm_present</c> is 1 and
        /// <c>hw.model</c> starts with "VirtualMac". Either missing is "no".
        /// </summary>
        public static bool IsVirtualMac(int? hvVmmPresent, string? hardwareModel) =>
            hvVmmPresent == 1 && hardwareModel != null && hardwareModel.StartsWith("VirtualMac", StringComparison.Ordinal);

        /// <summary>
        /// Why the player must not run its steps, or null when it may: not a VM first, then a build token that is
        /// not the app's own (<paramref name="bundleToken"/>, from its Info.plist).
        /// </summary>
        public static string? RefusalReason(bool isVirtualMac, MacHarnessConfig config, string? bundleToken)
        {
            if (!isVirtualMac) return NotAVm;
            if (bundleToken == null || bundleToken != config.Token) return TokenMismatch;
            return null;
        }

        /// <summary>The build token in an XML Info.plist, or null.</summary>
        public static string? TokenInInfoPlist(string plistText)
        {
            Match match = s_token.Match(plistText);
            return match.Success ? match.Groups[1].Value : null;
        }
    }
}
