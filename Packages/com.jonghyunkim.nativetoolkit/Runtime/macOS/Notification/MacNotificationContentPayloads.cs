#nullable enable

using System;

namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    // The macOS notification content and trigger payloads (MacNotificationJsonBuilder). Stage 4 of the macOS
    // C ABI move gave them the Mac prefix and this place (artifact/topics/macos-c-abi-2, rename design v3, D-1);
    // they were NotificationContentPayload, NotificationAttachmentPayload, TimeIntervalTriggerPayload and
    // CalendarTriggerPayload in JonghyunKim.NativeToolkit.Runtime.Notification, and LocationTriggerPayload went
    // (D-3). No guard, as before (D-9). The fields stay as they were (D-4): MacNotificationJsonBuilder reads only
    // id, title, subtitle, body, badge and categoryIdentifier of the content.

    /// <summary>
    /// Represents the content of a macOS notification.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Notification", sourceClassName: "NotificationContentPayload")]
    public sealed class MacNotificationContentPayload
    {
        /// <summary>Unique identifier for the notification.</summary>
        public string id = string.Empty;

        /// <summary>Title text of the notification.</summary>
        public string title = string.Empty;

        /// <summary>Optional subtitle text shown below the title.</summary>
        public string? subtitle;

        /// <summary>Optional body text of the notification.</summary>
        public string? body;

        /// <summary>Optional badge count to display on the app icon. Omitted when null.</summary>
        public int? badge;

        /// <summary>Optional sound name. Use "default", "defaultCritical", or a custom sound file name.</summary>
        public string? sound;

        /// <summary>Optional identifier of a registered category that provides action buttons.</summary>
        public string? categoryIdentifier;

        /// <summary>Optional interruption level. One of: "passive", "active", "timeSensitive", "critical".</summary>
        public string? interruptionLevel;

        /// <summary>Optional thread identifier for visually grouping related notifications.</summary>
        public string? threadIdentifier;

        /// <summary>Optional target content identifier used to route the notification to a specific scene.</summary>
        public string? targetContentIdentifier;

        /// <summary>Optional relevance score between 0.0 and 1.0 that determines notification summary ordering.</summary>
        public double? relevanceScore;

        /// <summary>Optional filter criteria used to group notifications in the summary.</summary>
        public string? filterCriteria;

        /// <summary>Optional list of media attachments associated with the notification.</summary>
        public MacNotificationAttachmentPayload[] attachments = Array.Empty<MacNotificationAttachmentPayload>();
    }

    /// <summary>
    /// Represents a media attachment (the type of <see cref="MacNotificationContentPayload.attachments"/>; not used on macOS).
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Notification", sourceClassName: "NotificationAttachmentPayload")]
    public sealed class MacNotificationAttachmentPayload
    {
        /// <summary>Unique identifier for the attachment.</summary>
        public string identifier = string.Empty;

        /// <summary>File URL pointing to the attachment resource.</summary>
        public string fileURL = string.Empty;
    }

    /// <summary>
    /// Trigger that fires a notification after a specified time interval elapses.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Notification", sourceClassName: "TimeIntervalTriggerPayload")]
    public sealed class MacTimeIntervalTriggerPayload
    {
        /// <summary>Number of seconds until the notification fires. Must be greater than zero.</summary>
        public double interval = 1.0;

        /// <summary>Whether the trigger repeats indefinitely after each interval.</summary>
        public bool repeats = false;
    }

    /// <summary>
    /// Trigger that fires a notification at a specific calendar date and time.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(false, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.Notification", sourceClassName: "CalendarTriggerPayload")]
    public sealed class MacCalendarTriggerPayload
    {
        /// <summary>Optional year component of the trigger date.</summary>
        public int? year;

        /// <summary>Optional month component of the trigger date (1–12).</summary>
        public int? month;

        /// <summary>Optional day component of the trigger date (1–31).</summary>
        public int? day;

        /// <summary>Optional hour component of the trigger time (0–23).</summary>
        public int? hour;

        /// <summary>Optional minute component of the trigger time (0–59).</summary>
        public int? minute;

        /// <summary>Optional second component of the trigger time (0–59).</summary>
        public int? second;

        /// <summary>Whether the trigger repeats on the matching calendar components.</summary>
        public bool repeats = false;
    }
}
