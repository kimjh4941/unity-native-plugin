// macOS C ABI 1a-9: the scene script of the Unity check (unity-native-plugin side). Runs one step,
// chosen by the command-line argument -ntkStep <M-n>, starting 3 seconds after launch. Without the
// argument (a launch by a notification click) it runs the M-7 receiver. Every line goes through
// NtkProbeMac.Log (the file in persistentDataPath is the record). The step machine reads the logged
// lines in Sink (main), so the completions it waits for are the same lines that are recorded.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static NtkProbeMac;

public sealed class Ntk1a9Probe : MonoBehaviour
{
    readonly List<string> screen = new List<string>();
    readonly Queue<string> seen = new Queue<string>();
    string step = "";
    string instruction = "";
    float startAt;
    bool started, firstUpdate, firstFocus = true, quitting;
    Transform spinner;
    IntPtr listener = IntPtr.Zero;
    Thread ticker;
    volatile bool tickerOn;

    void Awake()
    {
        RememberMainThread();
        LogFile = Path.Combine(Application.persistentDataPath, "ntk-1a9.log");
        Sink = line =>
        {
            screen.Add(line.Replace("[NTK-1A9] ", ""));
            if (screen.Count > 34) screen.RemoveAt(0);
            seen.Enqueue(line);
        };
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-ntkStep");
        step = i >= 0 && i + 1 < args.Length ? args[i + 1] : "M-7-receiver";
        Log($"launch step={step} runInBackground={Application.runInBackground} isFocused={Application.isFocused} unity={Application.unityVersion} backend={ScriptingBackend()}");
        LogThread("awake");
        if (step == "M-7-receiver") Application.runInBackground = true;   // (5): keep Update running while behind
    }

    static string ScriptingBackend()
    {
#if ENABLE_IL2CPP
        return "il2cpp";
#else
        return "mono";
#endif
    }

    void Start()
    {
        LogThread("start");
        StartCoroutine(CoroutineProbe());
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position = new Vector3(0, 0, 5);
        spinner = cube.transform;
        startAt = Time.realtimeSinceStartup;
        if (step == "M-7-receiver") StartCoroutine(M7Receiver());   // registers in Start, as the hand-off asks
    }

    IEnumerator CoroutineProbe()
    {
        yield return null;
        LogThread("coroutine");
    }

    void OnApplicationFocus(bool focus)
    {
        Log($"focus={focus} isFocused={Application.isFocused}");
        if (firstFocus) { firstFocus = false; LogThread("focus"); }
    }

