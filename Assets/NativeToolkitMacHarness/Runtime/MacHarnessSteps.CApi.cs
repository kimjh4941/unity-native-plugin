#nullable enable

#if UNITY_STANDALONE_OSX && NTK_MAC_CABI_SWITCHED
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The steps of the switch to native-toolkit 2.0.0 (artifact/topics/macos-c-abi-2, 3-S design v3, 1.7): the C
    /// ABI version, the notification installer, and each feature's "unavailable" results until stage 3 moves it.
    /// Unlike the 1.x record steps, these pass only when the result is the expected one.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        /// <summary>
        /// The delegate class the installer sets (native-toolkit mac/MacLibrary, NotificationDelegateProxy), as
        /// <c>object_getClassName</c> reports it: the Swift name with its module, not the mangled symbol name
        /// (seen in the VM, 2026-12-02; 3-S design v3, R-16).
        /// </summary>
        private const string InstallDelegateClass = "MacLibrary.NotificationDelegateProxy";

        /// <summary>The C# checks the record steps keep while a feature has not moved (they never reach native code).</summary>
        private static readonly HashSet<string> s_csharpOnly = new()
        {
            "md-20", "md-21", "md-21b", "md-22", "md-25",
            "ms-20", "ms-21", "ms-22", "ms-26",
            "mc-13", "mc-41", "mc-46", "mc-47", "mc-48",
        };

        static partial void AddCApiSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            // What still reaches native code, per feature that has not moved yet (stage 3 adds NTK_MAC_CABI_2_<FEATURE>).
            var unmoved = new List<string>();
#if !NTK_MAC_CABI_2_DIALOG
            unmoved.Add("md-");
            unmoved.Add("dialog-");
#endif
#if !NTK_MAC_CABI_2_SHARE
            unmoved.Add("ms-");
            unmoved.Add("share-");
#endif
#if !NTK_MAC_CABI_2_CLIPBOARD
            unmoved.Add("mc-");
#endif
#if !NTK_MAC_CABI_2_NOTIFICATION
            unmoved.Add("mn-");
            unmoved.Add("permission-");
            unmoved.Add("cold-");
            unmoved.Add("idle-");
#endif
            foreach (string name in steps.Keys.ToArray())
            {
                if (s_csharpOnly.Contains(name)) continue;
                if (unmoved.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))) steps.Remove(name);
            }

            steps["cabi-version"] = (CApiVersion, false);
            steps["cabi-install"] = (CApiInstall, false);
#if !NTK_MAC_CABI_2_DIALOG
            steps["dialog-unavailable"] = (DialogUnavailable, false);
#endif
#if !NTK_MAC_CABI_2_SHARE
            steps["share-unavailable"] = (ShareUnavailable, false);
#endif
#if !NTK_MAC_CABI_2_CLIPBOARD
            steps["clipboard-unavailable"] = (ClipboardUnavailable, false);
#endif
#if !NTK_MAC_CABI_2_NOTIFICATION
            steps["notification-unavailable"] = (NotificationUnavailable, false);
