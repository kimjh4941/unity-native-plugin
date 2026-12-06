#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
    using UnityEngine;

    /// <summary>
    /// Singleton manager for macOS native clipboard operations, on native-toolkit 2.0.0's C ABI
    /// (artifact/macos/clipboard, C ABI design v5).
    /// <para>
    /// <b>Threading.</b> Every member, including <see cref="Instance"/>, must be used from the
    /// Unity main thread. Calling an instance method from another thread is rejected with
    /// <see cref="MacClipboardErrorCodes.MainThreadRequired"/>; the <see cref="Instance"/> getter
    /// itself cannot be guarded, because it may create a GameObject before any check could run.
    /// </para>
    /// <para>
    /// <b>Concurrency.</b> Each operation is single-flight, as in 1.x: a second call while one is
    /// pending fails immediately with <see cref="MacClipboardErrorCodes.Busy"/> and leaves the
    /// pending call untouched. Different operations still run concurrently.
    /// </para>
    /// <para>
    /// <b>Results decided during the call.</b> A check that 1.x made in its native layer (an empty
    /// content, an item without representations, an invalid type, an empty filter or pattern set, an
    /// interval out of range, a missing <see cref="ReadData"/> type) and a request the C ABI turns away
    /// are reported on a later frame, through the same path as a completion, and the call keeps its
    /// single-flight mark until then, as 1.x's did (design D-5).
    /// </para>
    /// <para>
    /// <b>Lifetime.</b> Destroying this Manager is not supported. Once <c>OnDestroy</c> has run,
    /// every operation is rejected with <see cref="MacClipboardErrorCodes.ManagerDestroyed"/> and
    /// late native callbacks are discarded, because a callback from the destroyed lifetime would
    /// otherwise be delivered to a freshly started call. See <see cref="IsTerminated"/>.
    /// </para>
    /// <para>
    /// <b>Request size.</b> <see cref="MacClipboardLimits.MaxRequestBytes"/> is the effective limit
    /// callers see. It is enforced here, as in 1.x.
    /// </para>
    /// <para>
    /// The class compiles for <c>UNITY_STANDALONE_OSX || UNITY_EDITOR</c> so it can be referenced
    /// and tested from the Editor regardless of build target. In the Editor every call that passes
    /// the argument checks is rejected with <see cref="MacClipboardErrorCodes.BridgeUnavailable"/>.
    /// </para>
    /// <para>
    /// Intentional deviation from the "log every parameter" rule in csharp.md: clipboard content
    /// may hold passwords or tokens, so what is logged is limited to shapes, counts and flags,
    /// never a payload and never a pasteboard name. This matches the native <c>ClipboardLog</c>
    /// redaction policy.
    /// </para>
    /// <para>
    /// Two caller-supplied settings are logged by value as an exception: the uniform type
    /// identifier passed to <see cref="ReadData"/> and the interval passed to
    /// <see cref="StartObserving"/>. Neither is clipboard content, and each is the only way to
    /// tell why a call was rejected.
    /// </para>
    /// <para>
    /// Intentional deviation from the "log on the first line of every method" rule in csharp.md:
    /// the entry log is emitted after the guard chain, not before it. The main-thread check has to
    /// precede everything, including the log itself, because <c>Debug.Log</c> must not be called
    /// off the Unity main thread.
    /// </para>
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Clipboard")]
    public class MacClipboardManager : MonoBehaviour
    {
        private const string LogTag = "MacClipboardManager";

        private const string ResponseParseFailedMessage = "The native result could not be parsed.";

        // ── Singleton and static state ──────────────────────────────────────────

        private static MacClipboardManager? _instance;

        // Captured on the main thread in Awake so every dispatch can enqueue without touching
        // UnityMainThreadDispatcher.Instance, whose getter creates a GameObject and is main-thread
        // only. The dispatcher owns itself (DontDestroyOnLoad); this is a non-owning reference.
        // Taken again on the main thread when it was destroyed (design D-5).
        private static UnityMainThreadDispatcher? s_dispatcher;
        private static int s_mainThreadId;
        private static bool s_isTerminated;

        /// <summary>
        /// Whether the Manager has been destroyed. Every operation is rejected from that point on,
        /// and a recreated instance does not clear it. Reset only at the start of a new Play
        /// session or app launch.
        /// </summary>
        public static bool IsTerminated => s_isTerminated;

        /// <summary>
        /// Singleton instance. Creates and persists a new GameObject if none exists.
        /// <para>
        /// Unity main thread only: the getter may create a GameObject, which cannot be done from a
        /// background thread and cannot be guarded before it happens.
        /// </para>
        /// <para>
        /// Fetching a fresh instance after the Manager was destroyed does not revive it. The new
        /// instance has no subscribers and every operation on it is still rejected with
        /// <see cref="MacClipboardErrorCodes.ManagerDestroyed"/>.
        /// </para>
        /// </summary>
        public static MacClipboardManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.Log($"[{LogTag}] Creating new instance of MacClipboardManager");
                    var go = new GameObject("MacClipboardManager");
                    _instance = go.AddComponent<MacClipboardManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // ── Events ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when copy or append completes, on success and failure alike. Inspect
        /// <see cref="MacClipboardOwnershipResult.Operation"/> to tell them apart.
        /// Always invoked before the per-call callback.
        /// <para>
        /// A rejected call raises this event on the instance the call was made on. A caller holding
        /// a reference taken before destruction therefore still receives the rejection; one that
        /// re-fetches <see cref="Instance"/> after destruction does not, because that is a
        /// different instance with no subscribers. The per-call callback fires in both cases.
        /// </para>
        /// </summary>
        public event Action<MacClipboardOwnershipResult>? OwnershipChanged;

        /// <summary>
        /// Raised when a read completes, on success and failure alike.
        /// Always invoked before the per-call callback. See <see cref="OwnershipChanged"/> for how
        /// this behaves after the Manager has been destroyed.
        /// </summary>
        public event Action<MacClipboardReadResult>? ReadCompleted;

        /// <summary>
        /// Raised when a typed data read completes, on success and failure alike.
        /// Always invoked before the per-call callback. See <see cref="OwnershipChanged"/> for how
        /// this behaves after the Manager has been destroyed.
        /// </summary>
        public event Action<MacClipboardReadDataResult>? ReadDataCompleted;

        /// <summary>
        /// Raised when a clear completes, on success and failure alike.
        /// Always invoked before the per-call callback. See <see cref="OwnershipChanged"/> for how
        /// this behaves after the Manager has been destroyed.
        /// </summary>
        public event Action<MacClipboardChangeCountResult>? ClearCompleted;

        /// <summary>
        /// Raised when an operation that returns no value completes, on success and failure alike.
        /// Inspect <see cref="MacClipboardOperationResult.Operation"/> to tell them apart.
        /// Always invoked before the per-call callback. See <see cref="OwnershipChanged"/> for how
        /// this behaves after the Manager has been destroyed.
        /// </summary>
        public event Action<MacClipboardOperationResult>? ClipboardOperationCompleted;

        /// <summary>
        /// Raised when a snapshot completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardSnapshotResult>? SnapshotCompleted;

        /// <summary>
        /// Raised when a pasteboard creation completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacPasteboardScopeResult>? PasteboardCreated;

        /// <summary>
        /// Raised when a pattern detection completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardDetectedPatternsResult>? PatternsDetected;

        /// <summary>
        /// Raised when a value detection completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardDetectedValuesResult>? ValuesDetected;

        /// <summary>
        /// Raised when a metadata detection completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardDetectedMetadataResult>? MetadataDetected;

        /// <summary>
        /// Raised when an access-behaviour query completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardAccessBehaviorResult>? AccessBehaviorChecked;

        /// <summary>
        /// Raised when a foreground-change check completes, on success and failure alike.
        /// Always invoked before the per-call callback.
        /// </summary>
        public event Action<MacClipboardForegroundChangeResult>? ForegroundChangeChecked;

        /// <summary>
        /// Raised for every clipboard change reported by an active observation.
        /// Always invoked before the per-call <c>onChanged</c> registration.
        /// <para>
        /// Only a successful <see cref="StartObserving"/> makes this fire, and only that call's
        /// registration receives events. A restart that is still in flight does not divert them.
        /// </para>
        /// </summary>
        public event Action<MacClipboardChangeEvent>? ClipboardChanged;

        // ── Per-call callback slots ─────────────────────────────────────────────
        // One slot per operation. Single-flight caps the pending calls per operation at one, so a
        // single slot is enough. Touched only from the Unity main thread.

        private static Action<MacClipboardOwnershipResult>? s_onCopy;
        private static Action<MacClipboardOwnershipResult>? s_onAppend;
        private static Action<MacClipboardReadResult>? s_onRead;
        private static Action<MacClipboardReadDataResult>? s_onReadData;
        private static Action<MacClipboardChangeCountResult>? s_onClear;
        private static Action<MacClipboardSnapshotResult>? s_onSnapshot;
        private static Action<MacPasteboardScopeResult>? s_onCreatePasteboard;
        private static Action<MacClipboardOperationResult>? s_onRemovePasteboard;
        private static Action<MacClipboardDetectedPatternsResult>? s_onDetectPatterns;
        private static Action<MacClipboardDetectedValuesResult>? s_onDetectValues;
        private static Action<MacClipboardDetectedMetadataResult>? s_onDetectMetadata;
        private static Action<MacClipboardAccessBehaviorResult>? s_onAccessBehavior;
        private static Action<MacClipboardForegroundChangeResult>? s_onCheckForegroundChange;
        private static Action<MacClipboardOperationResult>? s_onStartObserving;
        private static Action<MacClipboardOperationResult>? s_onStopObserving;

        // What a completion needs from its call and the C ABI does not hand back (D-7): the scope of the write, how
        // a snapshot's matches are made, and the kind of pasteboard requested.
        private static MacPasteboardScope s_copyScope = MacPasteboardScope.General;
        private static MacPasteboardScope s_appendScope = MacPasteboardScope.General;
        private static MacClipboardCApi.SnapshotMatch s_snapshotMatch;
        private static MacPasteboardCreationRequestKind s_createKind;

        // ── Change listeners (design D-2, D-8) ──────────────────────────────────
        // The current listener delivers events to s_onChanged. A start adds a new listener as pending; it becomes
        // current once its done and the restart's own foreground check have come, and only then is the previous one
        // removed, so a failed restart keeps the observation it had (MC-33b). Each listener's user_data is its
        // generation, never 0; events and completions of any other generation are dropped. A handle is set to zero
        // before it is removed, so it is never removed twice (F-6).

        private static IntPtr s_currentListener;
        private static long s_currentGeneration;
        private static Action<MacClipboardChangeEvent>? s_onChanged;

        private static IntPtr s_pendingListener;
        private static long s_pendingGeneration;
        private static Action<MacClipboardChangeEvent>? s_pendingOnChanged;
        private static MacPasteboardScope? s_pendingScope;

        private static long s_lastGeneration;

        // Whether the start holding the observation mark has not reported yet (the exception rule of D-8).
        private static bool s_startResultPending;

        // Operations awaiting a native callback. Touched only from the Unity main thread (public
        // API is guarded, native callbacks arrive on the main thread), so no lock is needed.
        private static readonly HashSet<string> s_inFlight = new();

        // ── Results decided during a call (design D-5) ──────────────────────────
        // Kept in order with the frame they were queued in. MacClipboardLaterPump hands them to the operation's
        // completion path on a later frame; the call keeps its mark until then. Dropped after destroy or reset.

        private readonly struct Later
        {
            internal Later(int frame, int lifetime, string operation, Action fire)
            {
                Frame = frame;
                Lifetime = lifetime;
                Operation = operation;
                Fire = fire;
            }

            internal int Frame { get; }
            internal int Lifetime { get; }
            internal string Operation { get; }
            internal Action Fire { get; }
        }

        private static readonly List<Later> s_later = new();
        private static int s_lifetime;

        // Set while DeliverLater runs a result: Dispatch then checks the lifetime again when the dispatcher runs it,
        // so a destroy or reset between the two drops it too (implementation review v1, Codex C-1).
        private static int? s_laterLifetime;
        private static MacClipboardLaterPump? s_pump;

        // ── Lifecycle ───────────────────────────────────────────────────────────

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

            s_mainThreadId = Thread.CurrentThread.ManagedThreadId;
            s_dispatcher = UnityMainThreadDispatcher.Instance;

            if (s_isTerminated)
            {
                Debug.LogError(
                    $"[{LogTag}][{nameof(Awake)}] Recreated after destruction; all operations are rejected.");
            }
        }

        private void OnDestroy()
        {
            Debug.Log($"[{LogTag}][{nameof(OnDestroy)}]");
            if (_instance != this) return;

            // Set the tombstone before any native call. A P/Invoke below can throw, and a
            // partially applied teardown would leave the Manager recreatable with late callbacks
            // undiscarded, defeating the guarantee this tombstone exists to provide.
            s_isTerminated = true;

            RunDestroyCleanup(
                stop: StopObservingForTeardown,
                managedCleanup: () =>
                {
                    try { ClearAllPendingCallbacks(); }
                    finally { _instance = null; }
                });

            // s_dispatcher is deliberately left set: post-destruction rejections still need it.
        }

        /// <summary>
        /// Removes the current listener and the one a restart added, each once (design D-8, R-6), whatever stage
        /// the restart was in. Their late completions and events are discarded by the tombstone.
        /// </summary>
        private static void StopObservingForTeardown()
        {
            IntPtr current = s_currentListener;
            IntPtr pending = s_pendingListener;
            s_currentListener = IntPtr.Zero;
            s_pendingListener = IntPtr.Zero;
            s_currentGeneration = 0;
            s_pendingGeneration = 0;
            Debug.Log($"[{LogTag}][{nameof(StopObservingForTeardown)}] current: {current != IntPtr.Zero}, pending: {pending != IntPtr.Zero}");
            try
            {
                if (current != IntPtr.Zero) MacClipboardNative.RemoveListener(current);
            }
            finally
            {
                if (pending != IntPtr.Zero) MacClipboardNative.RemoveListener(pending);
            }
        }

        /// <summary>
        /// Runs the two teardown steps with the exception boundary the destroy contract needs:
        /// managedCleanup always runs, even when stop throws.
        /// <para>
        /// Pure with respect to Manager state, so tests can pass throwing actions directly instead
        /// of the Manager exposing a mutable, swappable hook that would also ship in player builds.
        /// </para>
        /// </summary>
        /// <param name="stop">Stops native change observation.</param>
        /// <param name="managedCleanup">Clears managed state. Always invoked.</param>
        internal static void RunDestroyCleanup(Action stop, Action managedCleanup)
        {
            try
            {
                stop();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(RunDestroyCleanup)}] stop: {ex.Message}");
            }
            finally
            {
                try
                {
                    managedCleanup();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{LogTag}][{nameof(RunDestroyCleanup)}] managed: {ex.Message}");
                }
            }
        }

        // Static state outlives an Editor Play session when "Reload Domain" is disabled, so a test
        // that destroys the Manager would leave every later test rejected. Reset at the start of
        // each Play session and app launch, where no native call can be outstanding yet.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => ResetCore();

