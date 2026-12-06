#nullable enable

// The 1.x managers exist only for the macOS target.
#if UNITY_STANDALONE_OSX
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The Clipboard item table of stage 3-R (artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v4.md).
    /// Same rules as the Dialog record steps. "Another app" writes are the helper's `pasteboard-write` (a separate
    /// process). Only strings the steps wrote are put in the record; other contents are counts and types.
    /// mc-48 destroys the manager for the rest of the process: name it last.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        static partial void AddClipboardRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            steps["mc-1"] = (c => Clip(c, Mc1), false);
            steps["mc-2"] = (c => Clip(c, Mc2), false);
            steps["mc-3"] = (c => Clip(c, Mc3), true);
            steps["mc-4"] = (c => Clip(c, Mc4), false);
            steps["mc-5"] = (c => Clip(c, Mc5), false);
            steps["mc-6"] = (c => Clip(c, Mc6), false);
            steps["mc-7"] = (c => Clip(c, Mc7), false);
            steps["mc-8"] = (c => Clip(c, Mc8), false);
            steps["mc-9"] = (c => Clip(c, Mc9), false);
            steps["mc-10"] = (c => Clip(c, Mc10), false);
            steps["mc-11"] = (c => Clip(c, Mc11), false);
            steps["mc-12"] = (c => Clip(c, Mc12), false);
            steps["mc-13"] = (c => Clip(c, Mc13), false);
            steps["mc-14"] = (c => Clip(c, Mc14), false);
            steps["mc-14b"] = (c => Clip(c, Mc14b), false);
            steps["mc-15"] = (c => Clip(c, Mc15), false);
            steps["mc-16"] = (c => Clip(c, Mc16), false);
            steps["mc-20"] = (c => Clip(c, rec => Detect(rec, DetectText, AllPatterns())), false);
            steps["mc-21"] = (c => Clip(c, rec => DetectValuesRecord(rec, DetectText, AllPatterns())), false);
            steps["mc-22"] = (c => Clip(c, Mc22), false);
            steps["mc-23"] = (c => Clip(c, rec => Detect(rec, DetectText, Array.Empty<MacClipboardDetectionPattern>())), false);
            steps["mc-24"] = (c => Clip(c, Mc24), false);
            steps["mc-25"] = (c => Clip(c, rec => OnePattern(rec, "ntk@example.com",
                MacClipboardDetectionPattern.EmailAddresses, MacClipboardDetectionPattern.PhoneNumbers)), false);
            steps["mc-26"] = (c => Clip(c, rec => OnePattern(rec, "$12.34",
                MacClipboardDetectionPattern.MoneyAmounts, MacClipboardDetectionPattern.FlightNumbers,
                MacClipboardDetectionPattern.ShipmentTrackingNumbers)), false);
            steps["mc-27"] = (c => Clip(c, rec => OnePattern(rec, "03-1234-5678",
                MacClipboardDetectionPattern.PhoneNumbers, MacClipboardDetectionPattern.EmailAddresses)), false);
            steps["mc-30"] = (c => Clip(c, Mc30), true);
            steps["mc-31"] = (c => Clip(c, Mc31), true);
            steps["mc-32"] = (c => Clip(c, Mc32), true);
            steps["mc-33"] = (c => Clip(c, Mc33), false);
            steps["mc-33b"] = (c => Clip(c, Mc33b), true);
            steps["mc-34"] = (c => Clip(c, Mc34), true);
            steps["mc-35"] = (c => Clip(c, Mc35), false);
            steps["mc-36"] = (c => Clip(c, Mc36), true);
            steps["mc-36b"] = (c => Clip(c, Mc36b), true);
            steps["mc-37"] = (c => Clip(c, Mc37), false);
            steps["mc-38"] = (c => Clip(c, Mc38), false);
            steps["mc-40"] = (c => Clip(c, rec => ReadDataRecord(rec, "", null)), false);
            steps["mc-41"] = (c => Clip(c, Mc41), false);
            steps["mc-42"] = (c => Clip(c, Mc42), false);
            steps["mc-43"] = (c => Clip(c, Mc43), false);
            steps["mc-45"] = (c => Clip(c, Mc45), false);
            steps["mc-46"] = (c => Clip(c, Mc46), false);
            steps["mc-47"] = (c => Clip(c, Mc47), false);
            steps["mc-49"] = (c => Clip(c, rec => ReadDataRecord(rec, null!, null)), false);
            steps["mc-48"] = (c => Clip(c, Mc48), false);

            // native-toolkit 2.0.0 (artifact/macos/clipboard, C ABI design v5): the expected `detail` of every item.
            AddClipboard2Steps(steps);
        }

        static partial void AddClipboard2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        private const string DetectText = "https://example.com/ntk 03-1234-5678 ntk@example.com 2026-12-24 10:00";

        private static MacClipboardManager Cb => MacClipboardManager.Instance;

        private static IEnumerator Clip(MacHarnessStepContext c, Func<List<string>, IEnumerator> body)
        {
            s_current = c;
            var rec = new List<string>();
            Action<MacClipboardChangeEvent> changed = e => rec.Add($"[changed count={e.ChangeCount}]");
            Cb.ClipboardChanged += changed;
            try
            {
                yield return body(rec);
                yield return Wait(1f);
            }
            finally
            {
                if (!MacClipboardManager.IsTerminated) Cb.ClipboardChanged -= changed;
            }
            Record(c, rec);
        }

        private static string Err(MacClipboardErrorInfo? e) => e.HasValue ? $" code={e.Value.Code}" : "";

        /// <summary>Runs a call that reports through a callback and waits for it (10 s); a throw is recorded.</summary>
        private static IEnumerator Call(List<string> rec, string name, Action<Action<string>> start)
        {
            string? got = null;
            try
            {
                start(s => got = s);
            }
            catch (Exception e)
            {
                rec.Add($"[{name} threw {e.GetType().Name}]");
                yield break;
            }
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? $"[{name} no-result]");
        }

        private static IEnumerator CopyRecord(List<string> rec, MacClipboardContent content, MacPasteboardScope? scope, Action<MacPasteboardOwnership?>? owner = null)
            => Call(rec, "copy", done => Cb.Copy(content, scope, null, r =>
            {
                owner?.Invoke(r.Ownership);
                done($"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} changeCount={r.Ownership?.ChangeCount.ToString() ?? "<null>"}]");
            }));

        private static IEnumerator ReadRecord(List<string> rec, MacPasteboardScope? scope, string? expectText = null)
            => Call(rec, "read", done => Cb.Read(scope, r =>
            {
                var items = r.Contents?.Items;
                string types = items == null ? "<null>" : string.Join("/", items.Select(i => i.Representations.Count));
                string match = "";
                if (expectText != null && items != null)
                {
                    bool m = items.Any(i => i.Representations.Values.Any(b => Encoding.UTF8.GetString(b) == expectText));
                    match = $" text-match={(m ? 1 : 0)}";
                }
                done($"[read success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} items={items?.Count.ToString() ?? "<null>"} types={types}{match}]");
            }));

        private static IEnumerator ReadDataRecord(List<string> rec, string utType, byte[]? expect)
            => Call(rec, "readData", done => Cb.ReadData(utType, null, r =>
            {
                string data = r.Data == null ? "<null>" : r.Data.Length.ToString();
                string match = expect == null || r.Data == null ? "" : $" match={(r.Data.SequenceEqual(expect) ? 1 : 0)}";
                done($"[readData success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} bytes={data}{match}]");
            }));

        private static IEnumerator Write(List<string> rec, string text, Action<string>? count = null)
        {
            string? answer = null;
            yield return s_current!.Ask(a => answer = a, "pasteboard-write", B64(text));
            if (answer == null || !answer.StartsWith("ok", StringComparison.Ordinal)) rec.Add($"helper pasteboard-write {answer ?? "none"}");
            else count?.Invoke(MacHarnessProtocol.ValueOf(answer));
        }

        private static IEnumerator Mc1(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-1"), null);
            yield return ReadRecord(rec, null, "NTK MC-1");
        }

        private static IEnumerator Mc2(List<string> rec)
        {
            MacPasteboardOwnership? own = null;
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-2"), null, o => own = o);
            if (own == null) yield break;
            yield return Call(rec, "append", done => Cb.Append(MacClipboardContent.PlainText("NTK MC-2b"), own, r =>
                done($"[append success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} changeCount={r.Ownership?.ChangeCount.ToString() ?? "<null>"}]")));
        }

        private static IEnumerator Mc3(List<string> rec)
        {
            MacPasteboardOwnership? own = null;
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-3"), null, o => own = o);
            yield return Write(rec, "NTK MC-3 other");
            if (own == null) yield break;
            yield return Call(rec, "append", done => Cb.Append(MacClipboardContent.PlainText("NTK MC-3b"), own, r =>
                done($"[append success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
        }

        private static IEnumerator Mc4(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.Single(MacClipboardContentItem.Html("<b>NTK MC-4</b>", "NTK MC-4")), null);
            yield return ReadRecord(rec, null);
        }

        private static IEnumerator Mc5(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-5"), null);
            yield return ReadDataRecord(rec, "com.example.none", null);
            yield return ReadDataRecord(rec, "not a uti", null);
        }

        private static IEnumerator Mc6(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.Single(MacClipboardContentItem.Html("<b>NTK MC-6</b>", "NTK MC-6")), null);
            foreach (IReadOnlyList<string>? filter in new IReadOnlyList<string>?[] { null, new[] { "public.html" } })
            {
                yield return Call(rec, "snapshot", done => Cb.Snapshot(filter, null, r =>
                    done($"[snapshot filter={(filter == null ? "none" : "html")} success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} " +
                         $"items={r.Snapshot?.ItemTypes.Count.ToString() ?? "<null>"} " +
                         $"totalTypes={r.Snapshot?.ItemTypes.Sum(t => t.Count).ToString() ?? "<null>"} " +
                         $"matching={r.Snapshot?.MatchingItemIndexes.Count.ToString() ?? "<null>"}]")));
            }
        }

        private static IEnumerator Mc7(List<string> rec) =>
            Call(rec, "snapshot", done => Cb.Snapshot(Array.Empty<string>(), null, r =>
                done($"[snapshot success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc8(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-8"), null);
            yield return Call(rec, "clear", done => Cb.Clear(null, r => done($"[clear success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
            yield return ReadRecord(rec, null);
        }

        private static IEnumerator Mc9(List<string> rec)
        {
            MacPasteboardScope? scope = null;
            yield return Call(rec, "create", done => Cb.CreatePasteboard(MacPasteboardCreationRequest.Unique, r =>
            {
                scope = r.Scope;
                done($"[create success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} kind={r.Scope?.Kind.ToString() ?? "<null>"}]");
            }));
            if (scope == null) yield break;
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-9"), scope);
            yield return Call(rec, "remove", done => Cb.RemovePasteboard(scope, r => done($"[remove success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
            yield return ReadRecord(rec, scope);
        }

        private static IEnumerator Mc10(List<string> rec) =>
            Call(rec, "remove", done => Cb.RemovePasteboard(MacPasteboardScope.General, r => done($"[remove success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc11(List<string> rec)
        {
            MacPasteboardScope? scope = null;
            yield return Call(rec, "create", done => Cb.CreatePasteboard(MacPasteboardCreationRequest.Named("ntk.mc11"), r =>
            {
                scope = r.Scope;
                done($"[create success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} name={r.Scope?.Name ?? "<null>"}]");
            }));
            if (scope == null) yield break;
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-11"), scope);
            yield return ReadRecord(rec, scope, "NTK MC-11");
        }

        private static IEnumerator Mc12(List<string> rec)
        {
            const string text = "日本語 🎉 \U0001F600 𠮷";
            yield return CopyRecord(rec, MacClipboardContent.PlainText(text), null);
            yield return ReadRecord(rec, null, text);
        }

        private static IEnumerator Mc13(List<string> rec) =>
            CopyRecord(rec, MacClipboardContent.Single(MacClipboardContentItem.Data("com.example.big", new byte[32 * 1024 * 1024 + 1])), null);

        private static IEnumerator Mc14(List<string> rec)
        {
            string? a = null, b = null;
            Cb.Copy(MacClipboardContent.PlainText("NTK MC-14a"), null, null, r => a = $"[copy1 success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            Cb.Copy(MacClipboardContent.PlainText("NTK MC-14b"), null, null, r => b = $"[copy2 success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            yield return MacHarnessStepContext.Until(() => a != null && b != null, 10f);
            rec.Add(a ?? "[copy1 no-result]");
            rec.Add(b ?? "[copy2 no-result]");
        }

        private static IEnumerator Mc14b(List<string> rec)
        {
            string? a = null, b = null;
            try
            {
                Cb.Copy(MacClipboardContent.Multiple(new List<MacClipboardContentItem>()), null, null, r => a = $"[copy-empty success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            }
            catch (Exception e)
            {
                a = $"[copy-empty threw {e.GetType().Name}]";
            }
            Cb.Copy(MacClipboardContent.PlainText("NTK MC-14b"), null, null, r => b = $"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            yield return MacHarnessStepContext.Until(() => a != null && b != null, 10f);
            rec.Add(a ?? "[copy-empty no-result]");
            rec.Add(b ?? "[copy no-result]");
        }

        private static IEnumerator Mc15(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-15"), null);
            yield return ReadDataRecord(rec, "public.utf8-plain-text", Encoding.UTF8.GetBytes("NTK MC-15"));
        }

        private static IEnumerator Mc16(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.Single(MacClipboardContentItem.Data("com.example.empty", Array.Empty<byte>())), null);
            yield return ReadDataRecord(rec, "com.example.empty", null);
        }

        private static MacClipboardDetectionPattern[] AllPatterns() =>
            (MacClipboardDetectionPattern[])Enum.GetValues(typeof(MacClipboardDetectionPattern));

        private static IEnumerator Detect(List<string> rec, string text, IReadOnlyCollection<MacClipboardDetectionPattern> patterns)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText(text), null);
            yield return Call(rec, "patterns", done => Cb.DetectPatterns(patterns, null, r =>
                done($"[patterns want={Names(patterns)} success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} found={(r.IsSuccess ? Names(r.Patterns) : "<null>")}]")));
        }

        private static string Names(IEnumerable<MacClipboardDetectionPattern> patterns) =>
            "{" + string.Join(",", patterns.Select(p => p.ToString()).OrderBy(p => p, StringComparer.Ordinal)) + "}";

        private static IEnumerator DetectValuesRecord(List<string> rec, string text, IReadOnlyCollection<MacClipboardDetectionPattern> patterns)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText(text), null);
            yield return Call(rec, "values", done => Cb.DetectValues(patterns, null, r =>
            {
                var v = r.Values;
                string summary = v == null ? "<null>" :
                    $"patterns={Names(v.Patterns)} url={Value(v.ProbableWebUrl)} search={Value(v.ProbableWebSearch)} number={v.Number?.ToString() ?? "<null>"} " +
                    $"links={v.Links.Count} phones={v.PhoneNumbers.Count} emails={v.EmailAddresses.Count} postal={v.PostalAddresses.Count} " +
                    $"events={v.CalendarEvents.Count} shipments={v.ShipmentTrackingNumbers.Count} flights={v.FlightNumbers.Count} money={v.MoneyAmounts.Count}";
                done($"[values want={Names(patterns)} success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} {summary}]");
            }));
        }

        /// <summary>MC-25..27: one pattern at a time, both detect calls, on one-sided content.</summary>
        private static IEnumerator OnePattern(List<string> rec, string text, params MacClipboardDetectionPattern[] each)
        {
            foreach (var pattern in each)
            {
                yield return Detect(rec, text, new[] { pattern });
                yield return DetectValuesRecord(rec, text, new[] { pattern });
            }
        }

        private static IEnumerator Mc22(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-22"), null);
            yield return Call(rec, "metadata", done => Cb.DetectMetadata(null, r => done($"[metadata success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
        }

        private static IEnumerator Mc24(List<string> rec) =>
            Call(rec, "access", done => Cb.GetAccessBehavior(null, r => done($"[access success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} behavior={r.Behavior}]")));

        private static IEnumerator Start(List<string> rec, double interval, string tag, Action<MacClipboardChangeEvent>? onChanged = null) =>
            Call(rec, "start", done => Cb.StartObserving(null, interval, onChanged, r => done($"[start{tag} success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Stop(List<string> rec) =>
            Call(rec, "stop", done => Cb.StopObserving(r => done($"[stop success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Check(List<string> rec, MacPasteboardScope? scope = null) =>
            Call(rec, "check", done => Cb.CheckForegroundChange(scope, r => done($"[check success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} changed={(r.Changed ? 1 : 0)}]")));

        private static IEnumerator Mc30(List<string> rec)
        {
            yield return Start(rec, 0.5, "");
            yield return Write(rec, "NTK MC-30 other");
            yield return Wait(2f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc31(List<string> rec)
        {
            yield return Start(rec, 0.5, "");
            yield return Helper(rec, "background");
            yield return Write(rec, "NTK MC-31 one", n => rec.Add($"[wrote count={n}]"));
            yield return Write(rec, "NTK MC-31 two", n => rec.Add($"[wrote count={n}]"));
            yield return Wait(1f);
            rec.Add("[front]");
            yield return Helper(rec, "front");
            yield return Wait(3f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc32(List<string> rec)
        {
            yield return Start(rec, 0.5, "-a", e => rec.Add("[callback-a]"));
            yield return Start(rec, 0.5, "-b", e => rec.Add("[callback-b]"));
            yield return Write(rec, "NTK MC-32 other");
            yield return Wait(2f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc33(List<string> rec)
        {
            foreach (double interval in new[] { 0, 61, -1, double.NaN })
                yield return Start(rec, interval, $"-{interval}");
        }

        private static IEnumerator Mc33b(List<string> rec)
        {
            yield return Start(rec, 0.5, "-a", e => rec.Add("[callback-a]"));
            yield return Start(rec, 61, "-b", e => rec.Add("[callback-b]"));
            yield return Write(rec, "NTK MC-33b other");
            yield return Wait(2f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc34(List<string> rec)
        {
            yield return Start(rec, 0.5, "");
            yield return Stop(rec);
            yield return Write(rec, "NTK MC-34 other");
            yield return Wait(2f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc35(List<string> rec)
        {
            MacPasteboardScope? scope = null;
            yield return Call(rec, "create", done => Cb.CreatePasteboard(MacPasteboardCreationRequest.Named("ntk.mc35"), r =>
            {
                scope = r.Scope;
                done($"[create success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            }));
            if (scope == null) yield break;
            yield return Check(rec, scope);
            yield return Check(rec, scope);
        }

        private static IEnumerator Mc36(List<string> rec)
        {
            yield return Start(rec, 0.5, "");
            string? count = null;
            yield return Write(rec, "NTK MC-36 other", n => count = n);
            int before = rec.Count(r => r.StartsWith("[changed", StringComparison.Ordinal));
            yield return MacHarnessStepContext.Until(() => rec.Count(r => r.StartsWith("[changed", StringComparison.Ordinal)) > before, 5f);
            yield return Check(rec);
            yield return Check(rec);
            yield return Stop(rec);
        }

        private static IEnumerator Mc36b(List<string> rec)
        {
            yield return Stop(rec);
            yield return Start(rec, 60, "");
            yield return Write(rec, "NTK MC-36b other");
            yield return Check(rec);
            yield return Check(rec);
            yield return Wait(65f);
            yield return Stop(rec);
        }

        private static IEnumerator Mc37(List<string> rec)
        {
            int main = Thread.CurrentThread.ManagedThreadId;
            yield return Call(rec, "copy", done => Cb.Copy(MacClipboardContent.PlainText("NTK MC-37"), null, null, r =>
                done($"[copy main={(Thread.CurrentThread.ManagedThreadId == main ? 1 : 0)}]")));
        }

        private static IEnumerator Mc38(List<string> rec)
        {
            string? start = null, stop = null;
            Cb.StartObserving(null, 0.5, null, r => start = $"[start success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            Cb.StopObserving(r => stop = $"[stop success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            yield return MacHarnessStepContext.Until(() => start != null && stop != null, 10f);
            rec.Add(start ?? "[start no-result]");
            rec.Add(stop ?? "[stop no-result]");
            yield return Stop(rec);
        }

        private static IEnumerator Mc41(List<string> rec)
        {
            try
            {
                MacPasteboardScope.Named(" ");
                rec.Add("[named no-throw]");
            }
            catch (Exception e)
            {
                rec.Add($"[named threw {e.GetType().Name}]");
            }
            yield break;
        }

        private static IEnumerator Mc42(List<string> rec) =>
            Call(rec, "copy", done => Cb.Copy(MacClipboardContent.Multiple(new List<MacClipboardContentItem>()), null, null, r =>
                done($"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc43(List<string> rec) =>
            Call(rec, "copy", done => Cb.Copy(MacClipboardContent.Single(MacClipboardContentItem.FromRepresentations(new Dictionary<string, byte[]>())), null, null, r =>
                done($"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc45(List<string> rec) =>
            Call(rec, "copy", done => Cb.Copy(MacClipboardContent.Single(MacClipboardContentItem.Data("not a uti", new byte[] { 1 })), null, null, r =>
                done($"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc46(List<string> rec)
        {
            var manager = Cb;
            string? got = null;
            var worker = new Thread(() =>
            {
                try
                {
                    manager.Copy(MacClipboardContent.PlainText("NTK MC-46"), null, null, r => got = $"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
                }
                catch (Exception e)
                {
                    got = $"[copy threw {e.GetType().Name}]";
                }
            });
            worker.Start();
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? "[copy no-result]");
        }

        private static IEnumerator Mc47(List<string> rec) =>
            Call(rec, "copy", done => Cb.Copy(null!, null, null, r => done($"[copy success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));

        private static IEnumerator Mc48(List<string> rec)
        {
            var manager = Cb;
            UnityEngine.Object.Destroy(manager.gameObject);
            yield return null;
            yield return null;
            string? got = null;
            try
            {
                manager.Read(null, r => got = $"[read success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]");
            }
            catch (Exception e)
            {
                got = $"[read threw {e.GetType().Name}]";
            }
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? "[read no-result]");
            rec.Add($"[terminated={(MacClipboardManager.IsTerminated ? 1 : 0)}]");
        }
    }
}
#endif
