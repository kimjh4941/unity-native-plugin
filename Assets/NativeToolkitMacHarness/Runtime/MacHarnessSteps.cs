#nullable enable

// The 1.x managers exist only for the macOS target.
#if UNITY_STANDALONE_OSX
using System;
using System.Collections;
using System.Collections.Generic;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.Notification;
using UnityEngine;

using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;
namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>What a step reads and how it reports (one item per step).</summary>
    internal sealed class MacHarnessStepContext
    {
        internal MacHarnessStepContext(MacHarnessConfig config, int generation, string source, MacHarnessLink link)
        {
            Config = config;
            Generation = generation;
            Source = source;
            Link = link;
        }

        internal MacHarnessConfig Config { get; }
        internal int Generation { get; }
        internal string Source { get; }
        internal MacHarnessLink Link { get; }
        internal string Outcome { get; private set; } = MacHarnessResults.Fail;
        internal string Detail { get; private set; } = "no-outcome";

        /// <summary>Set by a step that ends the process for the next generation (a cold start).</summary>
        internal bool HandsOver { get; set; }

        internal void Pass(string detail = "")
        {
            Outcome = MacHarnessResults.Pass;
            Detail = detail;
        }

        internal void Fail(string detail)
        {
            Outcome = MacHarnessResults.Fail;
            Detail = detail;
        }

        /// <summary>Sends a request and waits for its answer; null when none came.</summary>
        internal IEnumerator Ask(Action<string?> done, string command, params string[] args)
        {
            int number = Link.Send(command, args);
            yield return Link.Wait(number, MacHarnessProtocol.AnswerTimeoutFor(command), done);
        }

        internal static IEnumerator Until(Func<bool> condition, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }
    }

    /// <summary>
    /// The steps a run can name (VM test harness design v3, HM-4 and HM-5). Stage 2 keeps them to what proves the
    /// harness on 1.x: one per kind of system screen, the dropped connection (V-7) and the cold start (V-4).
    /// They call the public managers only; stage 3-R adds the item tables of each feature.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string AlertTitle = "NTK harness alert";
        private const string ColdSubtitle = "NtkMacTest";
        private const string ColdBody = "Cold start";

        private delegate IEnumerator Step(MacHarnessStepContext context);

        private static readonly Dictionary<string, (Step Run, bool NeedsHelper)> s_steps = BuildSteps();

        // Stage 3-R: each feature's item table adds its steps from its own file (MacHarnessSteps.<Feature>.cs).
        static partial void AddDialogRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);
        static partial void AddShareRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);
        static partial void AddClipboardRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);
        static partial void AddNotificationRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        // Stage 3-S: the switch to native-toolkit 2.0.0 (MacHarnessSteps.CApi.cs, with NTK_MAC_CABI_SWITCHED).
        static partial void AddCApiSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        private static Dictionary<string, (Step Run, bool NeedsHelper)> BuildSteps()
        {
            var steps = BaseSteps();
            AddDialogRecordSteps(steps);
            AddShareRecordSteps(steps);
            AddClipboardRecordSteps(steps);
            AddNotificationRecordSteps(steps);
            AddCApiSteps(steps);
            return steps;
        }

        private static Dictionary<string, (Step Run, bool NeedsHelper)> BaseSteps() => new()
        {
            ["ping"] = (Ping, true),
            ["dialog-alert"] = (DialogAlert, true),
            ["dialog-alert-drop"] = (DialogAlertDrop, true),
            ["dialog-alert-nogc"] = (DialogAlertNoGc, true),
            ["dialog-panel-cancel"] = (DialogPanelCancel, true),
            ["share-picker-escape"] = (SharePickerEscape, true),
            ["permission-before-allow"] = (PermissionBeforeAllow, true),
            ["permission-before-deny"] = (PermissionBeforeDeny, true),
            ["idle-300"] = (Idle300, true),
            ["permission-after"] = (PermissionAfter, false),
            ["cold-arm"] = (ColdArm, true),
            ["cold-landed"] = (ColdLanded, true),
        };

        internal static bool Exists(string name) => s_steps.ContainsKey(name);

        internal static bool NeedsHelper(string name) => s_steps.TryGetValue(name, out var step) && step.NeedsHelper;

        internal static IEnumerator Run(string name, MacHarnessStepContext context) => s_steps[name].Run(context);

        private static IEnumerator Ping(MacHarnessStepContext c)
        {
            string? answer = null;
            yield return c.Ask(a => answer = a, "ping");
            if (answer == "ok pong") c.Pass();
            else c.Fail(answer ?? "no-answer");
        }

        private static IEnumerator DialogAlert(MacHarnessStepContext c) => Alert(c, drop: false);

        /// <summary>V-7: the helper presses, then drops the connection before it answers; the answer comes from its memory.</summary>
        private static IEnumerator DialogAlertDrop(MacHarnessStepContext c) => WithoutGc(Alert(c, drop: true));

        private static IEnumerator DialogAlertNoGc(MacHarnessStepContext c) => WithoutGc(Alert(c, drop: false));

        /// <summary>
        /// 1.x's MacDialogManager hands native a closure delegate it keeps no reference to; a GC while the dialog is
        /// open loses the result (an NRE in its dispatch; the 15 VM, 2026-12-02: dialog-alert fails, the same alert
        /// with the GC off passes). The harness's dialog steps run with the GC off until Dialog moves to the C ABI
        /// (stage 3, static MonoPInvokeCallback); then this goes. dialog-alert keeps the 1.x behavior for stage 3-R.
        /// </summary>
        private static IEnumerator WithoutGc(IEnumerator step)
        {
            UnityEngine.Scripting.GarbageCollector.Mode before = UnityEngine.Scripting.GarbageCollector.GCMode;
            UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Disabled;
            try
            {
                yield return step;
            }
            finally
            {
                UnityEngine.Scripting.GarbageCollector.GCMode = before;
            }
        }

        private static IEnumerator Alert(MacHarnessStepContext c, bool drop)
        {
            if (drop)
            {
                string? armed = null;
                yield return c.Ask(a => armed = a, "fault", "drop-next");
                if (armed != "ok")
                {
                    c.Fail($"fault {armed ?? "no-answer"}");
                    yield break;
                }
            }
            int reconnects = c.Link.ReconnectCount;
            int results = 0;
            string? title = null;
            bool success = false;
            Action<string?, int, bool, bool, bool, string?> handler = (t, index, suppression, help, ok, error) =>
            {
                try
                {
                    Debug.Log($"[NTK-MAC-HARNESS] alert result arrived index={index} success={ok}");
                    results++;
                    title = t;
                    success = ok;
                }
                catch (Exception e)
                {
                    Debug.Log($"[NTK-MAC-HARNESS] alert handler threw {e}");
                }
            };
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                // D-6: the request first, then the screen, then the answer.
                int number = c.Link.Send("alert-tap", MacHarnessProtocol.Base64(AlertTitle), MacHarnessProtocol.Base64("Second"));
                MacDialogManager.Instance.ShowDialog(
                    AlertTitle, "The VM helper presses Second.",
                    new[] { new DialogButton("First", isDefault: true), new DialogButton("Second") },
                    new DialogOptions(DialogOptions.AlertStyle.Informational));
                string? answer = null;
                yield return c.Link.Wait(number, MacHarnessProtocol.ScreenAnswerTimeoutSeconds, a => answer = a);
                yield return MacHarnessStepContext.Until(() => results > 0, 10f);
                // A second press would show up as a second result.
                yield return MacHarnessStepContext.Until(() => results > 1, 2f);
                if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) c.Fail($"answer {answer ?? "none"}");
                else if (results != 1) c.Fail($"results={results}");
                else if (!success || title != "Second") c.Fail($"title={title ?? "null"} success={success}");
                else if (drop && c.Link.ReconnectCount <= reconnects) c.Fail("no-reconnect");
                else c.Pass(drop ? $"reconnects={c.Link.ReconnectCount - reconnects}" : "");
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
        }

        private static IEnumerator DialogPanelCancel(MacHarnessStepContext c) => WithoutGc(PanelCancel(c));

        private static IEnumerator PanelCancel(MacHarnessStepContext c)
        {
            int results = 0;
            bool cancelled = false;
            Action<string[]?, int, string?, bool, bool, string?> handler = (paths, count, dir, isCancelled, ok, error) =>
            {
                results++;
                cancelled = isCancelled;
            };
            MacDialogManager.Instance.FileDialogResult += handler;
            try
            {
                int number = c.Link.Send("panel-cancel");
                // Not the default null message: 1.x's native showFileDialog ends the app on a NULL message
                // ([NSString stringWithUTF8String:NULL]; the first VM run, 2026-12-02). Recorded for stage 3-R.
                MacDialogManager.Instance.ShowFileDialog("NTK harness open", "The VM helper cancels.");
                string? answer = null;
                yield return c.Link.Wait(number, MacHarnessProtocol.ScreenAnswerTimeoutSeconds, a => answer = a);
                yield return MacHarnessStepContext.Until(() => results > 0, 10f);
                if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) c.Fail($"answer {answer ?? "none"}");
                else if (results != 1 || !cancelled) c.Fail($"results={results} cancelled={cancelled}");
                else c.Pass();
            }
            finally
            {
                MacDialogManager.Instance.FileDialogResult -= handler;
            }
        }

        private static IEnumerator SharePickerEscape(MacHarnessStepContext c)
        {
            int results = 0;
            bool completed = true;
            bool success = false;
            int number = c.Link.Send("picker-escape");
            MacShareManager.Instance.Share(
                new MacShareContentPayload { items = new[] { MacShareItem.Text("NTK harness share") } },
                result =>
                {
                    results++;
                    completed = result.Completed;
                    success = result.IsSuccess;
                });
            string? answer = null;
            yield return c.Link.Wait(number, MacHarnessProtocol.ScreenAnswerTimeoutSeconds, a => answer = a);
            yield return MacHarnessStepContext.Until(() => results > 0, 10f);
            if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) c.Fail($"answer {answer ?? "none"}");
            else if (results != 1 || completed) c.Fail($"results={results} completed={completed}");
            else c.Pass($"success={success}");
        }

        /// <summary>
        /// HM-7, the run before the permission (the host reset it): the status must start as notDetermined; then the
        /// prompt is answered Allow and the status must end authorized. Any other start is a failed preparation, and
        /// nothing is asked then (implementation review v1, Codex C-3 and R-3).
        /// </summary>
        private static IEnumerator PermissionBeforeAllow(MacHarnessStepContext c) =>
            PermissionBefore(c, allow: true);

        /// <summary>HM-7 and V-5: the same with Don't Allow; the status must end denied.</summary>
        private static IEnumerator PermissionBeforeDeny(MacHarnessStepContext c) => PermissionBefore(c, allow: false);

        private static IEnumerator PermissionBefore(MacHarnessStepContext c, bool allow)
        {
            MacNotificationAuthorizationStatus? start = null;
            yield return Status(s => start = s);
            if (start != MacNotificationAuthorizationStatus.NotDetermined)
            {
                c.Fail($"start={start?.ToString() ?? "none"}");
                yield break;
            }
            int number = c.Link.Send("permission-answer", allow ? "allow" : "deny");
            bool? requested = null;
            MacNotificationManager.Instance.RequestPermission(r => requested = r.IsSuccess);
            string? answer = null;
            yield return c.Link.Wait(number, MacHarnessProtocol.ScreenAnswerTimeoutSeconds, a => answer = a);
            yield return MacHarnessStepContext.Until(() => requested.HasValue, 10f);
            MacNotificationAuthorizationStatus? end = null;
            yield return Status(s => end = s);
            if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) c.Fail($"answer {answer ?? "none"}");
            else if (end != (allow ? MacNotificationAuthorizationStatus.Authorized : MacNotificationAuthorizationStatus.Denied))
                c.Fail($"requested={requested?.ToString() ?? "none"} end={end?.ToString() ?? "none"}");
            else c.Pass();
        }

        /// <summary>
        /// V-11: the helper's one test method waits through a long quiet stretch (-test-timeouts-enabled NO), then
        /// still answers.
        /// </summary>
        private static IEnumerator Idle300(MacHarnessStepContext c)
        {
            float until = Time.realtimeSinceStartup + 300f;
            while (Time.realtimeSinceStartup < until) yield return null;
            yield return Ping(c);
        }

        /// <summary>HM-7, the run after the permission: the status must be authorized at the start.</summary>
        private static IEnumerator PermissionAfter(MacHarnessStepContext c)
        {
            MacNotificationAuthorizationStatus? status = null;
            yield return Status(s => status = s);
            if (status == MacNotificationAuthorizationStatus.Authorized) c.Pass();
            else c.Fail($"start={status?.ToString() ?? "none"}");
        }

        private static IEnumerator Status(Action<MacNotificationAuthorizationStatus?> done)
        {
            MacNotificationAuthorizationStatus? status = null;
            bool answered = false;
            MacNotificationManager.Instance.GetAuthorizationStatus(r =>
            {
                answered = true;
                status = r.IsSuccess ? MacNotificationAuthorizationStatusParser.ParseJson(r.Json) : null;
            });
            yield return MacHarnessStepContext.Until(() => answered, 10f);
            done(status);
        }

        /// <summary>
        /// V-4, generation 1: schedules a notification, asks the helper to click its banner once this process is
        /// gone, and hands over (the runner quits). The click starts the same .app as generation 2.
        /// </summary>
        private static IEnumerator ColdArm(MacHarnessStepContext c)
        {
            MacNotificationAuthorizationStatus? status = null;
            yield return Status(s => status = s);
            if (status != MacNotificationAuthorizationStatus.Authorized)
            {
                c.Fail($"permission={status?.ToString() ?? "none"}");
                yield break;
            }
            string title = $"NTK harness {c.Config.Run.Substring(0, 8)}";
            bool? scheduled = null;
            MacNotificationManager.Instance.ScheduleNotification(
                MacNotificationJsonBuilder.BuildContentJson(new NotificationContentPayload
                {
                    // The banner's label is "<app>, <title>, <subtitle>, <body>"; the helper's matching was proven
                    // with the app's name as the subtitle (native-toolkit CApiApp), so the harness does the same.
                    id = "ntk-harness-cold", title = title, subtitle = ColdSubtitle, body = ColdBody,
                }),
                MacNotificationJsonBuilder.BuildTimeIntervalTriggerJson(new TimeIntervalTriggerPayload { interval = 8 }),
                r => scheduled = r.IsSuccess);
            yield return MacHarnessStepContext.Until(() => scheduled.HasValue, 10f);
            if (scheduled != true)
            {
                c.Fail($"scheduled={scheduled?.ToString() ?? "none"}");
                yield break;
            }
            string? answer = null;
            yield return c.Ask(a => answer = a, "banner-click",
                MacHarnessProtocol.Base64(title), MacHarnessProtocol.Base64(ColdSubtitle), MacHarnessProtocol.Base64(ColdBody));
            if (answer != "ok armed")
            {
                c.Fail($"answer {answer ?? "none"}");
                yield break;
            }
            c.HandsOver = true;
            c.Pass();
        }

        /// <summary>V-4, generation 2 and later: this process was started by the click and read the saved config.</summary>
        private static IEnumerator ColdLanded(MacHarnessStepContext c)
        {
            if (c.Generation < 2) c.Fail($"gen={c.Generation}");
            else if (c.Source != "file") c.Fail($"source={c.Source}");
            else c.Pass();
            yield break;
        }
    }
}
#endif