#if UNITY_EDITOR
        /// <summary>
        /// Test-only reset of the lifetime tombstone, all static call state and the native table.
        /// <para>
        /// Safe in the Editor because no native call is ever issued there (the native table's
        /// defaults accept a call without making it), so no callback can be outstanding. Compiled
        /// out of player builds precisely because that reasoning does not hold on device.
        /// </para>
        /// </summary>
        internal static void ResetForTests() => ResetCore();
#endif

        // Single reset core shared by the Play-session hook and the Editor-only test seam so the
        // two can never drift apart. Resets every mutable static except _instance, whose lifetime
        // is owned by Unity.
        private static void ResetCore()
        {
            s_isTerminated = false;
            s_dispatcher = null;
            s_mainThreadId = 0;
            s_callbackThreadSamples = 0;
            s_callbackThreadMismatches = 0;
            s_callbackThreadReported = 0;
            s_callbackMismatchReported = 0;
            s_currentListener = IntPtr.Zero;
            s_pendingListener = IntPtr.Zero;
            s_lastGeneration = 0;
#if UNITY_EDITOR
            BridgeAvailableOverrideForTests = false;
            MaxRequestBytesOverrideForTests = null;
            MacClipboardNative.Reset();
#endif
            ClearAllPendingCallbacks();
        }

        private static void ClearAllPendingCallbacks()
        {
            s_onCopy = null;
            s_onAppend = null;
            s_onRead = null;
            s_onReadData = null;
            s_onClear = null;
            s_onSnapshot = null;
            s_onCreatePasteboard = null;
            s_onRemovePasteboard = null;
            s_onDetectPatterns = null;
            s_onDetectValues = null;
            s_onDetectMetadata = null;
            s_onAccessBehavior = null;
            s_onCheckForegroundChange = null;
            s_onStartObserving = null;
            s_onStopObserving = null;
            s_onChanged = null;
            s_pendingOnChanged = null;
            s_pendingScope = null;
            s_currentGeneration = 0;
            s_pendingGeneration = 0;
            s_startResultPending = false;
            s_copyScope = MacPasteboardScope.General;
            s_appendScope = MacPasteboardScope.General;

            // The results decided during a call belong to this lifetime (D-5, R-13).
            s_later.Clear();
            s_lifetime++;

            s_inFlight.Clear();
        }

        // ── Single-flight ───────────────────────────────────────────────────────

        /// <summary>
        /// Marks an operation as in flight.
        /// </summary>
        /// <param name="inFlight">Set tracking pending operations.</param>
        /// <param name="inFlightKey">Single-flight key.</param>
        /// <returns><c>false</c> when a call for the same key is already pending.</returns>
        internal static bool TryBeginOperation(HashSet<string> inFlight, string inFlightKey) =>
            inFlight.Add(inFlightKey);

        /// <summary>
        /// Releases an operation's in-flight marker. Safe to call when it is not marked.
        /// </summary>
        /// <param name="inFlight">Set tracking pending operations.</param>
        /// <param name="inFlightKey">Single-flight key.</param>
        internal static void EndOperation(HashSet<string> inFlight, string inFlightKey) =>
            inFlight.Remove(inFlightKey);

        private static bool IsMainThread() => Thread.CurrentThread.ManagedThreadId == s_mainThreadId;

#if UNITY_EDITOR
        /// <summary>
        /// Test-only switch that makes the guard chain treat the C ABI as reachable, so tests can
        /// drive the real pending slots, in-flight set and rejection paths instead of a stand-in
        /// state model.
        /// <para>
        /// It does not disable any safety guard: the native table's Editor defaults accept a call
        /// without making it, so an operation started this way stays pending until a test delivers
        /// its result through one of the internal <c>Complete*</c> functions. Compiled out of player
        /// builds.
        /// </para>
        /// </summary>
        internal static bool BridgeAvailableOverrideForTests { get; set; }

        /// <summary>
        /// Test-only override of the request size limit, so the
        /// <see cref="MacClipboardErrorCodes.RequestTooLarge"/> path can be driven with a small
        /// payload. <see cref="MacClipboardLimits.MaxRequestBytes"/> is a const and cannot be
        /// swapped, and allocating the real 32 MiB would make the test needlessly heavy.
        /// </summary>
        internal static long? MaxRequestBytesOverrideForTests { get; set; }
