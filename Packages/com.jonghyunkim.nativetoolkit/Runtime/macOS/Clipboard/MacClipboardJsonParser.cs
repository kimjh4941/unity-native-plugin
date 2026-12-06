#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// Reads the values JSON of <c>ntk_clipboard_detect_values_async</c> (the shape of 1.x's bridge) into the public
    /// result (artifact/macos/clipboard, C ABI design v5, D-11). The other 1.x responses are read from the C ABI's
    /// handles now (stage 4 removed their readers).
    /// <para>
    /// Every method returns <c>false</c> rather than throwing. A response the native layer reported
    /// as a success but that cannot be read is a failure to the caller
    /// (<see cref="MacClipboardErrorCodes.ResponseParseFailed"/>): reading through a broken
    /// response would hand back a half-built value that looks legitimate.
    /// </para>
    /// <para>
    /// Two shapes of "absent" are distinguished, because the native side uses both deliberately:
    /// an explicit <c>null</c> means "asked for and not found", while a missing key means the
    /// response does not match the schema.
    /// </para>
    /// <para>
    /// Intentional deviation from the "log every internal method" rule in csharp.md: these methods
    /// receive clipboard content, which may hold passwords or tokens. Nothing is logged here.
    /// </para>
    /// </summary>
    internal static class MacClipboardJsonParser
    {
        /// <summary>Parses <c>DetectedValuesJson</c>.</summary>
        internal static bool TryParseDetectedValues(string? json, out MacClipboardDetectedValues? values)
        {
            values = null;
            MacJsonValue? root = MacClipboardJsonReader.Parse(json);
            if (root == null) { return false; }

            if (!root.TryGetMember("patterns", out MacJsonValue patternsValue)
                || patternsValue.Kind != MacJsonValueKind.Array)
            {
                return false;
            }
            var patterns = new List<MacClipboardDetectionPattern>();
            foreach (MacJsonValue value in patternsValue.AsArray())
            {
                if (!value.TryGetString(out string raw)) { return false; }
                if (MacClipboardDetectionPatternExtensions.TryParsePattern(
                        raw, out MacClipboardDetectionPattern pattern))
                {
                    patterns.Add(pattern);
                }
            }

            if (!TryReadNullableString(root, "probableWebURL", out string? probableWebUrl)) { return false; }
            if (!TryReadNullableString(root, "probableWebSearch", out string? probableWebSearch)) { return false; }

            if (!root.TryGetMember("number", out MacJsonValue numberValue)) { return false; }
            double? number = null;
            if (!numberValue.IsNull)
            {
                if (!numberValue.TryGetDouble(out double parsedNumber)) { return false; }
                number = parsedNumber;
            }

            var links = new List<MacClipboardDetectedLink>();
            if (!TryReadArray(root, "links", links, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!TryReadString(v, "url", out string url)) { return false; }
                list.Add(new MacClipboardDetectedLink(matched, url));
                return true;
            }))
            {
                return false;
            }

            var phoneNumbers = new List<MacClipboardLabeledValue>();
            if (!TryReadArray(root, "phoneNumbers", phoneNumbers, static (v, list) =>
                TryReadLabeledValue(v, "phoneNumber", list)))
            {
                return false;
            }

            var emailAddresses = new List<MacClipboardLabeledValue>();
            if (!TryReadArray(root, "emailAddresses", emailAddresses, static (v, list) =>
                TryReadLabeledValue(v, "emailAddress", list)))
            {
                return false;
            }

            var postalAddresses = new List<MacClipboardPostalAddress>();
            if (!TryReadArray(root, "postalAddresses", postalAddresses, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!TryReadNullableString(v, "street", out string? street)) { return false; }
                if (!TryReadNullableString(v, "city", out string? city)) { return false; }
                if (!TryReadNullableString(v, "state", out string? state)) { return false; }
                if (!TryReadNullableString(v, "postalCode", out string? postalCode)) { return false; }
                if (!TryReadNullableString(v, "country", out string? country)) { return false; }
                list.Add(new MacClipboardPostalAddress(matched, street, city, state, postalCode, country));
                return true;
            }))
            {
                return false;
            }

            var calendarEvents = new List<MacClipboardCalendarEvent>();
            if (!TryReadArray(root, "calendarEvents", calendarEvents, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!v.TryGetMember("isAllDay", out MacJsonValue allDayValue)
                    || !allDayValue.TryGetBool(out bool isAllDay))
                {
                    return false;
                }
                if (!TryReadNullableDate(v, "startDate", out DateTimeOffset? start)) { return false; }
                if (!TryReadNullableString(v, "startTimeZoneIdentifier", out string? startZone)) { return false; }
                if (!TryReadNullableDate(v, "endDate", out DateTimeOffset? end)) { return false; }
                if (!TryReadNullableString(v, "endTimeZoneIdentifier", out string? endZone)) { return false; }
                list.Add(new MacClipboardCalendarEvent(matched, isAllDay, start, startZone, end, endZone));
                return true;
            }))
            {
                return false;
            }

            var shipments = new List<MacClipboardShipmentTracking>();
            if (!TryReadArray(root, "shipmentTrackingNumbers", shipments, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!TryReadString(v, "carrier", out string carrier)) { return false; }
                if (!TryReadString(v, "trackingNumber", out string tracking)) { return false; }
                list.Add(new MacClipboardShipmentTracking(matched, carrier, tracking));
                return true;
            }))
            {
                return false;
            }

            var flights = new List<MacClipboardFlightNumber>();
            if (!TryReadArray(root, "flightNumbers", flights, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!TryReadString(v, "airline", out string airline)) { return false; }
                if (!TryReadString(v, "flightNumber", out string flight)) { return false; }
                list.Add(new MacClipboardFlightNumber(matched, airline, flight));
                return true;
            }))
            {
                return false;
            }

            var money = new List<MacClipboardMoneyAmount>();
            if (!TryReadArray(root, "moneyAmounts", money, static (v, list) =>
            {
                if (!TryReadString(v, "matchedString", out string matched)) { return false; }
                if (!TryReadString(v, "currencyCode", out string currency)) { return false; }
                if (!v.TryGetMember("amount", out MacJsonValue amountValue)
                    || !amountValue.TryGetDouble(out double amount))
                {
                    return false;
                }
                list.Add(new MacClipboardMoneyAmount(matched, currency, amount));
                return true;
            }))
            {
                return false;
            }

            values = new MacClipboardDetectedValues(
                patterns, probableWebUrl, probableWebSearch, number, links, phoneNumbers, emailAddresses,
                postalAddresses, calendarEvents, shipments, flights, money);
            return true;
        }

        // ── helpers ──────────────────────────────────────────────────────────

        private static bool TryReadString(MacJsonValue parent, string key, out string value)
        {
            value = string.Empty;
            return parent.TryGetMember(key, out MacJsonValue member) && member.TryGetString(out value);
        }

        // The key must be present: these are written as explicit nulls, so a missing one means the
        // response does not match the schema.
        private static bool TryReadNullableString(MacJsonValue parent, string key, out string? value)
        {
            value = null;
            if (!parent.TryGetMember(key, out MacJsonValue member)) { return false; }
            if (member.IsNull) { return true; }
            if (!member.TryGetString(out string parsed)) { return false; }
            value = parsed;
            return true;
        }

        private static bool TryReadNullableDate(MacJsonValue parent, string key, out DateTimeOffset? value)
        {
            value = null;
            if (!parent.TryGetMember(key, out MacJsonValue member)) { return false; }
            if (member.IsNull) { return true; }
            if (!member.TryGetString(out string text)) { return false; }

            // A date that cannot be read leaves the field null rather than failing the whole
            // event: the rest of the match is still usable, and the format is the detector's.
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset parsed))
            {
                value = parsed;
            }
            return true;
        }

        private static bool TryReadArray<T>(
            MacJsonValue parent, string key, List<T> destination, Func<MacJsonValue, List<T>, bool> readOne)
        {
            if (!parent.TryGetMember(key, out MacJsonValue member)
                || member.Kind != MacJsonValueKind.Array)
            {
                return false;
            }
            foreach (MacJsonValue element in member.AsArray())
            {
                if (!readOne(element, destination)) { return false; }
            }
            return true;
        }

        private static bool TryReadLabeledValue(MacJsonValue value, string valueKey, List<MacClipboardLabeledValue> list)
        {
            if (!TryReadString(value, "matchedString", out string matched)) { return false; }
            if (!TryReadString(value, valueKey, out string parsed)) { return false; }
            if (!TryReadNullableString(value, "label", out string? label)) { return false; }
            list.Add(new MacClipboardLabeledValue(matched, parsed, label));
            return true;
        }
    }
}
#endif
