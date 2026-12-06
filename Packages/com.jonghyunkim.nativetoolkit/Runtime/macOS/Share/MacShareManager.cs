#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Share
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    using AOT;
#endif
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
    using UnityEngine;

    /// <summary>
    /// Singleton manager for macOS native sharing service operations.
    /// The class itself compiles for <c>UNITY_STANDALONE_OSX || UNITY_EDITOR</c> so it can be
    /// referenced and tested from the Editor regardless of build target.
    /// </summary>
    /// <remarks>
    /// Calls native-toolkit's C ABI 2.0.0 (<c>Share.h</c>; artifact/macos/share, C ABI design v3). Every call
    /// reports exactly once, through UnityMainThreadDispatcher: <see cref="ShareCompleted"/> first, then the call's own
    /// callback (each call keeps its own; 1.x kept the last one only). A call made inside a callback whose result
    /// C# decides (a failed check) reports in the same dispatcher run, as in 1.x. The content is cleaned the way 1.x did (null items,
    /// unknown types, null values and lists holding null are dropped, with a warning).
    /// </remarks>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Share")]
    public class MacShareManager : MonoBehaviour
    {
        private const string LogTag = "MacShareManager";

        /// <summary>Native operation name for presenting the share picker.</summary>
        public const string OperationShare = "share";

        /// <summary>Native operation name for performing a named service directly.</summary>
        public const string OperationShareViaService = "shareViaService";

        private static MacShareManager? _instance;

        /// <summary>
        /// Singleton instance. Creates and persists a new GameObject if none exists.
        /// </summary>
        public static MacShareManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.Log($"[{LogTag}] Creating new instance of MacShareManager");
                    var go = new GameObject("MacShareManager");
                    _instance = go.AddComponent<MacShareManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        /// <summary>
        /// Raised when a <see cref="Share"/> or <see cref="ShareViaService"/> operation
        /// completes, whether successfully or not.
        /// </summary>
        public event Action<MacShareResult>? ShareCompleted;


        // The accepted shares, by the number passed as user_data (D-1).
        private static readonly MacShareCalls s_calls = new();

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // A static delegate, so its function pointer stays valid for the process (D-7, R-3).
        private static readonly MacShareCApi.ResultCallback s_onResult = OnResult;
        private static readonly IntPtr s_onResultPointer = Marshal.GetFunctionPointerForDelegate(s_onResult);
#endif

        private void Awake()
        {
            Debug.Log($"[{LogTag}][{nameof(Awake)}]");
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _ = UnityMainThreadDispatcher.Instance;
        }

        private void OnDestroy()
        {
            Debug.Log($"[{LogTag}][{nameof(OnDestroy)}]");
            if (_instance != this) return;

            // The callers' callbacks go; the operations and names stay for the completions still to come (D-1).
            s_calls.DropCallbacks();
            _instance = null;
        }

        /// <summary>
        /// Presents the macOS sharing service picker for the given content.
        /// </summary>
        /// <param name="payload">Content to share. A <c>null</c> payload or empty
        /// <see cref="MacShareContentPayload.items"/> results in an immediate failure without a
        /// native call.</param>
        /// <param name="onResult">Optional per-call callback invoked with the result. The global
        /// <see cref="ShareCompleted"/> event always fires first, regardless of this parameter.</param>
        /// <remarks>
        /// Must be invoked from a user-initiated action (e.g. a button click); presenting the
        /// picker outside of a mouseDown event context may result in unstable presentation. See
        /// design doc for details (mouseDown requirement, best-effort / requires manual
        /// verification). Prefer <see cref="ShareViaService"/> when reliability matters.
        /// </remarks>
        public void Share(MacShareContentPayload? payload, Action<MacShareResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(Share)}] itemCount: {payload?.items?.Length ?? 0}, hasCallback: {onResult != null}");
            if (payload == null || payload.items == null || payload.items.Length == 0)
            {
                Reject(OperationShare, onResult, MacShareCApi.NoItems);
                return;
            }
            if (!MacNativeToolkitCApi.IsAvailable)
            {
                Reject(OperationShare, onResult, MacShareCApi.NotAvailable);
                return;
            }

            List<(int Kind, string Value)> items = MacShareCApi.CleanItems(payload.items);
            if (items.Count == 0)
            {
                Reject(OperationShare, onResult, MacShareCApi.NoItems);
                return;
            }
            string[]? excluded = MacShareCApi.CleanList(payload.excludedServiceTitles, "excludedServiceTitles");
            MacShareCApi.WarnOnNul(Values(items, excluded));

            Submit(OperationShare, null, onResult, (allocated, userData) =>
            {
                MacShareCApi.Request request = MacShareCApi.BuildRequest(items, excluded, allocated);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return MacShareCApi.ntk_share_content_async(ref request, s_onResultPointer, userData, IntPtr.Zero);
#else
                return MacShareCApi.ErrorNotSupported;
#endif
            });
        }

        /// <summary>
        /// Performs a single named sharing service directly (no picker UI).
        /// </summary>
        /// <param name="serviceName">Raw <c>NSSharingService.Name</c> value (required, e.g.
        /// <see cref="MacShareServiceNames.MailCompose"/>). Must not be null or empty.</param>
        /// <param name="payload">Content to share. A <c>null</c> payload or empty
        /// <see cref="MacShareContentPayload.items"/> results in an immediate failure without a
        /// native call.</param>
        /// <param name="onResult">Optional per-call callback invoked with the result. The global
        /// <see cref="ShareCompleted"/> event always fires first, regardless of this parameter.</param>
        public void ShareViaService(string serviceName, MacShareContentPayload? payload, Action<MacShareResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(ShareViaService)}] serviceName: {serviceName}, itemCount: {payload?.items?.Length ?? 0}, hasCallback: {onResult != null}");
            if (string.IsNullOrEmpty(serviceName))
            {
                Reject(OperationShareViaService, onResult, MacShareCApi.EmptyServiceName);
                return;
            }
            if (payload == null || payload.items == null || payload.items.Length == 0)
            {
                Reject(OperationShareViaService, onResult, MacShareCApi.NoItems);
                return;
            }
            if (!MacNativeToolkitCApi.IsAvailable)
            {
                Reject(OperationShareViaService, onResult, MacShareCApi.NotAvailable);
                return;
            }

            List<(int Kind, string Value)> items = MacShareCApi.CleanItems(payload.items);
            if (items.Count == 0)
            {
                Reject(OperationShareViaService, onResult, MacShareCApi.NoItems);
                return;
            }
            string[]? recipients = MacShareCApi.CleanList(payload.recipients, "recipients");
            string? subject = MacShareCApi.CleanSubject(payload.subject);
            var values = new List<string?>(Values(items, recipients)) { subject, serviceName };
            MacShareCApi.WarnOnNul(values);

            Submit(OperationShareViaService, serviceName, onResult, (allocated, userData) =>
            {
                MacShareCApi.ServiceRequest request = MacShareCApi.BuildServiceRequest(items, recipients, subject, allocated);
                IntPtr name = MacNativeToolkitCApi.AllocUtf8(serviceName, allocated);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return MacShareCApi.ntk_share_with_service_async(name, ref request, s_onResultPointer, userData, IntPtr.Zero);
#else
                return MacShareCApi.ErrorNotSupported;
#endif
            });
        }

        private static IEnumerable<string?> Values(List<(int Kind, string Value)> items, string[]? list)
        {
            foreach (var item in items) yield return item.Value;
            if (list == null) yield break;
            foreach (string value in list) yield return value;
        }

        /// <summary>
        /// A result decided in C#: <see cref="ShareCompleted"/> then the callback on the next Update, as 1.x did (D-6).
        /// The event is read now, as 1.x's FireShareResult did.
        /// </summary>
        private static void Reject(string operation, Action<MacShareResult>? onResult, string message)
        {
            MacShareResult result = MacShareResult.Failure(operation, message);
            Action<MacShareResult>? common = _instance?.ShareCompleted;
            UnityMainThreadDispatcher.Instance.Enqueue(() => InvokeInOrder(result, common, onResult));
        }

        /// <summary>
        /// Registers the share, builds and calls through <paramref name="show"/> (the C ABI on a player, a fake in the
        /// tests) and frees what was allocated. A rejection or an exception drops the share and reports it like a check
        /// that failed (D-1, D-6).
        /// </summary>
        internal static void Submit(string operation, string? serviceName, Action<MacShareResult>? onResult, Func<List<IntPtr>, IntPtr, int> show)
        {
            var allocated = new List<IntPtr>();
            long number = s_calls.Add(operation, serviceName, onResult);
            string? failure = null;
            try
            {
                int error = show(allocated, new IntPtr(number));
                if (error != MacShareCApi.ErrorNone)
                {
                    s_calls.Remove(number);
                    failure = MacShareCApi.EntryFailureMessage(error);
                    Debug.LogError($"[{LogTag}][{operation}] {failure}");
                }
            }
            catch (Exception ex)
            {
                s_calls.Remove(number);
                Debug.LogError($"[{LogTag}][{operation}] {ex.Message}");
                failure = $"Internal error: {ex.Message}";
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
            if (failure != null) Reject(operation, onResult, failure);
        }

        /// <summary>
        /// A completion (D-1, D-7, D-12): takes the share of <paramref name="number"/>, makes its result with the
        /// operation and name the table kept, copies <see cref="ShareCompleted"/> of the current instance now (as 1.x
        /// did), and calls it and the share's callback on the next Update. A number the table does not hold is logged
        /// and dropped.
        /// </summary>
        internal static void Complete(long number, int error, bool completed, string? chosenService)
        {
            if (!s_calls.TryTake(number, out MacShareCalls.Call call))
            {
                Debug.LogWarning($"[{LogTag}] A completion for an unknown share ({number}) was dropped.");
                return;
            }
            MacShareResult result = MacShareCApi.ToResult(call.Operation, call.ServiceName, error, completed, chosenService);
            Action<MacShareResult>? common = _instance?.ShareCompleted;
            Action<MacShareResult>? perCall = call.Callback;
            UnityMainThreadDispatcher.Instance.Enqueue(() => InvokeInOrder(result, common, perCall));
        }

        /// <summary>The shares waiting for their completion (tests).</summary>
        internal static MacShareCalls Calls => s_calls;

        /// <summary>
        /// What the C ABI's completion brings, before <see cref="Complete"/>: NONE without a result, and a result that
        /// cannot be read, are UNKNOWN, so the share is still reported and taken out of the table (D-7; implementation
        /// review v1, Codex C-1, R-1, R-2). Internal so that EditMode checks it without the C ABI.
        /// </summary>
        internal static void CompleteFromNative(long number, int error, bool hasResult, Func<(bool Completed, string? Service)> read)
        {
            bool completed = false;
            string? service = null;
            if (error == MacShareCApi.ErrorNone)
            {
                if (!hasResult)
                {
                    error = MacShareCApi.ErrorUnknown;
                }
                else
                {
                    try
                    {
                        (completed, service) = read();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[{LogTag}] Could not read a share result: {ex.Message}");
                        error = MacShareCApi.ErrorUnknown;
                    }
                }
            }
            Complete(number, error, completed, service);
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        /// <summary><c>ntk_share_result_fn</c>, on the main thread: reads, frees, and passes the values on (D-7).</summary>
        [MonoPInvokeCallback(typeof(MacShareCApi.ResultCallback))]
        private static void OnResult(IntPtr userData, int error, uint systemCode, IntPtr result)
        {
            try
            {
                CompleteFromNative(userData.ToInt64(), error, result != IntPtr.Zero, () =>
                {
                    bool completed = MacShareCApi.ntk_share_result_completed(result) == 1;
                    string? service = MacNativeToolkitCApi.ReadUtf8OrNull(MacShareCApi.ntk_share_result_service_name(result, out UIntPtr size), size);
                    return (completed, service);
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(OnResult)}] {ex.Message}");
            }
            finally
            {
                if (result != IntPtr.Zero) MacShareCApi.ntk_share_result_free(result);
            }
        }
#endif

        /// <summary>
        /// Invokes the common event followed by the per-call callback, swallowing any exception
        /// raised by either. Extracted as a pure, Unity-lifecycle-independent helper so dispatch
        /// order and exception handling can be verified directly from EditMode tests.
        /// </summary>
        /// <param name="result">Result to dispatch.</param>
        /// <param name="common">Common event snapshot (invoked first).</param>
        /// <param name="perCall">Per-call callback snapshot (invoked second).</param>
        internal static void InvokeInOrder(MacShareResult result, Action<MacShareResult>? common, Action<MacShareResult>? perCall)
        {
            // Each in its own try: a ShareCompleted subscriber that throws no longer takes the call's own callback
            // with it, so every call reports exactly once (1.x skipped it; implementation review v1, Codex C-2).
            try
            {
                common?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(InvokeInOrder)}] {ex.Message}");
            }
            try
            {
                perCall?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(InvokeInOrder)}] {ex.Message}");
            }
        }
    }
}
#endif
