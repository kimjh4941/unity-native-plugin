#nullable enable

// The 1.x managers exist only for the macOS target.
#if UNITY_STANDALONE_OSX
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using JonghyunKim.NativeToolkit.Runtime.macOS.Notification;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The Notification item table of stage 3-R
    /// (artifact/macos/notification/designs/2026-12-02-macos-notification-vm-test-plan-v3.md). Same rules as the
    /// Dialog record steps. Content and triggers are raw JSON where the table needs inputs the builder cannot make.
    /// Every item first empties the scheduled and delivered lists and waits 1 s (table, R-9). Lists are recorded as
    /// counts, ids, titles and key names only.
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string NtSubtitle = "NtkMacTest";
        private const string NtBody = "b";

        static partial void AddNotificationRecordSteps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            steps["mn-1"] = (c => Nt(c, rec => Mn1(rec, allow: true, waitMs: 0)), true);
            steps["mn-1b"] = (c => Nt(c, rec => Mn1(rec, allow: true, waitMs: 3000)), true);
            steps["mn-2"] = (c => Nt(c, rec => Mn1(rec, allow: false, waitMs: 0)), true);
            steps["mn-2b"] = (c => Nt(c, Mn2b), true);
            steps["mn-3"] = (c => Nt(c, Mn3), true);
            steps["mn-4"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(Content("mn4", "NTK MN-4"), null, cb))), false);
            steps["mn-4b"] = (c => Nt(c, Mn4b), false);
            steps["mn-10"] = (c => Nt(c, Mn10), true);
            steps["mn-11"] = (c => Nt(c, Mn11), false);
            steps["mn-12"] = (c => Nt(c, rec => OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn12", "NTK MN-12"), Interval(0), cb))), false);
            steps["mn-12b"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(Content("mn12b", "NTK MN-12b"), Interval(0.5), cb))), false);
            steps["mn-12c"] = (c => Nt(c, Mn12c), false);
            steps["mn-14"] = (c => Nt(c, rec => OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn14", "NTK MN-14"), null!, cb))), false);
            steps["mn-14b"] = (c => Nt(c, rec => OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn14b", "NTK MN-14b"), "", cb))), false);
            steps["mn-15"] = (c => Nt(c, rec => ScheduleAndList(rec, "mn15", "{\"type\":\"calendar\",\"repeats\":false}")), false);
            steps["mn-15b"] = (c => Nt(c, rec => ScheduleAndList(rec, "mn15b", "{\"type\":\"calendar\",\"month\":13,\"repeats\":false}")), false);
            steps["mn-16"] = (c => Nt(c, Mn16), false);
            steps["mn-17"] = (c => Nt(c, rec => UpdateAndList(rec, "mn17a", "mn17a", "mn17b")), false);
            steps["mn-17b"] = (c => Nt(c, rec => UpdateAndList(rec, "mn17x", "", "mn17c")), false);
            steps["mn-17c"] = (c => Nt(c, Mn17c), false);
            steps["mn-18"] = (c => Nt(c, Mn18), false);
            steps["mn-19"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn19", ""), null, cb))), false);
            steps["mn-19b"] = (c => Nt(c, Mn19b), false);
            steps["mn-20"] = (c => Nt(c, Mn20), false);
            steps["mn-21"] = (c => Nt(c, Mn21), false);
            steps["mn-30"] = (c => Nt(c, rec => CategoryAction(rec, "ACT", null)), true);
            steps["mn-31"] = (c => Nt(c, rec => CategoryAction(rec, "Reply", "ntk42")), true);
            steps["mn-32"] = (c => Nt(c, Mn32), false);
            steps["mn-33"] = (c => Nt(c, Mn33), false);
            steps["mn-34"] = (c => Nt(c, Mn34), true);
            steps["mn-35-register"] = (c => Nt(c, rec => OpRecord(rec, "category", cb => NtM.RegisterCategory(CategoryJson("mncat1", "ACT1"), cb))), false);
            steps["mn-35-check"] = (c => Nt(c, Mn35Check), true);
            steps["mn-36"] = (c => Nt(c, rec => OpRecord(rec, "category", cb => NtM.RegisterCategory(
                MacNotificationJsonBuilder.BuildCategoryJson(new MacNotificationCategoryPayload
                {
                    id = "mncat36",
                    actions = new[] { new MacNotificationActionPayload { id = "A", title = "A", isTextInput = false, textInputPlaceholder = "p" } },
                }), cb))), false);
            steps["mn-40"] = (c => Nt(c, rec => Seq(
                OpRecord(rec, "badge3", cb => NtM.SetBadgeCount(3, cb)), OpRecord(rec, "badge0", cb => NtM.SetBadgeCount(0, cb)))), false);
            steps["mn-41"] = (c => Nt(c, rec => OpRecord(rec, "badge-1", cb => NtM.SetBadgeCount(-1, cb))), false);
            steps["mn-42"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn42", "NTK MN-42", "\"badge\":-1"), null, cb))), false);
            steps["mn-50"] = (c => Nt(c, Mn50), false);

            // native-toolkit 2.0.0 (artifact/macos/notification, C ABI design v3): the expected `detail` of every item.
            AddNotification2Steps(steps);
        }

        static partial void AddNotification2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps);

        private static MacNotificationManager NtM => MacNotificationManager.Instance;

        private static IEnumerator Nt(MacHarnessStepContext c, Func<List<string>, IEnumerator> body)
        {
            s_current = c;
            var rec = new List<string>();
            Action<MacNotificationActionResult> action = a =>
                rec.Add($"[action id={a.NotificationId} action={a.ActionId} userInfo={UserInfo(a.UserInfo)}]");
            Action<MacNotificationTextInputActionResult> text = a =>
                rec.Add($"[text id={a.NotificationId} action={a.ActionId} text={a.UserText}]");
            NtM.NotificationActionReceived += action;
            NtM.NotificationTextInputActionReceived += text;
            try
            {
                if (c.Generation == 1 || !c.Config.Steps.Any(s => s.Name == "mn-50"))
                {
                    NtM.CancelAllScheduledNotifications();
                    NtM.RemoveAllDeliveredNotifications();
                    yield return Wait(1f);
                }
                yield return body(rec);
                yield return Wait(CountWaitSeconds);
            }
            finally
            {
                NtM.NotificationActionReceived -= action;
                NtM.NotificationTextInputActionReceived -= text;
            }
            Record(c, rec);
        }

        private static string UserInfo(IReadOnlyDictionary<string, string>? info) =>
            info == null ? "<null>" : "{" + string.Join(",", info.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key}={p.Value}")) + "}";

        private static string Json(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        private static string Content(string id, string title) => RawContent(id, title);

        private static string RawContent(string id, string title, string? extra = null) =>
            $"{{\"id\":{Json(id)},\"title\":{Json(title)},\"subtitle\":{Json(NtSubtitle)},\"body\":{Json(NtBody)}" +
            (extra != null ? "," + extra : "") + "}";

        private static string Interval(double seconds, bool repeats = false) =>
            $"{{\"type\":\"timeInterval\",\"seconds\":{seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"repeats\":{(repeats ? "true" : "false")}}}";

        private static string CategoryJson(string id, string action, bool textInput = false) =>
            MacNotificationJsonBuilder.BuildCategoryJson(new MacNotificationCategoryPayload
            {
                id = id,
                actions = new[]
                {
                    new MacNotificationActionPayload { id = action, title = action, isForeground = true },
                    new MacNotificationActionPayload { id = "Reply", title = "Reply", isTextInput = true, textInputPlaceholder = "type" },
                },
            });

        /// <summary>An operation with a MacNotificationResult callback; waits up to 10 s for it.</summary>
        private static IEnumerator OpRecord(List<string> rec, string name, Action<Action<MacNotificationResult>> start)
        {
            string? got = null;
            try
            {
                start(r => got = $"[{name} success={(r.IsSuccess ? 1 : 0)} code={r.ErrorCode}]");
            }
            catch (Exception e)
            {
                rec.Add($"[{name} threw {e.GetType().Name}]");
                yield break;
            }
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? $"[{name} no-result]");
        }

        private static IEnumerator ListRecord(List<string> rec, bool delivered, bool keys = false)
        {
            string? got = null;
            Action<MacNotificationJsonResult> cb = r =>
            {
                string json = r.Json ?? "";
                var ids = Regex.Matches(json, "\"(?:id|identifier)\"\\s*:\\s*\"([^\"]*)\"").Cast<Match>().Select(m => m.Groups[1].Value).OrderBy(x => x, StringComparer.Ordinal);
                var titles = Regex.Matches(json, "\"title\"\\s*:\\s*\"([^\"]*)\"").Cast<Match>().Select(m => m.Groups[1].Value).OrderBy(x => x, StringComparer.Ordinal);
                string keyNames = keys
                    ? " keys={" + string.Join(",", Regex.Matches(json, "\"([A-Za-z_]+)\"\\s*:").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x, StringComparer.Ordinal)) + "}"
                      + $" date={Regex.Match(json, "\"(?:date|deliveredDate)\"\\s*:\\s*(\"[^\"]*\"|[0-9.]+)").Groups[1].Value}"
                    : "";
                got = $"[{(delivered ? "delivered" : "scheduled")} success={(r.IsSuccess ? 1 : 0)} code={r.ErrorCode} ids={{{string.Join(",", ids)}}} titles={{{string.Join(",", titles)}}}{keyNames}]";
            };
            if (delivered) NtM.GetDeliveredNotifications(cb);
            else NtM.GetScheduledNotifications(cb);
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? "[list no-result]");
        }

        private static IEnumerator Status(List<string> rec, string tag)
        {
            string? got = null;
            NtM.GetAuthorizationStatus(r => got = $"[status{tag} success={(r.IsSuccess ? 1 : 0)} json={r.Json ?? "<null>"}]");
            yield return MacHarnessStepContext.Until(() => got != null, 10f);
            rec.Add(got ?? $"[status{tag} no-result]");
        }

        private static IEnumerator Mn1(List<string> rec, bool allow, int waitMs)
        {
            yield return Status(rec, "-start");
            int number = s_current!.Link.Send("permission-answer", waitMs > 0
                ? new[] { allow ? "allow" : "deny", waitMs.ToString() }
                : new[] { allow ? "allow" : "deny" });
            string? request = null;
            NtM.RequestPermission(r => request = $"[request success={(r.IsSuccess ? 1 : 0)} code={r.ErrorCode}]");
            if (waitMs > 0)
            {
                yield return Wait(1.5f);
                yield return Status(rec, "-while-asking");
            }
            string? answer = null;
            yield return s_current.Link.Wait(number, MacHarnessProtocol.ScreenAnswerTimeoutSeconds, a => answer = a);
            if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) rec.Add($"helper permission-answer {answer ?? "none"}");
            yield return MacHarnessStepContext.Until(() => request != null, 10f);
            rec.Add(request ?? "[request no-result]");
            yield return Status(rec, "-end");
        }

        private static IEnumerator Mn2b(List<string> rec)
        {
            int number = s_current!.Link.Send("permission-absent", "3000");
            yield return OpRecord(rec, "request", cb => NtM.RequestPermission(cb));
            string? answer = null;
            yield return s_current.Link.Wait(number, MacHarnessProtocol.AnswerTimeoutSeconds, a => answer = a);
            rec.Add($"prompt={(answer == "ok" ? "absent" : answer ?? "none")}");
        }

        private static IEnumerator Mn3(List<string> rec)
        {
            bool? has = null;
            NtM.HasPermission(h => has = h);
            yield return MacHarnessStepContext.Until(() => has.HasValue, 10f);
            rec.Add($"[has {(has == true ? 1 : has == false ? 0 : -1)}]");
            yield return Status(rec, "");
            yield return Mn2b(rec);
        }

        private static IEnumerator Mn4b(List<string> rec)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn4b", "NTK MN-4b"), Interval(60), cb));
            yield return OpRecord(rec, "update", cb => NtM.UpdateNotification("mn4b", Content("mn4b", "NTK MN-4b2"), Interval(60), cb));
            yield return ListRecord(rec, delivered: false);
        }

        private static IEnumerator BannerClickLive(List<string> rec, string title) =>
            Helper(rec, "banner-click-live", B64(title), B64(NtSubtitle), B64(NtBody));

        private static IEnumerator Mn10(List<string> rec)
        {
            yield return OpRecord(rec, "show", cb => NtM.ShowNotification(Content("mn10", "NTK MN-10"), null, cb));
            yield return BannerClickLive(rec, "NTK MN-10");
        }

        private static IEnumerator Mn11(List<string> rec)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn11", "NTK MN-11"), Interval(5), cb));
            yield return ListRecord(rec, delivered: false);
            yield return Wait(8f);
            yield return ListRecord(rec, delivered: true, keys: true);
            NtM.RemoveDeliveredNotification("mn11");
            yield return Wait(1f);
            yield return ListRecord(rec, delivered: true);
        }

        private static IEnumerator Mn12c(List<string> rec)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn12c", "NTK MN-12c"), Interval(60), cb));
            yield return OpRecord(rec, "update", cb => NtM.UpdateNotification("mn12c", Content("mn12c", "NTK MN-12c2"), Interval(0.5), cb));
            yield return Wait(2f);
            yield return ListRecord(rec, delivered: false);
            yield return ListRecord(rec, delivered: true);
        }

        private static IEnumerator ScheduleAndList(List<string> rec, string id, string trigger)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content(id, $"NTK {id}"), trigger, cb));
            yield return ListRecord(rec, delivered: false);
        }

        private static IEnumerator Mn16(List<string> rec)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn16", "A"), Interval(60), cb));
            yield return OpRecord(rec, "update", cb => NtM.UpdateNotification("mn16", Content("mn16", "B"), Interval(60), cb));
            yield return ListRecord(rec, delivered: false);
        }

        /// <summary>Schedules `scheduled`, updates `identifier` with content id `contentId`, lists.</summary>
        private static IEnumerator UpdateAndList(List<string> rec, string scheduled, string identifier, string contentId)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content(scheduled, "A"), Interval(60), cb));
            yield return OpRecord(rec, "update", cb => NtM.UpdateNotification(identifier, Content(contentId, "B"), Interval(60), cb));
            yield return ListRecord(rec, delivered: false);
        }

        private static IEnumerator Mn17c(List<string> rec)
        {
            yield return OpRecord(rec, "update1", cb => NtM.UpdateNotification("a/b", Content("mn17d", "B"), Interval(60), cb));
            yield return OpRecord(rec, "update2", cb => NtM.UpdateNotification("mn17e", Content("a/b", "B"), Interval(60), cb));
            yield return ListRecord(rec, delivered: false);
        }

        private static IEnumerator Mn18(List<string> rec)
        {
            yield return OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn18", "NTK MN-18"), Interval(60), cb));
            NtM.CancelScheduledNotification("mn18");
            yield return Wait(1f);
            yield return ListRecord(rec, delivered: false);
            yield return OpRecord(rec, "schedule2", cb => NtM.ScheduleNotification(Content("mn18b", "NTK MN-18b"), Interval(60), cb));
            try
            {
                NtM.CancelScheduledNotification("");
                rec.Add("[cancel-empty called]");
            }
            catch (Exception e)
            {
                rec.Add($"[cancel-empty threw {e.GetType().Name}]");
            }
            yield return Wait(1f);
            yield return ListRecord(rec, delivered: false);
        }

        private static IEnumerator Mn19b(List<string> rec)
        {
            yield return OpRecord(rec, "title129", cb => NtM.ShowNotification(RawContent("mn19b1", new string('t', 129)), null, cb));
            yield return OpRecord(rec, "id-slash", cb => NtM.ShowNotification(RawContent("a/b", "NTK MN-19b"), null, cb));
            yield return OpRecord(rec, "body1025", cb => NtM.ShowNotification(
                $"{{\"id\":\"mn19b3\",\"title\":\"NTK MN-19b\",\"body\":{Json(new string('b', 1025))}}}", null, cb));
        }

        private static IEnumerator Mn20(List<string> rec)
        {
            string? a = null, b = null;
            NtM.ShowNotification(Content("mn20a", "NTK MN-20a"), null, r => a = $"[call1 success={(r.IsSuccess ? 1 : 0)}]");
            NtM.ShowNotification(Content("mn20b", "NTK MN-20b"), null, r => b = $"[call2 success={(r.IsSuccess ? 1 : 0)}]");
            yield return Wait(3f);
            rec.Add(a ?? "[call1 none]");
            rec.Add(b ?? "[call2 none]");
        }

        private static IEnumerator Mn21(List<string> rec)
        {
            yield return OpRecord(rec, "s1", cb => NtM.ScheduleNotification(Content("mn21a", "NTK MN-21a"), Interval(60), cb));
            yield return OpRecord(rec, "s2", cb => NtM.ScheduleNotification(Content("mn21b", "NTK MN-21b"), Interval(60), cb));
            yield return OpRecord(rec, "d1", cb => NtM.ShowNotification(Content("mn21c", "NTK MN-21c"), null, cb));
            yield return Wait(2f);
            NtM.CancelNotification("mn21a");
            yield return Wait(1f);
            rec.Add("[after cancel mn21a]");
            yield return ListRecord(rec, delivered: false);
            yield return ListRecord(rec, delivered: true);
            NtM.CancelAllNotifications();
            yield return Wait(1f);
            rec.Add("[after cancel-all]");
            yield return ListRecord(rec, delivered: false);
            yield return ListRecord(rec, delivered: true);
            yield return OpRecord(rec, "s3", cb => NtM.ScheduleNotification(Content("mn21d", "NTK MN-21d"), Interval(60), cb));
            yield return OpRecord(rec, "d2", cb => NtM.ShowNotification(Content("mn21e", "NTK MN-21e"), null, cb));
            yield return Wait(2f);
            NtM.RemoveAllDeliveredNotifications();
            NtM.CancelAllScheduledNotifications();
            yield return Wait(1f);
            rec.Add("[after remove-all]");
            yield return ListRecord(rec, delivered: false);
            yield return ListRecord(rec, delivered: true);
        }

        private static IEnumerator CategoryAction(List<string> rec, string action, string? reply)
        {
            yield return OpRecord(rec, "category", cb => NtM.RegisterCategory(CategoryJson("mncat", "ACT"), cb));
            yield return OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn30", "NTK MN-30", "\"categoryIdentifier\":\"mncat\""), null, cb));
            if (reply == null) yield return Helper(rec, "banner-action", B64("NTK MN-30"), B64(NtSubtitle), B64(NtBody), B64(action));
            else yield return Helper(rec, "banner-reply", B64("NTK MN-30"), B64(NtSubtitle), B64(NtBody), B64(reply));
        }

        private static IEnumerator Mn32(List<string> rec)
        {
            yield return OpRecord(rec, "remove-empty", cb => NtM.RemoveCategory("", cb));
            yield return OpRecord(rec, "remove-65", cb => NtM.RemoveCategory(new string('c', 65), cb));
        }

        private static IEnumerator Mn33(List<string> rec)
        {
            yield return OpRecord(rec, "show-empty-category", cb => NtM.ShowNotification(RawContent("mn33a", "NTK MN-33a", "\"categoryIdentifier\":\"\""), null, cb));
            yield return OpRecord(rec, "show-category-65", cb => NtM.ShowNotification(RawContent("mn33b", "NTK MN-33b", $"\"categoryIdentifier\":{Json(new string('c', 65))}"), null, cb));
        }

        private static IEnumerator Mn34(List<string> rec)
        {
            yield return OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn34", "NTK MN-34", "\"userInfo\":{\"k\":\"v\"}"), null, cb));
            yield return BannerClickLive(rec, "NTK MN-34");
            yield return OpRecord(rec, "show-reserved", cb => NtM.ShowNotification(
                RawContent("mn34b", "NTK MN-34b", "\"userInfo\":{\"com.jonghyunkim.nativetoolkit\":\"x\"}"), null, cb));
        }

        private static IEnumerator Mn35Check(List<string> rec)
        {
            // Generation 2 of the same .app (a later pass): first without registering (the control), then after mncat2.
            yield return OpRecord(rec, "show-before", cb => NtM.ShowNotification(RawContent("mn35a", "NTK MN-35a", "\"categoryIdentifier\":\"mncat1\""), null, cb));
            yield return ActionPresence(rec, "NTK MN-35a", "ACT1", "before");
            // The first banner stays in Notification Center; clear it so the second banner is the only one
            // (the first record runs: the helper timed out on the second banner).
            NtM.RemoveAllDeliveredNotifications();
            yield return Wait(2f);
            yield return OpRecord(rec, "category", cb => NtM.RegisterCategory(CategoryJson("mncat2", "ACT2"), cb));
            yield return OpRecord(rec, "show-after", cb => NtM.ShowNotification(RawContent("mn35b", "NTK MN-35b", "\"categoryIdentifier\":\"mncat1\""), null, cb));
            yield return ActionPresence(rec, "NTK MN-35b", "ACT1", "after");
        }

        private static IEnumerator ActionPresence(List<string> rec, string title, string action, string tag)
        {
            string? answer = null;
            yield return s_current!.Ask(a => answer = a, "banner-action-absent", B64(title), B64(NtSubtitle), B64(NtBody), B64(action));
            // `ok no-options`: the banner showed no Options at all (no category), which counts as absent.
            rec.Add($"act1-{tag}={(answer == "ok absent" ? "absent" : answer == "ok present" ? "present" : answer == "ok no-options" ? "absent(no-options)" : answer ?? "none")}");
            if (answer == null || !MacHarnessProtocol.IsSuccess(answer)) rec.Add($"helper banner-action-absent {answer ?? "none"}");
        }

        /// <summary>MN-50: generation 2 after the cold-start click; waits for the launching click to reach C#.</summary>
        private static IEnumerator Mn50(List<string> rec)
        {
            rec.Add($"gen={s_current!.Generation} source={s_current.Source}");
            yield return Wait(5f);
            rec.Add($"actions={rec.Count(r => r.StartsWith("[action", StringComparison.Ordinal))}");
        }
    }
}
#endif
