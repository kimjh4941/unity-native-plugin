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
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
using Kind = JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogCApi.Kind;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacDialogCApi"/>, <see cref="MacDialogCalls"/> and the Editor side of <see cref="MacDialogManager"/>
    /// (artifact/macos/dialog, C ABI design v3, 4): the structs against native-toolkit's layout tests, the constants
    /// against Dialog.h, the C# checks, how a request is built, and how a completion becomes an event.
    /// </summary>
    public sealed class MacDialogCApiTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";

        // ── Layout (native-toolkit mac/MacLibraryCApiTests/StructLayoutTests.m 71-125) ──

        private static int Offset<T>(string field) => Marshal.OffsetOf<T>(field).ToInt32();

        [Test]
        public void Structs_HaveTheHeadersSizes()
        {
            Assert.AreEqual(32, Marshal.SizeOf<MacDialogCApi.AlertButton>());
            Assert.AreEqual(56, Marshal.SizeOf<MacDialogCApi.Icon>());
            Assert.AreEqual(64, Marshal.SizeOf<MacDialogCApi.AlertRequest>());
            Assert.AreEqual(56, Marshal.SizeOf<MacDialogCApi.OpenPanelRequest>());
            Assert.AreEqual(56, Marshal.SizeOf<MacDialogCApi.SavePanelRequest>());
        }

        [Test]
        public void AlertButton_HasTheHeadersOffsets()
        {
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 25, 31 }, new[]
            {
                Offset<MacDialogCApi.AlertButton>("StructSize"), Offset<MacDialogCApi.AlertButton>("Reserved0"), Offset<MacDialogCApi.AlertButton>("Title"),
                Offset<MacDialogCApi.AlertButton>("KeyEquivalent"), Offset<MacDialogCApi.AlertButton>("IsDefault"),
                Offset<MacDialogCApi.AlertButton>("Reserved1a"), Offset<MacDialogCApi.AlertButton>("Reserved1g"),
            });
        }

        [Test]
        public void Icon_HasTheHeadersOffsets()
        {
            string[] fields = { "StructSize", "Reserved0", "Kind", "RenderingMode", "Value", "Colors", "ColorCount", "PointSize", "Weight", "Scale" };
            Assert.AreEqual(new[] { 0, 4, 8, 12, 16, 24, 32, 40, 48, 52 }, fields.Select(Offset<MacDialogCApi.Icon>).ToArray());
        }

        [Test]
        public void AlertRequest_HasTheHeadersOffsets()
        {
            string[] fields = { "StructSize", "Reserved0", "Title", "Message", "Style", "ShowSuppression", "Reserved1a", "Reserved1c", "Buttons", "ButtonCount", "Icon", "SuppressionTitle" };
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 28, 29, 31, 32, 40, 48, 56 }, fields.Select(Offset<MacDialogCApi.AlertRequest>).ToArray());
        }

        [Test]
        public void OpenPanelRequest_HasTheHeadersOffsets()
        {
            string[] fields = { "StructSize", "Reserved0", "Title", "Message", "Choose", "AllowsMultiple", "Reserved1a", "Reserved1c", "AllowedTypes", "AllowedTypeCount", "Directory" };
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 28, 29, 31, 32, 40, 48 }, fields.Select(Offset<MacDialogCApi.OpenPanelRequest>).ToArray());
        }

        [Test]
        public void SavePanelRequest_HasTheHeadersOffsets()
        {
            string[] fields = { "StructSize", "Reserved0", "Title", "Message", "NameField", "AllowedTypes", "AllowedTypeCount", "Directory" };
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24, 32, 40, 48 }, fields.Select(Offset<MacDialogCApi.SavePanelRequest>).ToArray());
        }

        // ── Constants (read from the linked Dialog.h) ──

        private static string DialogHeader()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            return File.ReadAllText(Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC", "Dialog.h"));
        }

        private static int HeaderValue(string header, string name)
        {
            Match match = Regex.Match(header, @"\b" + Regex.Escape(name) + @"\s*=\s*(\d+)");
            Assert.That(match.Success, Is.True, $"{name} is not in Dialog.h");
            return int.Parse(match.Groups[1].Value);
        }

        [Test]
        public void Constants_MatchDialogH()
        {
            string h = DialogHeader();
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_NONE"), MacDialogCApi.ErrorNone);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_INVALID_PARAMETER"), MacDialogCApi.ErrorInvalidParameter);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_UNKNOWN"), MacDialogCApi.ErrorUnknown);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_CANCELED"), MacDialogCApi.ErrorCanceled);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_CANCELED_BY_SYSTEM"), MacDialogCApi.ErrorCanceledBySystem);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_NOT_FOREGROUND"), MacDialogCApi.ErrorNotForeground);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ERROR_SHOW_FAILED"), MacDialogCApi.ErrorShowFailed);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_CHOOSE_FILES"), MacDialogCApi.ChooseFiles);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_CHOOSE_DIRECTORIES"), MacDialogCApi.ChooseDirectories);
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_STYLE_INFORMATIONAL"), MacDialogCApi.Style(MacDialogOptions.AlertStyle.Informational));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_STYLE_WARNING"), MacDialogCApi.Style(MacDialogOptions.AlertStyle.Warning));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_STYLE_CRITICAL"), MacDialogCApi.Style(MacDialogOptions.AlertStyle.Critical));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_SYSTEM_SYMBOL"), MacDialogCApi.IconKind(MacIconConfiguration.IconType.SystemSymbol));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_SYSTEM_IMAGE"), MacDialogCApi.IconKind(MacIconConfiguration.IconType.SystemImage));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_APP_ICON"), MacDialogCApi.IconKind(MacIconConfiguration.IconType.AppIcon));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_RENDERING_PALETTE"), MacDialogCApi.FromOne<MacIconConfiguration.RenderingMode>(MacIconConfiguration.RenderingMode.Palette));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_WEIGHT_ULTRALIGHT"), MacDialogCApi.FromOne<MacIconConfiguration.Weight>(MacIconConfiguration.Weight.UltraLight));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_WEIGHT_BLACK"), MacDialogCApi.FromOne<MacIconConfiguration.Weight>(MacIconConfiguration.Weight.Black));
            Assert.AreEqual(HeaderValue(h, "NTK_DIALOG_ICON_SCALE_LARGE"), MacDialogCApi.FromOne<MacIconConfiguration.Scale>(MacIconConfiguration.Scale.Large));
            Assert.AreEqual(0, MacDialogCApi.FromOne<MacIconConfiguration.Weight>(null));
        }

        // ── Checks (D-4, D-9) ──

        private static MacDialogOptions Info(MacIconConfiguration? icon = null) => new(MacDialogOptions.AlertStyle.Informational, icon: icon);

        [Test]
        public void CheckAlert_KeepsTheOrderAndMessages()
        {
            var ok = new[] { new MacDialogButton("OK", true) };
            Assert.AreEqual(MacDialogCApi.TitleRequired, MacDialogCApi.CheckAlert("", null));
            Assert.AreEqual(MacDialogCApi.NoButtons, MacDialogCApi.CheckAlert("t", null));
            Assert.AreEqual(MacDialogCApi.NoButtons, MacDialogCApi.CheckAlert("t", Array.Empty<MacDialogButton>()));
            Assert.AreEqual(MacDialogCApi.MultipleDefaults, MacDialogCApi.CheckAlert("t", new[] { new MacDialogButton("A", true), new MacDialogButton("B", true) }));
            Assert.IsNull(MacDialogCApi.CheckAlert("t", ok));
        }

        [Test]
        public void CheckOptions_1xMessagesFirst()
        {
            Assert.AreEqual(MacDialogCApi.NoOptions, MacDialogCApi.CheckOptions(null));
            Assert.AreEqual("IconConfiguration of type SystemSymbol requires a non-empty value.",
                MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.SystemSymbol))));
            Assert.IsNull(MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.SystemSymbol, "star", MacIconConfiguration.RenderingMode.Hierarchical))));
        }

        [Test]
        public void CheckOptions_PaletteCountsTheColorsLeftAfterNulls()
        {
            var onlyNull = new MacIconConfiguration(MacIconConfiguration.IconType.SystemSymbol, "star", MacIconConfiguration.RenderingMode.Palette, new string[] { null! });
            Assert.AreEqual("IconConfiguration of type SystemSymbol with Palette mode requires at least one color.", MacDialogCApi.CheckOptions(Info(onlyNull)));
            var fourWithNull = new MacIconConfiguration(MacIconConfiguration.IconType.SystemSymbol, "star", MacIconConfiguration.RenderingMode.Palette, new[] { "#111111", null!, "#222222", "#333333" });
            Assert.IsNull(MacDialogCApi.CheckOptions(Info(fourWithNull)));
        }

        [Test]
        public void CheckOptions_UndefinedEnumsAndBadSizes()
        {
            Assert.AreEqual(MacDialogCApi.UnknownAlertStyle, MacDialogCApi.CheckOptions(new MacDialogOptions((MacDialogOptions.AlertStyle)7)));
            Assert.AreEqual(MacDialogCApi.IconUndefined("type"), MacDialogCApi.CheckOptions(Info(new MacIconConfiguration((MacIconConfiguration.IconType)(-1), "x"))));
            Assert.AreEqual(MacDialogCApi.IconUndefined("weight"),
                MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, weight: (MacIconConfiguration.Weight)(-2)))));
            Assert.AreEqual(MacDialogCApi.IconUndefined("scale"),
                MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, scale: (MacIconConfiguration.Scale)9))));
            Assert.AreEqual(MacDialogCApi.IconUndefined("mode"),
                MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, mode: (MacIconConfiguration.RenderingMode)(-1)))));
            Assert.AreEqual(MacDialogCApi.IconSizeInvalid, MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, size: -1f))));
            Assert.AreEqual(MacDialogCApi.IconSizeInvalid, MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, size: float.NaN))));
            Assert.IsNull(MacDialogCApi.CheckOptions(Info(new MacIconConfiguration(MacIconConfiguration.IconType.AppIcon, size: 0f))));
        }

        [Test]
        public void CheckPanel_NullTypeGives1xMessage()
        {
            Assert.AreEqual(MacDialogCApi.TitleRequired, MacDialogCApi.CheckPanel(null, null));
            string? error = MacDialogCApi.CheckPanel("t", new[] { "txt", null! });
            Assert.AreEqual($"Internal error: {new ArgumentNullException("allowedContentTypes[1] is null.").Message}", error);
            Assert.IsNull(MacDialogCApi.CheckPanel("t", new[] { "txt" }));
        }

        // ── Requests (D-4 (b), D-5, D-6, D-8, D-17) ──

        private static string? Utf8(IntPtr pointer) => pointer == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(pointer);

        [Test]
        public void ShownButtons_DropsNullTitles()
        {
            MacDialogButton[] shown = MacDialogCApi.ShownButtons(new[] { new MacDialogButton("A"), new MacDialogButton(null!), new MacDialogButton("C") });
            Assert.AreEqual(new[] { "A", "C" }, shown.Select(b => b.title).ToArray());
        }

        [Test]
        public void KeyEquivalent_FirstIsEmptyOnlyWhenALaterButtonHasReturn()
        {
            var laterDefault = MacDialogCApi.ShownButtons(new[] { new MacDialogButton(null!), new MacDialogButton("Cancel"), new MacDialogButton("OK", true) });
            Assert.AreEqual("", MacDialogCApi.KeyEquivalent(laterDefault, 0));
            Assert.AreEqual("\r", MacDialogCApi.KeyEquivalent(laterDefault, 1));
            var explicitReturn = new[] { new MacDialogButton("A"), new MacDialogButton("B", false, "\r") };
            Assert.AreEqual("", MacDialogCApi.KeyEquivalent(explicitReturn, 0));
            var firstDefault = new[] { new MacDialogButton("OK", true), new MacDialogButton("Cancel") };
            Assert.AreEqual("\r", MacDialogCApi.KeyEquivalent(firstDefault, 0));
            Assert.IsNull(MacDialogCApi.KeyEquivalent(firstDefault, 1));
            var noDefault = new[] { new MacDialogButton("Yes"), new MacDialogButton("No") };
            Assert.IsNull(MacDialogCApi.KeyEquivalent(noDefault, 0));
        }

        // A caller may set the fields after the constructor (implementation review v1, R-1): MacLibrary gives a
        // default button Return whatever its key equivalent.
        [Test]
        public void KeyEquivalent_LaterDefaultSetAfterTheConstructor()
        {
            var setDefault = new[] { new MacDialogButton("Cancel"), new MacDialogButton("OK") { isDefault = true } };
            Assert.AreEqual("", MacDialogCApi.KeyEquivalent(setDefault, 0));
            var otherKey = new[] { new MacDialogButton("Cancel"), new MacDialogButton("OK", true) { keyEquivalent = "o" } };
            Assert.AreEqual("", MacDialogCApi.KeyEquivalent(otherKey, 0));
            Assert.AreEqual("o", MacDialogCApi.KeyEquivalent(otherKey, 1));
        }

        [Test]
        public void BuildAlert_KeepsAnExplicitEscape()
        {
            var allocated = new List<IntPtr>();
            try
            {
                MacDialogButton[] buttons = { new MacDialogButton("OK", true), new MacDialogButton("Esc", false, "\u001b") };
                MacDialogCApi.AlertRequest request = MacDialogCApi.BuildAlert("T", "m", buttons, Info(), allocated);
                var second = Marshal.PtrToStructure<MacDialogCApi.AlertButton>(request.Buttons + 32);
                Assert.AreEqual("\u001b", Utf8(second.KeyEquivalent));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void BuildAlert_WritesEveryField()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var options = new MacDialogOptions(MacDialogOptions.AlertStyle.Critical, showsSuppressionButton: false, suppressionButtonTitle: "dropped",
                    icon: new MacIconConfiguration(MacIconConfiguration.IconType.SystemSymbol, "star", MacIconConfiguration.RenderingMode.Palette,
                        new[] { "#111111", null! }, 0f, MacIconConfiguration.Weight.Bold, MacIconConfiguration.Scale.Small));
                MacDialogButton[] buttons = { new MacDialogButton("Cancel"), new MacDialogButton("OK", true) };
                MacDialogCApi.AlertRequest request = MacDialogCApi.BuildAlert("T", null, buttons, options, allocated);

                Assert.AreEqual(64u, request.StructSize);
                Assert.AreEqual("T", Utf8(request.Title));
                Assert.AreEqual(IntPtr.Zero, request.Message);
                Assert.AreEqual(2, request.Style);
                Assert.AreEqual(0, request.ShowSuppression);
                Assert.AreEqual(IntPtr.Zero, request.SuppressionTitle, "no title without the checkbox (D-5)");
                Assert.AreEqual(2u, request.ButtonCount.ToUInt32());
                var first = Marshal.PtrToStructure<MacDialogCApi.AlertButton>(request.Buttons);
                var second = Marshal.PtrToStructure<MacDialogCApi.AlertButton>(request.Buttons + 32);
                Assert.AreEqual(32u, first.StructSize);
                Assert.AreEqual("Cancel", Utf8(first.Title));
                Assert.AreEqual("", Utf8(first.KeyEquivalent));
                Assert.AreEqual(0, first.IsDefault);
                Assert.AreEqual("OK", Utf8(second.Title));
                Assert.AreEqual("\r", Utf8(second.KeyEquivalent));
                Assert.AreEqual(1, second.IsDefault);
                byte[] raw = new byte[32];
                Marshal.Copy(request.Buttons, raw, 0, 32);
                Assert.That(raw.Skip(25).Take(7), Is.All.EqualTo((byte)0), "reserved bytes are 0 (R-5)");

                var icon = Marshal.PtrToStructure<MacDialogCApi.Icon>(request.Icon);
                Assert.AreEqual(56u, icon.StructSize);
                Assert.AreEqual(1, icon.Kind);
                Assert.AreEqual(3, icon.RenderingMode);
                Assert.AreEqual("star", Utf8(icon.Value));
                Assert.AreEqual(1u, icon.ColorCount.ToUInt32(), "the null color is dropped");
                Assert.AreEqual("#111111", Utf8(Marshal.ReadIntPtr(icon.Colors)));
                Assert.AreEqual(0d, icon.PointSize);
                Assert.AreEqual(7, icon.Weight);
                Assert.AreEqual(1, icon.Scale);
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void BuildAlert_SuppressionTitleGoesWithTheCheckbox()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var options = new MacDialogOptions(MacDialogOptions.AlertStyle.Informational, showsSuppressionButton: true, suppressionButtonTitle: "Don't ask");
                MacDialogCApi.AlertRequest request = MacDialogCApi.BuildAlert("T", "m", new[] { new MacDialogButton("OK", true) }, options, allocated);
                Assert.AreEqual(1, request.ShowSuppression);
                Assert.AreEqual("Don't ask", Utf8(request.SuppressionTitle));
                Assert.AreEqual(IntPtr.Zero, request.Icon);
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [TestCase(2, 0, 0)]
        [TestCase(3, 0, 1)]
        [TestCase(4, 1, 0)]
        [TestCase(5, 1, 1)]
        public void BuildOpenPanel_ChoiceAndMultiple(int kindValue, int choose, int multiple)
        {
            var kind = (Kind)kindValue;
            var allocated = new List<IntPtr>();
            try
            {
                MacDialogCApi.OpenPanelRequest request = MacDialogCApi.BuildOpenPanel(kind, "T", null, new[] { "txt", "md" }, "", allocated);
                Assert.AreEqual(56u, request.StructSize);
                Assert.AreEqual(choose, request.Choose);
                Assert.AreEqual(multiple, request.AllowsMultiple);
                Assert.AreEqual(2u, request.AllowedTypeCount.ToUInt32());
                Assert.AreEqual("md", Utf8(Marshal.ReadIntPtr(request.AllowedTypes, IntPtr.Size)));
                Assert.AreEqual(IntPtr.Zero, request.Directory, "an empty directory is the default (D-8)");
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void BuildSavePanel_NullsStayNull()
        {
            var allocated = new List<IntPtr>();
            try
            {
                MacDialogCApi.SavePanelRequest request = MacDialogCApi.BuildSavePanel("T", null, null, null, "/tmp/x", allocated);
                Assert.AreEqual(56u, request.StructSize);
                Assert.AreEqual(IntPtr.Zero, request.Message);
                Assert.AreEqual(IntPtr.Zero, request.NameField);
                Assert.AreEqual(IntPtr.Zero, request.AllowedTypes);
                Assert.AreEqual(0u, request.AllowedTypeCount.ToUInt32());
                Assert.AreEqual("/tmp/x", Utf8(request.Directory));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        // ── Completions (D-7, D-12, D-13) ──

        [Test]
        public void ToAlertArgs_SuccessAndFailure()
        {
            Assert.AreEqual(("OK", 1, true, false, true, (string?)null),
                MacDialogCApi.ToAlertArgs(new MacDialogCApi.Answer(Kind.Alert, 0, 1, "OK", true)));
            Assert.AreEqual(((string?)null, -1, false, false, false, "Failed to showDialog: the app is not in the foreground."),
                MacDialogCApi.ToAlertArgs(new MacDialogCApi.Answer(Kind.Alert, MacDialogCApi.ErrorNotForeground)));
            Assert.AreEqual(((string?)null, -1, false, true, true, (string?)null), MacDialogCApi.HelpArgs());
        }

        [Test]
        public void ToOpenPanelArgs_CancelIs1xShape()
        {
            var cancel = MacDialogCApi.ToOpenPanelArgs(new MacDialogCApi.Answer(Kind.File, 0, directory: ""));
            Assert.AreEqual(((string[]?)null, -1, (string?)null, true, true, (string?)null), cancel);
            var chosen = MacDialogCApi.ToOpenPanelArgs(new MacDialogCApi.Answer(Kind.MultiFile, 0, paths: new[] { "/a", "/b" }, directory: "/d"));
            Assert.AreEqual(new[] { "/a", "/b" }, chosen.paths);
            Assert.AreEqual((2, "/d", false, true, (string?)null), (chosen.count, chosen.directory, chosen.cancelled, chosen.isSuccess, chosen.error));
            Assert.AreEqual("Failed to showMultiFolderDialog: the dialog was closed by the system.",
                MacDialogCApi.ToOpenPanelArgs(new MacDialogCApi.Answer(Kind.MultiFolder, MacDialogCApi.ErrorCanceledBySystem)).error);
        }

        [Test]
        public void ToSavePanelArgs_CancelIs1xShape()
        {
            Assert.AreEqual(((string?)null, -1, (string?)null, true, true, (string?)null),
                MacDialogCApi.ToSavePanelArgs(new MacDialogCApi.Answer(Kind.Save, 0, directory: "")));
            Assert.AreEqual(("/d/out.txt", 1, "/d", false, true, (string?)null),
                MacDialogCApi.ToSavePanelArgs(new MacDialogCApi.Answer(Kind.Save, 0, directory: "/d", savePath: "/d/out.txt")));
        }

        [TestCase(MacDialogCApi.ErrorShowFailed, "Failed to showFileDialog: the dialog could not be shown.")]
        [TestCase(MacDialogCApi.ErrorCanceled, "Failed to showFileDialog: the dialog was canceled.")]
        [TestCase(MacDialogCApi.ErrorInvalidParameter, "Failed to showFileDialog: the request was invalid.")]
        [TestCase(MacDialogCApi.ErrorUnknown, "Failed to showFileDialog: UNKNOWN.")]
        [TestCase(42, "Failed to showFileDialog: 42.")]
        public void CompletionFailureMessage_Wording(int error, string message)
        {
            Assert.AreEqual(message, MacDialogCApi.CompletionFailureMessage(Kind.File, error));
        }

        [Test]
        public void EntryAndUnavailableMessages()
        {
            Assert.AreEqual("Failed to showSaveFileDialog: the request was rejected (INVALID_PARAMETER).",
                MacDialogCApi.EntryFailureMessage(Kind.Save, MacDialogCApi.ErrorInvalidParameter));
            Assert.AreEqual("Failed to showMultiFolderDialog: the native library is not available.", MacDialogCApi.NativeUnavailableMessage(Kind.MultiFolder));
        }

        // ── The per-call table (D-1, R2-2) ──

        [Test]
        public void Calls_TakeOnceAndPeekForHelp()
        {
            var calls = new MacDialogCalls();
            var a = new object();
            long first = calls.Add(a, Kind.Alert);
            long second = calls.Add(a, Kind.Save);
            Assert.AreNotEqual(0, first);
            Assert.AreNotEqual(first, second);
            Assert.IsTrue(calls.TryPeek(first, out var peeked));
            Assert.AreEqual(Kind.Alert, peeked.Kind);
            Assert.IsTrue(calls.TryTake(first, out var taken));
            Assert.AreSame(a, taken.Owner);
            Assert.IsFalse(calls.TryTake(first, out _), "a completion is taken once");
            calls.Remove(second);
            Assert.AreEqual(0, calls.Count);
            Assert.IsFalse(calls.TryTake(12345, out _));
        }

        [Test]
        public void Calls_GoBackToTheManagerThatAsked()
        {
            var calls = new MacDialogCalls();
            var before = new object();
            long number = calls.Add(before, Kind.File);
            var after = new object();
            calls.Add(after, Kind.File);
            Assert.IsTrue(calls.TryTake(number, out var call));
            Assert.AreSame(before, call.Owner, "a manager made later does not receive an earlier call (Codex C-2)");
        }

        // ── The manager in the Editor (D-10 (a), D-11, R-6) ──

        private GameObject? _object;

        [TearDown]
        public void TearDown()
        {
            if (_object != null) UnityEngine.Object.DestroyImmediate(_object);
        }

        private MacDialogManager Manager()
        {
            _object = new GameObject("MacDialogCApiTests");
            return _object.AddComponent<MacDialogManager>();
        }

        [Test]
        public void Raise_EachKindRaisesItsOwnEvent()
        {
            MacDialogManager manager = Manager();
            var raised = new List<string>();
            manager.AlertDialogResult += (_, _, _, _, _, _) => raised.Add("Alert");
            manager.FileDialogResult += (_, _, _, _, _, _) => raised.Add("File");
            manager.MultiFileDialogResult += (_, _, _, _, _, _) => raised.Add("MultiFile");
            manager.FolderDialogResult += (_, _, _, _, _, _) => raised.Add("Folder");
            manager.MultiFolderDialogResult += (_, _, _, _, _, _) => raised.Add("MultiFolder");
            manager.SaveFileDialogResult += (_, _, _, _, _, _) => raised.Add("Save");
            foreach (Kind kind in Enum.GetValues(typeof(Kind)))
            {
                manager.Raise(new MacDialogCApi.Answer(kind, 0));
                manager.Raise(new MacDialogCApi.Answer(kind, MacDialogCApi.ErrorShowFailed));
            }
            Assert.AreEqual(new[] { "Alert", "Alert", "File", "File", "MultiFile", "MultiFile", "Folder", "Folder", "MultiFolder", "MultiFolder", "Save", "Save" }, raised.ToArray());
        }

        [Test]
        public void Raise_ASubscribersExceptionIsLoggedWith1xMessage()
        {
            MacDialogManager manager = Manager();
            manager.FolderDialogResult += (_, _, _, _, _, _) => throw new InvalidOperationException("boom");
            LogAssert.Expect(LogType.Error, "FolderDialogResult callback error: boom");
            manager.Raise(new MacDialogCApi.Answer(Kind.Folder, 0));
        }

        [Test]
        public void ShowInTheEditor_FailsWithinTheCallOnce()
        {
            MacDialogManager manager = Manager();
            var events = new List<string?>();
            manager.AlertDialogResult += (_, _, _, _, ok, error) => events.Add($"alert {ok} {error}");
            manager.FileDialogResult += (_, _, _, _, ok, error) => events.Add($"file {ok} {error}");
            manager.MultiFileDialogResult += (_, _, _, _, ok, error) => events.Add($"multi-file {ok} {error}");
            manager.FolderDialogResult += (_, _, _, _, ok, error) => events.Add($"folder {ok} {error}");
            manager.MultiFolderDialogResult += (_, _, _, _, ok, error) => events.Add($"multi-folder {ok} {error}");
            manager.SaveFileDialogResult += (_, _, _, _, ok, error) => events.Add($"save {ok} {error}");

            manager.ShowDialog("T", "m", new[] { new MacDialogButton("OK", true) }, Info());
            manager.ShowFileDialog("T");
            manager.ShowMultiFileDialog("T");
            manager.ShowFolderDialog("T");
            manager.ShowMultiFolderDialog("T");
            manager.ShowSaveFileDialog("T");

            Assert.AreEqual(new[]
            {
                "alert False Failed to showDialog: the native library is not available.",
                "file False Failed to showFileDialog: the native library is not available.",
                "multi-file False Failed to showMultiFileDialog: the native library is not available.",
                "folder False Failed to showFolderDialog: the native library is not available.",
                "multi-folder False Failed to showMultiFolderDialog: the native library is not available.",
                "save False Failed to showSaveFileDialog: the native library is not available.",
            }, events.ToArray());
            Assert.AreEqual(0, MacDialogManager.Calls.Count, "nothing waits for a completion");
        }

        // Submit with a fake C ABI (implementation review v1, R-3; Codex C-1).

        [Test]
        public void Submit_RejectedRaisesOnceAndDropsTheCall()
        {
            MacDialogManager manager = Manager();
            int before = MacDialogManager.Calls.Count;
            var errors = new List<string?>();
            manager.FileDialogResult += (_, _, _, _, _, error) => errors.Add(error);
            LogAssert.Expect(LogType.Error, "Failed to showFileDialog: the request was rejected (INVALID_PARAMETER).");
            manager.Submit(Kind.File, (_, _) => MacDialogCApi.ErrorInvalidParameter);
            Assert.AreEqual(new[] { "Failed to showFileDialog: the request was rejected (INVALID_PARAMETER)." }, errors.ToArray());
            Assert.AreEqual(before, MacDialogManager.Calls.Count);
        }

        [Test]
        public void Submit_AnExceptionRaisesOnceAsInternalError()
        {
            MacDialogManager manager = Manager();
            int before = MacDialogManager.Calls.Count;
            var errors = new List<string?>();
            manager.SaveFileDialogResult += (_, _, _, _, _, error) => errors.Add(error);
            LogAssert.Expect(LogType.Error, "showSaveFileDialog error: boom");
            manager.Submit(Kind.Save, (_, _) => throw new InvalidOperationException("boom"));
            Assert.AreEqual(new[] { "Internal error: boom" }, errors.ToArray());
            Assert.AreEqual(before, MacDialogManager.Calls.Count);
        }

        [Test]
        public void Submit_ASubscribersExceptionIsNotARequestFailure()
        {
            MacDialogManager manager = Manager();
            int raised = 0;
            manager.FolderDialogResult += (_, _, _, _, _, _) =>
            {
                raised++;
                throw new InvalidOperationException("subscriber");
            };
            LogAssert.Expect(LogType.Error, "Failed to showFolderDialog: the request was rejected (INVALID_PARAMETER).");
            Assert.Throws<InvalidOperationException>(() => manager.Submit(Kind.Folder, (_, _) => MacDialogCApi.ErrorInvalidParameter));
            Assert.AreEqual(1, raised, "raised once, not again as an internal error");
        }

        [Test]
        public void Submit_AcceptedWaitsForTheCompletion()
        {
            MacDialogManager manager = Manager();
            int before = MacDialogManager.Calls.Count;
            long number = 0;
            int raised = 0;
            manager.AlertDialogResult += (_, _, _, _, _, _) => raised++;
            manager.Submit(Kind.Alert, (_, userData) =>
            {
                number = userData.ToInt64();
                return MacDialogCApi.ErrorNone;
            });
            Assert.AreEqual(0, raised);
            Assert.AreEqual(before + 1, MacDialogManager.Calls.Count);
            Assert.IsTrue(MacDialogManager.Calls.TryTake(number, out _));
        }

        [Test]
        public void ShowDialog_NullButtonsFailOnceWithoutThrowing()
        {
            MacDialogManager manager = Manager();
            var errors = new List<string?>();
            manager.AlertDialogResult += (_, _, _, _, _, error) => errors.Add(error);
            LogAssert.Expect(LogType.Error, MacDialogCApi.NoButtons);
            manager.ShowDialog("T", "m", null!, Info());
            Assert.AreEqual(new[] { MacDialogCApi.NoButtons }, errors.ToArray());
        }
    }
}
