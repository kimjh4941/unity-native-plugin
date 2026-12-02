#nullable enable

// The 1.x managers exist only for the macOS target.
#if UNITY_STANDALONE_OSX
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JonghyunKim.NativeToolkit.Runtime.Common;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The Dialog item table of stage 3-R (artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md):
    /// each step records what the manager reports in the table's `detail` form. A record step passes when its
    /// scenario ran through (the helper answered, the waits ended); what 1.x reported is the `detail`, compared
    /// with the table by hand. It fails only when the harness could not run the scenario.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const float CountWaitSeconds = 3f;

        static partial void AddDialogRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            // Alerts (table section 1). 1.x loses dialog results to the GC (K-1): GC off but in MD-30.
            steps["md-1"] = (c => DialogGc(AlertRecord(c, "NTK MD-1", Buttons(("OK", true), ("Cancel", false)), Info(), Tap("OK"))), true);
            steps["md-2"] = (c => DialogGc(AlertRecord(c, "NTK MD-2", Buttons(("OK", true), ("Cancel", false)), Info(), Tap("Cancel"))), true);
            steps["md-3"] = (c => DialogGc(AlertRecord(c, "NTK MD-3", Buttons(("A", true), ("B", false), ("C", false)),
                new DialogOptions(DialogOptions.AlertStyle.Warning), Tap("C"))), true);
            steps["md-4"] = (c => DialogGc(AlertRecord(c, "NTK MD-4",
                new[] { new DialogButton("OK", true), new DialogButton("Esc", false, "\u001b") },
                new DialogOptions(DialogOptions.AlertStyle.Critical),
#if NTK_MAC_CABI_2_DIALOG
                // The explicit Escape key equivalent, pressed as a key (implementation review v1, Codex C-6).
                KeyThenTap("escape", "Esc"))), true);
#else
                Tap("Esc"))), true);
