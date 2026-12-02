#nullable enable

// The 1.x managers exist only for the macOS target.
#if UNITY_STANDALONE_OSX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The Share item table of stage 3-R (artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v4.md).
    /// Same rules as the Dialog record steps: the detail is the record, a step fails only when the harness could not
    /// run its scenario. Before each item, a named share to a missing service shows whether a share is still in
    /// progress (1.x keeps one per process; table section 4): then the item is not run.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string UnknownService = "com.example.unknown";

        static partial void AddShareRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            steps["ms-1"] = (c => ShareRecord(c, Text(), PickerEscape), true);
            steps["ms-2"] = (c => ShareRecord(c, Payload(MacShareItem.Url("https://example.com/ntk")), PickerEscape), true);
            steps["ms-3"] = (c => ShareRecord(c, Payload(MacShareItem.Text("NTK MS-3"), MacShareItem.Url("https://example.com/ntk")), PickerEscape), true);
            steps["ms-4"] = (c => ShareRecord(c, Payload(MacShareItem.Image(WriteImage())), PickerEscape), true);
            steps["ms-5"] = (c => ShareRecord(c, Payload(MacShareItem.File(WriteText())), PickerEscape), true);
            steps["ms-6"] = (c => ShareRecord(c, Payload(MacShareItem.Url("not a url")), PickerAbsent), true);
            steps["ms-7"] = (c => ShareRecord(c, Payload(MacShareItem.Text("NTK MS-7"), MacShareItem.Url("not a url")), PickerAbsent), true);
            steps["ms-8"] = (c => ShareRecord(c, Payload(MacShareItem.Image(Path.Combine(Application.persistentDataPath, "missing.png"))), PickerAbsent), true);
            steps["ms-9"] = (c => ShareRecord(c, Payload(MacShareItem.File(Path.Combine(Application.persistentDataPath, "missing.txt"))), PickerAbsent), true);
            steps["ms-10"] = (c => ShareRecord(c, Payload(MacShareItem.Text("NTK MS-10"), new MacShareItem { type = "unknown", value = "x" }), PickerByResult), true);
            steps["ms-11"] = (c => ShareTwice(c), true);
            steps["ms-11b"] = (c => ShareWhileOpen(c, "service"), true);
            steps["ms-11c"] = (c => ShareWhileOpen(c, "null"), true);
            steps["ms-11d"] = (c => ShareWhileOpen(c, "bad-url"), true);
            steps["ms-11e"] = (c => DialogGc(ShareThenDialog(c)), true);
            steps["ms-12"] = (c => ShareFromBackground(c, viaService: false, Text()), true);
            steps["ms-13"] = (c => ServiceRecord(c, UnknownService, Text()), true);
            steps["ms-14"] = (c => ShareRecord(c, Text(), PickerCopy), true);
            steps["ms-15"] = (c => ShareRecord(c, Text(), PickerEscape), true);
            steps["ms-16"] = (c => ShareFromBackground(c, viaService: true, Text()), true);
            steps["ms-16b"] = (c => ShareFromBackground(c, viaService: false, Payload(MacShareItem.Url("not a url"))), true);
            steps["ms-17"] = (c => ShareRecord(c, new MacShareContentPayload { items = new[] { MacShareItem.Text("NTK MS-17") }, excludedServiceTitles = new string[] { null! } }, PickerByResult), true);
            steps["ms-18"] = (c => ServiceRecord(c, UnknownService, new MacShareContentPayload { items = new[] { MacShareItem.Text("NTK MS-18") }, recipients = new string[] { null! } }), true);
            steps["ms-19"] = (c => ShareRecord(c, Payload(MacShareItem.Text("NTK MS-19"), null!, new MacShareItem { type = "text", value = null! }), PickerByResult), true);
            // Without a screen (table section 2).
            steps["ms-20"] = (c => ShareRecord(c, null, null), false);
            steps["ms-21"] = (c => ShareRecord(c, new MacShareContentPayload(), null), false);
            steps["ms-22"] = (c => ServiceRecord(c, "", Text(), helper: false), false);
            steps["ms-23"] = (c => ShareRecord(c, Payload(new MacShareItem { type = "unknown", value = "x" }), null), false);
            steps["ms-24"] = (c => ShareRecord(c, Payload(new MacShareItem { type = "text", value = null! }), null), false);
            steps["ms-25"] = (c => ShareRecord(c, Payload(null!), null), false);
            steps["ms-26"] = (c => ServiceRecord(c, null!, Text(), helper: false), false);

            // native-toolkit 2.0.0 (artifact/macos/share, C ABI design v3): the expected `detail` of every item.
            AddShare2Steps(steps);
        }

        static partial void AddShare2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        private delegate IEnumerator PickerScript(MacHarnessStepContext c, List<string> rec, Func<bool> resultArrived);

        private static MacShareContentPayload Text() => Payload(MacShareItem.Text("NTK share"));

        private static MacShareContentPayload Payload(params MacShareItem[] items) => new() { items = items };

        private static string WriteImage()
        {
            string path = Path.Combine(Application.persistentDataPath, "ntk-share.png");
            File.WriteAllBytes(path, Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
            return path;
        }

        private static string WriteText()
        {
            string path = Path.Combine(Application.persistentDataPath, "ntk-share.txt");
            File.WriteAllText(path, "NTK share file\n");
            return path;
        }

        private static string ShareEntry(string from, MacShareResult r) =>
            $"[{from} success={(r.IsSuccess ? 1 : 0)} completed={(r.Completed ? 1 : 0)} service={Value(r.ServiceName)} " +
            $"error={Value(r.ErrorMessage?.Replace(Application.persistentDataPath, "<data>"))}]";

        private static IEnumerator PickerEscape(MacHarnessStepContext c, List<string> rec, Func<bool> arrived) =>
            Helper(rec, "picker-escape");

        private static IEnumerator PickerCopy(MacHarnessStepContext c, List<string> rec, Func<bool> arrived) =>
            Helper(rec, "picker-choose-copy");

        /// <summary>The result first, then: no picker must be shown (picker-absent).</summary>
        private static IEnumerator PickerAbsent(MacHarnessStepContext c, List<string> rec, Func<bool> arrived)
        {
            yield return MacHarnessStepContext.Until(arrived, 10f);
            yield return Helper(rec, "picker-absent");
        }

        /// <summary>Where 1.x and 2.0.0 differ on whether a picker shows: decide by whether the result came (R-5).</summary>
        private static IEnumerator PickerByResult(MacHarnessStepContext c, List<string> rec, Func<bool> arrived)
        {
            yield return MacHarnessStepContext.Until(arrived, 3f);
            if (arrived())
            {
                rec.Add("picker=expected-absent");
                yield return Helper(rec, "picker-absent");
            }
            else
            {
                rec.Add("picker=expected-shown");
                yield return Helper(rec, "picker-escape");
            }
        }

        /// <summary>Whether a share is still in progress (1.x keeps it per process): a named share to a missing service.</summary>
        private static IEnumerator InProgress(Action<bool> done)
        {
            string? error = null;
            bool answered = false;
            MacShareManager.Instance.ShareViaService(UnknownService, Text(), r => { answered = true; error = r.ErrorMessage; });
            yield return MacHarnessStepContext.Until(() => answered, 10f);
#if NTK_MAC_CABI_2_SHARE
            // Only the missing service's own failure means nothing is in progress (Share design v3, 4; review v1, R-9).
            done(!answered || error != $"Sharing service unavailable: {UnknownService}.");
#else
            done(!answered || (error != null && error.IndexOf("in progress", StringComparison.OrdinalIgnoreCase) >= 0));
#endif
        }

        private static IEnumerator ShareRecord(MacHarnessStepContext c, MacShareContentPayload? payload, PickerScript? script)
        {
            s_current = c;
            bool stuck = false;
            yield return InProgress(s => stuck = s);
            if (stuck)
            {
                c.Fail("share-still-in-progress");
                yield break;
            }
            var rec = new List<string>();
            int calls = 0;
            Action<MacShareResult> evt = r => rec.Add(ShareEntry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                try
                {
                    MacShareManager.Instance.Share(payload, r => { calls++; rec.Add(ShareEntry("call", r)); });
                }
                catch (Exception e)
                {
                    rec.Add($"[threw {e.GetType().Name}]");
                }
                if (script != null) yield return script(c, rec, () => calls > 0);
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Record(c, rec);
        }

        private static IEnumerator ServiceRecord(MacHarnessStepContext c, string service, MacShareContentPayload payload, bool helper = true)
        {
            s_current = c;
            var rec = new List<string>();
            int calls = 0;
            Action<MacShareResult> evt = r => rec.Add(ShareEntry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                MacShareManager.Instance.ShareViaService(service, payload, r => { calls++; rec.Add(ShareEntry("call", r)); });
                yield return MacHarnessStepContext.Until(() => calls > 0, 10f);
                if (helper) yield return Helper(rec, "picker-absent");
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Record(c, rec);
        }

        private static IEnumerator ShareTwice(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            Action<MacShareResult> evt = r => rec.Add(ShareEntry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                MacShareManager.Instance.Share(Text(), r => rec.Add(ShareEntry("call1", r)));
                MacShareManager.Instance.Share(Text(), r => rec.Add(ShareEntry("call2", r)));
                yield return Helper(rec, "picker-present");
                rec.Add("picker-closing");
                yield return Helper(rec, "picker-escape");
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Record(c, rec);
        }

        /// <summary>MS-11b/c/d: a second call while the picker is shown (the helper confirms it first).</summary>
        private static IEnumerator ShareWhileOpen(MacHarnessStepContext c, string second)
        {
            s_current = c;
            var rec = new List<string>();
            Action<MacShareResult> evt = r => rec.Add(ShareEntry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                MacShareManager.Instance.Share(Text(), r => rec.Add(ShareEntry("call-share", r)));
                yield return Helper(rec, "picker-present");
                switch (second)
                {
                    case "service":
                        MacShareManager.Instance.ShareViaService(UnknownService, Text(), r => rec.Add(ShareEntry("call-service", r)));
                        break;
                    case "null":
                        MacShareManager.Instance.Share(null, r => rec.Add(ShareEntry("call2", r)));
                        break;
                    default:
                        MacShareManager.Instance.Share(Payload(MacShareItem.Url("not a url")), r => rec.Add(ShareEntry("call2", r)));
                        break;
                }
                yield return Wait(2f);
                rec.Add("picker-closing");
                yield return Helper(rec, "picker-escape");
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Record(c, rec);
        }

        /// <summary>MS-11e: a dialog asked while the picker is shown; the order of the two results (D-4).</summary>
        private static IEnumerator ShareThenDialog(MacHarnessStepContext c)
        {
            s_current = c;
            var rec = new List<string>();
            Action<string?, int, bool, bool, bool, string?> alert = (t, i, s, h, ok, e) => rec.Add("dialog" + AlertEntry(t, i, s, h, ok, e));
            MacDialogManager.Instance.AlertDialogResult += alert;
            try
            {
                MacShareManager.Instance.Share(Text(), r => rec.Add(ShareEntry("share", r)));
                yield return Helper(rec, "picker-present");
                MacDialogManager.Instance.ShowDialog("NTK MS-11e", "m", Buttons(("OK", true)), Info());
                yield return Wait(3f);
                string? absent = null;
                yield return c.Ask(x => absent = x, "alert-absent", "500", B64("NTK MS-11e"));
                bool shown = absent != "ok";
                rec.Add($"alert-while-picker={(shown ? "shown" : "absent")}");
                if (shown)
                {
                    yield return Helper(rec, "alert-tap", B64("NTK MS-11e"), B64("OK"));
                    yield return Helper(rec, "picker-escape");
                    yield return Helper(rec, "picker-absent");
                }
                else
                {
                    yield return Helper(rec, "picker-escape");
                    yield return Helper(rec, "picker-absent");
                    yield return Helper(rec, "alert-tap", B64("NTK MS-11e"), B64("OK"));
                }
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacDialogManager.Instance.AlertDialogResult -= alert;
            }
            Record(c, rec);
        }

        private static IEnumerator ShareFromBackground(MacHarnessStepContext c, bool viaService, MacShareContentPayload payload)
        {
            s_current = c;
            var rec = new List<string>();
            int calls = 0;
            Action<MacShareResult> evt = r => rec.Add(ShareEntry("event", r));
            MacShareManager.Instance.ShareCompleted += evt;
            try
            {
                yield return Helper(rec, "background");
                if (viaService) MacShareManager.Instance.ShareViaService(UnknownService, payload, r => { calls++; rec.Add(ShareEntry("call", r)); });
                else MacShareManager.Instance.Share(payload, r => { calls++; rec.Add(ShareEntry("call", r)); });
                yield return Wait(3f);
                yield return Helper(rec, "front");
                if (calls == 0)
                {
                    rec.Add("picker=expected-shown");
                    yield return Helper(rec, "picker-escape");
                }
                else
                {
                    yield return Helper(rec, "picker-absent");
                }
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                MacShareManager.Instance.ShareCompleted -= evt;
            }
            Record(c, rec);
        }
    }
}
#endif
