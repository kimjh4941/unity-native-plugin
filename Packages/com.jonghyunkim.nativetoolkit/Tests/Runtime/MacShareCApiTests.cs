#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JonghyunKim.NativeToolkit.Editor;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacShareCApi"/> and <see cref="MacShareCalls"/> (artifact/macos/share, C ABI design v3, 4): the structs
    /// against native-toolkit's layout tests, the constants against Share.h, the cleaning 1.x did, the requests, the
    /// messages, and the call table.
    /// </summary>
    public sealed class MacShareCApiTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";

        private static int Offset<T>(string field) => Marshal.OffsetOf<T>(field).ToInt32();

        // ── Layout (StructLayoutTests.m 165-187) ──

        [Test]
        public void Structs_HaveTheHeadersSizesAndOffsets()
        {
            Assert.AreEqual(24, Marshal.SizeOf<MacShareCApi.Item>());
            Assert.AreEqual(40, Marshal.SizeOf<MacShareCApi.Request>());
            Assert.AreEqual(48, Marshal.SizeOf<MacShareCApi.ServiceRequest>());
            Assert.AreEqual(new[] { 0, 4, 8, 12, 16 },
                new[] { "StructSize", "Reserved0", "Kind", "Reserved1", "Value" }.Select(Offset<MacShareCApi.Item>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 32 },
                new[] { "StructSize", "Reserved0", "Items", "ItemCount", "ExcludedServiceTitles", "ExcludedServiceTitleCount" }.Select(Offset<MacShareCApi.Request>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 32, 40 },
                new[] { "StructSize", "Reserved0", "Items", "ItemCount", "Recipients", "RecipientCount", "Subject" }.Select(Offset<MacShareCApi.ServiceRequest>).ToArray());
        }

        // ── Constants (read from the linked Share.h) ──

        [Test]
        public void Constants_MatchShareH()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            string h = File.ReadAllText(Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC", "Share.h"));
            int Value(string name)
            {
                Match match = Regex.Match(h, @"\b" + Regex.Escape(name) + @"\s*=\s*(\d+)");
                Assert.That(match.Success, Is.True, $"{name} is not in Share.h");
                return int.Parse(match.Groups[1].Value);
            }
            Assert.AreEqual(Value("NTK_SHARE_ERROR_NONE"), MacShareCApi.ErrorNone);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_INVALID_PARAMETER"), MacShareCApi.ErrorInvalidParameter);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_UNKNOWN"), MacShareCApi.ErrorUnknown);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_NOT_FOREGROUND"), MacShareCApi.ErrorNotForeground);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_EMPTY_CONTENT"), MacShareCApi.ErrorEmptyContent);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_NO_SHARE_TARGET"), MacShareCApi.ErrorNoShareTarget);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_FILE_NOT_FOUND"), MacShareCApi.ErrorFileNotFound);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_INVALID_URI"), MacShareCApi.ErrorInvalidUri);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_IMAGE_LOAD_FAILED"), MacShareCApi.ErrorImageLoadFailed);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_SHOW_FAILED"), MacShareCApi.ErrorShowFailed);
            Assert.AreEqual(Value("NTK_SHARE_ERROR_ACTIVITY_FAILED"), MacShareCApi.ErrorActivityFailed);
            Assert.AreEqual(Value("NTK_SHARE_ITEM_TEXT"), MacShareCApi.KindOf("text"));
            Assert.AreEqual(Value("NTK_SHARE_ITEM_URL"), MacShareCApi.KindOf("url"));
            Assert.AreEqual(Value("NTK_SHARE_ITEM_IMAGE_FILE"), MacShareCApi.KindOf("image"));
            Assert.AreEqual(Value("NTK_SHARE_ITEM_FILE"), MacShareCApi.KindOf("file"));
        }

        // ── Cleaning as 1.x did (D-2 to D-5) ──

        [Test]
        public void CleanItems_DropsWhat1xDropped()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Dropped 4 item"));
            var items = MacShareCApi.CleanItems(new[]
            {
                MacShareItem.Text("a"), null!, new MacShareItem { type = "unknown", value = "x" }, new MacShareItem { type = "text", value = null! },
                new MacShareItem { type = "Text", value = "case" }, MacShareItem.Url("u"), MacShareItem.Image("/i.png"), MacShareItem.File("/f.txt"),
            });
            Assert.AreEqual(new[] { (0, "a"), (1, "u"), (2, "/i.png"), (3, "/f.txt") }, items.ToArray());
        }

        [Test]
        public void CleanList_ANullElementDropsTheWholeList()
        {
            Assert.AreEqual(new[] { "a", "b" }, MacShareCApi.CleanList(new[] { "a", "b" }, "recipients"));
            Assert.IsNull(MacShareCApi.CleanList(Array.Empty<string>(), "recipients"));
            LogAssert.Expect(LogType.Warning, new Regex("recipients list holds a null"));
            Assert.IsNull(MacShareCApi.CleanList(new[] { "a", null! }, "recipients"));
        }

        [Test]
        public void CleanSubject_BlankIsNull()
        {
            Assert.IsNull(MacShareCApi.CleanSubject("  "));
            Assert.IsNull(MacShareCApi.CleanSubject(null));
            Assert.AreEqual(" s ", MacShareCApi.CleanSubject(" s "));
        }

        [Test]
        public void WarnOnNul_WarnsOnceWithoutTheValue()
        {
            LogAssert.Expect(LogType.Warning, "[MacShareManager] A value holds U+0000; the C ABI sees it cut there.");
            MacShareCApi.WarnOnNul(new[] { "ok", "before\0after", "x\0y" });
            LogAssert.NoUnexpectedReceived();
        }

        // ── Requests ──

        private static string? Utf8(IntPtr pointer) => pointer == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(pointer);

        [Test]
        public void BuildRequest_WritesItemsAndExcludedTitles()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var items = new List<(int, string)> { (0, "t"), (3, "/f") };
                MacShareCApi.Request request = MacShareCApi.BuildRequest(items, new[] { "Mail" }, allocated);
                Assert.AreEqual(40u, request.StructSize);
                Assert.AreEqual(2u, request.ItemCount.ToUInt32());
                var first = Marshal.PtrToStructure<MacShareCApi.Item>(request.Items);
                Assert.AreEqual((24u, 0, "t"), (first.StructSize, first.Kind, Utf8(first.Value)), "the text itself (review C-5)");
                var second = Marshal.PtrToStructure<MacShareCApi.Item>(request.Items + 24);
                Assert.AreEqual(24u, second.StructSize);
                Assert.AreEqual(3, second.Kind);
                Assert.AreEqual(0u, second.Reserved1);
                Assert.AreEqual("/f", Utf8(second.Value));
                Assert.AreEqual(1u, request.ExcludedServiceTitleCount.ToUInt32());
                Assert.AreEqual("Mail", Utf8(Marshal.ReadIntPtr(request.ExcludedServiceTitles)));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void BuildServiceRequest_NullListAndSubject()
        {
            var allocated = new List<IntPtr>();
            try
            {
                MacShareCApi.ServiceRequest request = MacShareCApi.BuildServiceRequest(new List<(int, string)> { (1, "u") }, null, null, allocated);
                Assert.AreEqual(48u, request.StructSize);
                Assert.AreEqual(IntPtr.Zero, request.Recipients);
                Assert.AreEqual(0u, request.RecipientCount.ToUInt32());
                Assert.AreEqual(IntPtr.Zero, request.Subject);
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void BuildServiceRequest_WritesRecipientsAndSubject()
        {
            var allocated = new List<IntPtr>();
            try
            {
                MacShareCApi.ServiceRequest request = MacShareCApi.BuildServiceRequest(
                    new List<(int, string)> { (0, "本文") }, new[] { "a@example.com", "b@example.com" }, "件名", allocated);
                Assert.AreEqual(2u, request.RecipientCount.ToUInt32());
                Assert.AreEqual("b@example.com", Utf8(Marshal.ReadIntPtr(request.Recipients, IntPtr.Size)));
                Assert.AreEqual("件名", Utf8(request.Subject));
                Assert.AreEqual("本文", Utf8(Marshal.PtrToStructure<MacShareCApi.Item>(request.Items).Value));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        // MacNativeToolkitCApi's UTF-8 helpers (Dialog implementation review v1, R-4; Share review R-8).
        [TestCase(null)]
        [TestCase("")]
        [TestCase("ascii")]
        [TestCase("日本語と絵文字😀")]
        public void Utf8_RoundTrip(string? text)
        {
            var allocated = new List<IntPtr>();
            try
            {
                IntPtr pointer = MacNativeToolkitCApi.AllocUtf8(text, allocated);
                if (text == null)
                {
                    Assert.AreEqual(IntPtr.Zero, pointer);
                    return;
                }
                int size = System.Text.Encoding.UTF8.GetByteCount(text);
                Assert.AreEqual(text, MacNativeToolkitCApi.ReadUtf8OrNull(pointer, new UIntPtr((uint)size)));
                Assert.AreEqual(0, Marshal.ReadByte(pointer, size), "NUL-terminated");
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
            Assert.AreEqual(0, allocated.Count);
        }

        [Test]
        public void ReadUtf8OrNull_NullIsNullAndZeroSizeIsEmpty()
        {
            Assert.IsNull(MacNativeToolkitCApi.ReadUtf8OrNull(IntPtr.Zero, UIntPtr.Zero));
            var allocated = new List<IntPtr>();
            try
            {
                IntPtr pointer = MacNativeToolkitCApi.AllocUtf8("x", allocated);
                Assert.AreEqual("", MacNativeToolkitCApi.ReadUtf8OrNull(pointer, UIntPtr.Zero));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        // ── Messages (D-8) ──

        [TestCase(MacShareCApi.ErrorInvalidUri, "share", null, "Invalid URL.")]
        [TestCase(MacShareCApi.ErrorImageLoadFailed, "share", null, "Failed to load image.")]
        [TestCase(MacShareCApi.ErrorFileNotFound, "share", null, "File not found.")]
        [TestCase(MacShareCApi.ErrorNoShareTarget, "shareViaService", "com.example.unknown", "Sharing service unavailable: com.example.unknown.")]
        [TestCase(MacShareCApi.ErrorNotForeground, "share", null, "No key window available to anchor the sharing picker.")]
        [TestCase(MacShareCApi.ErrorNotForeground, "shareViaService", "x", "The app is not in the foreground.")]
        [TestCase(MacShareCApi.ErrorShowFailed, "share", null, "A share operation is already in progress, or the sharing picker could not be shown.")]
        [TestCase(MacShareCApi.ErrorActivityFailed, "share", null, "Failed to share: the sharing service failed.")]
        [TestCase(MacShareCApi.ErrorUnknown, "share", null, "Failed to share: UNKNOWN.")]
        public void CompletionFailureMessage_Wording(int error, string operation, string? name, string message)
        {
            Assert.AreEqual(message, MacShareCApi.CompletionFailureMessage(operation, name, error));
        }

        [Test]
        public void ToResult_SuccessAndFailure()
        {
            MacShareResult ok = MacShareCApi.ToResult("share", null, 0, true, "Copy");
            Assert.AreEqual(("share", true, true, "Copy", (string?)null), (ok.Operation, ok.IsSuccess, ok.Completed, ok.ServiceName, ok.ErrorMessage));
            MacShareResult failed = MacShareCApi.ToResult("shareViaService", "svc", MacShareCApi.ErrorNoShareTarget, false, null);
            Assert.AreEqual(("shareViaService", false, "Sharing service unavailable: svc."), (failed.Operation, failed.IsSuccess, failed.ErrorMessage));
            Assert.AreEqual("Failed to share: the request was rejected (INVALID_PARAMETER).", MacShareCApi.EntryFailureMessage(MacShareCApi.ErrorInvalidParameter));
        }

        // ── The call table (D-1) ──

        [Test]
        public void Calls_DropCallbacksKeepsOperationAndName()
        {
            var calls = new MacShareCalls();
            Action<MacShareResult> callback = _ => { };
            long number = calls.Add("shareViaService", "svc", callback);
            calls.DropCallbacks();
            Assert.IsTrue(calls.TryTake(number, out MacShareCalls.Call call));
            Assert.AreEqual(("shareViaService", "svc"), (call.Operation, call.ServiceName));
            Assert.IsNull(call.Callback);
            Assert.IsFalse(calls.TryTake(number, out _));
        }
    }
}
