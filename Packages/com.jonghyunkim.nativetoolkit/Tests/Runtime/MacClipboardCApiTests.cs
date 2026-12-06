#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using JonghyunKim.NativeToolkit.Editor;
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
using JonghyunKim.NativeToolkit.Runtime.macOS.Common;

namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// <see cref="MacClipboardCApi"/> (artifact/macos/clipboard, C ABI design v5, 4): the structs against
    /// native-toolkit's layout tests, the constants against Clipboard.h, the error table (D-3, written here from
    /// MacLibrary's ClipboardError and ClipboardMapping.swift, not copied from the code; R-15), C#'s checks (D-4),
    /// the requests (D-6) and the results (D-7).
    /// </summary>
    public sealed class MacClipboardCApiTests
    {
        private const string PluginsMac = "Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS";

        private static int Offset<T>(string field) => Marshal.OffsetOf<T>(field).ToInt32();

        // ── Layout (StructLayoutTests.m 26-69) ──

        [Test]
        public void Structs_HaveTheHeadersSizesAndOffsets()
        {
            Assert.AreEqual(24, Marshal.SizeOf<MacClipboardCApi.Scope>());
            Assert.AreEqual(32, Marshal.SizeOf<MacClipboardCApi.Representation>());
            Assert.AreEqual(24, Marshal.SizeOf<MacClipboardCApi.Item>());
            Assert.AreEqual(24, Marshal.SizeOf<MacClipboardCApi.WriteContent>());
            Assert.AreEqual(16, Marshal.SizeOf<MacClipboardCApi.WriteOptions>());
            Assert.AreEqual(24, Marshal.SizeOf<MacClipboardCApi.Ownership>());
            Assert.AreEqual(24, Marshal.SizeOf<MacClipboardCApi.CreateRequest>());
            Assert.AreEqual(new[] { 0, 4, 8, 12, 16 },
                new[] { "StructSize", "Reserved0", "Kind", "Reserved1", "Name" }.Select(Offset<MacClipboardCApi.Scope>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16, 24 },
                new[] { "StructSize", "Reserved0", "Type", "Data", "Size" }.Select(Offset<MacClipboardCApi.Representation>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16 },
                new[] { "StructSize", "Reserved0", "Representations", "RepresentationCount" }.Select(Offset<MacClipboardCApi.Item>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16 },
                new[] { "StructSize", "Reserved0", "Items", "ItemCount" }.Select(Offset<MacClipboardCApi.WriteContent>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 9 },
                new[] { "StructSize", "Reserved0", "NotLocalOnly", "Reserved1a" }.Select(Offset<MacClipboardCApi.WriteOptions>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 16 },
                new[] { "StructSize", "Reserved0", "Scope", "ChangeCount" }.Select(Offset<MacClipboardCApi.Ownership>).ToArray());
            Assert.AreEqual(new[] { 0, 4, 8, 12, 16 },
                new[] { "StructSize", "Reserved0", "Kind", "Reserved1", "Name" }.Select(Offset<MacClipboardCApi.CreateRequest>).ToArray());
        }

        // ── Constants (read from the linked Clipboard.h) ──

        private static string ClipboardH()
        {
            string pluginsMac = Path.GetFullPath(PluginsMac);
            XcframeworkPin pin = XcframeworkPin.Read(Path.Combine(pluginsMac, XcframeworkPin.FileName), XcframeworkPin.MacOS);
            string capi = pin.ResolvePresentIn(pluginsMac).Single(name => name.Contains("-capi-"));
            return File.ReadAllText(Path.Combine(pluginsMac, capi, "macos-arm64_x86_64", "MacLibraryCApi.framework", "Versions", "A", "Headers", "NativeToolkitC", "Clipboard.h"));
        }

        [Test]
        public void Constants_MatchClipboardH()
        {
            string h = ClipboardH();
            long Value(string name)
            {
                Match shift = Regex.Match(h, @"\b" + Regex.Escape(name) + @"\s*=\s*1u\s*<<\s*(\d+)");
                if (shift.Success) return 1L << int.Parse(shift.Groups[1].Value);
                Match plain = Regex.Match(h, @"\b" + Regex.Escape(name) + @"\s*=\s*(\d+)");
                Assert.That(plain.Success, Is.True, $"{name} is not in Clipboard.h");
                return long.Parse(plain.Groups[1].Value);
            }
            var errors = new Dictionary<string, int>
            {
                ["NONE"] = MacClipboardCApi.ErrorNone,
                ["INVALID_PARAMETER"] = MacClipboardCApi.ErrorInvalidParameter,
                ["NOT_SUPPORTED"] = MacClipboardCApi.ErrorNotSupported,
                ["UNKNOWN"] = MacClipboardCApi.ErrorUnknown,
                ["EMPTY_CONTENT"] = MacClipboardCApi.ErrorEmptyContent,
                ["EMPTY_ITEMS"] = MacClipboardCApi.ErrorEmptyItems,
                ["UNAVAILABLE"] = MacClipboardCApi.ErrorUnavailable,
                ["READ_NOT_ALLOWED"] = MacClipboardCApi.ErrorReadNotAllowed,
                ["EMPTY_PATTERNS"] = MacClipboardCApi.ErrorEmptyPatterns,
                ["INVALID_TYPE"] = MacClipboardCApi.ErrorInvalidType,
                ["INVALID_NAME"] = MacClipboardCApi.ErrorInvalidName,
                ["CONTENT_TOO_LARGE"] = MacClipboardCApi.ErrorContentTooLarge,
                ["CANNOT_REMOVE_GENERAL"] = MacClipboardCApi.ErrorCannotRemoveGeneral,
                ["LOAD_FAILED"] = MacClipboardCApi.ErrorLoadFailed,
                ["CANCELED"] = MacClipboardCApi.ErrorCanceled,
                ["TIMED_OUT"] = MacClipboardCApi.ErrorTimedOut,
                ["DETECTION_FAILED"] = MacClipboardCApi.ErrorDetectionFailed,
                ["WRITE_REJECTED"] = MacClipboardCApi.ErrorWriteRejected,
                ["OWNERSHIP_LOST"] = MacClipboardCApi.ErrorOwnershipLost,
            };
            foreach (var pair in errors)
                Assert.AreEqual(Value("NTK_CLIPBOARD_ERROR_" + pair.Key), pair.Value, pair.Key);
            Assert.AreEqual(Value("NTK_CLIPBOARD_SCOPE_GENERAL"), MacClipboardCApi.ScopeGeneral);
            Assert.AreEqual(Value("NTK_CLIPBOARD_SCOPE_NAMED"), MacClipboardCApi.ScopeNamed);
            Assert.AreEqual(Value("NTK_CLIPBOARD_SCOPE_UNIQUE"), MacClipboardCApi.ScopeUnique);
            var patterns = new Dictionary<string, uint>
            {
                ["PROBABLE_WEB_URL"] = MacClipboardCApi.PatternProbableWebUrl,
                ["PROBABLE_WEB_SEARCH"] = MacClipboardCApi.PatternProbableWebSearch,
                ["NUMBER"] = MacClipboardCApi.PatternNumber,
                ["LINK"] = MacClipboardCApi.PatternLink,
                ["EMAIL_ADDRESS"] = MacClipboardCApi.PatternEmailAddress,
                ["PHONE_NUMBER"] = MacClipboardCApi.PatternPhoneNumber,
                ["POSTAL_ADDRESS"] = MacClipboardCApi.PatternPostalAddress,
                ["CALENDAR_EVENT"] = MacClipboardCApi.PatternCalendarEvent,
                ["FLIGHT_NUMBER"] = MacClipboardCApi.PatternFlightNumber,
                ["MONEY_AMOUNT"] = MacClipboardCApi.PatternMoneyAmount,
                ["SHIPMENT_TRACKING_NUMBER"] = MacClipboardCApi.PatternShipmentTrackingNumber,
            };
            foreach (var pair in patterns)
                Assert.AreEqual(Value("NTK_CLIPBOARD_PATTERN_" + pair.Key), (long)pair.Value, pair.Key);
            Assert.AreEqual(Value("NTK_CLIPBOARD_METADATA_CONTENT_TYPE"), (long)MacClipboardCApi.MetadataContentType);
        }

        // ── D-3: the error table, row by row (ClipboardMapping.swift 269-288 read backwards) ──

        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorEmptyContent, 1501)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorEmptyItems, 1502)]
        [TestCase(MacClipboardOperations.DetectPatterns, MacClipboardCApi.ErrorEmptyPatterns, 1503)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorInvalidType, 1504)]
        [TestCase(MacClipboardOperations.CreatePasteboard, MacClipboardCApi.ErrorInvalidName, 1505)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorContentTooLarge, 1506)]
        [TestCase(MacClipboardOperations.Read, MacClipboardCApi.ErrorUnavailable, 1507)]
        [TestCase(MacClipboardOperations.RemovePasteboard, MacClipboardCApi.ErrorCannotRemoveGeneral, 1508)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorWriteRejected, 1509)]
        [TestCase(MacClipboardOperations.Append, MacClipboardCApi.ErrorWriteRejected, 1510)]
        [TestCase(MacClipboardOperations.Clear, MacClipboardCApi.ErrorWriteRejected, 1509)]
        [TestCase(MacClipboardOperations.Append, MacClipboardCApi.ErrorOwnershipLost, 1511)]
        [TestCase(MacClipboardOperations.Snapshot, MacClipboardCApi.ErrorInvalidParameter, 1512)]
        [TestCase(MacClipboardOperations.DetectValues, MacClipboardCApi.ErrorNotSupported, 1513)]
        [TestCase(MacClipboardOperations.DetectMetadata, MacClipboardCApi.ErrorReadNotAllowed, 1514)]
        [TestCase(MacClipboardOperations.DetectMetadata, MacClipboardCApi.ErrorDetectionFailed, 1515)]
        [TestCase(MacClipboardOperations.Read, MacClipboardCApi.ErrorLoadFailed, 1521)]
        [TestCase(MacClipboardOperations.Read, MacClipboardCApi.ErrorTimedOut, 1522)]
        [TestCase(MacClipboardOperations.StartObserving, MacClipboardCApi.ErrorInvalidParameter, 1523)]
        [TestCase(MacClipboardOperations.DetectPatterns, MacClipboardCApi.ErrorCanceled, 1524)]
        [TestCase(MacClipboardOperations.Read, MacClipboardCApi.ErrorInvalidParameter, 1599)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorUnknown, 1599)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorOutOfMemory, 1599)]
        [TestCase(MacClipboardOperations.Copy, MacClipboardCApi.ErrorNotInitialized, 1599)]
        [TestCase(MacClipboardOperations.Copy, 999, 1599)]
        public void ToCode_IsTheReverseOfTheMapping(string operation, int error, int code)
        {
            Assert.AreEqual(code, MacClipboardCApi.ToCode(operation, error));
        }

        [TestCase(1501, "No clipboard content was provided.")]
        [TestCase(1505, "Invalid pasteboard name.")]
        [TestCase(1510, "The pasteboard rejected the append operation.")]
        [TestCase(1512, "The type filter must not be empty. Pass nil to disable filtering.")]
        [TestCase(1513, "Pasteboard detection requires macOS 15.4 or later.")]
        [TestCase(1302, "Bridge contract violation: A required argument was missing.")]
        [TestCase(1599, "An unknown clipboard error occurred.")]
        public void Message_IsFixedPerCode(int code, string message)
        {
            Assert.AreEqual(message, MacClipboardCApi.Message(code));
        }

        [Test]
        public void Message_NeverCarriesAValue()
        {
            int[] codes = { 1302, 1501, 1502, 1503, 1504, 1505, 1506, 1507, 1508, 1509, 1510, 1511, 1512, 1513, 1514, 1515, 1521, 1522, 1523, 1524, 1599 };
            foreach (int code in codes)
                Assert.That(MacClipboardCApi.Message(code), Does.Not.Contain(":").Or.EqualTo(MacClipboardCApi.ContractViolationMessage), code.ToString());
        }

        // ── D-4: C#'s checks ──

        [TestCase("public.utf8-plain-text", true)]
        [TestCase("com.example.empty", true)]
        [TestCase("a.b", true)]
        [TestCase("a.b--c", true)]
        [TestCase("A1.B2", true)]
        [TestCase("abc", false)]
        [TestCase("", false)]
        [TestCase(" ", false)]
        [TestCase("not a uti", false)]
        [TestCase("a..b", false)]
        [TestCase(".a.b", false)]
        [TestCase("a.b.", false)]
        [TestCase("a.b-", false)]
        [TestCase("a.-b", false)]
        [TestCase("a.b_c", false)]
        [TestCase("public.utf8-plain-text\0x", false)]
        [TestCase("\0", false)]
        [TestCase("café.b", false)]
        [TestCase("ａ.b", false)]
        public void IsValidTypeIdentifier_Is1xsRule(string identifier, bool valid)
        {
            Assert.AreEqual(valid, MacClipboardCApi.IsValidTypeIdentifier(identifier));
        }

        [Test]
        public void IsValidTypeIdentifier_Null_IsInvalid()
        {
            Assert.IsFalse(MacClipboardCApi.IsValidTypeIdentifier(null));
        }

        private static MacClipboardContentItem Data(string type) => MacClipboardContentItem.Data(type, new byte[] { 1 });

        private static MacClipboardContentItem Empty() => MacClipboardContentItem.FromRepresentations(new Dictionary<string, byte[]>());

        [Test]
        public void CheckContent_GoesItemByItem()
        {
            Assert.AreEqual(1501, MacClipboardCApi.CheckContent(MacClipboardContent.Multiple(Array.Empty<MacClipboardContentItem>())));
            Assert.AreEqual(1502, MacClipboardCApi.CheckContent(MacClipboardContent.Multiple(new[] { Data("a.b"), Empty(), Data("bad") })));
            Assert.AreEqual(1504, MacClipboardCApi.CheckContent(MacClipboardContent.Multiple(new[] { Data("bad"), Empty() })));
            Assert.AreEqual(1504, MacClipboardCApi.CheckContent(MacClipboardContent.Multiple(new[] { Data("a.b"), Data("a\0.b") })));
            Assert.IsNull(MacClipboardCApi.CheckContent(MacClipboardContent.Multiple(new[] { Data("a.b"), Data("c.d") })));
        }

        [Test]
        public void HasNullElement_FindsNullItemsBytesAndTypes()
        {
            Assert.IsTrue(MacClipboardCApi.HasNullElement(MacClipboardContent.Multiple(new MacClipboardContentItem[] { Data("a.b"), null! })));
            Assert.IsTrue(MacClipboardCApi.HasNullElement(MacClipboardContent.Single(
                MacClipboardContentItem.FromRepresentations(new Dictionary<string, byte[]> { ["a.b"] = null! }))));
            Assert.IsFalse(MacClipboardCApi.HasNullElement(MacClipboardContent.Single(Data("a.b"))));
            Assert.IsTrue(MacClipboardCApi.HasNullElement(new string[] { "a.b", null! }));
            Assert.IsFalse(MacClipboardCApi.HasNullElement(new[] { "a.b" }));
            Assert.IsFalse(MacClipboardCApi.HasNullElement((IReadOnlyList<string>?)null));
        }

        [TestCase(0.5, true)]
        [TestCase(60.0, true)]
        [TestCase(0.001, true)]
        [TestCase(0.0, false)]
        [TestCase(60.0001, false)]
        [TestCase(-1.0, false)]
        [TestCase(double.NaN, false)]
        [TestCase(double.PositiveInfinity, false)]
        public void IsValidInterval_Is1xsRange(double seconds, bool valid)
        {
            Assert.AreEqual(valid, MacClipboardCApi.IsValidInterval(seconds));
        }

        [Test]
        public void CutAtNul_EndsWhereTheCStringEnds()
        {
            Assert.IsNull(MacClipboardCApi.CutAtNul(null));
            Assert.AreEqual("", MacClipboardCApi.CutAtNul(""));
            Assert.AreEqual("", MacClipboardCApi.CutAtNul("\0public.data"));
            Assert.AreEqual("public.data", MacClipboardCApi.CutAtNul("public.data\0x"));
            Assert.AreEqual("public.data", MacClipboardCApi.CutAtNul("public.data"));
        }

        [Test]
        public void HasInvalidName_OnlyForANulInAName()
        {
            Assert.IsFalse(MacClipboardCApi.HasInvalidName(null));
            Assert.IsFalse(MacClipboardCApi.HasInvalidName(MacPasteboardScope.General));
            Assert.IsFalse(MacClipboardCApi.HasInvalidName(MacPasteboardScope.Named("ntk.board")));
            Assert.IsTrue(MacClipboardCApi.HasInvalidName(MacPasteboardScope.Named("ntk\0board")));
            Assert.IsTrue(MacClipboardCApi.HasInvalidName(MacPasteboardScope.Unique("\0")));
        }

        [Test]
        public void SnapshotFilter_RemovesNulTypes()
        {
            Assert.IsNull(MacClipboardCApi.SnapshotFilter(null, out MacClipboardCApi.SnapshotMatch all));
            Assert.AreEqual(MacClipboardCApi.SnapshotMatch.All, all);
            Assert.IsNull(MacClipboardCApi.SnapshotFilter(new[] { "public.utf8-plain-text\0x" }, out MacClipboardCApi.SnapshotMatch none));
            Assert.AreEqual(MacClipboardCApi.SnapshotMatch.None, none);
            Assert.AreEqual(new[] { "public.html" },
                MacClipboardCApi.SnapshotFilter(new[] { "a\0b", "public.html" }, out MacClipboardCApi.SnapshotMatch native));
            Assert.AreEqual(MacClipboardCApi.SnapshotMatch.Native, native);
        }

        // ── D-6: requests ──

        private static readonly (MacClipboardDetectionPattern Pattern, uint Bit)[] PatternTable =
        {
            (MacClipboardDetectionPattern.ProbableWebUrl, 1u << 0),
            (MacClipboardDetectionPattern.ProbableWebSearch, 1u << 1),
            (MacClipboardDetectionPattern.Number, 1u << 2),
            (MacClipboardDetectionPattern.Links, 1u << 3),
            (MacClipboardDetectionPattern.EmailAddresses, 1u << 4),
            (MacClipboardDetectionPattern.PhoneNumbers, 1u << 5),
            (MacClipboardDetectionPattern.PostalAddresses, 1u << 6),
            (MacClipboardDetectionPattern.CalendarEvents, 1u << 7),
            (MacClipboardDetectionPattern.FlightNumbers, 1u << 8),
            (MacClipboardDetectionPattern.MoneyAmounts, 1u << 9),
            (MacClipboardDetectionPattern.ShipmentTrackingNumbers, 1u << 10),
        };

        [Test]
        public void Patterns_MapByNameToIosBits_AllEleven()
        {
            Assert.AreEqual(Enum.GetValues(typeof(MacClipboardDetectionPattern)).Length, PatternTable.Length);
            foreach (var (pattern, bit) in PatternTable)
            {
                Assert.IsTrue(MacClipboardCApi.TryGetPatternBit(pattern, out uint mapped), pattern.ToString());
                Assert.AreEqual(bit, mapped, pattern.ToString());
            }
            Assert.IsTrue(MacClipboardCApi.TryToPatternBits(PatternTable.Select(p => p.Pattern), out uint every));
            Assert.AreEqual(0x7FFu, every);
            Assert.IsTrue(MacClipboardCApi.TryToPatternBits(Array.Empty<MacClipboardDetectionPattern>(), out uint nothing));
            Assert.AreEqual(0u, nothing);
            Assert.IsFalse(MacClipboardCApi.TryToPatternBits(new[] { (MacClipboardDetectionPattern)99 }, out _),
                "99 & 31 would be LINK if mapped by shift");
        }

        [Test]
        public void Options_NotLocalOnlyIsTheOppositeOfLocalOnly()
        {
            var allocated = new List<IntPtr>();
            try
            {
                Assert.AreEqual(IntPtr.Zero, MacClipboardCApi.BuildOptions(null, allocated), "null is NULL: the C default keeps it on this Mac");
                foreach (var (options, expected) in new[]
                         {
                             (MacClipboardCopyOptions.PrivacyPreservingDefault, (byte)0),
                             (MacClipboardCopyOptions.Create(true), (byte)0),
                             (MacClipboardCopyOptions.Create(false), (byte)1),
                         })
                {
                    var read = Marshal.PtrToStructure<MacClipboardCApi.WriteOptions>(MacClipboardCApi.BuildOptions(options, allocated));
                    Assert.AreEqual(16u, read.StructSize);
                    Assert.AreEqual(expected, read.NotLocalOnly, $"LocalOnly {options.LocalOnly}");
                }
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void Scope_GeneralIsNullUnlessExplicit_NamedAndUniqueCarryTheName()
        {
            var allocated = new List<IntPtr>();
            try
            {
                Assert.AreEqual(IntPtr.Zero, MacClipboardCApi.BuildScope(null, allocated));
                Assert.AreEqual(IntPtr.Zero, MacClipboardCApi.BuildScope(MacPasteboardScope.General, allocated));

                var general = Marshal.PtrToStructure<MacClipboardCApi.Scope>(MacClipboardCApi.BuildScope(MacPasteboardScope.General, allocated, explicitGeneral: true));
                Assert.AreEqual(24u, general.StructSize);
                Assert.AreEqual(MacClipboardCApi.ScopeGeneral, general.Kind);
                Assert.AreEqual(IntPtr.Zero, general.Name);

                var named = Marshal.PtrToStructure<MacClipboardCApi.Scope>(MacClipboardCApi.BuildScope(MacPasteboardScope.Named("ntk.板"), allocated));
                Assert.AreEqual(MacClipboardCApi.ScopeNamed, named.Kind);
                Assert.AreEqual("ntk.板", Utf8At(named.Name));

                var unique = Marshal.PtrToStructure<MacClipboardCApi.Scope>(MacClipboardCApi.BuildScope(MacPasteboardScope.Unique("u-1"), allocated));
                Assert.AreEqual(MacClipboardCApi.ScopeUnique, unique.Kind);
                Assert.AreEqual("u-1", Utf8At(unique.Name));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void Content_IsReadBackItemByItem()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var content = MacClipboardContent.Multiple(new[]
                {
                    MacClipboardContentItem.Html("<b>x</b>", "x"),
                    MacClipboardContentItem.Data("com.example.empty", Array.Empty<byte>()),
                });
                var written = Marshal.PtrToStructure<MacClipboardCApi.WriteContent>(MacClipboardCApi.BuildContent(content, allocated));
                Assert.AreEqual(24u, written.StructSize);
                Assert.AreEqual(2UL, written.ItemCount.ToUInt64());

                var first = Marshal.PtrToStructure<MacClipboardCApi.Item>(written.Items);
                Assert.AreEqual(24u, first.StructSize);
                Assert.AreEqual(2UL, first.RepresentationCount.ToUInt64());
                var types = new Dictionary<string, string>();
                for (int r = 0; r < 2; r++)
                {
                    var representation = Marshal.PtrToStructure<MacClipboardCApi.Representation>(first.Representations + r * 32);
                    Assert.AreEqual(32u, representation.StructSize);
                    var bytes = new byte[(int)representation.Size.ToUInt64()];
                    Marshal.Copy(representation.Data, bytes, 0, bytes.Length);
                    types[Utf8At(representation.Type)] = Encoding.UTF8.GetString(bytes);
                }
                Assert.AreEqual("<b>x</b>", types[MacClipboardTypes.Html]);
                Assert.AreEqual("x", types[MacClipboardTypes.PlainText]);

                var second = Marshal.PtrToStructure<MacClipboardCApi.Item>(written.Items + 24);
                var empty = Marshal.PtrToStructure<MacClipboardCApi.Representation>(second.Representations);
                Assert.AreEqual("com.example.empty", Utf8At(empty.Type));
                Assert.AreEqual(0UL, empty.Size.ToUInt64());
                Assert.AreEqual(IntPtr.Zero, empty.Data, "0 bytes go as NULL");
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        [Test]
        public void OwnershipAndCreateRequest_AreReadBack()
        {
            var allocated = new List<IntPtr>();
            try
            {
                var general = Marshal.PtrToStructure<MacClipboardCApi.Ownership>(
                    MacClipboardCApi.BuildOwnership(new MacPasteboardOwnership(MacPasteboardScope.General, 42), allocated));
                Assert.AreEqual(24u, general.StructSize);
                Assert.AreEqual(IntPtr.Zero, general.Scope);
                Assert.AreEqual(42L, general.ChangeCount);

                var named = Marshal.PtrToStructure<MacClipboardCApi.Ownership>(
                    MacClipboardCApi.BuildOwnership(new MacPasteboardOwnership(MacPasteboardScope.Named("ntk.mc11"), 7), allocated));
                Assert.AreEqual("ntk.mc11", Utf8At(Marshal.PtrToStructure<MacClipboardCApi.Scope>(named.Scope).Name));

                var unique = Marshal.PtrToStructure<MacClipboardCApi.CreateRequest>(MacClipboardCApi.BuildCreateRequest(MacPasteboardCreationRequest.Unique, allocated));
                Assert.AreEqual(24u, unique.StructSize);
                Assert.AreEqual(MacClipboardCApi.ScopeUnique, unique.Kind);
                Assert.AreEqual(IntPtr.Zero, unique.Name);

                var request = Marshal.PtrToStructure<MacClipboardCApi.CreateRequest>(
                    MacClipboardCApi.BuildCreateRequest(MacPasteboardCreationRequest.Named("ntk.mc35"), allocated));
                Assert.AreEqual(MacClipboardCApi.ScopeNamed, request.Kind);
                Assert.AreEqual("ntk.mc35", Utf8At(request.Name));
            }
            finally
            {
                MacNativeToolkitCApi.FreeAll(allocated);
            }
        }

        private static string Utf8At(IntPtr pointer)
        {
            var bytes = new List<byte>();
            for (int i = 0; ; i++)
            {
                byte b = Marshal.ReadByte(pointer, i);
                if (b == 0) break;
                bytes.Add(b);
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }

        // ── D-7: results ──

        [Test]
        public void PatternsFromBits_AreIn1xsRawNameOrder()
        {
            List<MacClipboardDetectionPattern> every = MacClipboardCApi.PatternsFromBits(0x7FF);
            Assert.AreEqual(new[]
            {
                MacClipboardDetectionPattern.CalendarEvents,           // calendarEvents
                MacClipboardDetectionPattern.EmailAddresses,           // emailAddresses
                MacClipboardDetectionPattern.FlightNumbers,            // flightNumbers
                MacClipboardDetectionPattern.Links,                    // links
                MacClipboardDetectionPattern.MoneyAmounts,             // moneyAmounts
                MacClipboardDetectionPattern.Number,                   // number
                MacClipboardDetectionPattern.PhoneNumbers,             // phoneNumbers
                MacClipboardDetectionPattern.PostalAddresses,          // postalAddresses
                MacClipboardDetectionPattern.ProbableWebSearch,        // probableWebSearch
                MacClipboardDetectionPattern.ProbableWebUrl,           // probableWebURL
                MacClipboardDetectionPattern.ShipmentTrackingNumbers,  // shipmentTrackingNumbers
            }, every);
            Assert.AreEqual(new[] { MacClipboardDetectionPattern.EmailAddresses }, MacClipboardCApi.PatternsFromBits(1u << 4), "bit 4 is email, not phone");
            Assert.AreEqual(new[] { MacClipboardDetectionPattern.MoneyAmounts }, MacClipboardCApi.PatternsFromBits(1u << 9));
            Assert.AreEqual(0, MacClipboardCApi.PatternsFromBits(1u << 20).Count, "an unknown bit is left out");
        }

        [Test]
        public void AccessBehaviorFrom_MapsZeroToFour()
        {
            Assert.AreEqual(MacClipboardAccessBehavior.Default, MacClipboardCApi.AccessBehaviorFrom(0));
            Assert.AreEqual(MacClipboardAccessBehavior.Ask, MacClipboardCApi.AccessBehaviorFrom(1));
            Assert.AreEqual(MacClipboardAccessBehavior.AlwaysAllow, MacClipboardCApi.AccessBehaviorFrom(2));
            Assert.AreEqual(MacClipboardAccessBehavior.AlwaysDeny, MacClipboardCApi.AccessBehaviorFrom(3));
            Assert.AreEqual(MacClipboardAccessBehavior.Unavailable, MacClipboardCApi.AccessBehaviorFrom(4));
            Assert.AreEqual(MacClipboardAccessBehavior.Unknown, MacClipboardCApi.AccessBehaviorFrom(5));
        }

        [Test]
        public void MetadataFrom_ReadsTheBitAndTheType()
        {
            MacClipboardDetectedMetadata typed = MacClipboardCApi.MetadataFrom(MacClipboardCApi.MetadataContentType, "public.html");
            Assert.AreEqual(new[] { MacClipboardMetadataType.ContentType }, typed.MetadataTypes);
            Assert.AreEqual("public.html", typed.ContentTypeIdentifier);
            MacClipboardDetectedMetadata bare = MacClipboardCApi.MetadataFrom(0, null);
            Assert.AreEqual(0, bare.MetadataTypes.Count);
            Assert.IsNull(bare.ContentTypeIdentifier);
        }

        [Test]
        public void ScopeFrom_ReadsTheKindAndRejectsWhatItCannotUse()
        {
            Assert.AreSame(MacPasteboardScope.General, MacClipboardCApi.ScopeFrom(MacClipboardCApi.ScopeGeneral, null));
            MacPasteboardScope named = MacClipboardCApi.ScopeFrom(MacClipboardCApi.ScopeNamed, "ntk.mc11");
            Assert.AreEqual(MacPasteboardScopeKind.Named, named.Kind);
            Assert.AreEqual("ntk.mc11", named.Name);
            Assert.AreEqual(MacPasteboardScopeKind.Unique, MacClipboardCApi.ScopeFrom(MacClipboardCApi.ScopeUnique, "u-1").Kind);
            Assert.Throws<InvalidOperationException>(() => MacClipboardCApi.ScopeFrom(-1, null));
            Assert.Throws<ArgumentException>(() => MacClipboardCApi.ScopeFrom(MacClipboardCApi.ScopeNamed, null));
        }

        [Test]
        public void SnapshotFrom_MakesTheMatchesByHowItWasCalled()
        {
            var types = new IReadOnlyList<string>[] { new[] { "a.b" }, new[] { "c.d" }, new[] { "e.f" } };
            Assert.AreEqual(new[] { 0, 1, 2 }, MacClipboardCApi.SnapshotFrom(1, types, new[] { 2 }, MacClipboardCApi.SnapshotMatch.All).MatchingItemIndexes);
            Assert.AreEqual(new[] { 2 }, MacClipboardCApi.SnapshotFrom(1, types, new[] { 2 }, MacClipboardCApi.SnapshotMatch.Native).MatchingItemIndexes);
            Assert.AreEqual(0, MacClipboardCApi.SnapshotFrom(1, types, new[] { 2 }, MacClipboardCApi.SnapshotMatch.None).MatchingItemIndexes.Count);
            Assert.AreEqual(3, MacClipboardCApi.SnapshotFrom(1, types, new[] { 2 }, MacClipboardCApi.SnapshotMatch.None).ItemTypes.Count);
        }

        [Test]
        public void IsTooLarge_IsOver32MiB()
        {
            Assert.IsFalse(MacClipboardCApi.IsTooLarge(32UL * 1024 * 1024));
            Assert.IsTrue(MacClipboardCApi.IsTooLarge(32UL * 1024 * 1024 + 1));
        }

        // ── D-7, D-10: reading a result through its accessors (implementation review v1, Codex C-2) ──

        /// <summary>Unmanaged strings and bytes a fake handle hands out, freed with the test.</summary>
        private sealed class Memory : IDisposable
        {
            private readonly List<IntPtr> _allocated = new();

            public (IntPtr Pointer, UIntPtr Size) Text(string value)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(value + "\0");
                IntPtr pointer = Marshal.AllocHGlobal(bytes.Length);
                _allocated.Add(pointer);
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                return (pointer, (UIntPtr)(ulong)(bytes.Length - 1));
            }

            public void Dispose()
            {
                foreach (IntPtr pointer in _allocated) Marshal.FreeHGlobal(pointer);
            }
        }

        /// <summary>A read result of items of (type, data or null for NULL, size override).</summary>
        private sealed class FakeRead : MacClipboardCApi.IReadResultSource
        {
            private readonly Memory _memory;
            private readonly (string Type, string? Data, ulong? Size)[][] _items;
            private readonly Dictionary<IntPtr, (string? Data, ulong? Size)> _byType = new();

            public FakeRead(Memory memory, params (string Type, string? Data, ulong? Size)[][] items)
            {
                _memory = memory;
                _items = items;
            }

            public long ChangeCount() => 7;
            public ulong ItemCount() => (ulong)_items.Length;
            public ulong TypeCount(ulong item) => (ulong)_items[item].Length;

            public IntPtr TypeAt(ulong item, ulong index, out UIntPtr size)
            {
                var entry = _items[item][index];
                (IntPtr pointer, UIntPtr length) = _memory.Text(entry.Type);
                _byType[pointer] = (entry.Data, entry.Size);
                size = length;
                return pointer;
            }

            public IntPtr Data(ulong item, IntPtr type, out UIntPtr size)
            {
                (string? data, ulong? forced) = _byType[type];
                if (data == null)
                {
                    size = UIntPtr.Zero;
                    return IntPtr.Zero;
                }
                (IntPtr pointer, UIntPtr length) = _memory.Text(data);
                size = forced.HasValue ? (UIntPtr)forced.Value : length;
                return pointer;
            }
        }

        private sealed class FakeSnapshot : MacClipboardCApi.ISnapshotSource
        {
            private readonly Memory _memory;
            private readonly string[][] _types;
            private readonly long[] _matching;

            public FakeSnapshot(Memory memory, string[][] types, long[] matching)
            {
                _memory = memory;
                _types = types;
                _matching = matching;
            }

            public long ChangeCount() => 9;
            public ulong ItemCount() => (ulong)_types.Length;
            public ulong TypeCount(ulong item) => (ulong)_types[item].Length;

            public IntPtr TypeAt(ulong item, ulong index, out UIntPtr size)
            {
                (IntPtr pointer, UIntPtr length) = _memory.Text(_types[item][index]);
                size = length;
                return pointer;
            }

            public ulong MatchingCount() => (ulong)_matching.Length;
            public long MatchingAt(ulong index) => _matching[index];
        }

        [Test]
        public void ReadContents_ReadsEveryItemAndType_EmptyDataIsAnEmptyArray()
        {
            using var memory = new Memory();
            MacClipboardReadContents contents = MacClipboardCApi.ReadContents(new FakeRead(memory,
                new (string, string?, ulong?)[] { ("public.html", "<b>x</b>", null), ("public.utf8-plain-text", "x", null) },
                new (string, string?, ulong?)[] { ("com.example.empty", "", null) }));
            Assert.AreEqual(7, contents.ChangeCount);
            Assert.AreEqual(2, contents.Items.Count);
            Assert.AreEqual("<b>x</b>", Encoding.UTF8.GetString(contents.Items[0].Representations["public.html"]));
            Assert.AreEqual("x", Encoding.UTF8.GetString(contents.Items[0].Representations["public.utf8-plain-text"]));
            Assert.AreEqual(0, contents.Items[1].Representations["com.example.empty"].Length);
        }

        [Test]
        public void ReadContents_AListedTypeWithoutData_Throws()
        {
            using var memory = new Memory();
            Assert.Throws<InvalidOperationException>(() => MacClipboardCApi.ReadContents(new FakeRead(memory,
                new (string, string?, ulong?)[] { ("public.html", null, null) })));
        }

        [Test]
        public void ReadContents_ARepresentationOverTheLimit_ThrowsTooLargeBeforeCopying()
        {
            using var memory = new Memory();
            // The size is a lie over a 1-byte buffer: the check must come before the copy.
            Assert.Throws<MacClipboardTooLargeException>(() => MacClipboardCApi.ReadContents(new FakeRead(memory,
                new (string, string?, ulong?)[] { ("public.data", "x", 32UL * 1024 * 1024 + 1) })));
        }

        [Test]
        public void ReadBytesWithin_ChecksTheLimitThenCopies()
        {
            using var memory = new Memory();
            (IntPtr pointer, UIntPtr size) = memory.Text("abc");
            Assert.AreEqual(new byte[] { 0x61, 0x62, 0x63 }, MacClipboardCApi.ReadBytesWithin(pointer, size.ToUInt64()));
            Assert.AreEqual(0, MacClipboardCApi.ReadBytesWithin(IntPtr.Zero, 0).Length);
            Assert.Throws<MacClipboardTooLargeException>(() => MacClipboardCApi.ReadBytesWithin(pointer, 32UL * 1024 * 1024 + 1));
        }

        [Test]
        public void ReadSnapshot_ReadsTypesAndMatches_AnIndexOutOfRangeThrows()
        {
            using var memory = new Memory();
            var types = new[] { new[] { "public.html", "public.utf8-plain-text" }, new[] { "public.png" } };
            MacClipboardNative.SnapshotValues values = MacClipboardCApi.ReadSnapshot(new FakeSnapshot(memory, types, new long[] { 1 }));
            Assert.AreEqual(9, values.ChangeCount);
            Assert.AreEqual(new[] { "public.html", "public.utf8-plain-text" }, values.ItemTypes[0]);
            Assert.AreEqual(new[] { "public.png" }, values.ItemTypes[1]);
            Assert.AreEqual(new[] { 1 }, values.Matching);
            Assert.Throws<InvalidOperationException>(() => MacClipboardCApi.ReadSnapshot(new FakeSnapshot(memory, types, new long[] { 2 })));
            Assert.Throws<InvalidOperationException>(() => MacClipboardCApi.ReadSnapshot(new FakeSnapshot(memory, types, new long[] { -1 })));
        }

        [Test]
        public void ReadBytes_CopiesOrGivesAnEmptyArray()
        {
            Assert.AreEqual(0, MacNativeToolkitCApi.ReadBytes(IntPtr.Zero, 0).Length);
            IntPtr data = Marshal.AllocHGlobal(3);
            try
            {
                Marshal.Copy(new byte[] { 1, 2, 3 }, 0, data, 3);
                Assert.AreEqual(new byte[] { 1, 2, 3 }, MacNativeToolkitCApi.ReadBytes(data, 3));
                Assert.AreEqual(0, MacNativeToolkitCApi.ReadBytes(data, 0).Length);
            }
            finally
            {
                Marshal.FreeHGlobal(data);
            }
        }
    }
}
