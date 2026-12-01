#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
// The three unprefixed types of the macOS dialog API, split out of MacDialogManager.cs when it moved to
// Runtime/macOS/Dialog (artifact/topics/macos-c-abi-2, stage 3-0, MU-9). They keep their place and namespace until
// stage 4 renames them (os-prefix-violations).
namespace JonghyunKim.NativeToolkit.Runtime.Dialog
{
    using JonghyunKim.NativeToolkit.Runtime.Common;

    /// <summary>
    /// Wrapper class for dialog button configuration in JSON serialization.
    /// Contains an array of DialogButton objects for complex dialog setups.
    /// </summary>
    public class DialogButtonsWrapper
    {
        public DialogButton[]? buttons;
    }

    /// <summary>
    /// Represents a single button configuration for macOS native dialogs.
    /// Defines button appearance, behavior, and keyboard shortcuts.
    /// </summary>
    public class DialogButton
    {
        public string title;
        public bool isDefault;
        public string? keyEquivalent;

        public DialogButton(string title, bool isDefault = false, string? keyEquivalent = null)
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
    public class DialogOptions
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
        public IconConfiguration? icon;

        public DialogOptions(AlertStyle alertStyle, bool showsHelp = false, bool showsSuppressionButton = false, string? suppressionButtonTitle = null, IconConfiguration? icon = null)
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
