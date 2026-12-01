#nullable enable

#if UNITY_STANDALONE_OSX
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Singleton manager for macOS native notification operations.
    /// </summary>
    /// <remarks>
    /// Unavailable until stage 3 of the C ABI migration moves it to native-toolkit 2.0.0
    /// (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6): the 1.x bridge it called is gone. Each API that
    /// returns a result returns a failure with code -1 and <see cref="UnavailableMessage"/> on the next frame,
    /// once per call: the per-call callback, then <see cref="NotificationOperationCompleted"/> for the eight
    /// APIs that return a <see cref="MacNotificationResult"/> (also when there is no callback), as 1.x did.
    /// <see cref="HasPermission"/> answers false; it and the JSON APIs raise no event, as in 1.x. The cancel and
    /// remove APIs and <see cref="Initialize"/> do nothing, and the action events are never raised.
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

        /// <summary>The error every API reports until the feature moves to the C ABI (stage 3).</summary>
        internal const string UnavailableMessage = "Notification is not available yet on this build.";

        /// <summary>The error code of <see cref="UnavailableMessage"/>.</summary>
        internal const int UnavailableCode = -1;

        private static MacNotificationManager? _instance;

        // Results owed to callers, delivered from this Manager's Update (Codex C-1).
        private static readonly MacNotificationPendingQueue s_pending = new();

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
        /// badge, registerCategory, removeCategory) completes.
        /// </summary>
        public event Action<MacNotificationResult>? NotificationOperationCompleted;

#pragma warning disable CS0067 // Not raised until the C ABI move (stage 3).
        /// <summary>Raised when the user taps a notification action button.</summary>
        public event Action<MacNotificationActionResult>? NotificationActionReceived;

        /// <summary>Raised when the user submits a text input notification action.</summary>
        public event Action<MacNotificationTextInputActionResult>? NotificationTextInputActionReceived;
