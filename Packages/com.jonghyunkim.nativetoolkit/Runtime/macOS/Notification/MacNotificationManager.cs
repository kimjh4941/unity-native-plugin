#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
    using UnityEngine;

    /// <summary>
    /// Singleton manager for macOS native notification operations, on native-toolkit 2.0.0's C ABI
    /// (artifact/macos/notification, C ABI design v3).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The API takes and returns 1.x's JSON (see <see cref="MacNotificationJsonBuilder"/>). Each call gets its own
    /// result, on a later frame: the per-call callback, then <see cref="NotificationOperationCompleted"/> for the eight
    /// APIs that return a <see cref="MacNotificationResult"/>. JSON that cannot be read fails with 1301 and 1.x's message,
    /// content that 1.x would refuse with 1101, a trigger with 1102. The error codes are 1.x's; the messages are fixed per
    /// code.
    /// </para>
    /// <para>
    /// Notifications are added only with the permission (authorized or provisional); without it Show, Schedule and Update
    /// fail with 1002. <see cref="UpdateNotification"/> uses the content's <c>id</c>, as 1.x did, not
    /// <c>identifier</c>.
    /// </para>
    /// <para>
    /// Responses to notifications arrive through one listener for the process, including the response that launched the
    /// app. The export hook installs the library's notification delegate in Main.cpp; with
    /// NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL, call <see cref="Initialize"/> to install it.
    /// </para>
    /// <para>
    /// Where native-toolkit's C ABI is not available (the Editor, a build the export hook did not reach), each API that
    /// returns a result fails with code -1 and <see cref="UnavailableMessage"/>, <see cref="HasPermission"/> answers false,
    /// and the cancel and remove APIs do nothing.
    /// </para>
    /// </remarks>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Notification")]
    public class MacNotificationManager : MonoBehaviour
    {
        private const string LogTag = "MacNotificationManager";

        public const string OperationRequestPermission    = "requestPermission";
        public const string OperationGetAuthorizationStatus = "getAuthorizationStatus";
        public const string OperationOpenSettings         = "openSettings";
        public const string OperationShow                 = "showNotification";
        public const string OperationSchedule             = "scheduleNotification";
        public const string OperationUpdate               = "updateNotification";
        public const string OperationGetScheduled         = "getScheduledNotifications";
        public const string OperationGetDelivered         = "getDeliveredNotifications";
        public const string OperationSetBadgeCount        = "setBadgeCount";
        public const string OperationRegisterCategory     = "registerCategory";
        public const string OperationRemoveCategory       = "removeCategory";

        // The operations 1.x reported nothing for (no public constant).
        internal const string OperationHasPermission = "hasPermission";
        internal const string OperationCancelScheduled = "cancelScheduled";
        internal const string OperationCancelAllScheduled = "cancelAllScheduled";
        internal const string OperationRemoveDelivered = "removeDelivered";
        internal const string OperationRemoveAllDelivered = "removeAllDelivered";

        /// <summary>The error where the C ABI is not available.</summary>
        internal const string UnavailableMessage = "Notification is not available yet on this build.";

        /// <summary>The error code of <see cref="UnavailableMessage"/>.</summary>
        internal const int UnavailableCode = -1;

        private static MacNotificationManager? _instance;

        // The calls waiting for their completion (D-2). Not emptied by a destroy.
        private static readonly MacNotificationCalls s_calls = new();

        // The one interaction listener of the process (D-14), registered once and never removed.
        private static readonly object s_listenerLock = new();
        private static IntPtr s_listener;

        /// <summary>Singleton instance. Creates and persists a new GameObject if none exists.</summary>
        public static MacNotificationManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.Log($"[{LogTag}] Creating new instance of MacNotificationManager");
                    var go = new GameObject("MacNotificationManager");
                    _instance = go.AddComponent<MacNotificationManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // ── Events ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Raised when any SimpleCallback operation (show, schedule, update, permission, openSettings,
        /// badge, registerCategory, removeCategory) completes, after the per-call callback.
        /// </summary>
        public event Action<MacNotificationResult>? NotificationOperationCompleted;

        /// <summary>Raised when the user taps a notification or one of its action buttons.</summary>
        public event Action<MacNotificationActionResult>? NotificationActionReceived;

        /// <summary>Raised when the user submits a text input notification action.</summary>
        public event Action<MacNotificationTextInputActionResult>? NotificationTextInputActionReceived;

        // ── Lifecycle ────────────────────────────────────────────────────────────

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

            MacNextFrameQueue.EnsurePump();
            // Awake registers the listener only; the delegate is Main.cpp's (or Initialize's) to install (D-15).
            if (IsAvailable) RegisterListener();
        }

        private void OnDestroy()
        {
            Debug.Log($"[{LogTag}][{nameof(OnDestroy)}]");
            if (_instance != this) return;
            _instance = null;
        }

        // Static state outlives an Editor Play session when "Reload Domain" is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_calls.Clear();
            lock (s_listenerLock) s_listener = IntPtr.Zero;
        }

