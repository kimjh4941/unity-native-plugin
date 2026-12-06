#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Text.RegularExpressions;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

    /// <summary>
    /// The bridge to native-toolkit's C ABI for macOS notifications (<c>Notification.h</c> in MacLibraryCApi): the
    /// structs, the callback types, the <c>extern</c> declarations, and the pure conversions between
    /// <see cref="MacNotificationManager"/>'s JSON API and the C ABI (artifact/macos/notification, C ABI design v3).
    /// </summary>
    /// <remarks>
    /// The declarations compile in the Editor too, so the EditMode check compares them with the headers; they are called
    /// on a macOS player only. Everything else here is pure and tested in EditMode (D-1).
    /// </remarks>
    internal static class MacNotificationCApi
    {
        // ntk_notification_error (Notification.h).
        internal const int ErrorNone = 0;
        internal const int ErrorInvalidParameter = 1;
        internal const int ErrorNotInitialized = 2;
        internal const int ErrorNotSupported = 3;
        internal const int ErrorUnknown = 4;
        internal const int ErrorOutOfMemory = 5;
        internal const int ErrorCanceled = 6;
        internal const int ErrorCanceledBySystem = 7;
        internal const int ErrorNotForeground = 8;
        internal const int ErrorPermissionDenied = 10;
        internal const int ErrorStorageFailed = 13;
        internal const int ErrorSettingsNotOpened = 15;
        internal const int ErrorWrongThread = 16;
        internal const int ErrorAddRequestFailed = 18;
        internal const int ErrorSetBadgeCountFailed = 19;
        internal const int ErrorAuthorizationFailed = 20;

        // ntk_notification_authorization_status.
        internal const int StatusNotDetermined = 0;
        internal const int StatusDenied = 1;
        internal const int StatusAuthorized = 2;
        internal const int StatusProvisional = 3;
        internal const int StatusUnsupported = 6;

        // ntk_notification_trigger_kind and ntk_notification_calendar_fields.
        internal const int TriggerTimeInterval = 0;
        internal const int TriggerCalendar = 1;
        internal const int TriggerImmediate = 3;
        internal const uint CalendarYear = 1u << 0;
        internal const uint CalendarMonth = 1u << 1;
        internal const uint CalendarDay = 1u << 2;
        internal const uint CalendarHour = 1u << 3;
        internal const uint CalendarMinute = 1u << 4;
        internal const uint CalendarSecond = 1u << 5;

        // 1.x's codes (MacLibrary's NotificationDomainError and BridgeError).
        internal const int CodeUnsupportedOs = 1001;
        internal const int CodePermissionDenied = 1002;
        internal const int CodePermissionRequestFailed = 1003;
        internal const int CodeInvalidContent = 1101;
        internal const int CodeInvalidTrigger = 1102;
        internal const int CodeInvalidCategory = 1103;
        internal const int CodeAddFailed = 1201;
        internal const int CodeSetBadgeFailed = 1204;
        internal const int CodeOpenSettingsFailed = 1205;
        internal const int CodeParseFailed = 1301;
        internal const int CodeUnknown = 1999;

        // ── The callbacks of Notification.h this package uses (main thread) ──

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DoneCallback(IntPtr userData, int error, uint systemCode);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void BoolCallback(IntPtr userData, int error, uint systemCode, int value);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void StatusCallback(IntPtr userData, int error, uint systemCode, int status);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void ListCallback(IntPtr userData, int error, uint systemCode, IntPtr list);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void InteractionCallback(IntPtr userData, IntPtr interaction);

        // ── The structs of Notification.h (#pragma pack 8; StructLayoutTests.m 130-161) ──

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Trigger
        {
            public uint StructSize;
            public uint Reserved0;
            public int Kind;
            public byte Repeats;
            public byte Reserved1a, Reserved1b, Reserved1c;
            public double Seconds;
            public uint CalendarFields;
            public int Year;
            public int Month;
            public int Day;
            public int Hour;
            public int Minute;
            public int Second;
            public int Weekday;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Action
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Id;
            public IntPtr Title;
            public IntPtr TextInputPlaceholder;
            public byte IsForeground;
            public byte IsTextInput;
            public byte Reserved1a, Reserved1b, Reserved1c, Reserved1d, Reserved1e, Reserved1f;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        internal struct Category
        {
            public uint StructSize;
            public uint Reserved0;
            public IntPtr Id;
            public IntPtr Actions;
            public UIntPtr ActionCount;
        }

        // ── The functions of Notification.h this package uses. Struct pointers are IntPtr (NULL where allowed),
        // callbacks are function pointers, release is always NULL (user_data is a call number: nothing to free; D-2). ──

        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_install();
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_request_permission_async(uint options, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_get_authorization_status_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_has_permission_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_open_settings_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_show_async(IntPtr content, IntPtr trigger, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_update_async(IntPtr identifier, IntPtr content, IntPtr trigger, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_schedule_async(IntPtr content, IntPtr trigger, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_cancel_scheduled_async(IntPtr identifier, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_cancel_all_scheduled_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_get_scheduled_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_get_delivered_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_remove_delivered_async(IntPtr identifier, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_remove_all_delivered_async(IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_register_category_async(IntPtr category, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_remove_category_async(IntPtr identifier, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_set_badge_count_async(int count, IntPtr callback, IntPtr userData, IntPtr release);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_add_interaction_listener(IntPtr callback, IntPtr userData, IntPtr release, out IntPtr listener);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_create(IntPtr id, IntPtr title, out IntPtr content);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_set_body(IntPtr content, IntPtr body);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_set_subtitle(IntPtr content, IntPtr subtitle);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_set_category(IntPtr content, IntPtr categoryId);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_add_user_info(IntPtr content, IntPtr key, IntPtr value);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern int ntk_notification_content_set_badge(IntPtr content, int badge);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern void ntk_notification_content_free(IntPtr content);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern UIntPtr ntk_notification_list_count(IntPtr list);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_list_identifier_at(IntPtr list, UIntPtr index, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_list_title_at(IntPtr list, UIntPtr index, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_list_body_at(IntPtr list, UIntPtr index, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern long ntk_notification_list_date_millis_at(IntPtr list, UIntPtr index);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern void ntk_notification_list_free(IntPtr list);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_interaction_notification_id(IntPtr interaction, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_interaction_action_id(IntPtr interaction, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_interaction_user_text(IntPtr interaction, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern IntPtr ntk_notification_interaction_user_info_json(IntPtr interaction, out UIntPtr size);
        [DllImport(MacNativeToolkitCApi.LibraryName)] internal static extern void ntk_notification_interaction_free(IntPtr interaction);

        // ── D-7: errors ──────────────────────────────────────────────────────────

        internal static string ErrorName(int error) => error switch
        {
            ErrorNone => "NONE",
            ErrorInvalidParameter => "INVALID_PARAMETER",
            ErrorNotInitialized => "NOT_INITIALIZED",
            ErrorNotSupported => "NOT_SUPPORTED",
            ErrorUnknown => "UNKNOWN",
            ErrorNotForeground => "NOT_FOREGROUND",
            ErrorPermissionDenied => "PERMISSION_DENIED",
            ErrorStorageFailed => "STORAGE_FAILED",
            ErrorSettingsNotOpened => "SETTINGS_NOT_OPENED",
            ErrorWrongThread => "WRONG_THREAD",
            ErrorAddRequestFailed => "ADD_REQUEST_FAILED",
            ErrorSetBadgeCountFailed => "SET_BADGE_COUNT_FAILED",
            ErrorAuthorizationFailed => "AUTHORIZATION_FAILED",
            _ => error.ToString(CultureInfo.InvariantCulture),
        };

        /// <summary>
        /// D-7: a C error as 1.x's code. <c>INVALID_PARAMETER</c> stood for several 1.x codes, so the operation picks
        /// one; anything unknown is 1999.
        /// </summary>
        internal static int ToCode(string operation, int error) => error switch
        {
            ErrorNotSupported => CodeUnsupportedOs,
            ErrorPermissionDenied => CodePermissionDenied,
            ErrorAuthorizationFailed => CodePermissionRequestFailed,
            ErrorStorageFailed => CodeInvalidCategory,
            ErrorAddRequestFailed => CodeAddFailed,
            ErrorSetBadgeCountFailed => CodeSetBadgeFailed,
            ErrorSettingsNotOpened => CodeOpenSettingsFailed,
            ErrorInvalidParameter => operation switch
            {
                MacNotificationManager.OperationShow or MacNotificationManager.OperationSchedule or MacNotificationManager.OperationUpdate => CodeInvalidContent,
                MacNotificationManager.OperationRegisterCategory or MacNotificationManager.OperationRemoveCategory => CodeInvalidCategory,
                MacNotificationManager.OperationSetBadgeCount => CodeSetBadgeFailed,
                _ => CodeUnknown,
            },
            _ => CodeUnknown,
        };

        /// <summary>D-7: the fixed message of a code (1.x's <c>errorMessage</c> without the values it carried).</summary>
        internal static string Message(int code) => code switch
        {
            CodeUnsupportedOs => "Unsupported OS.",
            CodePermissionDenied => "Notification permission denied.",
            CodePermissionRequestFailed => "Failed to request notification permission.",
            CodeInvalidContent => "Invalid notification content.",
            CodeInvalidTrigger => "Invalid notification trigger.",
            CodeInvalidCategory => "Invalid notification category.",
            CodeAddFailed => "Failed to add notification request.",
            CodeSetBadgeFailed => "Failed to set badge count.",
            CodeOpenSettingsFailed => "Failed to open notification settings.",
            _ => "Unknown notification error.",
        };

        /// <summary>1.x's <c>BridgeError.parseFailed</c> message, reason included (D-4).</summary>
        internal static string ParseFailed(string reason) => "Failed to parse JSON: " + reason;

        // ── D-4: 1.x's JSON reading ────────────────────────────────────────────

        /// <summary>What 1.x's <c>parseContent</c> read.</summary>
        internal sealed class Content
        {
            internal string Id = "";
            internal string Title = "";
            internal string? Body;
            internal string? Subtitle;
            internal string? CategoryIdentifier;
            internal long? Badge;
            internal Dictionary<string, string>? UserInfo;
        }

        /// <summary>What 1.x's <c>parseTrigger</c> read: immediate, a time interval, or calendar fields.</summary>
        internal sealed class TriggerSpec
        {
            internal int Kind = TriggerImmediate;
            internal double Seconds;
            internal bool Repeats;
            internal long? Year, Month, Day, Hour, Minute, Second;
        }

        /// <summary>What 1.x's <c>parseCategory</c> read (actions without an id or a title already dropped).</summary>
        internal sealed class CategorySpec
        {
            internal string Id = "";
            internal List<(string Id, string Title, bool IsForeground, bool IsTextInput, string? Placeholder)> Actions = new();
        }

        private static MacJsonValue? Object(string? json)
        {
            MacJsonValue? root = MacClipboardJsonReader.Parse(json);
            return root != null && root.Kind == MacJsonValueKind.Object ? root : null;
        }

        private static string? String(MacJsonValue root, string key) =>
            root.TryGetMember(key, out MacJsonValue value) && value.TryGetString(out string s) ? s : null;

        /// <summary>Swift's <c>as? Int</c>: a number with an integral value (64-bit), or a bool.</summary>
        internal static long? AsInt(MacJsonValue? value)
        {
            if (value == null) return null;
            if (value.TryGetBool(out bool b)) return b ? 1 : 0;
            return value.TryGetInt64(out long n) ? n : (long?)null;
        }

        /// <summary>Swift's <c>as? Double</c>: a number, or a bool.</summary>
        internal static double? AsDouble(MacJsonValue? value)
        {
            if (value == null) return null;
            if (value.TryGetBool(out bool b)) return b ? 1 : 0;
            return value.TryGetDouble(out double d) ? d : (double?)null;
        }

        /// <summary>Swift's <c>as? Bool</c>: true, false, or a number that is 0 or 1.</summary>
        internal static bool? AsBool(MacJsonValue? value)
        {
            if (value == null) return null;
            if (value.TryGetBool(out bool b)) return b;
            if (value.TryGetDouble(out double d) && (d == 0 || d == 1)) return d == 1;
            return null;
        }

        /// <summary>1.x's <c>parseContent</c>: a content, or 1.x's message.</summary>
        internal static Content? ParseContent(string? json, out string? error)
        {
            error = null;
            MacJsonValue? root = Object(json);
            if (root == null)
            {
                error = ParseFailed("invalid JSON for NotificationContent");
                return null;
            }
            string? id = String(root, "id");
            if (string.IsNullOrEmpty(id))
            {
                error = ParseFailed("missing or empty 'id' in NotificationContent");
                return null;
            }
            string? title = String(root, "title");
            if (string.IsNullOrEmpty(title))
            {
                error = ParseFailed("missing or empty 'title' in NotificationContent");
                return null;
            }
            var content = new Content
            {
                Id = id!,
                Title = title!,
                Body = String(root, "body"),
                Subtitle = String(root, "subtitle"),
                CategoryIdentifier = String(root, "categoryIdentifier"),
                Badge = AsInt(root.GetMemberOrNull("badge")),
            };
            // as? [String: String]: every value a string, or nothing.
            if (root.TryGetMember("userInfo", out MacJsonValue userInfo) && userInfo.Kind == MacJsonValueKind.Object)
            {
                var map = new Dictionary<string, string>();
                bool all = true;
                foreach (string key in userInfo.MemberNames())
                {
                    if (userInfo.TryGetMember(key, out MacJsonValue v) && v.TryGetString(out string s)) map[key] = s;
                    else
                    {
                        all = false;
                        break;
                    }
                }
                if (all) content.UserInfo = map;
            }
            return content;
        }

        /// <summary>1.x's <c>parseTrigger</c>. <c>null</c> is <c>{}</c> (the bridge's nil), so immediate.</summary>
        internal static TriggerSpec? ParseTrigger(string? json, out string? error)
        {
            error = null;
            MacJsonValue? root = Object(json ?? "{}");
            if (root == null)
            {
                error = ParseFailed("invalid JSON for NotificationTrigger");
                return null;
            }
            string type = String(root, "type") ?? "immediate";
            switch (type)
            {
                case "immediate":
                    return new TriggerSpec { Kind = TriggerImmediate };
                case "timeInterval":
                    double? seconds = AsDouble(root.GetMemberOrNull("seconds"));
                    if (seconds == null)
                    {
                        error = ParseFailed("'seconds' required for timeInterval trigger");
                        return null;
                    }
                    return new TriggerSpec
                    {
                        Kind = TriggerTimeInterval,
                        Seconds = seconds.Value,
                        Repeats = AsBool(root.GetMemberOrNull("repeats")) ?? false,
                    };
                case "calendar":
                    return new TriggerSpec
                    {
                        Kind = TriggerCalendar,
                        Year = AsInt(root.GetMemberOrNull("year")),
                        Month = AsInt(root.GetMemberOrNull("month")),
                        Day = AsInt(root.GetMemberOrNull("day")),
                        Hour = AsInt(root.GetMemberOrNull("hour")),
                        Minute = AsInt(root.GetMemberOrNull("minute")),
                        Second = AsInt(root.GetMemberOrNull("second")),
                        Repeats = AsBool(root.GetMemberOrNull("repeats")) ?? false,
                    };
                default:
                    error = ParseFailed($"unknown trigger type: {type}");
                    return null;
            }
        }

        /// <summary>1.x's <c>parseCategory</c>: actions all objects or none; an action without id or title dropped.</summary>
        internal static CategorySpec? ParseCategory(string? json, out string? error)
        {
            error = null;
            MacJsonValue? root = Object(json);
            if (root == null)
            {
                error = ParseFailed("invalid JSON for NotificationCategory");
                return null;
            }
            string? id = String(root, "id");
            if (string.IsNullOrEmpty(id))
            {
                error = ParseFailed("missing or empty 'id' in NotificationCategory");
                return null;
            }
            var category = new CategorySpec { Id = id! };
            if (root.TryGetMember("actions", out MacJsonValue actions) && actions.Kind == MacJsonValueKind.Array)
            {
                IReadOnlyList<MacJsonValue> list = actions.AsArray();
                bool allObjects = true;
                foreach (MacJsonValue a in list) allObjects &= a.Kind == MacJsonValueKind.Object;
                if (allObjects)
                {
                    foreach (MacJsonValue a in list)
                    {
                        string? actionId = String(a, "id");
                        string? title = String(a, "title");
                        if (actionId == null || title == null) continue;
                        category.Actions.Add((actionId, title,
                            AsBool(a.GetMemberOrNull("isForeground")) ?? false,
                            AsBool(a.GetMemberOrNull("isTextInput")) ?? false,
                            String(a, "textInputPlaceholder")));
                    }
                }
            }
            return category;
        }

        // ── D-9: 1.x's content checks, before the trigger ───────────────────────

        // 1.x's pattern as written: like Foundation's, .NET's $ also matches before a final newline (review v1, Codex C-3).
        private static readonly Regex s_idPattern = new(@"^[A-Za-z0-9\-_]{1,128}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Whether a string is within <paramref name="max"/> Swift characters, as far as C# can tell: within in UTF-16 is
        /// within (a Swift character is one UTF-16 unit or more); over in UTF-16 is over only when every unit is a
        /// character that stands alone (ASCII but CR, Latin letters, full-width kana, CJK ideographs, precomposed
        /// Hangul). Anything else may join its neighbours (marks, ZWJ, halfwidth voiced marks, Thai SARA AM, prepend
        /// letters, jamo, surrogates), so the library decides (D-9; implementation review v1, R-1).
        /// </summary>
        internal static bool MayBeWithin(string value, int max)
        {
            if (value.Length <= max) return true;
            foreach (char c in value)
                if (!StandsAlone(c)) return true;
            return false;
        }

        private static bool StandsAlone(char c) =>
            (c < 0x80 && c != '\r')
            || (c >= '\u00A0' && c <= '\u024F')
            || (c >= '\u3041' && c <= '\u3096') || (c >= '\u30A1' && c <= '\u30FA')
            || (c >= '\u4E00' && c <= '\u9FFF')
            || (c >= '\uAC00' && c <= '\uD7A3');

        /// <summary>1.x's <c>validateContent</c>: id 1-128 of [A-Za-z0-9-_], title 1-128, body up to 1024 (D-9).</summary>
        internal static bool IsValidContent(Content content) =>
            s_idPattern.IsMatch(content.Id)
            && content.Title.Length > 0 && MayBeWithin(content.Title, 128)
            && (content.Body == null || MayBeWithin(content.Body, 1024));

        /// <summary>
        /// D-5 and D-9: the trigger to pass for an operation, or 1102. NULL (<paramref name="trigger"/> null) is immediate.
        /// Update keeps 1.x's 0.5-second delivery as immediate; show and schedule keep 1.x's 1102.
        /// </summary>
        internal static int? CheckTrigger(string operation, TriggerSpec spec, out Trigger? trigger)
        {
            trigger = null;
            bool update = operation == MacNotificationManager.OperationUpdate;
            switch (spec.Kind)
            {
                case TriggerImmediate:
                    return operation == MacNotificationManager.OperationSchedule ? CodeInvalidTrigger : (int?)null;
                case TriggerTimeInterval:
                    double s = spec.Seconds;
                    if (double.IsNaN(s) || double.IsInfinity(s)) return CodeInvalidTrigger;
                    if (spec.Repeats && s < 60) return CodeInvalidTrigger;
                    if (update)
                    {
                        if (s <= 0) return CodeInvalidTrigger;
                        if (!spec.Repeats && s < 1) return null;
                    }
                    else if (s < 1) return CodeInvalidTrigger;
                    trigger = new Trigger { StructSize = (uint)Marshal.SizeOf<Trigger>(), Kind = TriggerTimeInterval, Repeats = spec.Repeats ? (byte)1 : (byte)0, Seconds = s };
                    return null;
                default:
                    uint fields = 0;
                    var t = new Trigger { StructSize = (uint)Marshal.SizeOf<Trigger>(), Kind = TriggerCalendar, Repeats = spec.Repeats ? (byte)1 : (byte)0 };
                    if (!Field(spec.Year, int.MinValue, int.MaxValue, CalendarYear, ref fields, out t.Year)
                        || !Field(spec.Month, 1, 12, CalendarMonth, ref fields, out t.Month)
                        || !Field(spec.Day, 1, 31, CalendarDay, ref fields, out t.Day)
                        || !Field(spec.Hour, 0, 23, CalendarHour, ref fields, out t.Hour)
                        || !Field(spec.Minute, 0, 59, CalendarMinute, ref fields, out t.Minute)
                        || !Field(spec.Second, 0, 59, CalendarSecond, ref fields, out t.Second))
                    {
                        return CodeInvalidTrigger;
                    }
                    if (fields == 0) return CodeInvalidTrigger;
                    t.CalendarFields = fields;
                    trigger = t;
                    return null;
            }
        }

        private static bool Field(long? value, long min, long max, uint bit, ref uint fields, out int field)
        {
            field = 0;
            if (value == null) return true;
            if (value.Value < min || value.Value > max) return false;
            field = (int)value.Value;
            fields |= bit;
            return true;
        }

        /// <summary>D-10: cut at the first U+0000, as a C string would be.</summary>
        internal static string CutAtNul(string value)
        {
            int nul = value.IndexOf('\0');
            return nul < 0 ? value : value.Substring(0, nul);
        }

        internal static bool HasNul(string? value) => value != null && value.IndexOf('\0') >= 0;

        // ── D-5, D-17: building a content through its builder ───────────────────

        /// <summary>The C ABI's content builder (the C functions on a player, fakes in the tests).</summary>
        internal interface IContentBuilder
        {
            int Create(string id, string title, out IntPtr content);
            int SetBody(IntPtr content, string? body);
            int SetSubtitle(IntPtr content, string? subtitle);
            int SetCategory(IntPtr content, string? categoryId);
            int AddUserInfo(IntPtr content, string key, string value);
            int SetBadge(IntPtr content, int badge);
            void Free(IntPtr content);
        }

        /// <summary>
        /// Builds <paramref name="content"/> (D-5 (a) applied: a badge below -1 is -1, an empty category is none). The
        /// first error stops it; the builder is then freed and <see cref="IntPtr.Zero"/> returned. A userInfo key with
        /// U+0000 is an error (D-10).
        /// </summary>
        internal static int Build(IContentBuilder builder, Content content, out IntPtr handle)
        {
            int error = builder.Create(content.Id, content.Title, out handle);
            if (error != ErrorNone)
            {
                if (handle != IntPtr.Zero) builder.Free(handle);
                handle = IntPtr.Zero;
                return error;
            }
            error = Fill(builder, content, handle);
            if (error == ErrorNone) return ErrorNone;
            builder.Free(handle);
            handle = IntPtr.Zero;
            return error;
        }

        private static int Fill(IContentBuilder builder, Content content, IntPtr handle)
        {
            int error;
            if (content.Body != null && (error = builder.SetBody(handle, content.Body)) != ErrorNone) return error;
            if (content.Subtitle != null && (error = builder.SetSubtitle(handle, content.Subtitle)) != ErrorNone) return error;
            if (!string.IsNullOrEmpty(content.CategoryIdentifier))
            {
                // An id the C string would cut names another category (D-10; review v1, R-2).
                if (HasNul(content.CategoryIdentifier)) return ErrorInvalidParameter;
                if ((error = builder.SetCategory(handle, content.CategoryIdentifier)) != ErrorNone) return error;
            }
            if (content.UserInfo != null)
            {
                foreach (KeyValuePair<string, string> pair in content.UserInfo)
                {
                    if (HasNul(pair.Key)) return ErrorInvalidParameter;
                    if ((error = builder.AddUserInfo(handle, pair.Key, pair.Value)) != ErrorNone) return error;
                }
            }
            if (content.Badge != null)
            {
                long badge = content.Badge.Value;
                if (badge > int.MaxValue) return ErrorInvalidParameter;
                if ((error = builder.SetBadge(handle, badge < -1 ? -1 : (int)badge)) != ErrorNone) return error;
            }
            return ErrorNone;
        }

        /// <summary>
        /// The <c>ntk_notification_category</c> of a category: placeholders of non-text actions and actions with an empty
        /// id are dropped (D-5). <c>null</c> when an id has U+0000 (1103, D-10).
        /// </summary>
        internal static IntPtr BuildCategory(CategorySpec spec, List<IntPtr> allocated)
        {
            if (HasNul(spec.Id)) return IntPtr.Zero;
            var kept = new List<(string Id, string Title, bool IsForeground, bool IsTextInput, string? Placeholder)>();
            foreach (var a in spec.Actions)
            {
                if (a.Id.Length == 0) continue;
                if (HasNul(a.Id)) return IntPtr.Zero;
                kept.Add(a);
            }
            int size = Marshal.SizeOf<Action>();
            IntPtr array = kept.Count == 0 ? IntPtr.Zero : MacNativeToolkitCApi.Alloc(size * kept.Count, allocated);
            for (int i = 0; i < kept.Count; i++)
            {
                var a = kept[i];
                var action = new Action
                {
                    StructSize = (uint)size,
                    Id = MacNativeToolkitCApi.AllocUtf8(a.Id, allocated),
                    Title = MacNativeToolkitCApi.AllocUtf8(a.Title, allocated),
                    TextInputPlaceholder = a.IsTextInput ? MacNativeToolkitCApi.AllocUtf8(a.Placeholder, allocated) : IntPtr.Zero,
                    IsForeground = a.IsForeground ? (byte)1 : (byte)0,
                    IsTextInput = a.IsTextInput ? (byte)1 : (byte)0,
                };
                Marshal.StructureToPtr(action, array + i * size, false);
            }
            var category = new Category
            {
                StructSize = (uint)Marshal.SizeOf<Category>(),
                Id = MacNativeToolkitCApi.AllocUtf8(spec.Id, allocated),
                Actions = array,
                ActionCount = (UIntPtr)(ulong)kept.Count,
            };
            IntPtr pointer = MacNativeToolkitCApi.Alloc(Marshal.SizeOf<Category>(), allocated);
            Marshal.StructureToPtr(category, pointer, false);
            return pointer;
        }

        /// <summary>A trigger in unmanaged memory, or NULL.</summary>
        internal static IntPtr Place(Trigger? trigger, List<IntPtr> allocated)
        {
            if (trigger == null) return IntPtr.Zero;
            IntPtr pointer = MacNativeToolkitCApi.Alloc(Marshal.SizeOf<Trigger>(), allocated);
            Marshal.StructureToPtr(trigger.Value, pointer, false);
            return pointer;
        }

        // ── D-11, D-12: results ────────────────────────────────────────────────

        /// <summary>1.x's status names (D-12).</summary>
        internal static string StatusJson(int status) => "{\"status\":\"" + status switch
        {
            StatusNotDetermined => "notDetermined",
            StatusDenied => "denied",
            StatusAuthorized => "authorized",
            StatusProvisional => "provisional",
            _ => "unsupported",
        } + "\"}";

        /// <summary>One notification of a list: id, title, body (null for none), and the delivery time (0 for none).</summary>
        internal readonly struct ListEntry
        {
            internal ListEntry(string identifier, string title, string? body, long millis)
            {
                Identifier = identifier;
                Title = title;
                Body = body;
                Millis = millis;
            }

            internal string Identifier { get; }
            internal string Title { get; }
            internal string? Body { get; }
            internal long Millis { get; }
        }

        /// <summary>The accessors of an <c>ntk_notification_list*</c>.</summary>
        internal interface IListSource
        {
            ulong Count();
            IntPtr IdentifierAt(ulong index, out UIntPtr size);
            IntPtr TitleAt(ulong index, out UIntPtr size);
            IntPtr BodyAt(ulong index, out UIntPtr size);
            long DateMillisAt(ulong index);
        }

        /// <summary>Reads a list; a NULL id or title throws (1999, D-17).</summary>
        internal static List<ListEntry> ReadList(IListSource source)
        {
            var entries = new List<ListEntry>();
            ulong count = source.Count();
            for (ulong i = 0; i < count; i++)
            {
                string id = MacNativeToolkitCApi.ReadUtf8OrNull(source.IdentifierAt(i, out UIntPtr idSize), idSize) ?? throw new InvalidOperationException("a listed id is NULL");
                string title = MacNativeToolkitCApi.ReadUtf8OrNull(source.TitleAt(i, out UIntPtr titleSize), titleSize) ?? throw new InvalidOperationException("a listed title is NULL");
                string? body = MacNativeToolkitCApi.ReadUtf8OrNull(source.BodyAt(i, out UIntPtr bodySize), bodySize);
                entries.Add(new ListEntry(id, title, body, source.DateMillisAt(i)));
            }
            return entries;
        }

        /// <summary>
        /// 1.x's list JSON (D-11): <c>identifier</c>, <c>title</c>, <c>body</c> when there is one, and <c>date</c> for a
        /// delivered notification (UTC, whole seconds), escaped as <c>JSONSerialization</c> does.
        /// </summary>
        internal static string ListJson(IReadOnlyList<ListEntry> entries, bool delivered)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < entries.Count; i++)
            {
                if (i > 0) sb.Append(',');
                ListEntry e = entries[i];
                sb.Append("{\"identifier\":");
                AppendString(sb, e.Identifier);
                sb.Append(",\"title\":");
                AppendString(sb, e.Title);
                if (e.Body != null)
                {
                    sb.Append(",\"body\":");
                    AppendString(sb, e.Body);
                }
                if (delivered && e.Millis != 0)
                {
                    sb.Append(",\"date\":");
                    AppendString(sb, IsoDate(e.Millis));
                }
                sb.Append('}');
            }
            return sb.Append(']').ToString();
        }

        /// <summary><c>ISO8601DateFormatter</c>'s default: UTC, whole seconds (rounded down), <c>Z</c>.</summary>
        internal static string IsoDate(long millis)
        {
            long seconds = millis >= 0 ? millis / 1000 : -((-millis + 999) / 1000);
            return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        /// <summary><c>JSONSerialization</c>'s escaping: quotes, backslash, <c>/</c>, the short control escapes, other controls as \u00XX.</summary>
        internal static void AppendString(StringBuilder sb, string value)
        {
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '/': sb.Append("\\/"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>
        /// D-14: 2.0.0's userInfo JSON with <c>/</c> as 1.x's <c>\/</c>. The JSON holds string values only, so <c>/</c>
        /// appears inside strings only.
        /// </summary>
        internal static string? EscapeSlashes(string? json) => json?.Replace("/", "\\/");

        /// <summary>What an interaction says.</summary>
        internal readonly struct InteractionValues
        {
            internal InteractionValues(string notificationId, string actionId, string? userText, string? userInfoJson)
            {
                NotificationId = notificationId;
                ActionId = actionId;
                UserText = userText;
                UserInfoJson = userInfoJson;
            }

            internal string NotificationId { get; }
            internal string ActionId { get; }
            internal string? UserText { get; }
            internal string? UserInfoJson { get; }
        }
    }
}
#endif
