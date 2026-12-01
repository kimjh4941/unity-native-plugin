// macOS C ABI 2c, stage 1 spike: calls the real 2.0.0 C ABI (dist/1.15.0/mac) from a Unity export.
// -ntkStep basic | cold ; no argument = the process a notification click launched (receiver).
// Lines go to persistentDataPath/ntk-s1.log (the record) and the screen.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using AOT;
using UnityEngine;

public sealed class S1Probe : MonoBehaviour
{
    const string Lib = "__Internal";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void ReleaseFn(IntPtr ud);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void StatusFn(IntPtr ud, int error, uint systemCode, uint status);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void BoolFn(IntPtr ud, int error, uint systemCode, int value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void DoneFn(IntPtr ud, int error, uint systemCode);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void LaunchFn(IntPtr ud, int error, uint systemCode, IntPtr interaction);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void InteractionFn(IntPtr ud, IntPtr interaction);

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    struct Trigger
    {
        public uint structSize, reserved0, kind;
        public byte repeats, r1a, r1b, r1c;
        public double seconds;
        public uint calendarFields;
        public int year, month, day, hour, minute, second, weekday;
    }

    [DllImport(Lib)] static extern uint ntk_version();
    [DllImport(Lib)] static extern int ntk_notification_install();
    [DllImport(Lib)] static extern int ntk_notification_get_authorization_status_async(StatusFn cb, IntPtr ud, ReleaseFn release);
    [DllImport(Lib)] static extern int ntk_notification_request_permission_async(uint options, BoolFn cb, IntPtr ud, ReleaseFn release);
    [DllImport(Lib)] static extern int ntk_notification_content_create(byte[] id, byte[] title, out IntPtr content);
    [DllImport(Lib)] static extern void ntk_notification_content_free(IntPtr content);
    [DllImport(Lib)] static extern int ntk_notification_schedule_async(IntPtr content, ref Trigger trigger, DoneFn cb, IntPtr ud, ReleaseFn release);
    [DllImport(Lib)] static extern int ntk_notification_get_launch_response_async(LaunchFn cb, IntPtr ud, ReleaseFn release);
    [DllImport(Lib)] static extern int ntk_notification_add_interaction_listener(InteractionFn cb, IntPtr ud, ReleaseFn release, out IntPtr listener);
    [DllImport(Lib)] static extern void ntk_notification_listener_remove(IntPtr listener);
    [DllImport(Lib)] static extern IntPtr ntk_notification_interaction_notification_id(IntPtr i, out UIntPtr size);
    [DllImport(Lib)] static extern IntPtr ntk_notification_interaction_action_id(IntPtr i, out UIntPtr size);
    [DllImport(Lib)] static extern int ntk_notification_interaction_is_launch(IntPtr i);
    [DllImport(Lib)] static extern void ntk_notification_interaction_free(IntPtr i);

    static readonly ReleaseFn Release = OnRelease;
    static readonly StatusFn Status = OnStatus;
    static readonly BoolFn Bool = OnBool;
    static readonly DoneFn Done = OnDone;
    static readonly LaunchFn Launch = OnLaunch;
    static readonly InteractionFn Interaction = OnInteraction;

    static readonly Stopwatch clock = Stopwatch.StartNew();
    static readonly object fileLock = new object();
    static string logFile;
    static int mainThread;
    static readonly Queue<string> lines = new Queue<string>();
    static readonly List<string> screen = new List<string>();
    static readonly int[] returned = new int[256];

    static void Log(string text)
    {
        string line = $"[NTK-S1] {text} ms={clock.ElapsedMilliseconds} main={(Thread.CurrentThread.ManagedThreadId == mainThread ? 1 : 0)}";
        lock (fileLock) { try { File.AppendAllText(logFile, line + "\n"); } catch { } lines.Enqueue(line); }
    }

    static string Read(IntPtr p, UIntPtr size) => p == IntPtr.Zero ? "null" : Marshal.PtrToStringUTF8(p, (int)size.ToUInt64());
    static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s + "\0");
    static string After(IntPtr ud) => $"after-return={Volatile.Read(ref returned[(int)(ud.ToInt64() & 0xFF)])}";
    static int Call(int tag, Func<int> f) { Volatile.Write(ref returned[tag], 0); int r = f(); Volatile.Write(ref returned[tag], 1); Log($"call tag={tag} returned={r}"); return r; }

    [MonoPInvokeCallback(typeof(ReleaseFn))] static void OnRelease(IntPtr ud) { try { Log($"release tag={ud.ToInt64()} {After(ud)}"); } catch { } }
    [MonoPInvokeCallback(typeof(StatusFn))] static void OnStatus(IntPtr ud, int e, uint sc, uint st) { try { Log($"status tag={ud.ToInt64()} error={e} status={st} {After(ud)}"); } catch { } }
    [MonoPInvokeCallback(typeof(BoolFn))] static void OnBool(IntPtr ud, int e, uint sc, int v) { try { Log($"bool tag={ud.ToInt64()} error={e} value={v} {After(ud)}"); } catch { } }
    [MonoPInvokeCallback(typeof(DoneFn))] static void OnDone(IntPtr ud, int e, uint sc) { try { Log($"done tag={ud.ToInt64()} error={e} {After(ud)}"); } catch { } }
    [MonoPInvokeCallback(typeof(LaunchFn))]
    static void OnLaunch(IntPtr ud, int e, uint sc, IntPtr i)
    {
        try { Log($"launch-response tag={ud.ToInt64()} error={e} {Describe(i)} {After(ud)}"); }
        catch { }
        finally { if (i != IntPtr.Zero) ntk_notification_interaction_free(i); }
    }
    [MonoPInvokeCallback(typeof(InteractionFn))]
    static void OnInteraction(IntPtr ud, IntPtr i)
    {
        try { Log($"interaction listener={ud.ToInt64()} {Describe(i)}"); }
        catch { }
        finally { if (i != IntPtr.Zero) ntk_notification_interaction_free(i); }
    }
    static string Describe(IntPtr i)
    {
        if (i == IntPtr.Zero) return "interaction=null";
        string id = Read(ntk_notification_interaction_notification_id(i, out UIntPtr a), a);
        string action = Read(ntk_notification_interaction_action_id(i, out UIntPtr b), b);
        return $"id={id} action={action} is-launch={ntk_notification_interaction_is_launch(i)}";
    }

