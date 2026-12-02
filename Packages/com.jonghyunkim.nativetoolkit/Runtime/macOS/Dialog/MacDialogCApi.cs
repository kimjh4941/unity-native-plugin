#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using JonghyunKim.NativeToolkit.Runtime.Dialog;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

    /// <summary>
    /// The bridge to native-toolkit's C ABI for macOS dialogs (<c>Dialog.h</c> in MacLibraryCApi): the request
    /// structs, the <c>extern</c> declarations, and the pure conversions between <see cref="MacDialogManager"/>'s
    /// public API and the C ABI (artifact/macos/dialog, C ABI design).
    /// </summary>
    /// <remarks>
    /// The declarations compile in the Editor too, so the EditMode check compares them with the headers (3-S design
    /// v3, 1.3); they are called on a macOS player only. Reading a result handle is compiled into a macOS player only.
    /// </remarks>
    internal static class MacDialogCApi
    {
        /// <summary>
        /// Which dialog a completion belongs to, passed as <c>user_data</c>: the manager's events are per kind and
        /// carry no per-call state (D-1). Zero is not used.
        /// </summary>
        internal enum Kind
        {
            Alert = 1,
            File = 2,
            MultiFile = 3,
            Folder = 4,
            MultiFolder = 5,
            Save = 6,
        }

        // ntk_dialog_error (Dialog.h).
        internal const int ErrorNone = 0;
        internal const int ErrorInvalidParameter = 1;
        internal const int ErrorNotInitialized = 2;
        internal const int ErrorNotSupported = 3;
        internal const int ErrorUnknown = 4;
        internal const int ErrorOutOfMemory = 5;
        internal const int ErrorCanceled = 6;
        internal const int ErrorCanceledBySystem = 7;
        internal const int ErrorNotForeground = 8;
        internal const int ErrorHostStartFailed = 9;
        internal const int ErrorShowFailed = 10;

        // ntk_dialog_choose.
        internal const int ChooseFiles = 0;
        internal const int ChooseDirectories = 1;

        /// <summary><c>ntk_dialog_result_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ResultCallback(IntPtr userData, ulong requestId, int error, uint systemCode, IntPtr result);

        /// <summary><c>ntk_dialog_help_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void HelpCallback(IntPtr userData, ulong requestId);

        // The structs of Dialog.h (#pragma pack 8). The EditMode tests check every size and offset against
        // native-toolkit's StructLayoutTests.m (F-10).

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct AlertButton
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Title;
            public IntPtr KeyEquivalent;
            public byte IsDefault;
            public byte Reserved1a, Reserved1b, Reserved1c, Reserved1d, Reserved1e, Reserved1f, Reserved1g;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Icon
        {
            public uint StructSize;
            public uint Reserved0;
            public int Kind;
            public int RenderingMode;
            public IntPtr Value;
            public IntPtr Colors;
            public UIntPtr ColorCount;
            public double PointSize;
            public int Weight;
            public int Scale;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct AlertRequest
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Title;
            public IntPtr Message;
            public int Style;
            public byte ShowSuppression;
            public byte Reserved1a, Reserved1b, Reserved1c;
            public IntPtr Buttons;
            public UIntPtr ButtonCount;
            public IntPtr Icon;
            public IntPtr SuppressionTitle;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct OpenPanelRequest
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Title;
            public IntPtr Message;
            public int Choose;
            public byte AllowsMultiple;
            public byte Reserved1a, Reserved1b, Reserved1c;
            public IntPtr AllowedTypes;
            public UIntPtr AllowedTypeCount;
            public IntPtr Directory;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct SavePanelRequest
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Title;
            public IntPtr Message;
            public IntPtr NameField;
            public IntPtr AllowedTypes;
            public UIntPtr AllowedTypeCount;
            public IntPtr Directory;
        }

        // The functions of Dialog.h this package uses (D-16). The callbacks are passed as function pointers of
        // static delegates (D-2); release and out_request_id are always NULL (D-1).

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_dialog_show_alert_async(ref AlertRequest request, IntPtr help, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_dialog_show_open_panel_async(ref OpenPanelRequest request, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_dialog_show_save_panel_async(ref SavePanelRequest request, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_dialog_result_button_index(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_dialog_result_button_title(IntPtr result, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_dialog_result_suppression_checked(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_dialog_result_path_count(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_dialog_result_path_at(IntPtr result, UIntPtr index, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_dialog_result_directory(IntPtr result, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_dialog_result_save_path(IntPtr result, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_dialog_result_free(IntPtr result);

        /// <summary>
        /// A completion read out of the native result handle in the callback, so the handle is freed there and only
        /// managed values travel to the next Update (D-11).
        /// </summary>
        internal sealed class Answer
        {
            internal Kind Kind { get; }
            internal int Error { get; }
            internal int ButtonIndex { get; }
            internal string? ButtonTitle { get; }
            internal bool SuppressionChecked { get; }
            internal string[] Paths { get; }
            internal string? Directory { get; }
            internal string? SavePath { get; }

            internal Answer(Kind kind, int error, int buttonIndex = -1, string? buttonTitle = null, bool suppressionChecked = false,
                string[]? paths = null, string? directory = null, string? savePath = null)
            {
                Kind = kind;
                Error = error;
                ButtonIndex = buttonIndex;
                ButtonTitle = buttonTitle;
                SuppressionChecked = suppressionChecked;
                Paths = paths ?? Array.Empty<string>();
                Directory = directory;
                SavePath = savePath;
            }
        }

        /// <summary>The 1.x native function each kind replaces; messages keep the "Failed to &lt;function&gt;:" form (D-10).</summary>
        internal static string MethodName(Kind kind) => kind switch
        {
            Kind.Alert => "showDialog",
            Kind.File => "showFileDialog",
            Kind.MultiFile => "showMultiFileDialog",
            Kind.Folder => "showFolderDialog",
            Kind.MultiFolder => "showMultiFolderDialog",
            Kind.Save => "showSaveFileDialog",
            _ => kind.ToString(),
        };

        /// <summary>The event each kind raises, as 1.x named it in its "callback error" log (D-11).</summary>
        internal static string EventName(Kind kind) => kind switch
        {
            Kind.Alert => "AlertDialogResult",
            Kind.File => "FileDialogResult",
            Kind.MultiFile => "MultiFileDialogResult",
            Kind.Folder => "FolderDialogResult",
            Kind.MultiFolder => "MultiFolderDialogResult",
            Kind.Save => "SaveFileDialogResult",
            _ => kind.ToString(),
        };

        /// <summary>The <c>ntk_dialog_error</c> name of a value, or the number when it is not one.</summary>
        internal static string ErrorName(int error) => error switch
        {
            ErrorNone => "NONE",
            ErrorInvalidParameter => "INVALID_PARAMETER",
            ErrorNotInitialized => "NOT_INITIALIZED",
            ErrorNotSupported => "NOT_SUPPORTED",
            ErrorUnknown => "UNKNOWN",
            ErrorOutOfMemory => "OUT_OF_MEMORY",
            ErrorCanceled => "CANCELED",
            ErrorCanceledBySystem => "CANCELED_BY_SYSTEM",
            ErrorNotForeground => "NOT_FOREGROUND",
            ErrorHostStartFailed => "HOST_START_FAILED",
            ErrorShowFailed => "SHOW_FAILED",
            _ => error.ToString(),
        };

        /// <summary>D-10 (a): the C ABI cannot be used (the Editor, or a player without it).</summary>
        internal static string NativeUnavailableMessage(Kind kind) =>
            $"Failed to {MethodName(kind)}: the native library is not available.";

        /// <summary>D-10 (b): the C ABI rejected the request (no completion comes).</summary>
        internal static string EntryFailureMessage(Kind kind, int error) =>
            $"Failed to {MethodName(kind)}: the request was rejected ({ErrorName(error)}).";

        /// <summary>D-13: an accepted request that completed with an error.</summary>
        internal static string CompletionFailureMessage(Kind kind, int error)
        {
            string reason = error switch
            {
                ErrorNotForeground => "the app is not in the foreground.",
                ErrorShowFailed => "the dialog could not be shown.",
                ErrorCanceledBySystem => "the dialog was closed by the system.",
                ErrorCanceled => "the dialog was canceled.",
                ErrorInvalidParameter => "the request was invalid.",
                _ => $"{ErrorName(error)}.",
            };
            return $"Failed to {MethodName(kind)}: {reason}";
        }

        // ── The C# checks (1.x's messages and order, then D-4 (c), (d)) ─────────

        internal const string TitleRequired = "Title cannot be null or empty.";
        internal const string NoButtons = "No buttons provided for the dialog.";
        internal const string MultipleDefaults = "Multiple default buttons provided for the dialog.";
        internal const string NoOptions = "No options provided for the dialog.";
        internal const string UnknownAlertStyle = "Unknown alert style.";
        internal const string IconSizeInvalid = "IconConfiguration size must be a positive number.";

        /// <summary>D-4 (d): an enum field of the icon holds a value its enum does not define.</summary>
        internal static string IconUndefined(string field) => $"IconConfiguration has an undefined {field} value.";

        /// <summary>
        /// The message for alert options that fail a check, or <see langword="null"/>. 1.x's checks come first with
        /// its messages; the Palette count is of the colors passed (null ones dropped, R2-3); then the values the C
        /// ABI would reject at its entry (D-4 (c), (d)): an undefined style or icon enum value (native-toolkit up to
        /// b9eabeb2 even crashed on a negative weight) and a size that is negative or not finite.
        /// </summary>
        internal static string? CheckOptions(DialogOptions? options)
        {
            if (options == null) return NoOptions;
            if (!Enum.IsDefined(typeof(DialogOptions.AlertStyle), options.alertStyle)) return UnknownAlertStyle;

            IconConfiguration? icon = options.icon;
            if (icon == null) return null;
            if (!Enum.IsDefined(typeof(IconConfiguration.IconType), icon.type)) return IconUndefined("type");
            switch (icon.type)
            {
                case IconConfiguration.IconType.SystemSymbol:
                    if (string.IsNullOrEmpty(icon.value)) return "IconConfiguration of type SystemSymbol requires a non-empty value.";
                    if (icon.mode == null) return "IconConfiguration of type SystemSymbol requires a rendering mode.";
                    if (icon.mode == IconConfiguration.RenderingMode.Palette)
                    {
                        int colors = Colors(icon).Length;
                        if (colors == 0) return "IconConfiguration of type SystemSymbol with Palette mode requires at least one color.";
                        if (colors > 3) return "IconConfiguration of type SystemSymbol with Palette mode requires at most three colors.";
                    }
                    break;
                case IconConfiguration.IconType.FilePath:
                    if (string.IsNullOrEmpty(icon.value)) return "IconConfiguration of type FilePath requires a non-empty value.";
                    break;
                case IconConfiguration.IconType.NamedImage:
                    if (string.IsNullOrEmpty(icon.value)) return "IconConfiguration of type NamedImage requires a non-empty value.";
                    break;
                case IconConfiguration.IconType.SystemImage:
                    if (string.IsNullOrEmpty(icon.value)) return "IconConfiguration of type SystemImage requires a non-empty value.";
                    break;
            }
            if (icon.mode.HasValue && !Enum.IsDefined(typeof(IconConfiguration.RenderingMode), icon.mode.Value)) return IconUndefined("mode");
            if (icon.weight.HasValue && !Enum.IsDefined(typeof(IconConfiguration.Weight), icon.weight.Value)) return IconUndefined("weight");
            if (icon.scale.HasValue && !Enum.IsDefined(typeof(IconConfiguration.Scale), icon.scale.Value)) return IconUndefined("scale");
            if (icon.size.HasValue && (icon.size.Value < 0 || float.IsNaN(icon.size.Value) || float.IsInfinity(icon.size.Value))) return IconSizeInvalid;
            return null;
        }

        /// <summary>
        /// The message for an alert's title and buttons that fail a check, or <see langword="null"/>: the title, then
        /// no buttons (null included, D-4 (a)), then more than one default button. Null buttons do not count.
        /// </summary>
        internal static string? CheckAlert(string? title, DialogButton[]? buttons)
        {
            if (string.IsNullOrEmpty(title)) return TitleRequired;
            if (buttons == null || buttons.Length == 0) return NoButtons;
            int defaults = 0;
            foreach (DialogButton? button in buttons)
            {
                if (button != null && button.isDefault) defaults++;
            }
            return defaults > 1 ? MultipleDefaults : null;
        }

        /// <summary>
        /// The message for a panel that fails a check, or <see langword="null"/>: the title, then a null content type,
        /// with the message 1.x gave (an <see cref="ArgumentNullException"/> caught as an internal error while
        /// marshalling; MD-25, D-9).
        /// </summary>
        internal static string? CheckPanel(string? title, string[]? allowedContentTypes)
        {
            if (string.IsNullOrEmpty(title)) return TitleRequired;
            if (allowedContentTypes == null) return null;
            for (int i = 0; i < allowedContentTypes.Length; i++)
            {
                if (allowedContentTypes[i] == null)
                    return $"Internal error: {new ArgumentNullException($"allowedContentTypes[{i}] is null.").Message}";
            }
            return null;
        }

        // ── Requests ─────────────────────────────────────────────────────────────

        /// <summary>
        /// The buttons the alert shows: a button without a title is dropped, as 1.x did, so the answer's index counts
        /// in the order of the rest (D-4 (b)).
        /// </summary>
        internal static DialogButton[] ShownButtons(DialogButton[] buttons)
        {
            var shown = new List<DialogButton>(buttons.Length);
            foreach (DialogButton? button in buttons)
            {
                if (button?.title != null) shown.Add(button);
            }
            return shown.ToArray();
        }

        /// <summary>The style of <see cref="DialogOptions.AlertStyle"/>: the same order as <c>ntk_dialog_style</c>.</summary>
        internal static int Style(DialogOptions.AlertStyle style) => (int)style;

        /// <summary>The <c>ntk_dialog_icon_kind</c> of an icon type: <see cref="IconConfiguration.IconType"/> in order from 1 (D-17).</summary>
        internal static int IconKind(IconConfiguration.IconType type) => (int)type + 1;

        /// <summary>An optional enum value in order from 1, or 0 (the default) for null (D-17).</summary>
        internal static int FromOne<T>(T? value) where T : struct, Enum => value.HasValue ? Convert.ToInt32(value.Value) + 1 : 0;

        /// <summary>
        /// The key equivalent passed for the button at <paramref name="index"/> of the shown buttons: null stays NULL,
        /// AppKit's default (D-6), except the first button's when a later one has Return (a default button, or "\r"):
        /// "" keeps AppKit from giving the first button Return as well (R-1, R2-1).
        /// </summary>
        internal static string? KeyEquivalent(DialogButton[] buttons, int index)
        {
            string? key = buttons[index].keyEquivalent;
            if (key != null || index != 0) return key;
            for (int i = 1; i < buttons.Length; i++)
            {
                // MacLibrary gives a default button Return whatever its key equivalent (AlertPresenter.swift 76-83),
                // and a caller can set isDefault or keyEquivalent after the constructor (implementation review v1, R-1).
                if (buttons[i].isDefault || buttons[i].keyEquivalent == "\r") return "";
            }
            return null;
        }

        /// <summary>
        /// The alert request. <paramref name="buttons"/> are the shown buttons (<see cref="ShownButtons"/>); the
        /// suppression title goes only with the checkbox (D-5); key equivalents as <see cref="KeyEquivalent"/>.
        /// </summary>
        internal static AlertRequest BuildAlert(string title, string? message, DialogButton[] buttons, DialogOptions options, List<IntPtr> allocated)
        {
            int buttonSize = Marshal.SizeOf<AlertButton>();
            IntPtr array = MacNativeToolkitCApi.Alloc(buttonSize * Math.Max(buttons.Length, 1), allocated);
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = new AlertButton
                {
                    StructSize = (uint)buttonSize,
                    Title = MacNativeToolkitCApi.AllocUtf8(buttons[i].title, allocated),
                    KeyEquivalent = MacNativeToolkitCApi.AllocUtf8(KeyEquivalent(buttons, i), allocated),
                    IsDefault = buttons[i].isDefault ? (byte)1 : (byte)0,
                };
                Marshal.StructureToPtr(button, array + i * buttonSize, false);
            }

            return new AlertRequest
            {
                StructSize = (uint)Marshal.SizeOf<AlertRequest>(),
                Title = MacNativeToolkitCApi.AllocUtf8(title, allocated),
                Message = MacNativeToolkitCApi.AllocUtf8(message, allocated),
                Style = Style(options.alertStyle),
                ShowSuppression = options.showsSuppressionButton ? (byte)1 : (byte)0,
                Buttons = array,
                ButtonCount = new UIntPtr((uint)buttons.Length),
                Icon = options.icon == null ? IntPtr.Zero : AllocIcon(options.icon, allocated),
                SuppressionTitle = options.showsSuppressionButton
                    ? MacNativeToolkitCApi.AllocUtf8(options.suppressionButtonTitle, allocated)
                    : IntPtr.Zero,
            };
        }

        /// <summary>The colors passed: a null list is empty, and a null color is dropped (D-4 (c), R-12).</summary>
        internal static string[] Colors(IconConfiguration icon)
        {
            var colors = new List<string>();
            if (icon.colors == null) return colors.ToArray();
            foreach (string? color in icon.colors)
            {
                if (color != null) colors.Add(color);
            }
            return colors.ToArray();
        }

        /// <summary>The icon struct in unmanaged memory (D-17). Its values are checked before (D-4 (c), (d)).</summary>
        internal static IntPtr AllocIcon(IconConfiguration icon, List<IntPtr> allocated)
        {
            int size = Marshal.SizeOf<Icon>();
            string[] colors = Colors(icon);
            var value = new Icon
            {
                StructSize = (uint)size,
                Kind = IconKind(icon.type),
                RenderingMode = FromOne(icon.mode),
                Value = MacNativeToolkitCApi.AllocUtf8(icon.value, allocated),
                Colors = colors.Length == 0 ? IntPtr.Zero : MacNativeToolkitCApi.AllocStringArray(colors, allocated),
                ColorCount = new UIntPtr((uint)colors.Length),
                PointSize = icon.size ?? 0,
                Weight = FromOne(icon.weight),
                Scale = FromOne(icon.scale),
            };
            IntPtr pointer = MacNativeToolkitCApi.Alloc(size, allocated);
            Marshal.StructureToPtr(value, pointer, false);
            return pointer;
        }

        /// <summary>An empty directory is passed as NULL, the panel's default, as 1.x did (D-8).</summary>
        internal static IntPtr AllocDirectory(string? directoryPath, List<IntPtr> allocated) =>
            string.IsNullOrEmpty(directoryPath) ? IntPtr.Zero : MacNativeToolkitCApi.AllocUtf8(directoryPath, allocated);

        private static (IntPtr Array, UIntPtr Count) AllocTypes(string[]? types, List<IntPtr> allocated) =>
            types == null || types.Length == 0
                ? (IntPtr.Zero, UIntPtr.Zero)
                : (MacNativeToolkitCApi.AllocStringArray(types, allocated), new UIntPtr((uint)types.Length));

        /// <summary>The open panel of a kind (File, MultiFile, Folder, MultiFolder).</summary>
        internal static OpenPanelRequest BuildOpenPanel(Kind kind, string title, string? message, string[]? allowedTypes, string? directoryPath,
            List<IntPtr> allocated)
        {
            (IntPtr types, UIntPtr count) = AllocTypes(allowedTypes, allocated);
            return new OpenPanelRequest
            {
                StructSize = (uint)Marshal.SizeOf<OpenPanelRequest>(),
                Title = MacNativeToolkitCApi.AllocUtf8(title, allocated),
                Message = MacNativeToolkitCApi.AllocUtf8(message, allocated),
                Choose = kind == Kind.Folder || kind == Kind.MultiFolder ? ChooseDirectories : ChooseFiles,
                AllowsMultiple = kind == Kind.MultiFile || kind == Kind.MultiFolder ? (byte)1 : (byte)0,
                AllowedTypes = types,
                AllowedTypeCount = count,
                Directory = AllocDirectory(directoryPath, allocated),
            };
        }

        internal static SavePanelRequest BuildSavePanel(string title, string? message, string? nameField, string[]? allowedTypes, string? directoryPath,
            List<IntPtr> allocated)
        {
            (IntPtr types, UIntPtr count) = AllocTypes(allowedTypes, allocated);
            return new SavePanelRequest
            {
                StructSize = (uint)Marshal.SizeOf<SavePanelRequest>(),
                Title = MacNativeToolkitCApi.AllocUtf8(title, allocated),
                Message = MacNativeToolkitCApi.AllocUtf8(message, allocated),
                NameField = MacNativeToolkitCApi.AllocUtf8(nameField, allocated),
                AllowedTypes = types,
                AllowedTypeCount = count,
                Directory = AllocDirectory(directoryPath, allocated),
            };
        }

        // ── Event arguments (D-12, D-13) ─────────────────────────────────────────

        internal static (string? title, int index, bool suppression, bool help, bool isSuccess, string? error) ToAlertArgs(Answer answer) =>
            answer.Error == ErrorNone
                ? (answer.ButtonTitle, answer.ButtonIndex, answer.SuppressionChecked, false, true, null)
                : (null, -1, false, false, false, CompletionFailureMessage(answer.Kind, answer.Error));

        /// <summary>The arguments of a help press: 1.x's shape (D-7).</summary>
        internal static (string? title, int index, bool suppression, bool help, bool isSuccess, string? error) HelpArgs() =>
            (null, -1, false, true, true, null);

        /// <summary>An open panel: closed without choosing is 1.x's cancel, count -1 and null paths and directory (D-12).</summary>
        internal static (string[]? paths, int count, string? directory, bool cancelled, bool isSuccess, string? error) ToOpenPanelArgs(Answer answer)
        {
            if (answer.Error != ErrorNone)
                return (null, -1, null, false, false, CompletionFailureMessage(answer.Kind, answer.Error));
            if (answer.Paths.Length == 0)
                return (null, -1, null, true, true, null);
            return (answer.Paths, answer.Paths.Length, answer.Directory, false, true, null);
        }

        /// <summary>A save panel: no path is 1.x's cancel (D-12).</summary>
        internal static (string? path, int count, string? directory, bool cancelled, bool isSuccess, string? error) ToSavePanelArgs(Answer answer)
        {
            if (answer.Error != ErrorNone)
                return (null, -1, null, false, false, CompletionFailureMessage(answer.Kind, answer.Error));
            if (answer.SavePath == null)
                return (null, -1, null, true, true, null);
            return (answer.SavePath, 1, answer.Directory, false, true, null);
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        /// <summary>Reads a completion into an <see cref="Answer"/>. The caller frees the handle.</summary>
        internal static Answer ReadAnswer(Kind kind, int error, IntPtr result)
        {
            if (error != ErrorNone || result == IntPtr.Zero)
                return new Answer(kind, error == ErrorNone ? ErrorUnknown : error);

            switch (kind)
            {
                case Kind.Alert:
                    return new Answer(kind, error,
                        buttonIndex: ntk_dialog_result_button_index(result),
                        buttonTitle: Read(ntk_dialog_result_button_title(result, out UIntPtr titleSize), titleSize),
                        suppressionChecked: ntk_dialog_result_suppression_checked(result) == 1);
                case Kind.Save:
                    return new Answer(kind, error,
                        directory: Read(ntk_dialog_result_directory(result, out UIntPtr saveDirSize), saveDirSize),
                        savePath: Read(ntk_dialog_result_save_path(result, out UIntPtr pathSize), pathSize));
                default:
                    ulong count = ntk_dialog_result_path_count(result).ToUInt64();
                    var paths = new List<string>();
                    for (ulong i = 0; i < count; i++)
                    {
                        string? path = Read(ntk_dialog_result_path_at(result, new UIntPtr(i), out UIntPtr size), size);
                        if (path != null) paths.Add(path);
                    }
                    return new Answer(kind, error, paths: paths.ToArray(),
                        directory: Read(ntk_dialog_result_directory(result, out UIntPtr dirSize), dirSize));
            }
        }

        private static string? Read(IntPtr data, UIntPtr size) => MacNativeToolkitCApi.ReadUtf8OrNull(data, size);
#endif
    }
}
#endif
