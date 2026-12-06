#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The lines between the macOS test player and the UI helper in the VM (artifact/topics/macos-c-abi-2,
    /// VM test harness design v3, HM-1): the player listens on 127.0.0.1, the helper connects. The iOS lines
    /// (Tests/PlayMode/IosUiDriverProtocol.cs) with a process generation on every line, so that a player that a
    /// notification click started again (a cold start) is told from the one before it.
    /// </summary>
    /// <remarks>
    /// <code>
    /// player → helper  HELLO &lt;run&gt; &lt;gen&gt; &lt;bundle id&gt; &lt;pid&gt; &lt;Base64 app path&gt; &lt;build token&gt;
    /// helper → player  READY &lt;run&gt; &lt;gen&gt;
    /// player → helper  &lt;gen&gt;:&lt;n&gt; &lt;command&gt; [&lt;arg&gt; ...]
    /// helper → player  &lt;gen&gt;:&lt;n&gt; ok [&lt;value&gt;] | &lt;gen&gt;:&lt;n&gt; fail &lt;reason&gt;
    /// player → helper  BYE &lt;run&gt;             helper → player  BYE ok
    /// </code>
    /// No Unity API, so EditMode checks it (MacHarnessProtocolTests).
    /// </remarks>
    public static class MacHarnessProtocol
    {
        /// <summary>A line is at most this many UTF-8 bytes, newline excluded.</summary>
        public const int MaxLineBytes = 4096;

        /// <summary>The helper's answer to <see cref="Bye"/>.</summary>
        public const string ByeOk = "BYE ok";

        /// <summary>The wait for a command that does not press a system screen.</summary>
        public const float AnswerTimeoutSeconds = 30f;

        /// <summary>The wait for a screen command (the helper gives itself 60 s and closes what it opened on failure).</summary>
        public const float ScreenAnswerTimeoutSeconds = 120f;

        /// <summary>How long the player waits for the helper to connect after it starts listening (HM-1).</summary>
        public const float HelperWaitSeconds = 120f;

        /// <summary>The commands of HM-5 that press or look at a system screen.</summary>
        public static readonly HashSet<string> ScreenCommands = new()
        {
            "alert-tap", "alert-absent", "panel-cancel", "panel-choose", "picker-escape", "picker-absent",
            "permission-answer",
            // Stage 3-R (the helper may wait up to 60 s for the screen, plus its checks).
            "alert-key", "alert-check", "alert-help", "panel-disabled", "panel-choose-many", "panel-confirm",
            "picker-present", "picker-choose-copy", "banner-click-live", "banner-action", "banner-action-absent",
            "banner-reply", "permission-absent",
        };

        // \A and \z, not ^ and $: .NET's $ also matches before a final "\n" (iOS implementation review v1, Codex C-4).
        private static readonly Regex s_command = new(@"\A[a-z]+(-[a-z]+)*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_argument = new(@"\A[A-Za-z0-9+/=-]+\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_hex32 = new(@"\A[0-9a-f]{32}\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_reason = new(@"\A[a-z0-9]+(-[a-z0-9]+)*\z", RegexOptions.CultureInvariant);
        private static readonly Regex s_bundle = new(@"\A[A-Za-z0-9.-]+\z", RegexOptions.CultureInvariant);

        /// <summary>A new run id: 32 lower-case hex digits.</summary>
        public static string NewRun() => Guid.NewGuid().ToString("N");

        /// <summary>Whether <paramref name="value"/> is a run id or a build token (32 lower-case hex digits).</summary>
        public static bool IsHex32(string? value) => value != null && s_hex32.IsMatch(value);

        /// <summary>A string argument: Base64 of its UTF-8 bytes.</summary>
        public static string Base64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

        public static string Hello(string run, int generation, string bundleId, int pid, string appPath, string token)
        {
            RequireHex32(run, nameof(run));
            RequireGeneration(generation);
            RequireHex32(token, nameof(token));
            if (!s_bundle.IsMatch(bundleId)) throw new ArgumentException($"Not a bundle id: '{bundleId}'.", nameof(bundleId));
            if (pid <= 0) throw new ArgumentOutOfRangeException(nameof(pid));
            if (string.IsNullOrEmpty(appPath)) throw new ArgumentException("The app path is empty.", nameof(appPath));
            return Limit($"HELLO {run} {Num(generation)} {bundleId} {Num(pid)} {Base64(appPath)} {token}");
        }

        /// <summary>Whether <paramref name="line"/> is the helper's READY for this run and generation.</summary>
        public static bool IsReady(string line, string run, int generation) => line == $"READY {run} {Num(generation)}";

        public static string Bye(string run)
        {
            RequireHex32(run, nameof(run));
            return $"BYE {run}";
        }

        /// <summary>
        /// A request line. The command is lower-case words joined by '-'; each argument is either raw
        /// (letters, digits and '-') or Base64 (<see cref="Base64"/>), never empty.
        /// </summary>
        public static string Request(int generation, int number, string command, IReadOnlyList<string> args)
        {
            RequireGeneration(generation);
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number), "Request numbers start at 1.");
            if (!s_command.IsMatch(command)) throw new ArgumentException($"Not a command: '{command}'.", nameof(command));
            var line = new StringBuilder($"{Num(generation)}:{Num(number)} {command}");
            foreach (string arg in args)
            {
                if (!s_argument.IsMatch(arg))
                    throw new ArgumentException($"An argument of {command} is empty or not raw/Base64: '{arg}'. Use Base64() for text.");
                line.Append(' ').Append(arg);
            }
            return Limit(line.ToString());
        }

        /// <summary>
        /// Reads an answer line: "&lt;gen&gt;:&lt;n&gt; ok", "&lt;gen&gt;:&lt;n&gt; ok &lt;value&gt;" or
        /// "&lt;gen&gt;:&lt;n&gt; fail &lt;reason&gt;". <paramref name="answer"/> is the part after the key.
        /// False for anything else, including a reason outside the fixed words' alphabet.
        /// </summary>
        public static bool TryParseAnswer(string line, out int generation, out int number, out string answer)
        {
            generation = 0;
            number = 0;
            answer = "";
            int space = line.IndexOf(' ');
            if (space <= 0) return false;
            string key = line.Substring(0, space);
            int colon = key.IndexOf(':');
            if (colon <= 0 || !TryNum(key.Substring(0, colon), out int g) || !TryNum(key.Substring(colon + 1), out int n))
                return false;
            string rest = line.Substring(space + 1);
            bool ok = rest == "ok" || (rest.StartsWith("ok ", StringComparison.Ordinal) && rest.Length > 3 && rest.IndexOf('\n') < 0);
            bool fail = rest.StartsWith("fail ", StringComparison.Ordinal) && s_reason.IsMatch(rest.Substring(5));
            if (!ok && !fail) return false;
            generation = g;
            number = n;
            answer = rest;
            return true;
        }

        /// <summary>Whether an answer counts as success: "ok" or "ok &lt;value&gt;" only.</summary>
        public static bool IsSuccess(string answer) =>
            answer == "ok" || answer.StartsWith("ok ", StringComparison.Ordinal);

        /// <summary>The value of "ok &lt;value&gt;", or "".</summary>
        public static string ValueOf(string answer) =>
            answer.StartsWith("ok ", StringComparison.Ordinal) ? answer.Substring(3) : "";

        /// <summary>How long the player waits for the answer to <paramref name="command"/>.</summary>
        public static float AnswerTimeoutFor(string command) =>
            ScreenCommands.Contains(command) ? ScreenAnswerTimeoutSeconds : AnswerTimeoutSeconds;

        private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static bool TryNum(string text, out int value) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 1 &&
            text == Num(value);

        private static void RequireGeneration(int generation)
        {
            if (generation < 1) throw new ArgumentOutOfRangeException(nameof(generation), "Generations start at 1.");
        }

        private static void RequireHex32(string value, string name)
        {
            if (!IsHex32(value)) throw new ArgumentException($"Not 32 lower-case hex digits: '{value}'.", name);
        }

        private static string Limit(string line)
        {
            if (Encoding.UTF8.GetByteCount(line) > MaxLineBytes)
                throw new ArgumentException($"A harness line is limited to {MaxLineBytes} bytes.");
            return line;
        }
    }
}