#pragma warning restore CS0067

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

            Initialize();
        }

        private void Update()
        {
            if (_instance == this) s_pending.RunPending();
        }

        private void OnDestroy()
        {
            Debug.Log($"[{LogTag}][{nameof(OnDestroy)}]");
            if (_instance != this) return;
            _instance = null;
            s_pending.Clear();
        }

        // Static state outlives an Editor Play session when "Reload Domain" is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => s_pending.Clear();

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Registers MacNotificationManager as UNUserNotificationCenterDelegate and sets persistent callbacks.
        /// Called automatically in Awake. Does nothing until the C ABI move (see the class remarks).
        /// </summary>
        public void Initialize()
        {
            Debug.Log($"[{LogTag}][{nameof(Initialize)}]");
        }

        /// <summary>Requests notification authorization from the user.</summary>
        public void RequestPermission(Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(RequestPermission)}] onResult: {onResult != null}");
            Unavailable(OperationRequestPermission, onResult);
        }

        /// <summary>Checks whether the app currently has notification permission.</summary>
        public void HasPermission(Action<bool> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(HasPermission)}] onResult: {onResult != null}");
            Instance.Owe(() => onResult?.Invoke(false));
        }

        /// <summary>Returns the current notification authorization status as a JSON result.</summary>
        public void GetAuthorizationStatus(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetAuthorizationStatus)}] onResult: {onResult != null}");
            UnavailableJson(OperationGetAuthorizationStatus, onResult);
        }

        /// <summary>Opens the app's notification settings page in System Preferences.</summary>
        public void OpenSettings(Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(OpenSettings)}] onResult: {onResult != null}");
            Unavailable(OperationOpenSettings, onResult);
        }

        /// <summary>Immediately shows a notification.</summary>
        public void ShowNotification(string contentJson, string? triggerJson = null, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(ShowNotification)}] contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Unavailable(OperationShow, onResult);
        }

        /// <summary>Schedules a notification for future delivery.</summary>
        public void ScheduleNotification(string contentJson, string triggerJson, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(ScheduleNotification)}] contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Unavailable(OperationSchedule, onResult);
        }

        /// <summary>Updates an existing pending notification.</summary>
        public void UpdateNotification(string identifier, string contentJson, string? triggerJson = null, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(UpdateNotification)}] identifier: {identifier}, contentJson: {contentJson}, triggerJson: {triggerJson}, onResult: {onResult != null}");
            Unavailable(OperationUpdate, onResult);
        }

        /// <summary>Cancels a specific pending notification (fire-and-forget).</summary>
        public void CancelNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(CancelNotification)}] identifier: {identifier}");
        }

        /// <summary>Cancels all pending notifications (fire-and-forget).</summary>
        public void CancelAllNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(CancelAllNotifications)}]");
        }

        /// <summary>Cancels a specific scheduled notification (fire-and-forget).</summary>
        public void CancelScheduledNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(CancelScheduledNotification)}] identifier: {identifier}");
        }

        /// <summary>Cancels all scheduled notifications (fire-and-forget).</summary>
        public void CancelAllScheduledNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(CancelAllScheduledNotifications)}]");
        }

        /// <summary>Returns all pending notification requests as a JSON result.</summary>
        public void GetScheduledNotifications(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetScheduledNotifications)}] onResult: {onResult != null}");
            UnavailableJson(OperationGetScheduled, onResult);
        }

        /// <summary>Returns all delivered notifications as a JSON result.</summary>
        public void GetDeliveredNotifications(Action<MacNotificationJsonResult> onResult)
        {
            Debug.Log($"[{LogTag}][{nameof(GetDeliveredNotifications)}] onResult: {onResult != null}");
            UnavailableJson(OperationGetDelivered, onResult);
        }

        /// <summary>Removes a specific delivered notification from Notification Center (fire-and-forget).</summary>
        public void RemoveDeliveredNotification(string identifier)
        {
            Debug.Log($"[{LogTag}][{nameof(RemoveDeliveredNotification)}] identifier: {identifier}");
        }

        /// <summary>Removes all delivered notifications from Notification Center (fire-and-forget).</summary>
        public void RemoveAllDeliveredNotifications()
        {
            Debug.Log($"[{LogTag}][{nameof(RemoveAllDeliveredNotifications)}]");
        }

        /// <summary>Registers a notification category for use with action buttons.</summary>
        public void RegisterCategory(string categoryJson, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(RegisterCategory)}] categoryJson: {categoryJson}, onResult: {onResult != null}");
            Unavailable(OperationRegisterCategory, onResult);
        }

        /// <summary>Removes a registered notification category.</summary>
        public void RemoveCategory(string identifier, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(RemoveCategory)}] identifier: {identifier}, onResult: {onResult != null}");
            Unavailable(OperationRemoveCategory, onResult);
        }

        /// <summary>Sets the app icon badge count. Pass 0 to clear the badge.</summary>
        public void SetBadgeCount(int count, Action<MacNotificationResult>? onResult = null)
        {
            Debug.Log($"[{LogTag}][{nameof(SetBadgeCount)}] count: {count}, onResult: {onResult != null}");
            Unavailable(OperationSetBadgeCount, onResult);
        }

        // ── The unavailable results ───────────────────────────────────────────────

        // Through Instance, so the Manager whose Update delivers the result exists even when the caller
        // holds a component it found some other way.
        private void Owe(Action delivery) => s_pending.Enqueue(delivery);

        // The callback, then the event read at delivery time (the 1.x order and timing; MacNotificationManager
        // 1.x, OnRequestPermissionResult).
        private static void Unavailable(string operation, Action<MacNotificationResult>? onResult)
        {
            var result = MacNotificationResult.Failure(operation, UnavailableCode, UnavailableMessage);
            Instance.Owe(() =>
            {
                try
                {
                    onResult?.Invoke(result);
                    _instance?.NotificationOperationCompleted?.Invoke(result);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{LogTag}][{operation}] {ex.Message}");
                }
            });
        }

        private static void UnavailableJson(string operation, Action<MacNotificationJsonResult>? onResult)
        {
            var result = MacNotificationJsonResult.Failure(operation, UnavailableCode, UnavailableMessage);
            Instance.Owe(() => onResult?.Invoke(result));
        }
    }
}
#endif
