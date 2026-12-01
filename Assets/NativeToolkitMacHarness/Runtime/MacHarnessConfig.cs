#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>One step of a run: its name and the process generation that runs it.</summary>
    public readonly struct MacHarnessStep
    {
        public MacHarnessStep(int generation, string name)
        {
            Generation = generation;
            Name = name;
        }

        public int Generation { get; }
        public string Name { get; }

        public override string ToString() => $"{Generation.ToString(CultureInfo.InvariantCulture)}:{Name}";
    }

    /// <summary>
    /// What one run asks the test player to do (VM test harness design v3, HM-3): the run id, the port the
    /// player listens on, the steps, and the build token the host expects. A normal launch gets it as
    /// arguments (<c>open -n &lt;app&gt; --args -ntkRun … -ntkPort … -ntkSteps … -ntkToken …</c>) and saves it in
    /// the container; a cold start from a notification gets no arguments and reads the saved one.
    /// </summary>
    public sealed class MacHarnessConfig
    {
        private static readonly Regex s_stepName = new(@"\A[a-z0-9]+(-[a-z0-9]+)*\z", RegexOptions.CultureInvariant);

        public MacHarnessConfig(string run, int port, IReadOnlyList<MacHarnessStep> steps, string token, string? fixture = null)
        {
            Run = run;
            Port = port;
            Steps = steps;
            Token = token;
            Fixture = fixture;
        }

        public string Run { get; }
        public int Port { get; }
        public IReadOnlyList<MacHarnessStep> Steps { get; }
        public string Token { get; }

        /// <summary>
        /// The panel fixture the host made in the VM (<c>/private/tmp/ntk-uitest-&lt;id&gt;</c>, the helper's
        /// <c>SystemUI.PanelFixture</c>), or null when the run has none.
        /// </summary>
        public string? Fixture { get; }

        private static readonly Regex s_fixture = new(@"\A/private/tmp/ntk-uitest-[A-Za-z0-9-]+\z", RegexOptions.CultureInvariant);

        /// <summary>The highest generation any step names: the run is done when that generation has run its steps.</summary>
        public int LastGeneration
        {
            get
            {
                int last = 1;
                foreach (MacHarnessStep step in Steps) last = Math.Max(last, step.Generation);
                return last;
            }
        }

        /// <summary>
        /// Reads the arguments. Null when none of them is there (a cold start); throws
        /// <see cref="FormatException"/> when some are there and a value is missing or wrong.
        /// </summary>
        public static MacHarnessConfig? FromArguments(IReadOnlyList<string> args)
        {
            string? run = ValueAfter(args, "-ntkRun");
            string? port = ValueAfter(args, "-ntkPort");
            string? steps = ValueAfter(args, "-ntkSteps");
            string? token = ValueAfter(args, "-ntkToken");
            string? fixture = ValueAfter(args, "-ntkFixture");
            if (run == null && port == null && steps == null && token == null) return null;
            return Create(run, port, steps, token, fixture);
        }

        /// <summary>The saved form: one "key=value" line each.</summary>
        public string ToFileText() =>
            $"run={Run}\nport={Port.ToString(CultureInfo.InvariantCulture)}\nsteps={StepsText(Steps)}\ntoken={Token}\n" +
            (Fixture != null ? $"fixture={Fixture}\n" : "");

        /// <summary>Reads <see cref="ToFileText"/>; throws <see cref="FormatException"/> on anything else.</summary>
        public static MacHarnessConfig FromFileText(string text)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0) continue;
                int equals = line.IndexOf('=');
                if (equals <= 0) throw new FormatException("A saved config line is not key=value.");
                values[line.Substring(0, equals)] = line.Substring(equals + 1);
            }
            values.TryGetValue("run", out string? run);
            values.TryGetValue("port", out string? port);
            values.TryGetValue("steps", out string? steps);
            values.TryGetValue("token", out string? token);
            values.TryGetValue("fixture", out string? fixture);
            return Create(run, port, steps, token, fixture);
        }

        /// <summary>
        /// Reads "1:a,1:b,2:c". Generations start at 1, never go down, and never skip one; names are lower-case
        /// words joined by '-'; a (generation, name) pair appears once.
        /// </summary>
        public static IReadOnlyList<MacHarnessStep> ParseSteps(string text)
        {
            var steps = new List<MacHarnessStep>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int previous = 1;
            foreach (string part in text.Split(','))
            {
                int colon = part.IndexOf(':');
                if (colon <= 0) throw new FormatException($"A step is not <generation>:<name>: '{part}'.");
                string genText = part.Substring(0, colon);
                string name = part.Substring(colon + 1);
                if (!int.TryParse(genText, NumberStyles.None, CultureInfo.InvariantCulture, out int gen) ||
                    gen < 1 || genText != gen.ToString(CultureInfo.InvariantCulture))
                    throw new FormatException($"Not a generation: '{genText}'.");
                if (!s_stepName.IsMatch(name)) throw new FormatException($"Not a step name: '{name}'.");
                if (steps.Count == 0 && gen != 1) throw new FormatException("The first step must be of generation 1.");
                if (gen < previous || gen > previous + 1) throw new FormatException($"Generation {gen} after {previous}.");
                if (!seen.Add(part)) throw new FormatException($"The step '{part}' appears twice.");
                previous = gen;
                steps.Add(new MacHarnessStep(gen, name));
            }
            return steps;
        }

        public static string StepsText(IReadOnlyList<MacHarnessStep> steps)
        {
            var text = new StringBuilder();
            foreach (MacHarnessStep step in steps)
            {
                if (text.Length > 0) text.Append(',');
                text.Append(step);
            }
            return text.ToString();
        }

        private static MacHarnessConfig Create(string? run, string? port, string? steps, string? token, string? fixture = null)
        {
            if (fixture != null && !s_fixture.IsMatch(fixture)) throw new FormatException("The fixture is not /private/tmp/ntk-uitest-<id>.");
            if (!MacHarnessProtocol.IsHex32(run)) throw new FormatException("The run id is missing or not 32 hex digits.");
            if (!MacHarnessProtocol.IsHex32(token)) throw new FormatException("The build token is missing or not 32 hex digits.");
            if (port == null || !int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out int portNumber) ||
                portNumber < 1024 || portNumber > 65535)
                throw new FormatException("The port is missing or not in 1024-65535.");
            if (string.IsNullOrEmpty(steps)) throw new FormatException("The steps are missing.");
            return new MacHarnessConfig(run!, portNumber, ParseSteps(steps!), token!, fixture);
        }

        private static string? ValueAfter(IReadOnlyList<string> args, string name)
        {
            for (int i = 0; i < args.Count; i++)
            {
                if (args[i] != name) continue;
                return i + 1 < args.Count ? args[i + 1] : "";
            }
            return null;
        }
    }
}
