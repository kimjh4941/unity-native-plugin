#nullable enable

namespace JonghyunKim.NativeToolkit.Editor.macOS
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Puts the notification installer into the Main.cpp of an exported macOS Xcode project (stage 1
    /// spike, MU-2 form 2): a declaration at file scope and a call right before
    /// <c>return PlayerMain(argc, argv);</c>. Each part sits between marker lines, so applying it again
    /// replaces it instead of adding a second copy, and <paramref name="install"/> false removes it.
    /// </summary>
    internal static class MacMainCppPatch
    {
        internal const string DeclBegin = "// native-toolkit: notification install declaration (begin)";
        internal const string DeclEnd = "// native-toolkit: notification install declaration (end)";
        internal const string CallBegin = "    // native-toolkit: notification install (begin)";
        internal const string CallEnd = "    // native-toolkit: notification install (end)";

        private const string Call = "PlayerMain(argc, argv)";
        private static readonly Regex MainSignature = new Regex(@"^int\s+main\s*\(", RegexOptions.Multiline);

        internal static string Apply(string source, bool install)
        {
            string text = Remove(Remove(source, DeclBegin, DeclEnd), CallBegin, CallEnd);
            if (!install)
                return text;

            int calls = Count(text, Call);
            if (calls != 1)
                throw new InvalidOperationException($"Main.cpp has {calls} calls of {Call}; expected exactly 1.");
            Match main = MainSignature.Match(text);
            if (!main.Success)
                throw new InvalidOperationException("Main.cpp has no 'int main(' at the start of a line.");

            string decl = DeclBegin + "\n" +
                          "extern \"C\" int ntk_notification_install(void); // NativeToolkitC/Notification.h\n" +
                          DeclEnd + "\n\n";
            text = text.Insert(main.Index, decl);

            int callAt = text.IndexOf(Call, StringComparison.Ordinal);
            int lineStart = text.LastIndexOf('\n', callAt) + 1;
            string call = CallBegin + "\n" +
                          "    // Installs the notification delegate before NSApplication finishes launching, so a\n" +
                          "    // notification click that launched the app is delivered and classified as the launch.\n" +
                          "    (void)ntk_notification_install();\n" +
                          CallEnd + "\n";
            return text.Insert(lineStart, call);
        }

        private static string Remove(string text, string begin, string end)
        {
            int b = text.IndexOf(begin, StringComparison.Ordinal);
            if (b < 0)
                return text;
            int e = text.IndexOf(end, b, StringComparison.Ordinal);
            if (e < 0)
                throw new InvalidOperationException($"Main.cpp has '{begin.Trim()}' without its end marker.");
            int lineStart = text.LastIndexOf('\n', Math.Max(0, b - 1)) + 1;
            int lineEnd = text.IndexOf('\n', e);
            lineEnd = lineEnd < 0 ? text.Length : lineEnd + 1;
            // Also drop the blank line the declaration block adds after itself.
            if (lineEnd < text.Length && text[lineEnd] == '\n' && begin == DeclBegin)
                lineEnd++;
            return text.Remove(lineStart, lineEnd - lineStart);
        }

        private static int Count(string text, string value)
        {
            int count = 0;
            for (int i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + value.Length, StringComparison.Ordinal))
                count++;
            return count;
        }
    }
}
