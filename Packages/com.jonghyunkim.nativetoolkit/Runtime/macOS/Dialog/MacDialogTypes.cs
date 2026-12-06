#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
// The button and option types of the macOS dialog API. Stage 4 of the macOS C ABI move gave them the Mac prefix
// and this place (artifact/topics/macos-c-abi-2, rename design v3, D-1); they were DialogButton and DialogOptions
// in JonghyunKim.NativeToolkit.Runtime.Dialog. The guard is the one they had (D-9).
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    /// <summary>
    /// Represents a single button configuration for macOS native dialogs.
    /// Defines button appearance, behavior, and keyboard shortcuts.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Dialog", sourceClassName: "DialogButton")]
    public class MacDialogButton
    {
        public string title;
        public bool isDefault;
        public string? keyEquivalent;

        public MacDialogButton(string title, bool isDefault = false, string? keyEquivalent = null)
        {
            this.title = title;
            this.isDefault = isDefault;
            if (isDefault)
            {
                this.keyEquivalent = "\r"; // Enter key
            }
            else
            {
                this.keyEquivalent = keyEquivalent;
            }
        }
    }

    /// <summary>
    /// Configuration options for macOS native dialog appearance and behavior.
    /// Controls alert style, suppression button, and other dialog-specific settings.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Dialog", sourceClassName: "DialogOptions")]
    public class MacDialogOptions
    {
        public enum AlertStyle
        {
            Informational,
            Warning,
            Critical
        }

        public AlertStyle alertStyle;
        public bool showsHelp;
        public bool showsSuppressionButton;
        public string? suppressionButtonTitle;
        public MacIconConfiguration? icon;

        public MacDialogOptions(AlertStyle alertStyle, bool showsHelp = false, bool showsSuppressionButton = false, string? suppressionButtonTitle = null, MacIconConfiguration? icon = null)
        {
            this.alertStyle = alertStyle;
            this.showsHelp = showsHelp;
            this.showsSuppressionButton = showsSuppressionButton;
            this.suppressionButtonTitle = suppressionButtonTitle;
            this.icon = icon;
        }
    }
}
#endif
