#nullable enable

// Editor only: it drives the Manager through its Editor-only seams (review v1, Codex C-4).
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using N = JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi;
using M = JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationManager;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacNotificationManager"/> on native-toolkit 2.0.0's C ABI, in the Editor with fakes in
    /// <see cref="MacNotificationNative"/> (artifact/macos/notification, C ABI design v3, 4). The call numbers the fake
    /// entry sees are what the C ABI would get as user_data; a test completes them through the Manager's internal
    /// <c>Complete*</c> functions, as the player's callback entries do.
    /// </summary>
    public sealed class MacNotificationManagerCApiPlayModeTests
    {
        private sealed class Fake
        {
            public readonly List<string> Entered = new();
            public Func<string, int> EntryResult = _ => N.ErrorNone;
            public Exception? EntryThrows;
            public int Installs;
            public int Listeners;
            public int Frees;
            public List<N.ListEntry> List = new();
            public N.InteractionValues Interaction;
            public Exception? ReadThrows;

            public void Install()
            {
                MacNotificationNative.Enter = (op, _) =>
                {
                    Entered.Add(op);
                    if (EntryThrows != null) throw EntryThrows;
                    return EntryResult(op);
                };
                MacNotificationNative.Install = () =>
                {
                    Installs++;
                    return N.ErrorNone;
                };
                MacNotificationNative.AddInteractionListener = (out IntPtr listener) =>
                {
                    Listeners++;
                    listener = new IntPtr(0x77);
                    return N.ErrorNone;
                };
                MacNotificationNative.ReadList = _ => ReadThrows != null ? throw ReadThrows : List;
                MacNotificationNative.FreeList = _ => Frees++;
                MacNotificationNative.ReadInteraction = _ => ReadThrows != null ? throw ReadThrows : Interaction;
                MacNotificationNative.FreeInteraction = _ => Frees++;
            }
        }

        private Fake _fake = null!;
        private static readonly IntPtr Handle = new IntPtr(0x51);
        private const string Content = "{\"id\":\"mn10\",\"title\":\"NTK MN-10\",\"body\":\"b\"}";

        [SetUp]
        public void SetUp()
        {
            M.ResetForTests();
            M.AvailableOverrideForTests = true;
            _fake = new Fake();
            _fake.Install();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (M manager in UnityEngine.Object.FindObjectsByType<M>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
            M.ResetForTests();
            LogAssert.ignoreFailingMessages = false;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>The numbers handed out so far start at 1 after a reset.</summary>
        private static long Number(int nth) => nth;

        // ── D-2, D-3 ──

        [UnityTest]
        public IEnumerator EachCallGetsItsOwnResult_CallbackThenEvent()
        {
            M manager = M.Instance;
            var order = new List<string>();
            manager.NotificationOperationCompleted += r => order.Add("event:" + r.Operation);
            manager.ShowNotification(Content, null, r => order.Add("call1:" + r.IsSuccess));
            manager.ShowNotification(Content.Replace("mn10", "mn20b"), null, r => order.Add("call2:" + r.IsSuccess));
            Assert.AreEqual(2, M.PendingCallCountForTests);
            M.CompleteDone(Number(1), N.ErrorNone);
            M.CompleteDone(Number(2), N.ErrorAddRequestFailed);

            yield return Frames(2);

            Assert.AreEqual(new[] { "call1:True", "event:" + M.OperationShow, "call2:False", "event:" + M.OperationShow }, order.ToArray(),
                "both calls report (1.x's last-wins slot lost call1: MN-20)");
            Assert.AreEqual(0, M.PendingCallCountForTests);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_ComesOnALaterFrame_AndANativeResultDoesNotOvertakeIt()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var order = new List<string>();
            manager.ShowNotification("not json", null, r => order.Add("show:" + r.ErrorCode));
            manager.HasPermission(v => order.Add("has:" + v));
            Assert.AreEqual(1, MacNextFrameQueue.Count);
            M.CompleteBool(Number(1), N.ErrorNone, 1);   // the native result arrives before the pump's turn
            Assert.AreEqual(2, MacNextFrameQueue.Count, "queued behind the waiting failure");
            Assert.AreEqual(0, order.Count);

            yield return Frames(3);

            Assert.AreEqual(new[] { "show:1301", "has:True" }, order.ToArray());
        }

        [UnityTest]
        public IEnumerator CallingAgainFromTheCallback_GoesToALaterFrame()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var frames = new List<int>();
            void Again(MacNotificationResult _)
            {
                frames.Add(Time.frameCount);
                if (frames.Count < 3) manager.ShowNotification("not json", null, Again);
            }
            manager.ShowNotification("not json", null, Again);

            yield return Frames(12);

            Assert.AreEqual(3, frames.Count);
            Assert.Less(frames[0], frames[1]);
            Assert.Less(frames[1], frames[2]);
        }

        [UnityTest]
        public IEnumerator ACallerAfterDestroy_StillGetsItsResult()
        {
            M manager = M.Instance;
            bool? got = null;
            manager.HasPermission(v => got = v);
            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            M.CompleteBool(Number(1), N.ErrorNone, 1);

            yield return Frames(2);

            Assert.AreEqual(true, got, "1.x's receivers were static (D-2)");
        }

        [UnityTest]
        public IEnumerator FromAWorkerThread_TheResultComesOnTheMainThread()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            int main = Thread.CurrentThread.ManagedThreadId;
            var threads = new List<int>();
            var worker = new Thread(() =>
            {
                manager.ShowNotification("not json", null, _ => threads.Add(Thread.CurrentThread.ManagedThreadId));
                manager.SetBadgeCount(1, _ => threads.Add(Thread.CurrentThread.ManagedThreadId));
            });
            worker.Start();
            worker.Join();
            M.CompleteDone(Number(1), N.ErrorNone);

            yield return Frames(3);

            Assert.AreEqual(new[] { main, main }, threads.ToArray());
        }

        // ── D-4, D-5, D-9 ──

        [UnityTest]
        public IEnumerator Checks_Follow1xsOrder()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var codes = new List<int>();
            void Add(MacNotificationResult r) => codes.Add(r.ErrorCode);
            manager.ShowNotification("{\"id\":\"a/b\",\"title\":\"t\"}", "{\"type\":\"timeInterval\",\"seconds\":0.5}", Add);   // content before trigger
            manager.ShowNotification(Content, "{\"type\":\"timeInterval\",\"seconds\":0.5}", Add);
            manager.ScheduleNotification(Content, null!, Add);
            manager.ScheduleNotification(Content, "", Add);
            manager.ScheduleNotification("{\"id\":\"x\",\"title\":\"" + new string('t', 129) + "\"}", "{\"type\":\"timeInterval\",\"seconds\":60}", Add);

            yield return Frames(3);

            Assert.AreEqual(new[] { 1101, 1102, 1102, 1301, 1101 }, codes.ToArray());
            Assert.AreEqual(0, _fake.Entered.Count, "none reached the C ABI");
        }

        [UnityTest]
        public IEnumerator Update_UsesTheContentsId_AndDeliversUnderASecondAtOnce()
        {
            M manager = M.Instance;
            manager.UpdateNotification("", "{\"id\":\"mn17c\",\"title\":\"t\"}", "{\"type\":\"timeInterval\",\"seconds\":0.5}");
            yield return null;
            Assert.AreEqual(new[] { M.OperationUpdate }, _fake.Entered.ToArray(), "the empty identifier is not used (D-6)");
        }

        /// <summary>A builder that counts its frees and refuses one setter (D-17).</summary>
        private sealed class CountingBuilder : N.IContentBuilder
        {
            public bool RefuseBody;
            public int Creates;
            public int Frees;

            public int Create(string id, string title, out IntPtr content)
            {
                Creates++;
                content = new IntPtr(0x99);
                return N.ErrorNone;
            }

            public int SetBody(IntPtr content, string? body) => RefuseBody ? N.ErrorInvalidParameter : N.ErrorNone;
            public int SetSubtitle(IntPtr content, string? subtitle) => N.ErrorNone;
            public int SetCategory(IntPtr content, string? categoryId) => N.ErrorNone;
            public int AddUserInfo(IntPtr content, string key, string value) => N.ErrorNone;
            public int SetBadge(IntPtr content, int badge) => N.ErrorNone;
            public void Free(IntPtr content) => Frees++;
        }

        [UnityTest]
        public IEnumerator ABuilderRefusal_StopsBeforeTheEntry_Fails1101_AndFreesOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            var builder = new CountingBuilder { RefuseBody = true };
            MacNotificationNative.Builder = builder;
            M manager = M.Instance;
            int? code = null;
            manager.ShowNotification(Content, null, r => code = r.ErrorCode);

            yield return Frames(3);

            Assert.AreEqual(1101, code);
            Assert.AreEqual(0, _fake.Entered.Count, "the C entry is not reached (R-3)");
            Assert.AreEqual(1, builder.Frees);
            Assert.AreEqual(0, M.PendingCallCountForTests);
        }

        [UnityTest]
        public IEnumerator TheContent_IsFreedOnce_WhenAcceptedOrRejected()
        {
            LogAssert.ignoreFailingMessages = true;
            var builder = new CountingBuilder();
            MacNotificationNative.Builder = builder;
            M manager = M.Instance;
            manager.ShowNotification(Content);
            _fake.EntryResult = _ => N.ErrorInvalidParameter;
            manager.ScheduleNotification(Content, "{\"type\":\"timeInterval\",\"seconds\":60}");
            _fake.EntryResult = _ => N.ErrorNone;
            _fake.EntryThrows = new EntryPointNotFoundException("gone");
            manager.UpdateNotification("x", Content);

            yield return Frames(3);

            Assert.AreEqual(3, builder.Creates);
            Assert.AreEqual(3, builder.Frees, "accepted, rejected and thrown: each freed once");
            Assert.AreEqual(1, M.PendingCallCountForTests, "only the accepted call waits");
        }

        [UnityTest]
        public IEnumerator OpenSettingsRejected_AndUpdateWithoutPermission()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var codes = new List<int>();
            _fake.EntryResult = op => op == M.OperationOpenSettings ? N.ErrorSettingsNotOpened : N.ErrorNone;
            manager.OpenSettings(r => codes.Add(r.ErrorCode));
            manager.UpdateNotification("mn4b", Content, "{\"type\":\"timeInterval\",\"seconds\":60}", r => codes.Add(r.ErrorCode));
            M.CompleteDone(Number(2), N.ErrorPermissionDenied);

            yield return Frames(3);

            CollectionAssert.AreEquivalent(new[] { 1205, 1002 }, codes, "D-18 (2) and (4) (R-7)");
        }

        [UnityTest]
        public IEnumerator CallsFromSeveralThreads_GetTheirOwnNumbers()
        {
            M manager = M.Instance;
            var answers = new List<int>();
            var workers = new List<Thread>();
            for (int i = 0; i < 8; i++) workers.Add(new Thread(() => manager.SetBadgeCount(1, r => { lock (answers) answers.Add(r.ErrorCode); })));
            workers.ForEach(t => t.Start());
            workers.ForEach(t => t.Join());
            Assert.AreEqual(8, M.PendingCallCountForTests, "R-4: none lost");
            for (int n = 1; n <= 8; n++) M.CompleteDone(Number(n), N.ErrorNone);

            yield return Frames(2);

            Assert.AreEqual(8, answers.Count);
            Assert.AreEqual(0, M.PendingCallCountForTests);
        }

        [UnityTest]
        public IEnumerator EntryRejectionsAndExceptions_FailOnceOnALaterFrame()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var codes = new List<int>();
            _fake.EntryResult = op => op == M.OperationSetBadgeCount ? N.ErrorInvalidParameter : N.ErrorNone;
            manager.SetBadgeCount(-1, r => codes.Add(r.ErrorCode));
            _fake.EntryThrows = new EntryPointNotFoundException("gone");
            manager.OpenSettings(r => codes.Add(r.ErrorCode));

            yield return Frames(3);

            Assert.AreEqual(new[] { 1204, 1999 }, codes.ToArray());
            Assert.AreEqual(0, M.PendingCallCountForTests);
        }

        [UnityTest]
        public IEnumerator RemoveCategory_CutsAtNulThenChecks()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var codes = new List<int>();
            manager.RemoveCategory("", r => codes.Add(r.ErrorCode));
            manager.RemoveCategory("\0x", r => codes.Add(r.ErrorCode));
            manager.RemoveCategory("cat\0" + new string('x', 70), r => codes.Add(r.IsSuccess ? 0 : r.ErrorCode));

            yield return Frames(3);

            Assert.AreEqual(new[] { 1103, 1103 }, codes.ToArray(), "empty after the cut is 1.x's 1103 (MN-32)");
            Assert.AreEqual(new[] { M.OperationRemoveCategory }, _fake.Entered.ToArray(), "\"cat\" goes on");
        }

        // ── D-7, D-12 ──

        [UnityTest]
        public IEnumerator RequestPermission_DeclinedIs1003()
        {
            M manager = M.Instance;
            var results = new List<MacNotificationResult>();
            manager.RequestPermission(results.Add);
            manager.RequestPermission(results.Add);
            manager.RequestPermission(results.Add);
            M.CompleteBool(Number(1), N.ErrorNone, 1);
            M.CompleteBool(Number(2), N.ErrorNone, 0);
            M.CompleteBool(Number(3), N.ErrorAuthorizationFailed, 0);

            yield return Frames(2);

            Assert.IsTrue(results[0].IsSuccess);
            Assert.AreEqual(1003, results[1].ErrorCode);
            Assert.AreEqual(1003, results[2].ErrorCode);
        }

        [UnityTest]
        public IEnumerator PermissionDenied_Is1002()
        {
            M manager = M.Instance;
            int? code = null;
            manager.ScheduleNotification(Content, "{\"type\":\"timeInterval\",\"seconds\":60}", r => code = r.ErrorCode);
            M.CompleteDone(Number(1), N.ErrorPermissionDenied);
            yield return Frames(2);
            Assert.AreEqual(1002, code);
            Assert.AreEqual(1, _fake.Entered.Count);
        }

        [UnityTest]
        public IEnumerator StatusAndHasPermission()
        {
            M manager = M.Instance;
            var json = new List<string?>();
            var answers = new List<bool>();
            manager.GetAuthorizationStatus(r => json.Add(r.IsSuccess ? r.Json : "fail:" + r.ErrorCode));
            manager.GetAuthorizationStatus(r => json.Add(r.IsSuccess ? r.Json : "fail:" + r.ErrorCode));
            manager.HasPermission(answers.Add);
            manager.HasPermission(answers.Add);
            M.CompleteStatus(Number(1), N.ErrorNone, N.StatusProvisional);
            M.CompleteStatus(Number(2), N.ErrorUnknown, 0);
            M.CompleteBool(Number(3), N.ErrorUnknown, 1);
            M.CompleteBool(Number(4), N.ErrorNone, 1);

            yield return Frames(2);

            Assert.AreEqual(new[] { "{\"status\":\"provisional\"}", "fail:1999" }, json.ToArray());
            Assert.AreEqual(new[] { false, true }, answers.ToArray(), "a failed answer is false");
        }

        [UnityTest]
        public IEnumerator OpenSettings_SuccessAndFailure()
        {
            M manager = M.Instance;
            var results = new List<MacNotificationResult>();
            manager.OpenSettings(results.Add);
            manager.OpenSettings(results.Add);
            M.CompleteDone(Number(1), N.ErrorNone);
            M.CompleteDone(Number(2), N.ErrorSettingsNotOpened);
            yield return Frames(2);
            Assert.IsTrue(results[0].IsSuccess);
            Assert.AreEqual(1205, results[1].ErrorCode);
        }

        // ── D-11, D-13, D-17 ──

        [UnityTest]
        public IEnumerator Lists_Are1xsJson_AndFreedOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            var json = new List<string?>();
            _fake.List = new List<N.ListEntry> { new("mn11", "t", "b", 1000) };
            manager.GetDeliveredNotifications(r => json.Add(r.Json));
            manager.GetScheduledNotifications(r => json.Add(r.IsSuccess ? r.Json : "fail:" + r.ErrorCode));
            M.CompleteList(Number(1), N.ErrorNone, Handle);
            _fake.ReadThrows = new InvalidOperationException("broken");
            M.CompleteList(Number(2), N.ErrorNone, Handle);

            yield return Frames(2);

            Assert.AreEqual(new[] { "[{\"identifier\":\"mn11\",\"title\":\"t\",\"body\":\"b\",\"date\":\"1970-01-01T00:00:01Z\"}]", "fail:1999" }, json.ToArray());
            Assert.AreEqual(2, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator CancelAndRemove_ReportNothing_AndSkipANullIdentifier()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            int events = 0;
            manager.NotificationOperationCompleted += _ => events++;
            manager.CancelNotification("mn21a");
            manager.CancelAllNotifications();
            manager.RemoveDeliveredNotification(null!);
            manager.RemoveAllDeliveredNotifications();
            M.CompleteDone(Number(1), N.ErrorNone);
            M.CompleteDone(Number(2), N.ErrorUnknown);
            M.CompleteDone(Number(3), N.ErrorNone);

            yield return Frames(3);

            Assert.AreEqual(new[] { M.OperationCancelScheduled, M.OperationCancelAllScheduled, M.OperationRemoveAllDelivered }, _fake.Entered.ToArray(),
                "CancelNotification and CancelAllNotifications cancel scheduled ones, as in 1.x (MN-21)");
            Assert.AreEqual(0, events);
        }

        // ── D-14, D-15 ──

        [UnityTest]
        public IEnumerator Interactions_ActionOrText_WithSlashesAs1x()
        {
            M manager = M.Instance;
            var got = new List<string>();
            manager.NotificationActionReceived += r => got.Add($"action {r.NotificationId} {r.ActionId} {r.UserInfo?["k"]}");
            manager.NotificationTextInputActionReceived += r => got.Add($"text {r.ActionId} [{r.UserText}]");
            _fake.Interaction = new N.InteractionValues("mn10", "com.apple.UNNotificationDefaultActionIdentifier", null, "{\"k\":\"a/b\"}");
            M.DeliverInteraction(Handle);
            _fake.Interaction = new N.InteractionValues("mn31", "REPLY", "", "{}");
            M.DeliverInteraction(Handle);

            yield return Frames(2);

            Assert.AreEqual(new[] { "action mn10 com.apple.UNNotificationDefaultActionIdentifier a\\/b", "text REPLY []" }, got.ToArray());
            Assert.AreEqual(2, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator Interactions_WithoutAManagerOrUnreadable_AreDroppedAndFreed()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            int events = 0;
            manager.NotificationActionReceived += _ => events++;
            _fake.ReadThrows = new InvalidOperationException("no id");
            M.DeliverInteraction(Handle);
            _fake.ReadThrows = null;
            _fake.Interaction = new N.InteractionValues("mn10", "a", null, null);
            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            M.DeliverInteraction(Handle);

            yield return Frames(2);

            Assert.AreEqual(0, events);
            Assert.AreEqual(2, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator TheListener_IsRegisteredOnce_AndInitializeInstallsOnTheMainThreadOnly()
        {
            LogAssert.ignoreFailingMessages = true;
            M manager = M.Instance;
            Assert.AreEqual(1, _fake.Listeners, "Awake registers");
            Assert.AreEqual(0, _fake.Installs, "Awake does not install (D-15)");
            manager.Initialize();
            var workers = new List<Thread>();
            for (int i = 0; i < 4; i++) workers.Add(new Thread(manager.Initialize));
            workers.ForEach(t => t.Start());
            workers.ForEach(t => t.Join());
            yield return null;
            Assert.AreEqual(1, _fake.Installs, "only the main thread's Initialize installs");
            Assert.AreEqual(1, _fake.Listeners, "one listener for the process");
            Assert.IsTrue(M.HasListenerForTests);
        }

        // ── D-16 ──

        [UnityTest]
        public IEnumerator Unavailable_KeepsThe3SResults()
        {
            M.AvailableOverrideForTests = false;
            M manager = M.Instance;
            var codes = new List<int>();
            bool? has = null;
            manager.ShowNotification(Content, null, r => codes.Add(r.ErrorCode));
            manager.GetScheduledNotifications(r => codes.Add(r.ErrorCode));
            manager.HasPermission(v => has = v);
            manager.CancelAllNotifications();

            yield return Frames(3);

            Assert.AreEqual(new[] { M.UnavailableCode, M.UnavailableCode }, codes.ToArray());
            Assert.AreEqual(false, has);
            Assert.AreEqual(0, _fake.Entered.Count);
        }
    }
}
#endif
