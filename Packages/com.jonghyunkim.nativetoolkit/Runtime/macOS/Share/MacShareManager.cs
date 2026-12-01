#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Share
{
    using System;
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using UnityEngine;

    /// <summary>
    /// Singleton manager for macOS native sharing service operations.
    /// The class itself compiles for <c>UNITY_STANDALONE_OSX || UNITY_EDITOR</c> so it can be
    /// referenced and tested from the Editor regardless of build target.
    /// </summary>
    /// <remarks>
    /// Unavailable until stage 3 of the C ABI migration moves it to native-toolkit 2.0.0
    /// (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6): the 1.x bridge it called is gone, so every
    /// call that passes the checks below fails the way the Editor always did.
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


        // Per-call user callbacks (stored between native call and result callback).
        // Note: last-registered callback wins when the same operation is called concurrently.
        private static Action<MacShareResult>? s_onShare;
        private static Action<MacShareResult>? s_onShareViaService;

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

            s_onShare = null;
            s_onShareViaService = null;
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

            s_onShare = onResult;

            if (payload == null || payload.items == null || payload.items.Length == 0)
            {
                FireShareResult(MacShareResult.Failure(OperationShare, "No shareable items were provided."));
                return;
            }

            FireShareResult(MacShareResult.Failure(OperationShare, "macOS share is only available on a macOS Standalone player."));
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

            s_onShareViaService = onResult;

            if (string.IsNullOrEmpty(serviceName))
            {
                FireShareViaServiceResult(MacShareResult.Failure(OperationShareViaService, "Sharing service name must not be empty."));
                return;
            }

            if (payload == null || payload.items == null || payload.items.Length == 0)
            {
                FireShareViaServiceResult(MacShareResult.Failure(OperationShareViaService, "No shareable items were provided."));
                return;
            }

            FireShareViaServiceResult(MacShareResult.Failure(OperationShareViaService, "macOS share is only available on a macOS Standalone player."));
        }

        private static void FireShareResult(MacShareResult result)
        {
            var cb = s_onShare; // snapshot (guards against overlapping calls)
            s_onShare = null;
            var common = _instance?.ShareCompleted;
            UnityMainThreadDispatcher.Instance.Enqueue(() => InvokeInOrder(result, common, cb));
        }

        private static void FireShareViaServiceResult(MacShareResult result)
        {
            var cb = s_onShareViaService; // snapshot (guards against overlapping calls)
            s_onShareViaService = null;
            var common = _instance?.ShareCompleted;
            UnityMainThreadDispatcher.Instance.Enqueue(() => InvokeInOrder(result, common, cb));
        }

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
            try
            {
                common?.Invoke(result);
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
