#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Common
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using JonghyunKim.NativeToolkit.Runtime.Common;
    using UnityEngine;

    /// <summary>
    /// Results decided during a call, handed to the end of <see cref="UnityMainThreadDispatcher"/>'s queue once the frame
    /// they were queued in has passed (artifact/macos/notification, C ABI design v3, D-3). While one is waiting, the
    /// results a completion or an event brings are queued behind it, so nothing overtakes a result that came first.
    /// </summary>
    /// <remarks>
    /// Any thread may queue. An entry queued off the main thread gets its frame from the pump's next turn
    /// (<c>Time.frameCount</c> is main-thread only), so it too goes out on a later frame. The pump lives on a GameObject of
    /// its own, made on the main thread only. The queue outlives the Managers (1.x's receivers were static and called after
    /// a destroy); it is emptied at the start of a Play session and an app launch.
    /// </remarks>
    internal static class MacNextFrameQueue
    {
        private const string LogTag = nameof(MacNextFrameQueue);

        // Frame values: a decided result's frame; Unstamped until the pump stamps it; DueAtOnce for a result queued behind.
        private const int Unstamped = int.MaxValue;
        private const int DueAtOnce = int.MinValue;

        private struct Entry
        {
            internal int Frame;
            internal string Name;
            internal Action Run;
        }

        private static readonly object s_lock = new();
        private static readonly List<Entry> s_entries = new();
        private static int s_mainThreadId;
        private static MacNextFramePump? s_pump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Reset();

        /// <summary>Empties the queue and takes the current thread as the main thread (Play start, app launch, tests).</summary>
        internal static void Reset()
        {
            lock (s_lock) s_entries.Clear();
            s_mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        internal static bool IsMainThread => Thread.CurrentThread.ManagedThreadId == s_mainThreadId;

        /// <summary>How many results wait (tests).</summary>
        internal static int Count
        {
            get
            {
                lock (s_lock) return s_entries.Count;
            }
        }

        /// <summary>
        /// Queues a result decided during a call. It goes out after the frame it was queued in, behind what waits.
        /// </summary>
        internal static void EnqueueDecided(string name, Action run)
        {
            bool main = IsMainThread;
            int frame = main ? Time.frameCount : Unstamped;
            lock (s_lock) s_entries.Add(new Entry { Frame = frame, Name = name, Run = run });
            if (main)
            {
                Debug.Log($"[{LogTag}][{nameof(EnqueueDecided)}] {name}, frame: {frame}");
                EnsurePump();
            }
        }

        /// <summary>
        /// A result a completion or an event brings (main thread): behind the waiting results when there are any,
        /// otherwise straight to the dispatcher's next run.
        /// </summary>
        internal static void EnqueueArrived(string name, Action run)
        {
            lock (s_lock)
            {
                if (s_entries.Count == 0)
                {
                    Dispatch(name, run);
                    return;
                }
                s_entries.Add(new Entry { Frame = DueAtOnce, Name = name, Run = run });
            }
            // A pump destroyed meanwhile is made again here too, so waiting results do not stall (review v1, R-12).
            EnsurePump();
        }

        /// <summary>The pump on its own GameObject; main thread and Play mode only.</summary>
        internal static void EnsurePump()
        {
            if (!IsMainThread || !Application.isPlaying || s_pump != null) return;
            var go = new GameObject(nameof(MacNextFramePump));
            UnityEngine.Object.DontDestroyOnLoad(go);
            s_pump = go.AddComponent<MacNextFramePump>();
        }

        /// <summary>
        /// Stamps what was queued off the main thread, then hands, in order, every entry due before
        /// <paramref name="frame"/> to the dispatcher, stopping at the first one that is not due. Called by the pump every
        /// frame; internal for the tests.
        /// </summary>
        internal static void Pump(int frame)
        {
            var due = new List<Entry>();
            lock (s_lock)
            {
                if (s_entries.Count == 0) return;
                for (int i = 0; i < s_entries.Count; i++)
                {
                    if (s_entries[i].Frame != Unstamped) continue;
                    Entry stamped = s_entries[i];
                    stamped.Frame = frame;
                    s_entries[i] = stamped;
                }
                while (s_entries.Count > 0 && s_entries[0].Frame < frame)
                {
                    due.Add(s_entries[0]);
                    s_entries.RemoveAt(0);
                }
            }
            foreach (Entry entry in due) Dispatch(entry.Name, entry.Run);
            if (due.Count > 0) Debug.Log($"[{LogTag}][{nameof(Pump)}] frame: {frame}, handed: {due.Count}");
        }

        private static void Dispatch(string name, Action run)
        {
            if (!Application.isPlaying)
            {
                Debug.LogError($"[{LogTag}] {name}: no player loop; result dropped.");
                return;
            }
            UnityMainThreadDispatcher.Instance.Enqueue(() =>
            {
                try
                {
                    run();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{LogTag}] {name}: {ex.Message}");
                }
            });
        }
    }
}
#endif
