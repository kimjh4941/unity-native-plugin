#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Share
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
    using UnityEngine;

    /// <summary>
    /// The bridge to native-toolkit's C ABI for macOS sharing (<c>Share.h</c> in MacLibraryCApi): the request structs,
    /// the <c>extern</c> declarations, and the pure conversions between <see cref="MacShareManager"/>'s public API and
    /// the C ABI (artifact/macos/share, C ABI design v3).
    /// </summary>
    /// <remarks>
    /// The declarations compile in the Editor too, so the EditMode check compares them with the headers (3-S design
    /// v3, 1.3); they are called on a macOS player only.
    /// </remarks>
    internal static class MacShareCApi
    {
        // ntk_share_error (Share.h).
        internal const int ErrorNone = 0;
        internal const int ErrorInvalidParameter = 1;
        internal const int ErrorNotInitialized = 2;
        internal const int ErrorNotSupported = 3;
        internal const int ErrorUnknown = 4;
        internal const int ErrorOutOfMemory = 5;
        internal const int ErrorNotForeground = 6;
        internal const int ErrorEmptyContent = 7;
        internal const int ErrorNoShareTarget = 8;
        internal const int ErrorFileNotFound = 9;
        internal const int ErrorInvalidUri = 17;
        internal const int ErrorImageLoadFailed = 18;
        internal const int ErrorShowFailed = 19;
        internal const int ErrorCanceledBySystem = 20;
        internal const int ErrorActivityFailed = 21;

        // ntk_share_item_kind.
        internal const int KindText = 0;
        internal const int KindUrl = 1;
        internal const int KindImageFile = 2;
        internal const int KindFile = 3;

        /// <summary><c>ntk_share_result_fn</c>: no request ID, unlike Dialog's (D-9, R-4).</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ResultCallback(IntPtr userData, int error, uint systemCode, IntPtr result);

        // The structs of Share.h (#pragma pack 8). The EditMode tests check every size and offset against
        // native-toolkit's StructLayoutTests.m 165-187 (F-7).

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Item
        {
            public uint StructSize;
            public uint Reserved0;
            public int Kind;
            public uint Reserved1;
            public IntPtr Value;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Request
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Items;
            public UIntPtr ItemCount;
            public IntPtr ExcludedServiceTitles;
            public UIntPtr ExcludedServiceTitleCount;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct ServiceRequest
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Items;
            public UIntPtr ItemCount;
            public IntPtr Recipients;
            public UIntPtr RecipientCount;
            public IntPtr Subject;
        }

        // The functions of Share.h this package uses (D-9). release is always NULL (D-1).

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_share_content_async(ref Request request, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_share_with_service_async(IntPtr serviceName, ref ServiceRequest request, IntPtr callback, IntPtr userData, IntPtr release);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern int ntk_share_result_completed(IntPtr result);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern IntPtr ntk_share_result_service_name(IntPtr result, out UIntPtr size);

        [DllImport(MacNativeToolkitCApi.LibraryName)]
        internal static extern void ntk_share_result_free(IntPtr result);

        // ── Messages (D-6, D-8) ──────────────────────────────────────────────────

        internal const string NoItems = "No shareable items were provided.";
        internal const string EmptyServiceName = "Sharing service name must not be empty.";
        internal const string NotAvailable = "macOS share is only available on a macOS Standalone player.";

        /// <summary>The <c>ntk_share_error</c> name of a value, or the number when it is not one.</summary>
        internal static string ErrorName(int error) => error switch
        {
            ErrorNone => "NONE",
            ErrorInvalidParameter => "INVALID_PARAMETER",
            ErrorNotInitialized => "NOT_INITIALIZED",
            ErrorNotSupported => "NOT_SUPPORTED",
            ErrorUnknown => "UNKNOWN",
            ErrorOutOfMemory => "OUT_OF_MEMORY",
            ErrorNotForeground => "NOT_FOREGROUND",
            ErrorEmptyContent => "EMPTY_CONTENT",
            ErrorNoShareTarget => "NO_SHARE_TARGET",
            ErrorFileNotFound => "FILE_NOT_FOUND",
            ErrorInvalidUri => "INVALID_URI",
            ErrorImageLoadFailed => "IMAGE_LOAD_FAILED",
            ErrorShowFailed => "SHOW_FAILED",
            ErrorCanceledBySystem => "CANCELED_BY_SYSTEM",
            ErrorActivityFailed => "ACTIVITY_FAILED",
            _ => error.ToString(),
        };

        /// <summary>D-6: the C ABI rejected the request (no completion comes).</summary>
        internal static string EntryFailureMessage(int error) => $"Failed to share: the request was rejected ({ErrorName(error)}).";

        /// <summary>
        /// D-8: a completion's error in 1.x's words where the C ABI allows (the recorded messages); a path the caller
        /// passed is not repeated, a service name is (1.x did, and the call table keeps it).
        /// </summary>
        internal static string CompletionFailureMessage(string operation, string? serviceName, int error) => error switch
        {
            ErrorInvalidUri => "Invalid URL.",
            ErrorImageLoadFailed => "Failed to load image.",
            ErrorFileNotFound => "File not found.",
            ErrorNoShareTarget => $"Sharing service unavailable: {serviceName}.",
            ErrorNotForeground => operation == MacShareManager.OperationShare
                ? "No key window available to anchor the sharing picker."
                : "The app is not in the foreground.",
            ErrorShowFailed => "A share operation is already in progress, or the sharing picker could not be shown.",
            ErrorActivityFailed => "Failed to share: the sharing service failed.",
            ErrorEmptyContent => NoItems,
            ErrorInvalidParameter => "Invalid share item.",
            _ => $"Failed to share: {ErrorName(error)}.",
        };

        // ── Cleaning the content as 1.x did (D-2 to D-5) ─────────────────────────

        /// <summary>The C ABI's kind of a 1.x item type (ordinal, as 1.x's Swift switch), or -1 for one 1.x dropped.</summary>
        internal static int KindOf(string? type) => type switch
        {
            "text" => KindText,
            "url" => KindUrl,
            "image" => KindImageFile,
            "file" => KindFile,
            _ => -1,
        };

        /// <summary>
        /// The items passed: null items, unknown types and null values are dropped with one warning (count and types, no
        /// values), as 1.x's builder and parser dropped them (D-2).
        /// </summary>
        internal static List<(int Kind, string Value)> CleanItems(MacShareItem[]? items)
        {
            var kept = new List<(int, string)>();
            if (items == null) return kept;
            var dropped = new List<string>();
            foreach (MacShareItem? item in items)
            {
                if (item == null)
                {
                    dropped.Add("null");
                    continue;
                }
                int kind = KindOf(item.type);
                if (kind < 0 || item.value == null)
                {
                    dropped.Add(item.type ?? "null");
                    continue;
                }
                kept.Add((kind, item.value));
            }
            if (dropped.Count > 0)
                Debug.LogWarning($"[MacShareManager] Dropped {dropped.Count} item(s) that 1.x dropped too (types: {string.Join(", ", dropped)}).");
            return kept;
        }

        /// <summary>A list with a null element is dropped whole, as 1.x's parser dropped it (D-3).</summary>
        internal static string[]? CleanList(string[]? values, string name)
        {
            if (values == null || values.Length == 0) return null;
            foreach (string? value in values)
            {
                if (value != null) continue;
                Debug.LogWarning($"[MacShareManager] The {name} list holds a null element; it is not passed (as in 1.x).");
                return null;
            }
            return values;
        }

        /// <summary>A blank subject is not passed (D-4).</summary>
        internal static string? CleanSubject(string? subject) => string.IsNullOrWhiteSpace(subject) ? null : subject;

        /// <summary>D-5: a U+0000 in a value cuts the C string there; warned, never shown.</summary>
        internal static void WarnOnNul(IEnumerable<string?> values)
        {
            foreach (string? value in values)
            {
                if (value == null || value.IndexOf('\0') < 0) continue;
                Debug.LogWarning("[MacShareManager] A value holds U+0000; the C ABI sees it cut there.");
                return;
            }
        }

        // ── Building the requests ────────────────────────────────────────────────

        private static (IntPtr Array, UIntPtr Count) AllocItems(List<(int Kind, string Value)> items, List<IntPtr> allocated)
        {
            int size = Marshal.SizeOf<Item>();
            IntPtr array = MacNativeToolkitCApi.Alloc(size * Math.Max(items.Count, 1), allocated);
            for (int i = 0; i < items.Count; i++)
            {
                var item = new Item
                {
                    StructSize = (uint)size,
                    Kind = items[i].Kind,
                    Value = MacNativeToolkitCApi.AllocUtf8(items[i].Value, allocated),
                };
                Marshal.StructureToPtr(item, array + i * size, false);
            }
            return (array, new UIntPtr((uint)items.Count));
        }

        private static (IntPtr Array, UIntPtr Count) AllocList(string[]? values, List<IntPtr> allocated) =>
            values == null ? (IntPtr.Zero, UIntPtr.Zero) : (MacNativeToolkitCApi.AllocStringArray(values, allocated), new UIntPtr((uint)values.Length));

        internal static Request BuildRequest(List<(int Kind, string Value)> items, string[]? excluded, List<IntPtr> allocated)
        {
            (IntPtr array, UIntPtr count) = AllocItems(items, allocated);
            (IntPtr titles, UIntPtr titleCount) = AllocList(excluded, allocated);
            return new Request
            {
                StructSize = (uint)Marshal.SizeOf<Request>(),
                Items = array,
                ItemCount = count,
                ExcludedServiceTitles = titles,
                ExcludedServiceTitleCount = titleCount,
            };
        }

        internal static ServiceRequest BuildServiceRequest(List<(int Kind, string Value)> items, string[]? recipients, string? subject, List<IntPtr> allocated)
        {
            (IntPtr array, UIntPtr count) = AllocItems(items, allocated);
            (IntPtr list, UIntPtr listCount) = AllocList(recipients, allocated);
            return new ServiceRequest
            {
                StructSize = (uint)Marshal.SizeOf<ServiceRequest>(),
                Items = array,
                ItemCount = count,
                Recipients = list,
                RecipientCount = listCount,
                Subject = MacNativeToolkitCApi.AllocUtf8(subject, allocated),
            };
        }

        /// <summary>A completion as the public result (D-7, D-8).</summary>
        internal static MacShareResult ToResult(string operation, string? serviceName, int error, bool completed, string? chosenService) =>
            error == ErrorNone
                ? MacShareResult.Success(operation, completed, chosenService)
                : MacShareResult.Failure(operation, CompletionFailureMessage(operation, serviceName, error));
    }
}
#endif
