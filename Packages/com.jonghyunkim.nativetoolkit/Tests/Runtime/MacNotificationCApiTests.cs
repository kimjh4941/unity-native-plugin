#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using N = JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi;
using M = JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationManager;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacNotificationCApi"/> (artifact/macos/notification, C ABI design v3, 4): the structs against
    /// native-toolkit's layout tests, the constants against Notification.h, the error table (written here from
    /// NotificationMapping.swift and 1.x's NotificationDomainError, not copied from the code), 1.x's JSON reading, the
    /// content and trigger checks, the builder sequence, and the results.
    /// </summary>
    public sealed class MacNotificationCApiTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";

        private static int Offset<T>(string field) => Marshal.OffsetOf<T>(field).ToInt32();

        // ── Layout (StructLayoutTests.m 130-161) ──

        [Test]
        public void Structs_HaveTheHeadersSizesAndOffsets()
        {
            Assert.AreEqual(56, Marshal.SizeOf<N.Trigger>());
            Assert.AreEqual(40, Marshal.SizeOf<N.Action>());
            Assert.AreEqual(32, Marshal.SizeOf<N.Category>());
            Assert.AreEqual(new[] { 0, 4, 8, 12, 13, 16, 24, 28, 32, 36, 40, 44, 48, 52 },
                new[] { "StructSize", "Reserved0", "Kind", "Repeats", "Reserved1a", "Seconds", "CalendarFields", "Year", "Month", "Day", "Hour", "Minute", "Second", "Weekday" }
                    .Select(Offset<N.Trigger>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 32, 33, 34 },
                new[] { "StructSize", "Reserved0", "Id", "Title", "TextInputPlaceholder", "IsForeground", "IsTextInput", "Reserved1a" }.Select(Offset<N.Action>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24 },
                new[] { "StructSize", "Reserved0", "Id", "Actions", "ActionCount" }.Select(Offset<N.Category>).ToArray());
        }

        [Test]
        public void Constants_MatchNotificationH()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            string h = File.ReadAllText(Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC", "Notification.h"));
            long Value(string name)
            {
                Match shift = Regex.Match(h, @"\b" + Regex.Escape(name) + @"\s*=\s*1u\s*<<\s*(\d+)");
                if (shift.Success) return 1L << int.Parse(shift.Groups[1].Value);
                Match plain = Regex.Match(h, @"\b" + Regex.Escape(name) + @"\s*=\s*(\d+)");
                Assert.That(plain.Success, Is.True, $"{name} is not in Notification.h");
                return long.Parse(plain.Groups[1].Value);
            }
            var errors = new Dictionary<string, int>
            {
                ["NONE"] = N.ErrorNone, ["INVALID_PARAMETER"] = N.ErrorInvalidParameter, ["NOT_INITIALIZED"] = N.ErrorNotInitialized,
                ["NOT_SUPPORTED"] = N.ErrorNotSupported, ["UNKNOWN"] = N.ErrorUnknown, ["NOT_FOREGROUND"] = N.ErrorNotForeground,
                ["PERMISSION_DENIED"] = N.ErrorPermissionDenied, ["STORAGE_FAILED"] = N.ErrorStorageFailed,
                ["SETTINGS_NOT_OPENED"] = N.ErrorSettingsNotOpened, ["WRONG_THREAD"] = N.ErrorWrongThread,
                ["ADD_REQUEST_FAILED"] = N.ErrorAddRequestFailed, ["SET_BADGE_COUNT_FAILED"] = N.ErrorSetBadgeCountFailed,
                ["AUTHORIZATION_FAILED"] = N.ErrorAuthorizationFailed,
            };
            foreach (var pair in errors) Assert.AreEqual(Value("NTK_NOTIFICATION_ERROR_" + pair.Key), pair.Value, pair.Key);
            Assert.AreEqual(Value("NTK_NOTIFICATION_STATUS_NOT_DETERMINED"), N.StatusNotDetermined);
            Assert.AreEqual(Value("NTK_NOTIFICATION_STATUS_DENIED"), N.StatusDenied);
            Assert.AreEqual(Value("NTK_NOTIFICATION_STATUS_AUTHORIZED"), N.StatusAuthorized);
            Assert.AreEqual(Value("NTK_NOTIFICATION_STATUS_PROVISIONAL"), N.StatusProvisional);
            Assert.AreEqual(Value("NTK_NOTIFICATION_STATUS_UNSUPPORTED"), N.StatusUnsupported);
            Assert.AreEqual(Value("NTK_NOTIFICATION_TRIGGER_TIME_INTERVAL"), N.TriggerTimeInterval);
            Assert.AreEqual(Value("NTK_NOTIFICATION_TRIGGER_CALENDAR"), N.TriggerCalendar);
            Assert.AreEqual(Value("NTK_NOTIFICATION_TRIGGER_IMMEDIATE"), N.TriggerImmediate);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_YEAR"), (long)N.CalendarYear);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_MONTH"), (long)N.CalendarMonth);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_DAY"), (long)N.CalendarDay);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_HOUR"), (long)N.CalendarHour);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_MINUTE"), (long)N.CalendarMinute);
            Assert.AreEqual(Value("NTK_NOTIFICATION_CALENDAR_SECOND"), (long)N.CalendarSecond);
        }

        // ── D-7 ──

        [TestCase(M.OperationShow, N.ErrorNotSupported, 1001)]
        [TestCase(M.OperationShow, N.ErrorPermissionDenied, 1002)]
        [TestCase(M.OperationRequestPermission, N.ErrorAuthorizationFailed, 1003)]
        [TestCase(M.OperationShow, N.ErrorInvalidParameter, 1101)]
        [TestCase(M.OperationSchedule, N.ErrorInvalidParameter, 1101)]
        [TestCase(M.OperationUpdate, N.ErrorInvalidParameter, 1101)]
        [TestCase(M.OperationRegisterCategory, N.ErrorInvalidParameter, 1103)]
        [TestCase(M.OperationRemoveCategory, N.ErrorInvalidParameter, 1103)]
        [TestCase(M.OperationRegisterCategory, N.ErrorStorageFailed, 1103)]
        [TestCase(M.OperationShow, N.ErrorAddRequestFailed, 1201)]
        [TestCase(M.OperationSetBadgeCount, N.ErrorInvalidParameter, 1204)]
        [TestCase(M.OperationSetBadgeCount, N.ErrorSetBadgeCountFailed, 1204)]
        [TestCase(M.OperationOpenSettings, N.ErrorSettingsNotOpened, 1205)]
        [TestCase(M.OperationGetScheduled, N.ErrorInvalidParameter, 1999)]
        [TestCase(M.OperationShow, N.ErrorNotForeground, 1999)]
        [TestCase(M.OperationShow, N.ErrorNotInitialized, 1999)]
        [TestCase(M.OperationShow, N.ErrorUnknown, 1999)]
        [TestCase(M.OperationShow, 999, 1999)]
        public void ToCode_IsTheTableOfTheDesign(string operation, int error, int code)
        {
            Assert.AreEqual(code, N.ToCode(operation, error));
        }

        [TestCase(1002, "Notification permission denied.")]
        [TestCase(1003, "Failed to request notification permission.")]
        [TestCase(1101, "Invalid notification content.")]
        [TestCase(1102, "Invalid notification trigger.")]
        [TestCase(1103, "Invalid notification category.")]
        [TestCase(1204, "Failed to set badge count.")]
        [TestCase(1999, "Unknown notification error.")]
        public void Message_IsFixedPerCode(int code, string message)
        {
            Assert.AreEqual(message, N.Message(code));
        }

        // ── D-4: 1.x's JSON reading ──

        [TestCase("not json", "Failed to parse JSON: invalid JSON for NotificationContent")]
        [TestCase("[]", "Failed to parse JSON: invalid JSON for NotificationContent")]
        [TestCase("{\"title\":\"t\"}", "Failed to parse JSON: missing or empty 'id' in NotificationContent")]
        [TestCase("{\"id\":\"\",\"title\":\"t\"}", "Failed to parse JSON: missing or empty 'id' in NotificationContent")]
        [TestCase("{\"id\":1,\"title\":\"t\"}", "Failed to parse JSON: missing or empty 'id' in NotificationContent")]
        [TestCase("{\"id\":\"a\",\"title\":\"\"}", "Failed to parse JSON: missing or empty 'title' in NotificationContent")]
        public void ParseContent_Fails_With1xsMessages(string json, string message)
        {
            Assert.IsNull(N.ParseContent(json, out string? error));
            Assert.AreEqual(message, error);
        }

        [Test]
        public void ParseContent_ReadsAs1xDid()
        {
            N.Content c = N.ParseContent("{\"id\":\"a\",\"title\":\"t\",\"body\":\"b\",\"subtitle\":3,\"categoryIdentifier\":\"cat\",\"badge\":2.0,\"userInfo\":{\"k\":\"v\"}}", out _)!;
            Assert.AreEqual("a", c.Id);
            Assert.AreEqual("b", c.Body);
            Assert.IsNull(c.Subtitle, "not a string: ignored");
            Assert.AreEqual("cat", c.CategoryIdentifier);
            Assert.AreEqual(2, c.Badge);
            Assert.AreEqual("v", c.UserInfo!["k"]);
            Assert.IsNull(N.ParseContent("{\"id\":\"a\",\"title\":\"t\",\"userInfo\":{\"k\":\"v\",\"n\":1}}", out _)!.UserInfo, "all strings or nothing");
            Assert.IsNull(N.ParseContent("{\"id\":\"a\",\"title\":\"t\",\"badge\":1.5}", out _)!.Badge, "as? Int needs an integral value");
            Assert.AreEqual(1, N.ParseContent("{\"id\":\"a\",\"title\":\"t\",\"badge\":true}", out _)!.Badge, "a bool bridges to Int");
        }

        [Test]
        public void ParseTrigger_ReadsAs1xDid()
        {
            Assert.AreEqual(N.TriggerImmediate, N.ParseTrigger(null, out _)!.Kind, "null is {}");
            Assert.AreEqual(N.TriggerImmediate, N.ParseTrigger("{}", out _)!.Kind);
            Assert.AreEqual(N.TriggerImmediate, N.ParseTrigger("{\"type\":1}", out _)!.Kind, "a type that is not a string is immediate");
            N.TriggerSpec t = N.ParseTrigger("{\"type\":\"timeInterval\",\"seconds\":5,\"repeats\":1}", out _)!;
            Assert.AreEqual(5.0, t.Seconds);
            Assert.IsTrue(t.Repeats);
            N.TriggerSpec cal = N.ParseTrigger("{\"type\":\"calendar\",\"month\":12,\"hour\":\"x\"}", out _)!;
            Assert.AreEqual(12, cal.Month);
            Assert.IsNull(cal.Hour);
            Assert.IsNull(N.ParseTrigger("", out string? e1));
            Assert.AreEqual("Failed to parse JSON: invalid JSON for NotificationTrigger", e1);
            Assert.IsNull(N.ParseTrigger("{\"type\":\"timeInterval\"}", out string? e2));
            Assert.AreEqual("Failed to parse JSON: 'seconds' required for timeInterval trigger", e2);
            Assert.IsNull(N.ParseTrigger("{\"type\":\"location\"}", out string? e3));
            Assert.AreEqual("Failed to parse JSON: unknown trigger type: location", e3);
        }

        [Test]
        public void ParseCategory_ReadsAs1xDid()
        {
            Assert.IsNull(N.ParseCategory("{\"actions\":[]}", out string? e));
            Assert.AreEqual("Failed to parse JSON: missing or empty 'id' in NotificationCategory", e);
            N.CategorySpec c = N.ParseCategory("{\"id\":\"cat\",\"actions\":[{\"id\":\"A\",\"title\":\"a\",\"isForeground\":true},{\"id\":\"B\"},{\"id\":\"R\",\"title\":\"r\",\"isTextInput\":true,\"textInputPlaceholder\":\"p\"}]}", out _)!;
            Assert.AreEqual(new[] { "A", "R" }, c.Actions.Select(a => a.Id).ToArray(), "an action without a title is dropped");
            Assert.IsTrue(c.Actions[0].IsForeground);
            Assert.AreEqual("p", c.Actions[1].Placeholder);
            Assert.AreEqual(0, N.ParseCategory("{\"id\":\"cat\",\"actions\":[{\"id\":\"A\",\"title\":\"a\"},1]}", out _)!.Actions.Count, "all objects or nothing");
        }

        // ── D-9: content checks ──

        private static N.Content Content(string id = "mn10", string title = "t", string? body = null) => new() { Id = id, Title = title, Body = body };

        [Test]
        public void IsValidContent_Is1xsRule()
        {
            Assert.IsTrue(N.IsValidContent(Content("a-Z_9")));
            Assert.IsFalse(N.IsValidContent(Content("a/b")));
            Assert.IsTrue(N.IsValidContent(Content("mn10\n")), "1.x's $ matched before a final newline too (Codex C-3)");
            Assert.IsFalse(N.IsValidContent(Content("mn10\n\n")));
            Assert.IsFalse(N.IsValidContent(Content(new string('a', 129))));
            Assert.IsTrue(N.IsValidContent(Content(new string('a', 128))));
            Assert.IsTrue(N.IsValidContent(Content(title: new string('t', 128))));
            Assert.IsFalse(N.IsValidContent(Content(title: new string('t', 129))));
            Assert.IsTrue(N.IsValidContent(Content(body: new string('b', 1024))));
            Assert.IsFalse(N.IsValidContent(Content(body: new string('b', 1025))));
            Assert.IsFalse(N.IsValidContent(Content("a\0b")));
        }

        [Test]
        public void MayBeWithin_LeavesWhatSwiftCountsDifferentlyToTheLibrary()
        {
            string flags = string.Concat(Enumerable.Repeat("\U0001F1EF\U0001F1F5", 65));
            Assert.IsTrue(N.MayBeWithin(flags, 128), "65 flags are 65 Swift characters");
            Assert.IsTrue(N.MayBeWithin(string.Concat(Enumerable.Repeat("e\u0301", 100)), 128));
            Assert.IsTrue(N.MayBeWithin(string.Concat(Enumerable.Repeat("\r\n", 100)), 128));
            Assert.IsFalse(N.MayBeWithin(new string('x', 129), 128));
            Assert.IsFalse(N.MayBeWithin(new string('日', 129), 128));
            Assert.IsTrue(N.MayBeWithin(string.Concat(Enumerable.Repeat("\uFF76\uFF9E", 65)), 128), "halfwidth voiced marks join (R-1)");
            Assert.IsTrue(N.MayBeWithin(string.Concat(Enumerable.Repeat("\u0E01\u0E33", 65)), 128), "Thai SARA AM joins (R-1)");
            Assert.IsTrue(N.MayBeWithin(new string('x', 128) + "\u200D", 128), "a ZWJ joins (R-13)");
        }

        // ── D-5, D-9: triggers ──

        private static N.TriggerSpec Interval(double s, bool repeats = false) => new() { Kind = N.TriggerTimeInterval, Seconds = s, Repeats = repeats };

        [Test]
        public void CheckTrigger_ShowAndSchedule_Keep1xs1102()
        {
            foreach (string op in new[] { M.OperationShow, M.OperationSchedule })
            {
                Assert.AreEqual(1102, N.CheckTrigger(op, Interval(0.5), out _), op);
                Assert.AreEqual(1102, N.CheckTrigger(op, Interval(0), out _), op);
                Assert.AreEqual(1102, N.CheckTrigger(op, Interval(30, true), out _), op);
                Assert.AreEqual(1102, N.CheckTrigger(op, Interval(double.NaN), out _), op);
                Assert.IsNull(N.CheckTrigger(op, Interval(1), out N.Trigger? t), op);
                Assert.AreEqual(N.TriggerTimeInterval, t!.Value.Kind);
                Assert.IsNull(N.CheckTrigger(op, Interval(60, true), out N.Trigger? r), op);
                Assert.AreEqual(1, r!.Value.Repeats);
            }
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationSchedule, new N.TriggerSpec(), out _), "schedule refuses immediate");
            Assert.IsNull(N.CheckTrigger(M.OperationShow, new N.TriggerSpec(), out N.Trigger? none));
            Assert.IsNull(none, "show's immediate is NULL");
        }

        [Test]
        public void CheckTrigger_Update_DeliversUnderASecondAtOnce()
        {
            Assert.IsNull(N.CheckTrigger(M.OperationUpdate, Interval(0.5), out N.Trigger? t));
            Assert.IsNull(t, "immediate (1.x delivered it after 0.5 s; MN-12c)");
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationUpdate, Interval(0), out _));
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationUpdate, Interval(30, true), out _));
            Assert.IsNull(N.CheckTrigger(M.OperationUpdate, Interval(60), out N.Trigger? later));
            Assert.AreEqual(60.0, later!.Value.Seconds);
        }

        [Test]
        public void CheckTrigger_Calendar_NeedsAFieldInRange()
        {
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationSchedule, new N.TriggerSpec { Kind = N.TriggerCalendar }, out _), "no field (MN-15)");
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationSchedule, new N.TriggerSpec { Kind = N.TriggerCalendar, Month = 13 }, out _), "MN-15b");
            Assert.AreEqual(1102, N.CheckTrigger(M.OperationSchedule, new N.TriggerSpec { Kind = N.TriggerCalendar, Hour = 24 }, out _));
            Assert.IsNull(N.CheckTrigger(M.OperationSchedule, new N.TriggerSpec { Kind = N.TriggerCalendar, Month = 12, Day = 24, Hour = 10 }, out N.Trigger? t));
            Assert.AreEqual(N.CalendarMonth | N.CalendarDay | N.CalendarHour, t!.Value.CalendarFields);
            Assert.AreEqual(24, t.Value.Day);
        }

        // ── D-5, D-17: the builder ──

        private sealed class FakeBuilder : N.IContentBuilder
        {
            public readonly List<string> Calls = new();
            public string? FailOn;
            public int Frees;

            private int Step(string name)
            {
                Calls.Add(name);
                return name == FailOn ? N.ErrorInvalidParameter : N.ErrorNone;
            }

            public int Create(string id, string title, out IntPtr content)
            {
                content = new IntPtr(7);
                return Step("create");
            }

            public int SetBody(IntPtr content, string? body) => Step("body");
            public int SetSubtitle(IntPtr content, string? subtitle) => Step("subtitle");
            public int SetCategory(IntPtr content, string? categoryId) => Step("category:" + categoryId);
            public int AddUserInfo(IntPtr content, string key, string value) => Step("userInfo:" + key);
            public int SetBadge(IntPtr content, int badge) => Step("badge:" + badge);
            public void Free(IntPtr content) => Frees++;
        }

        [Test]
        public void Build_AppliesThe1xFixes()
        {
            var builder = new FakeBuilder();
            var content = new N.Content { Id = "a", Title = "t", Body = "b", CategoryIdentifier = "", Badge = -5, UserInfo = new Dictionary<string, string> { ["k"] = "v" } };
            Assert.AreEqual(N.ErrorNone, N.Build(builder, content, out IntPtr handle));
            Assert.AreEqual(new IntPtr(7), handle);
            Assert.AreEqual(new[] { "create", "body", "userInfo:k", "badge:-1" }, builder.Calls.ToArray(), "an empty category is none; a badge below -1 is -1");
            Assert.AreEqual(0, builder.Frees, "the caller frees a built content");
        }

        [Test]
        public void Build_StopsAtTheFirstErrorAndFreesOnce()
        {
            var builder = new FakeBuilder { FailOn = "userInfo:" };
            var content = new N.Content { Id = "a", Title = "t", Subtitle = "s", UserInfo = new Dictionary<string, string> { [""] = "v" }, Badge = 3 };
            Assert.AreEqual(N.ErrorInvalidParameter, N.Build(builder, content, out IntPtr handle));
            Assert.AreEqual(IntPtr.Zero, handle);
            Assert.AreEqual(new[] { "create", "subtitle", "userInfo:" }, builder.Calls.ToArray());
            Assert.AreEqual(1, builder.Frees);

            var nul = new FakeBuilder();
            Assert.AreEqual(N.ErrorInvalidParameter, N.Build(nul, new N.Content { Id = "a", Title = "t", UserInfo = new Dictionary<string, string> { ["k\0x"] = "v" } }, out _));
            Assert.AreEqual(1, nul.Frees, "a key with U+0000 is refused (D-10)");

            var category = new FakeBuilder();
            Assert.AreEqual(N.ErrorInvalidParameter, N.Build(category, new N.Content { Id = "a", Title = "t", CategoryIdentifier = "mncat\0x" }, out _));
            Assert.AreEqual(new[] { "create" }, category.Calls.ToArray(), "a category id with U+0000 is refused (R-2)");
        }

        [Test]
        public void BuildCategory_DropsPlaceholdersAndEmptyIds()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var spec = new N.CategorySpec { Id = "cat" };
                spec.Actions.Add(("ACT", "Act", true, false, "p"));
                spec.Actions.Add(("", "Empty", false, false, null));
                spec.Actions.Add(("REPLY", "Reply", false, true, "type"));
                var category = Marshal.PtrToStructure<N.Category>(N.BuildCategory(spec, allocated));
                Assert.AreEqual(32u, category.StructSize);
                Assert.AreEqual(2UL, category.ActionCount.ToUInt64());
                var first = Marshal.PtrToStructure<N.Action>(category.Actions);
                var second = Marshal.PtrToStructure<N.Action>(category.Actions + 40);
                Assert.AreEqual("ACT", Marshal.PtrToStringUTF8(first.Id));
                Assert.AreEqual(IntPtr.Zero, first.TextInputPlaceholder, "a placeholder without text input is dropped");
                Assert.AreEqual(1, first.IsForeground);
                Assert.AreEqual("type", Marshal.PtrToStringUTF8(second.TextInputPlaceholder));
                Assert.AreEqual(IntPtr.Zero, N.BuildCategory(new N.CategorySpec { Id = "c\0x" }, allocated));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        // ── D-11, D-12, D-14 ──

        [Test]
        public void StatusJson_Uses1xsNames()
        {
            Assert.AreEqual("{\"status\":\"notDetermined\"}", N.StatusJson(0));
            Assert.AreEqual("{\"status\":\"denied\"}", N.StatusJson(1));
            Assert.AreEqual("{\"status\":\"authorized\"}", N.StatusJson(2));
            Assert.AreEqual("{\"status\":\"provisional\"}", N.StatusJson(3));
            Assert.AreEqual("{\"status\":\"unsupported\"}", N.StatusJson(6));
            Assert.AreEqual("{\"status\":\"unsupported\"}", N.StatusJson(9));
        }

        [Test]
        public void ListJson_Is1xsJson()
        {
            var entries = new[]
            {
                new N.ListEntry("mn11", "a/b \"q\"\n", "b", 1764703630999),
                new N.ListEntry("x", "t", null, 0),
            };
            Assert.AreEqual("[{\"identifier\":\"mn11\",\"title\":\"a\\/b \\\"q\\\"\\n\",\"body\":\"b\",\"date\":\"2025-12-02T19:27:10Z\"},{\"identifier\":\"x\",\"title\":\"t\"}]",
                N.ListJson(entries, delivered: true));
            Assert.AreEqual("[{\"identifier\":\"mn11\",\"title\":\"a\\/b \\\"q\\\"\\n\",\"body\":\"b\"},{\"identifier\":\"x\",\"title\":\"t\"}]",
                N.ListJson(entries, delivered: false));
            Assert.AreEqual("[]", N.ListJson(Array.Empty<N.ListEntry>(), true));
        }

        [Test]
        public void IsoDate_RoundsDown()
        {
            Assert.AreEqual("1970-01-01T00:00:01Z", N.IsoDate(1999));
            Assert.AreEqual("1969-12-31T23:59:59Z", N.IsoDate(-1));
        }

        [Test]
        public void EscapeSlashes_Restores1xsForm()
        {
            Assert.AreEqual("{\"k\":\"https:\\/\\/example.com\",\"a\\/b\":\"v\"}", N.EscapeSlashes("{\"k\":\"https://example.com\",\"a/b\":\"v\"}"));
            Assert.IsNull(N.EscapeSlashes(null));
            // The public result type then reads 1.x's string: escapes are kept as they are.
            var result = new MacNotificationActionResult("n", "a", N.EscapeSlashes("{\"k\":\"a/b\"}"));
            Assert.AreEqual("a\\/b", result.UserInfo!["k"]);
        }

        private sealed class FakeList : N.IListSource, IDisposable
        {
            private readonly List<IntPtr> _allocated = new();
            private readonly (string? Id, string? Title, string? Body, long Millis)[] _items;

            public FakeList(params (string? Id, string? Title, string? Body, long Millis)[] items) => _items = items;

            private IntPtr Text(string? value, out UIntPtr size)
            {
                if (value == null)
                {
                    size = UIntPtr.Zero;
                    return IntPtr.Zero;
                }
                byte[] bytes = Encoding.UTF8.GetBytes(value);
                IntPtr p = Marshal.AllocHGlobal(Math.Max(bytes.Length, 1));
                _allocated.Add(p);
                Marshal.Copy(bytes, 0, p, bytes.Length);
                size = (UIntPtr)(ulong)bytes.Length;
                return p;
            }

            public ulong Count() => (ulong)_items.Length;
            public IntPtr IdentifierAt(ulong i, out UIntPtr size) => Text(_items[i].Id, out size);
            public IntPtr TitleAt(ulong i, out UIntPtr size) => Text(_items[i].Title, out size);
            public IntPtr BodyAt(ulong i, out UIntPtr size) => Text(_items[i].Body, out size);
            public long DateMillisAt(ulong i) => _items[i].Millis;

            public void Dispose()
            {
                foreach (IntPtr p in _allocated) Marshal.FreeHGlobal(p);
            }
        }

        [Test]
        public void ReadList_ReadsEachEntry_ANullIdThrows()
        {
            using var list = new FakeList(("a", "t", null, 0), ("b", "日本", "x", 5));
            List<N.ListEntry> entries = N.ReadList(list);
            Assert.AreEqual(2, entries.Count);
            Assert.IsNull(entries[0].Body);
            Assert.AreEqual("日本", entries[1].Title);
            Assert.AreEqual(5, entries[1].Millis);
            using var broken = new FakeList((null, "t", null, 0));
            Assert.Throws<InvalidOperationException>(() => N.ReadList(broken));
        }
    }
}