    string step;
    IntPtr listener;
    string instruction = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("S1Probe").AddComponent<S1Probe>();

    void Awake()
    {
        mainThread = Thread.CurrentThread.ManagedThreadId;
        logFile = Path.Combine(Application.persistentDataPath, "ntk-s1.log");
        string[] args = Environment.GetCommandLineArgs();
        int k = Array.IndexOf(args, "-ntkStep");
        step = k >= 0 && k + 1 < args.Length ? args[k + 1] : "receiver";
        Application.runInBackground = true;
        Log($"launch step={step} unity={Application.unityVersion} backend={(IntPtr.Size == 8 ? "64" : "32")} bundle={Application.identifier}");
        if (step == "receiver")
        {
            int r = ntk_notification_add_interaction_listener(Interaction, new IntPtr(74), Release, out listener);
            Log($"add_interaction_listener tag=74 returned={r} (Awake)");
        }
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(3);
        Log($"step begin {step}");
        Log($"version=0x{ntk_version():X6}");
        if (step == "basic") yield return Basic();
        else if (step == "cold") yield return Cold();
        else yield return Receiver();
        Log("step done");
        yield return new WaitForSecondsRealtime(2);
        if (step != "cold") Application.Quit();
    }

    IEnumerator Basic()
    {
        Log($"install again returned={ntk_notification_install()}");
        Call(11, () => ntk_notification_get_authorization_status_async(Status, new IntPtr(11), Release));
        yield return new WaitForSecondsRealtime(1);
        int r = Call(12, () => ntk_notification_add_interaction_listener(Interaction, new IntPtr(12), Release, out listener));
        if (r == 0) { ntk_notification_listener_remove(listener); listener = IntPtr.Zero; Log("listener 12 removed"); }
        Call(13, () => ntk_notification_get_launch_response_async(Launch, new IntPtr(13), Release));
        yield return new WaitForSecondsRealtime(1);
    }

    IEnumerator Cold()
    {
        Call(70, () => ntk_notification_get_authorization_status_async(Status, new IntPtr(70), Release));
        yield return new WaitForSecondsRealtime(1);
        string last = LastLine("status tag=70");
        if (last.Contains("status=0"))
        {
            instruction = "allow notifications in the prompt";
            Call(71, () => ntk_notification_request_permission_async(0, Bool, new IntPtr(71), Release));
            float end = Time.realtimeSinceStartup + 300;
            while (LastLine("bool tag=71") == "" && Time.realtimeSinceStartup < end) yield return null;
            Call(77, () => ntk_notification_get_authorization_status_async(Status, new IntPtr(77), Release));
            yield return new WaitForSecondsRealtime(1);
            last = LastLine("status tag=77");
        }
        if (!last.Contains("status=2")) { Log($"blocked permission: {last}"); yield break; }
        int c = ntk_notification_content_create(Utf8("s1-cold"), Utf8("Stage 1 cold start"), out IntPtr content);
        Log($"content_create returned={c}");
        var t = new Trigger { structSize = (uint)Marshal.SizeOf<Trigger>(), kind = 1, seconds = 20 };
        Log($"trigger size={t.structSize}");
        Call(72, () => ntk_notification_schedule_async(content, ref t, Done, new IntPtr(72), Release));
        ntk_notification_content_free(content);
        float until = Time.realtimeSinceStartup + 10;
        while (LastLine("release tag=72") == "" && Time.realtimeSinceStartup < until) yield return null;
        instruction = "QUIT NOW (Cmd-Q), then click the 'Stage 1 cold start' banner";
        Log("ready to quit");
    }

    IEnumerator Receiver()
    {
        float end = Time.realtimeSinceStartup + 10;
        while (LastLine("interaction listener=74") == "" && Time.realtimeSinceStartup < end) yield return null;
        Call(75, () => ntk_notification_get_launch_response_async(Launch, new IntPtr(75), Release));
        yield return new WaitForSecondsRealtime(1);
        if (listener != IntPtr.Zero) { ntk_notification_listener_remove(listener); listener = IntPtr.Zero; }
        yield return new WaitForSecondsRealtime(1);
    }

    static string LastLine(string part)
    {
        lock (fileLock) { for (int i = screen.Count - 1; i >= 0; i--) if (screen[i].Contains(part)) return screen[i]; }
        return "";
    }

    void Update()
    {
        lock (fileLock) { while (lines.Count > 0) { screen.Add(lines.Dequeue()); if (screen.Count > 200) screen.RemoveAt(0); } }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(10, 10, 1200, 24), $"stage 1 {step} frame {Time.frameCount} {instruction}");
        lock (fileLock) { GUI.Label(new Rect(10, 40, 1400, 900), string.Join("\n", screen.GetRange(Math.Max(0, screen.Count - 30), Math.Min(30, screen.Count)))); }
    }
}
#endif
