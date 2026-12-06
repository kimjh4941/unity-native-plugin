#nullable enable

#if UNITY_STANDALONE_OSX && NTK_MAC_CABI_2_CLIPBOARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// Clipboard on native-toolkit 2.0.0 (artifact/macos/clipboard, C ABI design v5, 4; item table v5): the expected
    /// `detail` of every item, compared in full. Change counts differ from run to run, so a count is written as
    /// <c>$n</c> (any number) or <c>$A</c>, <c>$B</c> (the same number wherever the letter appears in the item).
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string NoValues = "url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=0";

        private static string Values(string want, string patterns, string counts) =>
            $"[values want={{{want}}} success=1 patterns={{{patterns}}} {counts}]";

        private static string Copied(string count = "$n") => $"[copy success=1 changeCount={count}]";

        private const string AllNames = "CalendarEvents,EmailAddresses,FlightNumbers,Links,MoneyAmounts,Number,PhoneNumbers,PostalAddresses,ProbableWebSearch,ProbableWebUrl,ShipmentTrackingNumbers";
        private const string Found = "CalendarEvents,EmailAddresses,Links,PhoneNumbers,ProbableWebUrl";

        private static string One(string want, string found, string counts) =>
            $"{Copied()} [patterns want={{{want}}} success=1 found={{{found}}}] {Copied()} {Values(want, found, counts)}";

        /// <summary>The expected `detail` of each item (item table v5, the 2.0.0 column).</summary>
        private static readonly Dictionary<string, string> s_clipboardExpected = new()
        {
            ["mc-1"] = $"{Copied()} [read success=1 items=1 types=1 text-match=1]",
            ["mc-2"] = $"{Copied("$A")} [append success=1 changeCount=$A]",
            ["mc-3"] = $"{Copied()} [append success=0 code=1511]",
            ["mc-4"] = $"{Copied()} [read success=1 items=1 types=2]",
            ["mc-5"] = $"{Copied()} [readData success=1 bytes=<null>] [readData success=1 bytes=<null>]",
            ["mc-6"] = $"{Copied()} [snapshot filter=none success=1 items=1 totalTypes=2 matching=1] [snapshot filter=html success=1 items=1 totalTypes=2 matching=1]",
            ["mc-7"] = "[snapshot success=0 code=1512]",
            ["mc-8"] = $"{Copied()} [clear success=1] [read success=1 items=0 types=]",
            ["mc-9"] = $"[create success=1 kind=Unique] {Copied()} [remove success=1] [read success=1 items=0 types=]",
            ["mc-10"] = "[remove success=0 code=1508]",
            ["mc-11"] = $"[create success=1 name=ntk.mc11] {Copied()} [read success=1 items=1 types=1 text-match=1]",
            ["mc-12"] = $"{Copied()} [read success=1 items=1 types=1 text-match=1]",
            ["mc-13"] = "[copy success=0 code=9007 changeCount=<null>]",
            ["mc-14"] = "[copy1 success=1] [copy2 success=0 code=9001]",
            ["mc-14b"] = "[copy-empty success=0 code=1501] [copy success=0 code=9001]",
            ["mc-15"] = $"{Copied()} [readData success=1 bytes=9 match=1]",
            ["mc-16"] = $"{Copied()} [readData success=1 bytes=0]",
            ["mc-20"] = $"{Copied()} [patterns want={{{AllNames}}} success=1 found={{{Found}}}]",
            ["mc-21"] = $"{Copied()} {Values(AllNames, Found, "url=https://example.com/ntk search=<null> number=<null> links=1 phones=1 emails=1 postal=0 events=1 shipments=0 flights=0 money=0")}",
            // 67587 is READ_NOT_ALLOWED in 2.0.0, so 1514 where 1.x said 1515 (a known difference).
            ["mc-22"] = $"{Copied()} [metadata success=0 code=1514]",
            ["mc-23"] = $"{Copied()} [patterns want={{}} success=0 code=1503 found=<null>]",
            ["mc-24"] = "[access success=1 behavior=AlwaysAllow]",
            ["mc-25"] = One("EmailAddresses", "EmailAddresses", "url=<null> search=<null> number=<null> links=0 phones=0 emails=1 postal=0 events=0 shipments=0 flights=0 money=0")
                + " " + One("PhoneNumbers", "", NoValues),
            ["mc-26"] = One("MoneyAmounts", "MoneyAmounts", "url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=1")
                + " " + One("FlightNumbers", "", NoValues) + " " + One("ShipmentTrackingNumbers", "", NoValues),
            ["mc-27"] = One("PhoneNumbers", "PhoneNumbers", "url=<null> search=<null> number=<null> links=0 phones=1 emails=0 postal=0 events=0 shipments=0 flights=0 money=0")
                + " " + One("EmailAddresses", "", NoValues),
            ["mc-30"] = "[start success=1] [changed count=$n] [stop success=1]",
            ["mc-31"] = "[start success=1] [wrote count=$A] [wrote count=$B] [front] [changed count=$B] [stop success=1]",
            ["mc-32"] = "[start-a success=1] [start-b success=1] [changed count=$n] [callback-b] [stop success=1]",
            ["mc-33"] = "[start-0 success=0 code=1523] [start-61 success=0 code=1523] [start--1 success=0 code=1523] [start-NaN success=0 code=1523]",
            ["mc-33b"] = "[start-a success=1] [start-b success=0 code=1523] [changed count=$n] [callback-a] [stop success=1]",
            ["mc-34"] = "[start success=1] [stop success=1] [stop success=1]",
            ["mc-35"] = "[create success=1] [check success=1 changed=1] [check success=1 changed=0]",
            ["mc-36"] = "[start success=1] [changed count=$n] [check success=1 changed=0] [check success=1 changed=0] [stop success=1]",
            ["mc-36b"] = "[stop success=1] [start success=1] [check success=1 changed=1] [check success=1 changed=0] [stop success=1]",
            ["mc-37"] = "[copy main=1]",
            ["mc-38"] = "[start success=1] [stop success=0 code=9001] [stop success=1]",
            ["mc-40"] = "[readData success=0 code=1302 bytes=<null>]",
            ["mc-41"] = "[named threw ArgumentException]",
            ["mc-42"] = "[copy success=0 code=1501]",
            ["mc-43"] = "[copy success=0 code=1502]",
            ["mc-45"] = "[copy success=0 code=1504]",
            ["mc-46"] = "[copy success=0 code=9003]",
            ["mc-47"] = "[copy success=0 code=9005]",
            ["mc-49"] = "[readData success=0 code=1302 bytes=<null>]",
            ["mc-48"] = "[read success=0 code=9004] [terminated=1]",
            // 2.0.0 only (design v5, 3): the cases the C string and the C ABI's enum make different from 1.x.
            ["mc-50"] = "[read success=0 code=1505 items=<null> types=<null>] [create success=0 code=1505]",
            ["mc-51"] = "[patterns success=0 code=9005] [values success=0 code=9005]",
            ["mc-52"] = $"{Copied()} [snapshot filter=nul success=1 items=1 totalTypes=$n matching=0] [snapshot filter=nul+text success=1 items=1 totalTypes=$n matching=1]",
            ["mc-53"] = $"{Copied()} [readData success=1 bytes=9 match=1]",
        };

        static partial void AddClipboard2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            steps["mc-50"] = (c => Clip(c, Mc50), false);
            steps["mc-51"] = (c => Clip(c, Mc51), false);
            steps["mc-52"] = (c => Clip(c, Mc52), false);
            steps["mc-53"] = (c => Clip(c, Mc53), false);
            foreach (string id in steps.Keys.Where(k => k.StartsWith("mc-", StringComparison.Ordinal)).ToArray())
            {
                (Step run, bool helper) = steps[id];
                steps[id] = (c => ExpectedClipboardDetail(c, id, helper, run(c)), helper);
            }
        }

        /// <summary>As <see cref="ExpectedDetail"/>, with the count placeholders of this table.</summary>
        private static IEnumerator ExpectedClipboardDetail(MacHarnessStepContext c, string id, bool helper, IEnumerator step)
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
            if (c.Outcome != MacHarnessResults.Pass || !s_clipboardExpected.TryGetValue(id, out string? want)) yield break;
            if (!Regex.IsMatch(Comparable(c.Detail), CountPattern(Comparable(want)))) c.Fail($"got: {c.Detail} | expected: {want}");
        }

        /// <summary>The expected text as an anchored pattern: <c>$n</c> any number, <c>$A</c>..<c>$Z</c> one number each.</summary>
        internal static string CountPattern(string want)
        {
            var seen = new HashSet<char>();
            var pattern = new StringBuilder("^");
            for (int i = 0; i < want.Length; i++)
            {
                if (want[i] == '$' && i + 1 < want.Length && (want[i + 1] == 'n' || char.IsUpper(want[i + 1])))
                {
                    char name = want[++i];
                    if (name == 'n') pattern.Append(@"-?\d+");
                    else if (seen.Add(name)) pattern.Append($@"(?<{name}>-?\d+)");
                    else pattern.Append($@"\k<{name}>");
                    continue;
                }
                pattern.Append(Regex.Escape(want[i].ToString()));
            }
            return pattern.Append('$').ToString();
        }

        private static IEnumerator Mc50(List<string> rec)
        {
            yield return ReadRecord(rec, MacPasteboardScope.Named("ntk.mc50\0x"));
            yield return Call(rec, "create", done => Cb.CreatePasteboard(MacPasteboardCreationRequest.Named("ntk.mc50\0x"), r =>
                done($"[create success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
        }

        private static IEnumerator Mc51(List<string> rec)
        {
            var patterns = new[] { MacClipboardDetectionPattern.Links, (MacClipboardDetectionPattern)99 };
            yield return Call(rec, "patterns", done => Cb.DetectPatterns(patterns, null, r => done($"[patterns success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
            yield return Call(rec, "values", done => Cb.DetectValues(patterns, null, r => done($"[values success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)}]")));
        }

        private static IEnumerator Mc52(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-52"), null);
            foreach (var (name, filter) in new[]
                     {
                         ("nul", new[] { "public.utf8-plain-text\0x" }),
                         ("nul+text", new[] { "public.html\0x", "public.utf8-plain-text" }),
                     })
            {
                yield return Call(rec, "snapshot", done => Cb.Snapshot(filter, null, r =>
                    done($"[snapshot filter={name} success={(r.IsSuccess ? 1 : 0)}{Err(r.Error)} " +
                         $"items={r.Snapshot?.ItemTypes.Count.ToString() ?? "<null>"} " +
                         $"totalTypes={r.Snapshot?.ItemTypes.Sum(t => t.Count).ToString() ?? "<null>"} " +
                         $"matching={r.Snapshot?.MatchingItemIndexes.Count.ToString() ?? "<null>"}]")));
            }
        }

        private static IEnumerator Mc53(List<string> rec)
        {
            yield return CopyRecord(rec, MacClipboardContent.PlainText("NTK MC-53"), null);
            yield return ReadDataRecord(rec, "public.utf8-plain-text\0x", Encoding.UTF8.GetBytes("NTK MC-53"));
        }
    }
}
#endif
