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
    /// internal anchors of the old namespaces (D-8), the #if guards (D-9) and values saved under the old names (D-10).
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

        [TestCase("JonghyunKim.NativeToolkit.Runtime.Dialog", "MacDialogLegacyNamespace")]
        [TestCase("JonghyunKim.NativeToolkit.Runtime.Notification", "MacNotificationLegacyNamespace")]
        public void TheOldNamespaceKeepsOnlyItsInternalAnchor(string oldNamespace, string anchor)
        {
            Type? type = RuntimeAssembly.GetType(oldNamespace + "." + anchor);
            Assert.IsNotNull(type);
            Assert.IsFalse(type!.IsVisible, "the anchor must stay internal");
            Type[] inNamespace = RuntimeAssembly.GetTypes().Where(t => t.Namespace == oldNamespace).ToArray();
            CollectionAssert.AreEqual(new[] { type }, inNamespace);
        }

        [TestCase("Runtime/macOS/Dialog/MacDialogTypes.cs", "UNITY_STANDALONE_OSX || UNITY_EDITOR")]
        [TestCase("Runtime/macOS/Dialog/MacIconConfiguration.cs", null)]
        [TestCase("Runtime/macOS/Notification/MacNotificationContentPayloads.cs", null)]
        [TestCase("Runtime/Dialog/MacDialogLegacyNamespace.cs", null)]
        [TestCase("Runtime/Notification/MacNotificationLegacyNamespace.cs", null)]
        public void TheMovedFilesKeepTheirGuard(string file, string? guard)
        {
            string[] ifs = File.ReadAllLines(Path.Combine(PackageRoot, file))
                .Select(l => l.Trim())
                .Where(l => l.StartsWith("#if", StringComparison.Ordinal))
                .ToArray();
            CollectionAssert.AreEqual(guard == null ? Array.Empty<string>() : new[] { "#if " + guard }, ifs);
        }

        /// <summary>
        /// The code of the package and of Assets names none of the nine old types. Comments and string literals are
        /// left out: the [MovedFrom] arguments, the 1.x "IconConfiguration" messages (D-11) and their expectations
        /// name old types on purpose, and comments tell where a type came from.
        /// </summary>
        [Test]
        public void NoSourceNamesAnOldType()
        {
            var oldName = new Regex(@"(?<![A-Za-z0-9_])(" + string.Join("|", OldNames) + @")(?![A-Za-z0-9_])");
            var hits = new List<string>();
            foreach (string root in new[] { PackageRoot, "Assets" })
            {
                foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string path = file.Replace('\\', '/');
                    if (path.Contains("/Documentation~/") || path.EndsWith("/MacMovedFromTests.cs", StringComparison.Ordinal)) continue;
                    string code = CodeOnly(File.ReadAllText(file));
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

        [Test]
        public void CodeOnlyDropsCommentsAndStringsButKeepsLines()
        {
            string code = CodeOnly("a // DialogButton\nb /* IconConfiguration\n */ c \"Dialog\\\"Options\" @\"x\"\"y\" $\"{z}\" 'q' DialogOptions\n");
            Assert.AreEqual("a \nb \n c \"\" \"\" \"\" '' DialogOptions\n", code);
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
                Assert.IsNotNull(holder);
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

        /// <summary>The source with comments and the contents of string and char literals removed; line breaks stay.</summary>
        internal static string CodeOnly(string source)
        {
            var code = new StringBuilder(source.Length);
            int i = 0;
            while (i < source.Length)
            {
                char c = source[i];
                char next = i + 1 < source.Length ? source[i + 1] : '\0';
                if (c == '/' && next == '/')
                {
                    while (i < source.Length && source[i] != '\n') i++;
                }
                else if (c == '/' && next == '*')
                {
                    int end = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    end = end < 0 ? source.Length : end + 2;
                    code.Append('\n', source.Substring(i, end - i).Count(ch => ch == '\n'));
                    i = end;
                }
                else if (c == '"' || ((c == '@' || c == '$') && (next == '"' || next == '@' || next == '$')))
                {
                    bool verbatim = false;
                    while (source[i] != '"')
                    {
                        if (source[i] == '@') verbatim = true;
                        i++;
                    }
                    i++;
                    while (i < source.Length)
                    {
                        if (source[i] == '\n') code.Append('\n');
                        if (!verbatim && source[i] == '\\') { i += 2; continue; }
                        if (source[i] == '"')
                        {
                            if (verbatim && i + 1 < source.Length && source[i + 1] == '"') { i += 2; continue; }
                            i++;
                            break;
                        }
                        i++;
                    }
                    code.Append("\"\"");
                }
                else if (c == '\'')
                {
                    i++;
                    while (i < source.Length && source[i] != '\'' && source[i] != '\n')
                    {
                        i += source[i] == '\\' ? 2 : 1;
                    }
                    i++;
                    code.Append("''");
                }
                else
                {
                    code.Append(c);
                    i++;
                }
            }
            return code.ToString();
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