#endif
        }

        /// <summary>
        /// Front first (when the step shows something), then the step, then its `detail` against the expected one of
        /// <paramref name="table"/> (each moved feature's item table, the 2.0.0 column). A step without an entry only
        /// records.
        /// </summary>
        private static IEnumerator ExpectedDetail(Dictionary<string, string> table, MacHarnessStepContext c, string id, bool helper, IEnumerator step)
        {
            if (helper)
            {
                string? answer = null;
                yield return c.Ask(a => answer = a, "front");
                if (answer == null || !MacHarnessProtocol.IsSuccess(answer))
                {
                    c.Fail($"front {answer ?? "none"}");
                    yield break;
                }
            }
            yield return step;
            if (c.Outcome != MacHarnessResults.Pass || !table.TryGetValue(id, out string? want)) yield break;
            if (Comparable(c.Detail) != Comparable(want)) c.Fail($"got: {c.Detail} | expected: {want}");
        }

        /// <summary>Control characters as '?', as the results file writes them.</summary>
        private static string Comparable(string text) => new(text.Select(ch => char.IsControl(ch) ? '?' : ch).ToArray());

        /// <summary>Wraps every step whose name starts with <paramref name="prefix"/> in <see cref="ExpectedDetail"/>.</summary>
        private static void ExpectAll(Dictionary<string, (Step Run, bool NeedsHelper)> steps, string prefix, Dictionary<string, string> table)
        {
            foreach (string id in steps.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            {
                (Step run, bool helper) = steps[id];
                steps[id] = (c => ExpectedDetail(table, c, id, helper, run(c)), helper);
            }
        }

        private static IEnumerator CApiVersion(MacHarnessStepContext c)
        {
            uint version = MacNativeToolkitCApi.ntk_version();
            bool available = MacNativeToolkitCApi.IsAvailable;
            string detail = $"version=0x{version:X6} available={(available ? 1 : 0)}";
            if (version == 0x020000 && available) c.Pass(detail);
            else c.Fail(detail);
            yield break;
        }

        // ── The installer ────────────────────────────────────────────────────────

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr objc_getClass(string name);

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr sel_registerName(string name);

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);

        [DllImport("/usr/lib/libobjc.A.dylib")]
        private static extern IntPtr object_getClassName(IntPtr obj);

        /// <summary>
        /// The class of <c>UNUserNotificationCenter.currentNotificationCenter.delegate</c>, read through the
        /// Objective-C runtime: the installer's delegate when Main.cpp has the install block, none of it with
        /// NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL (R-16).
        /// </summary>
        private static IEnumerator CApiInstall(MacHarnessStepContext c)
        {
            IntPtr centerClass = objc_getClass("UNUserNotificationCenter");
            if (centerClass == IntPtr.Zero)
            {
                c.Fail("no-UNUserNotificationCenter");
                yield break;
            }
            IntPtr center = objc_msgSend(centerClass, sel_registerName("currentNotificationCenter"));
            IntPtr del = center == IntPtr.Zero ? IntPtr.Zero : objc_msgSend(center, sel_registerName("delegate"));
            string name = del == IntPtr.Zero ? "<none>" : Marshal.PtrToStringAnsi(object_getClassName(del)) ?? "<unnamed>";
#if NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL
            bool expected = name != InstallDelegateClass;
            string mode = "skip";
#else
            bool expected = name == InstallDelegateClass;
            string mode = "install";
#endif
            string detail = $"mode={mode} delegate={name}";
            if (expected) c.Pass(detail);
            else c.Fail(detail);
        }

        // ── Unavailable features (3-S design v3, 1.6) ────────────────────────────

        /// <summary>Waits a frame and a second for anything that would come late.</summary>
        private static IEnumerator Settle()
        {
            yield return null;
            yield return new WaitForSecondsRealtime(1f);
        }

        private static void Expect(MacHarnessStepContext c, List<string> rec, IEnumerable<string> expected)
        {
            string got = string.Join(" ", rec);
            string want = string.Join(" ", expected);
            if (got == want) c.Pass(got);
            else c.Fail($"got: {got} | expected: {want}");
        }

        private static IEnumerator DialogUnavailable(MacHarnessStepContext c)
        {
            const string message = "Dialog is not available yet on this build.";
            var d = MacDialogManager.Instance;
            var rec = new List<string>();
            bool inCall = false;
            string Where() => inCall ? "in-call" : "late";
            string Panel(string kind, string[]? paths, int count, string? dir, bool cancelled, bool ok, string? error) =>
                $"[{kind} {Where()} paths={(paths == null ? "<null>" : paths.Length.ToString())} count={count} dir={dir ?? "<null>"} cancelled={(cancelled ? 1 : 0)} success={(ok ? 1 : 0)} error={error ?? "<null>"}]";
            Action<string?, int, bool, bool, bool, string?> alert = (t, i, s, h, ok, e) =>
                rec.Add($"[alert {Where()} title={t ?? "<null>"} index={i} suppression={(s ? 1 : 0)} help={(h ? 1 : 0)} success={(ok ? 1 : 0)} error={e ?? "<null>"}]");
            Action<string[]?, int, string?, bool, bool, string?> file = (p, n, dir, x, ok, e) => rec.Add(Panel("file", p, n, dir, x, ok, e));
            Action<string[]?, int, string?, bool, bool, string?> files = (p, n, dir, x, ok, e) => rec.Add(Panel("files", p, n, dir, x, ok, e));
            Action<string[]?, int, string?, bool, bool, string?> folder = (p, n, dir, x, ok, e) => rec.Add(Panel("folder", p, n, dir, x, ok, e));
            Action<string[]?, int, string?, bool, bool, string?> folders = (p, n, dir, x, ok, e) => rec.Add(Panel("folders", p, n, dir, x, ok, e));
            Action<string?, int, string?, bool, bool, string?> save = (p, n, dir, x, ok, e) =>
                rec.Add($"[save {Where()} path={p ?? "<null>"} count={n} dir={dir ?? "<null>"} cancelled={(x ? 1 : 0)} success={(ok ? 1 : 0)} error={e ?? "<null>"}]");
            d.AlertDialogResult += alert;
            d.FileDialogResult += file;
            d.MultiFileDialogResult += files;
            d.FolderDialogResult += folder;
            d.MultiFolderDialogResult += folders;
            d.SaveFileDialogResult += save;
            try
            {
                inCall = true;
                d.ShowDialog("NTK unavailable", "message", Buttons(("OK", true)), Info());
                d.ShowFileDialog("NTK unavailable", "message", new[] { "public.text" });
                d.ShowMultiFileDialog("NTK unavailable", "message");
                d.ShowFolderDialog("NTK unavailable", "message");
                d.ShowMultiFolderDialog("NTK unavailable", "message");
                d.ShowSaveFileDialog("NTK unavailable", "message", "name.txt");
                inCall = false;
                yield return Settle();
            }
            finally
            {
                d.AlertDialogResult -= alert;
                d.FileDialogResult -= file;
                d.MultiFileDialogResult -= files;
                d.FolderDialogResult -= folder;
                d.MultiFolderDialogResult -= folders;
                d.SaveFileDialogResult -= save;
            }
            string panel = $"paths=<null> count=-1 dir=<null> cancelled=0 success=0 error={message}]";
            Expect(c, rec, new[]
            {
                $"[alert in-call title=<null> index=-1 suppression=0 help=0 success=0 error={message}]",
                "[file in-call " + panel,
                "[files in-call " + panel,
                "[folder in-call " + panel,
                "[folders in-call " + panel,
                $"[save in-call path=<null> count=-1 dir=<null> cancelled=0 success=0 error={message}]",
            });
        }

        private static IEnumerator ShareUnavailable(MacHarnessStepContext c)
        {
            const string message = "macOS share is only available on a macOS Standalone player.";
            var rec = new List<string>();
            int callFrame = Time.frameCount;
            string When() => Time.frameCount > callFrame ? "late" : "in-frame";
            string Entry(string who, MacShareResult r) =>
                $"[{who} {When()} op={r.Operation} success={(r.IsSuccess ? 1 : 0)} error={r.ErrorMessage ?? "<null>"}]";
            Action<MacShareResult> evt = r => rec.Add(Entry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                MacShareManager.Instance.Share(Text(), r => rec.Add(Entry("call", r)));
                MacShareManager.Instance.ShareViaService(MacShareServiceNames.MailCompose, Text(), r => rec.Add(Entry("call", r)));
                rec.Add($"[returned entries={rec.Count}]");
                yield return Settle();
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Expect(c, rec, new[]
            {
                "[returned entries=0]",
                $"[event late op={MacShareManager.OperationShare} success=0 error={message}]",
                $"[call late op={MacShareManager.OperationShare} success=0 error={message}]",
                $"[event late op={MacShareManager.OperationShareViaService} success=0 error={message}]",
                $"[call late op={MacShareManager.OperationShareViaService} success=0 error={message}]",
            });
        }

        private static IEnumerator ClipboardUnavailable(MacHarnessStepContext c)
        {
            var cb = MacClipboardManager.Instance;
            var rec = new List<string>();
            int callFrame = Time.frameCount;
            string When() => Time.frameCount > callFrame ? "late" : "in-frame";
            string Error(MacClipboardErrorInfo? e) =>
                e.HasValue ? $"code={e.Value.Code} only-player={(e.Value.Message.EndsWith(" is only available on a macOS Standalone player.", StringComparison.Ordinal) ? 1 : 0)}" : "code=<none>";
            Action<MacClipboardOwnershipResult> owned = r => rec.Add($"[ownership-event {When()} success={(r.IsSuccess ? 1 : 0)} {Error(r.Error)}]");
            Action<MacClipboardReadResult> read = r => rec.Add($"[read-event {When()} success={(r.IsSuccess ? 1 : 0)} {Error(r.Error)}]");
            cb.OwnershipChanged += owned;
            cb.ReadCompleted += read;
            try
            {
                cb.Copy(MacClipboardContent.PlainText("NTK unavailable"), null, null,
                    r => rec.Add($"[copy-call {When()} success={(r.IsSuccess ? 1 : 0)} {Error(r.Error)}]"));
                cb.Read(null, r => rec.Add($"[read-call {When()} success={(r.IsSuccess ? 1 : 0)} {Error(r.Error)}]"));
                rec.Add($"[returned entries={rec.Count}]");
                yield return Settle();
            }
            finally
            {
                cb.OwnershipChanged -= owned;
                cb.ReadCompleted -= read;
            }
            const string unavailable = "success=0 code=9002 only-player=1]";
            Expect(c, rec, new[]
            {
                "[returned entries=0]",
                "[ownership-event late " + unavailable,
                "[copy-call late " + unavailable,
                "[read-event late " + unavailable,
                "[read-call late " + unavailable,
            });
        }

        /// <summary>
        /// The twelve APIs that return a result (3-S design v3, 1.6): nothing within the call; on a later frame the
        /// callback, then the event for the eight that return a <see cref="MacNotificationResult"/> (also without a
        /// callback); <c>HasPermission</c> false and the JSON ones without an event; a callback that calls again gets
        /// its result on a later frame (Codex C-1).
        /// </summary>
        private static IEnumerator NotificationUnavailable(MacHarnessStepContext c)
        {
            const string message = "Notification is not available yet on this build.";
            var n = MacNotificationManager.Instance;
            var rec = new List<string>();
            int callFrame = Time.frameCount;
            int againFrame = -1;
            string When() => Time.frameCount > callFrame ? "late" : "in-frame";
            string Simple(string who, MacNotificationResult r) =>
                $"[{who} {When()} op={r.Operation} success={(r.IsSuccess ? 1 : 0)} code={r.ErrorCode} error={r.ErrorMessage ?? "<null>"}]";
            string Json(MacNotificationJsonResult r) =>
                $"[json {When()} op={r.Operation} success={(r.IsSuccess ? 1 : 0)} code={r.ErrorCode} error={r.ErrorMessage ?? "<null>"}]";
            Action<MacNotificationResult> evt = r => rec.Add(Simple("event", r));
            n.NotificationOperationCompleted += evt;
            try
            {
                n.RequestPermission(r => rec.Add(Simple("call", r)));
                n.OpenSettings(r => rec.Add(Simple("call", r)));
                n.ShowNotification("{}", null, r => rec.Add(Simple("call", r)));
                n.ScheduleNotification("{}", "{}", r => rec.Add(Simple("call", r)));
                n.UpdateNotification("ntk", "{}", null, r => rec.Add(Simple("call", r)));
                n.RegisterCategory("{}", r => rec.Add(Simple("call", r)));
                n.RemoveCategory("ntk", r => rec.Add(Simple("call", r)));
                n.SetBadgeCount(1, r => rec.Add(Simple("call", r)));
                n.SetBadgeCount(0);
                n.HasPermission(granted => rec.Add($"[has-permission {When()} {(granted ? 1 : 0)}]"));
                n.GetAuthorizationStatus(r => rec.Add(Json(r)));
                n.GetScheduledNotifications(r => rec.Add(Json(r)));
                n.GetDeliveredNotifications(r => rec.Add(Json(r)));
                n.CancelNotification("ntk");
                n.CancelAllNotifications();
                n.CancelScheduledNotification("ntk");
                n.CancelAllScheduledNotifications();
                n.RemoveDeliveredNotification("ntk");
                n.RemoveAllDeliveredNotifications();
                rec.Add($"[returned entries={rec.Count}]");
                yield return Settle();

                // The callback calls the same API again: the second result waits for a later frame.
                int firstFrame = -1;
                n.RequestPermission(_ =>
                {
                    firstFrame = Time.frameCount;
                    n.RequestPermission(_ => againFrame = Time.frameCount);
                });
                yield return MacHarnessStepContext.Until(() => againFrame >= 0, 5f);
                rec.Add($"[again {(firstFrame >= 0 && againFrame > firstFrame ? "next-frame" : $"first={firstFrame} again={againFrame}")}]");
                yield return Settle();
            }
            finally
            {
                n.NotificationOperationCompleted -= evt;
            }

            var expected = new List<string> { "[returned entries=0]" };
            foreach (string op in new[]
                     {
                         MacNotificationManager.OperationRequestPermission, MacNotificationManager.OperationOpenSettings,
                         MacNotificationManager.OperationShow, MacNotificationManager.OperationSchedule,
                         MacNotificationManager.OperationUpdate, MacNotificationManager.OperationRegisterCategory,
                         MacNotificationManager.OperationRemoveCategory, MacNotificationManager.OperationSetBadgeCount,
                     })
            {
                expected.Add($"[call late op={op} success=0 code=-1 error={message}]");
                expected.Add($"[event late op={op} success=0 code=-1 error={message}]");
            }
            expected.Add($"[event late op={MacNotificationManager.OperationSetBadgeCount} success=0 code=-1 error={message}]");
            expected.Add("[has-permission late 0]");
            foreach (string op in new[]
                     {
                         MacNotificationManager.OperationGetAuthorizationStatus, MacNotificationManager.OperationGetScheduled,
                         MacNotificationManager.OperationGetDelivered,
                     })
                expected.Add($"[json late op={op} success=0 code=-1 error={message}]");
            // The two RequestPermission calls of the re-entrancy check raise the event too.
            expected.Add($"[event late op={MacNotificationManager.OperationRequestPermission} success=0 code=-1 error={message}]");
            expected.Add($"[event late op={MacNotificationManager.OperationRequestPermission} success=0 code=-1 error={message}]");
            expected.Add("[again next-frame]");

            // The re-entrancy events are recorded while it runs, before "[again …]".
            Expect(c, rec, expected);
        }
    }
}
#endif