#endif
            steps["md-4b"] = (c => DialogGc(AlertRecord(c, "NTK MD-4b", Buttons(("OK", true), ("Cancel", false)), Info(),
                KeyThenTap("escape", "Cancel"))), true);
            steps["md-4c"] = (c => DialogGc(AlertRecord(c, "NTK MD-4c", Buttons(("Yes", false), ("No", false)), Info(),
                KeyThenTap("return", "No"))), true);
            steps["md-5"] = (c => DialogGc(AlertRecord(c, "NTK MD-5", Buttons(("OK", true)),
                new DialogOptions(DialogOptions.AlertStyle.Informational, showsSuppressionButton: true, suppressionButtonTitle: "Don't ask"),
                (text, rec) => Seq(Helper(rec, "alert-check", B64(text), B64("Don't ask")), Helper(rec, "alert-tap", B64(text), B64("OK"))))), true);
            steps["md-5b"] = (c => DialogGc(AlertRecord(c, "NTK MD-5b", Buttons(("OK", true)),
                new DialogOptions(DialogOptions.AlertStyle.Informational, showsSuppressionButton: false, suppressionButtonTitle: "Don't ask"),
                Tap("OK"))), true);
            steps["md-6"] = (c => DialogGc(AlertRecord(c, "NTK MD-6", Buttons(("OK", true)),
                new DialogOptions(DialogOptions.AlertStyle.Informational, showsHelp: true),
                (text, rec) => Seq(Helper(rec, "alert-help", B64(text)), Helper(rec, "alert-help", B64(text)),
                    Helper(rec, "alert-tap", B64(text), B64("OK"))))), true);
            steps["md-7"] = (c => DialogGc(AlertRecord(c, "NTK MD-7", Buttons(("OK", true)),
                new DialogOptions(DialogOptions.AlertStyle.Informational,
                    icon: new IconConfiguration(IconConfiguration.IconType.SystemSymbol, "star.fill", IconConfiguration.RenderingMode.Hierarchical)),
                Tap("OK"))), true);
            steps["md-8"] = (c => DialogGc(TwoAlerts(c, sameFrame: true)), true);
            steps["md-8b"] = (c => DialogGc(TwoAlerts(c, sameFrame: false)), true);
            steps["md-9"] = (c => DialogGc(AlertFromBackground(c)), true);
            steps["md-9b"] = (c => DialogGc(AlertThenStatus(c)), true);
            steps["md-30"] = (c => AlertRecord(c, "NTK MD-30", Buttons(("OK", true), ("Cancel", false)), Info(), Tap("OK")), true);

            // Panels (table section 2).
            steps["md-10"] = (c => DialogGc(PanelRecord(c, PanelKind.File, null, fx => Helper1("panel-cancel"))), true);
            steps["md-11"] = (c => DialogGc(PanelRecord(c, PanelKind.File, null, fx => Helper1("panel-choose", B64(fx), B64("a.txt")))), true);
            steps["md-12"] = (c => DialogGc(PanelRecord(c, PanelKind.File, new[] { "txt" }, fx => Helper1("panel-choose", B64(fx), B64("a.txt")))), true);
            steps["md-13"] = (c => DialogGc(PanelRecord(c, PanelKind.File, new[] { "txt" },
                fx => Seq2(("panel-disabled", new[] { B64(fx), B64("pic.png") }), ("panel-cancel", Array.Empty<string>())))), true);
            steps["md-14"] = (c => DialogGc(PanelRecord(c, PanelKind.MultiFile, null, fx => Helper1("panel-choose-many", B64(fx), B64("a.txt,b.txt")))), true);
            steps["md-15"] = (c => DialogGc(PanelRecord(c, PanelKind.Folder, null, fx => Helper1("panel-choose", B64(fx), B64("dirA")))), true);
            steps["md-16"] = (c => DialogGc(PanelRecord(c, PanelKind.MultiFolder, null, fx => Helper1("panel-choose-many", B64(fx), B64("dirA,dirB")))), true);
            steps["md-17"] = (c => DialogGc(PanelRecord(c, PanelKind.Folder, null, fx => Helper1("panel-cancel"))), true);
            steps["md-18"] = (c => DialogGc(PanelRecord(c, PanelKind.Save, null, fx => Helper1("panel-confirm"))), true);
            steps["md-19"] = (c => DialogGc(PanelRecord(c, PanelKind.Save, null, fx => Helper1("panel-cancel"))), true);
            steps["md-26"] = (c => DialogGc(PanelRecord(c, PanelKind.File, null, fx => Helper1("panel-cancel"), emptyDirectory: true)), true);
            steps["md-26s"] = (c => DialogGc(PanelRecord(c, PanelKind.Save, null, fx => Helper1("panel-cancel"), emptyDirectory: true)), true);

            // Checks without a screen, and the ones a check does not stop (table section 3).
            steps["md-20"] = (c => DialogGc(EmptyTitles(c)), false);
            steps["md-21"] = (c => DialogGc(AlertRecord(c, "NTK MD-21", Array.Empty<DialogButton>(), Info(), null)), false);
            steps["md-21b"] = (c => DialogGc(NullButtons(c)), false);
            steps["md-22"] = (c => DialogGc(AlertRecord(c, "NTK MD-22", Buttons(("A", true), ("B", true)), Info(), null)), false);
            steps["md-23"] = (c => DialogGc(AlertRecord(c, "NTK MD-23", Buttons(("OK", true)), null!, Tap("OK"))), true);
            steps["md-24"] = (c => DialogGc(AlertRecord(c, "NTK MD-24", Buttons(("OK", true)),
                new DialogOptions(DialogOptions.AlertStyle.Informational,
                    icon: new IconConfiguration(IconConfiguration.IconType.SystemSymbol, "", IconConfiguration.RenderingMode.Hierarchical)),
                null)), false);
            steps["md-25"] = (c => DialogGc(NullContentTypes(c)), false);
            steps["md-27"] = (c => DialogGc(AlertRecord(c, "NTK MD-27",
                new[] { new DialogButton("A", true), new DialogButton(null!, false), new DialogButton("C", false) }, Info(), Tap("C"))), true);

            // native-toolkit 2.0.0 (artifact/macos/dialog, C ABI design v3): the new items and the expected `detail`.
            AddDialog2Steps(steps);
        }

        static partial void AddDialog2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        /// <summary>1.x loses results to the GC (K-1), so its steps run with the GC off; 2.0.0 keeps its delegates (D-2).</summary>
        private static IEnumerator DialogGc(IEnumerator steps)
        {
#if NTK_MAC_CABI_2_DIALOG
            return steps;
#else
            return WithoutGc(steps);
#endif
        }

        // --- Alerts ------------------------------------------------------------------------------------------------

        private delegate IEnumerator HelperScript(string text, List<string> record);

        private static DialogButton[] Buttons(params (string Title, bool IsDefault)[] buttons) =>
            buttons.Select(b => new DialogButton(b.Title, b.IsDefault)).ToArray();

        private static DialogOptions Info() => new(DialogOptions.AlertStyle.Informational);

        private static HelperScript Tap(string button) =>
            (text, rec) => Helper(rec, "alert-tap", B64(text), B64(button));

        /// <summary>Presses a key; when the alert stayed open (`ok open`), presses the button. Records the key's effect first.</summary>
        private static HelperScript KeyThenTap(string key, string button) => (text, rec) => KeyThenTapRun(text, rec, key, button);

        private static IEnumerator KeyThenTapRun(string text, List<string> rec, string key, string button)
        {
            string? answer = null;
            yield return s_current!.Ask(a => answer = a, "alert-key", B64(text), key);
            rec.Insert(0, $"{key}-closed={(answer == "ok closed" ? 1 : 0)}");
            if (answer == "ok open") yield return Helper(rec, "alert-tap", B64(text), B64(button));
            else if (answer != "ok closed") rec.Add($"helper alert-key {answer ?? "none"}");
        }

        private static IEnumerator Seq(params IEnumerator[] parts)
        {
            foreach (IEnumerator part in parts) yield return part;
        }

        // The step's context for the helper scripts (one step runs at a time).
        private static MacHarnessStepContext? s_current;

        /// <summary>Asks the helper; a non-ok answer is written into the record (and fails the step).</summary>
        private static IEnumerator Helper(List<string> rec, string command, params string[] args)
        {
            string? answer = null;
            yield return s_current!.Ask(a => answer = a, command, args);
            if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) rec.Add($"helper {command} {answer ?? "none"}");
            else if (answer != "ok") rec.Add($"helper {command} {answer}");
        }

        private static string B64(string text) => MacHarnessProtocol.Base64(text);

        private static string AlertEntry(string? title, int index, bool suppression, bool help, bool ok, string? error) =>
            $"[title={Value(title)} index={index} suppression={(suppression ? 1 : 0)} help={(help ? 1 : 0)} success={(ok ? 1 : 0)} error={Value(error)}]";

        private static string Value(string? value) => value == null ? "<null>" : value.Length == 0 ? "\"\"" : value;

        /// <summary>
        /// Shows one alert (the message text is the ID), runs the helper script, waits 3 s, and records every
        /// AlertDialogResult in order. A null script means no helper (the alert must not appear or closes itself).
        /// </summary>
        private static IEnumerator AlertRecord(MacHarnessStepContext c, string text, DialogButton[] buttons, DialogOptions options,
            HelperScript? script)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> handler = (t, i, s, h, ok, e) => rec.Add(AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                try
                {
                    MacDialogManager.Instance.ShowDialog(text, "m", buttons, options);
                }
                catch (Exception e)
                {
                    rec.Add($"[threw {e.GetType().Name}]");
                }
                if (script != null) yield return script(text, rec);
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
            Record(c, rec);
        }

        private static IEnumerator TwoAlerts(MacHarnessStepContext c, bool sameFrame)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> handler = (t, i, s, h, ok, e) => rec.Add(AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                string a = sameFrame ? "NTK MD-8a" : "NTK MD-8b-a";
                string b = sameFrame ? "NTK MD-8b" : "NTK MD-8b-b";
                MacDialogManager.Instance.ShowDialog(a, "m", Buttons(("OK-a", true)), Info());
                if (!sameFrame) yield return Wait(1f);
                MacDialogManager.Instance.ShowDialog(b, "m", Buttons(("OK-b", true)), Info());
                // While a is shown, b is not (1.x: one runModal after the other on the main queue).
                string? absent = null;
                yield return c.Ask(x => absent = x, "alert-absent", "1000", B64(b));
                rec.Add($"b-while-a={(absent == "ok" ? "absent" : "shown")}");
                yield return Helper(rec, "alert-tap", B64(a), B64("OK-a"));
                yield return Helper(rec, "alert-tap", B64(b), B64("OK-b"));
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
            Record(c, rec);
        }

        private static IEnumerator AlertFromBackground(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> handler = (t, i, s, h, ok, e) => rec.Add(AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                yield return Helper(rec, "background");
                MacDialogManager.Instance.ShowDialog("NTK MD-9", "m", Buttons(("OK", true)), Info());
                yield return Wait(CountWaitSeconds);
                string? absent = null;
                yield return c.Ask(x => absent = x, "alert-absent", "500", B64("NTK MD-9"));
                rec.Add($"alert={(absent == "ok" ? "absent" : "shown")}");
                // Always back to the front (C2-1), then close the alert when it is there.
                yield return Helper(rec, "front");
                if (absent != "ok") yield return Helper(rec, "alert-tap", B64("NTK MD-9"), B64("OK"));
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
            Record(c, rec);
        }

        private static IEnumerator AlertThenStatus(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> handler = (t, i, s, h, ok, e) => rec.Add("alert" + AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                MacDialogManager.Instance.ShowDialog("NTK MD-9b", "m", Buttons(("OK", true)), Info());
                yield return Wait(1f);
                MacNotificationManager.Instance.GetAuthorizationStatus(r => rec.Add($"status[success={(r.IsSuccess ? 1 : 0)}]"));
                yield return Wait(3f);
                yield return Helper(rec, "alert-tap", B64("NTK MD-9b"), B64("OK"));
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
            Record(c, rec);
        }

        private static IEnumerator EmptyTitles(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            var m = MacDialogManager.Instance;
            Action<string?, int, bool, bool, bool, string?> alert = (t, i, s, h, ok, e) => rec.Add("alert" + AlertEntry(t, i, s, h, ok, e));
            Action<string[]?, int, string?, bool, bool, string?> file = (p, n, d, x, ok, e) => rec.Add("file" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string[]?, int, string?, bool, bool, string?> multiFile = (p, n, d, x, ok, e) => rec.Add("multi-file" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string[]?, int, string?, bool, bool, string?> folder = (p, n, d, x, ok, e) => rec.Add("folder" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string[]?, int, string?, bool, bool, string?> multiFolder = (p, n, d, x, ok, e) => rec.Add("multi-folder" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string?, int, string?, bool, bool, string?> save = (p, n, d, x, ok, e) => rec.Add("save" + PanelEntry(p == null ? null : new[] { p }, n, d, x, ok, e, null));
            m.AlertDialogResult += alert; m.FileDialogResult += file; m.MultiFileDialogResult += multiFile;
            m.FolderDialogResult += folder; m.MultiFolderDialogResult += multiFolder; m.SaveFileDialogResult += save;
            try
            {
                m.ShowDialog("", "m", Buttons(("OK", true)), Info());
                m.ShowFileDialog("", "m");
                m.ShowMultiFileDialog("", "m");
                m.ShowFolderDialog("", "m");
                m.ShowMultiFolderDialog("", "m");
                m.ShowSaveFileDialog("", "m", "out.txt");
                rec.Add($"in-call={rec.Count}");
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                m.AlertDialogResult -= alert; m.FileDialogResult -= file; m.MultiFileDialogResult -= multiFile;
                m.FolderDialogResult -= folder; m.MultiFolderDialogResult -= multiFolder; m.SaveFileDialogResult -= save;
            }
            Record(c, rec);
        }

        private static IEnumerator NullButtons(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> handler = (t, i, s, h, ok, e) => rec.Add(AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += handler;
            try
            {
                try
                {
                    MacDialogManager.Instance.ShowDialog("NTK MD-21b", "m", null!, Info());
                }
                catch (Exception e)
                {
                    rec.Add($"[threw {e.GetType().Name}]");
                }
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= handler;
            }
            Record(c, rec);
        }

        private static IEnumerator NullContentTypes(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            var m = MacDialogManager.Instance;
            Action<string[]?, int, string?, bool, bool, string?> file = (p, n, d, x, ok, e) => rec.Add("file" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string[]?, int, string?, bool, bool, string?> multiFile = (p, n, d, x, ok, e) => rec.Add("multi-file" + PanelEntry(p, n, d, x, ok, e, null));
            Action<string?, int, string?, bool, bool, string?> save = (p, n, d, x, ok, e) => rec.Add("save" + PanelEntry(p == null ? null : new[] { p }, n, d, x, ok, e, null));
            m.FileDialogResult += file; m.MultiFileDialogResult += multiFile; m.SaveFileDialogResult += save;
            try
            {
                string[] types = { "txt", null! };
                m.ShowFileDialog("NTK MD-25", "m", types);
                m.ShowMultiFileDialog("NTK MD-25m", "m", types);
                m.ShowSaveFileDialog("NTK MD-25s", "m", "out.txt", types);
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                m.FileDialogResult -= file; m.MultiFileDialogResult -= multiFile; m.SaveFileDialogResult -= save;
            }
            Record(c, rec);
        }

        // --- Panels ------------------------------------------------------------------------------------------------

        private enum PanelKind { File, MultiFile, Folder, MultiFolder, Save }

        private static IEnumerator Helper1(string command, params string[] args) => Helper(s_record!, command, args);

        private static IEnumerator Seq2(params (string Command, string[] Args)[] calls)
        {
            foreach (var call in calls) yield return Helper(s_record!, call.Command, call.Args);
        }

        private static List<string>? s_record;

        /// <summary>The path relative to the fixture (`/tmp/` read as `/private/tmp/`), `.` for the fixture, `&lt;outside&gt;` otherwise.</summary>
        private static string Relative(string? path, string? fixture)
        {
            if (path == null) return "<null>";
            if (path.Length == 0) return "\"\"";
            if (fixture == null) return "<outside>";
            string p = path.TrimEnd('/');
            if (p.StartsWith("/tmp/", StringComparison.Ordinal)) p = "/private" + p;
            if (p == fixture) return ".";
            return p.StartsWith(fixture + "/", StringComparison.Ordinal) ? p.Substring(fixture.Length + 1) : "<outside>";
        }

        private static string PanelEntry(string[]? paths, int count, string? dir, bool cancelled, bool ok, string? error, string? fixture)
        {
            string list = paths == null ? "<null>" : string.Join(",", paths.Select(p => Relative(p, fixture)).OrderBy(p => p, StringComparer.Ordinal));
            return $"[count={count} paths={list} dir={Relative(dir, fixture)} cancelled={(cancelled ? 1 : 0)} success={(ok ? 1 : 0)} error={Value(error)}]";
        }

        private static IEnumerator PanelRecord(MacHarnessStepContext c, PanelKind kind, string[]? types, Func<string, IEnumerator> script,
            bool emptyDirectory = false, string? message = "m", string? saveName = "out.txt", Func<List<string>, IEnumerator>? before = null)
        {
            s_current = c;
            string? fixture = c.Config.Fixture;
            if (fixture == null)
            {
                c.Fail("no-fixture");
                yield break;
            }
            var rec = new List<string>();
            s_record = rec;
            var m = MacDialogManager.Instance;
            // Each event writes its name (design v3, R-6), so a result raised on the wrong event is seen.
            Action<string[]?, int, string?, bool, bool, string?> file = (p, n, d, x, ok, e) => rec.Add("file" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> multiFile = (p, n, d, x, ok, e) => rec.Add("multi-file" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> folder = (p, n, d, x, ok, e) => rec.Add("folder" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> multiFolder = (p, n, d, x, ok, e) => rec.Add("multi-folder" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string?, int, string?, bool, bool, string?> save = (p, n, d, x, ok, e) => rec.Add("save" + PanelEntry(p == null ? null : new[] { p }, n, d, x, ok, e, fixture));
            m.FileDialogResult += file; m.MultiFileDialogResult += multiFile; m.FolderDialogResult += folder;
            m.MultiFolderDialogResult += multiFolder; m.SaveFileDialogResult += save;
            try
            {
                string directory = emptyDirectory ? "" : fixture;
                string title = $"NTK {kind}";
                if (before != null) yield return before(rec);
                switch (kind)
                {
                    case PanelKind.File: m.ShowFileDialog(title, message, types, directory); break;
                    case PanelKind.MultiFile: m.ShowMultiFileDialog(title, message, types, directory); break;
                    case PanelKind.Folder: m.ShowFolderDialog(title, message, directory); break;
                    case PanelKind.MultiFolder: m.ShowMultiFolderDialog(title, message, directory); break;
                    case PanelKind.Save: m.ShowSaveFileDialog(title, message, saveName, types, directory); break;
                }
                yield return script(fixture);
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                m.FileDialogResult -= file; m.MultiFileDialogResult -= multiFile; m.FolderDialogResult -= folder;
                m.MultiFolderDialogResult -= multiFolder; m.SaveFileDialogResult -= save;
                s_record = null;
            }
            Record(c, rec);
        }

        // --- Common ------------------------------------------------------------------------------------------------

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        /// <summary>Pass with the record, or fail when a helper command did not answer ok (the scenario did not run).</summary>
        private static void Record(MacHarnessStepContext c, List<string> rec)
        {
            string detail = string.Join(" ", rec);
            bool harnessProblem = rec.Any(r => r.StartsWith("helper ", StringComparison.Ordinal) && !r.StartsWith("helper alert-key ok", StringComparison.Ordinal)
                && (r.Contains(" fail ") || r.EndsWith(" none", StringComparison.Ordinal)));
            if (harnessProblem) c.Fail(detail);
            else c.Pass(detail);
        }
    }
}
#endif
