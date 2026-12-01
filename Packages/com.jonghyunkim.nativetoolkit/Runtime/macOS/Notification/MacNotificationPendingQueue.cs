#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// The results <see cref="MacNotificationManager"/> owes its callers, delivered on a later frame
    /// (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6, Codex C-1).
    /// </summary>
    /// <remarks>
    /// <see cref="RunPending"/> runs only what was queued before it started: a callback that calls the same API
    /// again queues a result for the next frame instead of the same one. UnityMainThreadDispatcher runs until
    /// its queue is empty, so such a callback would keep one Update from ever returning. Main thread only.
    /// </remarks>
    internal sealed class MacNotificationPendingQueue
    {
        private readonly Queue<Action> _pending = new();

        /// <summary>How many results are waiting.</summary>
        internal int Count => _pending.Count;

        /// <summary>Queues a delivery for the next <see cref="RunPending"/>.</summary>
        internal void Enqueue(Action delivery) => _pending.Enqueue(delivery);

        /// <summary>
        /// Runs the deliveries queued before this call, in order; one that throws is logged and the rest still
        /// run. Returns how many ran.
        /// </summary>
        internal int RunPending()
        {
            int count = _pending.Count;
            for (int i = 0; i < count; i++)
            {
                Action delivery = _pending.Dequeue();
                try
                {
                    delivery();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[MacNotificationManager][{nameof(RunPending)}] {ex.Message}");
                }
            }
            return count;
        }

        /// <summary>Drops every waiting delivery.</summary>
        internal void Clear() => _pending.Clear();
    }
}
#endif
