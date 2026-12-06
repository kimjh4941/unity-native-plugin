#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The results of one run (VM test harness design v3, HM-4). Kept as an append-only list of lines
    /// (results-&lt;run&gt;.lines), so a later generation adds to what an earlier one wrote, and shown to the host
    /// as results-&lt;run&gt;.json:
    /// <c>{"run": …, "generations": [{"gen", "pid", "source"}], "items": [{"id", "gen", "outcome", "detail"}], "done": …}</c>.
    /// <c>done</c> is true only after the last generation wrote every item.
    /// </summary>
    public sealed class MacHarnessResults
    {
        public const string Pass = "pass";
        public const string Fail = "fail";
        public const string Skip = "skip";

        private const int MaxDetail = 3000;
        private static readonly Regex s_id = new(@"\A[a-z0-9]+(-[a-z0-9]+)*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_source = new(@"\A[a-z]+\z", RegexOptions.CultureInvariant);

        private readonly List<(int Gen, int Pid, string Source)> _generations = new();
        private readonly List<(string Id, int Gen, string Outcome, string Detail)> _items = new();

        public MacHarnessResults(string run)
        {
            if (!MacHarnessProtocol.IsHex32(run)) throw new ArgumentException("Not a run id.", nameof(run));
            Run = run;
        }

        public string Run { get; }
        public bool Done { get; private set; }
        public int ItemCount => _items.Count;

        /// <summary>The line to append for a generation that started.</summary>
        public static string GenerationLine(int gen, int pid, string source)
        {
            if (gen < 1 || pid < 1 || !s_source.IsMatch(source)) throw new ArgumentException("Not a generation line.");
            return $"gen {Num(gen)} {Num(pid)} {source}";
        }

        /// <summary>The line to append for an item. The detail keeps printable ASCII only, up to 3000 characters (stage 3-R records).</summary>
        public static string ItemLine(string id, int gen, string outcome, string detail)
        {
            if (!s_id.IsMatch(id)) throw new ArgumentException($"Not an item id: '{id}'.", nameof(id));
            if (gen < 1) throw new ArgumentOutOfRangeException(nameof(gen));
            if (outcome != Pass && outcome != Fail && outcome != Skip) throw new ArgumentException($"Not an outcome: '{outcome}'.");
            return $"item {id} {Num(gen)} {outcome} {CleanDetail(detail)}".TrimEnd();
        }

        public const string DoneLine = "done";

        /// <summary>Reads the lines file. Lines it does not know are a format error (the file is the player's own).</summary>
        public static MacHarnessResults FromLines(string run, string text)
        {
            var results = new MacHarnessResults(run);
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0) continue;
                if (line == DoneLine)
                {
                    results.Done = true;
                    continue;
                }
                string[] parts = line.Split(new[] { ' ' }, 5);
                if (parts[0] == "gen" && parts.Length == 4 && TryNum(parts[1], out int g) && TryNum(parts[2], out int pid))
                {
                    results._generations.Add((g, pid, parts[3]));
                    continue;
                }
                if (parts[0] == "item" && parts.Length >= 4 && s_id.IsMatch(parts[1]) && TryNum(parts[2], out int ig) &&
                    (parts[3] == Pass || parts[3] == Fail || parts[3] == Skip))
                {
                    results._items.Add((parts[1], ig, parts[3], parts.Length == 5 ? parts[4] : ""));
                    continue;
                }
                throw new FormatException("A results line is not gen, item or done.");
            }
            return results;
        }

        /// <summary>The JSON the host reads.</summary>
        public string ToJson()
        {
            var json = new StringBuilder();
            json.Append("{\"run\":\"").Append(Run).Append("\",\"generations\":[");
            for (int i = 0; i < _generations.Count; i++)
            {
                var g = _generations[i];
                if (i > 0) json.Append(',');
                json.Append("{\"gen\":").Append(Num(g.Gen)).Append(",\"pid\":").Append(Num(g.Pid))
                    .Append(",\"source\":\"").Append(g.Source).Append("\"}");
            }
            json.Append("],\"items\":[");
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (i > 0) json.Append(',');
                json.Append("{\"id\":\"").Append(item.Id).Append("\",\"gen\":").Append(Num(item.Gen))
                    .Append(",\"outcome\":\"").Append(item.Outcome).Append("\",\"detail\":\"").Append(Escape(item.Detail)).Append("\"}");
            }
            json.Append("],\"done\":").Append(Done ? "true" : "false").Append('}');
            return json.ToString();
        }

        private static string CleanDetail(string detail)
        {
            var clean = new StringBuilder();
            foreach (char c in detail)
            {
                if (clean.Length >= MaxDetail) break;
                clean.Append(c >= 0x20 && c < 0x7f ? c : '?');
            }
            return clean.ToString();
        }

        private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static bool TryNum(string text, out int value) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 1;
    }
}