    void Update()
    {
        Pump();
        if (!firstUpdate) { firstUpdate = true; LogThread("update"); }
        if (spinner != null) spinner.Rotate(0, 90 * Time.deltaTime, 45 * Time.deltaTime);
        if (!started && step != "M-7-receiver" && Time.realtimeSinceStartup - startAt >= 3f)
        {
            started = true;
            StartCoroutine(RunStep());
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 900, 24), $"1a-9 step {step}  frame {Time.frameCount}  {instruction}");
        if (step == "M-1" && GUI.Button(new Rect(10, 40, 220, 30), "M-3 click")) LogThread("ongui-click");
        if (step == "M-10" && clickShare && GUI.Button(new Rect(10, 40, 220, 30), "M-10 share"))
        {
            clickShare = false;
            Call(102, () => ntk_share_show_async(Utf8("M-10 click"), 5000, ShareDone, new IntPtr(102), Release));
        }
        GUI.Label(new Rect(10, 80, 1400, 900), string.Join("\n", screen));
    }

    bool clickShare;

    // ---- helpers ----

    static int Call(long tag, Func<int> call)
    {
        var t = new IntPtr(tag);
        BeginCall(t);
        int r = call();
        MarkReturned(t);
        Log($"call tag={tag} returned={r}");
        return r;
    }

    void Describe(string label)
    {
        Log($"describe {label}: {Take(ntk_probe_describe())}");
    }

    void DescribeNotification(string label)
    {
        Log($"notification-describe {label}: {Take(ntk_probe_notification_describe())}");
    }

    string lastMatch = "";

    /// Waits on main until a logged line contains every part, or the timeout. Lines seen while waiting are consumed.
    IEnumerator WaitLine(float timeout, Action<bool> done, params string[] parts)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (Time.realtimeSinceStartup < end)
        {
            while (seen.Count > 0)
            {
                string line = seen.Dequeue();
                bool all = true;
                foreach (string p in parts) if (!line.Contains(p)) { all = false; break; }
                if (all) { lastMatch = line; done(true); yield break; }
            }
            yield return null;
        }
        Log($"timeout waiting for {string.Join(" ", parts)}");
        done(false);
    }

    void StartTicker()
    {
        tickerOn = true;
        ticker = new Thread(() => { while (tickerOn) { Log("tick"); Thread.Sleep(500); } }) { IsBackground = true };
        ticker.Start();
    }

    void StopTicker() { tickerOn = false; }

    void FocusState(string label) =>
        Log($"state {label} runInBackground={Application.runInBackground} isFocused={Application.isFocused}");

    IEnumerator QuitSoon(float seconds = 2f)
    {
        instruction = "done";
        Log("step done");
        yield return new WaitForSecondsRealtime(seconds);
        quitting = true;
        Application.Quit();
    }

    // ---- steps ----

    IEnumerator RunStep()
    {
        Log($"step begin {step}");
        switch (step)
        {
            case "M-1": case "M-11": yield return M1(step == "M-1"); break;
            case "M-4": yield return M4(); break;
            case "M-5": yield return M5(); break;
            case "M-7": yield return M7Schedule(); break;
            case "M-8": yield return M8(); break;
            case "M-9": yield return M9(); break;
            case "M-10": yield return M10(); break;
            default: Log($"unknown step {step}"); break;
        }
        if (!quitting) yield return QuitSoon();
    }

    IEnumerator M1(bool withM3)
    {
        Log($"version={ntk_version()}");
        Describe("M-1");
        bool ok = false;
        Call(11, () => ntk_probe_echo_async(11, 0, Echo, new IntPtr(11), Release));
        yield return WaitLine(10, r => ok = r, "release tag=11");
        if (!withM3) yield break;

        // M-3: from a worker thread (no Unity API there but Log).
        Task.Run(() =>
        {
            try
            {
                LogThread("task-run");
                Call(31, () => ntk_probe_echo_async(31, 0, Echo, new IntPtr(31), Release));
            }
            catch (Exception e) { LogException(e); }
        });
        yield return WaitLine(10, r => ok = r, "release tag=31");
        instruction = "press the 'M-3 click' button once";
        yield return WaitLine(120, r => ok = r, "thread from=ongui-click");
    }

    IEnumerator M4()
    {
        Log($"version={ntk_version()}");
        Describe("M-4");
        yield break;
    }

    IEnumerator M5()
    {
        int r = ntk_probe_notification_add_listener(NotificationEvent, new IntPtr(51), Release, out listener);
        Log($"add_listener tag=51 returned={r}");
        DescribeNotification("M-5");
        Describe("M-5");
        yield return new WaitForSecondsRealtime(2);
        if (r == 0)
        {
            ntk_probe_notification_listener_remove(listener);
            listener = IntPtr.Zero;
            bool ok = false;
            yield return WaitLine(10, x => ok = x, "release tag=51");
        }
    }

    // M-7 (1)-(2): permission, then schedule the cold-start notification; the user quits the app.
    IEnumerator M7Schedule()
    {
        bool ok = false;
        string status = "";
        Call(70, () => ntk_probe_notification_get_authorization_status(NotificationDone, new IntPtr(70), Release));
        yield return WaitLine(10, x => ok = x, "notification-done tag=70");
        status = Field(lastMatch, "granted-or-status");
        if (status == "0")
        {
            instruction = "allow notifications in the prompt";
            Call(71, () => ntk_probe_notification_request_permission(NotificationDone, new IntPtr(71), Release));
            yield return WaitLine(60, x => ok = x, "notification-done tag=71");
            if (!ok) { Log("blocked permission: no answer"); yield break; }
            Call(77, () => ntk_probe_notification_get_authorization_status(NotificationDone, new IntPtr(77), Release));
            yield return WaitLine(10, x => ok = x, "notification-done tag=77");
            status = Field(lastMatch, "granted-or-status");
        }
        if (status != "2") { Log($"blocked permission: status={status}"); yield break; }
        Call(72, () => ntk_probe_notification_schedule_marked(20, Utf8("m7-cold"), Utf8("M-7 cold"), NotificationDone, new IntPtr(72), Release));
        yield return WaitLine(10, x => ok = x, "notification-done tag=72");
        if (!ok) { Log("blocked schedule: no completion"); yield break; }
        yield return WaitLine(10, x => ok = x, "release tag=72");
        DescribeNotification("M-7 scheduled");
        instruction = "QUIT NOW (Cmd-Q), then click the banner";
        Log("ready to quit");
        quitting = true;   // the user quits
        yield return new WaitForSecondsRealtime(3600);
    }

    static string Field(string line, string name)
    {
        int at = line.IndexOf(" " + name + "=", StringComparison.Ordinal);
        if (at < 0) return "";
        int start = at + name.Length + 2;
        int end = line.IndexOf(' ', start);
        return end < 0 ? line.Substring(start) : line.Substring(start, end - start);
    }

    // M-7 (5), (7), (8): the process the banner click launched.
    IEnumerator M7Receiver()
    {
        Describe("M-7 receiver at start");
        int r = ntk_probe_notification_add_listener(NotificationEvent, new IntPtr(74), Release, out listener);
        Log($"add_listener tag=74 returned={r}");
        bool ok = false;
        yield return WaitLine(10, x => ok = x, "event kind=", "listener-tag=74");
        IntPtr id, action;
        int g = ntk_probe_notification_get_launch_response(out id, out action);
        Log($"launch-response returned={g} id={Take(id) ?? "null"} action={Take(action) ?? "null"}");
        DescribeNotification("M-7 cold");
        Describe("M-7 cold");

        // (7) warm
        Call(73, () => ntk_probe_notification_schedule_marked(20, Utf8("m7-warm"), Utf8("M-7 warm"), NotificationDone, new IntPtr(73), Release));
        instruction = "bring another app to the front, then click the 'M-7 warm' banner";
        yield return WaitLine(140, x => ok = x, "event kind=", "id=m7-warm");
        if (!ok) { Log("m7-warm not verifiable"); yield return QuitSoon(); yield break; }

        // (8) held while no listener
        ntk_probe_notification_listener_remove(listener);
        listener = IntPtr.Zero;
        yield return WaitLine(10, x => ok = x, "release tag=74");
        Log("removed listener 74");
        Call(75, () => ntk_probe_notification_schedule_marked(20, Utf8("m7-held"), Utf8("M-7 held"), NotificationDone, new IntPtr(75), Release));
        instruction = "click the 'M-7 held' banner";
        float end = Time.realtimeSinceStartup + 140;
        bool found = false;
        while (!found && Time.realtimeSinceStartup < end)
        {
            yield return new WaitForSecondsRealtime(1);
            string d = Take(ntk_probe_notification_describe()) ?? "";
            if (d.Contains("didReceive id=m7-held")) { found = true; Log("found didReceive id=m7-held in the record"); }
        }
        if (!found) { Log("m7-held not verifiable"); yield return QuitSoon(); yield break; }
        yield return new WaitForSecondsRealtime(2);
        r = ntk_probe_notification_add_listener(NotificationEvent, new IntPtr(76), Release, out listener);
        Log($"add_listener tag=76 returned={r}");
        yield return WaitLine(10, x => ok = x, "event kind=", "id=m7-held");
        DescribeNotification("M-7 end");
        ntk_probe_notification_listener_remove(listener);
        listener = IntPtr.Zero;
        yield return WaitLine(10, x => ok = x, "release tag=76");
        yield return QuitSoon();
    }

    IEnumerator M8()
    {
        bool ok = false;
        StartTicker();
        // (1)-(3) A'
        FocusState("A' before");
        ulong rid = 0;
        Call(81, () => ntk_dialog_show_alert_async(Utf8("M-8"), Utf8("Wait"), Utf8("Yes"), Utf8("No"), 8000, DialogDone, new IntPtr(81), Release, out rid));
        Call(82, () => ntk_probe_echo_async(82, 2000, Echo, new IntPtr(82), Release));
        Call(83, () => ntk_probe_echo_async(83, 4000, Echo, new IntPtr(83), Release));
        yield return WaitLine(30, x => ok = x, "release tag=81");
        FocusState("A' after");
        yield return new WaitForSecondsRealtime(2);

        // (4) A
        FocusState("A before");
        Call(84, () => ntk_probe_dialog_show_alert_gcd_async(Utf8("M-8 A"), Utf8("Wait"), Utf8("Yes"), Utf8("No"), 8000, DialogDone, new IntPtr(84), Release, out rid));
        Call(85, () => ntk_probe_echo_async(85, 2000, Echo, new IntPtr(85), Release));
        Call(86, () => ntk_probe_echo_async(86, 4000, Echo, new IntPtr(86), Release));
        yield return WaitLine(30, x => ok = x, "release tag=84");
        yield return WaitLine(10, x => ok = x, "release tag=86");
        FocusState("A after");
        yield return new WaitForSecondsRealtime(2);

        // (5) A' with runInBackground = true
        Application.runInBackground = true;
        FocusState("A' rib before");
        Call(87, () => ntk_dialog_show_alert_async(Utf8("M-8 rib"), Utf8("Wait"), Utf8("Yes"), Utf8("No"), 8000, DialogDone, new IntPtr(87), Release, out rid));
        Call(88, () => ntk_probe_echo_async(88, 2000, Echo, new IntPtr(88), Release));
        Call(89, () => ntk_probe_echo_async(89, 4000, Echo, new IntPtr(89), Release));
        yield return WaitLine(30, x => ok = x, "release tag=87");
        FocusState("A' rib after");
        Application.runInBackground = false;
        yield return new WaitForSecondsRealtime(2);

        // (6) no auto close; the user presses No
        instruction = "press 'No' in the alert (after about 5 seconds)";
        Call(80, () => ntk_dialog_show_alert_async(Utf8("M-8 press No"), Utf8("Press No"), Utf8("Yes"), Utf8("No"), 0, DialogDone, new IntPtr(80), Release, out rid));
        yield return WaitLine(180, x => ok = x, "release tag=80");
        StopTicker();
        DescribeNotification("M-8 end");
    }

    IEnumerator M9()
    {
        bool ok = false;
        foreach (var (mode, dialogTag, shareTag) in new[] { (FullScreenMode.FullScreenWindow, 91, 92), (FullScreenMode.MaximizedWindow, 93, 94) })
        {
            Screen.fullScreenMode = mode;
            yield return new WaitForSecondsRealtime(3);
            Log($"fullscreen mode={Screen.fullScreenMode}");
            Describe($"M-9 {mode} before");
            ulong rid = 0;
            Call(dialogTag, () => ntk_dialog_show_alert_async(Utf8("M-9"), Utf8($"{mode}"), Utf8("Yes"), Utf8("No"), 5000, DialogDone, new IntPtr(dialogTag), Release, out rid));
            yield return new WaitForSecondsRealtime(2);
            Describe($"M-9 {mode} dialog open");
            yield return WaitLine(20, x => ok = x, $"release tag={dialogTag}");
            yield return new WaitForSecondsRealtime(2);
            Call(shareTag, () => ntk_share_show_async(Utf8("M-9 text"), 5000, ShareDone, new IntPtr(shareTag), Release));
            yield return new WaitForSecondsRealtime(2);
            Describe($"M-9 {mode} share open");
            yield return WaitLine(20, x => ok = x, $"release tag={shareTag}");
            DescribeNotification($"M-9 {mode}");
            yield return new WaitForSecondsRealtime(2);
        }
        Screen.fullScreenMode = FullScreenMode.Windowed;
    }

    IEnumerator M10()
    {
        bool ok = false;
        FocusState("M-10 (1)");
        Call(101, () => ntk_share_show_async(Utf8("M-10 update"), 5000, ShareDone, new IntPtr(101), Release));
        yield return WaitLine(20, x => ok = x, "release tag=101");
        clickShare = true;
        instruction = "press the 'M-10 share' button once";
        yield return WaitLine(180, x => ok = x, "release tag=102");
        Application.runInBackground = true;
        instruction = "bring another app to the front now";
        float end = Time.realtimeSinceStartup + 120;
        while (Application.isFocused && Time.realtimeSinceStartup < end) yield return null;
        Log($"behind={!Application.isFocused}");
        yield return new WaitForSecondsRealtime(5);
        FocusState("M-10 (3) call");
        Call(103, () => ntk_share_show_async(Utf8("M-10 behind"), 5000, ShareDone, new IntPtr(103), Release));
        yield return WaitLine(20, x => ok = x, "release tag=103");
        DescribeNotification("M-10 end");
    }

    void OnApplicationQuit()
    {
        StopTicker();
        Log("quit");
    }
}
#endif
