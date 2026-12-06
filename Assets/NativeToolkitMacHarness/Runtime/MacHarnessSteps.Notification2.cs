#nullable enable

#if UNITY_STANDALONE_OSX && NTK_MAC_CABI_2_NOTIFICATION
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// Notification on native-toolkit 2.0.0 (artifact/macos/notification, C ABI design v3; item table v4): the expected
    /// `detail` of every item, compared in full. <c>$D</c> stands for a delivery date in quotes (UTC, whole seconds).
    /// </summary>
    internal static partial class MacHarnessSteps
    {
        private const string NtOk = "success=1 code=0]";
        private const string NtEmpty = "[scheduled success=1 code=0 ids={} titles={}]";

        private static readonly Dictionary<string, string> s_notificationExpected = new()
        {
            ["mn-1b"] = "[status-start success=1 json={\"status\":\"notDetermined\"}] [status-while-asking success=1 json={\"status\":\"denied\"}] [request " + NtOk + " [status-end success=1 json={\"status\":\"authorized\"}]",
            ["mn-2"] = "[status-start success=1 json={\"status\":\"notDetermined\"}] [request success=0 code=1003] [status-end success=1 json={\"status\":\"denied\"}]",
            ["mn-2b"] = "[request success=0 code=1003] prompt=absent",
            ["mn-3"] = "[has 1] [status success=1 json={\"status\":\"authorized\"}] [request " + NtOk + " prompt=absent",
            // D-8: without the permission nothing is added (1.x added it).
            ["mn-4"] = "[show success=0 code=1002]",
            ["mn-4b"] = "[schedule success=0 code=1002] [update success=0 code=1002] " + NtEmpty,
            ["mn-10"] = "[show " + NtOk + " [action id=mn10 action=com.apple.UNNotificationDefaultActionIdentifier userInfo=<null>]",
            ["mn-11"] = "[schedule " + NtOk + " [scheduled success=1 code=0 ids={mn11} titles={NTK MN-11}] [delivered success=1 code=0 ids={mn11} titles={NTK MN-11} keys={body,date,identifier,title} date=$D] [delivered success=1 code=0 ids={} titles={}]",
            ["mn-12"] = "[schedule success=0 code=1102]",
            ["mn-12b"] = "[show success=0 code=1102]",
            ["mn-12c"] = "[schedule " + NtOk + " [update " + NtOk + " " + NtEmpty + " [delivered success=1 code=0 ids={mn12c} titles={NTK MN-12c2}]",
            ["mn-13"] = "[schedule success=0 code=1102]",
            ["mn-13b"] = "[show success=0 code=1102]",
            ["mn-13c"] = "[update success=0 code=1102]",
            ["mn-14"] = "[schedule success=0 code=1102]",
            ["mn-14b"] = "[schedule success=0 code=1301]",
            ["mn-15"] = "[schedule success=0 code=1102] " + NtEmpty,
            ["mn-15b"] = "[schedule success=0 code=1102] " + NtEmpty,
            ["mn-16"] = "[schedule " + NtOk + " [update " + NtOk + " [scheduled success=1 code=0 ids={mn16} titles={B}]",
            ["mn-17"] = "[schedule " + NtOk + " [update " + NtOk + " [scheduled success=1 code=0 ids={mn17a,mn17b} titles={A,B}]",
            ["mn-17b"] = "[schedule " + NtOk + " [update " + NtOk + " [scheduled success=1 code=0 ids={mn17c,mn17x} titles={A,B}]",
            ["mn-17c"] = "[update1 " + NtOk + " [update2 success=0 code=1101] [scheduled success=1 code=0 ids={mn17d} titles={B}]",
            ["mn-18"] = "[schedule " + NtOk + " " + NtEmpty + " [schedule2 " + NtOk + " [cancel-empty called] [scheduled success=1 code=0 ids={mn18b} titles={NTK MN-18b}]",
            ["mn-19"] = "[show success=0 code=1301]",
            ["mn-19b"] = "[title129 success=0 code=1101] [id-slash success=0 code=1101] [body1025 success=0 code=1101]",
            ["mn-19c"] = "[show success=0 code=1101]",
            // D-2: each call reports (1.x lost call1).
            ["mn-20"] = "[call1 success=1] [call2 success=1]",
            ["mn-21"] = "[s1 " + NtOk + " [s2 " + NtOk + " [d1 " + NtOk + " [after cancel mn21a] [scheduled success=1 code=0 ids={mn21b} titles={NTK MN-21b}] [delivered success=1 code=0 ids={mn21c} titles={NTK MN-21c}] [after cancel-all] " + NtEmpty + " [delivered success=1 code=0 ids={mn21c} titles={NTK MN-21c}] [s3 " + NtOk + " [d2 " + NtOk + " [after remove-all] " + NtEmpty + " [delivered success=1 code=0 ids={} titles={}]",
            ["mn-30"] = "[category " + NtOk + " [show " + NtOk + " [action id=mn30 action=ACT userInfo=<null>]",
            ["mn-31"] = "[category " + NtOk + " [show " + NtOk + " [text id=mn30 action=Reply text=ntk42]",
            ["mn-32"] = "[remove-empty success=0 code=1103] [remove-65 success=0 code=1103]",
            ["mn-33"] = "[show-empty-category " + NtOk + " [show-category-65 success=0 code=1101]",
            ["mn-34"] = "[show " + NtOk + " [action id=mn34 action=com.apple.UNNotificationDefaultActionIdentifier userInfo={k=v}] [show-reserved success=0 code=1101]",
            // D-14: "/" reaches the public dictionary as 1.x's "\/".
            ["mn-34b"] = "[show " + NtOk + " [action id=mn34s action=com.apple.UNNotificationDefaultActionIdentifier userInfo={k=a\\/b,p\\/q=v}]",
            ["mn-34c"] = "[show success=0 code=1101]",
            ["mn-35-register"] = "[category " + NtOk,
            // The other categories stay (1.x replaced them all).
            ["mn-35-check"] = "[show-before " + NtOk + " act1-before=present [category " + NtOk + " [show-after " + NtOk + " act1-after=present",
            ["mn-36"] = "[category " + NtOk,
            ["mn-40"] = "[badge3 " + NtOk + " [badge0 " + NtOk,
            ["mn-41"] = "[badge-1 success=0 code=1204]",
            ["mn-42"] = "[show " + NtOk,
            // D-14: the response that launched the app reaches C#, once (1.x: 0).
            ["mn-50"] = "gen=2 source=file [action id=ntk-harness-cold action=com.apple.UNNotificationDefaultActionIdentifier userInfo=<null>] actions=1",
        };

        static partial void AddNotification2Steps(Dictionary<string, (Step Run, bool NeedsHelper)> steps)
        {
            steps["mn-13"] = (c => Nt(c, rec => OpRecord(rec, "schedule", cb => NtM.ScheduleNotification(Content("mn13", "NTK MN-13"), Interval(30, repeats: true), cb))), false);
            steps["mn-13b"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(Content("mn13b", "NTK MN-13b"), Interval(30, repeats: true), cb))), false);
            steps["mn-13c"] = (c => Nt(c, rec => OpRecord(rec, "update", cb => NtM.UpdateNotification("mn13c", Content("mn13c", "NTK MN-13c"), Interval(30, repeats: true), cb))), false);
            // Content and trigger both wrong: 1.x checked the content first (D-9).
            steps["mn-19c"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(Content("mn/19c", "NTK MN-19c"), Interval(0.5), cb))), false);
            steps["mn-34b"] = (c => Nt(c, Mn34b), true);
            steps["mn-34c"] = (c => Nt(c, rec => OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn34c", "NTK MN-34c", "\"userInfo\":{\"\":\"v\"}"), null, cb))), false);
            foreach (string id in steps.Keys.Where(k => k.StartsWith("mn-", StringComparison.Ordinal)).ToArray())
            {
                (Step run, bool helper) = steps[id];
                steps[id] = (c => ExpectedNotificationDetail(c, id, helper, run(c)), helper);
            }
        }

        private static IEnumerator Mn34b(List<string> rec)
        {
            yield return OpRecord(rec, "show", cb => NtM.ShowNotification(RawContent("mn34s", "NTK MN-34s", "\"userInfo\":{\"k\":\"a/b\",\"p/q\":\"v\"}"), null, cb));
            yield return BannerClickLive(rec, "NTK MN-34s");
        }

        /// <summary>As <see cref="ExpectedDetail"/>, with <c>$D</c> for a quoted delivery date.</summary>
        private static IEnumerator ExpectedNotificationDetail(MacHarnessStepContext c, string id, bool helper, IEnumerator step)
        {
            if (helper)
            {
                string? answer = null;
                yield return c.Ask(a => answer = a, "front");
                if (answer == null || !MacHarnessProtocol.IsSuccess(answer))
                {
                    c.Fail($"front {answer ?? "none"}");
                    yield break;
                }
            }
            yield return step;
            if (c.Outcome != MacHarnessResults.Pass || !s_notificationExpected.TryGetValue(id, out string? want)) yield break;
            string pattern = "^" + Regex.Escape(Comparable(want)).Replace(Regex.Escape("$D"), "\"\\d{4}-\\d\\d-\\d\\dT\\d\\d:\\d\\d:\\d\\dZ\"") + "$";
            if (!Regex.IsMatch(Comparable(c.Detail), pattern)) c.Fail($"got: {c.Detail} | expected: {want}");
        }
    }
}
#endif
