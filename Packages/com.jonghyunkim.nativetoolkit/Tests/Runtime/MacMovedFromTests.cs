#nullable enable

namespace JonghyunKim.NativeToolkit.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Text.RegularExpressions;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
    using NUnit.Framework;
    using UnityEditor;

    /// <summary>
    /// Stage 4 of the macOS C ABI move renamed the seven prefix-less macOS types and deleted two
    /// (artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v3.md). These tests hold
    /// the rename in place: the Mac prefix (D-7), [MovedFrom] (D-2), the deleted and old names (D-3, D-7), the
    /// old namespaces being gone (D-8 as the user changed it on 2026-12-05), the #if guards (D-9) and values saved
    /// under the old names (D-10).
    /// </summary>
    public sealed class MacMovedFromTests
    {
        private const string PackageRoot = "Packages/com.jonghyunkim.nativetoolkit";

        private static readonly (Type Type, string OldNamespace, string OldName)[] Renamed =
        {
            (typeof(MacDialogButton), "JonghyunKim.NativeToolkit.Runtime.Dialog", "DialogButton"),
            (typeof(MacDialogOptions), "JonghyunKim.NativeToolkit.Runtime.Dialog", "DialogOptions"),
            (typeof(MacIconConfiguration), "JonghyunKim.NativeToolkit.Runtime.Common", "IconConfiguration"),
            (typeof(MacNotificationContentPayload), "JonghyunKim.NativeToolkit.Runtime.Notification", "NotificationContentPayload"),
            (typeof(MacNotificationAttachmentPayload), "JonghyunKim.NativeToolkit.Runtime.Notification", "NotificationAttachmentPayload"),
            (typeof(MacTimeIntervalTriggerPayload), "JonghyunKim.NativeToolkit.Runtime.Notification", "TimeIntervalTriggerPayload"),
            (typeof(MacCalendarTriggerPayload), "JonghyunKim.NativeToolkit.Runtime.Notification", "CalendarTriggerPayload"),
        };

        private static readonly string[] OldNames =
        {
            "DialogButtonsWrapper", "DialogButton", "DialogOptions", "IconConfiguration", "NotificationContentPayload",
            "NotificationAttachmentPayload", "TimeIntervalTriggerPayload", "CalendarTriggerPayload", "LocationTriggerPayload",
        };

        private static Assembly RuntimeAssembly => typeof(MacDialogButton).Assembly;

        [Test]
        public void TheTopLevelPublicTypesOfTheMacNamespacesStartWithMac()
        {
            string[] unprefixed = RuntimeAssembly.GetTypes()
                .Where(t => t.IsPublic && t.Namespace != null && t.Namespace.StartsWith("JonghyunKim.NativeToolkit.Runtime.macOS", StringComparison.Ordinal))
                .Where(t => !t.Name.StartsWith("Mac", StringComparison.Ordinal))
                .Select(t => t.FullName!)
                .ToArray();
            CollectionAssert.IsEmpty(unprefixed);
        }

        [Test]
        public void TheSevenRenamedTypesNameTheirOldNamespaceAndNameInMovedFrom()
        {
            foreach (var (type, oldNamespace, oldName) in Renamed)
            {
                CustomAttributeData[] movedFrom = type.GetCustomAttributesData()
                    .Where(a => a.AttributeType.FullName == "UnityEngine.Scripting.APIUpdating.MovedFromAttribute")
                    .ToArray();
                Assert.AreEqual(1, movedFrom.Length, type.Name);
                IList<CustomAttributeTypedArgument> args = movedFrom[0].ConstructorArguments;
                // MovedFromAttribute(bool autoUpdateAPI, string sourceNamespace, string sourceAssembly, string sourceClassName)
                Assert.AreEqual(4, args.Count, type.Name);
                Assert.AreEqual(false, args[0].Value, type.Name);
                Assert.AreEqual(oldNamespace, args[1].Value, type.Name);
                Assert.IsNull(args[2].Value, type.Name);
                Assert.AreEqual(oldName, args[3].Value, type.Name);
            }
        }

        [Test]
        public void NoTypeOfThePackageHasAnOldName()
        {
            string[] found = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("NativeToolkit", StringComparison.Ordinal))
                .SelectMany(a => a.GetTypes())
                .Where(t => OldNames.Contains(t.Name))
                .Select(t => t.FullName!)
                .ToArray();
            CollectionAssert.IsEmpty(found);
        }

        /// <summary>
        /// The four namespaces that only the macOS types declared in 1.14.0 are gone in 1.15.0: a 1.x "using" of one
        /// of them no longer compiles, on any platform, and the manual tells users to change or delete it (the
        /// user's decision, 2026-12-05). Runtime.Common stays, for UnityMainThreadDispatcher.
        /// </summary>
        [TestCase("JonghyunKim.NativeToolkit.Runtime.Dialog", "Runtime/Dialog")]
        [TestCase("JonghyunKim.NativeToolkit.Runtime.Notification", "Runtime/Notification")]
        [TestCase("JonghyunKim.NativeToolkit.Runtime.Share", "Runtime/Share")]
        [TestCase("JonghyunKim.NativeToolkit.Runtime.Clipboard", "Runtime/Clipboard")]
        public void TheOldNamespaceIsGone(string oldNamespace, string oldFolder)
        {
            string[] inNamespace = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("NativeToolkit", StringComparison.Ordinal))
                .SelectMany(a => a.GetTypes())
                .Where(t => t.Namespace == oldNamespace)
                .Select(t => t.FullName!)
                .ToArray();
            CollectionAssert.IsEmpty(inNamespace);
            Assert.IsFalse(Directory.Exists(Path.Combine(PackageRoot, oldFolder)), oldFolder + " should be gone");
        }

        [TestCase("Runtime/macOS/Dialog/MacDialogTypes.cs", "UNITY_STANDALONE_OSX || UNITY_EDITOR")]
        [TestCase("Runtime/macOS/Dialog/MacIconConfiguration.cs", null)]
        [TestCase("Runtime/macOS/Notification/MacNotificationContentPayloads.cs", null)]
        public void TheMovedFilesKeepTheirGuard(string file, string? guard)
        {
            string[] ifs = File.ReadAllLines(Path.Combine(PackageRoot, file))
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("#if", StringComparison.Ordinal))
                .ToArray();
            CollectionAssert.AreEqual(guard == null ? Array.Empty<string>() : new[] { "#if " + guard }, ifs);
        }

        /// <summary>
        /// The code of the package and of Assets names none of the nine old types. Comments and the text of string
        /// literals are left out: the [MovedFrom] arguments, the 1.x "IconConfiguration" messages (D-11) and their
        /// expectations name old types on purpose, and comments tell where a type came from. The holes of
        /// interpolated strings and the cref values of comments stay, as they are code.
        /// </summary>
        [Test]
        public void NoSourceNamesAnOldType()
        {
            // "_" is not a boundary: a test method named DialogButton_Shows still names the old type (common.md).
            var oldName = new Regex(@"(?<![A-Za-z0-9])(" + string.Join("|", OldNames) + @")(?![A-Za-z0-9])");
            var hits = new List<string>();
            foreach (string root in new[] { PackageRoot, "Assets" })
            {
                foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string path = file.Replace('\\', '/');
                    if (path.Contains("/Documentation~/") || path.EndsWith("/MacMovedFromTests.cs", StringComparison.Ordinal)) continue;
                    string source = File.ReadAllText(file);
                    string code = CodeOnly(source);
                    if (code.Count(c => c == '\n') != source.Count(c => c == '\n'))
                    {
                        hits.Add($"{path}: CodeOnly lost the line count, so the line numbers below would be wrong");
                    }
                    string[] lines = code.Split('\n');
                    for (int i = 0; i < lines.Length; i++)
                    {
                        Match match = oldName.Match(lines[i]);
                        if (match.Success) hits.Add($"{path}:{i + 1}: {match.Value}");
                    }
                }
            }
            CollectionAssert.IsEmpty(hits);
        }

        [TestCase("a // DialogButton\nb /* IconConfiguration\n */ c \"Dialog\\\"Options\" @\"x\"\"y\" 'q' DialogOptions\n", "a \nb \n c \"\" \"\" '' DialogOptions\n")]
        [TestCase("$\"{typeof(DialogOptions)}\"", " typeof(DialogOptions) \"\"")]
        [TestCase("$\"a{(x ? \"it's\" : \"b\")}c\" DialogButton\nz", " (x ? \"\" : \"\") \"\" DialogButton\nz")]
        [TestCase("$\"{{DialogButton}}\"", "\"\"")]
        [TestCase("$@\"x{Foo}\"\"y\n\"", " Foo \n\"\"")]
        [TestCase("/// <see cref=\"IconConfiguration.IconType\"/>\nx", " IconConfiguration.IconType \nx")]
        [TestCase("\"\"\"\nDialogButton\n\"\"\" x", "\n\n\"\" x")]
        [TestCase("$$\"\"\"{x}{{DialogButton}}\"\"\"", " DialogButton \"\"")]
        [TestCase("'\"' DialogButton", "'' DialogButton")]
        [TestCase("'\\'' a", "'' a")]
        [TestCase("\"\" DialogButton", "\"\" DialogButton")]
        [TestCase("$\"{x:N2}\"", " x:N2 \"\"")]
        public void CodeOnlyKeepsCodeHolesAndCrefsButDropsCommentsAndStringText(string source, string code)
        {
            Assert.AreEqual(code, CodeOnly(source));
        }

        /// <summary>
        /// Values saved under the old names before the rename load as the new types (D-10). The YAML was saved by
        /// this holder with the 1.14.0 types (IconConfiguration and the four notification payloads, the
        /// [Serializable] ones). Unity does not keep nullable value fields, so only the others are compared.
        /// </summary>
        [Test]
        public void ValuesSavedUnderTheOldNamesLoadAsTheMacTypes()
        {
            const string folder = "Assets/__MacMovedFromTests";
            string path = folder + "/holder.asset";
            Assert.IsFalse(Directory.Exists(folder), folder + " is left from an earlier run");
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(path, LegacyYaml, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var holder = AssetDatabase.LoadAssetAtPath<MacLegacySerializeReferenceHolder>(path);
                Assert.IsNotNull(holder, "the holder did not load: its script must keep the GUID the YAML names (67c7b668aa3743c29feb5b0492860224)");
                Assert.AreEqual(5, holder.values.Count);

                var icon = holder.values[0] as MacIconConfiguration;
                Assert.IsNotNull(icon, Describe(holder.values[0]));
                Assert.AreEqual(MacIconConfiguration.IconType.NamedImage, icon!.type);
                Assert.AreEqual("LegacyIcon", icon.value);
                CollectionAssert.AreEqual(new[] { "#FF0000", "blue" }, icon.colors);

                var content = holder.values[1] as MacNotificationContentPayload;
                Assert.IsNotNull(content, Describe(holder.values[1]));
                Assert.AreEqual("legacy-id", content!.id);
                Assert.AreEqual("Legacy title", content.title);
                Assert.AreEqual("Legacy subtitle", content.subtitle);
                Assert.AreEqual("Legacy body", content.body);
                Assert.AreEqual("default", content.sound);
                Assert.AreEqual("legacy-category", content.categoryIdentifier);
                Assert.AreEqual("timeSensitive", content.interruptionLevel);
                Assert.AreEqual("legacy-thread", content.threadIdentifier);
                Assert.AreEqual("legacy-target", content.targetContentIdentifier);
                Assert.AreEqual("legacy-filter", content.filterCriteria);
                Assert.AreEqual(1, content.attachments.Length);
                Assert.AreEqual("legacy-attachment", content.attachments[0].identifier);
                Assert.AreEqual("file:///legacy/a.png", content.attachments[0].fileURL);

                var attachment = holder.values[2] as MacNotificationAttachmentPayload;
                Assert.IsNotNull(attachment, Describe(holder.values[2]));
                Assert.AreEqual("legacy-alone", attachment!.identifier);
                Assert.AreEqual("file:///legacy/b.png", attachment.fileURL);

                var interval = holder.values[3] as MacTimeIntervalTriggerPayload;
                Assert.IsNotNull(interval, Describe(holder.values[3]));
                Assert.AreEqual(42.5, interval!.interval);
                Assert.IsTrue(interval.repeats);

                var calendar = holder.values[4] as MacCalendarTriggerPayload;
                Assert.IsNotNull(calendar, Describe(holder.values[4]));
                Assert.IsTrue(calendar!.repeats);
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (File.Exists(folder + ".meta")) File.Delete(folder + ".meta");
            }
        }

        private static string Describe(object? value) => value == null ? "null (the old type name was not moved)" : value.GetType().FullName!;

        private static readonly Regex Cref = new Regex("cref\\s*=\\s*\"([^\"]*)\"");

        /// <summary>
        /// The code of a C# source: comments and the text of string and char literals removed, line breaks kept. The
        /// expressions in the holes of interpolated strings stay (they are code), and so do the cref values of the
        /// comments (they name types).
        /// </summary>
        internal static string CodeOnly(string source)
        {
            var code = new StringBuilder(source.Length);
            int i = 0;
            ScanCode(source, ref i, code, 0);
            return code.ToString();
        }

        // Code up to the end, or (holeBraces > 0) up to the holeBraces '}' that close the hole it is in.
        private static void ScanCode(string s, ref int i, StringBuilder code, int holeBraces)
        {
            int depth = 0;
            while (i < s.Length)
            {
                char c = s[i];
                char next = i + 1 < s.Length ? s[i + 1] : '\0';
                if (holeBraces > 0 && c == '}' && depth == 0 && Repeats(s, i, '}', holeBraces)) return;
                if (c == '{') depth++;
                if (c == '}') depth--;
                if (c == '/' && next == '/')
                {
                    int end = s.IndexOf('\n', i);
                    if (end < 0) end = s.Length;
                    Crefs(s.Substring(i, end - i), code);
                    i = end;
                }
                else if (c == '/' && next == '*')
                {
                    int end = s.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? s.Length : end + 2;
                    string comment = s.Substring(i, end - i);
                    Crefs(comment, code);
                    code.Append('\n', comment.Count(ch => ch == '\n'));
                    i = end;
                }
                else if (c == '"' || ((c == '$' || c == '@') && StartsString(s, i)))
                {
                    ScanString(s, ref i, code);
                }
                else if (c == '\'')
                {
                    i++;
                    if (i < s.Length && s[i] == '\\') i += 2;
                    else i++;
                    while (i < s.Length && s[i] != '\'' && s[i] != '\n') i++;
                    if (i < s.Length && s[i] == '\'') i++;
                    code.Append("''");
                }
                else
                {
                    code.Append(c);
                    i++;
                }
            }
        }

        private static bool StartsString(string s, int i)
        {
            while (i < s.Length && (s[i] == '$' || s[i] == '@')) i++;
            return i < s.Length && s[i] == '"';
        }

        private static bool Repeats(string s, int i, char c, int count)
        {
            for (int k = 0; k < count; k++)
            {
                if (i + k >= s.Length || s[i + k] != c) return false;
            }
            return true;
        }

        private static void Crefs(string comment, StringBuilder code)
        {
            foreach (Match m in Cref.Matches(comment)) code.Append(' ').Append(m.Groups[1].Value).Append(' ');
        }

        private static void ScanString(string s, ref int i, StringBuilder code)
        {
            int dollars = 0;
            bool verbatim = false;
            while (s[i] != '"')
            {
                if (s[i] == '$') dollars++;
                else verbatim = true;
                i++;
            }
            int quotes = 0;
            while (i + quotes < s.Length && s[i + quotes] == '"') quotes++;
            bool raw = quotes >= 3;
            if (!raw && quotes == 2)
            {
                // The empty string "" (or $"", @"").
                i += 2;
                code.Append("\"\"");
                return;
            }
            i += raw ? quotes : 1;
            int holeBraces = raw ? Math.Max(dollars, 1) : 1;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '\n') code.Append('\n');
                if (raw)
                {
                    if (c == '"' && Repeats(s, i, '"', quotes)) { i += quotes; break; }
                }
                else
                {
                    if (!verbatim && c == '\\') { i += 2; continue; }
                    if (c == '"')
                    {
                        if (verbatim && i + 1 < s.Length && s[i + 1] == '"') { i += 2; continue; }
                        i++;
                        break;
                    }
                    if (c == '\n' && !verbatim) { i++; break; }
                }
                if (dollars > 0 && c == '{')
                {
                    if (!raw && i + 1 < s.Length && s[i + 1] == '{') { i += 2; continue; }
                    if (Repeats(s, i, '{', holeBraces))
                    {
                        i += holeBraces;
                        code.Append(' ');
                        ScanCode(s, ref i, code, holeBraces);
                        code.Append(' ');
                        i += holeBraces;
                        continue;
                    }
                }
                i++;
            }
            code.Append("\"\"");
        }

        // Saved on 2026-12-02 by MacLegacySerializeReferenceHolder with the types as 1.14.0 had them (before the
        // rename): IconConfiguration in Runtime.Common and the notification payloads in Runtime.Notification.
        private const string LegacyYaml = @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 67c7b668aa3743c29feb5b0492860224, type: 3}
  m_Name: holder
  m_EditorClassIdentifier: NativeToolkit.Runtime.Tests::JonghyunKim.NativeToolkit.Tests.MacLegacySerializeReferenceHolder
  values:
  - rid: 1442363599018000384
  - rid: 1442363599018000385
  - rid: 1442363599018000386
  - rid: 1442363599018000387
  - rid: 1442363599018000388
  references:
    version: 2
    RefIds:
    - rid: 1442363599018000384
      type: {class: IconConfiguration, ns: JonghyunKim.NativeToolkit.Runtime.Common, asm: NativeToolkit.Runtime}
      data:
        type: 2
        value: LegacyIcon
        colors:
        - '#FF0000'
        - blue
    - rid: 1442363599018000385
      type: {class: NotificationContentPayload, ns: JonghyunKim.NativeToolkit.Runtime.Notification, asm: NativeToolkit.Runtime}
      data:
        id: legacy-id
        title: Legacy title
        subtitle: Legacy subtitle
        body: Legacy body
        sound: default
        categoryIdentifier: legacy-category
        interruptionLevel: timeSensitive
        threadIdentifier: legacy-thread
        targetContentIdentifier: legacy-target
        filterCriteria: legacy-filter
        attachments:
        - identifier: legacy-attachment
          fileURL: file:///legacy/a.png
    - rid: 1442363599018000386
      type: {class: NotificationAttachmentPayload, ns: JonghyunKim.NativeToolkit.Runtime.Notification, asm: NativeToolkit.Runtime}
      data:
        identifier: legacy-alone
        fileURL: file:///legacy/b.png
    - rid: 1442363599018000387
      type: {class: TimeIntervalTriggerPayload, ns: JonghyunKim.NativeToolkit.Runtime.Notification, asm: NativeToolkit.Runtime}
      data:
        interval: 42.5
        repeats: 1
    - rid: 1442363599018000388
      type: {class: CalendarTriggerPayload, ns: JonghyunKim.NativeToolkit.Runtime.Notification, asm: NativeToolkit.Runtime}
      data:
        repeats: 1
";
    }
}