#endif

        /// <summary>
        /// Whether an operation may go on to the C ABI: a macOS player whose native-toolkit speaks
        /// major version 2 (design D-1). The Editor reads the test switch.
        /// </summary>
        private static bool IsBridgeAvailable()
        {
#if UNITY_EDITOR
            return BridgeAvailableOverrideForTests;
#else
            return MacNativeToolkitCApi.IsAvailable;
#endif
        }

        // ── Dispatcher ──────────────────────────────────────────────────────────

        /// <summary>
        /// The dispatcher to enqueue on. Main thread only: Unity's null operator is used deliberately,
        /// so a dispatcher whose GameObject was destroyed is detected, and it is taken again (design D-5,
        /// R3-3). Enqueuing onto a destroyed dispatcher would succeed silently and the result would never
        /// be flushed by Update.
        /// </summary>
        private static UnityMainThreadDispatcher? LiveDispatcher(string caller)
        {
            UnityMainThreadDispatcher? dispatcher = s_dispatcher;
            if (dispatcher != null) return dispatcher;
            if (!Application.isPlaying)
            {
                Debug.LogError($"[{LogTag}][{caller}] No dispatcher; result dropped.");
                return null;
            }
            Debug.LogWarning($"[{LogTag}][{caller}] The dispatcher was destroyed; taking it again.");
            dispatcher = UnityMainThreadDispatcher.Instance;
            s_dispatcher = dispatcher;
            return dispatcher;
        }

        // ── Rejection dispatch ──────────────────────────────────────────────────

        /// <summary>
        /// Dispatches a result for a call that was rejected before it ever became the pending call.
        /// <para>
        /// This path must not touch the pending per-call slot or the in-flight set: the rejected
        /// call never owned either, and the in-flight marker belongs to a different call that is
        /// still running. Routing a rejection through the normal path would steal the in-flight
        /// owner's callback and release its marker.
        /// </para>
        /// </summary>
        private static void DispatchRejectedResult<TResult>(
            TResult result,
            Action<TResult>? common,
            Action<TResult>? rejectedCallback)
        {
            UnityMainThreadDispatcher? dispatcher = LiveDispatcher(nameof(DispatchRejectedResult));
            if (dispatcher == null) return;
            dispatcher.Enqueue(() => InvokeInOrder(result, common, rejectedCallback));
        }

        /// <summary>
        /// Rejection path for a call that arrived off the Unity main thread.
        /// <para>
        /// Everything needing Unity state (the common event snapshot and the log line) happens
        /// inside the enqueued closure, which runs on the main thread. Off the main thread this
        /// touches only a plain reference read and the dispatcher's lock-protected Enqueue. The
        /// Unity <c>==</c> overload is deliberately avoided: it inspects the native object.
        /// </para>
        /// </summary>
        private static void DispatchOffThreadRejection<TResult>(
            TResult result,
            Func<Action<TResult>?> commonSelector,
            Action<TResult>? rejectedCallback,
            string operation)
        {
            UnityMainThreadDispatcher? dispatcher = s_dispatcher;
            if ((object?)dispatcher == null)
            {
                return; // nothing can be done safely from this thread
            }

            dispatcher!.Enqueue(() =>
            {
                Debug.LogError($"[{LogTag}] {operation} was called off the Unity main thread; rejected.");
                InvokeInOrder(result, commonSelector(), rejectedCallback);
            });
        }

        /// <summary>
        /// Invokes the common event first, then the per-call callback. Each is wrapped in its own
        /// try/catch so a throwing subscriber cannot suppress the other, and so no exception
        /// escapes into the native caller.
        /// Extracted as a pure, Unity-lifecycle-independent helper for EditMode tests.
        /// </summary>
        /// <typeparam name="TResult">Result type being dispatched.</typeparam>
        /// <param name="result">Result to dispatch.</param>
        /// <param name="common">Common event snapshot, invoked first.</param>
        /// <param name="perCall">Per-call callback snapshot, invoked second.</param>
        internal static void InvokeInOrder<TResult>(TResult result, Action<TResult>? common, Action<TResult>? perCall)
        {
            try
            {
                common?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(InvokeInOrder)}] common: {ex.Message}");
            }

            try
            {
                perCall?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(InvokeInOrder)}] perCall: {ex.Message}");
            }
        }

        // ── Guard chain ─────────────────────────────────────────────────────────

        private static string MainThreadMessage(string operation) =>
            $"{operation} must be called from the Unity main thread.";

        private static string DestroyedMessage(string operation) =>
            $"{operation} is unavailable: MacClipboardManager has been destroyed.";

        private static string UnavailableMessage(string operation) =>
            $"{operation} is only available on a macOS Standalone player.";

        private static string BusyMessage(string operation) =>
            $"{operation} is already in progress.";

        private static string CouldNotStartMessage(string operation) =>
            $"{operation} could not be started.";

        // The observation operations share one single-flight key, so the generic
        // "startObserving is already in progress." would be a lie when a stop is the one running.
        private static string ObservationBusyMessage() =>
            "Another observation control call is already in progress.";

        private static string RequestTooLargeMessage(long limitBytes) =>
            $"Clipboard content exceeds the {limitBytes} byte request limit.";

        private const string UndefinedPatternMessage = "patterns contain a value outside MacClipboardDetectionPattern.";

        /// <summary>
        /// Runs stages 1 to 4 of the guard chain: main thread, tombstone, arguments, platform.
        /// <para>
        /// It deliberately stops short of the in-flight marker so the caller can check its request
        /// in between: a failure there cannot strand the marker. After the destroyed check it
        /// also makes sure the later pump exists (design D-5, C4-1).
        /// </para>
        /// </summary>
        /// <typeparam name="TResult">Result type of the operation.</typeparam>
        /// <param name="operation">Operation name, used in messages and logs.</param>
        /// <param name="onResult">Per-call callback of the rejected call.</param>
        /// <param name="commonSelector">
        /// Reads the common event off the instance the call was made on. Evaluated lazily so the
        /// off-thread path can read it from the main thread.
        /// </param>
        /// <param name="failure">Builds a failure result from a code and a message.</param>
        /// <param name="validate">Optional argument validation, run as stage 3.</param>
        /// <returns><c>false</c> when the call was rejected and already dispatched.</returns>
        private static bool TryPassGuards<TResult>(
            string operation,
            Action<TResult>? onResult,
            Func<Action<TResult>?> commonSelector,
            Func<int, string, TResult> failure,
            Func<(int Code, string Message)?>? validate = null)
        {
            // 1. Main thread. Must precede everything else, including the entry log.
            if (!IsMainThread())
            {
                DispatchOffThreadRejection(
                    failure(MacClipboardErrorCodes.MainThreadRequired, MainThreadMessage(operation)),
                    commonSelector,
                    onResult,
                    operation);
                return false;
            }

            // 2. Destroyed. Rejected regardless of argument validity.
            if (s_isTerminated)
            {
                Debug.LogWarning($"[{LogTag}] {operation} rejected: the Manager has been destroyed.");
                DispatchRejectedResult(
                    failure(MacClipboardErrorCodes.ManagerDestroyed, DestroyedMessage(operation)),
                    commonSelector(),
                    onResult);
                return false;
            }

            // After the destroyed check, so nothing is created for a call that cannot queue anything (review v1, R-10).
            EnsurePump();

            // 3. Arguments.
            if (validate != null)
            {
                (int Code, string Message)? invalid = validate();
                if (invalid.HasValue)
                {
                    Debug.LogError($"[{LogTag}] {operation} rejected: {invalid.Value.Message}");
                    DispatchRejectedResult(
                        failure(invalid.Value.Code, invalid.Value.Message),
                        commonSelector(),
                        onResult);
                    return false;
                }
            }

            // 4. Platform.
            if (!IsBridgeAvailable())
            {
                Debug.LogWarning($"[{LogTag}] {operation} rejected: not running on a macOS Standalone player.");
                DispatchRejectedResult(
                    failure(MacClipboardErrorCodes.BridgeUnavailable, UnavailableMessage(operation)),
                    commonSelector(),
                    onResult);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Stage 5: a check of the request that 1.x made before its busy mark, rejected at once without taking
        /// the marker (design D-4 (b) and (d), and the undefined pattern).
        /// </summary>
        private static bool RejectNow<TResult>(
            string operation,
            int code,
            string message,
            Func<Action<TResult>?> commonSelector,
            Action<TResult>? onResult,
            Func<int, string, TResult> failure)
        {
            Debug.LogWarning($"[{LogTag}] {operation} rejected: {code}");
            DispatchRejectedResult(failure(code, message), commonSelector(), onResult);
            return true;
        }

        /// <summary>Stage 5 for a scope: a name with U+0000 is 1505 at once (design D-4 (d), a known difference).</summary>
        private static bool RejectInvalidName<TResult>(
            string operation,
            MacPasteboardScope? scope,
            Func<Action<TResult>?> commonSelector,
            Action<TResult>? onResult,
            Func<int, string, TResult> failure) =>
            MacClipboardCApi.HasInvalidName(scope) && RejectNow(
                operation, MacClipboardErrorCodes.InvalidPasteboardName,
                MacClipboardCApi.Message(MacClipboardErrorCodes.InvalidPasteboardName), commonSelector, onResult, failure);

        /// <summary>Stage 6: takes the single-flight marker, or rejects the call as busy.</summary>
        private static bool TryTakeMarker<TResult>(
            string operation,
            string key,
            string busyMessage,
            Func<Action<TResult>?> commonSelector,
            Action<TResult>? onResult,
            Func<int, string, TResult> failure)
        {
            if (TryBeginOperation(s_inFlight, key)) return true;
            Debug.LogWarning($"[{LogTag}] {operation} rejected: already in progress.");
            DispatchRejectedResult(failure(MacClipboardErrorCodes.Busy, busyMessage), commonSelector(), onResult);
            return false;
        }

        /// <summary>
        /// Effective request size limit. The Editor reads a test override first, because
        /// <see cref="MacClipboardLimits.MaxRequestBytes"/> is a const and cannot be swapped.
        /// </summary>
        private static long EffectiveMaxRequestBytes()
        {
#if UNITY_EDITOR
            return MaxRequestBytesOverrideForTests ?? MacClipboardLimits.MaxRequestBytes;
#else
            return MacClipboardLimits.MaxRequestBytes;
#endif
        }

        /// <summary>
        /// Returns a RequestTooLarge rejection when the total representation size exceeds the
        /// effective limit, or <c>null</c> when it fits.
        /// <para>
        /// The total is accumulated as <c>long</c> on purpose: an <c>int</c> sum would overflow on
        /// exactly the input this check exists to reject, and the exception would escape through
        /// the public API instead of being returned as a result.
        /// </para>
        /// <para>
        /// Null items and null representation values count as zero rather than being rejected
        /// here: the next stage reports them, as 1.x did (design D-4 (b)).
        /// </para>
        /// </summary>
        private static (int Code, string Message)? ValidateRequestSize(MacClipboardContent content)
        {
            long limit = EffectiveMaxRequestBytes();
            long total = 0;

            foreach (MacClipboardContentItem item in content.Items)
            {
                if (item == null) continue;

                foreach (KeyValuePair<string, byte[]> representation in item.Representations)
                {
                    total += representation.Value?.Length ?? 0;
                    if (total > limit)
                    {
                        return (MacClipboardErrorCodes.RequestTooLarge, RequestTooLargeMessage(limit));
                    }
                }
            }

            return null;
        }

        // ── Result dispatch (normal path: this call owns slot and marker) ───────

        private static void Dispatch<TResult>(TResult result, Action<TResult>? common, Action<TResult>? perCall)
        {
            // Completions arrive on the main thread, so Unity's null operator applies here too.
            UnityMainThreadDispatcher? dispatcher = LiveDispatcher(nameof(Dispatch));
            if (dispatcher == null) return;
            int? lifetime = s_laterLifetime;
            dispatcher.Enqueue(() =>
            {
                if (lifetime.HasValue && (s_isTerminated || lifetime.Value != s_lifetime))
                {
                    Debug.LogWarning($"[{LogTag}][{nameof(Dispatch)}] A result decided during a call of an ended lifetime was dropped.");
                    return;
                }
                // Runs on the main thread, which is where the callback-thread diagnostic may
                // safely touch Unity APIs. The entry itself must not (see RecordCallbackThread).
                FlushCallbackThreadDiagnostics();
                InvokeInOrder(result, common, perCall);
            });
        }

        /// <summary>
        /// Takes the per-call callback belonging to a shared-result-type operation.
        /// <para>
        /// Copy and append return the same result type but own different slots, so the slot has to
        /// be selected by operation. Hard-coding the copy slot would leave append's callback
        /// uninvoked and its slot leaked.
        /// </para>
        /// </summary>
        private static Action<MacClipboardOwnershipResult>? TakeOwnershipCallback(string operation)
        {
            switch (operation)
            {
                case MacClipboardOperations.Copy: { var cb = s_onCopy; s_onCopy = null; return cb; }
                case MacClipboardOperations.Append: { var cb = s_onAppend; s_onAppend = null; return cb; }
                default: return null;
            }
        }

        // Each Fire* helper follows the same contract: take and clear the slot, release the
        // in-flight marker, then dispatch. Releasing before dispatch lets a subscriber start the
        // same operation again from inside its own callback.

        private static void FireOwnershipResult(MacClipboardOwnershipResult result, string inFlightKey)
        {
            Action<MacClipboardOwnershipResult>? perCall = TakeOwnershipCallback(result.Operation);
            EndOperation(s_inFlight, inFlightKey);
            Dispatch(result, _instance?.OwnershipChanged, perCall);
        }

        private static void FireReadResult(MacClipboardReadResult result)
        {
            Action<MacClipboardReadResult>? perCall = s_onRead;
            s_onRead = null;
            EndOperation(s_inFlight, MacClipboardOperations.Read);
            Dispatch(result, _instance?.ReadCompleted, perCall);
        }

        private static void FireReadDataResult(MacClipboardReadDataResult result)
        {
            Action<MacClipboardReadDataResult>? perCall = s_onReadData;
            s_onReadData = null;
            EndOperation(s_inFlight, MacClipboardOperations.ReadData);
            Dispatch(result, _instance?.ReadDataCompleted, perCall);
        }

        private static void FireClearResult(MacClipboardChangeCountResult result)
        {
            Action<MacClipboardChangeCountResult>? perCall = s_onClear;
            s_onClear = null;
            EndOperation(s_inFlight, MacClipboardOperations.Clear);
            Dispatch(result, _instance?.ClearCompleted, perCall);
        }

        /// <summary>
        /// Takes the per-call callback for an operation that returns no value. Selected by
        /// operation name for the same reason as <see cref="TakeOwnershipCallback"/>: several
        /// operations share this result type but own separate slots.
        /// </summary>
        private static Action<MacClipboardOperationResult>? TakeOperationCallback(string operation)
        {
            switch (operation)
            {
                case MacClipboardOperations.RemovePasteboard:
                    { var cb = s_onRemovePasteboard; s_onRemovePasteboard = null; return cb; }
                case MacClipboardOperations.StartObserving:
                    { var cb = s_onStartObserving; s_onStartObserving = null; s_startResultPending = false; return cb; }
                case MacClipboardOperations.StopObserving:
                    { var cb = s_onStopObserving; s_onStopObserving = null; return cb; }
                default: return null;
            }
        }

        private static void FireOperationResult(MacClipboardOperationResult result, string inFlightKey)
        {
            Action<MacClipboardOperationResult>? perCall = TakeOperationCallback(result.Operation);
            EndOperation(s_inFlight, inFlightKey);
            Dispatch(result, _instance?.ClipboardOperationCompleted, perCall);
        }

        private static void FireSnapshotResult(MacClipboardSnapshotResult result)
        {
            Action<MacClipboardSnapshotResult>? perCall = s_onSnapshot;
            s_onSnapshot = null;
            EndOperation(s_inFlight, MacClipboardOperations.Snapshot);
            Dispatch(result, _instance?.SnapshotCompleted, perCall);
        }

        private static void FireCreatePasteboardResult(MacPasteboardScopeResult result)
        {
            Action<MacPasteboardScopeResult>? perCall = s_onCreatePasteboard;
            s_onCreatePasteboard = null;
            EndOperation(s_inFlight, MacClipboardOperations.CreatePasteboard);
            Dispatch(result, _instance?.PasteboardCreated, perCall);
        }

        private static void FireDetectPatternsResult(MacClipboardDetectedPatternsResult result)
        {
            Action<MacClipboardDetectedPatternsResult>? perCall = s_onDetectPatterns;
            s_onDetectPatterns = null;
            EndOperation(s_inFlight, MacClipboardOperations.DetectPatterns);
            Dispatch(result, _instance?.PatternsDetected, perCall);
        }

        private static void FireDetectValuesResult(MacClipboardDetectedValuesResult result)
        {
            Action<MacClipboardDetectedValuesResult>? perCall = s_onDetectValues;
            s_onDetectValues = null;
            EndOperation(s_inFlight, MacClipboardOperations.DetectValues);
            Dispatch(result, _instance?.ValuesDetected, perCall);
        }

        private static void FireDetectMetadataResult(MacClipboardDetectedMetadataResult result)
        {
            Action<MacClipboardDetectedMetadataResult>? perCall = s_onDetectMetadata;
            s_onDetectMetadata = null;
            EndOperation(s_inFlight, MacClipboardOperations.DetectMetadata);
            Dispatch(result, _instance?.MetadataDetected, perCall);
        }

        private static void FireAccessBehaviorResult(MacClipboardAccessBehaviorResult result)
        {
            Action<MacClipboardAccessBehaviorResult>? perCall = s_onAccessBehavior;
            s_onAccessBehavior = null;
            EndOperation(s_inFlight, MacClipboardOperations.AccessBehavior);
            Dispatch(result, _instance?.AccessBehaviorChecked, perCall);
        }

        private static void FireForegroundChangeResult(MacClipboardForegroundChangeResult result)
        {
            Action<MacClipboardForegroundChangeResult>? perCall = s_onCheckForegroundChange;
            s_onCheckForegroundChange = null;
            EndOperation(s_inFlight, MacClipboardOperations.CheckForegroundChange);
            Dispatch(result, _instance?.ForegroundChangeChecked, perCall);
        }

        /// <summary>
        /// Delivers a change event. Unlike the operation results this owns no in-flight marker and
        /// clears no slot: a registration serves every event until observation is replaced or
        /// stopped. Only the current registration is used, never the pending one.
        /// </summary>
        private static void FireClipboardChanged(MacClipboardChangeEvent changeEvent) =>
            Dispatch(changeEvent, _instance?.ClipboardChanged, s_onChanged);

        // ── Results decided during a call (design D-5) ──────────────────────────

        /// <summary>
        /// The pump on a GameObject of its own, created when there is none (also after it was destroyed). Main
        /// thread only; nothing in edit mode, where no frame runs.
        /// </summary>
        private static void EnsurePump()
        {
            if (s_pump != null || !Application.isPlaying) return;
            Debug.Log($"[{LogTag}][{nameof(EnsurePump)}] Creating the later pump.");
            var go = new GameObject(nameof(MacClipboardLaterPump));
            DontDestroyOnLoad(go);
            s_pump = go.AddComponent<MacClipboardLaterPump>();
        }

        /// <summary>
        /// Queues a result decided during the call for the operation's normal completion path (<paramref name="fire"/>
        /// calls its Fire* helper) on a later frame. The call keeps its slot and marker until then, so a second call
        /// in the same frame is still busy (MC-14b).
        /// </summary>
        private static void CompleteLater(string operation, Action fire)
        {
            Debug.Log($"[{LogTag}][{nameof(CompleteLater)}] operation: {operation}, frame: {Time.frameCount}");
            EnsurePump();
            s_later.Add(new Later(Time.frameCount, s_lifetime, operation, fire));
        }

        /// <summary>Queues a failure decided during the call (design D-4, D-5).</summary>
        private static void FailLater(string operation, int code, Action<int, string> fail)
        {
            Debug.LogWarning($"[{LogTag}] {operation} failed: {code}");
            CompleteLater(operation, () => fail(code, MacClipboardCApi.Message(code)));
        }

        /// <summary>
        /// Runs the results queued before <paramref name="frame"/>, in order, through their completion paths.
        /// Those queued in <paramref name="frame"/> wait for the next one, also those a callback queues while it
        /// runs, so a callback that calls again cannot keep one frame going (R-1). Called by
        /// <see cref="MacClipboardLaterPump"/> every frame; internal for the Editor's tests.
        /// </summary>
        internal static void DeliverLater(int frame)
        {
            if (s_later.Count == 0 || s_later[0].Frame >= frame) return;
            int handed = 0;
            while (s_later.Count > 0 && s_later[0].Frame < frame)
            {
                Later later = s_later[0];
                s_later.RemoveAt(0);
                if (s_isTerminated || later.Lifetime != s_lifetime)
                {
                    Debug.LogWarning($"[{LogTag}][{nameof(DeliverLater)}] A {later.Operation} result of an ended lifetime was dropped.");
                    continue;
                }
                s_laterLifetime = later.Lifetime;
                try
                {
                    later.Fire();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{LogTag}][{nameof(DeliverLater)}] {later.Operation}: {ex.Message}");
                }
                finally
                {
                    s_laterLifetime = null;
                }
                handed++;
            }
            Debug.Log($"[{LogTag}][{nameof(DeliverLater)}] frame: {frame}, handed: {handed}, waiting: {s_later.Count}");
        }

        // ── Public API ──────────────────────────────────────────────────────────

        /// <summary>
        /// Writes content to a pasteboard, replacing everything already on it.
        /// Unity main thread only.
        /// <para>
        /// The returned ownership is what a following <see cref="Append"/> needs. Hold on to it if
        /// more items are to be added to the same pasteboard contents.
        /// </para>
        /// <para>
        /// <b>A single item larger than 10 MiB is written lazily.</b> Only its type goes on the
        /// pasteboard, and the bytes are supplied when a reader asks for them, which requires this
        /// process to still be alive. A successful copy of such an item therefore does not
        /// guarantee it can still be pasted after the player quits. Splitting the content across
        /// several items avoids the lazy path entirely, whatever the total size.
        /// </para>
        /// </summary>
        /// <param name="content">Content to write. Must not be null.</param>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="options">
        /// Privacy options, or <c>null</c> for the privacy-preserving default. The native layer
        /// states that the effect of <c>LocalOnly</c> on Universal Clipboard is unverified on real
        /// hardware, so do not rely on it to keep content off another device.
        /// </param>
        /// <param name="onResult">Optional per-call callback. <see cref="OwnershipChanged"/> always fires first.</param>
        public void Copy(
            MacClipboardContent content,
            MacPasteboardScope? scope = null,
            MacClipboardCopyOptions? options = null,
            Action<MacClipboardOwnershipResult>? onResult = null)
        {
            const string op = MacClipboardOperations.Copy;

            Func<Action<MacClipboardOwnershipResult>?> commonSelector = () => this.OwnershipChanged;
            Func<int, string, MacClipboardOwnershipResult> failure =
                (code, message) => MacClipboardOwnershipResult.Failure(op, code, message);
            Action<int, string> fail = (code, message) => FireOwnershipResult(failure(code, message), op);

            if (!TryPassGuards(
                    op,
                    onResult,
                    commonSelector,
                    failure,
                    validate: () => content == null
                        ? (MacClipboardErrorCodes.InvalidRequest, "content must not be null.")
                        : ValidateRequestSize(content)))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(Copy)}] itemCount: {content.Items.Count}, " +
                      $"hasScope: {scope != null}, hasOptions: {options != null}, " +
                      $"hasCallback: {onResult != null}");

            // Stage 5. Failing here has not taken the in-flight marker yet, so it is a rejection.
            if (MacClipboardCApi.HasNullElement(content) &&
                RejectNow(op, MacClipboardErrorCodes.BridgeUnavailable, CouldNotStartMessage(op), commonSelector, onResult, failure))
            {
                return;
            }
            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;

            // Stage 6. From here on this call owns the marker.
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            // Stage 7.
            s_onCopy = onResult;
            s_copyScope = scope ?? MacPasteboardScope.General;
            int? invalid = MacClipboardCApi.CheckContent(content);
            if (invalid.HasValue)
            {
                FailLater(op, invalid.Value, fail);
                return;
            }
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeContent = MacClipboardCApi.BuildContent(content, allocated);
                IntPtr nativeOptions = MacClipboardCApi.BuildOptions(options, allocated);
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_copy_async(
                    nativeContent, nativeOptions, nativeScope, MacClipboardNative.OnCopyPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Adds content to a pasteboard this app already owns, keeping what is already on it.
        /// Unity main thread only.
        /// <para>
        /// A successful append leaves the change count untouched, so the same
        /// <paramref name="ownership"/> can be reused for the next append. Once another app takes
        /// the pasteboard the call fails with
        /// <see cref="MacClipboardErrorCodes.OwnershipLost"/>.
        /// </para>
        /// </summary>
        /// <param name="content">Content to append. Must not be null.</param>
        /// <param name="ownership">Ownership returned by <see cref="Copy"/>. Must not be null.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="OwnershipChanged"/> always fires first.</param>
        public void Append(
            MacClipboardContent content,
            MacPasteboardOwnership ownership,
            Action<MacClipboardOwnershipResult>? onResult = null)
        {
            const string op = MacClipboardOperations.Append;

            Func<Action<MacClipboardOwnershipResult>?> commonSelector = () => this.OwnershipChanged;
            Func<int, string, MacClipboardOwnershipResult> failure =
                (code, message) => MacClipboardOwnershipResult.Failure(op, code, message);
            Action<int, string> fail = (code, message) => FireOwnershipResult(failure(code, message), op);

            if (!TryPassGuards(
                    op,
                    onResult,
                    commonSelector,
                    failure,
                    validate: () =>
                    {
                        if (content == null)
                        {
                            return (MacClipboardErrorCodes.InvalidRequest, "content must not be null.");
                        }
                        if (ownership == null)
                        {
                            return (MacClipboardErrorCodes.InvalidRequest, "ownership must not be null.");
                        }
                        return ValidateRequestSize(content);
                    }))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(Append)}] itemCount: {content.Items.Count}, " +
                      $"scopeKind: {ownership.Scope.Kind}, hasCallback: {onResult != null}");

            if (MacClipboardCApi.HasNullElement(content) &&
                RejectNow(op, MacClipboardErrorCodes.BridgeUnavailable, CouldNotStartMessage(op), commonSelector, onResult, failure))
            {
                return;
            }
            if (RejectInvalidName(op, ownership.Scope, commonSelector, onResult, failure)) return;

            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onAppend = onResult;
            s_appendScope = ownership.Scope;
            int? invalid = MacClipboardCApi.CheckContent(content);
            if (invalid.HasValue)
            {
                FailLater(op, invalid.Value, fail);
                return;
            }
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeContent = MacClipboardCApi.BuildContent(content, allocated);
                IntPtr nativeOwnership = MacClipboardCApi.BuildOwnership(ownership, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_append_async(
                    nativeContent, nativeOwnership, MacClipboardNative.OnAppendPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reads every item on a pasteboard, with all their representations.
        /// Unity main thread only.
        /// <para>
        /// A large pasteboard costs several times its own size in memory on the way in. When the
        /// pasteboard may be large, call the snapshot API first and read only the types that are
        /// actually needed. A representation larger than
        /// <see cref="MacClipboardLimits.MaxResponseBytesPerRepresentation"/> fails the read with
        /// <see cref="MacClipboardErrorCodes.ResponseParseFailed"/>.
        /// </para>
        /// <para>
        /// <b>Reading is not the mirror of writing.</b> The pasteboard derives types, so content
        /// written as one type may come back under several. Do not assume the result matches what
        /// <see cref="Copy"/> was given.
        /// </para>
        /// <para>
        /// No read is guaranteed to be invisible to the user. Reading may surface a system
        /// notification, and neither this API nor the native layer can promise otherwise.
        /// </para>
        /// </summary>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="ReadCompleted"/> always fires first.</param>
        public void Read(MacPasteboardScope? scope = null, Action<MacClipboardReadResult>? onResult = null)
        {
            const string op = MacClipboardOperations.Read;

            Func<Action<MacClipboardReadResult>?> commonSelector = () => this.ReadCompleted;
            Func<int, string, MacClipboardReadResult> failure =
                (code, message) => MacClipboardReadResult.Failure(code, message);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(Read)}] hasScope: {scope != null}, hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onRead = onResult;
            InvokeNative(op, op, (code, message) => FireReadResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_read_async(
                    nativeScope, MacClipboardNative.OnReadPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reads the raw bytes stored for one uniform type identifier.
        /// Unity main thread only.
        /// <para>
        /// A type that is not on the pasteboard is a success with <c>Data == null</c>, not a
        /// failure. So is a type identifier that does not exist at all: the native layer does not
        /// validate it, and neither can this side. A null or empty type fails with
        /// <see cref="MacClipboardErrorCodes.ContractViolation"/>, and so does one that is empty up
        /// to its first U+0000, which is where the native string ends.
        /// </para>
        /// <para>
        /// As with <see cref="Read"/>, no read is guaranteed to be invisible to the user.
        /// </para>
        /// </summary>
        /// <param name="utType">Uniform type identifier to read.</param>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="ReadDataCompleted"/> always fires first.</param>
        public void ReadData(
            string utType,
            MacPasteboardScope? scope = null,
            Action<MacClipboardReadDataResult>? onResult = null)
        {
            const string op = MacClipboardOperations.ReadData;

            Func<Action<MacClipboardReadDataResult>?> commonSelector = () => this.ReadDataCompleted;
            Func<int, string, MacClipboardReadDataResult> failure =
                (code, message) => MacClipboardReadDataResult.Failure(code, message);
            Action<int, string> fail = (code, message) => FireReadDataResult(failure(code, message));

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            // The identifier is logged by value: it is a public type name, never clipboard
            // content, and it is the only way to tell which argument a 1302 refers to.
            Debug.Log($"[{LogTag}][{nameof(ReadData)}] utType: {utType}, " +
                      $"hasScope: {scope != null}, hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onReadData = onResult;
            // 1.x passed the type as a C string and its native layer answered 1302 for a missing one, after the
            // busy mark (design D-4 (c) and (f)).
            string? type = MacClipboardCApi.CutAtNul(utType);
            if (string.IsNullOrEmpty(type))
            {
                FailLater(op, MacClipboardErrorCodes.ContractViolation, fail);
                return;
            }
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeType = MacNativeToolkitCApi.AllocUtf8(type, allocated);
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_read_data_async(
                    nativeType, nativeScope, MacClipboardNative.OnReadDataPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Removes everything from a pasteboard and reports its new change count.
        /// Unity main thread only.
        /// </summary>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="ClearCompleted"/> always fires first.</param>
        public void Clear(
            MacPasteboardScope? scope = null,
            Action<MacClipboardChangeCountResult>? onResult = null)
        {
            const string op = MacClipboardOperations.Clear;

            Func<Action<MacClipboardChangeCountResult>?> commonSelector = () => this.ClearCompleted;
            Func<int, string, MacClipboardChangeCountResult> failure =
                (code, message) => MacClipboardChangeCountResult.Failure(code, message);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(Clear)}] hasScope: {scope != null}, hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onClear = onResult;
            InvokeNative(op, op, (code, message) => FireClearResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_clear_async(
                    nativeScope, MacClipboardNative.OnClearPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reads pasteboard metadata without touching the payload: the change count, the types on
        /// each item, and which items matched <paramref name="matchingTypes"/>.
        /// Unity main thread only.
        /// <para>
        /// Not reading the payload is an optimisation, not a privacy contract. Like every read,
        /// this may still be surfaced to the user.
        /// </para>
        /// <para>
        /// Use this before <see cref="Read"/> when the pasteboard may be large: the types come back
        /// without paying the memory cost of the content.
        /// </para>
        /// </summary>
        /// <param name="matchingTypes">
        /// Types to match, or <c>null</c> to request no matching, in which case every item matches.
        /// An empty list is not the same as <c>null</c>: it fails with
        /// <see cref="MacClipboardErrorCodes.EmptyTypeFilter"/>. A type containing U+0000 matches nothing.
        /// </param>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="SnapshotCompleted"/> always fires first.</param>
        public void Snapshot(
            IReadOnlyList<string>? matchingTypes = null,
            MacPasteboardScope? scope = null,
            Action<MacClipboardSnapshotResult>? onResult = null)
        {
            const string op = MacClipboardOperations.Snapshot;

            Func<Action<MacClipboardSnapshotResult>?> commonSelector = () => this.SnapshotCompleted;
            Func<int, string, MacClipboardSnapshotResult> failure =
                (code, message) => MacClipboardSnapshotResult.Failure(code, message);
            Action<int, string> fail = (code, message) => FireSnapshotResult(failure(code, message));

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(Snapshot)}] matchingTypeCount: {matchingTypes?.Count ?? 0}, " +
                      $"hasMatchingTypes: {matchingTypes != null}, hasScope: {scope != null}, " +
                      $"hasCallback: {onResult != null}");

            if (MacClipboardCApi.HasNullElement(matchingTypes) &&
                RejectNow(op, MacClipboardErrorCodes.BridgeUnavailable, CouldNotStartMessage(op), commonSelector, onResult, failure))
            {
                return;
            }
            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onSnapshot = onResult;
            if (matchingTypes != null && matchingTypes.Count == 0)
            {
                FailLater(op, MacClipboardErrorCodes.EmptyTypeFilter, fail);
                return;
            }
            string[]? filter = MacClipboardCApi.SnapshotFilter(matchingTypes, out MacClipboardCApi.SnapshotMatch match);
            s_snapshotMatch = match;
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeTypes = filter == null ? IntPtr.Zero : MacNativeToolkitCApi.AllocStringArray(filter, allocated);
                var count = (UIntPtr)(ulong)(filter?.Length ?? 0);
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_get_snapshot_async(
                    nativeTypes, count, nativeScope, MacClipboardNative.OnSnapshotPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Creates a named or uniquely named pasteboard and returns the scope that refers to it.
        /// Unity main thread only.
        /// <para>
        /// The pasteboard lives in the pasteboard server and <b>outlives this process</b>. Releasing
        /// a unique one with <see cref="RemovePasteboard"/> is the caller's responsibility; this
        /// Manager does not track what it created. Never put confidential data on a named
        /// pasteboard, whose name any other process can guess.
        /// </para>
        /// </summary>
        /// <param name="request">What to create. Must not be null.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="PasteboardCreated"/> always fires first.</param>
        public void CreatePasteboard(
            MacPasteboardCreationRequest request,
            Action<MacPasteboardScopeResult>? onResult = null)
        {
            const string op = MacClipboardOperations.CreatePasteboard;

            Func<Action<MacPasteboardScopeResult>?> commonSelector = () => this.PasteboardCreated;
            Func<int, string, MacPasteboardScopeResult> failure =
                (code, message) => MacPasteboardScopeResult.Failure(code, message);

            if (!TryPassGuards(
                    op, onResult, commonSelector, failure,
                    validate: () => request == null
                        ? (MacClipboardErrorCodes.InvalidRequest, "request must not be null.")
                        : ((int Code, string Message)?)null))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(CreatePasteboard)}] kind: {request.Kind}, " +
                      $"hasCallback: {onResult != null}");

            if (MacClipboardCApi.HasNul(request.Name) &&
                RejectNow(op, MacClipboardErrorCodes.InvalidPasteboardName,
                    MacClipboardCApi.Message(MacClipboardErrorCodes.InvalidPasteboardName), commonSelector, onResult, failure))
            {
                return;
            }
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onCreatePasteboard = onResult;
            s_createKind = request.Kind;
            InvokeNative(op, op, (code, message) => FireCreatePasteboardResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeRequest = MacClipboardCApi.BuildCreateRequest(request, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_create_pasteboard_async(
                    nativeRequest, MacClipboardNative.OnCreatePasteboardPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Releases a named or unique pasteboard from the pasteboard server.
        /// Unity main thread only.
        /// <para>
        /// The standard pasteboards cannot be released and fail with
        /// <see cref="MacClipboardErrorCodes.CannotReleaseStandardPasteboard"/>. That covers the
        /// general pasteboard and the font, ruler, find and drag pasteboards, and it is decided by
        /// name: passing one of those names as a unique scope is rejected too.
        /// </para>
        /// </summary>
        /// <param name="scope">Pasteboard to release. Must not be null.</param>
        /// <param name="onResult">
        /// Optional per-call callback. <see cref="ClipboardOperationCompleted"/> always fires first.
        /// </param>
        public void RemovePasteboard(
            MacPasteboardScope scope,
            Action<MacClipboardOperationResult>? onResult = null)
        {
            const string op = MacClipboardOperations.RemovePasteboard;

            Func<Action<MacClipboardOperationResult>?> commonSelector = () => this.ClipboardOperationCompleted;
            Func<int, string, MacClipboardOperationResult> failure =
                (code, message) => MacClipboardOperationResult.Failure(op, code, message);

            if (!TryPassGuards(
                    op, onResult, commonSelector, failure,
                    validate: () => scope == null
                        ? (MacClipboardErrorCodes.InvalidRequest, "scope must not be null.")
                        : ((int Code, string Message)?)null))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(RemovePasteboard)}] scopeKind: {scope.Kind}, " +
                      $"hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onRemovePasteboard = onResult;
            InvokeNative(op, op, (code, message) => FireOperationResult(failure(code, message), op), nativeCall: allocated =>
            {
                // The general pasteboard goes as a struct, so the C ABI answers CANNOT_REMOVE_GENERAL (1508; D-6).
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated, explicitGeneral: true);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_remove_pasteboard_async(
                    nativeScope, MacClipboardNative.OnRemovePasteboardPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reports which of the requested patterns appear on the pasteboard, without returning the
        /// matched text. Unity main thread only.
        /// <para>
        /// Requires macOS 15.4 or later; earlier versions fail with
        /// <see cref="MacClipboardErrorCodes.DetectionUnavailable"/>. Nothing matching is a success
        /// with an empty list, not a failure.
        /// </para>
        /// </summary>
        /// <param name="patterns">
        /// Patterns to look for. Must not be null. An empty collection fails with
        /// <see cref="MacClipboardErrorCodes.EmptyDetectionPatterns"/>, and a value outside the
        /// enum with <see cref="MacClipboardErrorCodes.InvalidRequest"/>.
        /// </param>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="PatternsDetected"/> always fires first.</param>
        public void DetectPatterns(
            IReadOnlyCollection<MacClipboardDetectionPattern> patterns,
            MacPasteboardScope? scope = null,
            Action<MacClipboardDetectedPatternsResult>? onResult = null)
        {
            const string op = MacClipboardOperations.DetectPatterns;

            Func<Action<MacClipboardDetectedPatternsResult>?> commonSelector = () => this.PatternsDetected;
            Func<int, string, MacClipboardDetectedPatternsResult> failure =
                (code, message) => MacClipboardDetectedPatternsResult.Failure(code, message);
            Action<int, string> fail = (code, message) => FireDetectPatternsResult(failure(code, message));

            if (!TryPassGuards(
                    op, onResult, commonSelector, failure,
                    validate: () => patterns == null
                        ? (MacClipboardErrorCodes.InvalidRequest, "patterns must not be null.")
                        : ((int Code, string Message)?)null))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(DetectPatterns)}] patternCount: {patterns.Count}, " +
                      $"hasScope: {scope != null}, hasCallback: {onResult != null}");

            if (!MacClipboardCApi.TryToPatternBits(patterns, out uint bits) &&
                RejectNow(op, MacClipboardErrorCodes.InvalidRequest, UndefinedPatternMessage, commonSelector, onResult, failure))
            {
                return;
            }
            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onDetectPatterns = onResult;
            if (patterns.Count == 0)
            {
                FailLater(op, MacClipboardErrorCodes.EmptyDetectionPatterns, fail);
                return;
            }
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_detect_patterns_async(
                    bits, nativeScope, MacClipboardNative.OnDetectPatternsPointer, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Returns the values behind the requested patterns, such as the detected links or phone
        /// numbers themselves. Unity main thread only.
        /// <para>
        /// Requires macOS 15.4 or later; earlier versions fail with
        /// <see cref="MacClipboardErrorCodes.DetectionUnavailable"/>. Unlike
        /// <see cref="DetectPatterns"/>, this returns clipboard content, so treat the result as
        /// sensitive.
        /// </para>
        /// </summary>
        /// <param name="patterns">Patterns to look for. Must not be null. As <see cref="DetectPatterns"/> for an empty set and an undefined value.</param>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="ValuesDetected"/> always fires first.</param>
        public void DetectValues(
            IReadOnlyCollection<MacClipboardDetectionPattern> patterns,
            MacPasteboardScope? scope = null,
            Action<MacClipboardDetectedValuesResult>? onResult = null)
        {
            const string op = MacClipboardOperations.DetectValues;

            Func<Action<MacClipboardDetectedValuesResult>?> commonSelector = () => this.ValuesDetected;
            Func<int, string, MacClipboardDetectedValuesResult> failure =
                (code, message) => MacClipboardDetectedValuesResult.Failure(code, message);
            Action<int, string> fail = (code, message) => FireDetectValuesResult(failure(code, message));

            if (!TryPassGuards(
                    op, onResult, commonSelector, failure,
                    validate: () => patterns == null
                        ? (MacClipboardErrorCodes.InvalidRequest, "patterns must not be null.")
                        : ((int Code, string Message)?)null))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(DetectValues)}] patternCount: {patterns.Count}, " +
                      $"hasScope: {scope != null}, hasCallback: {onResult != null}");

            if (!MacClipboardCApi.TryToPatternBits(patterns, out uint bits) &&
                RejectNow(op, MacClipboardErrorCodes.InvalidRequest, UndefinedPatternMessage, commonSelector, onResult, failure))
            {
                return;
            }
            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onDetectValues = onResult;
            if (patterns.Count == 0)
            {
                FailLater(op, MacClipboardErrorCodes.EmptyDetectionPatterns, fail);
                return;
            }
            InvokeNative(op, op, fail, nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_detect_values_async(
                    bits, nativeScope, MacClipboardNative.OnDetectValuesPointer, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reports the kind of content on the pasteboard, such as a web page or an image.
        /// Unity main thread only.
        /// <para>
        /// Requires macOS 15.4 or later; earlier versions fail with
        /// <see cref="MacClipboardErrorCodes.DetectionUnavailable"/>.
        /// </para>
        /// <para>
        /// <b>Plain text fails</b> with <see cref="MacClipboardErrorCodes.DetectionDenied"/> (1.x
        /// reported <see cref="MacClipboardErrorCodes.DetectionFailed"/>), so a failure here does not
        /// distinguish "nothing to report" from "could not report".
        /// </para>
        /// </summary>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">Optional per-call callback. <see cref="MetadataDetected"/> always fires first.</param>
        public void DetectMetadata(
            MacPasteboardScope? scope = null,
            Action<MacClipboardDetectedMetadataResult>? onResult = null)
        {
            const string op = MacClipboardOperations.DetectMetadata;

            Func<Action<MacClipboardDetectedMetadataResult>?> commonSelector = () => this.MetadataDetected;
            Func<int, string, MacClipboardDetectedMetadataResult> failure =
                (code, message) => MacClipboardDetectedMetadataResult.Failure(code, message);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(DetectMetadata)}] hasScope: {scope != null}, " +
                      $"hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onDetectMetadata = onResult;
            InvokeNative(op, op, (code, message) => FireDetectMetadataResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_detect_metadata_async(
                    nativeScope, MacClipboardNative.OnDetectMetadataPointer, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reports how the system expects this app to access the pasteboard.
        /// Unity main thread only.
        /// <para>
        /// On macOS earlier than 15.4 this <b>succeeds</b> with
        /// <see cref="MacClipboardAccessBehavior.Unavailable"/> rather than failing.
        /// </para>
        /// </summary>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">
        /// Optional per-call callback. <see cref="AccessBehaviorChecked"/> always fires first.
        /// </param>
        public void GetAccessBehavior(
            MacPasteboardScope? scope = null,
            Action<MacClipboardAccessBehaviorResult>? onResult = null)
        {
            const string op = MacClipboardOperations.AccessBehavior;

            Func<Action<MacClipboardAccessBehaviorResult>?> commonSelector = () => this.AccessBehaviorChecked;
            Func<int, string, MacClipboardAccessBehaviorResult> failure =
                (code, message) => MacClipboardAccessBehaviorResult.Failure(code, message);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(GetAccessBehavior)}] hasScope: {scope != null}, " +
                      $"hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onAccessBehavior = onResult;
            InvokeNative(op, op, (code, message) => FireAccessBehaviorResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_get_access_behavior_async(
                    nativeScope, MacClipboardNative.OnAccessBehaviorPointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Reports whether the pasteboard changed since this app was last in the foreground.
        /// Unity main thread only.
        /// <para>
        /// <b>Use this instead of change observation, not alongside it.</b> Both share the same
        /// per-scope tracker, so while a scope is being observed this reports <c>false</c> almost
        /// always. The first call on a scope that is not being observed reports <c>true</c>.
        /// </para>
        /// </summary>
        /// <param name="scope">Target pasteboard, or <c>null</c> for the general pasteboard.</param>
        /// <param name="onResult">
        /// Optional per-call callback. <see cref="ForegroundChangeChecked"/> always fires first.
        /// </param>
        public void CheckForegroundChange(
            MacPasteboardScope? scope = null,
            Action<MacClipboardForegroundChangeResult>? onResult = null)
        {
            const string op = MacClipboardOperations.CheckForegroundChange;

            Func<Action<MacClipboardForegroundChangeResult>?> commonSelector = () => this.ForegroundChangeChecked;
            Func<int, string, MacClipboardForegroundChangeResult> failure =
                (code, message) => MacClipboardForegroundChangeResult.Failure(code, message);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(CheckForegroundChange)}] hasScope: {scope != null}, " +
                      $"hasCallback: {onResult != null}");

            if (RejectInvalidName(op, scope, commonSelector, onResult, failure)) return;
            if (!TryTakeMarker(op, op, BusyMessage(op), commonSelector, onResult, failure)) return;

            s_onCheckForegroundChange = onResult;
            InvokeNative(op, op, (code, message) => FireForegroundChangeResult(failure(code, message)), nativeCall: allocated =>
            {
                IntPtr nativeScope = MacClipboardCApi.BuildScope(scope, allocated);
                return MacClipboardNative.Enter(op, () => MacClipboardCApi.ntk_clipboard_check_foreground_change_async(
                    nativeScope, MacClipboardNative.OnForegroundChangePointer, IntPtr.Zero, IntPtr.Zero));
            });
        }

        /// <summary>
        /// Starts polling a pasteboard for changes. Unity main thread only.
        /// <para>
        /// Calling this again replaces the previous observation and its <paramref name="onChanged"/>
        /// registration, silently. A restart that <b>fails</b> changes nothing: the previous
        /// observation keeps running until the new one has started, so a mistyped scope does not
        /// cost you the observation you already had. A successful restart sets the scope's change
        /// tracker to the current change count, as 1.x did, unless the check that does it fails (logged;
        /// the observation starts anyway).
        /// </para>
        /// <para>
        /// <see cref="StartObserving"/> and <see cref="StopObserving"/> share one single-flight
        /// key, because both change the same observation. A second control call while one is
        /// pending is rejected with <see cref="MacClipboardErrorCodes.Busy"/>.
        /// </para>
        /// <para>
        /// Observation pauses while the app is not active and catches up when it returns. Do not
        /// combine it with <see cref="CheckForegroundChange"/> on the same scope: they share a
        /// tracker, and the check will then almost always report no change.
        /// </para>
        /// </summary>
        /// <param name="scope">Pasteboard to watch, or <c>null</c> for the general pasteboard.</param>
        /// <param name="intervalSeconds">
        /// Polling interval. Must be greater than 0 and at most 60; outside that the call fails
        /// with <see cref="MacClipboardErrorCodes.InvalidConfiguration"/>.
        /// </param>
        /// <param name="onChanged">
        /// Optional registration for change events, replaced by the next successful start.
        /// <see cref="ClipboardChanged"/> fires whether or not this is supplied.
        /// </param>
        /// <param name="onStarted">
        /// Optional per-call callback for the start itself.
        /// <see cref="ClipboardOperationCompleted"/> always fires first.
        /// </param>
        public void StartObserving(
            MacPasteboardScope? scope = null,
            double intervalSeconds = MacClipboardLimits.DefaultObservationInterval,
            Action<MacClipboardChangeEvent>? onChanged = null,
            Action<MacClipboardOperationResult>? onStarted = null)
        {
            const string op = MacClipboardOperations.StartObserving;
            const string key = MacClipboardOperations.ObservationControlKey;

            Func<Action<MacClipboardOperationResult>?> commonSelector = () => this.ClipboardOperationCompleted;
            Func<int, string, MacClipboardOperationResult> failure =
                (code, message) => MacClipboardOperationResult.Failure(op, code, message);
            Action<int, string> fail = (code, message) => FireOperationResult(failure(code, message), key);

            if (!TryPassGuards(op, onStarted, commonSelector, failure))
            {
                return;
            }

            // The interval is logged by value: it is the caller's own configuration and the only
            // way to tell why the call answered InvalidConfiguration.
            Debug.Log($"[{LogTag}][{nameof(StartObserving)}] intervalSeconds: {intervalSeconds}, " +
                      $"hasScope: {scope != null}, hasOnChanged: {onChanged != null}, " +
                      $"hasCallback: {onStarted != null}");

            if (RejectInvalidName(op, scope, commonSelector, onStarted, failure)) return;
            if (!TryTakeMarker(op, key, ObservationBusyMessage(), commonSelector, onStarted, failure)) return;

            s_onStartObserving = onStarted;
            s_startResultPending = true;
            // 1.x answered 1523 from its native layer, 0 included; the C ABI would take 0 as its default.
            if (!MacClipboardCApi.IsValidInterval(intervalSeconds))
            {
                FailLater(op, MacClipboardErrorCodes.InvalidConfiguration, fail);
                return;
            }

            // Stage 7. The new listener is pending: the current one keeps delivering until the new one has
            // started (design D-8).
            long generation = ++s_lastGeneration;
            s_pendingGeneration = generation;
            s_pendingOnChanged = onChanged;
            s_pendingScope = scope;
            InvokeNative(op, key, fail, rollback: AbandonPending, nativeCall: _ =>
            {
                int error = MacClipboardNative.AddListener(scope, intervalSeconds, new IntPtr(generation), out IntPtr listener);
                // Removed once for every non-NULL handle, also one a rejection returned (F-6).
                if (listener != IntPtr.Zero) s_pendingListener = listener;
                return error;
            });
        }

        /// <summary>
        /// Stops change observation. Unity main thread only.
        /// <para>
        /// Idempotent: stopping when nothing is being observed succeeds. The success is reported on
        /// a later frame, as 1.x's was.
        /// </para>
        /// <para>
        /// Shares a single-flight key with <see cref="StartObserving"/>.
        /// </para>
        /// </summary>
        /// <param name="onResult">
        /// Optional per-call callback. <see cref="ClipboardOperationCompleted"/> always fires first.
        /// </param>
        public void StopObserving(Action<MacClipboardOperationResult>? onResult = null)
        {
            const string op = MacClipboardOperations.StopObserving;
            const string key = MacClipboardOperations.ObservationControlKey;

            Func<Action<MacClipboardOperationResult>?> commonSelector = () => this.ClipboardOperationCompleted;
            Func<int, string, MacClipboardOperationResult> failure =
                (code, message) => MacClipboardOperationResult.Failure(op, code, message);
            Action<int, string> fail = (code, message) => FireOperationResult(failure(code, message), key);

            if (!TryPassGuards(op, onResult, commonSelector, failure))
            {
                return;
            }

            Debug.Log($"[{LogTag}][{nameof(StopObserving)}] hasCallback: {onResult != null}, observing: {s_currentListener != IntPtr.Zero}");

            if (!TryTakeMarker(op, key, ObservationBusyMessage(), commonSelector, onResult, failure)) return;

            s_onStopObserving = onResult;
            bool stopped = InvokeNative(op, key, fail, nativeCall: _ =>
            {
                // Forgotten before the removal, so a removal that throws leaves no handle to remove again and
                // no generation whose events would still be delivered (review v1, R-4).
                IntPtr listener = s_currentListener;
                s_currentListener = IntPtr.Zero;
                s_currentGeneration = 0;
                s_onChanged = null;
                if (listener != IntPtr.Zero) MacClipboardNative.RemoveListener(listener);
                return MacClipboardCApi.ErrorNone;
            });
            if (stopped)
            {
                CompleteLater(op, () => FireOperationResult(MacClipboardOperationResult.Success(op), key));
            }
        }

        // ── Native invocation ───────────────────────────────────────────────────

        /// <summary>
        /// Builds the request and calls the C ABI through <paramref name="nativeCall"/>, then frees what was
        /// built. This call already owns the in-flight marker and the per-call slot, so every failure takes the
        /// normal release path through <paramref name="fail"/> (the operation's Fire* helper).
        /// <para>
        /// A rejection by the C ABI (no completion comes) is reported on a later frame with its 1.x code (design
        /// D-3, D-5). An exception is reported at once as <see cref="MacClipboardErrorCodes.BridgeUnavailable"/>,
        /// as 1.x's P/Invoke failure was.
        /// </para>
        /// </summary>
        /// <param name="operation">Operation name, used in messages and logs.</param>
        /// <param name="inFlightKey">Single-flight key held by this call.</param>
        /// <param name="fail">Reports a failure through the operation's completion path.</param>
        /// <param name="nativeCall">Builds into the list it is given, calls, and returns the C error.</param>
        /// <param name="rollback">
        /// Operation-specific rollback, run before a failure is reported. Used to drop a pending
        /// observation registration that the C ABI did not take.
        /// </param>
        /// <returns><c>true</c> when the C ABI accepted the call.</returns>
        private static bool InvokeNative(
            string operation,
            string inFlightKey,
            Action<int, string> fail,
            Func<List<IntPtr>, int> nativeCall,
            Action? rollback = null)
        {
            var allocated = new List<IntPtr>();
            int error;
            try
            {
                error = nativeCall(allocated);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(InvokeNative)}] {operation} ({inFlightKey}): {ex.Message}");
                RunRollback(operation, rollback);
                fail(MacClipboardErrorCodes.BridgeUnavailable, CouldNotStartMessage(operation));
                return false;
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }

            if (error == MacClipboardCApi.ErrorNone) return true;

            int code = MacClipboardCApi.ToCode(operation, error);
            Debug.LogWarning($"[{LogTag}][{nameof(InvokeNative)}] {operation}: the C ABI rejected the call ({MacClipboardCApi.ErrorName(error)}), code {code}.");
            RunRollback(operation, rollback);
            FailLater(operation, code, fail);
            return false;
        }

        private static void RunRollback(string operation, Action? rollback)
        {
            if (rollback == null) return;
            try
            {
                rollback();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(RunRollback)}] {operation}: {ex.Message}");
            }
        }

        // ── Callback thread diagnostics (V-4) ───────────────────────────────────
        // Whether native callbacks arrive on the Unity main thread. It cannot be observed from a
        // subscriber, because every result is delivered through UnityMainThreadDispatcher and is
        // therefore on the main thread by construction.

        private static int s_callbackThreadSamples;
        private static int s_callbackThreadMismatches;
        private static int s_callbackThreadReported;
        private static int s_callbackMismatchReported;

        /// <summary>
        /// Records which thread a native callback arrived on (called by <see cref="MacClipboardNative"/>'s entries).
        /// <para>
        /// Deliberately touches no Unity API, not even <c>Debug.Log</c>: a mismatch is exactly the
        /// case where calling one would be the violation being measured. Only interlocked integer
        /// arithmetic happens here; the report is emitted later from a dispatched closure.
        /// </para>
        /// </summary>
        internal static void RecordCallbackThread()
        {
            Interlocked.Increment(ref s_callbackThreadSamples);
            if (Thread.CurrentThread.ManagedThreadId != s_mainThreadId)
            {
                Interlocked.Increment(ref s_callbackThreadMismatches);
            }
        }

        /// <summary>
        /// Emits the diagnostic at most twice per session: once when the first native callback has
        /// arrived, and once more if any later one arrives off the main thread. Called from the
        /// dispatcher's closure, so it runs on the Unity main thread.
        /// </summary>
        private static void FlushCallbackThreadDiagnostics()
        {
            int samples = Volatile.Read(ref s_callbackThreadSamples);
            if (samples == 0)
            {
                return; // no native callback has arrived yet; nothing measured
            }

            int mismatches = Volatile.Read(ref s_callbackThreadMismatches);
            bool onMainThread = mismatches == 0;

            if (Interlocked.CompareExchange(ref s_callbackThreadReported, 1, 0) == 0)
            {
                // A first report that already shows a mismatch also consumes the mismatch slot,
                // so the same fact is never logged twice.
                if (!onMainThread)
                {
                    Volatile.Write(ref s_callbackMismatchReported, 1);
                    Debug.LogWarning(
                        $"[{LogTag}] {FormatCallbackThreadDiagnostic(false, samples, mismatches)}");
                }
                else
                {
                    Debug.Log($"[{LogTag}] {FormatCallbackThreadDiagnostic(true, samples, 0)}");
                }
                return;
            }

            if (mismatches > 0 && Interlocked.CompareExchange(ref s_callbackMismatchReported, 1, 0) == 0)
            {
                Debug.LogWarning(
                    $"[{LogTag}] {FormatCallbackThreadDiagnostic(false, samples, mismatches)}");
            }
        }

        /// <summary>
        /// Formats the callback-thread diagnostic.
        /// </summary>
        /// <param name="onMainThread">Whether every callback so far arrived on the main thread.</param>
        /// <param name="samples">How many native callbacks have arrived.</param>
        /// <param name="mismatches">How many of them arrived on another thread.</param>
        /// <returns>A line holding flags and counts only, never clipboard content.</returns>
        internal static string FormatCallbackThreadDiagnostic(bool onMainThread, int samples, int mismatches) =>
            onMainThread
                ? $"callbackOnMainThread: true (samples={samples})"
                : $"callbackOnMainThread: false (samples={samples}, mismatches={mismatches})";

        /// <summary>
        /// Drops a callback belonging to a destroyed Manager lifetime.
        /// <para>
        /// The tombstone guarantees no new operation can have started after destruction, so
        /// discarding is always correct: no live caller is waiting for this result.
        /// </para>
        /// </summary>
        private static bool DiscardIfTerminated(string operation)
        {
            if (!s_isTerminated)
            {
                return false;
            }
            Debug.LogWarning($"[{LogTag}] Discarded a late {operation} callback from a destroyed lifetime.");
            return true;
        }

        // ── Completions (design D-7, D-9) ───────────────────────────────────────
        // Called by MacClipboardNative's entries with the C ABI's raw values, and by the Editor's tests. Each one
        // reads what it was handed through MacClipboardNative, frees it whatever happens, and reports through the
        // operation's Fire* helper. A read that throws is 1599 (9006 over the size limit), and so is a handle that
        // must be there and is NULL.

        private static void FreeQuietly(string operation, Action<IntPtr> free, IntPtr handle)
        {
            if (handle == IntPtr.Zero) return;
            try
            {
                free(handle);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(FreeQuietly)}] {operation}: {ex.Message}");
            }
        }

        private static (int Code, string Message) FailureOf(string operation, int error)
        {
            int code = MacClipboardCApi.ToCode(operation, error);
            Debug.LogWarning($"[{LogTag}] {operation} completed with {MacClipboardCApi.ErrorName(error)}, code {code}.");
            return (code, MacClipboardCApi.Message(code));
        }

        private static (int Code, string Message) FailureOf(string operation, Exception exception)
        {
            if (exception is MacClipboardTooLargeException)
            {
                Debug.LogError($"[{LogTag}] {operation}: {exception.Message}");
                return (MacClipboardErrorCodes.ResponseParseFailed, ResponseParseFailedMessage);
            }
            Debug.LogError($"[{LogTag}] {operation}: the result could not be read: {exception.Message}");
            return (MacClipboardErrorCodes.Unknown, MacClipboardCApi.Message(MacClipboardErrorCodes.Unknown));
        }

        private static (int Code, string Message) MissingHandle(string operation)
        {
            Debug.LogError($"[{LogTag}] {operation}: NONE without its result.");
            return (MacClipboardErrorCodes.Unknown, MacClipboardCApi.Message(MacClipboardErrorCodes.Unknown));
        }

        /// <summary>Copy's and Append's completion: the ownership is the scope of the call and the change count.</summary>
        internal static void CompleteOwnership(string operation, int error, long changeCount)
        {
            if (DiscardIfTerminated(operation)) return;
            MacPasteboardScope scope = operation == MacClipboardOperations.Append ? s_appendScope : s_copyScope;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(operation, error);
                FireOwnershipResult(MacClipboardOwnershipResult.Failure(operation, code, message), operation);
                return;
            }
            FireOwnershipResult(
                MacClipboardOwnershipResult.Success(operation, new MacPasteboardOwnership(scope, changeCount)), operation);
        }

        internal static void CompleteClear(int error, long changeCount)
        {
            const string op = MacClipboardOperations.Clear;
            if (DiscardIfTerminated(op)) return;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(op, error);
                FireClearResult(MacClipboardChangeCountResult.Failure(code, message));
                return;
            }
            FireClearResult(MacClipboardChangeCountResult.Success(changeCount));
        }

        internal static void CompleteRead(int error, IntPtr handle)
        {
            const string op = MacClipboardOperations.Read;
            MacClipboardReadResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacClipboardReadResult.Failure(code, message);
                }
                else if (handle == IntPtr.Zero)
                {
                    (int code, string message) = MissingHandle(op);
                    result = MacClipboardReadResult.Failure(code, message);
                }
                else
                {
                    result = MacClipboardReadResult.Success(MacClipboardNative.ReadReadResult(handle));
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacClipboardReadResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeReadResult, handle);
            }
            FireReadResult(result);
        }

        /// <summary>ReadData's completion: NULL is no data (<c>Data == null</c>), size 0 an empty array (MC-5, MC-16).</summary>
        internal static void CompleteReadData(int error, IntPtr handle)
        {
            const string op = MacClipboardOperations.ReadData;
            MacClipboardReadDataResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacClipboardReadDataResult.Failure(code, message);
                }
                else
                {
                    result = MacClipboardReadDataResult.Success(
                        handle == IntPtr.Zero ? null : MacClipboardNative.ReadBytes(handle));
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacClipboardReadDataResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeBytes, handle);
            }
            FireReadDataResult(result);
        }

        internal static void CompleteSnapshot(int error, IntPtr handle)
        {
            const string op = MacClipboardOperations.Snapshot;
            MacClipboardSnapshotResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacClipboardSnapshotResult.Failure(code, message);
                }
                else if (handle == IntPtr.Zero)
                {
                    (int code, string message) = MissingHandle(op);
                    result = MacClipboardSnapshotResult.Failure(code, message);
                }
                else
                {
                    MacClipboardNative.SnapshotValues values = MacClipboardNative.ReadSnapshot(handle);
                    result = MacClipboardSnapshotResult.Success(MacClipboardCApi.SnapshotFrom(
                        values.ChangeCount, values.ItemTypes, values.Matching, s_snapshotMatch));
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacClipboardSnapshotResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeSnapshot, handle);
            }
            FireSnapshotResult(result);
        }

        /// <summary>CreatePasteboard's completion: the kind requested and the name the C ABI returned.</summary>
        internal static void CompleteCreatePasteboard(int error, int kind, IntPtr name)
        {
            const string op = MacClipboardOperations.CreatePasteboard;
            MacPasteboardScopeResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacPasteboardScopeResult.Failure(code, message);
                }
                else if (name == IntPtr.Zero)
                {
                    (int code, string message) = MissingHandle(op);
                    result = MacPasteboardScopeResult.Failure(code, message);
                }
                else
                {
                    string value = MacClipboardNative.ReadString(name);
                    Debug.Log($"[{LogTag}][{nameof(CompleteCreatePasteboard)}] requested: {s_createKind}, returned kind: {kind}");
                    result = MacPasteboardScopeResult.Success(s_createKind == MacPasteboardCreationRequestKind.Named
                        ? MacPasteboardScope.Named(value)
                        : MacPasteboardScope.Unique(value));
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacPasteboardScopeResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeString, name);
            }
            FireCreatePasteboardResult(result);
        }

        internal static void CompleteRemovePasteboard(int error)
        {
            const string op = MacClipboardOperations.RemovePasteboard;
            if (DiscardIfTerminated(op)) return;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(op, error);
                FireOperationResult(MacClipboardOperationResult.Failure(op, code, message), op);
                return;
            }
            FireOperationResult(MacClipboardOperationResult.Success(op), op);
        }

        internal static void CompleteDetectPatterns(int error, uint patterns)
        {
            const string op = MacClipboardOperations.DetectPatterns;
            if (DiscardIfTerminated(op)) return;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(op, error);
                FireDetectPatternsResult(MacClipboardDetectedPatternsResult.Failure(code, message));
                return;
            }
            FireDetectPatternsResult(MacClipboardDetectedPatternsResult.Success(MacClipboardCApi.PatternsFromBits(patterns)));
        }

        /// <summary>DetectValues' completion: the JSON of 1.x's bridge (F-5), read by 1.x's parser (D-11).</summary>
        internal static void CompleteDetectValues(int error, IntPtr json)
        {
            const string op = MacClipboardOperations.DetectValues;
            MacClipboardDetectedValuesResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacClipboardDetectedValuesResult.Failure(code, message);
                }
                else if (json == IntPtr.Zero)
                {
                    (int code, string message) = MissingHandle(op);
                    result = MacClipboardDetectedValuesResult.Failure(code, message);
                }
                else if (MacClipboardJsonParser.TryParseDetectedValues(MacClipboardNative.ReadString(json), out MacClipboardDetectedValues? values)
                         && values != null)
                {
                    result = MacClipboardDetectedValuesResult.Success(values);
                }
                else
                {
                    LogParseFailure(op);
                    result = MacClipboardDetectedValuesResult.Failure(MacClipboardErrorCodes.ResponseParseFailed, ResponseParseFailedMessage);
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacClipboardDetectedValuesResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeString, json);
            }
            FireDetectValuesResult(result);
        }

        /// <summary>DetectMetadata's completion: the type may be NULL (D-9).</summary>
        internal static void CompleteDetectMetadata(int error, uint types, IntPtr contentType)
        {
            const string op = MacClipboardOperations.DetectMetadata;
            MacClipboardDetectedMetadataResult result;
            try
            {
                if (DiscardIfTerminated(op)) return;
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    result = MacClipboardDetectedMetadataResult.Failure(code, message);
                }
                else
                {
                    string? type = contentType == IntPtr.Zero ? null : MacClipboardNative.ReadString(contentType);
                    result = MacClipboardDetectedMetadataResult.Success(MacClipboardCApi.MetadataFrom(types, type));
                }
            }
            catch (Exception ex)
            {
                (int code, string message) = FailureOf(op, ex);
                result = MacClipboardDetectedMetadataResult.Failure(code, message);
            }
            finally
            {
                FreeQuietly(op, MacClipboardNative.FreeString, contentType);
            }
            FireDetectMetadataResult(result);
        }

        internal static void CompleteAccessBehavior(int error, int behavior)
        {
            const string op = MacClipboardOperations.AccessBehavior;
            if (DiscardIfTerminated(op)) return;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(op, error);
                FireAccessBehaviorResult(MacClipboardAccessBehaviorResult.Failure(code, message));
                return;
            }
            FireAccessBehaviorResult(MacClipboardAccessBehaviorResult.Success(MacClipboardCApi.AccessBehaviorFrom(behavior)));
        }

        /// <summary>The user's CheckForegroundChange (user_data 0). The restart's own check is <see cref="CompleteInternalCheck"/>.</summary>
        internal static void CompleteForegroundChange(int error, int changed)
        {
            const string op = MacClipboardOperations.CheckForegroundChange;
            if (DiscardIfTerminated(op)) return;
            if (error != MacClipboardCApi.ErrorNone)
            {
                (int code, string message) = FailureOf(op, error);
                FireForegroundChangeResult(MacClipboardForegroundChangeResult.Failure(code, message));
                return;
            }
            FireForegroundChangeResult(MacClipboardForegroundChangeResult.Success(changed != 0));
        }

        // ── Observation (design D-8) ────────────────────────────────────────────

        /// <summary>
        /// The pending listener's done. A success runs the restart's own foreground check on the same scope, so the
        /// scope's tracker starts from the current change count, as 1.x's restart did; a check the C ABI turns away
        /// starts the observation all the same. A failure removes the new listener and keeps the old one (MC-33b).
        /// </summary>
        internal static void CompleteListenerDone(long generation, int error)
        {
            const string op = MacClipboardOperations.StartObserving;
            if (DiscardIfTerminated(op)) return;
            if (generation == 0 || generation != s_pendingGeneration)
            {
                Debug.LogWarning($"[{LogTag}][{nameof(CompleteListenerDone)}] A done of a listener that is not pending ({generation}) was dropped.");
                return;
            }
            try
            {
                if (error != MacClipboardCApi.ErrorNone)
                {
                    (int code, string message) = FailureOf(op, error);
                    AbandonPending();
                    FireOperationResult(MacClipboardOperationResult.Failure(op, code, message), MacClipboardOperations.ObservationControlKey);
                    return;
                }
                int checkError = MacClipboardNative.CheckForegroundChange(s_pendingScope, new IntPtr(generation));
                if (checkError != MacClipboardCApi.ErrorNone)
                {
                    Debug.LogWarning($"[{LogTag}][{nameof(CompleteListenerDone)}] The restart's check was rejected ({MacClipboardCApi.ErrorName(checkError)}); starting without resetting the tracker.");
                    Promote(generation);
                }
            }
            catch (Exception ex)
            {
                FailStartAfterException(generation, ex);
            }
        }

        /// <summary>The restart's own foreground check completed (user_data: the pending generation): the new listener becomes current.</summary>
        internal static void CompleteInternalCheck(long generation, int error)
        {
            if (DiscardIfTerminated(MacClipboardOperations.StartObserving)) return;
            if (generation == 0 || generation != s_pendingGeneration)
            {
                Debug.LogWarning($"[{LogTag}][{nameof(CompleteInternalCheck)}] A check of a listener that is not pending ({generation}) was dropped.");
                return;
            }
            if (error != MacClipboardCApi.ErrorNone)
            {
                Debug.LogWarning($"[{LogTag}][{nameof(CompleteInternalCheck)}] The restart's check failed ({MacClipboardCApi.ErrorName(error)}); starting without resetting the tracker.");
            }
            try
            {
                Promote(generation);
            }
            catch (Exception ex)
            {
                FailStartAfterException(generation, ex);
            }
        }

        /// <summary>
        /// Makes the pending listener current, then removes the previous one and reports the start. In this order,
        /// so a change between the two is reported by one of them (design D-8).
        /// </summary>
        private static void Promote(long generation)
        {
            IntPtr previous = s_currentListener;
            s_currentListener = s_pendingListener;
            s_currentGeneration = generation;
            s_onChanged = s_pendingOnChanged;
            s_pendingListener = IntPtr.Zero;
            s_pendingGeneration = 0;
            s_pendingOnChanged = null;
            s_pendingScope = null;
            Debug.Log($"[{LogTag}][{nameof(Promote)}] generation: {generation}, replaced: {previous != IntPtr.Zero}");
            if (previous != IntPtr.Zero) MacClipboardNative.RemoveListener(previous);
            FireOperationResult(
                MacClipboardOperationResult.Success(MacClipboardOperations.StartObserving),
                MacClipboardOperations.ObservationControlKey);
        }

        /// <summary>
        /// A done or a check body threw (design D-8, R4-1). Before the new listener became current: remove it once,
        /// keep the previous one, and fail the start with 1599. After: remove nothing, and report the success if it
        /// was not reported. Either way no later completion of that generation is taken.
        /// </summary>
        private static void FailStartAfterException(long generation, Exception exception)
        {
            const string op = MacClipboardOperations.StartObserving;
            Debug.LogError($"[{LogTag}][{nameof(FailStartAfterException)}] generation: {generation}: {exception.Message}");
            if (s_currentGeneration == generation)
            {
                if (s_startResultPending)
                {
                    FireOperationResult(MacClipboardOperationResult.Success(op), MacClipboardOperations.ObservationControlKey);
                }
                return;
            }
            AbandonPending();
            if (s_startResultPending)
            {
                FireOperationResult(
                    MacClipboardOperationResult.Failure(op, MacClipboardErrorCodes.Unknown, MacClipboardCApi.Message(MacClipboardErrorCodes.Unknown)),
                    MacClipboardOperations.ObservationControlKey);
            }
        }

        /// <summary>Forgets the pending listener and removes it once (the previous one stays).</summary>
        private static void AbandonPending()
        {
            IntPtr listener = s_pendingListener;
            s_pendingListener = IntPtr.Zero;
            s_pendingGeneration = 0;
            s_pendingOnChanged = null;
            s_pendingScope = null;
            if (listener == IntPtr.Zero) return;
            try
            {
                MacClipboardNative.RemoveListener(listener);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(AbandonPending)}] {ex.Message}");
            }
        }

        /// <summary>
        /// A change event of the listener of <paramref name="generation"/>. Only the current listener's are delivered;
        /// a pending one's and a removed one's are dropped. The change is freed whatever happens.
        /// </summary>
        internal static void DeliverChange(long generation, IntPtr change)
        {
            try
            {
                // Guarded first: a change from a destroyed lifetime is not even read.
                if (DiscardIfTerminated(MacClipboardOperations.StartObserving)) return;
                if (change == IntPtr.Zero)
                {
                    Debug.LogError($"[{LogTag}][{nameof(DeliverChange)}] A NULL change was dropped.");
                    return;
                }
                if (generation == 0 || generation != s_currentGeneration)
                {
                    Debug.Log($"[{LogTag}][{nameof(DeliverChange)}] A change of a listener that is not current ({generation}) was dropped.");
                    return;
                }
                FireClipboardChanged(MacClipboardNative.ReadChange(change));
            }
            catch (Exception ex)
            {
                // Dropped rather than surfaced: a change event carries no per-call contract to fail.
                Debug.LogError($"[{LogTag}][{nameof(DeliverChange)}] A change could not be read and was dropped: {ex.Message}");
            }
            finally
            {
                FreeQuietly(nameof(DeliverChange), MacClipboardNative.FreeChange, change);
            }
        }

        // The payload itself is never logged: it may hold clipboard content.
        private static void LogParseFailure(string operation) =>
            Debug.LogError($"[{LogTag}] {operation}: {ResponseParseFailedMessage}");

