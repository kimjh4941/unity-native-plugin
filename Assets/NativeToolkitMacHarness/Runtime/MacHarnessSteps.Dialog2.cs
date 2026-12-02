#nullable enable

#if UNITY_STANDALONE_OSX && NTK_MAC_CABI_2_DIALOG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// Dialog on native-toolkit 2.0.0 (artifact/macos/dialog, C ABI design v3, 4; item table v4): the items 2.0.0 adds,
    /// and the expected `detail` of every item, compared in full. A step passes only when its `detail` is the
    /// expected one (MD-8b and MD-9b only record). Each step that shows something brings the player to the front
    /// first: 2.0.0 shows a dialog only while the app is in front (F-5, R2-6).
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string Ok = "suppression=0 help=0 success=1 error=<null>]";
        private const string PanelCancelled = "[count=-1 paths=<null> dir=<null> cancelled=1 success=1 error=<null>]";

        /// <summary>The expected `detail` of each item (item table v4, the 2.0.0 column).</summary>
        private static readonly Dictionary<string, string> s_dialogExpected = new()
        {
            ["md-1"] = "[title=OK index=0 " + Ok,
            ["md-2"] = "[title=Cancel index=1 " + Ok,
            ["md-3"] = "[title=C index=2 " + Ok,
            ["md-4"] = "escape-closed=1 [title=Esc index=1 " + Ok,
            ["md-4b"] = "escape-closed=1 [title=Cancel index=1 " + Ok,
            ["md-4c"] = "return-closed=1 [title=Yes index=0 " + Ok,
            ["md-4d"] = "return-closed=1 [title=OK index=1 " + Ok,
            ["md-5"] = "[title=OK index=0 suppression=1 help=0 success=1 error=<null>]",
            ["md-5b"] = "[title=OK index=0 " + Ok,
            ["md-6"] = "[title=<null> index=-1 suppression=0 help=1 success=1 error=<null>] [title=<null> index=-1 suppression=0 help=1 success=1 error=<null>] [title=OK index=0 " + Ok,
            ["md-7"] = "[title=OK index=0 " + Ok,
            ["md-8"] = "b-while-a=absent [title=OK-a index=0 " + Ok + " [title=OK-b index=0 " + Ok,
            ["md-9"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=Failed to showDialog: the app is not in the foreground.] alert=absent",
            ["md-9p"] = "file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Failed to showFileDialog: the app is not in the foreground.]",
            ["md-10"] = "file" + PanelCancelled,
            ["md-11"] = "file[count=1 paths=a.txt dir=. cancelled=0 success=1 error=<null>]",
            ["md-12"] = "file[count=1 paths=a.txt dir=. cancelled=0 success=1 error=<null>]",
            ["md-13"] = "helper panel-disabled ok disabled file" + PanelCancelled,
            ["md-14"] = "multi-file[count=2 paths=a.txt,b.txt dir=. cancelled=0 success=1 error=<null>]",
            ["md-15"] = "folder[count=1 paths=dirA dir=dirA cancelled=0 success=1 error=<null>]",
            ["md-16"] = "multi-folder[count=2 paths=dirA,dirB dir=. cancelled=0 success=1 error=<null>]",
            ["md-17"] = "folder" + PanelCancelled,
            ["md-18"] = "save[count=1 paths=out.txt dir=. cancelled=0 success=1 error=<null>]",
            ["md-19"] = "save" + PanelCancelled,
            ["md-26"] = "file" + PanelCancelled,
            ["md-26s"] = "save" + PanelCancelled,
            ["md-20"] = "alert[title=<null> index=-1 suppression=0 help=0 success=0 error=Title cannot be null or empty.] " +
                        "file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Title cannot be null or empty.] " +
                        "multi-file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Title cannot be null or empty.] " +
                        "folder[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Title cannot be null or empty.] " +
                        "multi-folder[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Title cannot be null or empty.] " +
                        "save[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Title cannot be null or empty.] in-call=6",
            ["md-21"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=No buttons provided for the dialog.]",
            ["md-21b"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=No buttons provided for the dialog.]",
            ["md-22"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=Multiple default buttons provided for the dialog.]",
            ["md-23"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=No options provided for the dialog.]",
            ["md-24"] = "[title=<null> index=-1 suppression=0 help=0 success=0 error=IconConfiguration of type SystemSymbol requires a non-empty value.]",
            ["md-25"] = "file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Internal error: Value cannot be null.\nParameter name: allowedContentTypes[1] is null.] " +
                        "multi-file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Internal error: Value cannot be null.\nParameter name: allowedContentTypes[1] is null.] " +
                        "save[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Internal error: Value cannot be null.\nParameter name: allowedContentTypes[1] is null.]",
            ["md-27"] = "[title=C index=1 " + Ok,
            ["md-30"] = "gc=done [title=OK index=0 " + Ok,
            ["md-30p"] = "gc=done file" + PanelCancelled,
            ["md-31"] = "alert[title=OK index=0 " + Ok + " file" + PanelCancelled + " multi-file" + PanelCancelled + " folder" + PanelCancelled +
                        " multi-folder" + PanelCancelled + " save" + PanelCancelled,
            ["md-32"] = "save" + PanelCancelled,
        };

        static partial void AddDialog2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            // 2.0.0 shows no alert for options: null (MD-23), so nothing is pressed (R-3).
            steps["md-23"] = (c => AlertRecord(c, "NTK MD-23", Buttons(("OK", true)), null!, null), false);
            // Return with a later default button: AppKit's first-button Return must not compete (R-1).
            steps["md-4d"] = (c => AlertRecord(c, "NTK MD-4d", Buttons(("Cancel", false), ("OK", true)), Info(),
                KeyThenTap("return", "Cancel")), true);
            // A panel from the background (R-10).
            steps["md-9p"] = (c => PanelRecord(c, PanelKind.File, null, fx => PanelFromBackgroundAfter(), before: rec => Helper(rec, "background")), true);
            // K-1: a collection while the dialog is open must not lose its result (R-8).
            steps["md-30"] = (c => AlertRecord(c, "NTK MD-30", Buttons(("OK", true), ("Cancel", false)), Info(),
                (text, rec) => Seq(CollectWhileOpen(rec), Helper(rec, "alert-tap", B64(text), B64("OK")))), true);
            steps["md-30p"] = (c => PanelRecord(c, PanelKind.File, null, fx => Seq(CollectWhileOpen(s_record!), Helper1("panel-cancel"))), true);
            // K-2: a null message and a null save name no longer end the app.
            steps["md-31"] = (c => NullMessages(c), true);
            steps["md-32"] = (c => PanelRecord(c, PanelKind.Save, null, fx => Helper1("panel-cancel"), saveName: null), true);

            foreach (string id in steps.Keys.Where(k => k.StartsWith("md-", StringComparison.Ordinal)).ToArray())
            {
                (Step run, bool helper) = steps[id];
                steps[id] = (c => Expected(c, id, helper, run(c)), helper);
            }
        }

        /// <summary>Front first (when the step shows something), then the step, then its `detail` against the table.</summary>
        private static IEnumerator Expected(MacHarnessStepContext c, string id, bool helper, IEnumerator step)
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
            if (c.Outcome != MacHarnessResults.Pass || !s_dialogExpected.TryGetValue(id, out string? want)) yield break;
            if (Comparable(c.Detail) != Comparable(want)) c.Fail($"got: {c.Detail} | expected: {want}");
        }

        /// <summary>Control characters as '?', as the results file writes them.</summary>
        private static string Comparable(string text) => new(text.Select(ch => char.IsControl(ch) ? '?' : ch).ToArray());

        private static IEnumerator CollectWhileOpen(List<string> rec)
        {
            yield return Wait(1f);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            rec.Insert(0, "gc=done");
        }

        /// <summary>MD-9p: back to the front after the wait; a panel that did appear anyway is closed (the step then fails on its `detail`).</summary>
        private static IEnumerator PanelFromBackgroundAfter()
        {
            yield return Wait(CountWaitSeconds);
            yield return Helper1("front");
            if (s_record!.Count == 0)
            {
                string? ignored = null;
                yield return s_current!.Ask(a => ignored = a, "panel-cancel");
            }
        }

        /// <summary>MD-31: the six Show* with a null message: the alert is pressed, each panel cancelled.</summary>
        private static IEnumerator NullMessages(MacHarnessStepContext c)
        {
            s_current = c;
            string? fixture = c.Config.Fixture;
            if (fixture == null)
            {
                c.Fail("no-fixture");
                yield break;
            }
            var rec = new List<string>();
            var m = MacDialogManager.Instance;
            Action<string?, int, bool, bool, bool, string?> alert = (t, i, s, h, ok, e) => rec.Add("alert" + AlertEntry(t, i, s, h, ok, e));
            Action<string[]?, int, string?, bool, bool, string?> file = (p, n, d, x, ok, e) => rec.Add("file" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> multiFile = (p, n, d, x, ok, e) => rec.Add("multi-file" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> folder = (p, n, d, x, ok, e) => rec.Add("folder" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string[]?, int, string?, bool, bool, string?> multiFolder = (p, n, d, x, ok, e) => rec.Add("multi-folder" + PanelEntry(p, n, d, x, ok, e, fixture));
            Action<string?, int, string?, bool, bool, string?> save = (p, n, d, x, ok, e) => rec.Add("save" + PanelEntry(p == null ? null : new[] { p }, n, d, x, ok, e, fixture));
            m.AlertDialogResult += alert; m.FileDialogResult += file; m.MultiFileDialogResult += multiFile;
            m.FolderDialogResult += folder; m.MultiFolderDialogResult += multiFolder; m.SaveFileDialogResult += save;
            try
            {
                m.ShowDialog("NTK MD-31", null, Buttons(("OK", true)), Info());
                yield return Helper(rec, "alert-tap", B64("NTK MD-31"), B64("OK"));
                yield return Wait(1f);
                var panels = new Action[]
                {
                    () => m.ShowFileDialog("NTK MD-31 file", null, null, fixture),
                    () => m.ShowMultiFileDialog("NTK MD-31 multi-file", null, null, fixture),
                    () => m.ShowFolderDialog("NTK MD-31 folder", null, fixture),
                    () => m.ShowMultiFolderDialog("NTK MD-31 multi-folder", null, fixture),
                    () => m.ShowSaveFileDialog("NTK MD-31 save", null, "out.txt", null, fixture),
                };
                foreach (Action show in panels)
                {
                    show();
                    yield return Helper(rec, "panel-cancel");
                    yield return Wait(1f);
                }
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                m.AlertDialogResult -= alert; m.FileDialogResult -= file; m.MultiFileDialogResult -= multiFile;
                m.FolderDialogResult -= folder; m.MultiFolderDialogResult -= multiFolder; m.SaveFileDialogResult -= save;
            }
            Record(c, rec);
        }
    }
}
#endif
