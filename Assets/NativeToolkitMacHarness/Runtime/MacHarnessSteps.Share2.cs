#nullable enable

#if UNITY_STANDALONE_OSX && NTK_MAC_CABI_2_SHARE
using System.Collections.Generic;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// Share on native-toolkit 2.0.0 (artifact/macos/share, C ABI design v3, 4; item table v5): the expected `detail` of
    /// every item, compared in full. Each step that shows
    /// something brings the player to the front first.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string Closed = "success=1 completed=0 service=<null> error=<null>]";

        private static string Both(string body) => $"[event {body} [call {body}";

        private static string Failed(string message) => $"success=0 completed=0 service=<null> error={message}]";

        private const string InProgressText = "A share operation is already in progress, or the sharing picker could not be shown.";

        /// <summary>The expected `detail` of each item (item table v5, the 2.0.0 column).</summary>
        private static readonly Dictionary<string, string> s_shareExpected = new()
        {
            ["ms-1"] = Both(Closed),
            ["ms-2"] = Both(Closed),
            ["ms-3"] = Both(Closed),
            ["ms-4"] = Both(Closed),
            ["ms-5"] = Both(Closed),
            ["ms-6"] = Both(Failed("Invalid URL.")),
            ["ms-7"] = Both(Failed("Invalid URL.")),
            ["ms-8"] = Both(Failed("Failed to load image.")),
            ["ms-9"] = Both(Failed("File not found.")),
            ["ms-10"] = "picker=expected-shown " + Both(Closed),
            ["ms-11"] = $"[event {Failed(InProgressText)} [call2 {Failed(InProgressText)} picker-closing [event {Closed} [call1 {Closed}",
            ["ms-11b"] = $"[event {Failed(InProgressText)} [call-service {Failed(InProgressText)} picker-closing [event {Closed} [call-share {Closed}",
            ["ms-11c"] = $"[event {Failed("No shareable items were provided.")} [call2 {Failed("No shareable items were provided.")} picker-closing [event {Closed} [call-share {Closed}",
            ["ms-11d"] = $"[event {Failed(InProgressText)} [call2 {Failed(InProgressText)} picker-closing [event {Closed} [call-share {Closed}",
            // A dialog asked while the picker is open waits for it (Share design v3, F-8; implementation review v1,
            // Codex C-4): no alert while the picker is shown, the share's result first, then the dialog's.
            ["ms-11e"] = $"alert-while-picker=absent [share {Closed} dialog[title=OK index=0 suppression=0 help=0 success=1 error=<null>]",
            ["ms-12"] = Both(Failed("No key window available to anchor the sharing picker.")),
            ["ms-13"] = Both(Failed("Sharing service unavailable: com.example.unknown.")),
            ["ms-14"] = Both("success=1 completed=1 service=Copy error=<null>]"),
            ["ms-15"] = Both(Closed),
            ["ms-16"] = Both(Failed("The app is not in the foreground.")),
            ["ms-16b"] = Both(Failed("No key window available to anchor the sharing picker.")),
            ["ms-17"] = "picker=expected-shown " + Both(Closed),
            ["ms-18"] = Both(Failed("Sharing service unavailable: com.example.unknown.")),
            ["ms-19"] = "picker=expected-shown " + Both(Closed),
            ["ms-20"] = Both(Failed("No shareable items were provided.")),
            ["ms-21"] = Both(Failed("No shareable items were provided.")),
            ["ms-22"] = Both(Failed("Sharing service name must not be empty.")),
            ["ms-23"] = Both(Failed("No shareable items were provided.")),
            ["ms-24"] = Both(Failed("No shareable items were provided.")),
            ["ms-25"] = Both(Failed("No shareable items were provided.")),
            ["ms-26"] = Both(Failed("Sharing service name must not be empty.")),
        };

        static partial void AddShare2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps) =>
            ExpectAll(steps, "ms-", s_shareExpected);
    }
}
#endif
