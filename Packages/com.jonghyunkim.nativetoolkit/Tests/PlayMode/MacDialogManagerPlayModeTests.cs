#nullable enable

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using Kind = JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogCApi.Kind;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// When <see cref="MacDialogManager"/> raises a completion and a help press: not inside the C ABI's callback but on
    /// the next Update, through UnityMainThreadDispatcher (artifact/macos/dialog, C ABI design v3, D-7 and D-11;
    /// implementation review v1, Codex C-5). The dispatcher flushes in Play Mode only, so these are PlayMode tests.
    /// </summary>
    public sealed class MacDialogManagerPlayModeTests
    {
        private GameObject? _object;

        [TearDown]
        public void TearDown()
        {
            if (_object != null) Object.Destroy(_object);
        }

        private MacDialogManager Manager()
        {
            _object = new GameObject("MacDialogManagerPlayModeTests");
            return _object.AddComponent<MacDialogManager>();
        }

        [UnityTest]
        public IEnumerator Complete_RaisesOnTheNextUpdateOnce()
        {
            MacDialogManager manager = Manager();
            var raised = new List<string>();
            manager.MultiFileDialogResult += (paths, count, _, _, ok, _) => raised.Add($"{count} {ok}");
            long number = MacDialogManager.Calls.Add(manager, Kind.MultiFile);

            MacDialogManager.Complete(number, kind => new MacDialogCApi.Answer(kind, 0, paths: new[] { "/a", "/b" }, directory: "/"));
            Assert.AreEqual(0, raised.Count, "not inside the C ABI's callback");

            yield return null;
            yield return null;
            Assert.AreEqual(new[] { "2 True" }, raised.ToArray());
            Assert.IsFalse(MacDialogManager.Calls.TryTake(number, out _), "taken once");
        }

        [UnityTest]
        public IEnumerator HelpPressed_RaisesOnTheNextUpdateAndKeepsTheCall()
        {
            MacDialogManager manager = Manager();
            var raised = new List<bool>();
            manager.AlertDialogResult += (_, _, _, help, _, _) => raised.Add(help);
            long number = MacDialogManager.Calls.Add(manager, Kind.Alert);

            MacDialogManager.HelpPressed(number);
            Assert.AreEqual(0, raised.Count);
            yield return null;
            yield return null;
            Assert.AreEqual(new[] { true }, raised.ToArray());
            Assert.IsTrue(MacDialogManager.Calls.TryTake(number, out _), "the alert's call waits for its completion");
        }

        [UnityTest]
        public IEnumerator Complete_GoesToTheManagerThatAsked()
        {
            MacDialogManager first = Manager();
            var firstRaised = new List<string?>();
            first.SaveFileDialogResult += (path, _, _, _, _, _) => firstRaised.Add(path);
            long number = MacDialogManager.Calls.Add(first, Kind.Save);
            GameObject firstObject = _object!;

            var other = new GameObject("other").AddComponent<MacDialogManager>();
            var otherRaised = new List<string?>();
            other.SaveFileDialogResult += (path, _, _, _, _, _) => otherRaised.Add(path);

            MacDialogManager.Complete(number, kind => new MacDialogCApi.Answer(kind, 0, directory: "/d", savePath: "/d/out.txt"));
            yield return null;
            yield return null;
            Assert.AreEqual(new[] { "/d/out.txt" }, firstRaised.ToArray());
            Assert.AreEqual(0, otherRaised.Count);
            if (other != null) Object.Destroy(other.gameObject); // Awake destroys a second manager itself.
            _object = firstObject;
        }

        [Test]
        public void Complete_AnUnknownNumberIsDropped()
        {
            LogAssert.Expect(LogType.Warning, "[MacDialogManager] A completion for an unknown call (987654321) was dropped.");
            MacDialogManager.Complete(987654321, kind => new MacDialogCApi.Answer(kind, 0));
        }
    }
}
#endif
