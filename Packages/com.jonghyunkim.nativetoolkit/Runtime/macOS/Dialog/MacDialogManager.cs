#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    using UnityEngine;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using System;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    using AOT;
#endif
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

    using JonghyunKim.NativeToolkit.Runtime.Dialog;
    /// <summary>
    /// Singleton manager for macOS native dialog operations using Unity's native plugin interface.
    /// Provides a Unity-friendly API for showing various types of macOS native dialogs including
    /// alert dialogs, file selection dialogs, folder selection dialogs, and save dialogs.
    /// Results come through events.
    /// </summary>
    /// <remarks>
    /// Calls native-toolkit's C ABI 2.0.0 (<c>Dialog.h</c>; artifact/macos/dialog, C ABI design v3). Each
    /// <c>Show*</c> runs its C# checks first; a failed check, a C ABI that cannot be used (the Editor, or a player
    /// without it) and a rejected request raise the event once, within the call. An accepted request raises it once,
    /// on a later Update, from the manager that asked. Help presses raise <see cref="AlertDialogResult"/> with
    /// <c>helpButtonPressed</c> true and leave the alert open. The class compiles in every Editor, so it can be tested
    /// whatever the build target; the native calls are made on a macOS player only.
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

        // The accepted calls, by the number passed as user_data (D-1).
        private static readonly MacDialogCalls s_calls = new();

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // Static delegates for the C ABI: their function pointers stay valid for the process (D-2; 1.x passed closures
        // the GC could collect while a dialog was open, K-1).
        private static readonly MacDialogCApi.ResultCallback s_onResult = OnResult;
        private static readonly MacDialogCApi.HelpCallback s_onHelp = OnHelp;
        private static readonly IntPtr s_onResultPointer = Marshal.GetFunctionPointerForDelegate(s_onResult);
        private static readonly IntPtr s_onHelpPointer = Marshal.GetFunctionPointerForDelegate(s_onHelp);
