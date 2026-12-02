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

using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// PlayMode integration tests for <c>MacClipboardManager</c> on native-toolkit 2.0.0's C ABI
    /// (artifact/macos/clipboard, C ABI design v5).
    /// <para>
    /// These need a running player loop because <c>UnityMainThreadDispatcher</c> and
    /// <c>MacClipboardLaterPump</c> only run from <c>Update</c>.
    /// </para>
    /// <para>
    /// Tests that must reach the guard chain past the platform check enable
    /// <c>BridgeAvailableOverrideForTests</c>. <c>MacClipboardNative</c> holds fakes here (D-10): the C entry
    /// accepts without calling unless a test makes it reject, and a test completes the call through the same
    /// internal <c>Complete*</c> functions the player's callback entries call, with handles the fakes read and
    /// count. Everything under test is therefore the production state machine, not a stand-in model.
    /// </para>
    /// </summary>
    public sealed class MacClipboardManagerIntegrationTests
    {
        private const int None = MacClipboardCApi.ErrorNone;
        private static readonly IntPtr Handle = new IntPtr(0x51);

        /// <summary>The fakes in <c>MacClipboardNative</c> and what they saw.</summary>
        private sealed class Fake
        {
            public readonly List<string> Entered = new();
            public Func<string, int> EntryResult = _ => None;
            public int AddError = None;
            public bool AddReturnsHandleOnError;
            public readonly List<(IntPtr Listener, long Generation)> Added = new();
            public readonly List<IntPtr> Removed = new();
            public Exception? RemoveThrows;
            public readonly List<long> Checks = new();
            public int CheckError = None;
            public Exception? CheckThrows;
            public int Frees;
            public MacClipboardReadContents? Contents;
            public MacClipboardNative.SnapshotValues Snapshot;
            public byte[] Bytes = Array.Empty<byte>();
            public string Text = "";
            public MacClipboardChangeEvent? Change;
            public Exception? ReadThrows;
            private long _next = 0x1000;

            public void Install()
            {
                MacClipboardNative.Enter = (op, _) =>
                {
                    Entered.Add(op);
                    return EntryResult(op);
                };
                MacClipboardNative.AddListener = (MacPasteboardScope? _, double _, IntPtr userData, out IntPtr listener) =>
                {
                    listener = AddError == None || AddReturnsHandleOnError ? new IntPtr(++_next) : IntPtr.Zero;
                    if (listener != IntPtr.Zero) Added.Add((listener, userData.ToInt64()));
                    return AddError;
                };
                MacClipboardNative.RemoveListener = listener =>
                {
                    Removed.Add(listener);
                    if (RemoveThrows != null) throw RemoveThrows;
                };
                MacClipboardNative.CheckForegroundChange = (_, userData) =>
                {
                    if (CheckThrows != null) throw CheckThrows;
                    Checks.Add(userData.ToInt64());
                    return CheckError;
                };
                MacClipboardNative.ReadReadResult = _ => ReadThrows != null ? throw ReadThrows : Contents!;
                MacClipboardNative.ReadSnapshot = _ => ReadThrows != null ? throw ReadThrows : Snapshot;
                MacClipboardNative.ReadBytes = _ => ReadThrows != null ? throw ReadThrows : Bytes;
                MacClipboardNative.ReadString = _ => ReadThrows != null ? throw ReadThrows : Text;
                MacClipboardNative.ReadChange = _ => ReadThrows != null ? throw ReadThrows : Change!;
                MacClipboardNative.FreeReadResult = _ => Frees++;
                MacClipboardNative.FreeSnapshot = _ => Frees++;
                MacClipboardNative.FreeBytes = _ => Frees++;
                MacClipboardNative.FreeString = _ => Frees++;
                MacClipboardNative.FreeChange = _ => Frees++;
            }
        }

        private Fake _fake = null!;

        [SetUp]
        public void SetUp()
        {
            _fake = new Fake();
            _fake.Install();
        }

        [TearDown]
        public void TearDown()
        {
            // Destroy first, then reset: ResetForTests clears the captured main-thread id and
            // dispatcher, which only Awake re-establishes. It also puts the native table back.
            DestroyManagerIfPresent();
            MacClipboardManager.ResetForTests();
            LogAssert.ignoreFailingMessages = false;
        }

        private static void DestroyManagerIfPresent()
        {
            foreach (MacClipboardManager manager in
                     UnityEngine.Object.FindObjectsByType<MacClipboardManager>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        /// <summary>Creates the Manager and makes the guard chain run past the platform check.</summary>
        private static MacClipboardManager BridgedManager()
        {
            MacClipboardManager manager = MacClipboardManager.Instance;
            MacClipboardManager.BridgeAvailableOverrideForTests = true;
            return manager;
        }

        /// <summary>A result on the later path is handed over on the next frame, then the dispatcher runs it (D-5).</summary>
        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static MacClipboardContent OneByte() =>
            MacClipboardContent.Single(MacClipboardContentItem.Data("public.data", new byte[] { 0x61 }));

        private static MacPasteboardOwnership GeneralOwnership() =>
            new(MacPasteboardScope.General, 12);

        private static readonly MacClipboardDetectionPattern[] OnePattern =
            { MacClipboardDetectionPattern.Links };

        private static MacClipboardReadContents HiContents() =>
            new(3, new[] { new MacClipboardItem(new Dictionary<string, byte[]> { ["public.utf8-plain-text"] = new byte[] { 0x68, 0x69 } }) });

        private void CompleteReadOk()
        {
            _fake.Contents = HiContents();
            MacClipboardManager.CompleteRead(None, Handle);
        }

        /// <summary>Starts an observation and completes its done and the restart's own check (D-8).</summary>
        private long StartObserved(MacClipboardManager manager, Action<MacClipboardChangeEvent>? onChanged)
        {
            manager.StartObserving(null, 0.5, onChanged);
            long generation = MacClipboardManager.PendingGenerationForTests;
            MacClipboardManager.CompleteListenerDone(generation, None);
            MacClipboardManager.CompleteInternalCheck(generation, None);
            return generation;
        }

        private void DeliverChange(long generation, long changeCount = 5)
        {
            _fake.Change = new MacClipboardChangeEvent(MacPasteboardScope.General, changeCount);
            MacClipboardManager.DeliverChange(generation, Handle);
        }

        /// <summary>
        /// Starts every operation the Manager exposes, recording each error code through the
        /// per-call callback. Used by the rejection tests so a newly added operation that forgets
        /// to report a result shows up as a count mismatch.
        /// </summary>
        private static void InvokeEveryOperation(MacClipboardManager manager, List<int> codes)
        {
            InvokeEverySingleShotOperation(manager, codes);
            manager.StartObserving(null, MacClipboardLimits.DefaultObservationInterval, null,
                r => codes.Add(r.Error!.Value.Code));
            manager.StopObserving(r => codes.Add(r.Error!.Value.Code));
        }

        private static void InvokeEverySingleShotOperation(MacClipboardManager manager, List<int> codes)
        {
            manager.Copy(OneByte(), null, null, r => codes.Add(r.Error!.Value.Code));
            manager.Append(OneByte(), GeneralOwnership(), r => codes.Add(r.Error!.Value.Code));
            manager.Read(null, r => codes.Add(r.Error!.Value.Code));
            manager.ReadData("public.data", null, r => codes.Add(r.Error!.Value.Code));
            manager.Clear(null, r => codes.Add(r.Error!.Value.Code));
            manager.Snapshot(null, null, r => codes.Add(r.Error!.Value.Code));
            manager.CreatePasteboard(
                MacPasteboardCreationRequest.Unique, r => codes.Add(r.Error!.Value.Code));
            manager.RemovePasteboard(
                MacPasteboardScope.Named("board"), r => codes.Add(r.Error!.Value.Code));
            manager.DetectPatterns(OnePattern, null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectValues(OnePattern, null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectMetadata(null, r => codes.Add(r.Error!.Value.Code));
            manager.GetAccessBehavior(null, r => codes.Add(r.Error!.Value.Code));
            manager.CheckForegroundChange(null, r => codes.Add(r.Error!.Value.Code));
        }

        private const int OperationCount = 15;
        private const int SingleShotOperationCount = 13;

        // ── guard chain stage 4: no bridge in the Editor ────────────────────────

        [UnityTest]
        public IEnumerator EveryOperation_InEditor_FailsWithBridgeUnavailable()
        {
            MacClipboardManager manager = MacClipboardManager.Instance;

            var codes = new List<int>();
            InvokeEveryOperation(manager, codes);

            yield return null;

            Assert.AreEqual(OperationCount, codes.Count, "every operation reports a result");
            foreach (int code in codes)
            {
                Assert.AreEqual(MacClipboardErrorCodes.BridgeUnavailable, code);
            }
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
            Assert.AreEqual(0, _fake.Entered.Count, "nothing reached the C ABI");
        }

        [UnityTest]
        public IEnumerator BridgeUnavailable_MessageNamesTheMacOsStandalonePlayer()
        {
            MacClipboardManager manager = MacClipboardManager.Instance;

            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);

            yield return null;

            StringAssert.Contains("macOS Standalone player", result!.Value.Error!.Value.Message);
        }

        // ── guard chain stage 1: off the main thread ────────────────────────────

        [UnityTest]
        public IEnumerator OffThreadCall_OnACachedInstance_IsRejected()
        {
            LogAssert.ignoreFailingMessages = true;

            // The reference is taken on the main thread: the Instance getter itself is main-thread
            // only and cannot be guarded, so only instance methods are covered.
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadResult? result = null;
            var worker = new Thread(() => manager.Read(null, r => result = r));
            worker.Start();
            worker.Join();

            yield return null;

            Assert.IsNotNull(result, "the rejection is still delivered on the main thread");
            Assert.AreEqual(MacClipboardErrorCodes.MainThreadRequired, result!.Value.Error!.Value.Code);
            StringAssert.Contains("main thread", result.Value.Error.Value.Message);
        }

        [UnityTest]
        public IEnumerator OffThreadCall_DoesNotPolluteTheInFlightState()
        {
            LogAssert.ignoreFailingMessages = true;

            MacClipboardManager manager = BridgedManager();

            var worker = new Thread(() => manager.Read());
            worker.Start();
            worker.Join();

            yield return null;

            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Read));

            // If the rejected off-thread call had taken the marker, this would report busy.
            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);
            CompleteReadOk();

            yield return null;

            Assert.IsTrue(result!.Value.IsSuccess);
        }

        // ── guard chain stage 3: arguments ──────────────────────────────────────

        [UnityTest]
        public IEnumerator NullContent_FailsWithInvalidRequest()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardOwnershipResult? result = null;
            manager.Copy(null!, null, null, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.InvalidRequest, result!.Value.Error!.Value.Code);
            StringAssert.Contains("content must not be null", result.Value.Error.Value.Message);
            Assert.AreEqual(MacClipboardOperations.Copy, result.Value.Operation);
        }

        [UnityTest]
        public IEnumerator NullOwnership_FailsWithInvalidRequest()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardOwnershipResult? result = null;
            manager.Append(OneByte(), null!, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.InvalidRequest, result!.Value.Error!.Value.Code);
            StringAssert.Contains("ownership must not be null", result.Value.Error.Value.Message);
            Assert.AreEqual(MacClipboardOperations.Append, result.Value.Operation);
        }

        [UnityTest]
        public IEnumerator OversizedContent_FailsWithRequestTooLarge()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            // The real limit is 32 MiB; allocating it would make this test needlessly heavy.
            MacClipboardManager.MaxRequestBytesOverrideForTests = 4;

            MacClipboardOwnershipResult? result = null;
            manager.Copy(
                MacClipboardContent.Single(
                    MacClipboardContentItem.Data("public.data", new byte[] { 1, 2, 3, 4, 5 })),
                null, null, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.RequestTooLarge, result!.Value.Error!.Value.Code);
            StringAssert.Contains("4 byte request limit", result.Value.Error.Value.Message);
        }

        [UnityTest]
        public IEnumerator ContentExactlyAtTheLimit_IsAccepted()
        {
            MacClipboardManager manager = BridgedManager();
            MacClipboardManager.MaxRequestBytesOverrideForTests = 4;

            manager.Copy(
                MacClipboardContent.Single(
                    MacClipboardContentItem.Data("public.data", new byte[] { 1, 2, 3, 4 })));

            yield return null;

            Assert.IsTrue(
                MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy),
                "the limit is a maximum, not an exclusive bound");
            Assert.AreEqual(new[] { MacClipboardOperations.Copy }, _fake.Entered.ToArray());
        }

        [UnityTest]
        public IEnumerator SizeLimit_IsSummedAcrossItemsAndRepresentations()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            MacClipboardManager.MaxRequestBytesOverrideForTests = 4;

            // Neither item exceeds the limit on its own; together they do.
            MacClipboardOwnershipResult? result = null;
            manager.Copy(
                MacClipboardContent.Multiple(new[]
                {
                    MacClipboardContentItem.Data("a.b", new byte[] { 1, 2, 3 }),
                    MacClipboardContentItem.Data("c.d", new byte[] { 4, 5, 6 }),
                }),
                null, null, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.RequestTooLarge, result!.Value.Error!.Value.Code);
        }

        // ── guard chain stage 5: checks before the marker (D-4 (b), (d)) ────────

        [UnityTest]
        public IEnumerator NullRepresentation_FailsWithBridgeUnavailableAndTakesNoMarker()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            // A null representation passes the size check as zero bytes by design; 1.x's builder then threw
            // before the marker, which reported 9002 (D-4 (b)).
            var representations = new Dictionary<string, byte[]> { ["public.data"] = null! };
            MacClipboardOwnershipResult? result = null;
            manager.Copy(
                MacClipboardContent.Single(MacClipboardContentItem.FromRepresentations(representations)),
                null, null, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.BridgeUnavailable, result!.Value.Error!.Value.Code);
            StringAssert.Contains("could not be started", result.Value.Error.Value.Message);
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy));
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
            Assert.AreEqual(0, _fake.Entered.Count);
        }

        [UnityTest]
        public IEnumerator NullItemAndNullFilterType_FailWithBridgeUnavailable()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Append(MacClipboardContent.Multiple(new MacClipboardContentItem[] { null! }), GeneralOwnership(),
                r => codes.Add(r.Error!.Value.Code));
            manager.Snapshot(new string[] { "public.html", null! }, null, r => codes.Add(r.Error!.Value.Code));

            yield return null;

            Assert.AreEqual(new[] { MacClipboardErrorCodes.BridgeUnavailable, MacClipboardErrorCodes.BridgeUnavailable }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator NulInAPasteboardName_Fails1505AtOnceWithoutAMarker()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Read(MacPasteboardScope.Named("ntk\0x"), r => codes.Add(r.Error!.Value.Code));
            manager.CreatePasteboard(MacPasteboardCreationRequest.Named("ntk\0x"), r => codes.Add(r.Error!.Value.Code));
            manager.StartObserving(MacPasteboardScope.Unique("ntk\0x"), 0.5, null, r => codes.Add(r.Error!.Value.Code));

            yield return null;

            Assert.AreEqual(new[] { 1505, 1505, 1505 }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
            Assert.AreEqual(0, _fake.Entered.Count + _fake.Added.Count);
        }

        [UnityTest]
        public IEnumerator UndefinedPattern_Fails9005AtOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            var patterns = new[] { MacClipboardDetectionPattern.Links, (MacClipboardDetectionPattern)99 };
            manager.DetectPatterns(patterns, null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectValues(patterns, null, r => codes.Add(r.Error!.Value.Code));

            yield return null;

            Assert.AreEqual(new[] { MacClipboardErrorCodes.InvalidRequest, MacClipboardErrorCodes.InvalidRequest }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        // ── guard chain stage 6: single flight ──────────────────────────────────

        [UnityTest]
        public IEnumerator SecondCall_WhileOnePending_IsRejectedAsBusy()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadResult? first = null;
            MacClipboardReadResult? second = null;
            manager.Read(null, r => first = r);
            manager.Read(null, r => second = r);

            yield return null;

            Assert.IsNull(first, "the first call is still awaiting its native result");
            Assert.AreEqual(MacClipboardErrorCodes.Busy, second!.Value.Error!.Value.Code);
            StringAssert.Contains("already in progress", second.Value.Error.Value.Message);

            CompleteReadOk();
            yield return null;

            Assert.IsTrue(first!.Value.IsSuccess, "the rejection left the pending call untouched");
        }

        [UnityTest]
        public IEnumerator BusyRejection_DoesNotStealThePendingCallback()
        {
            MacClipboardManager manager = BridgedManager();

            int firstCallbackCount = 0;
            manager.Read(null, _ => firstCallbackCount++);
            manager.Read(null, _ => { });
            manager.Read(null, _ => { });

            yield return null;

            Assert.AreEqual(0, firstCallbackCount);

            CompleteReadOk();
            yield return null;

            Assert.AreEqual(1, firstCallbackCount, "exactly the pending call's callback is invoked");
        }

        [UnityTest]
        public IEnumerator DifferentOperations_RunConcurrently()
        {
            MacClipboardManager manager = BridgedManager();

            manager.Read();
            manager.ReadData("public.data");
            manager.Clear();

            yield return null;

            Assert.AreEqual(3, MacClipboardManager.InFlightCountForTests);
        }

        // ── rejections own nothing ──────────────────────────────────────────────

        [UnityTest]
        public IEnumerator RejectedCalls_NeverTouchPendingOrInFlightState()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            int pendingCallbackCount = 0;
            manager.Read(null, _ => pendingCallbackCount++);

            // An argument rejection and an off-thread rejection, neither of which owns anything.
            manager.Copy(null!, null, null, _ => { });
            var worker = new Thread(() => manager.Read());
            worker.Start();
            worker.Join();

            yield return null;

            Assert.AreEqual(0, pendingCallbackCount);
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Read));
            Assert.IsFalse(
                MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy),
                "an argument rejection must not leave a marker behind");

            CompleteReadOk();
            yield return null;

            Assert.AreEqual(1, pendingCallbackCount);
        }

        // ── dispatch contract ───────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator CommonEventFiresBeforeThePerCallCallback()
        {
            MacClipboardManager manager = BridgedManager();

            var order = new List<string>();
            void OnCommon(MacClipboardReadResult _) => order.Add("common");
            manager.ReadCompleted += OnCommon;

            manager.Read(null, _ => order.Add("perCall"));
            CompleteReadOk();

            yield return null;

            manager.ReadCompleted -= OnCommon;
            Assert.AreEqual(new[] { "common", "perCall" }, order.ToArray());
        }

        [UnityTest]
        public IEnumerator OperationWithoutAPerCallCallback_StillFiresTheCommonEvent()
        {
            MacClipboardManager manager = BridgedManager();

            int commonCount = 0;
            void OnCommon(MacClipboardChangeCountResult _) => commonCount++;
            manager.ClearCompleted += OnCommon;

            manager.Clear();
            MacClipboardManager.CompleteClear(None, 9);

            yield return null;

            manager.ClearCompleted -= OnCommon;
            Assert.AreEqual(1, commonCount);
        }

        [UnityTest]
        public IEnumerator ResultsAreNotDeliveredSynchronously()
        {
            MacClipboardManager manager = BridgedManager();

            bool delivered = false;
            manager.Clear(null, _ => delivered = true);
            MacClipboardManager.CompleteClear(None, 9);

            Assert.IsFalse(delivered, "the result goes through the dispatcher, not the caller's frame");

            yield return null;

            Assert.IsTrue(delivered);
        }

        [UnityTest]
        public IEnumerator CallbackMayRestartTheSameOperation()
        {
            // The completion releases the in-flight marker, so a subscriber can start the same
            // operation again from inside its own callback.
            MacClipboardManager manager = BridgedManager();

            bool restartAccepted = false;
            manager.Read(null, _ =>
            {
                manager.Read(null, r => restartAccepted = r.IsSuccess);
                CompleteReadOk();
            });
            CompleteReadOk();

            yield return null;
            yield return null;

            Assert.IsTrue(restartAccepted, "the restart must not be rejected as busy");
        }

        // ── copy and append share a result type but not a slot ──────────────────

        [UnityTest]
        public IEnumerator CopyCompletion_InvokesOnlyTheCopyCallback()
        {
            MacClipboardManager manager = BridgedManager();

            int copyCount = 0;
            int appendCount = 0;
            manager.Copy(OneByte(), null, null, _ => copyCount++);
            manager.Append(OneByte(), GeneralOwnership(), _ => appendCount++);

            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Copy, None, 12);

            yield return null;

            Assert.AreEqual(1, copyCount);
            Assert.AreEqual(0, appendCount, "append's callback belongs to a different slot");
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy));
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Append));
        }

        [UnityTest]
        public IEnumerator AppendCompletion_InvokesOnlyTheAppendCallback()
        {
            MacClipboardManager manager = BridgedManager();

            int copyCount = 0;
            int appendCount = 0;
            manager.Copy(OneByte(), null, null, _ => copyCount++);
            manager.Append(OneByte(), GeneralOwnership(), _ => appendCount++);

            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Append, None, 12);

            yield return null;

            Assert.AreEqual(0, copyCount);
            Assert.AreEqual(1, appendCount);
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy));
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Append));
        }

        [UnityTest]
        public IEnumerator OwnershipResult_CarriesTheOperationAndTheScopeOfTheCall()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardOwnershipResult? copied = null;
            MacClipboardOwnershipResult? appended = null;
            manager.Copy(OneByte(), MacPasteboardScope.Named("board"), null, r => copied = r);
            manager.Append(OneByte(), GeneralOwnership(), r => appended = r);
            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Copy, None, 40);
            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Append, None, 12);

            yield return null;

            Assert.AreEqual(MacClipboardOperations.Copy, copied!.Value.Operation);
            Assert.AreEqual(MacPasteboardScopeKind.Named, copied.Value.Ownership!.Scope.Kind);
            Assert.AreEqual("board", copied.Value.Ownership.Scope.Name);
            Assert.AreEqual(40, copied.Value.Ownership.ChangeCount);
            Assert.AreEqual(MacClipboardOperations.Append, appended!.Value.Operation);
            Assert.AreEqual(MacPasteboardScopeKind.General, appended.Value.Ownership!.Scope.Kind);
            Assert.AreEqual(12, appended.Value.Ownership.ChangeCount);
        }

        // ── completions (D-3, D-7, D-9) ─────────────────────────────────────────

        [UnityTest]
        public IEnumerator CompletionErrors_AreReportedWith1xCodes()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Copy(OneByte(), null, null, r => codes.Add(r.Error!.Value.Code));
            manager.Append(OneByte(), GeneralOwnership(), r => codes.Add(r.Error!.Value.Code));
            manager.RemovePasteboard(MacPasteboardScope.General, r => codes.Add(r.Error!.Value.Code));
            manager.DetectMetadata(null, r => codes.Add(r.Error!.Value.Code));
            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Copy, MacClipboardCApi.ErrorWriteRejected, -1);
            MacClipboardManager.CompleteOwnership(MacClipboardOperations.Append, MacClipboardCApi.ErrorOwnershipLost, -1);
            MacClipboardManager.CompleteRemovePasteboard(MacClipboardCApi.ErrorCannotRemoveGeneral);
            MacClipboardManager.CompleteDetectMetadata(MacClipboardCApi.ErrorReadNotAllowed, 0, IntPtr.Zero);

            yield return null;

            Assert.AreEqual(new[] { 1509, 1511, 1508, 1514 }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
        }

        [UnityTest]
        public IEnumerator Read_DeliversTheRepresentationsAndFreesTheResultOnce()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);
            CompleteReadOk();

            yield return null;

            Assert.AreEqual(3, result!.Value.Contents!.ChangeCount);
            Assert.AreEqual(1, result.Value.Contents.Items.Count);
            Assert.AreEqual(
                new byte[] { 0x68, 0x69 },
                result.Value.Contents.Items[0].Representations["public.utf8-plain-text"]);
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator Read_AThrowingRead_Fails1599_FreesAndReleasesTheMarker()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);
            _fake.ReadThrows = new InvalidOperationException("broken");
            MacClipboardManager.CompleteRead(None, Handle);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.Unknown, result!.Value.Error!.Value.Code);
            Assert.AreEqual(1, _fake.Frees, "freed although the read threw");
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Read));
        }

        [UnityTest]
        public IEnumerator Read_OverTheLimit_Fails9006()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);
            _fake.ReadThrows = new MacClipboardTooLargeException(33UL * 1024 * 1024);
            MacClipboardManager.CompleteRead(None, Handle);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.ResponseParseFailed, result!.Value.Error!.Value.Code);
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator RequiredHandles_NullWithNone_Fail1599()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Read(null, r => codes.Add(r.Error!.Value.Code));
            manager.Snapshot(null, null, r => codes.Add(r.Error!.Value.Code));
            manager.CreatePasteboard(MacPasteboardCreationRequest.Unique, r => codes.Add(r.Error!.Value.Code));
            manager.DetectValues(OnePattern, null, r => codes.Add(r.Error!.Value.Code));
            MacClipboardManager.CompleteRead(None, IntPtr.Zero);
            MacClipboardManager.CompleteSnapshot(None, IntPtr.Zero);
            MacClipboardManager.CompleteCreatePasteboard(None, MacClipboardCApi.ScopeUnique, IntPtr.Zero);
            MacClipboardManager.CompleteDetectValues(None, IntPtr.Zero);

            yield return null;

            Assert.AreEqual(new[] { 1599, 1599, 1599, 1599 }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator ReadData_NullIsNoData_ZeroBytesIsAnEmptyArray()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadDataResult? missing = null;
            manager.ReadData("public.png", null, r => missing = r);
            MacClipboardManager.CompleteReadData(None, IntPtr.Zero);
            yield return null;

            MacClipboardReadDataResult? empty = null;
            manager.ReadData("com.example.empty", null, r => empty = r);
            _fake.Bytes = Array.Empty<byte>();
            MacClipboardManager.CompleteReadData(None, Handle);
            yield return null;

            Assert.IsTrue(missing!.Value.IsSuccess, "a missing type is not an error");
            Assert.IsNull(missing.Value.Data);
            Assert.IsTrue(empty!.Value.IsSuccess);
            Assert.IsNotNull(empty.Value.Data);
            Assert.AreEqual(0, empty.Value.Data!.Length);
            Assert.AreEqual(1, _fake.Frees, "only the handle that was there is freed");
        }

        [UnityTest]
        public IEnumerator ReadData_WithData_DeliversTheBytes()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardReadDataResult? result = null;
            manager.ReadData("public.data", null, r => result = r);
            _fake.Bytes = new byte[] { 0x68, 0x69 };
            MacClipboardManager.CompleteReadData(None, Handle);

            yield return null;

            Assert.AreEqual(new byte[] { 0x68, 0x69 }, result!.Value.Data);
        }

        [UnityTest]
        public IEnumerator Clear_DeliversTheNewChangeCount()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardChangeCountResult? result = null;
            manager.Clear(null, r => result = r);
            MacClipboardManager.CompleteClear(None, 9);

            yield return null;

            Assert.AreEqual(9, result!.Value.ChangeCount);
        }

        // ── stage 3a: the remaining single-shot operations ──────────────────────

        [UnityTest]
        public IEnumerator EveryOperation_UsesItsOwnSingleFlightKey()
        {
            // A shared key would make two unrelated operations reject each other as busy.
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            InvokeEverySingleShotOperation(manager, codes);

            yield return null;

            Assert.AreEqual(0, codes.Count, "none of them completed");
            Assert.AreEqual(SingleShotOperationCount, MacClipboardManager.InFlightCountForTests);
            Assert.AreEqual(SingleShotOperationCount, _fake.Entered.Count, "each one reached the C ABI");
        }

        [UnityTest]
        public IEnumerator NullRequest_FailsWithInvalidRequest()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacPasteboardScopeResult? result = null;
            manager.CreatePasteboard(null!, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.InvalidRequest, result!.Value.Error!.Value.Code);
            StringAssert.Contains("request must not be null", result.Value.Error.Value.Message);
        }

        [UnityTest]
        public IEnumerator NullScope_OnRemovePasteboard_FailsWithInvalidRequest()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardOperationResult? result = null;
            manager.RemovePasteboard(null!, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.InvalidRequest, result!.Value.Error!.Value.Code);
            StringAssert.Contains("scope must not be null", result.Value.Error.Value.Message);
            Assert.AreEqual(MacClipboardOperations.RemovePasteboard, result.Value.Operation);
        }

        [UnityTest]
        public IEnumerator NullPatterns_FailWithInvalidRequest()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.DetectPatterns(null!, null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectValues(null!, null, r => codes.Add(r.Error!.Value.Code));

            yield return null;

            Assert.AreEqual(new[] { MacClipboardErrorCodes.InvalidRequest, MacClipboardErrorCodes.InvalidRequest },
                codes.ToArray());
        }

        [UnityTest]
        public IEnumerator RemovePasteboard_Completion_FiresTheSharedOperationEvent()
        {
            MacClipboardManager manager = BridgedManager();

            var fromEvent = new List<MacClipboardOperationResult>();
            void OnCommon(MacClipboardOperationResult r) => fromEvent.Add(r);
            manager.ClipboardOperationCompleted += OnCommon;

            MacClipboardOperationResult? perCall = null;
            manager.RemovePasteboard(MacPasteboardScope.Named("board"), r => perCall = r);
            MacClipboardManager.CompleteRemovePasteboard(None);

            yield return null;

            manager.ClipboardOperationCompleted -= OnCommon;
            Assert.AreEqual(1, fromEvent.Count);
            Assert.AreEqual(MacClipboardOperations.RemovePasteboard, fromEvent[0].Operation);
            Assert.IsTrue(perCall!.Value.IsSuccess);
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.RemovePasteboard));
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
        }

        [UnityTest]
        public IEnumerator Snapshot_WithAFilter_DeliversTheNativeMatches()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardSnapshotResult? result = null;
            manager.Snapshot(new[] { "public.html" }, null, r => result = r);
            _fake.Snapshot = new MacClipboardNative.SnapshotValues(
                2, new IReadOnlyList<string>[] { new[] { "a.b", "c.d" }, new[] { "e.f" } }, new[] { 1 });
            MacClipboardManager.CompleteSnapshot(None, Handle);

            yield return null;

            Assert.AreEqual(2L, result!.Value.Snapshot!.ChangeCount);
            Assert.AreEqual(2, result.Value.Snapshot.ItemTypes.Count);
            Assert.AreEqual(new[] { 1 }, result.Value.Snapshot.MatchingItemIndexes);
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator Snapshot_WithoutAFilter_MatchesEveryItem()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardSnapshotResult? result = null;
            manager.Snapshot(null, null, r => result = r);
            _fake.Snapshot = new MacClipboardNative.SnapshotValues(
                2, new IReadOnlyList<string>[] { new[] { "a.b" }, new[] { "e.f" } }, Array.Empty<int>());
            MacClipboardManager.CompleteSnapshot(None, Handle);

            yield return null;

            Assert.AreEqual(new[] { 0, 1 }, result!.Value.Snapshot!.MatchingItemIndexes, "1.x matched every item (R-4)");
        }

        [UnityTest]
        public IEnumerator Snapshot_AFilterOfOnlyNulTypes_MatchesNothingButReturnsTheTypes()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardSnapshotResult? result = null;
            manager.Snapshot(new[] { "public.utf8-plain-text\0x" }, null, r => result = r);
            // Called unfiltered (D-4 (f)): the C ABI's matches would be every item; none are reported.
            _fake.Snapshot = new MacClipboardNative.SnapshotValues(
                7, new IReadOnlyList<string>[] { new[] { "public.utf8-plain-text" } }, new[] { 0 });
            MacClipboardManager.CompleteSnapshot(None, Handle);

            yield return null;

            Assert.IsTrue(result!.Value.IsSuccess);
            Assert.AreEqual(7L, result.Value.Snapshot!.ChangeCount);
            Assert.AreEqual(1, result.Value.Snapshot.ItemTypes.Count);
            Assert.AreEqual(0, result.Value.Snapshot.MatchingItemIndexes.Count);
        }

        [UnityTest]
        public IEnumerator Snapshot_AMixedFilter_UsesTheNativeMatches()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardSnapshotResult? result = null;
            manager.Snapshot(new[] { "public.html\0x", "public.utf8-plain-text" }, null, r => result = r);
            _fake.Snapshot = new MacClipboardNative.SnapshotValues(
                7, new IReadOnlyList<string>[] { new[] { "public.html" }, new[] { "public.utf8-plain-text" } }, new[] { 1 });
            MacClipboardManager.CompleteSnapshot(None, Handle);

            yield return null;

            Assert.AreEqual(new[] { 1 }, result!.Value.Snapshot!.MatchingItemIndexes);
        }

        [UnityTest]
        public IEnumerator CreatePasteboard_DeliversTheRequestedKindWithTheReturnedName()
        {
            MacClipboardManager manager = BridgedManager();

            MacPasteboardScopeResult? unique = null;
            manager.CreatePasteboard(MacPasteboardCreationRequest.Unique, r => unique = r);
            _fake.Text = "gen-1";
            MacClipboardManager.CompleteCreatePasteboard(None, MacClipboardCApi.ScopeUnique, Handle);
            yield return null;

            MacPasteboardScopeResult? named = null;
            manager.CreatePasteboard(MacPasteboardCreationRequest.Named("ntk.board"), r => named = r);
            _fake.Text = "ntk.board";
            MacClipboardManager.CompleteCreatePasteboard(None, MacClipboardCApi.ScopeNamed, Handle);
            yield return null;

            Assert.AreEqual(MacPasteboardScopeKind.Unique, unique!.Value.Scope!.Kind);
            Assert.AreEqual("gen-1", unique.Value.Scope.Name);
            Assert.AreEqual(MacPasteboardScopeKind.Named, named!.Value.Scope!.Kind);
            Assert.AreEqual("ntk.board", named.Value.Scope.Name);
            Assert.AreEqual(2, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator DetectPatterns_DeliversTheMatchesIn1xOrder()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedPatternsResult? result = null;
            manager.DetectPatterns(OnePattern, null, r => result = r);
            MacClipboardManager.CompleteDetectPatterns(None, MacClipboardCApi.PatternPhoneNumber | MacClipboardCApi.PatternLink);

            yield return null;

            Assert.AreEqual(
                new[] { MacClipboardDetectionPattern.Links, MacClipboardDetectionPattern.PhoneNumbers },
                result!.Value.Patterns);
        }

        [UnityTest]
        public IEnumerator DetectPatterns_NoMatches_IsASuccessWithAnEmptyList()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedPatternsResult? result = null;
            manager.DetectPatterns(OnePattern, null, r => result = r);
            MacClipboardManager.CompleteDetectPatterns(None, 0);

            yield return null;

            Assert.IsTrue(result!.Value.IsSuccess, "nothing matching is not an error");
            Assert.AreEqual(0, result.Value.Patterns.Count);
        }

        [UnityTest]
        public IEnumerator DetectPatterns_UnavailableBefore154_Reports1513()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedPatternsResult? result = null;
            manager.DetectPatterns(OnePattern, null, r => result = r);
            MacClipboardManager.CompleteDetectPatterns(MacClipboardCApi.ErrorNotSupported, 0);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.DetectionUnavailable, result!.Value.Error!.Value.Code);
            Assert.AreEqual(0, result.Value.Patterns.Count, "the collection stays non-null on failure");
        }

        [UnityTest]
        public IEnumerator DetectValues_ParsesTheJsonAndFreesIt()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedValuesResult? result = null;
            manager.DetectValues(OnePattern, null, r => result = r);
            _fake.Text =
                "{\"patterns\":[\"links\"],\"probableWebURL\":\"https://example.com\"," +
                "\"probableWebSearch\":null,\"number\":null,\"links\":[]," +
                "\"phoneNumbers\":[],\"emailAddresses\":[],\"postalAddresses\":[]," +
                "\"calendarEvents\":[],\"shipmentTrackingNumbers\":[],\"flightNumbers\":[]," +
                "\"moneyAmounts\":[]}";
            MacClipboardManager.CompleteDetectValues(None, Handle);

            yield return null;

            Assert.IsTrue(result!.Value.IsSuccess);
            Assert.AreEqual("https://example.com", result.Value.Values!.ProbableWebUrl);
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator DetectValues_UnreadableJson_Fails9006()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedValuesResult? result = null;
            manager.DetectValues(OnePattern, null, r => result = r);
            _fake.Text = "{\"patterns\":";
            MacClipboardManager.CompleteDetectValues(None, Handle);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.ResponseParseFailed, result!.Value.Error!.Value.Code);
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator DetectMetadata_WithAndWithoutAType()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardDetectedMetadataResult? typed = null;
            manager.DetectMetadata(null, r => typed = r);
            _fake.Text = "public.html";
            MacClipboardManager.CompleteDetectMetadata(None, MacClipboardCApi.MetadataContentType, Handle);
            yield return null;

            MacClipboardDetectedMetadataResult? bare = null;
            manager.DetectMetadata(null, r => bare = r);
            MacClipboardManager.CompleteDetectMetadata(None, 0, IntPtr.Zero);
            yield return null;

            Assert.AreEqual("public.html", typed!.Value.Metadata!.ContentTypeIdentifier);
            Assert.AreEqual(new[] { MacClipboardMetadataType.ContentType }, typed.Value.Metadata.MetadataTypes);
            Assert.IsTrue(bare!.Value.IsSuccess, "a NULL type is legal (D-9)");
            Assert.IsNull(bare.Value.Metadata!.ContentTypeIdentifier);
            Assert.AreEqual(0, bare.Value.Metadata.MetadataTypes.Count);
        }

        [UnityTest]
        public IEnumerator GetAccessBehavior_DeliversTheBehavior()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardAccessBehaviorResult? result = null;
            manager.GetAccessBehavior(null, r => result = r);
            MacClipboardManager.CompleteAccessBehavior(None, 3);

            yield return null;

            Assert.AreEqual(MacClipboardAccessBehavior.AlwaysDeny, result!.Value.Behavior);
        }

        [UnityTest]
        public IEnumerator CheckForegroundChange_DeliversTheFlag()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardForegroundChangeResult? result = null;
            manager.CheckForegroundChange(null, r => result = r);
            MacClipboardManager.CompleteForegroundChange(None, 1);

            yield return null;

            Assert.IsTrue(result!.Value.IsSuccess);
            Assert.IsTrue(result.Value.Changed);
        }

        [UnityTest]
        public IEnumerator EachOperationCompletion_ReleasesOnlyItsOwnSlot()
        {
            MacClipboardManager manager = BridgedManager();

            var fired = new List<string>();
            manager.Snapshot(null, null, _ => fired.Add("snapshot"));
            manager.CreatePasteboard(MacPasteboardCreationRequest.Unique, _ => fired.Add("create"));
            manager.DetectMetadata(null, _ => fired.Add("metadata"));

            _fake.Text = "gen-1";
            MacClipboardManager.CompleteCreatePasteboard(None, MacClipboardCApi.ScopeUnique, Handle);

            yield return null;

            Assert.AreEqual(new[] { "create" }, fired.ToArray());
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Snapshot));
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.DetectMetadata));
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.CreatePasteboard));
        }

        // ── results decided during the call (D-4 (a), (c); D-5) ─────────────────

        [UnityTest]
        public IEnumerator ContentChecks_FollowTheItemOrderOf1x()
        {
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Copy(MacClipboardContent.Multiple(Array.Empty<MacClipboardContentItem>()), null, null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);
            manager.Copy(MacClipboardContent.Multiple(new[]
            {
                MacClipboardContentItem.Data("public.data", new byte[] { 1 }),
                MacClipboardContentItem.FromRepresentations(new Dictionary<string, byte[]>()),
                MacClipboardContentItem.Data("not a uti", new byte[] { 1 }),
            }), null, null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);
            manager.Copy(MacClipboardContent.Multiple(new[]
            {
                MacClipboardContentItem.Data("not a uti", new byte[] { 1 }),
                MacClipboardContentItem.FromRepresentations(new Dictionary<string, byte[]>()),
            }), null, null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);

            Assert.AreEqual(new[] { 1501, 1502, 1504 }, codes.ToArray());
            Assert.AreEqual(0, _fake.Entered.Count, "none of them reached the C ABI");
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator DecidedFailures_HaveTheir1xCodes()
        {
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Snapshot(Array.Empty<string>(), null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectPatterns(Array.Empty<MacClipboardDetectionPattern>(), null, r => codes.Add(r.Error!.Value.Code));
            manager.DetectValues(Array.Empty<MacClipboardDetectionPattern>(), null, r => codes.Add(r.Error!.Value.Code));
            manager.ReadData(null!, null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);
            manager.ReadData("", null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);
            manager.ReadData("\0public.data", null, r => codes.Add(r.Error!.Value.Code));
            yield return Frames(3);

            Assert.AreEqual(new[] { 1512, 1503, 1503, 1302, 1302, 1302 }, codes.ToArray());
            Assert.AreEqual(0, _fake.Entered.Count);
        }

        [UnityTest]
        public IEnumerator ReadData_ATypeCutAtNul_IsAccepted()
        {
            MacClipboardManager manager = BridgedManager();

            manager.ReadData("public.data\0x");
            yield return null;

            Assert.AreEqual(new[] { MacClipboardOperations.ReadData }, _fake.Entered.ToArray(), "1.x's C string also ended there (D-4 (f))");
        }

        [UnityTest]
        public IEnumerator InvalidIntervals_Fail1523()
        {
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            foreach (double interval in new[] { 0, 61, -1, double.NaN })
            {
                manager.StartObserving(null, interval, null, r => codes.Add(r.Error!.Value.Code));
                yield return Frames(3);
            }

            Assert.AreEqual(new[] { 1523, 1523, 1523, 1523 }, codes.ToArray());
            Assert.AreEqual(0, _fake.Added.Count);
            Assert.IsFalse(MacClipboardManager.HasPendingChangeRegistrationForTests);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_KeepsTheMarker_SoTheSameFrameSecondCallIsBusy()
        {
            // MC-14b: 1.x took the marker for an empty copy too, and answered from its native layer later.
            MacClipboardManager manager = BridgedManager();

            var codes = new List<int>();
            manager.Copy(MacClipboardContent.Multiple(Array.Empty<MacClipboardContentItem>()), null, null, r => codes.Add(r.Error!.Value.Code));
            manager.Copy(OneByte(), null, null, r => codes.Add(r.Error!.Value.Code));

            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy));
            Assert.AreEqual(1, MacClipboardManager.LaterCountForTests);

            yield return Frames(3);

            CollectionAssert.AreEquivalent(new[] { 1501, MacClipboardErrorCodes.Busy }, codes);
            Assert.AreEqual(2, codes.Count);
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Copy));
        }

        [UnityTest]
        public IEnumerator DecidedFailure_IsHandedOverOnALaterFrameOnce()
        {
            MacClipboardManager manager = BridgedManager();

            int count = 0;
            manager.DetectPatterns(Array.Empty<MacClipboardDetectionPattern>(), null, _ => count++);
            int queuedFrame = Time.frameCount;

            MacClipboardManager.DeliverLater(queuedFrame);
            Assert.AreEqual(1, MacClipboardManager.LaterCountForTests, "not in the frame it was queued in");

            yield return Frames(4);

            Assert.AreEqual(1, count);
            Assert.AreEqual(0, MacClipboardManager.LaterCountForTests);
        }

        [UnityTest]
        public IEnumerator CallingAgainFromTheCallback_GoesToTheNextFrame()
        {
            // R-1: a callback that calls again must not keep one frame going.
            MacClipboardManager manager = BridgedManager();

            var frames = new List<int>();
            void Again(MacClipboardDetectedPatternsResult _)
            {
                frames.Add(Time.frameCount);
                if (frames.Count < 3) manager.DetectPatterns(Array.Empty<MacClipboardDetectionPattern>(), null, Again);
            }
            manager.DetectPatterns(Array.Empty<MacClipboardDetectionPattern>(), null, Again);

            yield return Frames(12);

            Assert.AreEqual(3, frames.Count);
            Assert.Less(frames[0], frames[1]);
            Assert.Less(frames[1], frames[2]);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_AfterDestroy_IsDropped()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            bool delivered = false;
            manager.Snapshot(Array.Empty<string>(), null, _ => delivered = true);
            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            yield return Frames(4);

            Assert.IsFalse(delivered);
            Assert.AreEqual(0, MacClipboardManager.LaterCountForTests);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_HandedToTheDispatcherThenDestroyed_IsDropped()
        {
            // Codex C-1: the pump handed it over, and the Manager is destroyed before the dispatcher runs it.
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            int common = 0;
            int perCall = 0;
            manager.SnapshotCompleted += _ => common++;
            manager.Snapshot(Array.Empty<string>(), null, _ => perCall++);
            MacClipboardManager.DeliverLater(Time.frameCount + 1);
            Assert.AreEqual(0, MacClipboardManager.LaterCountForTests, "handed to the dispatcher");
            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            yield return Frames(3);

            Assert.AreEqual(0, common);
            Assert.AreEqual(0, perCall);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_HandedToTheDispatcherThenReset_IsDropped()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            int perCall = 0;
            manager.Snapshot(Array.Empty<string>(), null, _ => perCall++);
            MacClipboardManager.DeliverLater(Time.frameCount + 1);
            MacClipboardManager.ResetForTests();

            yield return Frames(3);

            Assert.AreEqual(0, perCall);
        }

        [UnityTest]
        public IEnumerator DecidedFailure_WithTheDispatcherDestroyed_IsStillDelivered()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            bool delivered = false;
            manager.Snapshot(Array.Empty<string>(), null, _ => delivered = true);
            GameObject? dispatcherObject = GameObject.Find("UnityMainThreadDispatcher");
            Assert.IsNotNull(dispatcherObject);
            UnityEngine.Object.DestroyImmediate(dispatcherObject);

            yield return Frames(4);

            Assert.IsTrue(delivered, "Dispatch takes the dispatcher again (D-5)");
        }

        [UnityTest]
        public IEnumerator ThePump_DestroyedAlone_IsCreatedAgainByTheNextCall()
        {
            // C4-1: the queue is static; the next public operation makes a new pump.
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            manager.Read();
            Assert.IsTrue(MacClipboardManager.HasPumpForTests);

            GameObject? pumpObject = GameObject.Find(nameof(MacClipboardLaterPump));
            Assert.IsNotNull(pumpObject);
            UnityEngine.Object.DestroyImmediate(pumpObject);
            Assert.IsFalse(MacClipboardManager.HasPumpForTests);

            bool delivered = false;
            manager.Snapshot(Array.Empty<string>(), null, _ => delivered = true);
            Assert.IsTrue(MacClipboardManager.HasPumpForTests);

            yield return Frames(4);

            Assert.IsTrue(delivered);
        }

        [UnityTest]
        public IEnumerator EntryRejection_IsDeliveredLaterWithThe1xCode()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            _fake.EntryResult = op => op switch
            {
                MacClipboardOperations.Append => MacClipboardCApi.ErrorWriteRejected,
                MacClipboardOperations.Snapshot => MacClipboardCApi.ErrorInvalidParameter,
                MacClipboardOperations.RemovePasteboard => MacClipboardCApi.ErrorCannotRemoveGeneral,
                _ => MacClipboardCApi.ErrorInvalidParameter,
            };

            var codes = new List<int>();
            manager.Append(OneByte(), GeneralOwnership(), r => codes.Add(r.Error!.Value.Code));
            manager.Snapshot(new[] { "public.html" }, null, r => codes.Add(r.Error!.Value.Code));
            manager.RemovePasteboard(MacPasteboardScope.General, r => codes.Add(r.Error!.Value.Code));
            manager.Read(null, r => codes.Add(r.Error!.Value.Code));

            Assert.AreEqual(4, MacClipboardManager.InFlightCountForTests, "the marks are kept until delivery");
            Assert.AreEqual(4, MacClipboardManager.LaterCountForTests, "nothing is delivered in the frame of the call");

            yield return Frames(4);

            Assert.AreEqual(new[] { 1510, 1512, 1508, 1599 }, codes.ToArray());
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator AThrowingEntry_FailsWithBridgeUnavailable()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            MacClipboardNative.Enter = (_, _) => throw new EntryPointNotFoundException("gone");

            MacClipboardReadResult? result = null;
            manager.Read(null, r => result = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.BridgeUnavailable, result!.Value.Error!.Value.Code);
            Assert.IsFalse(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.Read));
        }

        // ── change observation (D-8) ────────────────────────────────────────────

        [UnityTest]
        public IEnumerator ObservationCalls_ShareOneSingleFlightKey()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardOperationResult? rejected = null;
            manager.StartObserving();
            manager.StopObserving(r => rejected = r);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.Busy, rejected!.Value.Error!.Value.Code);
            StringAssert.Contains(
                "Another observation control call is already in progress",
                rejected.Value.Error.Value.Message,
                "the generic wording would be a lie when a stop is what is pending");
            Assert.AreEqual(1, MacClipboardManager.InFlightCountForTests);
            Assert.IsTrue(
                MacClipboardManager.IsInFlightForTests(MacClipboardOperations.ObservationControlKey));
        }

        [UnityTest]
        public IEnumerator Start_ReportsOnlyAfterTheDoneAndTheRestartsCheck()
        {
            MacClipboardManager manager = BridgedManager();

            MacClipboardOperationResult? started = null;
            manager.StartObserving(null, 0.5, null, r => started = r);
            long generation = MacClipboardManager.PendingGenerationForTests;
            Assert.AreNotEqual(0, generation);
            Assert.AreEqual(generation, _fake.Added[0].Generation, "user_data is the generation (D-2)");

            MacClipboardManager.CompleteListenerDone(generation, None);
            Assert.AreEqual(new[] { generation }, _fake.Checks.ToArray(), "the restart's own check, on the pending generation");
            yield return null;
            Assert.IsNull(started, "not before the check completes");

            MacClipboardManager.CompleteInternalCheck(generation, None);
            yield return null;

            Assert.IsTrue(started!.Value.IsSuccess);
            Assert.AreEqual(generation, MacClipboardManager.CurrentGenerationForTests);
            Assert.AreEqual(0, MacClipboardManager.PendingGenerationForTests);
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator SuccessfulStart_PromotesItsRegistrationAndReceivesEvents()
        {
            MacClipboardManager manager = BridgedManager();

            var fromEvent = new List<long>();
            var fromRegistration = new List<long>();
            void OnCommon(MacClipboardChangeEvent e) => fromEvent.Add(e.ChangeCount);
            manager.ClipboardChanged += OnCommon;

            long generation = StartObserved(manager, e => fromRegistration.Add(e.ChangeCount));

            yield return null;

            Assert.IsTrue(MacClipboardManager.HasChangeRegistrationForTests);
            Assert.IsFalse(MacClipboardManager.HasPendingChangeRegistrationForTests);

            DeliverChange(generation);

            yield return null;

            manager.ClipboardChanged -= OnCommon;
            Assert.AreEqual(new[] { 5L }, fromEvent.ToArray());
            Assert.AreEqual(new[] { 5L }, fromRegistration.ToArray());
            Assert.AreEqual(1, _fake.Frees, "the change is freed");
        }

        [UnityTest]
        public IEnumerator Restart_RemovesThePreviousListenerOnlyAfterTheCheck_AndDropsPendingEvents()
        {
            MacClipboardManager manager = BridgedManager();

            var a = new List<long>();
            var b = new List<long>();
            long first = StartObserved(manager, e => a.Add(e.ChangeCount));
            IntPtr firstListener = MacClipboardManager.CurrentListenerForTests;
            yield return null;

            manager.StartObserving(null, 0.5, e => b.Add(e.ChangeCount));
            long second = MacClipboardManager.PendingGenerationForTests;
            Assert.IsTrue(MacClipboardManager.HasPendingChangeRegistrationForTests);

            DeliverChange(first);
            DeliverChange(second);   // the pending listener's own event: dropped
            MacClipboardManager.CompleteListenerDone(second, None);
            Assert.AreEqual(0, _fake.Removed.Count, "the previous listener stays until the check completes");
            DeliverChange(first);
            yield return null;

            Assert.AreEqual(2, a.Count, "the pending restart must not take delivery yet");
            Assert.AreEqual(0, b.Count);

            MacClipboardManager.CompleteInternalCheck(second, None);
            Assert.AreEqual(new[] { firstListener }, _fake.Removed.ToArray());
            DeliverChange(first);    // a late event of the removed listener: dropped
            DeliverChange(second);
            yield return null;

            Assert.AreEqual(2, a.Count, "after promotion the old registration stops receiving");
            Assert.AreEqual(1, b.Count);
            Assert.IsFalse(MacClipboardManager.HasPendingChangeRegistrationForTests);
        }

        [UnityTest]
        public IEnumerator FailedRestart_KeepsTheRegistrationItAlreadyHad()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var a = new List<long>();
            var b = new List<long>();
            long first = StartObserved(manager, e => a.Add(e.ChangeCount));
            yield return null;

            MacClipboardOperationResult? restart = null;
            manager.StartObserving(MacPasteboardScope.Named("gone"), 0.5, e => b.Add(e.ChangeCount), r => restart = r);
            long second = MacClipboardManager.PendingGenerationForTests;
            IntPtr secondListener = MacClipboardManager.PendingListenerForTests;
            MacClipboardManager.CompleteListenerDone(second, MacClipboardCApi.ErrorUnavailable);

            yield return null;

            Assert.AreEqual(1507, restart!.Value.Error!.Value.Code);
            Assert.AreEqual(new[] { secondListener }, _fake.Removed.ToArray(), "only the new listener is removed");
            Assert.IsTrue(MacClipboardManager.HasChangeRegistrationForTests);
            Assert.IsFalse(MacClipboardManager.HasPendingChangeRegistrationForTests);

            DeliverChange(first);
            yield return null;

            Assert.AreEqual(1, a.Count, "the observation that was already running still delivers");
            Assert.AreEqual(0, b.Count, "the rejected restart never became the target");
        }

        [UnityTest]
        public IEnumerator RejectedAdd_KeepsTheCurrentListenerAndReports1523Later()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            long first = StartObserved(manager, _ => { });
            yield return null;
            _fake.AddError = MacClipboardCApi.ErrorInvalidParameter;

            MacClipboardOperationResult? restart = null;
            manager.StartObserving(null, 0.5, _ => { }, r => restart = r);
            Assert.AreEqual(0, MacClipboardManager.PendingGenerationForTests);

            yield return Frames(3);

            Assert.AreEqual(1523, restart!.Value.Error!.Value.Code);
            Assert.AreEqual(first, MacClipboardManager.CurrentGenerationForTests);
            Assert.AreEqual(0, _fake.Removed.Count);
        }

        [UnityTest]
        public IEnumerator RejectedAdd_ThatReturnedAHandle_RemovesItOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            _fake.AddError = MacClipboardCApi.ErrorInvalidParameter;
            _fake.AddReturnsHandleOnError = true;

            manager.StartObserving();

            yield return Frames(3);

            Assert.AreEqual(1, _fake.Added.Count);
            Assert.AreEqual(new[] { _fake.Added[0].Listener }, _fake.Removed.ToArray());
            Assert.AreEqual(IntPtr.Zero, MacClipboardManager.PendingListenerForTests);
        }

        [UnityTest]
        public IEnumerator TheRestartsCheck_DoesNotTouchTheUsersCheck()
        {
            MacClipboardManager manager = BridgedManager();

            int userChecks = 0;
            void OnCommon(MacClipboardForegroundChangeResult _) => userChecks++;
            manager.ForegroundChangeChecked += OnCommon;
            manager.CheckForegroundChange();   // the user's check, in flight

            StartObserved(manager, null);
            yield return null;

            manager.ForegroundChangeChecked -= OnCommon;
            Assert.AreEqual(0, userChecks, "the internal check reported nothing of its own");
            Assert.IsTrue(MacClipboardManager.IsInFlightForTests(MacClipboardOperations.CheckForegroundChange));
        }

        [UnityTest]
        public IEnumerator TheRestartsCheck_RejectedAtEntry_StillStarts()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            _fake.CheckError = MacClipboardCApi.ErrorInvalidParameter;

            MacClipboardOperationResult? started = null;
            manager.StartObserving(null, 0.5, null, r => started = r);
            long generation = MacClipboardManager.PendingGenerationForTests;
            MacClipboardManager.CompleteListenerDone(generation, None);

            yield return null;

            Assert.IsTrue(started!.Value.IsSuccess);
            Assert.AreEqual(generation, MacClipboardManager.CurrentGenerationForTests);
        }

        [UnityTest]
        public IEnumerator TheRestartsCheck_FailingInItsCompletion_StillStarts()
        {
            // Review v1, R-2: a check the C ABI accepted and then failed starts the observation too (D-8).
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            long first = StartObserved(manager, null);
            IntPtr firstListener = MacClipboardManager.CurrentListenerForTests;
            yield return null;

            MacClipboardOperationResult? restart = null;
            manager.StartObserving(null, 0.5, null, r => restart = r);
            long second = MacClipboardManager.PendingGenerationForTests;
            MacClipboardManager.CompleteListenerDone(second, None);
            MacClipboardManager.CompleteInternalCheck(second, MacClipboardCApi.ErrorUnknown);

            yield return null;

            Assert.IsTrue(restart!.Value.IsSuccess);
            Assert.AreEqual(second, MacClipboardManager.CurrentGenerationForTests);
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(new[] { firstListener }, _fake.Removed.ToArray());
        }

        [UnityTest]
        public IEnumerator Stop_WhoseRemovalThrows_FailsAndDeliversNoMoreEvents()
        {
            // Review v1, R-4: the listener is forgotten before the removal, so its events stop and it is not removed again.
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var received = new List<long>();
            long generation = StartObserved(manager, e => received.Add(e.ChangeCount));
            yield return null;
            _fake.RemoveThrows = new InvalidOperationException("broken");

            MacClipboardOperationResult? stopped = null;
            manager.StopObserving(r => stopped = r);
            _fake.RemoveThrows = null;
            DeliverChange(generation);

            yield return null;

            Assert.AreEqual(MacClipboardErrorCodes.BridgeUnavailable, stopped!.Value.Error!.Value.Code);
            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(IntPtr.Zero, MacClipboardManager.CurrentListenerForTests);
            Assert.AreEqual(1, _fake.Removed.Count);
        }

        [UnityTest]
        public IEnumerator AThrowingDoneBody_RemovesTheNewListener_Fails1599_AndReleasesTheMarker()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            long first = StartObserved(manager, null);
            yield return null;
            _fake.CheckThrows = new InvalidOperationException("broken");

            MacClipboardOperationResult? restart = null;
            manager.StartObserving(null, 0.5, null, r => restart = r);
            long second = MacClipboardManager.PendingGenerationForTests;
            IntPtr secondListener = MacClipboardManager.PendingListenerForTests;
            MacClipboardManager.CompleteListenerDone(second, None);
            MacClipboardManager.CompleteInternalCheck(second, None);   // late: no longer pending

            yield return null;

            Assert.AreEqual(1599, restart!.Value.Error!.Value.Code);
            Assert.AreEqual(new[] { secondListener }, _fake.Removed.ToArray());
            Assert.AreEqual(first, MacClipboardManager.CurrentGenerationForTests);
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator AThrowingRemovalAfterPromotion_StillReportsTheStart()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            StartObserved(manager, null);
            yield return null;
            _fake.RemoveThrows = new InvalidOperationException("broken");

            MacClipboardOperationResult? restart = null;
            manager.StartObserving(null, 0.5, null, r => restart = r);
            long second = MacClipboardManager.PendingGenerationForTests;
            MacClipboardManager.CompleteListenerDone(second, None);
            MacClipboardManager.CompleteInternalCheck(second, None);

            yield return null;

            _fake.RemoveThrows = null;   // TearDown's destroy removes the current listener
            Assert.IsTrue(restart!.Value.IsSuccess, "the new listener is running (D-8 (2))");
            Assert.AreEqual(second, MacClipboardManager.CurrentGenerationForTests);
            Assert.AreEqual(1, _fake.Removed.Count, "the previous listener was removed once, not again");
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator Stop_RemovesTheListenerAndReportsOnALaterFrame()
        {
            MacClipboardManager manager = BridgedManager();

            var received = new List<long>();
            long generation = StartObserved(manager, e => received.Add(e.ChangeCount));
            IntPtr listener = MacClipboardManager.CurrentListenerForTests;
            yield return null;

            MacClipboardOperationResult? stopped = null;
            manager.StopObserving(r => stopped = r);
            Assert.AreEqual(new[] { listener }, _fake.Removed.ToArray());
            Assert.IsFalse(MacClipboardManager.HasChangeRegistrationForTests);

            DeliverChange(generation);
            yield return Frames(3);

            Assert.IsTrue(stopped!.Value.IsSuccess);
            Assert.AreEqual(0, received.Count);

            MacClipboardOperationResult? again = null;
            manager.StopObserving(r => again = r);
            yield return Frames(3);

            Assert.IsTrue(again!.Value.IsSuccess, "stopping when nothing is observed succeeds (MC-34)");
            Assert.AreEqual(1, _fake.Removed.Count);
        }

        [UnityTest]
        public IEnumerator ObservationCompletion_ReportsWhichCallItBelongsTo()
        {
            MacClipboardManager manager = BridgedManager();

            var operations = new List<string>();
            void OnCommon(MacClipboardOperationResult r) => operations.Add(r.Operation);
            manager.ClipboardOperationCompleted += OnCommon;

            StartObserved(manager, null);
            yield return null;

            manager.StopObserving();
            yield return Frames(3);

            manager.ClipboardOperationCompleted -= OnCommon;
            Assert.AreEqual(
                new[] { MacClipboardOperations.StartObserving, MacClipboardOperations.StopObserving },
                operations.ToArray());
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
        }

        [UnityTest]
        public IEnumerator UnreadableChangeEvent_IsDroppedAndFreed()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var received = new List<long>();
            long generation = StartObserved(manager, e => received.Add(e.ChangeCount));
            yield return null;

            _fake.ReadThrows = new InvalidOperationException("broken");
            MacClipboardManager.DeliverChange(generation, Handle);
            yield return null;

            Assert.AreEqual(0, received.Count, "a change event carries no contract to fail");
            Assert.AreEqual(1, _fake.Frees);
        }

        [UnityTest]
        public IEnumerator ObservationWithoutARegistration_StillRaisesTheCommonEvent()
        {
            MacClipboardManager manager = BridgedManager();

            int commonCount = 0;
            void OnCommon(MacClipboardChangeEvent _) => commonCount++;
            manager.ClipboardChanged += OnCommon;

            long generation = StartObserved(manager, null);
            DeliverChange(generation);

            yield return null;

            manager.ClipboardChanged -= OnCommon;
            Assert.AreEqual(1, commonCount);
        }

        // ── teardown and observation ────────────────────────────────────────────

        [UnityTest]
        public IEnumerator Teardown_RemovesTheCurrentAndThePendingListenerOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            StartObserved(manager, _ => { });
            IntPtr current = MacClipboardManager.CurrentListenerForTests;
            yield return null;
            manager.StartObserving(null, 0.5, _ => { });   // pending, before its done
            long pendingGeneration = MacClipboardManager.PendingGenerationForTests;
            IntPtr pending = MacClipboardManager.PendingListenerForTests;
            int checks = _fake.Checks.Count;

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            MacClipboardManager.CompleteListenerDone(pendingGeneration, None);   // late
            MacClipboardManager.CompleteInternalCheck(pendingGeneration, None);  // late

            yield return null;

            CollectionAssert.AreEquivalent(new[] { current, pending }, _fake.Removed);
            Assert.AreEqual(checks, _fake.Checks.Count, "a late done after destroy starts nothing");
            Assert.IsFalse(MacClipboardManager.HasChangeRegistrationForTests);
            Assert.IsFalse(MacClipboardManager.HasPendingChangeRegistrationForTests);
            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
        }

        [UnityTest]
        public IEnumerator Teardown_DuringTheRestartsCheck_RemovesThePendingListenerOnce()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            manager.StartObserving(null, 0.5, _ => { });
            long generation = MacClipboardManager.PendingGenerationForTests;
            IntPtr pending = MacClipboardManager.PendingListenerForTests;
            MacClipboardManager.CompleteListenerDone(generation, None);

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            MacClipboardManager.CompleteInternalCheck(generation, None);   // late

            yield return null;

            Assert.AreEqual(new[] { pending }, _fake.Removed.ToArray());
        }

        [UnityTest]
        public IEnumerator Teardown_WithNothingObserved_RemovesNothing()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            yield return null;

            Assert.AreEqual(0, _fake.Removed.Count);
        }

        [UnityTest]
        public IEnumerator LateChangeEvent_AfterTeardown_IsDiscardedAndFreed()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var received = new List<long>();
            var fromEvent = new List<long>();
            void OnCommon(MacClipboardChangeEvent e) => fromEvent.Add(e.ChangeCount);
            manager.ClipboardChanged += OnCommon;
            long generation = StartObserved(manager, e => received.Add(e.ChangeCount));
            yield return null;

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            DeliverChange(generation);

            yield return null;

            manager.ClipboardChanged -= OnCommon;
            Assert.AreEqual(0, received.Count);
            Assert.AreEqual(0, fromEvent.Count);
            Assert.AreEqual(1, _fake.Frees);
        }

        // ── tombstone ───────────────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator AfterDestroy_EveryOperationIsRejected()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            var codes = new List<int>();
            InvokeEveryOperation(manager, codes);

            yield return null;

            Assert.AreEqual(OperationCount, codes.Count);
            foreach (int code in codes)
            {
                Assert.AreEqual(MacClipboardErrorCodes.ManagerDestroyed, code);
            }
            Assert.IsTrue(MacClipboardManager.IsTerminated);
        }

        [UnityTest]
        public IEnumerator AfterDestroy_TheRejectionIsRefusedBeforeArgumentsAreLookedAt()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            MacClipboardOwnershipResult? result = null;
            manager.Copy(null!, null, null, r => result = r);

            yield return null;

            Assert.AreEqual(
                MacClipboardErrorCodes.ManagerDestroyed, result!.Value.Error!.Value.Code,
                "the tombstone is checked before the arguments");
        }

        [UnityTest]
        public IEnumerator AfterDestroy_ARetainedReferenceStillReceivesItsCommonEvent()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            var results = new List<MacClipboardReadResult>();
            void OnCommon(MacClipboardReadResult r) => results.Add(r);
            manager.ReadCompleted += OnCommon;

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            manager.Read();

            yield return null;

            manager.ReadCompleted -= OnCommon;
            Assert.AreEqual(1, results.Count, "the rejection goes to the instance the call was made on");
            Assert.AreEqual(MacClipboardErrorCodes.ManagerDestroyed, results[0].Error!.Value.Code);
        }

        [UnityTest]
        public IEnumerator AfterDestroy_AFreshInstanceRejectsButTheOldSubscriberHearsNothing()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager old = BridgedManager();

            int oldSubscriberCount = 0;
            void OnCommon(MacClipboardReadResult _) => oldSubscriberCount++;
            old.ReadCompleted += OnCommon;

            UnityEngine.Object.DestroyImmediate(old.gameObject);

            // Re-fetching Instance creates a different object with no subscribers. The per-call
            // callback is the only channel that still reports the rejection.
            MacClipboardManager revived = MacClipboardManager.Instance;
            Assert.AreNotSame(old, revived);

            MacClipboardReadResult? perCall = null;
            revived.Read(null, r => perCall = r);

            yield return null;

            old.ReadCompleted -= OnCommon;
            Assert.AreEqual(MacClipboardErrorCodes.ManagerDestroyed, perCall!.Value.Error!.Value.Code);
            Assert.AreEqual(0, oldSubscriberCount, "the revived instance has no subscribers");
        }

        [UnityTest]
        public IEnumerator LateNativeResult_AfterDestroy_IsDiscardedAndFreed()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            bool delivered = false;
            manager.Read(null, _ => delivered = true);

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            CompleteReadOk();

            yield return null;

            Assert.IsFalse(delivered, "a callback from a destroyed lifetime has no live caller");
            Assert.AreEqual(1, _fake.Frees, "its handle is still freed (D-9)");
        }

        [UnityTest]
        public IEnumerator Destroy_ClearsEveryPendingSlotAndMarker()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();

            manager.Read(null, _ => { });
            manager.Clear(null, _ => { });

            UnityEngine.Object.DestroyImmediate(manager.gameObject);

            yield return null;

            Assert.IsFalse(MacClipboardManager.HasAnyPendingCallbackForTests);
            Assert.AreEqual(0, MacClipboardManager.InFlightCountForTests);
        }

        [UnityTest]
        public IEnumerator ResetForTests_ClearsTheTombstoneTheOverridesAndTheNativeTable()
        {
            LogAssert.ignoreFailingMessages = true;
            MacClipboardManager manager = BridgedManager();
            MacClipboardManager.MaxRequestBytesOverrideForTests = 4;
            Func<string, Func<int>, int> fake = MacClipboardNative.Enter;

            UnityEngine.Object.DestroyImmediate(manager.gameObject);
            Assert.IsTrue(MacClipboardManager.IsTerminated);

            MacClipboardManager.ResetForTests();

            Assert.IsFalse(MacClipboardManager.IsTerminated);
            Assert.IsFalse(MacClipboardManager.BridgeAvailableOverrideForTests);
            Assert.IsNull(MacClipboardManager.MaxRequestBytesOverrideForTests);
            Assert.AreNotSame(fake, MacClipboardNative.Enter);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InstanceLifecycle_CreateDestroyRecreate_DoesNotThrow()
        {
            LogAssert.ignoreFailingMessages = true;

            MacClipboardManager first = MacClipboardManager.Instance;
            Assert.DoesNotThrow(() => UnityEngine.Object.DestroyImmediate(first.gameObject));

            yield return null;

            MacClipboardManager second = MacClipboardManager.Instance;
            Assert.AreNotSame(first, second);
        }

        // ── dispatcher lifetime ─────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator DestroyedDispatcher_IsTakenAgainAndTheResultIsDelivered()
        {
            LogAssert.ignoreFailingMessages = true;

            MacClipboardManager manager = MacClipboardManager.Instance;

            // Destroying the dispatcher leaves a non-null managed wrapper behind. Only Unity's null
            // operator sees that it is dead; a plain reference check would enqueue into a queue
            // that Update will never flush again. 2.0.0 takes it again (design D-5, R3-3).
            GameObject? dispatcherObject = GameObject.Find("UnityMainThreadDispatcher");
            Assert.IsNotNull(dispatcherObject, "Awake creates the dispatcher");
            UnityEngine.Object.DestroyImmediate(dispatcherObject);

            bool delivered = false;
            manager.Clear(null, _ => delivered = true);

            yield return null;
            yield return null;

            Assert.IsTrue(delivered);
        }
    }
}
#endif
