#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// The macOS C ABI declarations against the headers of the C ABI the package links
    /// (artifact/topics/macos-c-abi-2, MU-12; 3-S design v3, 1.4). The headers are read from the package's own
    /// MacLibraryCApi.framework, so the check runs wherever the package is and always against the version that
    /// is linked. It also runs in the iOS and Android profiles: the declarations compile in every Editor.
    /// </summary>
    public sealed class MacCApiDeclarationTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";
        private const string RuntimeMac = "Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS";

        /// <summary>
        /// The <c>__Internal</c> functions declared in the package's macOS namespaces. Extended as each feature
        /// moves to the C ABI (stage 3), with the types, fields and constants of what it adds (R-12).
        /// </summary>
        private static readonly string[] Expected =
        {
            "ntk_version",
            // Dialog (artifact/macos/dialog, C ABI design v3, D-16).
            "ntk_dialog_show_alert_async",
            "ntk_dialog_show_open_panel_async",
            "ntk_dialog_show_save_panel_async",
            "ntk_dialog_result_button_index",
            "ntk_dialog_result_button_title",
            "ntk_dialog_result_suppression_checked",
            "ntk_dialog_result_path_count",
            "ntk_dialog_result_path_at",
            "ntk_dialog_result_directory",
            "ntk_dialog_result_save_path",
            "ntk_dialog_result_free",
            // Share (artifact/macos/share, C ABI design v3, D-9).
            "ntk_share_content_async",
            "ntk_share_with_service_async",
            "ntk_share_result_completed",
            "ntk_share_result_service_name",
            "ntk_share_result_free",
            // Common.h values handed over by a completion, and Clipboard (artifact/macos/clipboard, C ABI design v5, D-10).
            "ntk_string_data",
            "ntk_string_size",
            "ntk_string_free",
            "ntk_bytes_data",
            "ntk_bytes_size",
            "ntk_bytes_free",
            "ntk_clipboard_copy_async",
            "ntk_clipboard_append_async",
            "ntk_clipboard_read_async",
            "ntk_clipboard_read_data_async",
            "ntk_clipboard_get_snapshot_async",
            "ntk_clipboard_clear_async",
            "ntk_clipboard_create_pasteboard_async",
            "ntk_clipboard_remove_pasteboard_async",
            "ntk_clipboard_detect_patterns_async",
            "ntk_clipboard_detect_values_async",
            "ntk_clipboard_detect_metadata_async",
            "ntk_clipboard_get_access_behavior_async",
            "ntk_clipboard_check_foreground_change_async",
            "ntk_clipboard_add_change_listener_async",
            "ntk_clipboard_listener_remove",
            "ntk_clipboard_read_result_change_count",
            "ntk_clipboard_read_result_item_count",
            "ntk_clipboard_read_result_item_type_count",
            "ntk_clipboard_read_result_item_type_at",
            "ntk_clipboard_read_result_data",
            "ntk_clipboard_read_result_free",
            "ntk_clipboard_snapshot_change_count",
            "ntk_clipboard_snapshot_item_count",
            "ntk_clipboard_snapshot_item_type_count",
            "ntk_clipboard_snapshot_item_type_at",
            "ntk_clipboard_snapshot_matching_count",
            "ntk_clipboard_snapshot_matching_at",
            "ntk_clipboard_snapshot_free",
            "ntk_clipboard_change_scope_kind",
            "ntk_clipboard_change_scope_name",
            "ntk_clipboard_change_count",
            "ntk_clipboard_change_free",
            // Notification (artifact/macos/notification, C ABI design v3, D-1).
            "ntk_notification_install",
            "ntk_notification_request_permission_async",
            "ntk_notification_get_authorization_status_async",
            "ntk_notification_has_permission_async",
            "ntk_notification_open_settings_async",
            "ntk_notification_show_async",
            "ntk_notification_update_async",
            "ntk_notification_schedule_async",
            "ntk_notification_cancel_scheduled_async",
            "ntk_notification_cancel_all_scheduled_async",
            "ntk_notification_get_scheduled_async",
            "ntk_notification_get_delivered_async",
            "ntk_notification_remove_delivered_async",
            "ntk_notification_remove_all_delivered_async",
            "ntk_notification_register_category_async",
            "ntk_notification_remove_category_async",
            "ntk_notification_set_badge_count_async",
            "ntk_notification_add_interaction_listener",
            "ntk_notification_content_create",
            "ntk_notification_content_set_body",
            "ntk_notification_content_set_subtitle",
            "ntk_notification_content_set_category",
            "ntk_notification_content_add_user_info",
            "ntk_notification_content_set_badge",
            "ntk_notification_content_free",
            "ntk_notification_list_count",
            "ntk_notification_list_identifier_at",
            "ntk_notification_list_title_at",
            "ntk_notification_list_body_at",
            "ntk_notification_list_date_millis_at",
            "ntk_notification_list_free",
            "ntk_notification_interaction_notification_id",
            "ntk_notification_interaction_action_id",
            "ntk_notification_interaction_user_text",
            "ntk_notification_interaction_user_info_json",
            "ntk_notification_interaction_free",
        };

        /// <summary>
        /// The C# signature of each declaration, written from the header: a value struct passed instead of a pointer, a
        /// missing <c>out</c> or a wrong width keeps the name and still breaks on the player (as iOS's check).
        /// "ref"/"out" mark pointer parameters; IntPtr stands for a pointer or a function pointer.
        /// </summary>
        private static readonly Dictionary<string, string> Signatures = new()
        {
            ["ntk_version"] = "UInt32()",
            ["ntk_dialog_show_alert_async"] = "Int32(ref AlertRequest, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_dialog_show_open_panel_async"] = "Int32(ref OpenPanelRequest, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_dialog_show_save_panel_async"] = "Int32(ref SavePanelRequest, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_dialog_result_button_index"] = "Int32(IntPtr)",
            ["ntk_dialog_result_button_title"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_dialog_result_suppression_checked"] = "Int32(IntPtr)",
            ["ntk_dialog_result_path_count"] = "UIntPtr(IntPtr)",
            ["ntk_dialog_result_path_at"] = "IntPtr(IntPtr, UIntPtr, out UIntPtr)",
            ["ntk_dialog_result_directory"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_dialog_result_save_path"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_dialog_result_free"] = "Void(IntPtr)",
            ["ntk_share_content_async"] = "Int32(ref Request, IntPtr, IntPtr, IntPtr)",
            ["ntk_share_with_service_async"] = "Int32(IntPtr, ref ServiceRequest, IntPtr, IntPtr, IntPtr)",
            ["ntk_share_result_completed"] = "Int32(IntPtr)",
            ["ntk_share_result_service_name"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_share_result_free"] = "Void(IntPtr)",
            ["ntk_string_data"] = "IntPtr(IntPtr)",
            ["ntk_string_size"] = "UIntPtr(IntPtr)",
            ["ntk_string_free"] = "Void(IntPtr)",
            ["ntk_bytes_data"] = "IntPtr(IntPtr)",
            ["ntk_bytes_size"] = "UIntPtr(IntPtr)",
            ["ntk_bytes_free"] = "Void(IntPtr)",
            ["ntk_clipboard_copy_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_append_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_read_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_read_data_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_get_snapshot_async"] = "Int32(IntPtr, UIntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_clear_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_create_pasteboard_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_remove_pasteboard_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_detect_patterns_async"] = "Int32(UInt32, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_detect_values_async"] = "Int32(UInt32, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_detect_metadata_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_get_access_behavior_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_check_foreground_change_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_clipboard_add_change_listener_async"] = "Int32(IntPtr, Double, IntPtr, IntPtr, IntPtr, IntPtr, out IntPtr)",
            ["ntk_clipboard_listener_remove"] = "Void(IntPtr)",
            ["ntk_clipboard_read_result_change_count"] = "Int64(IntPtr)",
            ["ntk_clipboard_read_result_item_count"] = "UIntPtr(IntPtr)",
            ["ntk_clipboard_read_result_item_type_count"] = "UIntPtr(IntPtr, UIntPtr)",
            ["ntk_clipboard_read_result_item_type_at"] = "IntPtr(IntPtr, UIntPtr, UIntPtr, out UIntPtr)",
            ["ntk_clipboard_read_result_data"] = "IntPtr(IntPtr, UIntPtr, IntPtr, out UIntPtr)",
            ["ntk_clipboard_read_result_free"] = "Void(IntPtr)",
            ["ntk_clipboard_snapshot_change_count"] = "Int64(IntPtr)",
            ["ntk_clipboard_snapshot_item_count"] = "UIntPtr(IntPtr)",
            ["ntk_clipboard_snapshot_item_type_count"] = "UIntPtr(IntPtr, UIntPtr)",
            ["ntk_clipboard_snapshot_item_type_at"] = "IntPtr(IntPtr, UIntPtr, UIntPtr, out UIntPtr)",
            ["ntk_clipboard_snapshot_matching_count"] = "UIntPtr(IntPtr)",
            ["ntk_clipboard_snapshot_matching_at"] = "Int64(IntPtr, UIntPtr)",
            ["ntk_clipboard_snapshot_free"] = "Void(IntPtr)",
            ["ntk_clipboard_change_scope_kind"] = "Int32(IntPtr)",
            ["ntk_clipboard_change_scope_name"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_clipboard_change_count"] = "Int64(IntPtr)",
            ["ntk_clipboard_change_free"] = "Void(IntPtr)",
            ["ntk_notification_install"] = "Int32()",
            ["ntk_notification_request_permission_async"] = "Int32(UInt32, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_get_authorization_status_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_has_permission_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_open_settings_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_show_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_update_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_schedule_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_cancel_scheduled_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_cancel_all_scheduled_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_get_scheduled_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_get_delivered_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_remove_delivered_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_remove_all_delivered_async"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_register_category_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_remove_category_async"] = "Int32(IntPtr, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_set_badge_count_async"] = "Int32(Int32, IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_add_interaction_listener"] = "Int32(IntPtr, IntPtr, IntPtr, out IntPtr)",
            ["ntk_notification_content_create"] = "Int32(IntPtr, IntPtr, out IntPtr)",
            ["ntk_notification_content_set_body"] = "Int32(IntPtr, IntPtr)",
            ["ntk_notification_content_set_subtitle"] = "Int32(IntPtr, IntPtr)",
            ["ntk_notification_content_set_category"] = "Int32(IntPtr, IntPtr)",
            ["ntk_notification_content_add_user_info"] = "Int32(IntPtr, IntPtr, IntPtr)",
            ["ntk_notification_content_set_badge"] = "Int32(IntPtr, Int32)",
            ["ntk_notification_content_free"] = "Void(IntPtr)",
            ["ntk_notification_list_count"] = "UIntPtr(IntPtr)",
            ["ntk_notification_list_identifier_at"] = "IntPtr(IntPtr, UIntPtr, out UIntPtr)",
            ["ntk_notification_list_title_at"] = "IntPtr(IntPtr, UIntPtr, out UIntPtr)",
            ["ntk_notification_list_body_at"] = "IntPtr(IntPtr, UIntPtr, out UIntPtr)",
            ["ntk_notification_list_date_millis_at"] = "Int64(IntPtr, UIntPtr)",
            ["ntk_notification_list_free"] = "Void(IntPtr)",
            ["ntk_notification_interaction_notification_id"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_notification_interaction_action_id"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_notification_interaction_user_text"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_notification_interaction_user_info_json"] = "IntPtr(IntPtr, out UIntPtr)",
            ["ntk_notification_interaction_free"] = "Void(IntPtr)",
        };

        private static string SignatureOf(MethodInfo method)
        {
            IEnumerable<string> parameters = method.GetParameters().Select(p =>
                p.ParameterType.IsByRef
                    ? (p.IsOut ? "out " : "ref ") + p.ParameterType.GetElementType()!.Name
                    : p.ParameterType.Name);
            return $"{method.ReturnType.Name}({string.Join(", ", parameters)})";
        }

        [Test]
        public void EveryDeclarationHasTheHeadersSignature()
        {
            Assembly runtime = typeof(MacNativeToolkitCApi).Assembly;
            const string ns = "JonghyunKim.NativeToolkit.Runtime.macOS";
            var found = new Dictionary<string, string>();
            foreach (Type type in runtime.GetTypes().Where(t => t.Namespace == ns || (t.Namespace?.StartsWith(ns + ".") ?? false)))
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var import = method.GetCustomAttribute<DllImportAttribute>();
                    if (import != null) found[import.EntryPoint ?? method.Name] = SignatureOf(method);
                }
            }
            CollectionAssert.AreEquivalent(Signatures.Keys, found.Keys, "every declaration needs its signature here");
            foreach (var pair in Signatures)
                Assert.AreEqual(pair.Value, found[pair.Key], pair.Key);
        }

        /// <summary>ntk_dialog_result_fn and ntk_dialog_help_fn (Dialog.h).</summary>
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogCApi.ResultCallback), "Void(IntPtr, UInt64, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogCApi.HelpCallback), "Void(IntPtr, UInt64)")]
        // ntk_share_result_fn: no request ID (Share design v3, D-9).
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Share.MacShareCApi.ResultCallback), "Void(IntPtr, Int32, UInt32, IntPtr)")]
        // The 12 callback types of Clipboard.h: the detections' request ID comes second (F-1).
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.DoneCallback), "Void(IntPtr, Int32, UInt32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.ChangeCountCallback), "Void(IntPtr, Int32, UInt32, Int64)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.ReadCallback), "Void(IntPtr, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.BytesCallback), "Void(IntPtr, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.SnapshotCallback), "Void(IntPtr, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.ScopeCallback), "Void(IntPtr, Int32, UInt32, Int32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.PatternsCallback), "Void(IntPtr, UInt64, Int32, UInt32, UInt32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.ValuesCallback), "Void(IntPtr, UInt64, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.MetadataCallback), "Void(IntPtr, UInt64, Int32, UInt32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.AccessBehaviorCallback), "Void(IntPtr, Int32, UInt32, Int32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.BoolCallback), "Void(IntPtr, Int32, UInt32, Int32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard.MacClipboardCApi.ChangeCallback), "Void(IntPtr, IntPtr)")]
        // The 5 callback types of Notification.h this package uses.
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi.DoneCallback), "Void(IntPtr, Int32, UInt32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi.BoolCallback), "Void(IntPtr, Int32, UInt32, Int32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi.StatusCallback), "Void(IntPtr, Int32, UInt32, Int32)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi.ListCallback), "Void(IntPtr, Int32, UInt32, IntPtr)")]
        [TestCase(typeof(JonghyunKim.NativeToolkit.Runtime.macOS.Notification.MacNotificationCApi.InteractionCallback), "Void(IntPtr, IntPtr)")]
        public void TheCallbacksHaveTheHeadersSignatures(Type callback, string signature)
        {
            Assert.AreEqual(signature, SignatureOf(callback.GetMethod("Invoke")!));
        }

        private static IEnumerable<string> DeclaredNames()
        {
            Assembly runtime = typeof(MacNativeToolkitCApi).Assembly;
            const string ns = "JonghyunKim.NativeToolkit.Runtime.macOS";
            foreach (Type type in runtime.GetTypes().Where(t => t.Namespace == ns || (t.Namespace?.StartsWith(ns + ".") ?? false)))
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var import = method.GetCustomAttribute<DllImportAttribute>();
                    if (import == null) continue;
                    Assert.That(import.Value, Is.EqualTo(MacNativeToolkitCApi.LibraryName), $"{type.Name}.{method.Name} is not __Internal");
                    yield return import.EntryPoint ?? method.Name;
                }
            }
        }

        private static string HeadersDirectory()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            return Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC");
        }

        [Test]
        public void TheDeclarationsAreExactlyTheExpectedOnes()
        {
            CollectionAssert.AreEquivalent(Expected, DeclaredNames().ToArray());
        }

        [Test]
        public void EveryDeclarationIsInTheLinkedHeaders()
        {
            string directory = HeadersDirectory();
            Assert.That(Directory.Exists(directory), Is.True, $"no C ABI headers at {directory}");
            string headers = string.Join("\n", Directory.GetFiles(directory, "*.h").Select(File.ReadAllText));
            foreach (string name in DeclaredNames())
                Assert.That(Regex.IsMatch(headers, @"NTK_CALL\s+" + Regex.Escape(name) + @"\s*\("), Is.True, $"{name} is not in {directory}");
        }

        /// <summary>
        /// The source text, because a declaration inside <c>#if !UNITY_EDITOR</c> or <c>#if UNITY_STANDALONE_OSX</c>
        /// is not in the Editor's assembly for the reflection above to see (R-13): every <c>DllImport</c> in
        /// Runtime/macOS must declare a <c>ntk_</c> function. Each attribute is paired with the first
        /// <c>extern</c> after it.
        /// </summary>
        [Test]
        public void TheSourceDeclaresOnlyCApiFunctions()
        {
            var declaration = new Regex(@"\[DllImport\b[^\]]*\]\s*(?:\[[^\]]*\]\s*)*[\w\s]*?\bextern\s+[\w.<>\[\]?]+\s+(\w+)\s*\(", RegexOptions.Singleline);
            var leftovers = new List<string>();
            int count = 0;
            foreach (string file in Directory.GetFiles(Path.GetFullPath(RuntimeMac), "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                int attributes = Regex.Matches(text, @"\[DllImport\b").Count;
                MatchCollection found = declaration.Matches(text);
                Assert.That(found.Count, Is.EqualTo(attributes), $"{Path.GetFileName(file)}: a DllImport this check cannot read");
                foreach (Match match in found)
                {
                    count++;
                    if (!match.Groups[1].Value.StartsWith("ntk_", StringComparison.Ordinal))
                        leftovers.Add($"{Path.GetFileName(file)}: {match.Groups[1].Value}");
                }
            }
            Assert.That(leftovers, Is.Empty, "declarations that are not native-toolkit's C ABI (the 1.x bridge)");
            Assert.That(count, Is.EqualTo(Expected.Length));
        }

        [TestCase(0x020000u, true)]
        [TestCase(0x020103u, true)]
        [TestCase(0x010300u, false)]
        [TestCase(0x030000u, false)]
        public void IsSupportedVersion_ReadsTheMajor(uint packed, bool supported)
        {
            Assert.That(MacNativeToolkitCApi.IsSupportedVersion(packed), Is.EqualTo(supported));
        }

        [Test]
        public void IsAvailable_InTheEditor_False()
        {
            Assert.That(MacNativeToolkitCApi.IsAvailable, Is.False);
        }
    }
}