#endif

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

        // The 1.x bridge's callback types. Public, so they stay until stage 4 decides their fate; the C ABI does not use
        // them (design v3, 6).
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
        /// <param name="buttons">Buttons to display in order (at least one; a button without a title is not shown).</param>
        /// <param name="options">Alert style, help and suppression buttons, and icon.</param>
        /// <remarks>Result: <see cref="AlertDialogResult"/> (see the class remarks).</remarks>
        public void ShowDialog(string title, string? message, DialogButton[] buttons, DialogOptions options)
        {
            Debug.Log($"ShowDialog called with title: {title}, message: {message} buttons: {buttons?.Length.ToString() ?? "null"}, options: {options}");
            string? error = MacDialogCApi.CheckAlert(title, buttons) ?? MacDialogCApi.CheckOptions(options);
            DialogButton[] shown = error == null ? MacDialogCApi.ShownButtons(buttons!) : Array.Empty<DialogButton>();
            if (error == null && shown.Length == 0) error = MacDialogCApi.NoButtons;
            if (error != null)
            {
                Debug.LogError(error);
                RaiseAlert(null, -1, false, false, false, error);
                return;
            }

            ShowNative(MacDialogCApi.Kind.Alert, (allocated, userData) =>
            {
                MacDialogCApi.AlertRequest request = MacDialogCApi.BuildAlert(title, message, shown, options, allocated);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return MacDialogCApi.ntk_dialog_show_alert_async(ref request, options.showsHelp ? s_onHelpPointer : IntPtr.Zero,
                    s_onResultPointer, userData, IntPtr.Zero, IntPtr.Zero);
#else
                return MacDialogCApi.ErrorNotSupported;
#endif
            });
        }

        /// <summary>
        /// Shows a native open file panel allowing a single file selection.
        /// </summary>
        /// <param name="title">Panel title (required).</param>
        /// <param name="message">Optional message displayed under the title.</param>
        /// <param name="allowedContentTypes">Optional filename extensions to filter by (for example "txt"); null for no
        /// filtering. No element may be null.</param>
        /// <param name="directoryPath">Optional initial directory; null or empty for the panel's default.</param>
        /// <remarks>Result: <see cref="FileDialogResult"/> (see the class remarks).</remarks>
        public void ShowFileDialog(string title, string? message = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowFileDialog called with title: {title}, message: {message}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            ShowOpenPanel(MacDialogCApi.Kind.File, title, message, allowedContentTypes, directoryPath);
        }

        /// <summary>
        /// Shows a native open file panel allowing multiple file selections.
        /// </summary>
        /// <remarks>As <see cref="ShowFileDialog"/>. Result: <see cref="MultiFileDialogResult"/>.</remarks>
        public void ShowMultiFileDialog(string title, string? message = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowMultiFileDialog called with title: {title}, message: {message}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            ShowOpenPanel(MacDialogCApi.Kind.MultiFile, title, message, allowedContentTypes, directoryPath);
        }

        /// <summary>
        /// Shows a native folder selection panel (single folder).
        /// </summary>
        /// <remarks>Result: <see cref="FolderDialogResult"/> (see the class remarks).</remarks>
        public void ShowFolderDialog(string title, string? message = null, string? directoryPath = null)
        {
            Debug.Log($"ShowFolderDialog called with title: {title}, message: {message}, directoryPath: {directoryPath}");
            ShowOpenPanel(MacDialogCApi.Kind.Folder, title, message, null, directoryPath);
        }

        /// <summary>
        /// Shows a native folder selection panel (multiple folders).
        /// </summary>
        /// <remarks>Result: <see cref="MultiFolderDialogResult"/> (see the class remarks).</remarks>
        public void ShowMultiFolderDialog(string title, string? message = null, string? directoryPath = null)
        {
            Debug.Log($"ShowMultiFolderDialog called with title: {title}, message: {message}, directoryPath: {directoryPath}");
            ShowOpenPanel(MacDialogCApi.Kind.MultiFolder, title, message, null, directoryPath);
        }

        /// <summary>
        /// Shows a native save file panel.
        /// </summary>
        /// <param name="title">Panel title (required).</param>
        /// <param name="message">Optional message.</param>
        /// <param name="defaultFileName">Optional pre-filled file name.</param>
        /// <param name="allowedContentTypes">Optional filename extensions; no element may be null.</param>
        /// <param name="directoryPath">Optional initial directory; null or empty for the panel's default.</param>
        /// <remarks>Result: <see cref="SaveFileDialogResult"/> (see the class remarks).</remarks>
        public void ShowSaveFileDialog(string title, string? message = null, string? defaultFileName = null, string[]? allowedContentTypes = null, string? directoryPath = null)
        {
            var allowedContentTypesList = allowedContentTypes != null ? string.Join(", ", allowedContentTypes) : "null";
            Debug.Log($"ShowSaveFileDialog called with title: {title}, message: {message}, defaultFileName: {defaultFileName}, allowedContentTypes: {allowedContentTypesList}, directoryPath: {directoryPath}");
            string? error = MacDialogCApi.CheckPanel(title, allowedContentTypes);
            if (error != null)
            {
                Debug.LogError(error);
                RaiseSave(null, -1, null, false, false, error);
                return;
            }

            ShowNative(MacDialogCApi.Kind.Save, (allocated, userData) =>
            {
                MacDialogCApi.SavePanelRequest request = MacDialogCApi.BuildSavePanel(title, message, defaultFileName, allowedContentTypes, directoryPath, allocated);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return MacDialogCApi.ntk_dialog_show_save_panel_async(ref request, s_onResultPointer, userData, IntPtr.Zero, IntPtr.Zero);
#else
                return MacDialogCApi.ErrorNotSupported;
#endif
            });
        }

        private void ShowOpenPanel(MacDialogCApi.Kind kind, string title, string? message, string[]? allowedContentTypes, string? directoryPath)
        {
            string? error = MacDialogCApi.CheckPanel(title, allowedContentTypes);
            if (error != null)
            {
                Debug.LogError(error);
                RaiseOpen(kind, null, -1, null, false, false, error);
                return;
            }

            ShowNative(kind, (allocated, userData) =>
            {
                MacDialogCApi.OpenPanelRequest request = MacDialogCApi.BuildOpenPanel(kind, title, message, allowedContentTypes, directoryPath, allocated);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return MacDialogCApi.ntk_dialog_show_open_panel_async(ref request, s_onResultPointer, userData, IntPtr.Zero, IntPtr.Zero);
#else
                return MacDialogCApi.ErrorNotSupported;
#endif
            });
        }

        /// <summary>
        /// Passes a request to the C ABI (D-1, D-10). A C ABI that cannot be used raises the kind's event once, within
        /// the call; otherwise <see cref="Submit"/>.
        /// </summary>
        private void ShowNative(MacDialogCApi.Kind kind, Func<List<IntPtr>, IntPtr, int> show)
        {
            if (!MacNativeToolkitCApi.IsAvailable)
            {
                RaiseFailure(kind, MacDialogCApi.NativeUnavailableMessage(kind));
                return;
            }
            Submit(kind, show);
        }

        /// <summary>
        /// Registers the call, builds and calls through <paramref name="show"/> (the C ABI on a player, a fake in the
        /// tests), and frees what was allocated when it returns. A rejection or an exception drops the call and raises
        /// the kind's event once, within the call, after everything else: a subscriber's exception leaves to the caller
        /// and is never taken for a failure of the request (implementation review v1, Codex C-1, R-2).
        /// </summary>
        internal void Submit(MacDialogCApi.Kind kind, Func<List<IntPtr>, IntPtr, int> show)
        {
            var allocated = new List<IntPtr>();
            long number = s_calls.Add(this, kind);
            string? failure = null;
            try
            {
                int error = show(allocated, new IntPtr(number));
                if (error != MacDialogCApi.ErrorNone)
                {
                    s_calls.Remove(number);
                    failure = MacDialogCApi.EntryFailureMessage(kind, error);
                    Debug.LogError(failure);
                }
            }
            catch (Exception ex)
            {
                // show returns the C ABI's answer last, so an exception means the request was not accepted.
                s_calls.Remove(number);
                Debug.LogError($"{MacDialogCApi.MethodName(kind)} error: {ex.Message}");
                failure = $"Internal error: {ex.Message}";
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
            if (failure != null) RaiseFailure(kind, failure);
        }

        // ── Raising the events ───────────────────────────────────────────────────

        private void RaiseAlert(string? title, int index, bool suppression, bool help, bool isSuccess, string? error) =>
            AlertDialogResult?.Invoke(title, index, suppression, help, isSuccess, error);

        private void RaiseOpen(MacDialogCApi.Kind kind, string[]? paths, int count, string? directory, bool cancelled, bool isSuccess, string? error)
        {
            switch (kind)
            {
                case MacDialogCApi.Kind.File: FileDialogResult?.Invoke(paths, count, directory, cancelled, isSuccess, error); break;
                case MacDialogCApi.Kind.MultiFile: MultiFileDialogResult?.Invoke(paths, count, directory, cancelled, isSuccess, error); break;
                case MacDialogCApi.Kind.Folder: FolderDialogResult?.Invoke(paths, count, directory, cancelled, isSuccess, error); break;
                case MacDialogCApi.Kind.MultiFolder: MultiFolderDialogResult?.Invoke(paths, count, directory, cancelled, isSuccess, error); break;
            }
        }

        private void RaiseSave(string? path, int count, string? directory, bool cancelled, bool isSuccess, string? error) =>
            SaveFileDialogResult?.Invoke(path, count, directory, cancelled, isSuccess, error);

        /// <summary>A failure within the call: the kind's event with 1.x's failure shape (D-10).</summary>
        private void RaiseFailure(MacDialogCApi.Kind kind, string error)
        {
            switch (kind)
            {
                case MacDialogCApi.Kind.Alert: RaiseAlert(null, -1, false, false, false, error); break;
                case MacDialogCApi.Kind.Save: RaiseSave(null, -1, null, false, false, error); break;
                default: RaiseOpen(kind, null, -1, null, false, false, error); break;
            }
        }

        /// <summary>
        /// Raises the event of a completion (D-12, D-13). A subscriber's exception is logged with 1.x's message and does
        /// not leave (D-11). Internal so that EditMode checks the kind-to-event table.
        /// </summary>
        internal void Raise(MacDialogCApi.Answer answer)
        {
            try
            {
                switch (answer.Kind)
                {
                    case MacDialogCApi.Kind.Alert:
                        var alert = MacDialogCApi.ToAlertArgs(answer);
                        RaiseAlert(alert.title, alert.index, alert.suppression, alert.help, alert.isSuccess, alert.error);
                        break;
                    case MacDialogCApi.Kind.Save:
                        var save = MacDialogCApi.ToSavePanelArgs(answer);
                        RaiseSave(save.path, save.count, save.directory, save.cancelled, save.isSuccess, save.error);
                        break;
                    default:
                        var open = MacDialogCApi.ToOpenPanelArgs(answer);
                        RaiseOpen(answer.Kind, open.paths, open.count, open.directory, open.cancelled, open.isSuccess, open.error);
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"{MacDialogCApi.EventName(answer.Kind)} callback error: {ex.Message}");
            }
        }

        /// <summary>A help press: <see cref="AlertDialogResult"/> in 1.x's shape (D-7).</summary>
        internal void RaiseHelp()
        {
            try
            {
                var help = MacDialogCApi.HelpArgs();
                RaiseAlert(help.title, help.index, help.suppression, help.help, help.isSuccess, help.error);
            }
            catch (Exception ex)
            {
                Debug.LogError($"AlertDialogResult callback error: {ex.Message}");
            }
        }

        /// <summary>The calls waiting for their completion (EditMode).</summary>
        internal static MacDialogCalls Calls => s_calls;

        /// <summary>
        /// A completion (D-1, D-11): takes the call of <paramref name="number"/>, reads its answer with
        /// <paramref name="read"/> (given the kind), and raises the event of the manager that asked on the next Update.
        /// A number the table does not hold is logged and dropped. Internal so that the Editor's PlayMode checks the
        /// timing without the C ABI (implementation review v1, Codex C-5).
        /// </summary>
        internal static void Complete(long number, Func<MacDialogCApi.Kind, MacDialogCApi.Answer> read)
        {
            if (!s_calls.TryTake(number, out MacDialogCalls.Call call))
            {
                Debug.LogWarning($"[MacDialogManager] A completion for an unknown call ({number}) was dropped.");
                return;
            }
            MacDialogCApi.Answer answer;
            try
            {
                answer = read(call.Kind);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MacDialogManager] Could not read a result: {ex.Message}");
                answer = new MacDialogCApi.Answer(call.Kind, MacDialogCApi.ErrorUnknown);
            }
            var owner = (MacDialogManager)call.Owner;
            UnityMainThreadDispatcher.Instance.Enqueue(() => owner.Raise(answer));
        }

        /// <summary>A help press of the call of <paramref name="number"/>: on the next Update (D-7).</summary>
        internal static void HelpPressed(long number)
        {
            if (!s_calls.TryPeek(number, out MacDialogCalls.Call call)) return;
            var owner = (MacDialogManager)call.Owner;
            UnityMainThreadDispatcher.Instance.Enqueue(owner.RaiseHelp);
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        /// <summary>
        /// <c>ntk_dialog_result_fn</c>, on the main thread (D-11): reads the result, frees it, and raises the event of
        /// the manager that asked on the next Update. Nothing leaves to C.
        /// </summary>
        [MonoPInvokeCallback(typeof(MacDialogCApi.ResultCallback))]
        private static void OnResult(IntPtr userData, ulong requestId, int error, uint systemCode, IntPtr result)
        {
            try
            {
                Complete(userData.ToInt64(), kind => MacDialogCApi.ReadAnswer(kind, error, result));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MacDialogManager] {nameof(OnResult)}: {ex.Message}");
            }
            finally
            {
                // Read in Complete before this; freed here whatever happened, so nothing of it leaks (D-11).
                if (result != IntPtr.Zero) MacDialogCApi.ntk_dialog_result_free(result);
            }
        }

        /// <summary><c>ntk_dialog_help_fn</c>, on the main thread while the alert is open (D-7).</summary>
        [MonoPInvokeCallback(typeof(MacDialogCApi.HelpCallback))]
        private static void OnHelp(IntPtr userData, ulong requestId)
        {
            try
            {
                HelpPressed(userData.ToInt64());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MacDialogManager] {nameof(OnHelp)}: {ex.Message}");
            }
        }
#endif
    }
}
#endif
