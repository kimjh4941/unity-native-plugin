#nullable enable

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// When and where <see cref="MacShareManager"/> reports a share (artifact/macos/share, C ABI design v3, D-1, D-6,
    /// D-7, D-12): on the next Update, <see cref="MacShareManager.ShareCompleted"/> first, then the call's callback;
    /// the event of the instance current when the completion came; the operation and message kept after the manager is
    /// destroyed. The dispatcher flushes in Play Mode only.
    /// </summary>
    public sealed class MacShareManagerCApiPlayModeTests
    {
        [TearDown]
        public void TearDown()
        {
            var current = UnityEngine.Object.FindAnyObjectByType<MacShareManager>();
            if (current != null) UnityEngine.Object.DestroyImmediate(current.gameObject);
        }

        private static IEnumerator Frames()
        {
            yield return null;
            yield return null;
        }

        private static string Entry(string from, MacShareResult r) =>
            $"{from} {r.Operation} {r.IsSuccess} {r.Completed} {r.ServiceName ?? "<null>"} {r.ErrorMessage ?? "<null>"}";

        [UnityTest]
        public IEnumerator Complete_EventThenCallbackOnTheNextUpdate()
        {
            var got = new List<string>();
            MacShareManager.Instance.ShareCompleted += r => got.Add(Entry("event", r));
            long number = MacShareManager.Calls.Add(MacShareManager.OperationShare, null, r => got.Add(Entry("call", r)));

            MacShareManager.Complete(number, 0, true, "Copy");
            Assert.AreEqual(0, got.Count, "not inside the C ABI's callback");
            yield return Frames();
            Assert.AreEqual(new[] { "event share True True Copy <null>", "call share True True Copy <null>" }, got.ToArray());
        }

        // Destroyed, made again, then the completion: the new instance's event, no callback, the kept operation and name.
        [UnityTest]
        public IEnumerator Complete_AfterTheManagerWasMadeAgain()
        {
            var callbacks = 0;
            long number = MacShareManager.Calls.Add(MacShareManager.OperationShareViaService, "com.example.unknown", _ => callbacks++);
            UnityEngine.Object.DestroyImmediate(MacShareManager.Instance.gameObject);

            var got = new List<string>();
            MacShareManager.Instance.ShareCompleted += r => got.Add(Entry("event", r));
            MacShareManager.Complete(number, MacShareCApi.ErrorNoShareTarget, false, null);
            yield return Frames();
            Assert.AreEqual(new[] { "event shareViaService False False <null> Sharing service unavailable: com.example.unknown." }, got.ToArray());
            Assert.AreEqual(0, callbacks);
        }

        // The completion, then the manager destroyed and made again before the Update: the event copied at the
        // completion and the callback, once each; the new instance's event not at all (C2-2).
        [UnityTest]
        public IEnumerator Complete_ThenTheManagerIsMadeAgainBeforeTheUpdate()
        {
            var got = new List<string>();
            MacShareManager.Instance.ShareCompleted += r => got.Add(Entry("old-event", r));
            long number = MacShareManager.Calls.Add(MacShareManager.OperationShare, null, r => got.Add(Entry("call", r)));
            MacShareManager.Complete(number, 0, false, null);
            UnityEngine.Object.DestroyImmediate(MacShareManager.Instance.gameObject);
            MacShareManager.Instance.ShareCompleted += r => got.Add(Entry("new-event", r));
            yield return Frames();
            Assert.AreEqual(new[] { "old-event share True False <null> <null>", "call share True False <null> <null>" }, got.ToArray());
        }

        [UnityTest]
        public IEnumerator Submit_RejectedOrThrowingReportsOnceOnTheNextUpdate()
        {
            var got = new List<string>();
            MacShareManager.Instance.ShareCompleted += r => got.Add(Entry("event", r));
            int before = MacShareManager.Calls.Count;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("rejected \\(INVALID_PARAMETER\\)"));
            MacShareManager.Submit(MacShareManager.OperationShare, null, r => got.Add(Entry("call", r)), (_, _) => MacShareCApi.ErrorInvalidParameter);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("boom"));
            MacShareManager.Submit(MacShareManager.OperationShareViaService, "svc", r => got.Add(Entry("call", r)), (_, _) => throw new InvalidOperationException("boom"));
            Assert.AreEqual(0, got.Count);
            Assert.AreEqual(before, MacShareManager.Calls.Count);
            yield return Frames();
            Assert.AreEqual(new[]
            {
                "event share False False <null> Failed to share: the request was rejected (INVALID_PARAMETER).",
                "call share False False <null> Failed to share: the request was rejected (INVALID_PARAMETER).",
                "event shareViaService False False <null> Internal error: boom",
                "call shareViaService False False <null> Internal error: boom",
            }, got.ToArray());
        }

        [Test]
        public void Complete_AnUnknownNumberIsDropped()
        {
            LogAssert.Expect(LogType.Warning, "[MacShareManager] A completion for an unknown share (987654321) was dropped.");
            MacShareManager.Complete(987654321, 0, false, null);
        }
    }
}
#endif
