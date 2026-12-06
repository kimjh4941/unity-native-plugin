#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

    /// <summary>
    /// The bridge to native-toolkit's C ABI for the macOS clipboard (<c>Clipboard.h</c> in MacLibraryCApi): the
    /// structs, the callback types, the <c>extern</c> declarations, and the pure conversions between
    /// <see cref="MacClipboardManager"/>'s public API and the C ABI (artifact/macos/clipboard, C ABI design v5).
    /// </summary>
    /// <remarks>
    /// The declarations compile in the Editor too, so the EditMode check compares them with the headers (3-S design
    /// v3, 1.3); they are called on a macOS player only. Everything else here is pure and tested in EditMode (D-10).
    /// </remarks>
    internal static class MacClipboardCApi
    {
        // ntk_clipboard_error (Clipboard.h).
        internal const int ErrorNone = 0;
        internal const int ErrorInvalidParameter = 1;
        internal const int ErrorNotInitialized = 2;
        internal const int ErrorNotSupported = 3;
        internal const int ErrorUnknown = 4;
        internal const int ErrorOutOfMemory = 5;
        internal const int ErrorEmptyContent = 6;
        internal const int ErrorEmptyItems = 7;
        internal const int ErrorInvalidUri = 8;
        internal const int ErrorUnavailable = 9;
        internal const int ErrorReadNotAllowed = 10;
        internal const int ErrorSecurity = 11;
        internal const int ErrorEmptyPatterns = 12;
        internal const int ErrorInvalidType = 13;
        internal const int ErrorInvalidName = 14;
        internal const int ErrorInvalidColor = 15;
        internal const int ErrorInvalidImageData = 16;
        internal const int ErrorInvalidExpiration = 17;
        internal const int ErrorContentTooLarge = 18;
        internal const int ErrorFileNotFound = 19;
        internal const int ErrorImageLoadFailed = 20;
        internal const int ErrorImageEncodeFailed = 21;
        internal const int ErrorCannotRemoveGeneral = 22;
        internal const int ErrorNoMatchingItem = 23;
        internal const int ErrorLoadFailed = 24;
        internal const int ErrorUnexpectedType = 25;
        internal const int ErrorFileCopyFailed = 26;
        internal const int ErrorCanceled = 27;
        internal const int ErrorTimedOut = 28;
        internal const int ErrorDetectionFailed = 29;
        internal const int ErrorWriteRejected = 30;
        internal const int ErrorOwnershipLost = 31;

        // ntk_clipboard_scope_kind.
        internal const int ScopeGeneral = 0;
        internal const int ScopeNamed = 1;
        internal const int ScopeUnique = 2;

        // ntk_clipboard_patterns: the names and bits of iOS, not the order of the C# enum (F-4).
        internal const uint PatternProbableWebUrl = 1u << 0;
        internal const uint PatternProbableWebSearch = 1u << 1;
        internal const uint PatternNumber = 1u << 2;
        internal const uint PatternLink = 1u << 3;
        internal const uint PatternEmailAddress = 1u << 4;
        internal const uint PatternPhoneNumber = 1u << 5;
        internal const uint PatternPostalAddress = 1u << 6;
        internal const uint PatternCalendarEvent = 1u << 7;
        internal const uint PatternFlightNumber = 1u << 8;
        internal const uint PatternMoneyAmount = 1u << 9;
        internal const uint PatternShipmentTrackingNumber = 1u << 10;

        // ntk_clipboard_metadata_types.
        internal const uint MetadataContentType = 1u << 0;

        // ── The callbacks of Clipboard.h (all on the main thread; D-2) ───────────

        /// <summary><c>ntk_clipboard_done_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DoneCallback(IntPtr userData, int error, uint systemCode);

        /// <summary><c>ntk_clipboard_change_count_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ChangeCountCallback(IntPtr userData, int error, uint systemCode, long changeCount);

        /// <summary><c>ntk_clipboard_read_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ReadCallback(IntPtr userData, int error, uint systemCode, IntPtr result);

        /// <summary><c>ntk_clipboard_bytes_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void BytesCallback(IntPtr userData, int error, uint systemCode, IntPtr data);

        /// <summary><c>ntk_clipboard_snapshot_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void SnapshotCallback(IntPtr userData, int error, uint systemCode, IntPtr snapshot);

        /// <summary><c>ntk_clipboard_scope_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ScopeCallback(IntPtr userData, int error, uint systemCode, int kind, IntPtr name);

        /// <summary><c>ntk_clipboard_patterns_fn</c>: the request ID comes second (F-1).</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void PatternsCallback(IntPtr userData, ulong requestId, int error, uint systemCode, uint patterns);

        /// <summary><c>ntk_clipboard_values_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ValuesCallback(IntPtr userData, ulong requestId, int error, uint systemCode, IntPtr valuesJson);

        /// <summary><c>ntk_clipboard_metadata_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void MetadataCallback(IntPtr userData, ulong requestId, int error, uint systemCode, uint types, IntPtr contentType);

        /// <summary><c>ntk_clipboard_access_behavior_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void AccessBehaviorCallback(IntPtr userData, int error, uint systemCode, int behavior);

        /// <summary><c>ntk_clipboard_bool_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void BoolCallback(IntPtr userData, int error, uint systemCode, int changed);

        /// <summary><c>ntk_clipboard_change_fn</c>.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ChangeCallback(IntPtr userData, IntPtr change);

        // ── The structs of Clipboard.h (#pragma pack 8). The EditMode tests check every size and offset against
        // native-toolkit's StructLayoutTests.m 26-69. ──

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Scope
        {
            public uint StructSize;
            public uint Reserved0;
            public int Kind;
            public uint Reserved1;
            public IntPtr Name;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Representation
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Type;
            public IntPtr Data;
            public UIntPtr Size;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Item
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Representations;
            public UIntPtr RepresentationCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct WriteContent
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Items;
            public UIntPtr ItemCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct WriteOptions
        {
            public uint StructSize;
            public uint Reserved0;
            public byte NotLocalOnly;
            public byte Reserved1a, Reserved1b, Reserved1c, Reserved1d, Reserved1e, Reserved1f, Reserved1g;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Ownership
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Scope;
            public long ChangeCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct CreateRequest
        {
            public uint StructSize;
            public uint Reserved0;
            public int Kind;
            public uint Reserved1;
            public IntPtr Name;
        }

        // ── The functions of Clipboard.h this package uses. Struct pointers are IntPtr (built by the Build*
        // functions below; NULL where the header allows it), callbacks are function pointers, release is always
        // NULL (user_data is 0 or a listener's generation: nothing to free; D-2), and the detection's
        // out_request_id is NULL (1.x had no public cancel). ──

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_copy_async(IntPtr content, IntPtr options, IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_append_async(IntPtr content, IntPtr ownership, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_read_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_read_data_async(IntPtr type, IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_get_snapshot_async(IntPtr matchingTypes, UIntPtr matchingTypeCount, IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_clear_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_create_pasteboard_async(IntPtr request, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_remove_pasteboard_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_detect_patterns_async(uint patterns, IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_detect_values_async(uint patterns, IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_detect_metadata_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release, IntPtr outRequestId);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_get_access_behavior_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_check_foreground_change_async(IntPtr scope, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_add_change_listener_async(IntPtr scope, double intervalSeconds, IntPtr callback, IntPtr done, IntPtr userData, IntPtr release, out IntPtr listener);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_clipboard_listener_remove(IntPtr listener);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern long ntk_clipboard_read_result_change_count(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_clipboard_read_result_item_count(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_clipboard_read_result_item_type_count(IntPtr result, UIntPtr item);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_clipboard_read_result_item_type_at(IntPtr result, UIntPtr item, UIntPtr index, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_clipboard_read_result_data(IntPtr result, UIntPtr item, IntPtr type, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_clipboard_read_result_free(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern long ntk_clipboard_snapshot_change_count(IntPtr snapshot);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_clipboard_snapshot_item_count(IntPtr snapshot);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_clipboard_snapshot_item_type_count(IntPtr snapshot, UIntPtr item);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_clipboard_snapshot_item_type_at(IntPtr snapshot, UIntPtr item, UIntPtr index, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern UIntPtr ntk_clipboard_snapshot_matching_count(IntPtr snapshot);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern long ntk_clipboard_snapshot_matching_at(IntPtr snapshot, UIntPtr index);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_clipboard_snapshot_free(IntPtr snapshot);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_clipboard_change_scope_kind(IntPtr change);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_clipboard_change_scope_name(IntPtr change, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern long ntk_clipboard_change_count(IntPtr change);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_clipboard_change_free(IntPtr change);

        // ── D-3: errors ─────────────────────────────────────────────────────────

        /// <summary>1.x's 1302 for a missing <c>ReadData</c> type, word for word (MC-40, MC-49).</summary>
        internal const string ContractViolationMessage = "Bridge contract violation: A required argument was missing.";

        /// <summary>The <c>ntk_clipboard_error</c> name of a value, or the number when it is not one (logs).</summary>
        internal static string ErrorName(int error) => error switch
        {
            ErrorNone => "NONE",
            ErrorInvalidParameter => "INVALID_PARAMETER",
            ErrorNotInitialized => "NOT_INITIALIZED",
            ErrorNotSupported => "NOT_SUPPORTED",
            ErrorUnknown => "UNKNOWN",
            ErrorOutOfMemory => "OUT_OF_MEMORY",
            ErrorEmptyContent => "EMPTY_CONTENT",
            ErrorEmptyItems => "EMPTY_ITEMS",
            ErrorUnavailable => "UNAVAILABLE",
            ErrorReadNotAllowed => "READ_NOT_ALLOWED",
            ErrorEmptyPatterns => "EMPTY_PATTERNS",
            ErrorInvalidType => "INVALID_TYPE",
            ErrorInvalidName => "INVALID_NAME",
            ErrorContentTooLarge => "CONTENT_TOO_LARGE",
            ErrorCannotRemoveGeneral => "CANNOT_REMOVE_GENERAL",
            ErrorLoadFailed => "LOAD_FAILED",
            ErrorCanceled => "CANCELED",
            ErrorTimedOut => "TIMED_OUT",
            ErrorDetectionFailed => "DETECTION_FAILED",
            ErrorWriteRejected => "WRITE_REJECTED",
            ErrorOwnershipLost => "OWNERSHIP_LOST",
            _ => error.ToString(),
        };

        /// <summary>
        /// D-3: a C error as 1.x's code. <c>WRITE_REJECTED</c> and <c>INVALID_PARAMETER</c> were several codes in 1.x
        /// (F-2), so the operation picks one; anything else unknown is 1599.
        /// </summary>
        internal static int ToCode(string operation, int error) => error switch
        {
            ErrorEmptyContent => MacClipboardErrorCodes.EmptyContent,
            ErrorEmptyItems => MacClipboardErrorCodes.EmptyRepresentations,
            ErrorEmptyPatterns => MacClipboardErrorCodes.EmptyDetectionPatterns,
            ErrorInvalidType => MacClipboardErrorCodes.InvalidTypeIdentifier,
            ErrorInvalidName => MacClipboardErrorCodes.InvalidPasteboardName,
            ErrorContentTooLarge => MacClipboardErrorCodes.ContentTooLarge,
            ErrorUnavailable => MacClipboardErrorCodes.PasteboardUnavailable,
            ErrorCannotRemoveGeneral => MacClipboardErrorCodes.CannotReleaseStandardPasteboard,
            ErrorWriteRejected => operation == MacClipboardOperations.Append
                ? MacClipboardErrorCodes.AppendRejected
                : MacClipboardErrorCodes.WriteRejected,
            ErrorOwnershipLost => MacClipboardErrorCodes.OwnershipLost,
            ErrorNotSupported => MacClipboardErrorCodes.DetectionUnavailable,
            ErrorReadNotAllowed => MacClipboardErrorCodes.DetectionDenied,
            ErrorDetectionFailed => MacClipboardErrorCodes.DetectionFailed,
            ErrorLoadFailed => MacClipboardErrorCodes.PasteLoadFailed,
            ErrorTimedOut => MacClipboardErrorCodes.PasteLoadTimedOut,
            ErrorCanceled => MacClipboardErrorCodes.Cancelled,
            ErrorInvalidParameter => operation switch
            {
                MacClipboardOperations.Snapshot => MacClipboardErrorCodes.EmptyTypeFilter,
                MacClipboardOperations.StartObserving => MacClipboardErrorCodes.InvalidConfiguration,
                _ => MacClipboardErrorCodes.Unknown,
            },
            _ => MacClipboardErrorCodes.Unknown,
        };

        /// <summary>
        /// D-3: the fixed message of a code. 1.x's descriptions (MacLibrary's <c>ClipboardError</c>) without the values
        /// they carried: the C ABI does not return them (a known difference, the records compare codes).
        /// </summary>
        internal static string Message(int code) => code switch
        {
            MacClipboardErrorCodes.ContractViolation => ContractViolationMessage,
            MacClipboardErrorCodes.EmptyContent => "No clipboard content was provided.",
            MacClipboardErrorCodes.EmptyRepresentations => "A clipboard item has no representations.",
            MacClipboardErrorCodes.EmptyDetectionPatterns => "No detection patterns were specified.",
            MacClipboardErrorCodes.InvalidTypeIdentifier => "Invalid uniform type identifier.",
            MacClipboardErrorCodes.InvalidPasteboardName => "Invalid pasteboard name.",
            MacClipboardErrorCodes.ContentTooLarge => "Clipboard content is too large.",
            MacClipboardErrorCodes.PasteboardUnavailable => "Pasteboard is unavailable.",
            MacClipboardErrorCodes.CannotReleaseStandardPasteboard => "Standard pasteboard cannot be released.",
            MacClipboardErrorCodes.WriteRejected => "The pasteboard rejected the write operation.",
            MacClipboardErrorCodes.AppendRejected => "The pasteboard rejected the append operation.",
            MacClipboardErrorCodes.OwnershipLost => "Pasteboard ownership was lost. Append is only possible while this app owns the pasteboard.",
            MacClipboardErrorCodes.EmptyTypeFilter => "The type filter must not be empty. Pass nil to disable filtering.",
            MacClipboardErrorCodes.DetectionUnavailable => "Pasteboard detection requires macOS 15.4 or later.",
            MacClipboardErrorCodes.DetectionDenied => "The user denied access to the pasteboard contents.",
            MacClipboardErrorCodes.DetectionFailed => "Pasteboard detection failed.",
            MacClipboardErrorCodes.PasteLoadFailed => "Failed to load pasted item.",
            MacClipboardErrorCodes.PasteLoadTimedOut => "Loading pasted items timed out.",
            MacClipboardErrorCodes.InvalidConfiguration => "Invalid configuration.",
            MacClipboardErrorCodes.Cancelled => "The clipboard operation was cancelled.",
            _ => "An unknown clipboard error occurred.",
        };

        // ── D-4: C#'s checks, with 1.x's codes ─────────────────────────────────

        /// <summary>
        /// D-4 (b): a null item or a null representation's bytes. 1.x's builder threw on them before the busy mark,
        /// which reported 9002.
        /// </summary>
        internal static bool HasNullElement(MacClipboardContent content)
        {
            foreach (MacClipboardContentItem item in content.Items)
            {
                if (item == null) return true;
                foreach (KeyValuePair<string, byte[]> representation in item.Representations)
                    if (representation.Value == null) return true;
            }
            return false;
        }

        /// <summary>D-4 (b): a null type in a Snapshot filter (9002 in 1.x, as above).</summary>
        internal static bool HasNullElement(IReadOnlyList<string>? types)
        {
            if (types == null) return false;
            for (int i = 0; i < types.Count; i++)
                if (types[i] == null) return true;
            return false;
        }

        /// <summary>
        /// D-4 (a): 1.x's <c>ClipboardContentValidator</c> in its order. No items is 1501; then item by item: no
        /// representations is 1502, a type that fails <see cref="IsValidTypeIdentifier"/> is 1504. <c>null</c> when
        /// the content passes. Call it after <see cref="HasNullElement(MacClipboardContent)"/>.
        /// </summary>
        internal static int? CheckContent(MacClipboardContent content)
        {
            if (content.Items.Count == 0) return MacClipboardErrorCodes.EmptyContent;
            foreach (MacClipboardContentItem item in content.Items)
            {
                if (item.Representations.Count == 0) return MacClipboardErrorCodes.EmptyRepresentations;
                foreach (string type in item.Representations.Keys)
                    if (!IsValidTypeIdentifier(type)) return MacClipboardErrorCodes.InvalidTypeIdentifier;
            }
            return null;
        }

        /// <summary>
        /// 1.x's <c>ClipboardTypeIdentifierValidator.isValid</c> (native-toolkit 8f06a8a1): two or more segments split
        /// at ".", each non-empty, made of ASCII letters, digits and "-", starting and ending with a letter or a digit.
        /// So empty, blank, U+0000 and anything non-ASCII fail.
        /// </summary>
        internal static bool IsValidTypeIdentifier(string? identifier)
        {
            if (identifier == null) return false;
            string[] segments = identifier.Split('.');
            if (segments.Length < 2) return false;
            foreach (string segment in segments)
            {
                if (segment.Length == 0) return false;
                if (!IsAsciiAlphanumeric(segment[0]) || !IsAsciiAlphanumeric(segment[segment.Length - 1])) return false;
                foreach (char c in segment)
                    if (!IsAsciiAlphanumeric(c) && c != '-') return false;
            }
            return true;
        }

        private static bool IsAsciiAlphanumeric(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');

        /// <summary>D-4 (d): a pasteboard name the C string would cut (1505 at once; a known difference).</summary>
        internal static bool HasNul(string? value) => value != null && value.IndexOf('\0') >= 0;

        /// <summary>D-4 (d) for a scope: only a named or unique one has a name.</summary>
        internal static bool HasInvalidName(MacPasteboardScope? scope) => scope != null && HasNul(scope.Name);

        /// <summary>D-4 (c): 1.x's 1523 range for the observation interval: above 0 and at most 60, not NaN.</summary>
        internal static bool IsValidInterval(double seconds) => !double.IsNaN(seconds) && seconds > 0 && seconds <= 60;

        /// <summary>
        /// D-4 (f): the <c>ReadData</c> type as the C string sees it, cut at the first U+0000 (1.x passed a C string
        /// too). <c>null</c> stays <c>null</c>; a <c>null</c> or empty result is 1.x's 1302.
        /// </summary>
        internal static string? CutAtNul(string? value)
        {
            if (value == null) return null;
            int nul = value.IndexOf('\0');
            return nul < 0 ? value : value.Substring(0, nul);
        }

        /// <summary>How a Snapshot's matching indexes are made (D-4 (f), D-7).</summary>
        internal enum SnapshotMatch
        {
            /// <summary>No filter: every item matches, as in 1.x (R-4).</summary>
            All,
            /// <summary>A filter was passed on: the C ABI's indexes.</summary>
            Native,
            /// <summary>Every filter type had U+0000 and was removed: called unfiltered, nothing matches (C3-2).</summary>
            None,
        }

        /// <summary>
        /// D-4 (f): the filter passed to the C ABI. Types with U+0000 are removed (1.x passed the whole string in JSON,
        /// which matched nothing as far as we know); when none remain, the call is unfiltered and nothing matches. A
        /// <c>null</c> filter is unfiltered and matches every item. Call it after the empty (1512) and null (9002)
        /// checks.
        /// </summary>
        internal static string[]? SnapshotFilter(IReadOnlyList<string>? types, out SnapshotMatch match)
        {
            if (types == null)
            {
                match = SnapshotMatch.All;
                return null;
            }
            var kept = new List<string>(types.Count);
            foreach (string type in types)
                if (!HasNul(type)) kept.Add(type);
            if (kept.Count == 0)
            {
                match = SnapshotMatch.None;
                return null;
            }
            match = SnapshotMatch.Native;
            return kept.ToArray();
        }

        // ── D-6: requests ───────────────────────────────────────────────────────

        // The C# enum's order is 1.x's, the bits are iOS's (F-4): mapped by name, never by 1u << (int)pattern.
        private static readonly Dictionary<MacClipboardDetectionPattern, uint> s_patternBits = new()
        {
            [MacClipboardDetectionPattern.ProbableWebUrl] = PatternProbableWebUrl,
            [MacClipboardDetectionPattern.ProbableWebSearch] = PatternProbableWebSearch,
            [MacClipboardDetectionPattern.Number] = PatternNumber,
            [MacClipboardDetectionPattern.Links] = PatternLink,
            [MacClipboardDetectionPattern.PhoneNumbers] = PatternPhoneNumber,
            [MacClipboardDetectionPattern.EmailAddresses] = PatternEmailAddress,
            [MacClipboardDetectionPattern.PostalAddresses] = PatternPostalAddress,
            [MacClipboardDetectionPattern.CalendarEvents] = PatternCalendarEvent,
            [MacClipboardDetectionPattern.ShipmentTrackingNumbers] = PatternShipmentTrackingNumber,
            [MacClipboardDetectionPattern.FlightNumbers] = PatternFlightNumber,
            [MacClipboardDetectionPattern.MoneyAmounts] = PatternMoneyAmount,
        };

        /// <summary>The C bit of a pattern; <c>false</c> for a value outside the enum (9005, D-4 (c)).</summary>
        internal static bool TryGetPatternBit(MacClipboardDetectionPattern pattern, out uint bit) => s_patternBits.TryGetValue(pattern, out bit);

        /// <summary>
        /// The C bits of a set of patterns. <c>false</c> when one is outside the enum. An empty set gives 0 (1503 is
        /// checked by the caller).
        /// </summary>
        internal static bool TryToPatternBits(IEnumerable<MacClipboardDetectionPattern> patterns, out uint bits)
        {
            bits = 0;
            foreach (MacClipboardDetectionPattern pattern in patterns)
            {
                if (!TryGetPatternBit(pattern, out uint bit)) return false;
                bits |= bit;
            }
            return true;
        }

        /// <summary>The scope's kind and name. <c>null</c> is the general pasteboard.</summary>
        internal static (int Kind, string? Name) ScopeParts(MacPasteboardScope? scope) => scope?.Kind switch
        {
            MacPasteboardScopeKind.Named => (ScopeNamed, scope!.Name),
            MacPasteboardScopeKind.Unique => (ScopeUnique, scope!.Name),
            _ => (ScopeGeneral, null),
        };

        /// <summary>
        /// An <c>ntk_clipboard_scope</c> in unmanaged memory recorded in <paramref name="allocated"/>. The general
        /// pasteboard is NULL unless <paramref name="explicitGeneral"/> (RemovePasteboard: the C ABI then reports
        /// <c>CANNOT_REMOVE_GENERAL</c>, 1.x's 1508. D-6).
        /// </summary>
        internal static IntPtr BuildScope(MacPasteboardScope? scope, List<IntPtr> allocated, bool explicitGeneral = false)
        {
            (int kind, string? name) = ScopeParts(scope);
            if (kind == ScopeGeneral && !explicitGeneral) return IntPtr.Zero;
            var value = new Scope
            {
                StructSize = (uint)Marshal.SizeOf<Scope>(),
                Kind = kind,
                Name = MacNativeToolkitCApi.AllocUtf8(name, allocated),
            };
            return Place(value, allocated);
        }

        /// <summary>
        /// <c>ntk_clipboard_write_options</c>: <c>null</c> options are NULL (the C default keeps the content on this
        /// Mac, as 1.x's default). <c>not_local_only</c> is the opposite of <c>LocalOnly</c> (F-8, D-6).
        /// </summary>
        internal static IntPtr BuildOptions(MacClipboardCopyOptions? options, List<IntPtr> allocated)
        {
            if (options == null) return IntPtr.Zero;
            var value = new WriteOptions
            {
                StructSize = (uint)Marshal.SizeOf<WriteOptions>(),
                NotLocalOnly = options.LocalOnly ? (byte)0 : (byte)1,
            };
            return Place(value, allocated);
        }

        /// <summary>
        /// <c>ntk_clipboard_write_content</c>: per item, its representations (type and bytes; NULL data for 0 bytes).
        /// The content passed <see cref="HasNullElement(MacClipboardContent)"/>.
        /// </summary>
        internal static IntPtr BuildContent(MacClipboardContent content, List<IntPtr> allocated)
        {
            int itemSize = Marshal.SizeOf<Item>();
            int representationSize = Marshal.SizeOf<Representation>();
            IntPtr items = content.Items.Count == 0 ? IntPtr.Zero : MacNativeToolkitCApi.Alloc(itemSize * content.Items.Count, allocated);
            for (int i = 0; i < content.Items.Count; i++)
            {
                IReadOnlyDictionary<string, byte[]> representations = content.Items[i].Representations;
                IntPtr array = representations.Count == 0 ? IntPtr.Zero : MacNativeToolkitCApi.Alloc(representationSize * representations.Count, allocated);
                int r = 0;
                foreach (KeyValuePair<string, byte[]> pair in representations)
                {
                    IntPtr data = IntPtr.Zero;
                    if (pair.Value.Length > 0)
                    {
                        data = MacNativeToolkitCApi.Alloc(pair.Value.Length, allocated);
                        Marshal.Copy(pair.Value, 0, data, pair.Value.Length);
                    }
                    var representation = new Representation
                    {
                        StructSize = (uint)representationSize,
                        Type = MacNativeToolkitCApi.AllocUtf8(pair.Key, allocated),
                        Data = data,
                        Size = (UIntPtr)(ulong)pair.Value.Length,
                    };
                    Marshal.StructureToPtr(representation, array + r * representationSize, false);
                    r++;
                }
                var item = new Item
                {
                    StructSize = (uint)itemSize,
                    Representations = array,
                    RepresentationCount = (UIntPtr)(ulong)representations.Count,
                };
                Marshal.StructureToPtr(item, items + i * itemSize, false);
            }
            var value = new WriteContent
            {
                StructSize = (uint)Marshal.SizeOf<WriteContent>(),
                Items = items,
                ItemCount = (UIntPtr)(ulong)content.Items.Count,
            };
            return Place(value, allocated);
        }

        /// <summary><c>ntk_clipboard_ownership</c>: the scope of the write (NULL for the general one) and its change count.</summary>
        internal static IntPtr BuildOwnership(MacPasteboardOwnership ownership, List<IntPtr> allocated)
        {
            var value = new Ownership
            {
                StructSize = (uint)Marshal.SizeOf<Ownership>(),
                Scope = BuildScope(ownership.Scope, allocated),
                ChangeCount = ownership.ChangeCount,
            };
            return Place(value, allocated);
        }

        /// <summary><c>ntk_clipboard_create_request</c>: NAMED with the name, or UNIQUE with NULL (D-6).</summary>
        internal static IntPtr BuildCreateRequest(MacPasteboardCreationRequest request, List<IntPtr> allocated)
        {
            bool named = request.Kind == MacPasteboardCreationRequestKind.Named;
            var value = new CreateRequest
            {
                StructSize = (uint)Marshal.SizeOf<CreateRequest>(),
                Kind = named ? ScopeNamed : ScopeUnique,
                Name = named ? MacNativeToolkitCApi.AllocUtf8(request.Name, allocated) : IntPtr.Zero,
            };
            return Place(value, allocated);
        }

        private static IntPtr Place<T>(T value, List<IntPtr> allocated) where T : struct
        {
            IntPtr pointer = MacNativeToolkitCApi.Alloc(Marshal.SizeOf<T>(), allocated);
            Marshal.StructureToPtr(value, pointer, false);
            return pointer;
        }

        // ── D-7: results ────────────────────────────────────────────────────────

        /// <summary>
        /// The patterns of a set of C bits, in the order of 1.x's raw names (ordinal; R-3). Bits this package does
        /// not know are left out.
        /// </summary>
        internal static List<MacClipboardDetectionPattern> PatternsFromBits(uint bits)
        {
            var found = new List<MacClipboardDetectionPattern>();
            foreach (KeyValuePair<MacClipboardDetectionPattern, uint> pair in s_patternBits)
                if ((bits & pair.Value) != 0) found.Add(pair.Key);
            found.Sort((a, b) => string.CompareOrdinal(a.ToRawValue(), b.ToRawValue()));
            return found;
        }

        /// <summary><c>ntk_clipboard_access_behavior</c> 0-4 as the enum; anything else is Unknown.</summary>
        internal static MacClipboardAccessBehavior AccessBehaviorFrom(int behavior) => behavior switch
        {
            0 => MacClipboardAccessBehavior.Default,
            1 => MacClipboardAccessBehavior.Ask,
            2 => MacClipboardAccessBehavior.AlwaysAllow,
            3 => MacClipboardAccessBehavior.AlwaysDeny,
            4 => MacClipboardAccessBehavior.Unavailable,
            _ => MacClipboardAccessBehavior.Unknown,
        };

        /// <summary>
        /// A scope from the C ABI's kind and name. Throws for a kind this package does not know, or a named or
        /// unique one without a usable name (the caller reports 1599, D-9).
        /// </summary>
        internal static MacPasteboardScope ScopeFrom(int kind, string? name) => kind switch
        {
            ScopeGeneral => MacPasteboardScope.General,
            ScopeNamed => MacPasteboardScope.Named(name!),
            ScopeUnique => MacPasteboardScope.Unique(name!),
            _ => throw new InvalidOperationException($"unknown scope kind {kind}"),
        };

        /// <summary>The metadata of a detection: the CONTENT_TYPE bit and its type (which may be NULL).</summary>
        internal static MacClipboardDetectedMetadata MetadataFrom(uint types, string? contentType)
        {
            var found = new List<MacClipboardMetadataType>();
            if ((types & MetadataContentType) != 0) found.Add(MacClipboardMetadataType.ContentType);
            return new MacClipboardDetectedMetadata(found, contentType);
        }

        /// <summary>
        /// A snapshot from what the C ABI returned and how the call was made (D-4 (f), D-7): with no filter every
        /// item matches (1.x, R-4); with every filter type removed nothing does.
        /// </summary>
        internal static MacClipboardSnapshot SnapshotFrom(long changeCount, IReadOnlyList<IReadOnlyList<string>> itemTypes, IReadOnlyList<int> nativeMatching, SnapshotMatch match)
        {
            IReadOnlyList<int> matching;
            switch (match)
            {
                case SnapshotMatch.All:
                    var all = new int[itemTypes.Count];
                    for (int i = 0; i < all.Length; i++) all[i] = i;
                    matching = all;
                    break;
                case SnapshotMatch.None:
                    matching = Array.Empty<int>();
                    break;
                default:
                    matching = nativeMatching;
                    break;
            }
            return new MacClipboardSnapshot(changeCount, itemTypes, matching);
        }

        /// <summary>Whether a representation's size goes over 1.x's per-representation limit (9006; D-7, R-11).</summary>
        internal static bool IsTooLarge(ulong size) => size > (ulong)MacClipboardLimits.MaxResponseBytesPerRepresentation;

        // ── D-7, D-10: reading what a completion handed over. The accessors of a handle are behind these
        // interfaces (the C ABI on a player, fakes in the Editor's tests), so the checks and the assembly below are
        // the same code in both (implementation review v1, Codex C-2). ──

        /// <summary>The accessors of an <c>ntk_clipboard_read_result*</c>.</summary>
        internal interface IReadResultSource
        {
            long ChangeCount();
            ulong ItemCount();
            ulong TypeCount(ulong item);
            IntPtr TypeAt(ulong item, ulong index, out UIntPtr size);
            IntPtr Data(ulong item, IntPtr type, out UIntPtr size);
        }

        /// <summary>The accessors of an <c>ntk_clipboard_snapshot*</c>.</summary>
        internal interface ISnapshotSource
        {
            long ChangeCount();
            ulong ItemCount();
            ulong TypeCount(ulong item);
            IntPtr TypeAt(ulong item, ulong index, out UIntPtr size);
            ulong MatchingCount();
            long MatchingAt(ulong index);
        }

        private static string ListedType(IntPtr pointer, UIntPtr size) =>
            MacNativeToolkitCApi.ReadUtf8OrNull(pointer, size) ?? throw new InvalidOperationException("a listed type is NULL");

        /// <summary>
        /// The items of a read result: per item, every listed type with its bytes. A representation over the limit
        /// throws <see cref="MacClipboardTooLargeException"/> before anything is copied (9006); a listed type
        /// without data throws (1599, D-9). The type is looked up with the result's own string.
        /// </summary>
        internal static MacClipboardReadContents ReadContents(IReadResultSource source)
        {
            long changeCount = source.ChangeCount();
            ulong itemCount = source.ItemCount();
            var items = new List<MacClipboardItem>();
            for (ulong i = 0; i < itemCount; i++)
            {
                ulong typeCount = source.TypeCount(i);
                var representations = new Dictionary<string, byte[]>();
                for (ulong t = 0; t < typeCount; t++)
                {
                    IntPtr type = source.TypeAt(i, t, out UIntPtr typeSize);
                    string name = ListedType(type, typeSize);
                    IntPtr data = source.Data(i, type, out UIntPtr dataSize);
                    if (data == IntPtr.Zero) throw new InvalidOperationException("a listed type has no data");
                    representations[name] = ReadBytesWithin(data, dataSize.ToUInt64());
                }
                items.Add(new MacClipboardItem(representations));
            }
            return new MacClipboardReadContents(changeCount, items);
        }

        /// <summary>The values of a snapshot; a matching index outside the items throws (1599, D-9).</summary>
        internal static MacClipboardNative.SnapshotValues ReadSnapshot(ISnapshotSource source)
        {
            long changeCount = source.ChangeCount();
            ulong itemCount = source.ItemCount();
            var itemTypes = new List<IReadOnlyList<string>>();
            for (ulong i = 0; i < itemCount; i++)
            {
                ulong typeCount = source.TypeCount(i);
                var types = new List<string>();
                for (ulong t = 0; t < typeCount; t++)
                    types.Add(ListedType(source.TypeAt(i, t, out UIntPtr size), size));
                itemTypes.Add(types);
            }
            ulong matchingCount = source.MatchingCount();
            var matching = new List<int>();
            for (ulong m = 0; m < matchingCount; m++)
            {
                long index = source.MatchingAt(m);
                if (index < 0 || index >= itemTypes.Count) throw new InvalidOperationException($"matching index {index} is out of range");
                matching.Add((int)index);
            }
            return new MacClipboardNative.SnapshotValues(changeCount, itemTypes, matching);
        }

        /// <summary>
        /// Copies bytes the C ABI returned, after checking the size against 1.x's per-representation limit
        /// (<see cref="MacClipboardTooLargeException"/>, 9006). NULL or size 0 is an empty array.
        /// </summary>
        internal static byte[] ReadBytesWithin(IntPtr data, ulong size)
        {
            if (IsTooLarge(size)) throw new MacClipboardTooLargeException(size);
            return MacNativeToolkitCApi.ReadBytes(data, size);
        }
    }

    /// <summary>
    /// A value the C ABI returned that is larger than <see cref="MacClipboardLimits.MaxResponseBytesPerRepresentation"/>:
    /// reported as 1.x's 9006 (D-7, R-11). Thrown by the readers before anything is copied.
    /// </summary>
    internal sealed class MacClipboardTooLargeException : Exception
    {
        internal MacClipboardTooLargeException(ulong size)
            : base($"a native value of {size} bytes is over {MacClipboardLimits.MaxResponseBytesPerRepresentation} bytes")
        {
        }
    }
}
#endif