#if UNITY_EDITOR
        /// <summary>Test-only: lets the Editor take the C ABI path through <see cref="MacNotificationNative"/>'s fakes.</summary>
        internal static bool AvailableOverrideForTests { get; set; }

        /// <summary>Test-only reset of the calls, the listener, the native table and the queue.</summary>
        internal static void ResetForTests()
        {
            ResetStaticState();
            AvailableOverrideForTests = false;
            MacNotificationNative.Reset();
            MacNextFrameQueue.Reset();
        }

        internal static int PendingCallCountForTests => s_calls.Count;

        internal static bool HasListenerForTests
        {
            get
            {
                lock (s_listenerLock) return s_listener != IntPtr.Zero;
            }
        }
#endif

        private static bool IsAvailable
        {
            get
            {
#if UNITY_EDITOR
                return AvailableOverrideForTests;
#else
                return MacNativeToolkitCApi.IsAvailable;
#endif
            }
        }

        /// <summary>The interaction listener, once for the process (D-14, D-15; R2-3: under the lock).</summary>
        private static void RegisterListener()
        {
            lock (s_listenerLock)
            {
                if (s_listener != IntPtr.Zero) return;
                int error = MacNotificationNative.AddInteractionListener(out IntPtr listener);
                if (error == MacNotificationCApi.ErrorNone && listener != IntPtr.Zero)
                {
                    s_listener = listener;
                    Debug.Log($"[{LogTag}][{nameof(RegisterListener)}] registered");
                }
                else
                {
                    Debug.LogWarning($"[{LogTag}][{nameof(RegisterListener)}] not registered: {MacNotificationCApi.ErrorName(error)} (the delegate is not installed; see Initialize)");
                }
            }
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Installs native-toolkit's notification delegate (main thread only) and registers the listener for responses.
        /// The export hook already installs it in Main.cpp; call this when NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL is
        /// defined. Calling it again does no harm.
        /// </summary>
        public void Initialize()
        {
            Debug.Log($"[{LogTag}][{nameof(Initialize)}]");
            if (!IsAvailable) return;
            if (MacNextFrameQueue.IsMainThread)
            {
                int error = MacNotificationNative.Install();
                if (error != MacNotificationCApi.ErrorNone) Debug.LogWarning($"[{LogTag}][{nameof(Initialize)}] install: {MacNotificationCApi.ErrorName(error)}");
            }
            else
            {
                Debug.LogError($"[{LogTag}][{nameof(Initialize)}] The delegate can only be installed from the Unity main thread.");
            }
            RegisterListener();
        }

        /// <summary>Requests notification authorization from the user.</summary>
        public void RequestPermission(Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(RequestPermission)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                Unavailable(OperationRequestPermission, onResult);
                return;
            }
            Submit(OperationRequestPermission, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationRequestPermission, () =>
                    MacNotificationCApi.ntk_notification_request_permission_async(0, MacNotificationNative.OnBoolPointer, number, IntPtr.Zero)));
        }

        /// <summary>Checks whether the app currently has notification permission.</summary>
        public void HasPermission(Action<bool> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(HasPermission)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                MacNextFrameQueue.EnqueueDecided(OperationHasPermission, () => onResult?.Invoke(false));
                return;
            }
            Submit(OperationHasPermission, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationHasPermission, () =>
                    MacNotificationCApi.ntk_notification_has_permission_async(MacNotificationNative.OnBoolPointer, number, IntPtr.Zero)));
        }

        /// <summary>Returns the current notification authorization status as a JSON result.</summary>
        public void GetAuthorizationStatus(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetAuthorizationStatus)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                UnavailableJson(OperationGetAuthorizationStatus, onResult);
                return;
            }
            Submit(OperationGetAuthorizationStatus, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationGetAuthorizationStatus, () =>
                    MacNotificationCApi.ntk_notification_get_authorization_status_async(MacNotificationNative.OnStatusPointer, number, IntPtr.Zero)));
        }

        /// <summary>Opens the app's notification settings page in System Settings.</summary>
        public void OpenSettings(Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(OpenSettings)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                Unavailable(OperationOpenSettings, onResult);
                return;
            }
            Submit(OperationOpenSettings, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationOpenSettings, () =>
                    MacNotificationCApi.ntk_notification_open_settings_async(MacNotificationNative.OnDonePointer, number, IntPtr.Zero)));
        }

        /// <summary>Immediately shows a notification (or after the trigger's time).</summary>
        public void ShowNotification(string contentJson, string? triggerJson = null, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(ShowNotification)}] contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Post(OperationShow, contentJson, triggerJson, onResult);
        }

        /// <summary>Schedules a notification for future delivery.</summary>
        public void ScheduleNotification(string contentJson, string triggerJson, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(ScheduleNotification)}] contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Post(OperationSchedule, contentJson, triggerJson, onResult);
        }

        /// <summary>
        /// Adds or replaces the notification of the content's <c>id</c>, as 1.x did. <paramref name="identifier"/> is
        /// logged only (1.x did not use it either).
        /// </summary>
        public void UpdateNotification(string identifier, string contentJson, string? triggerJson = null, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(UpdateNotification)}] identifier: {identifier}, contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Post(OperationUpdate, contentJson, triggerJson, onResult);
        }

        /// <summary>Cancels a specific pending notification (fire-and-forget).</summary>
        public void CancelNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(CancelNotification)}] identifier: {identifier}");
            Forget(OperationCancelScheduled, identifier);
        }

        /// <summary>Cancels all pending notifications (fire-and-forget). Delivered ones stay, as in 1.x.</summary>
        public void CancelAllNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(CancelAllNotifications)}]");
            Forget(OperationCancelAllScheduled, null);
        }

        /// <summary>Cancels a specific scheduled notification (fire-and-forget).</summary>
        public void CancelScheduledNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(CancelScheduledNotification)}] identifier: {identifier}");
            Forget(OperationCancelScheduled, identifier);
        }

        /// <summary>Cancels all scheduled notifications (fire-and-forget).</summary>
        public void CancelAllScheduledNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(CancelAllScheduledNotifications)}]");
            Forget(OperationCancelAllScheduled, null);
        }

        /// <summary>Returns all pending notification requests as a JSON result.</summary>
        public void GetScheduledNotifications(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetScheduledNotifications)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                UnavailableJson(OperationGetScheduled, onResult);
                return;
            }
            Submit(OperationGetScheduled, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationGetScheduled, () =>
                    MacNotificationCApi.ntk_notification_get_scheduled_async(MacNotificationNative.OnListPointer, number, IntPtr.Zero)));
        }

        /// <summary>Returns all delivered notifications as a JSON result.</summary>
        public void GetDeliveredNotifications(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetDeliveredNotifications)}] onResult: {onResult != null}");
            if (!IsAvailable)
            {
                UnavailableJson(OperationGetDelivered, onResult);
                return;
            }
            Submit(OperationGetDelivered, onResult, (_, number) =>
                MacNotificationNative.Enter(OperationGetDelivered, () =>
                    MacNotificationCApi.ntk_notification_get_delivered_async(MacNotificationNative.OnListPointer, number, IntPtr.Zero)));
        }

        /// <summary>Removes a specific delivered notification from Notification Center (fire-and-forget).</summary>
        public void RemoveDeliveredNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(RemoveDeliveredNotification)}] identifier: {identifier}");
            Forget(OperationRemoveDelivered, identifier);
        }

        /// <summary>Removes all delivered notifications from Notification Center (fire-and-forget).</summary>
        public void RemoveAllDeliveredNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(RemoveAllDeliveredNotifications)}]");
            Forget(OperationRemoveAllDelivered, null);
        }

        /// <summary>Registers a notification category, replacing one with the same id; the others stay.</summary>
        public void RegisterCategory(string categoryJson, Action<MacNotificationResult>? onResult = null)
        {
            const string op = OperationRegisterCategory;
            Debug.Log($"[{LogTag}][{nameof(RegisterCategory)}] categoryJson: {categoryJson}, onResult: {onResult != null}");
            if (!IsAvailable)
            {
                Unavailable(op, onResult);
                return;
            }
            MacNotificationCApi.CategorySpec? spec = MacNotificationCApi.ParseCategory(categoryJson, out string? error);
            if (spec == null)
            {
                Decided(op, onResult, MacNotificationCApi.CodeParseFailed, error!);
                return;
            }
            foreach (var action in spec.Actions)
            {
                if (MacNotificationCApi.HasNul(action.Title) || MacNotificationCApi.HasNul(action.Placeholder))
                {
                    Debug.LogWarning($"[{LogTag}] A title or placeholder of the category has U+0000; it is cut there.");
                    break;
                }
            }
            Submit(op, onResult, (allocated, number) =>
            {
                IntPtr category = MacNotificationCApi.BuildCategory(spec, allocated);
                if (category == IntPtr.Zero) return MacNotificationCApi.ErrorInvalidParameter;   // U+0000 in an id (D-10)
                return MacNotificationNative.Enter(op, () =>
                    MacNotificationCApi.ntk_notification_register_category_async(category, MacNotificationNative.OnDonePointer, number, IntPtr.Zero));
            });
        }

        /// <summary>Removes a registered notification category; the others stay. An empty identifier fails with 1103, as in 1.x.</summary>
        public void RemoveCategory(string identifier, Action<MacNotificationResult>? onResult = null)
        {
            const string op = OperationRemoveCategory;
            Debug.Log($"[{LogTag}][{nameof(RemoveCategory)}] identifier: {identifier}, onResult: {onResult != null}");
            if (!IsAvailable)
            {
                Unavailable(op, onResult);
                return;
            }
            // Cut where the C string ends, then checked (D-10, C2-2).
            string id = MacNotificationCApi.CutAtNul(identifier ?? "");
            if (id.Length == 0)
            {
                Decided(op, onResult, MacNotificationCApi.CodeInvalidCategory, MacNotificationCApi.Message(MacNotificationCApi.CodeInvalidCategory));
                return;
            }
            Submit(op, onResult, (allocated, number) =>
            {
                IntPtr nativeId = MacNativeToolkitCApi.AllocUtf8(id, allocated);
                return MacNotificationNative.Enter(op, () =>
                    MacNotificationCApi.ntk_notification_remove_category_async(nativeId, MacNotificationNative.OnDonePointer, number, IntPtr.Zero));
            });
        }

        /// <summary>Sets the app icon badge count. Pass 0 to clear the badge; a negative count fails with 1204.</summary>
        public void SetBadgeCount(int count, Action<MacNotificationResult>? onResult = null)
        {
            const string op = OperationSetBadgeCount;
            Debug.Log($"[{LogTag}][{nameof(SetBadgeCount)}] count: {count}, onResult: {onResult != null}");
            if (!IsAvailable)
            {
                Unavailable(op, onResult);
                return;
            }
            Submit(op, onResult, (_, number) =>
                MacNotificationNative.Enter(op, () =>
                    MacNotificationCApi.ntk_notification_set_badge_count_async(count, MacNotificationNative.OnDonePointer, number, IntPtr.Zero)));
        }

        // ── Show, schedule, update (D-4, D-5, D-6, D-9, D-17) ─────────────────────

        private static void Post(string op, string contentJson, string? triggerJson, Action<MacNotificationResult>? onResult)
        {
            if (!IsAvailable)
            {
                Unavailable(op, onResult);
                return;
            }
            // 1.x's order: JSON (content, then trigger), then the content's checks, then the trigger's.
            MacNotificationCApi.Content? content = MacNotificationCApi.ParseContent(contentJson, out string? contentError);
            MacNotificationCApi.TriggerSpec? spec = MacNotificationCApi.ParseTrigger(triggerJson, out string? triggerError);
            if (content == null || spec == null)
            {
                Decided(op, onResult, MacNotificationCApi.CodeParseFailed, (contentError ?? triggerError)!);
                return;
            }
            if (!MacNotificationCApi.IsValidContent(content))
            {
                Decided(op, onResult, MacNotificationCApi.CodeInvalidContent, MacNotificationCApi.Message(MacNotificationCApi.CodeInvalidContent));
                return;
            }
            int? triggerCode = MacNotificationCApi.CheckTrigger(op, spec, out MacNotificationCApi.Trigger? trigger);
            if (triggerCode.HasValue)
            {
                Decided(op, onResult, triggerCode.Value, MacNotificationCApi.Message(triggerCode.Value));
                return;
            }
            WarnOnNul(content);

            Submit(op, onResult, (allocated, number) =>
            {
                IntPtr handle = IntPtr.Zero;
                try
                {
                    int error = MacNotificationCApi.Build(MacNotificationNative.Builder, content, out handle);
                    if (error != MacNotificationCApi.ErrorNone) return error;
                    IntPtr nativeTrigger = MacNotificationCApi.Place(trigger, allocated);
                    IntPtr nativeHandle = handle;
                    return op switch
                    {
                        OperationShow => MacNotificationNative.Enter(op, () =>
                            MacNotificationCApi.ntk_notification_show_async(nativeHandle, nativeTrigger, MacNotificationNative.OnDonePointer, number, IntPtr.Zero)),
                        OperationSchedule => MacNotificationNative.Enter(op, () =>
                            MacNotificationCApi.ntk_notification_schedule_async(nativeHandle, nativeTrigger, MacNotificationNative.OnDonePointer, number, IntPtr.Zero)),
                        // D-6: the content's id, as 1.x.
                        _ => MacNotificationNative.Enter(op, () =>
                            MacNotificationCApi.ntk_notification_update_async(MacNativeToolkitCApi.AllocUtf8(content.Id, allocated), nativeHandle, nativeTrigger, MacNotificationNative.OnDonePointer, number, IntPtr.Zero)),
                    };
                }
                finally
                {
                    if (handle != IntPtr.Zero) FreeQuietly(op, MacNotificationNative.Builder.Free, handle);
                }
            });
        }

        /// <summary>D-10: a value with U+0000 goes cut, with a warning that does not show it.</summary>
        private static void WarnOnNul(MacNotificationCApi.Content content)
        {
            bool nul = MacNotificationCApi.HasNul(content.Title) || MacNotificationCApi.HasNul(content.Subtitle) || MacNotificationCApi.HasNul(content.Body);
            if (content.UserInfo != null)
                foreach (string value in content.UserInfo.Values) nul |= MacNotificationCApi.HasNul(value);
            if (nul) Debug.LogWarning($"[{LogTag}] A value of the content has U+0000; it is cut there.");
        }

        // ── Calls (D-2, D-3, D-17) ───────────────────────────────────────────────

        /// <summary>
        /// Registers the call, builds and enters through <paramref name="enter"/> (which returns the C error), and frees what
        /// it allocated. A rejection, or an exception from the entry itself, takes the call back and fails it on a later
        /// frame (R2-9: 1999 for an exception).
        /// </summary>
        private static void Submit(string op, Delegate? callback, Func<List<IntPtr>, IntPtr, int> enter)
        {
            long number = s_calls.Add(op, callback);
            var allocated = new List<IntPtr>();
            int code = 0;
            try
            {
                int error = enter(allocated, new IntPtr(number));
                if (error != MacNotificationCApi.ErrorNone)
                {
                    code = MacNotificationCApi.ToCode(op, error);
                    Debug.LogWarning($"[{LogTag}] {op} rejected (the C ABI or C#'s check before it): {MacNotificationCApi.ErrorName(error)} ({code})");
                }
            }
            catch (Exception ex)
            {
                code = MacNotificationCApi.CodeUnknown;
                Debug.LogError($"[{LogTag}] {op}: {ex.Message}");
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
            if (code != 0 && s_calls.TryTake(number, out MacNotificationCalls.Call call))
            {
                MacNextFrameQueue.EnqueueDecided(op, () => Fail(call, code, MacNotificationCApi.Message(code)));
            }
        }

        /// <summary>A failure decided before any call (JSON, C#'s checks): on a later frame (D-3).</summary>
        private static void Decided(string op, Action<MacNotificationResult>? onResult, int code, string message)
        {
            Debug.LogWarning($"[{LogTag}] {op} failed: {code}");
            var call = new MacNotificationCalls.Call(op, onResult);
            MacNextFrameQueue.EnqueueDecided(op, () => Fail(call, code, message));
        }

        /// <summary>The cancel and remove APIs: no result; a failure is logged (D-13).</summary>
        private static void Forget(string op, string? identifier)
        {
            if (!IsAvailable) return;
            bool all = op == OperationCancelAllScheduled || op == OperationRemoveAllDelivered;
            if (!all && identifier == null)
            {
                Debug.LogWarning($"[{LogTag}] {op}: a null identifier; nothing done.");
                return;
            }
            string id = all ? "" : MacNotificationCApi.CutAtNul(identifier!);
            Submit(op, null, (allocated, number) =>
            {
                IntPtr nativeId = all ? IntPtr.Zero : MacNativeToolkitCApi.AllocUtf8(id, allocated);
                IntPtr done = MacNotificationNative.OnDonePointer;
                return MacNotificationNative.Enter(op, () => op switch
                {
                    OperationCancelScheduled => MacNotificationCApi.ntk_notification_cancel_scheduled_async(nativeId, done, number, IntPtr.Zero),
                    OperationCancelAllScheduled => MacNotificationCApi.ntk_notification_cancel_all_scheduled_async(done, number, IntPtr.Zero),
                    OperationRemoveDelivered => MacNotificationCApi.ntk_notification_remove_delivered_async(nativeId, done, number, IntPtr.Zero),
                    _ => MacNotificationCApi.ntk_notification_remove_all_delivered_async(done, number, IntPtr.Zero),
                });
            });
        }

        private static void Unavailable(string op, Action<MacNotificationResult>? onResult) =>
            MacNextFrameQueue.EnqueueDecided(op, () => Raise(MacNotificationResult.Failure(op, UnavailableCode, UnavailableMessage), onResult));

        private static void UnavailableJson(string op, Action<MacNotificationJsonResult>? onResult) =>
            MacNextFrameQueue.EnqueueDecided(op, () => onResult?.Invoke(MacNotificationJsonResult.Failure(op, UnavailableCode, UnavailableMessage)));

        /// <summary>The callback, then the event read when it is raised (1.x's order), each in its own try (D-3).</summary>
        private static void Raise(MacNotificationResult result, Action<MacNotificationResult>? callback)
        {
            try
            {
                callback?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{result.Operation}] callback: {ex.Message}");
            }
            try
            {
                _instance?.NotificationOperationCompleted?.Invoke(result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{result.Operation}] event: {ex.Message}");
            }
        }

        /// <summary>A failure through the call's own kind of result.</summary>
        private static void Fail(MacNotificationCalls.Call call, int code, string message)
        {
            switch (call.Callback)
            {
                case Action<bool> answer:
                    answer(false);
                    return;
                case Action<MacNotificationJsonResult> json:
                    json(MacNotificationJsonResult.Failure(call.Operation, code, message));
                    return;
            }
            if (IsForget(call.Operation))
            {
                Debug.LogWarning($"[{LogTag}] {call.Operation} failed: {code}");
                return;
            }
            if (call.Operation == OperationHasPermission) return;   // its null callback gets nothing
            if (IsJson(call.Operation)) return;
            Raise(MacNotificationResult.Failure(call.Operation, code, message), call.Callback as Action<MacNotificationResult>);
        }

        private static bool IsForget(string op) =>
            op == OperationCancelScheduled || op == OperationCancelAllScheduled || op == OperationRemoveDelivered || op == OperationRemoveAllDelivered;

        private static bool IsJson(string op) =>
            op == OperationGetAuthorizationStatus || op == OperationGetScheduled || op == OperationGetDelivered;

        private static void FreeQuietly(string op, Action<IntPtr> free, IntPtr handle)
        {
            try
            {
                free(handle);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{op}] free: {ex.Message}");
            }
        }

        private static bool Take(long number, out MacNotificationCalls.Call call)
        {
            if (s_calls.TryTake(number, out call)) return true;
            Debug.LogWarning($"[{LogTag}] A completion for an unknown call ({number}) was dropped.");
            return false;
        }

        // ── Completions (called by MacNotificationNative's entries and the tests; main thread) ──

        internal static void CompleteDone(long number, int error)
        {
            if (!Take(number, out MacNotificationCalls.Call call)) return;
            if (error != MacNotificationCApi.ErrorNone)
            {
                int code = MacNotificationCApi.ToCode(call.Operation, error);
                MacNextFrameQueue.EnqueueArrived(call.Operation, () => Fail(call, code, MacNotificationCApi.Message(code)));
                return;
            }
            if (IsForget(call.Operation)) return;
            MacNextFrameQueue.EnqueueArrived(call.Operation, () =>
                Raise(MacNotificationResult.Success(call.Operation), call.Callback as Action<MacNotificationResult>));
        }

        /// <summary>RequestPermission (granted, or 1003 as in 1.x: D-7) and HasPermission (false on a failure: D-12).</summary>
        internal static void CompleteBool(long number, int error, int value)
        {
            if (!Take(number, out MacNotificationCalls.Call call)) return;
            if (call.Operation == OperationHasPermission)
            {
                bool answer = error == MacNotificationCApi.ErrorNone && value != 0;
                var callback = call.Callback as Action<bool>;
                MacNextFrameQueue.EnqueueArrived(call.Operation, () => callback?.Invoke(answer));
                return;
            }
            if (error == MacNotificationCApi.ErrorNone && value != 0)
            {
                MacNextFrameQueue.EnqueueArrived(call.Operation, () =>
                    Raise(MacNotificationResult.Success(call.Operation), call.Callback as Action<MacNotificationResult>));
                return;
            }
            int code = error == MacNotificationCApi.ErrorNone ? MacNotificationCApi.CodePermissionRequestFailed : MacNotificationCApi.ToCode(call.Operation, error);
            MacNextFrameQueue.EnqueueArrived(call.Operation, () => Fail(call, code, MacNotificationCApi.Message(code)));
        }

        internal static void CompleteStatus(long number, int error, int status)
        {
            if (!Take(number, out MacNotificationCalls.Call call)) return;
            var callback = call.Callback as Action<MacNotificationJsonResult>;
            if (error != MacNotificationCApi.ErrorNone)
            {
                int code = MacNotificationCApi.ToCode(call.Operation, error);
                MacNextFrameQueue.EnqueueArrived(call.Operation, () => Fail(call, code, MacNotificationCApi.Message(code)));
                return;
            }
            string json = MacNotificationCApi.StatusJson(status);
            MacNextFrameQueue.EnqueueArrived(call.Operation, () => callback?.Invoke(MacNotificationJsonResult.Success(call.Operation, json)));
        }

        /// <summary>A listing: 1.x's JSON (D-11). The list is freed whatever happens; a read that throws is 1999 (D-17).</summary>
        internal static void CompleteList(long number, int error, IntPtr list)
        {
            try
            {
                if (!Take(number, out MacNotificationCalls.Call call)) return;
                int code;
                if (error != MacNotificationCApi.ErrorNone) code = MacNotificationCApi.ToCode(call.Operation, error);
                else if (list == IntPtr.Zero) code = MacNotificationCApi.CodeUnknown;
                else
                {
                    string? json = null;
                    try
                    {
                        json = MacNotificationCApi.ListJson(MacNotificationNative.ReadList(list), call.Operation == OperationGetDelivered);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[{LogTag}][{call.Operation}] the list could not be read: {ex.Message}");
                    }
                    if (json != null)
                    {
                        var callback = call.Callback as Action<MacNotificationJsonResult>;
                        MacNextFrameQueue.EnqueueArrived(call.Operation, () => callback?.Invoke(MacNotificationJsonResult.Success(call.Operation, json)));
                        return;
                    }
                    code = MacNotificationCApi.CodeUnknown;
                }
                MacNextFrameQueue.EnqueueArrived(call.Operation, () => Fail(call, code, MacNotificationCApi.Message(code)));
            }
            finally
            {
                if (list != IntPtr.Zero) FreeQuietly(nameof(CompleteList), MacNotificationNative.FreeList, list);
            }
        }

        /// <summary>
        /// A response (D-14): a text input if there is user text, an action otherwise; userInfo's <c>/</c> as 1.x's
        /// <c>\/</c>. Raised on the Manager that is alive then; dropped when there is none. Freed whatever happens.
        /// </summary>
        internal static void DeliverInteraction(IntPtr interaction)
        {
            if (interaction == IntPtr.Zero) return;
            try
            {
                MacNotificationCApi.InteractionValues values = MacNotificationNative.ReadInteraction(interaction);
                string? userInfo = MacNotificationCApi.EscapeSlashes(values.UserInfoJson);
                Debug.Log($"[{LogTag}][{nameof(DeliverInteraction)}] text: {values.UserText != null}");
                MacNextFrameQueue.EnqueueArrived("interaction", () =>
                {
                    MacNotificationManager? manager = _instance;
                    if (manager == null)
                    {
                        Debug.LogWarning($"[{LogTag}] A response came with no Manager; dropped.");
                        return;
                    }
                    if (values.UserText != null)
                        manager.NotificationTextInputActionReceived?.Invoke(new MacNotificationTextInputActionResult(values.NotificationId, values.ActionId, values.UserText, userInfo));
                    else
                        manager.NotificationActionReceived?.Invoke(new MacNotificationActionResult(values.NotificationId, values.ActionId, userInfo));
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{LogTag}][{nameof(DeliverInteraction)}] dropped: {ex.Message}");
            }
            finally
            {
                FreeQuietly(nameof(DeliverInteraction), MacNotificationNative.FreeInteraction, interaction);
            }
        }
    }
}
#endif
