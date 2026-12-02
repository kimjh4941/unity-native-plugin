#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using System;
using System.Text;
using NUnit.Framework;

using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
namespace JonghyunKim.NativeToolkit.Tests
{
    /// <summary>
    /// EditMode tests for the macOS clipboard response parser. Covers the distinction between an
    /// explicit null and a missing key, the top-level array shapes, the 64-bit change count, and
    /// the failure paths that must not produce a half-built value.
    /// </summary>
    public sealed class MacClipboardJsonParserTests
    {
        // ── ownership and scope ──────────────────────────────────────────────

        private const string FullDetectedValues =
            "{\"patterns\":[\"links\"]," +
            "\"probableWebURL\":\"https://example.com\",\"probableWebSearch\":null,\"number\":12.5," +
            "\"links\":[{\"matchedString\":\"m\",\"url\":\"https://example.com\"}]," +
            "\"phoneNumbers\":[{\"matchedString\":\"p\",\"phoneNumber\":\"+81\",\"label\":\"home\"}]," +
            "\"emailAddresses\":[{\"matchedString\":\"e\",\"emailAddress\":\"a@b.c\",\"label\":null}]," +
            "\"postalAddresses\":[{\"matchedString\":\"a\",\"street\":\"s\",\"city\":null,\"state\":null," +
            "\"postalCode\":null,\"country\":\"JP\"}]," +
            "\"calendarEvents\":[{\"matchedString\":\"c\",\"isAllDay\":true," +
            "\"startDate\":\"2026-09-03T00:00:00Z\",\"startTimeZoneIdentifier\":\"Asia/Tokyo\"," +
            "\"endDate\":null,\"endTimeZoneIdentifier\":null}]," +
            "\"shipmentTrackingNumbers\":[{\"matchedString\":\"s\",\"carrier\":\"X\",\"trackingNumber\":\"1\"}]," +
            "\"flightNumbers\":[{\"matchedString\":\"f\",\"airline\":\"NH\",\"flightNumber\":\"1\"}]," +
            "\"moneyAmounts\":[{\"matchedString\":\"m\",\"currencyCode\":\"JPY\",\"amount\":100.0}]}";

        [Test]
        public void TryParseDetectedValues_ReadsEveryNestedShape()
        {
            Assert.IsTrue(MacClipboardJsonParser.TryParseDetectedValues(FullDetectedValues, out var values));
            Assert.AreEqual("https://example.com", values!.ProbableWebUrl);
            Assert.AreEqual(12.5, values.Number);
            Assert.AreEqual("https://example.com", values.Links[0].Url);
            Assert.AreEqual("+81", values.PhoneNumbers[0].Value);
            Assert.AreEqual("home", values.PhoneNumbers[0].Label);
            Assert.AreEqual("a@b.c", values.EmailAddresses[0].Value);
            Assert.AreEqual("s", values.PostalAddresses[0].Street);
            Assert.AreEqual("JP", values.PostalAddresses[0].Country);
            Assert.IsTrue(values.CalendarEvents[0].IsAllDay);
            Assert.AreEqual("Asia/Tokyo", values.CalendarEvents[0].StartTimeZoneIdentifier);
            Assert.AreEqual("X", values.ShipmentTrackingNumbers[0].Carrier);
            Assert.AreEqual("NH", values.FlightNumbers[0].Airline);
            Assert.AreEqual(100.0, values.MoneyAmounts[0].Amount);
        }

        [Test]
        public void TryParseDetectedValues_ExplicitNulls_BecomeNullRatherThanFailing()
        {
            Assert.IsTrue(MacClipboardJsonParser.TryParseDetectedValues(FullDetectedValues, out var values));
            Assert.IsNull(values!.ProbableWebSearch);
            Assert.IsNull(values.EmailAddresses[0].Label);
            Assert.IsNull(values.PostalAddresses[0].City);
            Assert.IsNull(values.CalendarEvents[0].EndDate);
        }

        [Test]
        public void TryParseDetectedValues_ParsesIso8601DatesAsUtc()
        {
            Assert.IsTrue(MacClipboardJsonParser.TryParseDetectedValues(FullDetectedValues, out var values));
            DateTimeOffset start = values!.CalendarEvents[0].StartDate!.Value;
            Assert.AreEqual(2026, start.Year);
            Assert.AreEqual(TimeSpan.Zero, start.Offset);
        }

        [Test]
        public void TryParseDetectedValues_UnparsableDate_LeavesTheFieldNullWithoutFailing()
        {
            // The rest of the match is still usable, and the format is the detector's to change.
            string json = FullDetectedValues.Replace("\"2026-09-03T00:00:00Z\"", "\"not-a-date\"");
            Assert.IsTrue(MacClipboardJsonParser.TryParseDetectedValues(json, out var values));
            Assert.IsNull(values!.CalendarEvents[0].StartDate);
            Assert.AreEqual("Asia/Tokyo", values.CalendarEvents[0].StartTimeZoneIdentifier);
        }

        [Test]
        public void TryParseDetectedValues_MissingKey_Fails()
        {
            // Distinct from an explicit null: absence means the response does not match the schema.
            string json = FullDetectedValues.Replace("\"probableWebSearch\":null,", string.Empty);
            Assert.IsFalse(MacClipboardJsonParser.TryParseDetectedValues(json, out _));
        }

        // ── change event ─────────────────────────────────────────────────────

    }
}
#endif
