#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    using AOT;
#endif

    /// <summary>
    /// What <see cref="MacClipboardManager"/> calls outside C#, as a table of replaceable functions (C ABI design v5,
    /// D-10): the C entry of each operation, the change listener's add and remove, the internal foreground check of a
    /// restart (D-8), and the reading and freeing of what a completion hands over. On a player they are the C ABI; in
    /// the Editor the tests put fakes in (that count calls, return failures and listener handles, or throw), and
    /// <see cref="Reset"/> puts the defaults back.
    /// </summary>
    /// <remarks>
    /// The player's callback entries are here too. Each one only forwards the raw values to the Manager's internal
    /// <c>Complete*</c> functions, which hold the logic and free the handles (D-9), so the Editor tests run the same
    /// code a completion would.
    /// </remarks>
    internal static class MacClipboardNative
    {
        /// <summary><c>ntk_clipboard_add_change_listener_async</c> with the Manager's change and done callbacks.</summary>
        internal delegate int AddListenerFunction(MacPasteboardScope? scope, double intervalSeconds, IntPtr userData, out IntPtr listener);

        /// <summary>What <c>ntk_clipboard_snapshot*</c> holds.</summary>
        internal readonly struct SnapshotValues
        {
            internal SnapshotValues(long changeCount, IReadOnlyList<IReadOnlyList<string>> itemTypes, IReadOnlyList<int> matching)
            {
                ChangeCount = changeCount;
                ItemTypes = itemTypes;
                Matching = matching;
            }

            internal long ChangeCount { get; }
            internal IReadOnlyList<IReadOnlyList<string>> ItemTypes { get; }
            internal IReadOnlyList<int> Matching { get; }
        }

        /// <summary>
        /// The C entry of an operation: the operation's name and the call itself. A player calls it; the Editor's
        /// default accepts without calling (NONE: the operation stays pending until a test completes it).
        /// </summary>
        internal static Func<string, Func<int>, int> Enter = null!;

        internal static AddListenerFunction AddListener = null!;
        internal static Action<IntPtr> RemoveListener = null!;

        /// <summary>The restart's own <c>check_foreground_change_async</c> (D-8): scope and the pending generation.</summary>
        internal static Func<MacPasteboardScope?, IntPtr, int> CheckForegroundChange = null!;

        /// <summary>Reads a read result (throws <see cref="MacClipboardTooLargeException"/> over the limit).</summary>
        internal static Func<IntPtr, MacClipboardReadContents> ReadReadResult = null!;
        internal static Action<IntPtr> FreeReadResult = null!;
        internal static Func<IntPtr, SnapshotValues> ReadSnapshot = null!;
        internal static Action<IntPtr> FreeSnapshot = null!;

        /// <summary>Reads an <c>ntk_bytes</c> (throws <see cref="MacClipboardTooLargeException"/> over the limit).</summary>
        internal static Func<IntPtr, byte[]> ReadBytes = null!;
        internal static Action<IntPtr> FreeBytes = null!;
        internal static Func<IntPtr, string> ReadString = null!;
        internal static Action<IntPtr> FreeString = null!;
        internal static Func<IntPtr, MacClipboardChangeEvent> ReadChange = null!;
        internal static Action<IntPtr> FreeChange = null!;

#if !(UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        static MacClipboardNative() => Reset();
#endif

        /// <summary>Puts the defaults back: the C ABI on a player, the inert Editor ones elsewhere.</summary>
        internal static void Reset()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Enter = (_, call) => call();
            AddListener = AddListenerNative;
            RemoveListener = MacClipboardCApi.ntk_clipboard_listener_remove;
            CheckForegroundChange = CheckForegroundChangeNative;
            ReadReadResult = ReadReadResultNative;
            FreeReadResult = MacClipboardCApi.ntk_clipboard_read_result_free;
            ReadSnapshot = ReadSnapshotNative;
            FreeSnapshot = MacClipboardCApi.ntk_clipboard_snapshot_free;
            ReadBytes = ReadBytesNative;
            FreeBytes = MacNativeToolkitCApi.ntk_bytes_free;
            ReadString = ReadStringNative;
            FreeString = MacNativeToolkitCApi.ntk_string_free;
            ReadChange = ReadChangeNative;
            FreeChange = MacClipboardCApi.ntk_clipboard_change_free;
#else
            // The Editor has no C ABI: an operation is accepted and stays pending; the readers have nothing to read.
            long next = 0;
            Enter = (_, _) => MacClipboardCApi.ErrorNone;
            AddListener = (MacPasteboardScope? _, double _, IntPtr _, out IntPtr listener) =>
            {
                listener = new IntPtr(++next);
                return MacClipboardCApi.ErrorNone;
            };
            RemoveListener = _ => { };
            CheckForegroundChange = (_, _) => MacClipboardCApi.ErrorNone;
            ReadReadResult = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeReadResult = _ => { };
            ReadSnapshot = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeSnapshot = _ => { };
            ReadBytes = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeBytes = _ => { };
            ReadString = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeString = _ => { };
            ReadChange = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeChange = _ => { };
#endif
        }

        // ── The completion callbacks: function pointers for the C ABI (NULL in the Editor, which never calls it) ──

        internal static IntPtr OnCopyPointer { get; private set; }
        internal static IntPtr OnAppendPointer { get; private set; }
        internal static IntPtr OnClearPointer { get; private set; }
        internal static IntPtr OnReadPointer { get; private set; }
        internal static IntPtr OnReadDataPointer { get; private set; }
        internal static IntPtr OnSnapshotPointer { get; private set; }
        internal static IntPtr OnCreatePasteboardPointer { get; private set; }
        internal static IntPtr OnRemovePasteboardPointer { get; private set; }
        internal static IntPtr OnDetectPatternsPointer { get; private set; }
        internal static IntPtr OnDetectValuesPointer { get; private set; }
        internal static IntPtr OnDetectMetadataPointer { get; private set; }
        internal static IntPtr OnAccessBehaviorPointer { get; private set; }
        internal static IntPtr OnForegroundChangePointer { get; private set; }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // The delegates live in static fields so the collector never moves or frees what the C ABI calls (D-2).
        private static readonly MacClipboardCApi.ChangeCountCallback s_onCopy = OnCopy;
        private static readonly MacClipboardCApi.ChangeCountCallback s_onAppend = OnAppend;
        private static readonly MacClipboardCApi.ChangeCountCallback s_onClear = OnClear;
        private static readonly MacClipboardCApi.ReadCallback s_onRead = OnRead;
        private static readonly MacClipboardCApi.BytesCallback s_onReadData = OnReadData;
        private static readonly MacClipboardCApi.SnapshotCallback s_onSnapshot = OnSnapshot;
        private static readonly MacClipboardCApi.ScopeCallback s_onCreatePasteboard = OnCreatePasteboard;
        private static readonly MacClipboardCApi.DoneCallback s_onRemovePasteboard = OnRemovePasteboard;
        private static readonly MacClipboardCApi.PatternsCallback s_onDetectPatterns = OnDetectPatterns;
        private static readonly MacClipboardCApi.ValuesCallback s_onDetectValues = OnDetectValues;
        private static readonly MacClipboardCApi.MetadataCallback s_onDetectMetadata = OnDetectMetadata;
        private static readonly MacClipboardCApi.AccessBehaviorCallback s_onAccessBehavior = OnAccessBehavior;
        private static readonly MacClipboardCApi.BoolCallback s_onForegroundChange = OnForegroundChange;
        private static readonly MacClipboardCApi.BoolCallback s_onInternalCheck = OnInternalCheck;
        private static readonly MacClipboardCApi.DoneCallback s_onListenerDone = OnListenerDone;
        private static readonly MacClipboardCApi.ChangeCallback s_onChange = OnChange;
        private static readonly IntPtr s_onInternalCheckPointer = Marshal.GetFunctionPointerForDelegate(s_onInternalCheck);
        private static readonly IntPtr s_onListenerDonePointer = Marshal.GetFunctionPointerForDelegate(s_onListenerDone);
        private static readonly IntPtr s_onChangePointer = Marshal.GetFunctionPointerForDelegate(s_onChange);

        static MacClipboardNative()
        {
            Reset();
            OnCopyPointer = Marshal.GetFunctionPointerForDelegate(s_onCopy);
            OnAppendPointer = Marshal.GetFunctionPointerForDelegate(s_onAppend);
            OnClearPointer = Marshal.GetFunctionPointerForDelegate(s_onClear);
            OnReadPointer = Marshal.GetFunctionPointerForDelegate(s_onRead);
            OnReadDataPointer = Marshal.GetFunctionPointerForDelegate(s_onReadData);
            OnSnapshotPointer = Marshal.GetFunctionPointerForDelegate(s_onSnapshot);
            OnCreatePasteboardPointer = Marshal.GetFunctionPointerForDelegate(s_onCreatePasteboard);
            OnRemovePasteboardPointer = Marshal.GetFunctionPointerForDelegate(s_onRemovePasteboard);
            OnDetectPatternsPointer = Marshal.GetFunctionPointerForDelegate(s_onDetectPatterns);
            OnDetectValuesPointer = Marshal.GetFunctionPointerForDelegate(s_onDetectValues);
            OnDetectMetadataPointer = Marshal.GetFunctionPointerForDelegate(s_onDetectMetadata);
            OnAccessBehaviorPointer = Marshal.GetFunctionPointerForDelegate(s_onAccessBehavior);
            OnForegroundChangePointer = Marshal.GetFunctionPointerForDelegate(s_onForegroundChange);
        }

        // Each entry forwards and lets nothing escape into the C ABI (D-9). Handles are freed by the Complete*
        // functions, also when they throw.

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ChangeCountCallback))]
        private static void OnCopy(IntPtr userData, int error, uint systemCode, long changeCount) =>
            Forward(nameof(OnCopy), () => MacClipboardManager.CompleteOwnership(MacClipboardOperations.Copy, error, changeCount));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ChangeCountCallback))]
        private static void OnAppend(IntPtr userData, int error, uint systemCode, long changeCount) =>
            Forward(nameof(OnAppend), () => MacClipboardManager.CompleteOwnership(MacClipboardOperations.Append, error, changeCount));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ChangeCountCallback))]
        private static void OnClear(IntPtr userData, int error, uint systemCode, long changeCount) =>
            Forward(nameof(OnClear), () => MacClipboardManager.CompleteClear(error, changeCount));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ReadCallback))]
        private static void OnRead(IntPtr userData, int error, uint systemCode, IntPtr result) =>
            Forward(nameof(OnRead), () => MacClipboardManager.CompleteRead(error, result));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.BytesCallback))]
        private static void OnReadData(IntPtr userData, int error, uint systemCode, IntPtr data) =>
            Forward(nameof(OnReadData), () => MacClipboardManager.CompleteReadData(error, data));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.SnapshotCallback))]
        private static void OnSnapshot(IntPtr userData, int error, uint systemCode, IntPtr snapshot) =>
            Forward(nameof(OnSnapshot), () => MacClipboardManager.CompleteSnapshot(error, snapshot));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ScopeCallback))]
        private static void OnCreatePasteboard(IntPtr userData, int error, uint systemCode, int kind, IntPtr name) =>
            Forward(nameof(OnCreatePasteboard), () => MacClipboardManager.CompleteCreatePasteboard(error, kind, name));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.DoneCallback))]
        private static void OnRemovePasteboard(IntPtr userData, int error, uint systemCode) =>
            Forward(nameof(OnRemovePasteboard), () => MacClipboardManager.CompleteRemovePasteboard(error));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.PatternsCallback))]
        private static void OnDetectPatterns(IntPtr userData, ulong requestId, int error, uint systemCode, uint patterns) =>
            Forward(nameof(OnDetectPatterns), () => MacClipboardManager.CompleteDetectPatterns(error, patterns));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ValuesCallback))]
        private static void OnDetectValues(IntPtr userData, ulong requestId, int error, uint systemCode, IntPtr valuesJson) =>
            Forward(nameof(OnDetectValues), () => MacClipboardManager.CompleteDetectValues(error, valuesJson));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.MetadataCallback))]
        private static void OnDetectMetadata(IntPtr userData, ulong requestId, int error, uint systemCode, uint types, IntPtr contentType) =>
            Forward(nameof(OnDetectMetadata), () => MacClipboardManager.CompleteDetectMetadata(error, types, contentType));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.AccessBehaviorCallback))]
        private static void OnAccessBehavior(IntPtr userData, int error, uint systemCode, int behavior) =>
            Forward(nameof(OnAccessBehavior), () => MacClipboardManager.CompleteAccessBehavior(error, behavior));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.BoolCallback))]
        private static void OnForegroundChange(IntPtr userData, int error, uint systemCode, int changed) =>
            Forward(nameof(OnForegroundChange), () => MacClipboardManager.CompleteForegroundChange(error, changed));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.BoolCallback))]
        private static void OnInternalCheck(IntPtr userData, int error, uint systemCode, int changed) =>
            Forward(nameof(OnInternalCheck), () => MacClipboardManager.CompleteInternalCheck(userData.ToInt64(), error));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.DoneCallback))]
        private static void OnListenerDone(IntPtr userData, int error, uint systemCode) =>
            Forward(nameof(OnListenerDone), () => MacClipboardManager.CompleteListenerDone(userData.ToInt64(), error));

        [MonoPInvokeCallback(typeof(MacClipboardCApi.ChangeCallback))]
        private static void OnChange(IntPtr userData, IntPtr change) =>
            Forward(nameof(OnChange), () => MacClipboardManager.DeliverChange(userData.ToInt64(), change));

        private static void Forward(string entry, Action complete)
        {
            try
            {
                MacClipboardManager.RecordCallbackThread();
                complete();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[{nameof(MacClipboardNative)}][{entry}] {ex.Message}");
            }
        }

        // ── The C ABI behind the table ──────────────────────────────────────────

        private static int AddListenerNative(MacPasteboardScope? scope, double intervalSeconds, IntPtr userData, out IntPtr listener)
        {
            var allocated = new List<IntPtr>();
            try
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardCApi.ntk_clipboard_add_change_listener_async(
                    nativeScope, intervalSeconds, s_onChangePointer, s_onListenerDonePointer, userData, IntPtr.Zero, out listener);
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        private static int CheckForegroundChangeNative(MacPasteboardScope? scope, IntPtr userData)
        {
            var allocated = new List<IntPtr>();
            try
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardCApi.ntk_clipboard_check_foreground_change_async(nativeScope, s_onInternalCheckPointer, userData, IntPtr.Zero);
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        private static string TypeAt(IntPtr pointer, UIntPtr size) =>
            MacNativeToolkitCApi.ReadUtf8OrNull(pointer, size) ?? throw new InvalidOperationException("a listed type is NULL");

        private static MacClipboardReadContents ReadReadResultNative(IntPtr result)
        {
            long changeCount = MacClipboardCApi.ntk_clipboard_read_result_change_count(result);
            ulong itemCount = MacClipboardCApi.ntk_clipboard_read_result_item_count(result).ToUInt64();
            var items = new List<MacClipboardItem>();
            for (ulong i = 0; i < itemCount; i++)
            {
                var item = (UIntPtr)i;
                ulong typeCount = MacClipboardCApi.ntk_clipboard_read_result_item_type_count(result, item).ToUInt64();
                var representations = new Dictionary<string, byte[]>();
                for (ulong t = 0; t < typeCount; t++)
                {
                    IntPtr type = MacClipboardCApi.ntk_clipboard_read_result_item_type_at(result, item, (UIntPtr)t, out UIntPtr typeSize);
                    string name = TypeAt(type, typeSize);
                    // The type pointer is the result's own NUL-terminated copy, valid until the result is freed.
                    IntPtr data = MacClipboardCApi.ntk_clipboard_read_result_data(result, item, type, out UIntPtr dataSize);
                    if (data == IntPtr.Zero) throw new InvalidOperationException("a listed type has no data");
                    ulong size = dataSize.ToUInt64();
                    if (MacClipboardCApi.IsTooLarge(size)) throw new MacClipboardTooLargeException(size);
                    representations[name] = MacNativeToolkitCApi.ReadBytes(data, size);
                }
                items.Add(new MacClipboardItem(representations));
            }
            return new MacClipboardReadContents(changeCount, items);
        }

        private static SnapshotValues ReadSnapshotNative(IntPtr snapshot)
        {
            long changeCount = MacClipboardCApi.ntk_clipboard_snapshot_change_count(snapshot);
            ulong itemCount = MacClipboardCApi.ntk_clipboard_snapshot_item_count(snapshot).ToUInt64();
            var itemTypes = new List<IReadOnlyList<string>>();
            for (ulong i = 0; i < itemCount; i++)
            {
                var item = (UIntPtr)i;
                ulong typeCount = MacClipboardCApi.ntk_clipboard_snapshot_item_type_count(snapshot, item).ToUInt64();
                var types = new List<string>();
                for (ulong t = 0; t < typeCount; t++)
                    types.Add(TypeAt(MacClipboardCApi.ntk_clipboard_snapshot_item_type_at(snapshot, item, (UIntPtr)t, out UIntPtr size), size));
                itemTypes.Add(types);
            }
            ulong matchingCount = MacClipboardCApi.ntk_clipboard_snapshot_matching_count(snapshot).ToUInt64();
            var matching = new List<int>();
            for (ulong m = 0; m < matchingCount; m++)
            {
                long index = MacClipboardCApi.ntk_clipboard_snapshot_matching_at(snapshot, (UIntPtr)m);
                if (index < 0 || index >= itemTypes.Count) throw new InvalidOperationException($"matching index {index} is out of range");
                matching.Add((int)index);
            }
            return new SnapshotValues(changeCount, itemTypes, matching);
        }

        private static byte[] ReadBytesNative(IntPtr bytes)
        {
            ulong size = MacNativeToolkitCApi.ntk_bytes_size(bytes).ToUInt64();
            if (MacClipboardCApi.IsTooLarge(size)) throw new MacClipboardTooLargeException(size);
            return MacNativeToolkitCApi.ReadBytes(MacNativeToolkitCApi.ntk_bytes_data(bytes), size);
        }

        private static string ReadStringNative(IntPtr value) =>
            MacNativeToolkitCApi.ReadUtf8OrNull(MacNativeToolkitCApi.ntk_string_data(value), MacNativeToolkitCApi.ntk_string_size(value)) ?? "";

        private static MacClipboardChangeEvent ReadChangeNative(IntPtr change)
        {
            int kind = MacClipboardCApi.ntk_clipboard_change_scope_kind(change);
            string? name = MacNativeToolkitCApi.ReadUtf8OrNull(MacClipboardCApi.ntk_clipboard_change_scope_name(change, out UIntPtr size), size);
            long changeCount = MacClipboardCApi.ntk_clipboard_change_count(change);
            return new MacClipboardChangeEvent(MacClipboardCApi.ScopeFrom(kind, name), changeCount);
        }
#endif
    }
}
#endif
