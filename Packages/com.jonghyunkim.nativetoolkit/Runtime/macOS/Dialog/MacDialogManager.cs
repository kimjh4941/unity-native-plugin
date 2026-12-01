#nullable enable

#if UNITY_STANDALONE_OSX
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    using UnityEngine;
    using System.Runtime.InteropServices;
    using System;
    using JonghyunKim.NativeToolkit.Runtime.Common;

    using JonghyunKim.NativeToolkit.Runtime.Dialog;
    /// <summary>
    /// Singleton manager for macOS native dialog operations using Unity's native plugin interface.
    /// Provides a Unity-friendly API for showing various types of macOS native dialogs including
    /// alert dialogs, file selection dialogs, folder selection dialogs, and save dialogs.
    /// Results come through events.
    /// </summary>
    /// <remarks>
    /// Unavailable until stage 3 of the C ABI migration moves it to native-toolkit 2.0.0
    /// (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6): the 1.x bridge it called is gone. Each
    /// <c>Show*</c> still runs its C# checks; a call that passes them raises its event once, within the call,
    /// with <c>isSuccess=false</c> and <see cref="UnavailableMessage"/>. A call that fails a check raises
    /// only that failure.
    /// </remarks>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Dialog")]
    public class MacDialogManager : MonoBehaviour
    {
        private static MacDialogManager? _instance;

        /// <summary>
        /// Singleton instance property for MacDialogManager.
        /// Creates a new instance if none exists and ensures it persists across scene loads.
        /// </summary>
        public static MacDialogManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.Log("Creating new instance of MacDialogManager");
                    GameObject singletonObject = new GameObject("MacDialogManager");
                    _instance = singletonObject.AddComponent<MacDialogManager>();
                    DontDestroyOnLoad(singletonObject);
                }
                return _instance;
            }
        }
        /// <summary>
        /// Raised when an alert dialog (standard macOS NSAlert) completes.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// buttonTitle = title of the pressed button (may be null if failure),
        /// buttonIndex = zero-based index of pressed button in original provided array ( -1 on error ),
        /// suppressionButtonState = state of the optional suppression checkbox (true if checked),
        /// helpButtonPressed = true if the help button was pressed (if present),
        /// isSuccess = true if the native call succeeded, false if an error occurred prior to completion,
        /// errorMessage = error description when <c>isSuccess == false</c> otherwise null.
        /// </remarks>
        public event Action<string?, int, bool, bool, bool, string?>? AlertDialogResult;

        /// <summary>
        /// Raised when a single-selection file open panel closes.
        /// </summary>
        /// <remarks>
        /// Parameters:
        /// filePaths = array containing the selected file path (null if none),
        /// fileCount = number of returned paths ( -1 on error ),
        /// directoryURL = directory path the panel was opened in, may be null,
        /// isCancelled = true if the user cancelled, false otherwise,
        /// isSuccess = false only if a native interop error occurred,
        /// errorMessage = populated only when <c>isSuccess == false</c>.
        /// </remarks>
        public event Action<string[]?, int, string?, bool, bool, string?>? FileDialogResult;

        /// <summary>
        /// Raised when a multi-file selection open panel closes.
        /// </summary>
        /// <remarks>See <see cref="FileDialogResult"/> for parameter semantics; filePaths can contain multiple entries.</remarks>
        public event Action<string[]?, int, string?, bool, bool, string?>? MultiFileDialogResult;

        /// <summary>
        /// Raised when a single folder selection panel closes.
        /// </summary>
        /// <remarks>Parameters mirror <see cref="FileDialogResult"/> but represent folders instead of files.</remarks>
        public event Action<string[]?, int, string?, bool, bool, string?>? FolderDialogResult;

        /// <summary>
        /// Raised when a multi-folder selection panel closes.
        /// </summary>
        /// <remarks>Parameters mirror <see cref="MultiFileDialogResult"/> but represent folders instead of files.</remarks>
        public event Action<string[]?, int, string?, bool, bool, string?>? MultiFolderDialogResult;

        /// <summary>
        /// Raised when a save panel closes.
        /// </summary>
        /// <remarks>
        /// filePath = resulting saved file path (null on cancel/error),
        /// fileCount = always 1 when successful ( -1 on error ),
        /// directoryURL = directory path containing the saved file (may be null),
        /// isCancelled = true if the user cancelled,
        /// isSuccess = false only if a native interop error occurred,
        /// errorMessage = populated only when <c>isSuccess == false</c>.
        /// </remarks>
        public event Action<string?, int, string?, bool, bool, string?>? SaveFileDialogResult;

        /// <summary>The error every <c>Show*</c> reports until the feature moves to the C ABI (stage 3).</summary>
        internal const string UnavailableMessage = "Dialog is not available yet on this build.";

        /// <summary>
        /// Awake lifecycle method to enforce singleton pattern.
        /// </summary>
        private void Awake()
        {
            Debug.Log("Awake");
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Validates the provided DialogOptions for correctness before showing a dialog.
        /// </summary>
        /// <param name="options">The dialog options to validate.</param>
        /// <returns>True if the options are valid; otherwise, false.</returns>
        private bool ValidateDialogOptions(DialogOptions options)
        {
            if (options == null)
            {
                Debug.LogError("No options provided for the dialog.");
                AlertDialogResult?.Invoke(null, -1, false, false, false, "No options provided for the dialog.");
                return false;
            }

            if (options.icon != null)
            {
                switch (options.icon.type)
                {
                    case IconConfiguration.IconType.SystemSymbol:
                        if (string.IsNullOrEmpty(options.icon.value))
                        {
                            Debug.LogError("IconConfiguration of type SystemSymbol requires a non-empty value.");
                            AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type SystemSymbol requires a non-empty value.");
                            return false;
                        }

                        if (options.icon.mode == null)
                        {
                            Debug.LogError("IconConfiguration of type SystemSymbol requires a rendering mode.");
                            AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type SystemSymbol requires a rendering mode.");
                            return false;
                        }

                        switch (options.icon.mode)
                        {
                            case IconConfiguration.RenderingMode.Monochrome:
                                break;
                            case IconConfiguration.RenderingMode.Hierarchical:
                                break;
                            case IconConfiguration.RenderingMode.Palette:
                                if (options.icon.colors.Count == 0)
                                {
                                    Debug.LogError("IconConfiguration of type SystemSymbol with Palette mode requires at least one color.");
                                    AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type SystemSymbol with Palette mode requires at least one color.");
                                    return false;
                                }
                                if (options.icon.colors.Count > 3)
                                {
                                    Debug.LogError("IconConfiguration of type SystemSymbol with Palette mode requires at most three colors.");
                                    AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type SystemSymbol with Palette mode requires at most three colors.");
                                    return false;
                                }
                                break;
                            case IconConfiguration.RenderingMode.Multicolor:
                                break;
                        }
                        break;
                    case IconConfiguration.IconType.FilePath:
                        if (string.IsNullOrEmpty(options.icon.value))
                        {
                            Debug.LogError("IconConfiguration of type FilePath requires a non-empty value.");
                            AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type FilePath requires a non-empty value.");
                            return false;
                        }
                        break;
                    case IconConfiguration.IconType.NamedImage:
                        if (string.IsNullOrEmpty(options.icon.value))
                        {
                            Debug.LogError("IconConfiguration of type NamedImage requires a non-empty value.");
                            AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type NamedImage requires a non-empty value.");
                            return false;
                        }
                        break;
                    case IconConfiguration.IconType.AppIcon:
                        break;
                    case IconConfiguration.IconType.SystemImage:
                        if (string.IsNullOrEmpty(options.icon.value))
                        {
                            Debug.LogError("IconConfiguration of type SystemImage requires a non-empty value.");
                            AlertDialogResult?.Invoke(null, -1, false, false, false, "IconConfiguration of type SystemImage requires a non-empty value.");
                            return false;
                        }
                        break;
                }
            }
            return true;
        }

        // The 1.x bridge's callback types. Public, so they stay until the C ABI move decides their fate (stage 3);
        // nothing calls them now.
        /// <summary>
        /// Callback signature for alert dialogs.
        /// </summary>
        /// <param name="buttonTitle">Title of the button pressed.</param>
        /// <param name="buttonIndex">Zero-based index of the pressed button; -1 if an error occurred.</param>
        /// <param name="suppressionButtonState">State of suppression checkbox (true if checked).</param>
        /// <param name="helpButtonPressed">True if the help button was pressed (if present).</param>
        /// <param name="isSuccess">True if the dialog completed successfully; false on internal/native failure.</param>
        /// <param name="errorMessage">Error description when <c>isSuccess == false</c>; otherwise empty or null.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void DialogCallback(string buttonTitle, int buttonIndex, bool suppressionButtonState, bool helpButtonPressed, bool isSuccess, string errorMessage);

        /// <summary>
        /// Callback signature for single file selection dialogs.
        /// </summary>
        /// <param name="filePaths">Pointer to an array (UTF-8 string pointers) of selected file paths.</param>
        /// <param name="fileCount">Number of selected files.</param>
        /// <param name="directoryURL">Directory in which selection occurred.</param>
        /// <param name="isCancelled">True if the user cancelled the panel.</param>
        /// <param name="isSuccess">False only when a native failure occurred.</param>
        /// <param name="errorMessage">Error message when <c>isSuccess == false</c>.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void FileDialogCallback(IntPtr filePaths, int fileCount, string directoryURL, bool isCancelled, bool isSuccess, string errorMessage);

        /// <summary>
        /// Callback signature for multi-file selection dialogs.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void MultiFileDialogCallback(IntPtr filePaths, int fileCount, string directoryURL, bool isCancelled, bool isSuccess, string errorMessage);

        /// <summary>
        /// Callback signature for single folder selection dialogs.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void FolderDialogCallback(IntPtr folderPaths, int folderCount, string directoryURL, bool isCancelled, bool isSuccess, string errorMessage);

        /// <summary>
        /// Callback signature for multi-folder selection dialogs.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void MultiFolderDialogCallback(IntPtr folderPaths, int folderCount, string directoryURL, bool isCancelled, bool isSuccess, string errorMessage);

        /// <summary>
        /// Callback signature for save file dialogs.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void SaveFileDialogCallback(string filePath, int fileCount, string directoryURL, bool isCancelled, bool isSuccess, string errorMessage);

        /// <summary>
        /// Shows a native alert dialog using macOS NSAlert with custom buttons and options.
        /// </summary>
        /// <param name="title">Dialog title (required).</param>
        /// <param name="message">Informative message displayed in the body of the alert.</param>
        /// <param name="buttons">Array of buttons to display in order (must not be null or empty).</param>
        /// <param name="options">Additional configuration such as alert style and suppression button.</param>
        /// <remarks>Result: <see cref="AlertDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowDialog(string title, string? message, DialogButton[] buttons, DialogOptions options)
        {
            Debug.Log($"ShowDialog called with title: {title}, message: {message} buttons: {buttons.Length}, options: {options}");
            if (string.IsNullOrEmpty(title))
            {
                Debug.LogError("Title cannot be null or empty.");
                AlertDialogResult?.Invoke(null, -1, false, false, false, "Title cannot be null or empty.");
                return;
            }

            if (buttons == null || buttons.Length == 0)
            {
                Debug.LogError("No buttons provided for the dialog.");
                AlertDialogResult?.Invoke(null, -1, false, false, false, "No buttons provided for the dialog.");
                return;
            }

            int defaultButtonCount = 0;
            foreach (var button in buttons)
            {
                if (button.isDefault)
                {
                    defaultButtonCount++;
                }
            }
            if (defaultButtonCount > 1)
            {
                Debug.LogError("Multiple default buttons provided for the dialog.");
                AlertDialogResult?.Invoke(null, -1, false, false, false, "Multiple default buttons provided for the dialog.");
                return;
            }

            // 1.x went on after a failed check and showed the alert anyway (MD-23); now the failure is the only result.
            if (!ValidateDialogOptions(options)) return;

            AlertDialogResult?.Invoke(null, -1, false, false, false, UnavailableMessage);
        }

        /// <summary>
        /// Shows a native open file panel allowing a single file selection.
        /// </summary>
        /// <param name="title">Panel title (required).</param>
        /// <param name="message">Optional message displayed under the title.</param>
        /// <param name="allowedContentTypes">Optional UTI / content type filters. Pass null for no filtering; no element may be null.</param>
        /// <param name="directoryPath">Optional initial directory path.</param>
        /// <remarks>Result: <see cref="FileDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowFileDialog(string title, string? message = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowFileDialog called with title: {title}, message: {message}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            FileDialogResult?.Invoke(null, -1, null, false, false, PanelError(nameof(ShowFileDialog), title, allowedContentTypes) ?? UnavailableMessage);
        }

        /// <summary>
        /// Shows a native open file panel allowing multiple file selections.
        /// </summary>
        /// <remarks>Result: <see cref="MultiFileDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowMultiFileDialog(string title, string? message = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowMultiFileDialog called with title: {title}, message: {message}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            MultiFileDialogResult?.Invoke(null, -1, null, false, false, PanelError(nameof(ShowMultiFileDialog), title, allowedContentTypes) ?? UnavailableMessage);
        }

        /// <summary>
        /// Shows a native folder selection panel (single folder).
        /// </summary>
        /// <remarks>Result: <see cref="FolderDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowFolderDialog(string title, string? message = null, string? directoryPath = null)
        {
            Debug.Log($"ShowFolderDialog called with title: {title}, message: {message}, directoryPath: {directoryPath}");
            FolderDialogResult?.Invoke(null, -1, null, false, false, PanelError(nameof(ShowFolderDialog), title, null) ?? UnavailableMessage);
        }

        /// <summary>
        /// Shows a native folder selection panel (multiple folders).
        /// </summary>
        /// <remarks>Result: <see cref="MultiFolderDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowMultiFolderDialog(string title, string? message = null, string? directoryPath = null)
        {
            Debug.Log($"ShowMultiFolderDialog called with title: {title}, message: {message}, directoryPath: {directoryPath}");
            MultiFolderDialogResult?.Invoke(null, -1, null, false, false, PanelError(nameof(ShowMultiFolderDialog), title, null) ?? UnavailableMessage);
        }

        /// <summary>
        /// Shows a native save file panel.
        /// </summary>
        /// <param name="title">Panel title (required).</param>
        /// <param name="message">Optional message.</param>
        /// <param name="defaultFileName">Optional pre-filled file name.</param>
        /// <param name="allowedContentTypes">Optional content type (UTI) filters; no element may be null.</param>
        /// <param name="directoryPath">Optional initial directory path.</param>
        /// <remarks>Result: <see cref="SaveFileDialogResult"/>, once (see the class remarks).</remarks>
        public void ShowSaveFileDialog(string title, string? message = null, string? defaultFileName = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowSaveFileDialog called with title: {title}, message: {message}, defaultFileName: {defaultFileName}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            SaveFileDialogResult?.Invoke(null, -1, null, false, false, PanelError(nameof(ShowSaveFileDialog), title, allowedContentTypes) ?? UnavailableMessage);
        }

        /// <summary>
        /// The C# checks of a panel, or null when it passes them: the title, and no null content type. The
        /// null element gives the message 1.x gave (an <see cref="ArgumentNullException"/> caught as an internal
        /// error while marshalling; MD-25), so the recorded behavior stays the same.
        /// </summary>
        private static string? PanelError(string method, string title, string[]? allowedContentTypes)
        {
            if (string.IsNullOrEmpty(title))
            {
                Debug.LogError("Title cannot be null or empty.");
                return "Title cannot be null or empty.";
            }
            if (allowedContentTypes != null)
            {
                for (int i = 0; i < allowedContentTypes.Length; i++)
                {
                    if (allowedContentTypes[i] != null) continue;
                    var ex = new ArgumentNullException($"allowedContentTypes[{i}] is null.");
                    Debug.LogError($"{method} error: {ex.Message}");
                    return $"Internal error: {ex.Message}";
                }
            }
            return null;
        }
    }
}
#endif