#if UNITY_EDITOR
        // ── Editor-only views of the state ──────────────────────────────────────

        internal static bool HasChangeRegistrationForTests => s_onChanged != null;

        internal static bool HasPendingChangeRegistrationForTests => s_pendingOnChanged != null;

        internal static long CurrentGenerationForTests => s_currentGeneration;

        internal static long PendingGenerationForTests => s_pendingGeneration;

        internal static IntPtr CurrentListenerForTests => s_currentListener;

        internal static IntPtr PendingListenerForTests => s_pendingListener;

        internal static int LaterCountForTests => s_later.Count;

        internal static bool HasPumpForTests => s_pump != null;

        internal static bool IsInFlightForTests(string key) => s_inFlight.Contains(key);

        internal static int InFlightCountForTests => s_inFlight.Count;

        internal static bool HasAnyPendingCallbackForTests =>
            s_onCopy != null || s_onAppend != null || s_onRead != null ||
            s_onReadData != null || s_onClear != null || s_onSnapshot != null ||
            s_onCreatePasteboard != null || s_onRemovePasteboard != null ||
            s_onDetectPatterns != null || s_onDetectValues != null ||
            s_onDetectMetadata != null || s_onAccessBehavior != null ||
            s_onCheckForegroundChange != null || s_onStartObserving != null ||
            s_onStopObserving != null || s_onChanged != null || s_pendingOnChanged != null;
#endif
    }
}
#endif
